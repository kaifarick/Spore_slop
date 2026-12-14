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
        internal event System.Action<PlayerGrab> HolderChanged;
        internal PlayerGrab Holder
        {
            get => _holder;
            set
            {
                _holder = value;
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

        void OnDisable()
        {
            if (WaistCarry != null && Holder != null)
                Holder.ForceRelease();
        }
    }
}
