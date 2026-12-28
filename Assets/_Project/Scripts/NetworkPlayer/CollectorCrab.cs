using SporeSlop.Genetics;
using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Serialization;

namespace SporeSlop.NetworkPlay
{
    // The host chooses destinations. Observers animate the current leg on server time.
    public sealed class CollectorCrab : NetworkBehaviour
    {
        public enum Activity : byte
        {
            Home, Roam, Sift, Watch, Beg, Flee, Skid, Hop, Marvel,
            Listen, Approach, Pinch, Lift, Puzzled, Retreat, Lower, Rebound
        }

        struct Leg : INetworkSerializeByMemcpy
        {
            public Activity phase;
            public bool loaded;
            public Vector3 start, end, focus;
            public double began;
            public float duration;
        }

        readonly NetworkVariable<Leg> _leg = new();
        [SerializeField] CrabDisplay animal;
        [SerializeField] Transform stone, entrance;
        [FormerlySerializedAs("corner"), SerializeField] Transform shoreCenter;
        [SerializeField] Transform[] pile;
        [SerializeField, Min(.25f)] float speed = 3.8f;
        [SerializeField, Min(.15f)] float reach = .78f;
        [SerializeField, Min(.1f)] float replyDelay = .55f;
        [SerializeField, Min(.05f)] float pinchDelay = .28f;
        [SerializeField, Min(.05f)] float liftSeconds = .32f;
        [Header("Beach")]
        [SerializeField] Vector2 beachSize = new(12.4f, 19.6f);
        [SerializeField, Min(.25f)] float strollSpeed = 1.5f;
        [SerializeField, Min(2)] float strollRadius = 5.2f;
        [SerializeField, Min(.1f)] float denPause = 3.6f;
        [SerializeField, Min(1)] float sight = 4.1f;
        [SerializeField, Min(.5f)] float personalSpace = 1.05f;
        [SerializeField, Min(.5f)] float escapeDistance = 1.85f;
        [SerializeField, Min(.1f)] float startleCooldown = 1.55f;

        SaltOrchard _orchard;
        CrabShore _shore;
        System.Random _random;
        SaltNut _cargo;
        NetworkObject _watching;
        Vector3 _strike, _pickPosition;
        Quaternion _pickRotation;
        int _slot, _walks;
        double _scanAt, _noticeAt, _startleAt;
        bool _pursuing, _startledOnTrip;

        public Activity Phase => _leg.Value.phase;
        public Vector3 Position => animal.transform.position;
        double Now => NetworkManager.ServerTime.Time;
        bool Idle => Phase is Activity.Home or Activity.Roam or Activity.Sift or Activity.Watch or Activity.Beg;
        public override void OnNetworkSpawn()
        {
            _orchard = GetComponent<SaltOrchard>();
            _leg.OnValueChanged += OnChange;
            if (IsServer)
            {
                _random = new System.Random();
                Physics.SyncTransforms();
                _shore = new CrabShore(shoreCenter.position, beachSize);
                ResetTrip();
            }
            Pose();
        }

        public override void OnNetworkDespawn() => _leg.OnValueChanged -= OnChange;

        SpringLeaf _flightLeaf;
        internal void Rebound(SpringLeaf leaf, float height)
        {
            if (!IsSpawned || !IsServer || !isActiveAndEnabled || Phase == Activity.Rebound) return;
            _flightLeaf = leaf;
            var end = Vector3.MoveTowards(Position, entrance.position, 1.2f);
            end.y = Position.y;
            Go(Activity.Rebound, end, end, SpringLeaf.FlightTime(height));
        }

        void OnDisable()
        {
            if (!IsSpawned || !IsServer || NetworkManager.ShutdownInProgress) return;
            if (_cargo != null && _cargo.IsSpawned) _cargo.PutDown(animal.Crown, false);
            ResetTrip();
        }

        internal void ResetTrip()
        {
            _slot = 0;
            _cargo = null;
            _noticeAt = _scanAt = _startleAt = 0;
            Rest();
        }

        void Rest()
        {
            _pursuing = false;
            _walks = _random.Next(3, 6);
            Go(Activity.Home, entrance.position, shoreCenter.position, denPause);
        }

        internal bool OnStone(Vector3 contact)
        {
            Vector3 local = stone.InverseTransformPoint(contact);
            return local.x * local.x + local.z * local.z <= .265f && Mathf.Abs(local.y) < .12f;
        }

