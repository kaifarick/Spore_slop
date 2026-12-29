using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // The host chooses destinations. Observers animate the current leg on server time.
    [DefaultExecutionOrder(260)] // Sample the hand pose after Grabbable.LateUpdate.
    public sealed class CollectorCrab : ShoreAnimal
    {
        public enum Activity : byte
        {
            Home, Roam, Sift, Watch, Beg, Flee, Held, Flight, Eat,
            Listen, Approach, Pinch, Lift, Puzzled, Retreat, Lower, Rebound
        }

        struct Leg : INetworkSerializeByMemcpy
        {
            public Activity phase;
            public bool loaded;
            public ulong watchedPlayer;
            public Vector3 start, end, focus;
            public double began;
            public float duration;
        }

        readonly NetworkVariable<Leg> _leg = new();
        [SerializeField] CrabDisplay animal;
        [SerializeField] SphereCollider carapace;
        [SerializeField] Transform stone, entrance;
        [SerializeField] Transform[] pile;
        [SerializeField, Min(.25f)] float speed = 3.8f;
        [SerializeField, Min(.15f)] float reach = .78f;
        [SerializeField, Min(.1f)] float replyDelay = .55f;
        [SerializeField, Min(.05f)] float pinchDelay = .28f;
        [SerializeField, Min(.05f)] float liftSeconds = .32f;
        [Header("Beach")]
        [SerializeField, Min(.25f)] float strollSpeed = 1.5f;
        [SerializeField, Min(2)] float strollRadius = 5.2f;
        [SerializeField, Min(.1f)] float denPause = 3.6f;
        [SerializeField, Min(1)] float sight = 4.1f;
        [SerializeField, Min(.5f)] float personalSpace = 1.05f;
        [SerializeField, Min(.5f)] float escapeDistance = 1.85f;
        [Header("Handling")]
        [SerializeField] AnimalCarry handle;
        [SerializeField, Min(1)] float calmSeconds = 12f;
        [SerializeField, Min(.1f)] float chewSeconds = 1.25f;

        SaltOrchard _orchard;
        CrabShore _shore, _beach;
        Vector3 _home;
        System.Random _random;
        SaltNut _cargo;
        NetworkObject _watching;
        Vector3 _strike, _pickPosition;
        Quaternion _pickRotation;
        int _slot, _walks;
        double _scanAt, _noticeAt, _calmUntil;
        bool _pursuing;

        public Activity Phase => _leg.Value.phase;
        public override Vector3 Position => animal.transform.position;
        internal override AnimalCarry Catchable => (Idle || Phase == Activity.Flee) && !_pursuing && !_cargo ? handle : null;
        internal override bool AcceptsFood => Idle && !_pursuing && !_cargo;
        public bool Calm => Now < _calmUntil;
        bool Idle => Phase is Activity.Home or Activity.Roam or Activity.Sift or Activity.Watch or Activity.Beg;

        internal void SetBeach(SaltOrchard orchard, CrabShore beach)
        {
            _orchard = orchard;
            _beach = beach;
        }

        internal Vector3 StoneOffset => stone.localPosition;

        // Read once from the prefab, before the host tries any candidate positions.
        internal Vector3[] DenSupports()
        {
            var supports = new System.Collections.Generic.List<Vector3>();
            foreach (var wall in entrance.GetComponentsInChildren<BoxCollider>())
            {
                if (wall.center.y - wall.size.y * .5f > 1.2f) continue; // roof
                var local = entrance.InverseTransformPoint(wall.transform.TransformPoint(wall.center));
                local.y = 0;
                supports.Add(local);
            }
            return supports.ToArray();
        }

        public override void OnNetworkSpawn()
        {
            handle.Bind(this, IsServer);
            if (IsServer) handle.GripChanged += OnGrip;
            _leg.OnValueChanged += OnChange;
            if (IsServer)
            {
                _random = new System.Random(unchecked((int)NetworkObjectId ^ System.Environment.TickCount));
                ResetTrip();
            }
            Pose();
        }

        public override void OnNetworkDespawn()
        {
            carapace.enabled = false;
            _leg.OnValueChanged -= OnChange;
            handle.GripChanged -= OnGrip;
            handle.Unbind();
        }

        void OnGrip(bool held)
        {
            if (!Active) return;
            _pursuing = false;
            Go(held ? Activity.Held : Activity.Flight, Position, Position, .35f);
        }

        internal override void Eat(Vector3 from)
        {
            _calmUntil = Now + calmSeconds;
            Go(Activity.Eat, Position, from, chewSeconds);
        }

        // A relocated crab lives where it was put down. Only its original beach
        // has a shell pile and a path to the sounding rock.
        void Land(Vector3 at)
        {
            handle.Park();
            bool native = Mathf.Abs(at.y - entrance.position.y) < .055f && _beach.Contains(at);
            _shore = native ? _beach : new CrabShore(at, new Vector2(6f, 6f), Quaternion.identity);
            _home = native ? entrance.position : at;
            _walks = _random.Next(3, 6);
            _scanAt = Now + .75;
            _noticeAt = 0;
            Go(Activity.Sift, at, at, .65f);
        }

        SpringLeaf _flightLeaf;
        internal void Rebound(SpringLeaf leaf, float height)
        {
            if (!Active || Phase is Activity.Rebound or Activity.Held or Activity.Flight) return;
            _flightLeaf = leaf;
            var end = Vector3.MoveTowards(Position, _home, 1.2f);
            end.y = Position.y;
            Go(Activity.Rebound, end, end, SpringLeaf.FlightTime(height));
        }

        void OnDisable()
        {
            if (!IsSpawned || !IsServer || NetworkManager.ShutdownInProgress) return;
            if (_cargo != null && _cargo.IsSpawned) _cargo.PutDown(animal.Crown, false);
            ResetTrip();
        }

        internal override void RestartAnimal() => ResetTrip();

        void ResetTrip(bool lost = false)
        {
            handle.Park();
            _flightLeaf = null;
            _shore = _beach;
            _home = entrance.position;
            if (!lost) _slot = 0;
            _cargo = null;
            _noticeAt = _scanAt = _calmUntil = 0;
            Rest();
            // A restart can happen between Update and the host attention scan.
            Pose();
        }

        void Rest()
        {
            _pursuing = false;
            _walks = _random.Next(3, 6);
            Go(Activity.Home, _home, _shore == _beach ? Habitat.Center : _home, denPause);
        }

        internal bool OnStone(Vector3 contact)
        {
            Vector3 local = stone.InverseTransformPoint(contact);
            return local.x * local.x + local.z * local.z <= .265f && Mathf.Abs(local.y) < .12f;
        }

        internal void Hear(Vector3 point)
        {
            if (!Active || _shore != _beach || Phase is Activity.Held or Activity.Flight or Activity.Eat) return;
            if (!_beach.Contains(point)) return;
            if (_pursuing || _cargo != null || Phase == Activity.Rebound)
            {
                GlanceRpc(point, _cargo != null);
                return;
            }
            _strike = new Vector3(point.x, entrance.position.y, point.z);
            _pursuing = true;
            Go(Activity.Listen, Position, _strike, replyDelay);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void GlanceRpc(Vector3 point, bool protect) => animal.Glance(point, protect);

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
                var feet = Feet(player);
                if (!Visible(feet, sight, player.transform)) continue;
                float distance = Vector3.Distance(feet, Position);
                bool rush = motion.HorizontalSpeed > motion.WalkSpeed + .2f;
                bool danger = !Calm && (distance < personalSpace || (rush && distance < personalSpace * 2.4f));
                var held = player.GetComponent<PlayerGrab>().Held;
                bool shell = held != null && held.TryGetComponent<SaltNut>(out var nut) && nut.IsShell;
                if (tracking && _watching == player && (Phase != Activity.Beg || shell))
                {
                    stillVisible = true;
                    bool newOffer = shell && Phase == Activity.Watch;
                    bool moved = Phase == Activity.Beg && (feet - _leg.Value.focus).sqrMagnitude >= .25f;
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
                if (tracking && !stillVisible) Go(Activity.Sift, Position, Position, .55f);
                return;
            }
            var at = Position;
            var away = at - focus;
            away.y = 0;
            if (!tracking || reaction == Activity.Flee) _noticeAt = Now + 3;
            if (reaction == Activity.Flee)
            {
                SetLeg(reaction, _shore.Dodge(at, away, escapeDistance), focus, .48f, selected);
                _scanAt = Now + 1.1;
            }
            else if (reaction == Activity.Beg)
            {
                var near = new Vector3(focus.x, at.y, focus.z) + away.normalized * (personalSpace + .52f);
                var end = _shore.Next(at, near);
                SetLeg(reaction, end, focus, Vector3.Distance(at, end) / strollSpeed + .72f, selected);
            }
            else SetLeg(reaction, at, focus, 1.05f, selected);
        }

        void Go(Activity phase, Vector3 end, Vector3 focus, float duration)
        {
            SetLeg(phase, end, focus, duration, null);
        }

        void SetLeg(Activity phase, Vector3 end, Vector3 focus, float duration, NetworkObject player)
        {
            _watching = player;
            _leg.Value = new Leg
            {
                phase = phase, start = phase == Activity.Home ? end : Position,
                end = end, focus = focus, loaded = _cargo != null,
                watchedPlayer = player ? player.NetworkObjectId : ulong.MaxValue,
                duration = Mathf.Max(.04f, duration), began = Now
            };
        }

        void OnChange(Leg previous, Leg current)
        {
            // Only the host moves player controllers. While carried or thrown the grip
            // owns all contacts, so the walking shell cannot obstruct the holder.
            carapace.enabled = IsServer && current.phase is not (Activity.Held or Activity.Flight or Activity.Rebound);
            if (current.phase is Activity.Listen or Activity.Puzzled or Activity.Eat)
                animal.Reply(current.phase == Activity.Puzzled);
        }

        void Pose()
        {
            var leg = _leg.Value;
            float t = Mathf.Max(0, (float)(Now - leg.began));
            float fraction = leg.duration > 0 ? Mathf.Clamp01(t / leg.duration) : 1f;
            float travel = leg.phase switch
            {
                Activity.Beg => Mathf.SmoothStep(0, 1, t / Mathf.Max(.01f, leg.duration - .72f)),
                _ => fraction
            };
            if (leg.phase is Activity.Held or Activity.Flight)
            {
                var feet = handle.DisplayFeet;
                animal.Show(leg.phase, feet, feet + handle.Forward, t, fraction, false, false);
                return;
            }
            var at = Vector3.Lerp(leg.start, leg.end, travel);
            if (leg.phase == Activity.Rebound)
                at.y += SpringLeaf.FlightHeight(leg.duration) * 4f * fraction * (1f - fraction);
            // Follow an already replicated player without restarting the reaction
            // at every attention scan. The escape destination stays fixed.
            Vector3 focus = leg.focus;
            if (leg.watchedPlayer != ulong.MaxValue &&
                NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(leg.watchedPlayer, out var watched))
                focus = watched.transform.position;
            animal.Show(leg.phase, at, focus,
                t, fraction, leg.loaded, travel < 1 && (leg.start - leg.end).sqrMagnitude > .005f);
        }

        void Update()
        {
            if (IsSpawned && Phase != Activity.Held) Pose();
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
            var target = outbound ? _strike + entrance.forward * .27f : _home;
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
            if (!IsSpawned || NetworkManager.ShutdownInProgress) return;
            if (Phase == Activity.Held)
            {
                Pose();
                return;
            }
            if (!IsServer) return;
            if (Phase == Activity.Flight)
            {
                if (handle.Landed(out var at)) Land(at);
                else if (handle.Lost) ResetTrip(lost: true);
                return;
            }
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
                case Activity.Eat:
                    Go(Activity.Sift, Position, Position, .58f + (float)_random.NextDouble() * .74f);
                    break;
                case Activity.Flee:
                    // Keep the threat in view between sidesteps instead of snapping
                    // back to where the player stood at the start of the escape.
                    if (_watching && _watching.IsSpawned && Visible(Feet(_watching), sight, _watching.transform))
                        SetLeg(Activity.Watch, Position, Feet(_watching), .8f, _watching);
                    else Go(Activity.Sift, Position, Position, .7f);
                    break;
                case Activity.Listen:
                case Activity.Approach:
                    Travel(Activity.Approach);
                    break;
                case Activity.Pinch:
                    // A wall can separate two dry patches even within the same territory.
                    var candidate = (Position - _strike).sqrMagnitude <= reach * reach
                        ? _orchard.Nearest(_strike + Vector3.up * .16f, reach) : null;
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
