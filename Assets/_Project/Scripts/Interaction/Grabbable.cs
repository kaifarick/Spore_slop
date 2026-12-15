using SporeSlop.Player;
using UnityEngine;

namespace SporeSlop.Interaction
{
    /// <summary>
    /// Capability marker: this entity can be targeted for grab interactions.
    /// </summary>
    [DisallowMultipleComponent]
    public class Grabbable : MonoBehaviour
    {
        public Rigidbody Body { get; private set; }
        public Collider[] Colliders { get; private set; }
        public bool IsHeld => Holder != null;
        PlayerGrab _holder;
        PlayerGrab _thrower;
        bool _inFlight;
        internal event System.Action<PlayerGrab> HolderChanged;
        internal PlayerGrab Holder
        {
            get => _holder;
            set
            {
                _holder = value;
                _inFlight = false;
                _thrower = null;
                HolderChanged?.Invoke(value);
            }
        }
        internal RagdollWaistCarry WaistCarry { get; set; }

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            if (Body == null)
                Body = GetComponentInParent<Rigidbody>();

            Colliders = GetComponentsInChildren<Collider>();
        }

        internal void MarkThrown(PlayerGrab thrower)
        {
            _thrower = thrower;
            _inFlight = true;
        }

        void OnCollisionEnter(Collision collision)
        {
            // The release point can overlap the thrower's capsule. The first other solid
            // contact ends the pass, even if it is the floor or the thrower has disconnected.
            if (!_inFlight || (_thrower != null && collision.transform == _thrower.transform))
                return;
            _inFlight = false;
            _thrower = null;
            if (collision.contactCount == 0 || !collision.collider.TryGetComponent(out PlayerMovement player))
                return;

            Vector3 normal = collision.GetContact(0).normal;
            float speed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal));
            Vector3 direction = Vector3.ProjectOnPlane(-normal, Vector3.up).normalized;
            player.HitByProp(direction, speed);
        }

        void OnDisable()
        {
            _inFlight = false;
            _thrower = null;
            if (WaistCarry != null && Holder != null)
                Holder.ForceRelease();
        }
    }
}
