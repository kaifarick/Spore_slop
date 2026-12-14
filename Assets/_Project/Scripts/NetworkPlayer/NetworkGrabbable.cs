using SporeSlop.Interaction;
using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    [RequireComponent(typeof(Grabbable))]
    public sealed class NetworkGrabbable : NetworkBehaviour
    {
        public const ulong NoHolder = ulong.MaxValue;
        readonly NetworkVariable<ulong> _holder = new(NoHolder);
        Grabbable _prop;
        public ulong HolderClientId => _holder.Value;

        public override void OnNetworkSpawn()
        {
            _prop = GetComponent<Grabbable>();
            if (IsServer)
                _prop.HolderChanged += PublishHolder;
            else
            {
                _holder.OnValueChanged += UpdateReplicaColliders;
                UpdateReplicaColliders(NoHolder, _holder.Value);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer)
                _prop.HolderChanged -= PublishHolder;
            else
                _holder.OnValueChanged -= UpdateReplicaColliders;
        }

        void PublishHolder(PlayerGrab holder) =>
            _holder.Value = holder != null ? holder.GetComponent<NetworkObject>().OwnerClientId : NoHolder;

        void UpdateReplicaColliders(ulong previous, ulong holder)
        {
            foreach (var col in _prop.Colliders)
                col.enabled = holder == NoHolder;
        }
    }
}
