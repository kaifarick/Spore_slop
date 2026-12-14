using SporeSlop.Player;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    [RequireComponent(typeof(CreatureVitals), typeof(PlayerMovement))]
    public sealed class NetworkPlayerVitals : NetworkBehaviour
    {
        readonly NetworkVariable<Vector3> _reserves = new(default, NetworkVariableReadPermission.Owner);
        CreatureVitals _vitals;
        PlayerMovement _movement;

        public override void OnNetworkSpawn()
        {
            _vitals = GetComponent<CreatureVitals>();
            _movement = GetComponent<PlayerMovement>();
            _vitals.enabled = IsServer;
            if (IsServer)
            {
                PublishReserves();
                NetworkManager.NetworkTickSystem.Tick += PublishReserves;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer)
                NetworkManager.NetworkTickSystem.Tick -= PublishReserves;
        }

        void PublishReserves() => _reserves.Value = new Vector3(_movement.CurrentStamina, _vitals.Satiety, _vitals.Health);
        public Vector3 ReadReserves() => _reserves.Value;

        public void AdjustSatiety(float amount)
        {
            if (amount != 0f)
                AdjustSatietyRpc(amount > 0f);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void AdjustSatietyRpc(bool increase) => _vitals.AdjustSatiety(increase ? 25f : -25f);
    }
}
