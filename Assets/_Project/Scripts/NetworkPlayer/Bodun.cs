using System.Collections.Generic;
using SporeSlop.Interaction;
using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One pasture on flat sand. Movement is sent in legs, never as per-frame transforms.
    [DisallowMultipleComponent]
    public sealed class Bodun : ShoreAnimal
    {
        public enum Activity : byte { Graze, Amble, Watch, Warn, Rush, Butt, Snort, Miss, Return, Rebound }
        struct Leg : INetworkSerializeByMemcpy
        {
            public Activity phase;
            public Vector3 start, end, forward;
            public double began;
            public float duration;
        }

        [SerializeField] BodunDisplay animal;
        [SerializeField] Transform pasture;
        [SerializeField, Min(0f)] float rushDamage = 10f;
        [SerializeField, Min(.5f)] float patience = .95f;
        [SerializeField, Min(.5f)] float personalSpace = 1.95f;
        [SerializeField, Min(.5f)] float rushDistance = 5.65f;
        [SerializeField, Min(.5f)] float impactSpeed = 2.5f;
        [SerializeField, Min(.5f)] float warningSeconds = 1.5f;
        [SerializeField, Min(1f)] float rushSpeed = 6.4f;
        [SerializeField, Min(.2f)] float walkSpeed = 1.6f;
        [SerializeField, Range(.15f,.6f)] float hornRadius = .43f;
        [SerializeField, Range(.1f, 1f)] float tossHeight = .44f;
        [SerializeField, Range(.1f, 1f)] float knockback = .74f;
        [SerializeField, Min(.1f)] float stoneSpeed = 2.85f, propSpeed = 5.2f;
        [SerializeField, Min(.5f)] float restSeconds = 2.3f;

        readonly NetworkVariable<Leg> _leg = new();
        readonly Collider[] _near = new Collider[24];
        readonly RaycastHit[] _hits = new RaycastHit[24];
        readonly HashSet<PlayerMovement> _warned = new();
        ShorePlants _plants;
        ForageRoute _route;
        WetClay Clay => _route.Clay;
        Vector3 _previous;
        double _ready, _notice, _inspect, _nextWarning, _crowdedSince;
        NetworkObject _intruder;
        int _step;
        const float Nose = .63f;
        public Activity Phase => _leg.Value.phase;
        public override Vector3 Position => Sample(_leg.Value);
        public Vector3 Destination => _leg.Value.end;
        bool Calm => Phase is Activity.Graze or Activity.Amble or Activity.Watch;

        public override void OnNetworkSpawn()
        {
            // A replica can arrive before the outing that owns the clay.
            _route = NetworkManager.GetComponent<ForageRoute>();
            _leg.OnValueChanged += OnChange;
            if (IsServer) ResetPasture();
            Pose();
            _plants = NetworkManager.GetComponent<ShorePlants>();
            if (_plants) _plants.TrackAnimal(animal.transform);
        }

        public override void OnNetworkDespawn()
        {
            _leg.OnValueChanged -= OnChange;
            if (_plants) _plants.Forget(animal.transform);
        }

        internal override void RestartAnimal() => ResetPasture();

        void ResetPasture()
        {
            _ready = _notice = _inspect = 0;
            _intruder = null;
            _flightLeaf = null;
            _warned.Clear();
            _step = 0;
            var origin = pasture.position;
            Move(Activity.Graze, origin, origin, pasture.forward, restSeconds);
        }

        SpringLeaf _flightLeaf;
        internal void Rebound(SpringLeaf leaf, float height)
        {
            if (!Active || Phase == Activity.Rebound) return;
            _intruder = null;
            _flightLeaf = leaf;
            _warned.Clear();
            var at = Position;
            var end = Vector3.MoveTowards(at, pasture.position, 1.2f);
            end.y = at.y;
            Move(Activity.Rebound, at, end, end - at, SpringLeaf.FlightTime(height));
        }

        void OnDisable()
        {
            if (IsSpawned && IsServer && !NetworkManager.ShutdownInProgress) ResetPasture();
        }

        Vector3 Sample(Leg leg)
        {
            float t = Mathf.Clamp01((float)(Now - leg.began) / Mathf.Max(.01f, leg.duration));
            if (leg.phase == Activity.Rebound)
                return Vector3.Lerp(leg.start, leg.end, t) +
                    Vector3.up * (SpringLeaf.FlightHeight(leg.duration) * 4f * t * (1f - t));
            if (Coasting(leg))
            {
                // Coast at the start of the existing reaction, then hold the pose.
                float brake = Mathf.Clamp01(t / .62f);
                t = brake * (2f - brake);
            }
            else if (leg.phase != Activity.Rush) t = Mathf.SmoothStep(0f, 1f, t);
            return Vector3.Lerp(leg.start, leg.end, t);
        }

        void Move(Activity phase, Vector3 start, Vector3 end, Vector3 forward, float duration)
        {
            forward.y = 0;
            _previous = start;
            _leg.Value = new Leg {
                phase = phase, start = start, end = end, began = Now,
                duration = Mathf.Max(.05f, duration),
                forward = forward.sqrMagnitude > .0001f ? forward.normalized : pasture.forward
            };
        }

        // A threat fixes a direction, never a homing target. Don't run off a cliff.
        bool Warn(Vector3 at, Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < .001f) direction = pasture.forward;
            direction.Normalize();
            float distance = 0f;
            float limit = Habitat.LimitTravel(at, direction, rushDistance);
            for (float d = .25f; d < limit + .25f; d += .25f)
            {
                float step = Mathf.Min(d, limit);
                var foot = at + direction * step;
                if (!Supported(foot)) break;
                distance = step;
            }
            if (distance < .5f) return false;
            _target = at + direction * (distance + Nose);
            _intruder = null;
            _warned.Clear();
            _nextWarning = Now + warningSeconds * .23f;
            Move(Activity.Warn, at, at, direction, warningSeconds);
            return true;
        }

        bool Supported(Vector3 point)
        {
            int n = Physics.RaycastNonAlloc(point + Vector3.up * .32f, Vector3.down, _hits, .68f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!_hits[i].rigidbody && _hits[i].collider is not CharacterController && _hits[i].normal.y > .7f)
                    return true;
            return false;
        }

        Vector3 _target;

        static bool Coasting(Leg leg) =>
            (leg.phase is Activity.Miss or Activity.Butt) && leg.start != leg.end;

        void Brake(Activity phase, Vector3 at, Vector3 forward, float distance, float duration)
        {
            distance = Habitat.LimitTravel(at, forward, distance);
            if (distance > 0f && FirstObstacle(at, forward, distance, out float free))
                distance = Mathf.Min(distance, free);
            Move(phase, at, at + forward * distance, forward, duration);
        }

        void OnChange(Leg oldLeg, Leg leg)
        {
            if (oldLeg.phase == leg.phase) return;
            if (leg.phase == Activity.Warn) animal.PawGround();
            if (leg.phase is Activity.Butt or Activity.Miss or Activity.Snort)
                animal.Reply(leg.phase == Activity.Butt);
        }

        void Pose()
        {
            var leg = _leg.Value;
            float age = Mathf.Max(0, (float)(Now - leg.began));
            var at = Sample(leg);
            float t = Mathf.Clamp01(age / Mathf.Max(.01f, leg.duration));
            float skid = Coasting(leg) ? Mathf.Clamp01(1f - t / .7f) :
                leg.phase == Activity.Rush && Clay ? Clay.Coverage(at) * .55f : 0f;
            animal.Show(leg.phase, at, leg.forward, age, t, skid);
        }

        void LateUpdate()
        {
            if (IsSpawned) Pose();
        }

        void FixedUpdate()
        {
            if (!Active) return;
            var leg = _leg.Value;
            var at = Sample(leg);
            bool arrived = Now >= leg.began + leg.duration;
            if (leg.phase == Activity.Warn && !arrived && Now >= _nextWarning)
            {
                // Only the first exposed player sees the horns coming. Stepping
                // away can expose a friend. This sweep never reserves the contact.
                _nextWarning = Now + .08;
                var ahead = FirstObstacle(at, leg.forward, Vector3.Distance(at, _target) - Nose, out _);
                if (ahead is CharacterController && ahead.TryGetComponent(out PlayerMovement mover)
                    && mover.CanAssist && _warned.Add(mover))
                    mover.Startle(leg.forward);
            }
            if (leg.phase == Activity.Rush)
            {
                if (CheckPath(at, leg)) return;
                _previous = at;
            }
            if (Coasting(leg) && at != _previous)
            {
                // A late arrival can stop a skid. No second strike or warning.
                if (FirstObstacle(_previous, leg.forward, Vector3.Distance(_previous, at), out float free))
                {
                    var stop = _previous + leg.forward * free;
                    Move(leg.phase, stop, stop, leg.forward, (float)(leg.began + leg.duration - Now));
                    return;
                }
                _previous = at;
            }
            if (Calm && Now >= _ready && (HitByProp(at) || (Now >= _inspect && Notice(at)))) return;
            if (!arrived) return;

            switch (leg.phase)
            {
                case Activity.Rebound:
                    if (_flightLeaf) _flightLeaf.AnimalLanded(at, SpringLeaf.FlightHeight(leg.duration), false);
                    WalkHome(at);
                    break;
                case Activity.Warn:
                    _warned.Clear();
                    var to = _target - leg.forward * Nose;
                    Move(Activity.Rush, at, to, leg.forward, Vector3.Distance(to, at) / rushSpeed);
                    break;
                case Activity.Rush:
                    // Check the final braking stride, including the rear hooves.
                    float slide = Clay ? Mathf.Max(Clay.Overrun(at), Clay.Overrun(at - leg.forward * .76f)) : 0f;
                    Brake(Activity.Miss, at, leg.forward, slide, .83f);
                    break;
                case Activity.Miss:
                case Activity.Butt:
                case Activity.Snort:
                    WalkHome(at);
                    break;
                case Activity.Return:
                    if ((at - pasture.position).sqrMagnitude > .01f) WalkHome(at);
                    else
                    {
                        _ready = Now + .8;
                        Move(Activity.Graze, at, at, pasture.forward, restSeconds);
                    }
                    break;
                case Activity.Graze:
                    // Keep the browsing patch narrow enough to leave the return lane clear.
                    float side = (++_step % 4) switch { 1 => .68f, 3 => -.68f, _ => 0 };
                    Vector3 next = pasture.position + pasture.right * side;
                    if (side != 0f && !Supported(next)) next = pasture.position;
                    Move(Activity.Amble, at, next, next - at, 1.04f);
                    break;
                default:
                    Move(Activity.Graze, at, at, pasture.forward, restSeconds);
                    break;
            }
        }

        // Only an actual close hit counts. A fast pass outside the body doesn't.
        bool HitByProp(Vector3 at)
        {
            var center = at + Vector3.up * .58f;
            int n = Physics.OverlapSphereNonAlloc(center, .53f, _near,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var body = _near[i].attachedRigidbody;
                if (!body || body.isKinematic || !Obstacle(_near[i])) continue;
                var delta = body.worldCenterOfMass - center;
                if (Vector3.Dot(body.linearVelocity, -delta.normalized) >= impactSpeed)
                    return Warn(at, delta);
            }
            return false;
        }

        bool Notice(Vector3 at)
        {
            _inspect = Now + .1;
            NetworkObject nearest = null;
            float best = 2.65f;
            Vector3 look = default;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var player = client.PlayerObject;
                if (!player || !player.TryGetComponent<NetworkGenes>(out var genes) || !genes.Alive) continue;
                var feet = Feet(player);
                if (!Visible(feet, best, player.transform, .6f)) continue;
                nearest = player;
                look = feet - at;
                best = look.magnitude;
            }
            if (!nearest || best > personalSpace) _intruder = null;
            else if (_intruder != nearest)
            {
                _intruder = nearest;
                _crowdedSince = Now;
            }
            else if (Now - _crowdedSince >= patience) return Warn(at, look);

            if (!nearest || Now < _notice) return false;
            _notice = Now + 2.6;
            Move(Activity.Watch, at, at, look, 1.15f);
            return true;
        }

        void WalkHome(Vector3 at)
        {
            // Return to the browsing patch after the single rush.
            Vector3 to = pasture.position;
            var delta = to - at;
            Move(Activity.Return, at, to, delta, delta.magnitude / walkSpeed);
        }

        // Sweep from the last authoritative pose, including contacts already touching
        // the horns at the start of the tick. Triggers other than the hazel are scenery.
        Collider FirstObstacle(Vector3 origin, Vector3 forward, float length, out float nearest)
        {
            Vector3 from = origin + Vector3.up * (hornRadius + .025f) + forward * Nose;
            int mask = Physics.DefaultRaycastLayers;
            int count = Physics.OverlapSphereNonAlloc(from, hornRadius, _near, mask, QueryTriggerInteraction.Collide);
            Collider first = null;
            nearest = float.MaxValue;
            for (int i = 0; i < count; ++i)
            {
                var other = _near[i];
                if (!Obstacle(other)) continue;
                if (!first || other is CharacterController) first = other;
                nearest = 0f;
            }
            if (!first && length > .00001f)
            {
                count = Physics.SphereCastNonAlloc(from, hornRadius, forward, _hits, length, mask, QueryTriggerInteraction.Collide);
                for (int i = 0; i < count; ++i)
                {
                    var hit = _hits[i];
                    if (hit.distance >= nearest || !Obstacle(hit.collider)) continue;
                    first = hit.collider;
                    nearest = hit.distance;
                }
            }
            return first;
        }

        bool CheckPath(Vector3 at, Leg leg)
        {
            Vector3 forward = leg.forward;
            var first = FirstObstacle(_previous, forward, Vector3.Distance(_previous, at), out float nearest);
            // A player can also step into the flank after the horns have passed.
            // The forward sweep covers the new ground. Test the body at the start of this tick.
            if (nearest > 0f)
            {
                var center = _previous + Vector3.up * (hornRadius + .025f);
                int count = Physics.OverlapCapsuleNonAlloc(center - forward * .22f, center + forward * Nose,
                    hornRadius, _near, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; ++i)
                {
                    if (_near[i] is not CharacterController) continue;
                    first = _near[i];
                    nearest = 0f;
                    break;
                }
            }
            if (!first) return false;

            var stop = _previous + forward * nearest;
            var outcome = Activity.Butt;
            float slide = 0f;
            if (first is CharacterController player)
            {
                outcome = Activity.Snort;
                // Health follows contact, even if a jump or armour prevents the toss.
                if (player.TryGetComponent(out CreatureVitals vitals)) vitals.ApplyDamage(rushDamage);
                if (player.TryGetComponent(out PlayerMovement mover))
                {
                    // Offset from the actual rush line determines which horn catches
                    // the capsule. Facing and cosmetic rig size never affect contact.
                    Vector3 right = Vector3.Cross(Vector3.up, forward);
                    float side = Mathf.Clamp(Vector3.Dot(player.bounds.center - stop, right) /
                        (hornRadius + player.radius), -1f, 1f);
                    float centre = Mathf.InverseLerp(.85f, .22f, Mathf.Abs(side));
                    float runUp = Mathf.InverseLerp(0f, .9f, Vector3.Distance(leg.start, stop));
                    float force = Mathf.Lerp(.45f, 1f, centre) * Mathf.Lerp(.55f, 1f, runUp);
                    var away = (forward + right * (side * 1.65f)).normalized;
                    mover.MeetRam(away, force, knockback, tossHeight * centre * runUp);
                }
            }
            else if (first.TryGetComponent(out HazelBranch branch)) branch.Butt(forward);
            else if (first.attachedRigidbody is Rigidbody body && !body.isKinematic)
            {
                bool stone = body.TryGetComponent<RollingStone>(out _);
                if (!stone && Clay) slide = .54f * Clay.Overrun(stop);
                float kick = stone ? stoneSpeed : propSpeed;
                var velocity = body.linearVelocity;
                var horizontal = Vector3.ProjectOnPlane(velocity, Vector3.up);
                body.linearVelocity = Vector3.ClampMagnitude(horizontal + forward * kick, kick)
                    + Vector3.up * (stone ? velocity.y : Mathf.Max(velocity.y, 1.85f));
            }
            // A loose prop has already been launched but is still touching the
            // horns this tick. Sweep from the next tick as it separates.
            if (slide > 0f) slide = Habitat.LimitTravel(stop, forward, slide);
            Move(outcome, stop, stop + forward * slide, forward, .78f);
            return true;
        }

        static bool Obstacle(Collider other)
        {
            if (other.isTrigger) return other.TryGetComponent<HazelBranch>(out _);
            var body = other.attachedRigidbody;
            if (!body) return true;
            if (body.isKinematic) return false;
            if (body.TryGetComponent(out RollingStone stone)) return !stone.Returning;
            return body.TryGetComponent(out Grabbable item) && !item.IsHeld && item.WaistCarry == null;
        }
    }
}
