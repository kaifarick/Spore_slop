using SporeSlop.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One dynamic body under server authority. The two grips belong to player objects,
    // never to connection IDs (a replacement life must not inherit somebody's grip).
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class SharedLog : NetworkBehaviour
    {
        const ulong Empty = ulong.MaxValue;
        readonly NetworkVariable<ulong> _left = new(Empty);
        readonly NetworkVariable<ulong> _right = new(Empty);

        [SerializeField, Min(.1f)] float pivotSpeed = 1.45f;
        [SerializeField, Min(.1f)] float carrySpeed = 2.45f;
        [SerializeField, Min(.1f)] float liftSeconds = .44f;
        [SerializeField, Min(.35f)] float handReach = .57f;
        [SerializeField, Min(.01f)] float stiffness = 92f;
        [SerializeField, Min(0f)] float damping = 9f;
        [SerializeField, Min(1f)] float breakDistance = 1.3f;

        sealed class End
        {
            public readonly int Sign;
            public PlayerGrab Grip;
            public PlayerMovement Motor;
            public float StartHeight, Lift, Unsupported;
            public End(int sign) => Sign = sign;
        }

        readonly End _a = new(-1), _b = new(1);
        readonly Collider[] _blockers = new Collider[8];
        Rigidbody _body;
        Vector3 _half;
        Transform _returnPoint;
        Vector3 _pivot;

        public bool Together => _left.Value != Empty && _right.Value != Empty;
        internal bool Returning => _returnPoint;
        internal float Speed => Together ? carrySpeed : pivotSpeed;
        Vector3 Axis => Vector3.ProjectOnPlane(_body.rotation * Vector3.right, Vector3.up).normalized;
        Vector3 Tip(End end) => _body.position + _body.rotation * Vector3.right * (end.Sign * _half.x);

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _half = GetComponent<BoxCollider>().size * .5f;
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer) return;
            _left.OnValueChanged += LeftChanged;
            _right.OnValueChanged += RightChanged;
            Refresh(_a, _left.Value);
            Refresh(_b, _right.Value);
        }

        public override void OnNetworkDespawn()
        {
            _left.OnValueChanged -= LeftChanged;
            _right.OnValueChanged -= RightChanged;
            Bind(_a, null);
            Bind(_b, null);
        }

        void LeftChanged(ulong previous, ulong next) => Refresh(_a, next);
        void RightChanged(ulong previous, ulong next) => Refresh(_b, next);

        void Refresh(End end, ulong id)
        {
            Bind(end, id != Empty && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var owner)
                ? owner.GetComponent<PlayerGrab>() : null);
        }

        void Bind(End end, PlayerGrab grip)
        {
            if (end.Grip && end.Grip.Log == this) end.Grip.Log = null;
            end.Grip = grip;
            end.Motor = grip ? grip.GetComponent<PlayerMovement>() : null;
            if (grip) grip.Log = this;
        }

        internal bool CanReach(Transform player, Vector3 facing)
        {
            if (!IsSpawned || !IsServer || Returning || Mathf.Abs((_body.rotation * Vector3.right).y) > .72f)
                return false;
            var end = Vector3.Dot(player.position - _body.position, Axis) > 0f ? _b : _a;
            var tip = Tip(end);
            var toward = tip - player.position;
            if (end.Grip || Mathf.Abs(toward.y) > 1.08f) return false;
            toward.y = 0f;
            // Stand at the cut, not halfway down the trunk or on top of it.
            if (toward.sqrMagnitude > 1.05f || Vector3.Dot(toward, Axis) * end.Sign > -.18f ||
                Vector3.Dot(toward.normalized, facing) < .42f) return false;
            return !Physics.Linecast(player.position, tip, out var hit, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) || hit.rigidbody == _body;
        }

        internal void TryGrip(PlayerGrab grip)
        {
            var motor = grip.GetComponent<PlayerMovement>();
            var owner = grip.GetComponent<NetworkObject>();
            if (!IsServer || !owner || !owner.IsSpawned || !motor || !motor.CanAssist || motor.HandContact ||
                !grip.isActiveAndEnabled || grip.Log || grip.Held || !CanReach(grip.transform, motor.Facing * Vector3.forward))
                return;
            var end = Vector3.Dot(grip.transform.position - _body.position, Axis) > 0f ? _b : _a;
            end.Lift = end.Unsupported = 0f;
            end.StartHeight = Tip(end).y;
            if (!(_a.Grip || _b.Grip)) _pivot = Tip(end == _a ? _b : _a);
            Bind(end, grip);
            (end == _a ? _left : _right).Value = owner.NetworkObjectId;
        }

        internal void Release(PlayerGrab grip)
        {
            if (!IsServer || !grip) return;
            if (grip == _a.Grip) Drop(_a);
            if (grip == _b.Grip) Drop(_b);
        }

        void Drop(End end)
        {
            // If a partner lets go mid-stride the newly free end becomes the
            // pivot where it was released. Its height still follows gravity.
            if (Together) _pivot = Tip(end);
            Bind(end, null);
            (end == _a ? _left : _right).Value = Empty;
        }

        internal Vector3 WristCenter(PlayerGrab grip, out Vector3 outward)
        {
            // Animated hands follow the rendered transform, including interpolation on guests.
            outward = transform.right * (grip == _a.Grip ? -1f : 1f);
            return transform.position + outward * _half.x;
        }

        internal Vector3 Steer(PlayerGrab grip, ref Vector3 velocity)
        {
            End end = grip == _a.Grip ? _a : _b;
            var other = end == _a ? _b : _a;
            var outward = Axis * end.Sign;
            if (other.Motor)
            {
                // Share only axial effort. Opposite side steps should rotate the load.
                var partner = other.Motor.CarryInput * carrySpeed;
                velocity += outward * (.5f * Vector3.Dot(partner - velocity, outward));
            }
            else
            {
                // Step around the planted cut. Walking straight in or backing away
                // cannot drag it, even by taking and releasing the same end repeatedly.
                var radial = Vector3.ProjectOnPlane(grip.transform.position - _pivot, Vector3.up);
                float span = Vector3.ProjectOnPlane(Tip(end) - Tip(other), Vector3.up).magnitude;
                float correction = Mathf.Clamp((span + handReach - radial.magnitude) * 7f, -pivotSpeed, pivotSpeed);
                velocity = Vector3.ProjectOnPlane(velocity, radial) + radial.normalized * correction;
            }
            var offset = grip.transform.position - Tip(end);
            offset.y = 0f;
            var error = offset - outward * handReach;
            // Resist walking out of reach when the other end catches on scenery.
            float spare = Mathf.Max(0f, .29f - error.magnitude);
            if (error.sqrMagnitude > .018f)
            {
                var pull = error.normalized;
                float speed = Vector3.Dot(velocity, pull);
                velocity -= pull * Mathf.Max(0f, speed - spare * 16f);
            }
            return -outward;
        }

        void FixedUpdate()
        {
            if (!IsSpawned) return;
            if (!IsServer)
            {
                // The log can arrive before either player when joining in progress.
                if (!_a.Grip && _left.Value != Empty) Refresh(_a, _left.Value);
                if (!_b.Grip && _right.Value != Empty) Refresh(_b, _right.Value);
                return;
            }
            if (Returning) { TryReturn(); return; }
            if (_left.Value != Empty) Lift(_a);
            if (_right.Value != Empty) Lift(_b);
        }

        void Lift(End end)
        {
            var motor = end.Motor;
            if (!end.Grip || !end.Grip.isActiveAndEnabled || !motor || !motor.CanAct || !motor.isActiveAndEnabled)
            {
                Drop(end);
                return;
            }
            end.Unsupported = motor.IsGrounded ? 0f : end.Unsupported + Time.fixedDeltaTime;
            var tip = Tip(end);
            var offset = motor.transform.position - tip;
            if (end.Unsupported > .12f || offset.sqrMagnitude > breakDistance * breakDistance ||
                Vector3.Dot(offset, Axis) * end.Sign < .02f)
            {
                Drop(end);
                return;
            }
            end.Lift = Mathf.Min(1f, end.Lift + Time.fixedDeltaTime / liftSeconds);
            var target = motor.transform.position - Axis * (end.Sign * handReach);
            target.y = Mathf.SmoothStep(end.StartHeight, target.y - .06f, end.Lift);
            if (!Together)
            {
                var foot = Tip(end == _a ? _b : _a);
                var drift = Vector3.ProjectOnPlane(_pivot - foot, Vector3.up);
                // No vertical constraint. Let go if the support falls away or a
                // strong external collision knocks it out of place.
                if (Mathf.Abs(foot.y - tip.y) > 1.45f || drift.sqrMagnitude > .45f * .45f)
                {
                    Drop(end);
                    return;
                }
                var brake = drift * stiffness - Vector3.ProjectOnPlane(_body.GetPointVelocity(foot), Vector3.up) * damping;
                _body.AddForceAtPosition(Vector3.ClampMagnitude(brake, 26f) * _body.mass, foot);
                // Supply lift and turning torque only. The player cannot pull the
                // log along its length, even when starting a grip at a distance.
                var along = Axis;
                target -= along * Vector3.Dot(target - tip, along);
            }
            // Each support takes half the weight. Cap the pull so a blocked
            // trunk cannot store a huge kick.
            var pull = (target - tip) * stiffness - _body.GetPointVelocity(tip) * damping - Physics.gravity * .5f;
            _body.AddForceAtPosition(Vector3.ClampMagnitude(pull, 26f) * _body.mass, tip);
        }

        internal void ReturnTo(Transform point)
        {
            Drop(_a);
            Drop(_b);
            _returnPoint = point;
            TryReturn();
        }

        void TryReturn()
        {
            var start = _returnPoint;
            _body.linearVelocity = _body.angularVelocity = Vector3.zero;
            int count = Physics.OverlapBoxNonAlloc(start.position, _half, _blockers, start.rotation,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
                if (_blockers[i].attachedRigidbody != _body)
                {
                    _body.Sleep();
                    return;
                }
            _returnPoint = null;
            _body.WakeUp();
            _body.position = start.position;
            _body.rotation = start.rotation;
            GetComponent<NetworkTransform>().Teleport(start.position, start.rotation, transform.localScale);
        }
    }
}
