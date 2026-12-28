using SporeSlop.Interaction;
using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One bank-side catch, part of the shared outing. The water and the props
    // know nothing about it. Only the two bundles fold, the roots stay put.
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class ReedPocket : NetworkBehaviour
    {
        [SerializeField] Transform crossbar, lip;
        [SerializeField] AudioSource reeds;
        [SerializeField] AudioClip rustle, snap;
        [SerializeField, Min(.1f)] float runSpeed = 4.9f;
        [SerializeField, Min(.1f)] float throwSpeed = 3.8f;
        [SerializeField, Min(.1f)] float stoneSpeed = .8f;
        [SerializeField, Min(1)] float returnDelay = 8f;

        // A single replicated state keeps the blockers and the animation in
        // sync on late join, even if a player interrupts a rise.
        const float RiseTime = .34f;
        struct Fold : INetworkSerializeByMemcpy
        {
            public double OpenedAt, RisingAt;
        }

        static readonly Fold Upright = new() { OpenedAt = -1, RisingAt = -1 };
        readonly NetworkVariable<Fold> _fold = new(Upright);
        readonly Collider[] _nearby = new Collider[16];
        BoxCollider[] _stems;
        float _lastBrush, _flex, _touchedAt;
        public bool Open => _fold.Value.OpenedAt >= 0;
        double Now => NetworkManager.ServerTime.Time;

        public override void OnNetworkSpawn()
        {
            _stems = GetComponents<BoxCollider>();
            _fold.OnValueChanged += OnFold;
            SetPose(false);
        }

        public override void OnNetworkDespawn() => _fold.OnValueChanged -= OnFold;

        internal void ResetPocket()
        {
            if (Open) _fold.Value = Upright;
            else SetPose(false);
        }

        void OnFold(Fold before, Fold after) => SetPose(before.OpenedAt < 0 && after.OpenedAt >= 0);

        void SetPose(bool play)
        {
            _flex = 0;
            _lastBrush = float.NegativeInfinity;
            foreach (var stem in _stems) stem.enabled = !Open;
            Pose();
            if (play) reeds.PlayOneShot(snap);
        }

        internal void Bump(float approach) => Strike(approach, runSpeed);

        void OnCollisionEnter(Collision hit)
        {
            if (!IsSpawned || !IsServer || Open || !hit.rigidbody || hit.rigidbody.isKinematic) return;
            float limit;
            if (hit.rigidbody.TryGetComponent<RollingStone>(out var stone) && !stone.Returning)
                limit = stoneSpeed;
            else if (hit.rigidbody.TryGetComponent<Grabbable>(out var prop) && !prop.IsHeld && prop.WaistCarry == null)
                limit = throwSpeed;
            else return;

            // Sample the incoming normal component, before restitution. A fast
            // glide along the lip is not a blow. Never sum resting pressure.
            var incoming = Vector3.ProjectOnPlane(hit.relativeVelocity, Vector3.up);
            float approach = 0;
            for (int i = 0; i < hit.contactCount; ++i)
                approach = Mathf.Max(approach, Mathf.Abs(Vector3.Dot(incoming, hit.GetContact(i).normal)));
            Strike(approach, limit);
        }

        void Strike(float approach, float limit)
        {
            if (!IsSpawned || !IsServer || NetworkManager.ShutdownInProgress || Open || approach < .45f) return;
            if (approach >= limit)
            {
                _fold.Value = new Fold { OpenedAt = Now, RisingAt = -1 };
                return;
            }

            // Move can report the same brush once per frame.
            bool fresh = Time.time - _lastBrush > .35f;
            _lastBrush = Time.time;
            if (fresh) BrushRpc(approach / limit);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server, Delivery = RpcDelivery.Unreliable)]
        void BrushRpc(float strength)
        {
            if (Open) return;
            _touchedAt = Time.time;
            _flex = strength;
            reeds.PlayOneShot(rustle, .24f + .38f * strength);
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || !Open || NetworkManager.ShutdownInProgress) return;
            var fold = _fold.Value;
            if (Now - fold.OpenedAt < returnDelay - RiseTime) return;

            // Keep checking until the very tick the solid faces return.
            // Walking back in during the animation cancels it without a push.
            if (!ClearToRise())
            {
                if (fold.RisingAt < 0) return;
                fold.RisingAt = -1;
                _fold.Value = fold;
            }
            else if (fold.RisingAt < 0)
            {
                fold.RisingAt = Now;
                _fold.Value = fold;
            }
            else if (Now - fold.RisingAt >= RiseTime) _fold.Value = Upright;
        }

        bool ClearToRise()
        {
            foreach (var stem in _stems)
            {
                // Disabled bounds are empty. Use the actual unit-scale authored
                // boxes, including the short upstream return, not the entire pool.
                var centre = transform.TransformPoint(stem.center);
                var half = stem.size * .5f + Vector3.one * .055f;
                int count = Physics.OverlapBoxNonAlloc(centre, half, _nearby, transform.rotation,
                    ~0, QueryTriggerInteraction.Ignore);
                if (count == _nearby.Length) return false;
                for (int i = 0; i < count; ++i)
                    if (_nearby[i] is CharacterController || _nearby[i].attachedRigidbody)
                        return false;

                // Held props have disabled colliders. Check their grip positions
                // too. The rider's controller is off while riding on shoulders.
                var area = new Bounds(stem.center, 2 * half);
                bool Near(Vector3 p, float radius) =>
                    area.SqrDistance(transform.InverseTransformPoint(p)) < radius * radius;
                foreach (var client in NetworkManager.ConnectedClientsList)
                {
                    if (!client.PlayerObject || !client.PlayerObject.TryGetComponent<PlayerGrab>(out var grab)) continue;
                    if (Near(grab.transform.position, .34f) ||
                        (grab.Held && Near(grab.Held.transform.position, .4f))) return false;
                }
            }
            return true;
        }

        void Update()
        {
            if (IsSpawned && (Open || _flex > 0)) Pose();
        }

        void Pose()
        {
            float angle = 0;
            if (Open)
            {
                var fold = _fold.Value;
                float t = Mathf.Max(0, (float)(Now - fold.OpenedAt));
                float rise = Mathf.SmoothStep(0, 1, (t - returnDelay + 1.3f) / 1.3f);
                angle = 86f * Mathf.SmoothStep(0, 1, t / .22f)
                    + 16f * Mathf.Sin(20 * t) * Mathf.Exp(-5f * t)
                    - rise * (14f + 3f * Mathf.Sin(8 * t));
                if (fold.RisingAt >= 0)
                    angle *= Mathf.SmoothStep(1, 0, (float)(Now - fold.RisingAt) / RiseTime);
            }
            else if (_flex > 0)
            {
                float t = Time.time - _touchedAt;
                if (t > .8f) _flex = 0;
                angle = _flex * 18f * Mathf.Sin(18 * t) * Mathf.Exp(-5 * t);
            }
            crossbar.localRotation = Quaternion.Euler(angle, 0, 0);
            lip.localRotation = Quaternion.Euler(0, 0, angle);
        }
    }
}
