using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.SteamSpike
{
    [RequireComponent(typeof(NetworkObject))]
    public sealed class SteamSpikeCounter : NetworkBehaviour
    {
        readonly NetworkVariable<int> _value = new(0, NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        public int Value => _value.Value;

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void IncrementRpc(RpcParams rpcParams = default)
        {
            if (IsServer && IsSpawned && NetworkManager.ConnectedClients.ContainsKey(rpcParams.Receive.SenderClientId))
                _value.Value++;
        }
    }
}
