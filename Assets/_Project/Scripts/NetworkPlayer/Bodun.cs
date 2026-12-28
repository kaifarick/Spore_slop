using System.Collections.Generic;
using SporeSlop.Interaction;
using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One pasture on flat sand. Movement is sent in legs, never as per-frame transforms.
    [DisallowMultipleComponent]
    public sealed class Bodun : NetworkBehaviour
    {
        public enum Activity : byte { Graze, Amble, Watch, Flinch, Warn, Rush, Butt, Snort, Miss, Return, Rebound }
        struct Leg : INetworkSerializeByMemcpy
        {
            public Activity phase;
            public Vector3 start, end, forward;
            public double began;
            public float duration;
        }

        [SerializeField] BodunDisplay animal;
        [SerializeField] Transform pasture, plate;
        [SerializeField] Vector2 plateRadii = new(1.45f, 1.02f);
        [SerializeField, Min(.1f)] float knockSpeed = 1.45f;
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
        WetClay _clay;
        Vector3 _previous;
        double _ready, _notice, _inspect, _gustAfter, _nextWarning;
        int _step;
        const float Nose = .63f;
        double Now => NetworkManager.ServerTime.Time;
        public Activity Phase => _leg.Value.phase;
        public Vector3 Position => Sample(_leg.Value);
        public Vector3 Destination => _leg.Value.end;
        bool Calm => Phase is Activity.Graze or Activity.Amble or Activity.Watch or Activity.Flinch;
        bool Active => IsSpawned && IsServer && isActiveAndEnabled && !NetworkManager.ShutdownInProgress;

        public override void OnNetworkSpawn()
        {
            if (TryGetComponent(out NetworkForage run)) _clay = run.Clay;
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

        internal void ResetPasture()
        {
            _ready = _notice = _inspect = _gustAfter = 0;
            _warned.Clear();
            _step = 0;
            var origin = pasture.position;
            Move(Activity.Graze, origin, origin, pasture.forward, restSeconds);
        }

        SpringLeaf _flightLeaf;
        internal void Rebound(SpringLeaf leaf, float height)
        {
            if (!Active || Phase == Activity.Rebound) return;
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

        internal bool Ring(Vector3 hit, float speed)
        {
            if (!Active || speed < knockSpeed || !Calm || Now < _ready) return false;
            var local = plate.InverseTransformPoint(hit);
            if (Mathf.Abs(local.y) > .13f ||
                new Vector2(local.x / plateRadii.x, local.z / plateRadii.y).sqrMagnitude > 1f)
                return false;

            var start = Position;
            hit.y = start.y;
            // Keep the actual landing point even if the prop is carried away.
            _target = hit;
            _warned.Clear();
            _nextWarning = Now + warningSeconds * .23f;
            Move(Activity.Warn, start, start, hit - start, warningSeconds);
            return true;
        }

        Vector3 _target;

        internal void Gust(MutationActions actor)
        {
            if (!Active || !Calm || Now < _gustAfter) return;
            Vector3 at = Position;
            if (!actor.InGust(at + Vector3.up * .74f)) return;
            _notice = _gustAfter = Now + 1.4;
            Move(Activity.Flinch, at, at, actor.Feet - at, .68f);
        }

        static bool Coasting(Leg leg) =>
            (leg.phase is Activity.Miss or Activity.Butt) && leg.start != leg.end;

        void Brake(Activity phase, Vector3 at, Vector3 forward, float distance, float duration)
        {
            if (distance > 0f && FirstObstacle(at, forward, distance, out float free))
                distance = Mathf.Min(distance, free);
            Move(phase, at, at + forward * distance, forward, duration);
        }

        void OnChange(Leg oldLeg, Leg leg)
        {
            if (oldLeg.phase == leg.phase) return;
            if (leg.phase == Activity.Warn) animal.Ring();
            if (leg.phase is Activity.Butt or Activity.Miss or Activity.Snort or Activity.Flinch)
                animal.Reply(leg.phase == Activity.Butt);
        }

        void Pose()
        {
            var leg = _leg.Value;
            float age = Mathf.Max(0, (float)(Now - leg.began));
            var at = Sample(leg);
            float t = Mathf.Clamp01(age / Mathf.Max(.01f, leg.duration));
            float skid = Coasting(leg) ? Mathf.Clamp01(1f - t / .7f) :
                leg.phase == Activity.Rush && _clay ? _clay.Coverage(at) * .55f : 0f;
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
            if (Calm && Now >= _inspect && Now >= _notice && Notice(at)) return;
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
                    float slide = _clay ? Mathf.Max(_clay.Overrun(at), _clay.Overrun(at - leg.forward * .76f)) : 0f;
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
                    Move(Activity.Amble, at, next, next - at, 1.04f);
                    break;
                default:
                    Move(Activity.Graze, at, at, pasture.forward, restSeconds);
                    break;
            }
        }

        // A brief glance at a nearby player or a startle at an incoming projectile.
        // Neither is a charge command. Players can keep walking past the herd.
        bool Notice(Vector3 at)
        {
            _inspect = Now + .16;
            int n = Physics.OverlapSphereNonAlloc(at + Vector3.up * .6f, 2.65f, _near,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Vector3 look = default;
            float closest = float.MaxValue;
            bool startle = false;
            for (int i = 0; i < n; i++)
            {
                var other = _near[i];
                var body = other.attachedRigidbody;
                Vector3 delta = other.bounds.center - at;
                delta.y = 0;
                if (body && !body.isKinematic)
                {
                    if (Vector3.Dot(body.linearVelocity, -delta.normalized) < 1.25f) continue;
                    if (!startle) closest = float.MaxValue;
                    startle = true;
                }
                else if (startle || other is not CharacterController) continue;
                if (delta.sqrMagnitude >= closest) continue;
                closest = delta.sqrMagnitude;
                look = delta;
            }
            if (closest == float.MaxValue) return false;
            _notice = Now + 2.6;
            Move(startle ? Activity.Flinch : Activity.Watch, at, at, look, startle ? .65f : 1.15f);
            return true;
        }

        void WalkHome(Vector3 at)
        {
            // Step back from the target along the already travelled line.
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
            if (!first) return false;

            var stop = _previous + forward * nearest;
            var outcome = Activity.Butt;
            float slide = 0f;
            if (first is CharacterController player)
            {
                outcome = Activity.Snort;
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
                if (!stone && _clay) slide = .54f * _clay.Overrun(stop);
                float kick = stone ? stoneSpeed : propSpeed;
                var velocity = body.linearVelocity;
                var horizontal = Vector3.ProjectOnPlane(velocity, Vector3.up);
                body.linearVelocity = Vector3.ClampMagnitude(horizontal + forward * kick, kick)
                    + Vector3.up * (stone ? velocity.y : Mathf.Max(velocity.y, 1.85f));
            }
            // A loose prop has already been launched but is still touching the
            // horns this tick. Sweep from the next tick as it separates.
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
