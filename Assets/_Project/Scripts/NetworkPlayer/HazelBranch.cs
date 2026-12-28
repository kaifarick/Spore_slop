using SporeSlop.Interaction;
using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // The trigger stays rooted. Only the flexible stem and its crown move.
    [DisallowMultipleComponent, RequireComponent(typeof(CapsuleCollider))]
    public sealed class HazelBranch : NetworkBehaviour
    {
        [SerializeField] Transform stem, crown, fruit;
        [SerializeField] AudioSource leaves;
        [SerializeField] AudioClip rustle, snap;
        [SerializeField, Min(.1f)] float ripenSeconds = 1.15f;
        [SerializeField, Min(.1f)] float runSpeed = 5f, stoneSpeed = .85f, strikeSpeed = 2.8f;
        [SerializeField, Min(.05f)] float shakeInterval = .46f;
        [SerializeField, Range(0, 40)] float bendDegrees = 21f;

        // Negative means that this slot is already represented by a physical nut.
        readonly NetworkVariable<double> _planted = new(-1);
        SaltOrchard _orchard;
        Vector3 _impulse;
        float _hitTime, _nextTouch;
        Renderer _canopy;
        internal Vector3 CrownCentre
        {
            get
            {
                if (!_canopy) _canopy = crown.GetComponent<Renderer>();
                return _canopy ? _canopy.bounds.center : crown.position;
            }
        }
        public bool Growing => _planted.Value >= 0;
        public bool Ripe => IsSpawned && Growing && NetworkManager.ServerTime.Time >= _planted.Value + ripenSeconds;
        public bool CanShake => IsServer && Ripe;
        public float Bend => Quaternion.Angle(Quaternion.identity, stem.localRotation);

        public override void OnNetworkSpawn()
        {
            _orchard = GetComponentInParent<SaltOrchard>();
            if (IsServer) Sprout();
            _planted.OnValueChanged += Display;
            Display(_planted.Value, _planted.Value);
        }

        public override void OnNetworkDespawn() => _planted.OnValueChanged -= Display;

        internal void Sprout()
        {
            _planted.Value = NetworkManager.ServerTime.Time;
            _nextTouch = 0;
        }

        void Display(double previous, double current)
        {
            fruit.gameObject.SetActive(Growing);
            if (!Growing) return;
            _impulse = Vector3.zero;
            stem.localRotation = crown.localRotation = Quaternion.identity;
            Grow();
        }

        void Grow()
        {
            float t = (float)(NetworkManager.ServerTime.Time - _planted.Value) / ripenSeconds;
            fruit.localScale = Vector3.one * Mathf.SmoothStep(.15f, 1f, t);
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (Growing && fruit.localScale.x < 1f) Grow();
            if (_impulse == Vector3.zero) return;
            float t = Time.time - _hitTime;
            if (t >= 1.4f)
            {
                _impulse = Vector3.zero;
                stem.localRotation = crown.localRotation = Quaternion.identity;
                return;
            }
            // The broad leaves follow the stem with a slight delay and a softer rebound.
            float Spring(float time, float frequency) =>
                Mathf.Sin(frequency * time) * Mathf.Exp(-4f * time) * 1.42f;
            Vector3 axis = transform.InverseTransformDirection(Vector3.Cross(Vector3.up, _impulse));
            float amplitude = _impulse.magnitude * bendDegrees;
            stem.localRotation = Quaternion.AngleAxis(amplitude * Spring(t, 15f), axis);
            crown.localRotation = Quaternion.AngleAxis(.76f * amplitude * Spring(Mathf.Max(0, t - .055f), 19f), axis);
        }

        internal bool Shake(PlayerGrab player)
        {
            if (!CanShake || !player.TryGetComponent(out PlayerMovement mover) || !mover.CanAssist ||
                mover.HandContact || player.Held) return false;
            Vector3 pull = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up);
            if (pull.sqrMagnitude < .01f) pull = -(mover.Facing * Vector3.forward);
            Strike(pull.normalized, 1f, .75f, player.GetComponent<NetworkObject>().NetworkObjectId);
            return true;
        }

        internal void Gust(MutationActions actor)
        {
            if (IsSpawned && IsServer && actor.InGust(transform.position + Vector3.up * 1.35f))
                Strike(actor.Forward, 1.3f, 3.65f);
        }

        void OnTriggerEnter(Collider other)
        {
            if (!IsSpawned || !IsServer || NetworkManager.ShutdownInProgress || other.isTrigger) return;
            Vector3 velocity;
            float threshold;
            bool projectile = false;
            if (other is CharacterController player)
            {
                if (!player.TryGetComponent(out PlayerMovement mover) || !mover.CanAct) return;
                velocity = player.velocity;
                threshold = runSpeed;
            }
            else
            {
                var body = other.attachedRigidbody;
                if (!body || body.isKinematic) return;
                if (body.TryGetComponent<RollingStone>(out _)) threshold = stoneSpeed;
                else if (body.TryGetComponent(out Grabbable prop) && !prop.IsHeld && prop.WaistCarry == null)
                {
                    if (body.TryGetComponent(out SaltNut nut) && nut.Falling) return;
                    threshold = strikeSpeed;
                    projectile = true;
                }
                else return;
                velocity = body.linearVelocity;
            }

            var toward = Vector3.ProjectOnPlane(transform.position - other.bounds.center, Vector3.up);
            float speed = Vector3.Dot(velocity, toward.normalized);
            // A tossed prop can hit the leaves vertically, including from a spring.
            if (projectile)
                speed = Mathf.Max(speed, Mathf.Abs(velocity.y) * .8f);
            if (speed < .45f) return;
            Vector3 direction = Vector3.ProjectOnPlane(velocity, Vector3.up).normalized;
            if (direction == Vector3.zero) direction = toward == Vector3.zero ? transform.forward : toward.normalized;
            float force = Mathf.Min(1.35f, speed / threshold);
            Strike(direction, force, 2.2f * force);
        }

        internal void Butt(Vector3 direction)
        {
            if (IsServer && IsSpawned) Strike(direction, 1.28f, 2.85f);
        }

        void Strike(Vector3 direction, float strength, float launch, ulong shaker = ulong.MaxValue)
        {
            bool harvest = strength >= 1f && Ripe &&
                _orchard.Release(this, fruit.position, direction * launch + Vector3.up * .65f);
            if (!harvest && Time.time < _nextTouch) return;
            _nextTouch = Time.time + shakeInterval;
            if (harvest) _planted.Value = -1;
            SwayRpc(direction * (.85f * strength), harvest, shaker);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void SwayRpc(Vector3 impulse, bool harvest, ulong shaker)
        {
            _impulse = impulse;
            _hitTime = Time.time;
            leaves.pitch = Mathf.Lerp(1.28f, .87f, impulse.magnitude);
            leaves.PlayOneShot(rustle, Mathf.Clamp01(impulse.magnitude + .1f));
            if (harvest) leaves.PlayOneShot(snap, .68f);
            if (shaker != ulong.MaxValue && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(shaker, out var actor))
                actor.GetComponentInChildren<LocomotionBalance>()?.ShakeBranch(transform.position + Vector3.up * 1.24f);
        }
    }
}