        internal void Hear(Vector3 point)
        {
            if (!isActiveAndEnabled || !IsSpawned || !IsServer) return;
            if (_pursuing || _cargo != null || Phase == Activity.Rebound)
            {
                GlanceRpc(point, false);
                return;
            }
            _strike = new Vector3(point.x, entrance.position.y, point.z);
            _pursuing = true;
            _startledOnTrip = false;
            Go(Activity.Listen, Position, _strike, replyDelay);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void GlanceRpc(Vector3 point, bool protect) => animal.Glance(point, protect);

        bool Visible(Vector3 feet, float range, Transform subject = null)
        {
            Vector3 eye = Position + Vector3.up * .39f;
            Vector3 target = feet + Vector3.up * .39f;
            if (Mathf.Abs(feet.y - Position.y) >= .7f || (eye - target).sqrMagnitude > range * range) return false;
            return !Physics.Linecast(eye, target, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || (subject != null && hit.transform == subject);
        }

        void NoticePlayers()
        {
            _scanAt = Now + .15;
            float best = float.NegativeInfinity;
            Activity reaction = Activity.Watch;
            NetworkObject selected = null;
            bool tracking = Phase is Activity.Beg or Activity.Watch;
            bool stillVisible = false;
            Vector3 focus = default;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var player = client.PlayerObject;
                if (player == null || !player.TryGetComponent<NetworkGenes>(out var genes) || !genes.Alive) continue;
                var motion = player.GetComponent<PlayerMovement>();
                var feet = player.GetComponent<MutationActions>().Feet;
                if (!Visible(feet, sight, player.transform)) continue;
                float distance = Vector3.Distance(feet, Position);
                bool rush = motion.HorizontalSpeed > motion.WalkSpeed + .2f;
                bool danger = distance < personalSpace || (rush && distance < personalSpace * 2.4f);
                var held = player.GetComponent<PlayerGrab>().Held;
                bool shell = held != null && held.TryGetComponent<SaltNut>(out var nut) && nut.IsShell;
                if (tracking && _watching == player && (Phase != Activity.Beg || shell))
                {
                    stillVisible = true;
                    bool newOffer = shell && Phase == Activity.Watch;
                    bool moved = (feet - _leg.Value.focus).sqrMagnitude >= .25f;
                    if (!danger && (Now > _noticeAt - .8 || (!newOffer && !moved))) continue;
                }
                else if (!danger && (Now < _noticeAt || tracking)) continue;
                float score = (danger ? 3 : shell ? 2 : 1) * sight - distance;
                if (score <= best) continue;
                best = score;
                selected = player;
                reaction = danger ? Activity.Flee : shell ? Activity.Beg : Activity.Watch;
                focus = feet;
            }
            if (selected == null)
            {
                if (tracking && !stillVisible) Go(Activity.Sift, Position, _leg.Value.focus, .55f);
                return;
            }
            var at = Position;
            var away = at - focus;
            away.y = 0;
            if (!tracking || reaction == Activity.Flee) _noticeAt = Now + 3;
            _watching = selected;
            if (reaction == Activity.Flee)
            {
                Go(reaction, _shore.Dodge(at, away, escapeDistance), focus, .48f);
                _scanAt = Now + 1.1;
            }
            else if (reaction == Activity.Beg)
            {
                var near = new Vector3(focus.x, at.y, focus.z) + away.normalized * (personalSpace + .52f);
                var end = _shore.Next(at, near);
                Go(reaction, end, focus, Vector3.Distance(at, end) / strollSpeed + .72f);
            }
            else Go(reaction, at, focus, 1.05f);
        }

        internal void SeeChange(MutationActions actor)
        {
            if (!isActiveAndEnabled || !IsSpawned || !IsServer || !Visible(actor.Feet, sight, actor.transform)) return;
            Vector3 feet = actor.Feet;
            if (!Idle) GlanceRpc(feet, false);
            else Go(Activity.Marvel, Position, feet, .85f);
        }

        internal void React(MutationActions actor, MutationAction action, bool opening = false)
        {
            if (!isActiveAndEnabled || !IsSpawned || !IsServer || Now < _startleAt) return;
            bool gust = action == MutationAction.Sneeze;
            if (gust)
            {
                if (!actor.InGust(Position + Vector3.up * .39f)) return;
            }
            else if (action != MutationAction.SpringTail || !Visible(actor.Feet, sight, actor.transform) ||
                !Visible(actor.Pad, opening ? 1.1f : 3.1f, actor.transform)) return;

            _startleAt = Now + startleCooldown;
            _scanAt = Now + .95;
            if (_cargo != null || (_pursuing && _startledOnTrip) || Phase is Activity.Retreat or Activity.Puzzled or Activity.Rebound)
            {
                GlanceRpc(actor.Feet, _cargo != null);
                return;
            }
            if (_pursuing) _startledOnTrip = true;
            var end = gust ? _shore.Dodge(Position, actor.Forward, escapeDistance) : Position;
            Go(gust ? Activity.Skid : Activity.Hop, end, actor.Feet, gust ? .54f : .63f);
        }

        void Go(Activity phase, Vector3 end, Vector3 focus, float duration)
        {
            if (phase is not (Activity.Beg or Activity.Watch)) _watching = null;
            _leg.Value = new Leg
            {
                phase = phase, start = phase == Activity.Home ? end : Position,
                end = end, focus = focus, loaded = _cargo != null,
                duration = Mathf.Max(.04f, duration), began = Now
            };
        }

        void OnChange(Leg previous, Leg current)
        {
            if (current.phase is Activity.Listen or Activity.Puzzled or Activity.Skid or Activity.Hop or Activity.Marvel)
                animal.Reply(current.phase is Activity.Puzzled or Activity.Skid);
        }

        void Pose()
        {
            var leg = _leg.Value;
            float t = Mathf.Max(0, (float)(Now - leg.began));
            float fraction = leg.duration > 0 ? Mathf.Clamp01(t / leg.duration) : 1f;
            float travel = leg.phase switch
            {
                Activity.Skid => 1 - (1 - fraction) * (1 - fraction),
                Activity.Beg => Mathf.SmoothStep(0, 1, t / Mathf.Max(.01f, leg.duration - .72f)),
                _ => fraction
            };
            var at = Vector3.Lerp(leg.start, leg.end, travel);
            if (leg.phase == Activity.Rebound)
                at.y += SpringLeaf.FlightHeight(leg.duration) * 4f * fraction * (1f - fraction);
            animal.Show(leg.phase, at, leg.focus,
                t, fraction, leg.loaded, travel < 1 && (leg.start - leg.end).sqrMagnitude > .005f);
        }

        void Update()
        {
            if (IsSpawned) Pose();
        }

        void Wander()
        {
            if (_walks-- <= 0)
            {
                Travel(Activity.Retreat);
                return;
            }
            var next = _shore.Wander(Position, _random, strollRadius);
            Go(Activity.Roam, next, next, Vector3.Distance(Position, next) / strollSpeed);
        }

        void Travel(Activity phase)
        {
            bool outbound = phase == Activity.Approach;
            var target = outbound ? _strike + Vector3.forward * .27f : entrance.position;
            var end = _shore.Next(Position, target);
            float distance = Vector3.Distance(Position, end);
            if (distance > .025f)
                Go(phase, end, outbound || _pursuing ? _strike : end, distance / speed);
            else if (outbound)
                Go(Activity.Pinch, Position, _strike, pinchDelay);
            else if (_cargo != null)
                Go(Activity.Lower, Position, pile[_slot].position, liftSeconds);
            else Rest();
        }

        void Carry(Leg leg)
        {
            float t = Mathf.SmoothStep(0, 1, (float)(Now - leg.began) / leg.duration);
            if (leg.phase == Activity.Lift)
                _cargo.Carry(Vector3.Lerp(_pickPosition, animal.Crown, t),
                    Quaternion.Slerp(_pickRotation, animal.transform.rotation, t));
            else if (leg.phase == Activity.Lower)
                _cargo.Carry(Vector3.Lerp(animal.Crown, pile[_slot].position, t),
                    Quaternion.Slerp(animal.transform.rotation, Quaternion.identity, t));
            else
                _cargo.Carry(animal.Crown, animal.transform.rotation);
        }

        // Resolve after input, so picking up before the claws close wins.
        void LateUpdate()
        {
            if (!IsServer || !IsSpawned || NetworkManager.ShutdownInProgress) return;
            if (Idle && Now >= _scanAt) NoticePlayers();
            var leg = _leg.Value;
            if (_cargo != null) Carry(leg);
            if (Now < leg.began + leg.duration) return;
            switch (leg.phase)
            {
                case Activity.Rebound:
                    if (_flightLeaf) _flightLeaf.AnimalLanded(leg.end, SpringLeaf.FlightHeight(leg.duration), true);
                    if (_cargo != null) Travel(Activity.Retreat);
                    else if (_pursuing) Travel(Activity.Approach);
                    else Go(Activity.Sift, leg.end, leg.focus, .45f);
                    break;
                case Activity.Home:
                case Activity.Sift:
                    Wander();
                    break;
                case Activity.Roam:
                case Activity.Watch:
                case Activity.Beg:
                case Activity.Flee:
                case Activity.Marvel:
                    Go(Activity.Sift, Position, leg.focus, .58f + (float)_random.NextDouble() * .74f);
                    break;
                case Activity.Hop:
                case Activity.Skid:
                    if (_pursuing) Travel(Activity.Approach);
                    else Go(Activity.Sift, Position, leg.focus, .68f);
                    break;
                case Activity.Listen:
                case Activity.Approach:
                    Travel(Activity.Approach);
                    break;
                case Activity.Pinch:
                    var candidate = _orchard.Nearest(_strike + Vector3.up * .16f, reach);
                    if (candidate != null && candidate.Take())
                    {
                        _cargo = candidate;
                        _pickPosition = candidate.transform.position;
                        _pickRotation = candidate.transform.rotation;
                        Go(Activity.Lift, Position, _strike, liftSeconds);
                    }
                    else Go(Activity.Puzzled, Position, _strike, .72f);
                    break;
                case Activity.Puzzled:
                case Activity.Lift:
                case Activity.Retreat:
                    Travel(Activity.Retreat);
                    break;
                case Activity.Lower:
                    _cargo.PutDown(pile[_slot].position, true);
                    _slot = (_slot + 1) % pile.Length;
                    _cargo = null;
                    Rest();
                    break;
            }
        }
    }
}
