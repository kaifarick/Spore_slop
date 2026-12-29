using SporeSlop.Interaction;
using SporeSlop.Player;
using UnityEngine;
using UnityEngine.Serialization;

namespace SporeSlop.NetworkPlay
{
    // One load-bearing surface. Landings during compression share a single
    // release, including the player who started it.
    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody), typeof(MeshCollider))]
    public sealed class SpringLeaf : MonoBehaviour
    {
        [SerializeField] Transform blade;
        [SerializeField, Range(.02f, .16f)] float soleDeflection = .082f;
        [SerializeField, Range(.02f, .18f)] float travel = .158f;
        [SerializeField, Min(1f)] float frequency = 3.2f;
        [SerializeField, Range(.15f, 1f)] float damping = .46f;
        [SerializeField, Min(1f)] float jumpHeight = 2.45f;
        [SerializeField, Min(.01f)] float recoilDelay = .16f;

        [Header("Minimum drop (m)")]
        [SerializeField, Min(.1f)] float playerDrop = .7f;
        [SerializeField, Min(.1f)] float stoneDrop = .3f;
        [SerializeField, Min(.1f)] float crabDrop = 1.5f;
        [SerializeField, Min(.1f)] float bodunDrop = .5f;

        [Header("Rebound height (m)")]
        [SerializeField, Range(.1f, 3.15f)] float playerHeight = 3.1f;
        [SerializeField, Min(.1f)] float stoneHeight = .4f;
        [SerializeField, Min(.1f)] float crabHeight = 2.5f;
        [SerializeField, Min(.1f)] float bodunHeight = 1.5f;
        [SerializeField, Min(.1f)] float coneHeight = 3.5f;
        [SerializeField, Min(.1f)] float nutHeight = 3.8f;
        [SerializeField, Min(.1f)] float shellHeight = 4f;
        [FormerlySerializedAs("throwHeight")]
        [SerializeField, Min(.1f)] float seedHeight = 3.7f;

        readonly Collider[] _near = new Collider[24];
        readonly Rigidbody[] _props = new Rigidbody[24];
        const float ReleaseSpeed = 2.35f;
        const float ContactTolerance = .042f;
        MeshCollider _hull;
        Rigidbody _strikingStone;
        ShoreReactions _wildlife;
        Rigidbody _body;
        Vector3 _rest;
        Vector2 _radii;
        float _sag, _velocity, _delay;
        bool _host;

        // A replica may see the leaf rise before the player transform.
        // Keep the grip closed across that transition, once per compression.
        float _braceUntil, _showUntil, _peak;
        bool _pressed;
        internal bool BracingGrip => Time.time < _braceUntil;

        internal void Bind(bool host)
        {
            _host = host;
            _body = GetComponent<Rigidbody>();
            _rest = transform.position;
            _hull = GetComponent<MeshCollider>();
            _wildlife = host ? GetComponentInParent<ShoreReactions>() : null;
            var bounds = _hull.sharedMesh.bounds;
            _radii = new Vector2(bounds.extents.x, bounds.extents.z);
            ResetLeaf();
        }

        internal void ResetLeaf()
        {
            _velocity = _delay = _sag = 0;
            _strikingStone = null;
            _braceUntil = _showUntil = _peak = 0;
            _pressed = false;
            if (_body) _body.position = _rest;
            if (blade) blade.localScale = Vector3.one;
        }

        // Check the actual support instead of an area buff, including on the
        // takeoff frame. A jump beside the leaf or off a prop gets no lift.
        internal float TakeOff(float height, float factor)
        {
            if (!_host || !isActiveAndEnabled) return height;
            _velocity += 1.3f;
            float rise = jumpHeight * Mathf.Sqrt(factor);
            return Mathf.Max(height, Mathf.Min(3.15f, rise));
        }

        internal void Land(float drop)
        {
            if (drop >= playerDrop) Compress();
        }

        // A new contact on the upper face only. Resting pressure and lateral
        // contact with the rim cannot start a cycle.
        void OnCollisionEnter(Collision hit)
        {
            if (!_host || !isActiveAndEnabled || _delay > 0f || hit.contactCount == 0 || !hit.rigidbody ||
                !hit.rigidbody.TryGetComponent(out RollingStone stone) || stone.Returning ||
                hit.GetContact(0).normal.y > -.7f) return;
            // A rising blade may meet a nearly stationary stone. Only the
            // stone's own fall can arm a fresh cycle.
            float down = -hit.relativeVelocity.y - _body.linearVelocity.y;
            float g = -Physics.gravity.y;
            // A rolling stone loses vertical speed to its linear damping too.
            float threshold = Mathf.Sqrt(2f * g * stoneDrop) - 2f/3f * hit.rigidbody.linearDamping * stoneDrop;
            if (down < threshold) return;
            _strikingStone = hit.rigidbody;
            Compress();
        }

        void Compress()
        {
            // The first landing fixes the deadline, even with four arrivals.
            if (_host && isActiveAndEnabled && _delay <= 0f) _delay = recoilDelay;
        }

        bool OnBlade(Vector3 feet)
        {
            var offset = feet - _rest;
            float x = offset.x / _radii.x, z = offset.z / _radii.y;
            return Mathf.Abs(offset.y) <= travel + .06f && x*x + z*z <= 1f;
        }

        // Encode ballistic height in the existing leg duration. The same
        // parabola runs on host and observers using their shared server clock.
        internal static float FlightTime(float height) => Mathf.Sqrt(8f * height / 9.81f);
        internal static float FlightHeight(float duration) => 9.81f * duration * duration / 8f;

        // The two animals travel on server-timed paths, without rigidbodies.
        internal void AnimalLanded(Vector3 feet, float height, bool crab)
        {
            if (height >= (crab ? crabDrop : bodunDrop) && OnBlade(feet)) Compress();
        }

        // Re-sample at release. A picked-up, in-flight or despawned object
        // cannot receive a stale impulse. One load per body, even with two hulls.
        float Load(bool releasing)
        {
            var top = _body.position;
            int n = Physics.OverlapBoxNonAlloc(top + Vector3.up * .12f,
                new Vector3(_radii.x, .17f, _radii.y), _near, Quaternion.identity,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float load = 0;
            int count = 0;
            for (int i = 0; i < n; ++i)
            {
                var shape = _near[i];
                if (ReferenceEquals(shape, _hull)) continue;
                var b = shape.bounds;
                var x = (b.center.x - top.x) / _radii.x;
                var z = (b.center.z - top.z) / _radii.y;
                if (x*x + z*z > 1f) continue;
                if (shape is CharacterController player)
                {
                    if (Mathf.Abs(b.min.y - top.y) < .14f &&
                        player.TryGetComponent(out PlayerMovement motion) && motion.CanAssist)
                    {
                        load += 1f;
                        if (releasing) motion.ReboundFromLeaf(this, playerHeight);
                    }
                    continue;
                }

                var body = shape.attachedRigidbody;
                if (!body || body.isKinematic) continue;
                float vertical = body.linearVelocity.y;
                if (vertical > .85f || vertical < -2f) continue;
                // The blade can dive faster than gravity just after impact.
                // Catch the stone that struck it if their paths cross in the
                // first rising step. Never extend reach to unrelated bodies.
                float tolerance = ContactTolerance;
                if (releasing && ReferenceEquals(body, _strikingStone) && vertical < 0f)
                    tolerance = Mathf.Max(tolerance, (ReleaseSpeed - vertical) * Time.fixedDeltaTime);
                if (b.min.y - top.y > tolerance) continue;
                // Rotated nuts and cones have a larger AABB than their convex hull.
                float sole = shape is MeshCollider hull && hull.convex
                    ? hull.ClosestPoint(b.center - Vector3.up * 25f).y : b.min.y;
                if (sole - top.y > tolerance || sole - top.y < -ContactTolerance) continue;
                if (count != 0 && System.Array.IndexOf(_props, body, 0, count) >= 0) continue;
                if (body.TryGetComponent(out RollingStone stone))
                {
                    if (stone.Returning) continue;
                    load += 2f;
                    if (releasing) Throw(body, stoneHeight + _rest.y - sole);
                }
                else
                {
                    if (!body.TryGetComponent(out Grabbable prop) || !prop.isActiveAndEnabled ||
                        prop.IsHeld || prop.WaistCarry != null) continue;
                    load += Mathf.Min(1.7f, body.mass * .37f);
                    if (releasing)
                    {
                        float height = seedHeight;
                        if (body.TryGetComponent(out SaltNut nut)) height = nut.IsShell ? shellHeight : nutHeight;
                        else if (body.TryGetComponent<SaltCone>(out _)) height = coneHeight;
                        Throw(body, height);
                    }
                }
                _props[count++] = body;
            }
            if (count != 0) System.Array.Clear(_props, 0, count);
            return load;
        }

        static void Throw(Rigidbody body, float height)
        {
            // First-order correction for linear damping and the fixed gravity step.
            // Keep the existing horizontal velocity, spin and contact materials.
            float g = -Physics.gravity.y;
            var v = body.linearVelocity;
            v.y = Mathf.Sqrt(2f * g * height) + 2f/3f * body.linearDamping * height
                + .5f * g * Time.fixedDeltaTime;
            body.linearVelocity = v;
        }

        internal float Advance(float dt)
        {
            if (!isActiveAndEnabled)
            {
                if (_sag != 0 || _delay > 0 || _velocity != 0) ResetLeaf();
                return 0f;
            }
            bool releasing = _delay > 0f && _delay <= dt + .00001f;
            _delay = releasing ? 0f : Mathf.Max(0f, _delay - dt);
            // Compression always targets full travel. Skip the overlap scan
            // until the release step, when support must be checked afresh.
            float load = _delay > 0f ? 0f : Load(releasing);
            if (releasing)
            {
                if (_wildlife)
                {
                    foreach (var animal in _wildlife.Residents)
                    {
                        if (!animal || !OnBlade(animal.Position)) continue;
                        if (animal is CollectorCrab crab) crab.Rebound(this, crabHeight);
                        else if (animal is Bodun bodun) bodun.Rebound(this, bodunHeight);
                    }
                }
                _strikingStone = null;
                _velocity = -ReleaseSpeed;
            }
            if (load == 0f && _sag == 0f && _velocity == 0f && _delay == 0f) return 0f;

            // Progressive resistance preserves compression travel even with
            // four players standing on the same blade.
            float pressure = load * soleDeflection;
            float sag = travel * pressure / (travel + pressure);
            float target = _delay > 0f ? travel : sag;
            float w = 2f * Mathf.PI * frequency;
            _velocity += (w*w*(target - _sag) - 2f*damping*w*_velocity) * dt;
            float next = _sag + _velocity * dt;
            if (next > travel || next < -.052f) _velocity = 0;
            _sag = Mathf.Clamp(next, -.052f, travel);
            if (Mathf.Abs(_sag - target) < .0005f && Mathf.Abs(_velocity) < .01f)
            {
                _sag = target;
                _velocity = 0;
            }
            float sample = Mathf.Round(_sag * 1000f) * .001f;
            Pose(sample);
            return sample;
        }

        internal void ObserveDepth(float sag)
        {
            // A delayed depth update can leave only the shoulder of the dip
            // visible when the player starts rising. Arm the grip there, but
            // keep the deepest received sample for the blade animation.
            bool pressed = sag >= travel * .75f;
            if (pressed && !_pressed)
                _braceUntil = Time.time + recoilDelay;
            if (pressed && (!_pressed || sag > _peak))
            {
                _showUntil = Time.time + Mathf.Min(.05f, recoilDelay / 3f);
                _peak = sag;
            }
            _pressed = pressed;
        }

        internal void Pose(float sag)
        {
            // A short visible dip survives coalesced packets. Never delay
            // server physics or apply a second impulse on the client.
            if (!_host && Time.time < _showUntil) sag = Mathf.Max(sag, _peak);
            Vector3 position = _rest - Vector3.up * sag;
            if ((_body.position - position).sqrMagnitude > .0000001f) _body.MovePosition(position);
            // The outer lobes curl above the sole when the centre sinks.
            float bend = sag / travel;
            var scale = new Vector3(1f - .035f*bend, 1f + .86f*bend, 1f - .035f*bend);
            if (blade.localScale != scale) blade.localScale = scale;
        }
    }
}
