using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SporeSlop.NetworkPickup
{
    [RequireComponent(typeof(NetworkObject), typeof(NetworkTransform))]
    public sealed class PickupMovement : NetworkBehaviour
    {
        [SerializeField, Min(0f)] float speed = 3f;
        [SerializeField, Min(0f)] float arenaHalfExtent = 3.6f;
        Vector2 _direction;

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void SetDirectionRpc(Vector2 input)
        {
            if (!float.IsFinite(input.x) || !float.IsFinite(input.y))
                return;
            _direction = Vector2.ClampMagnitude(input, 1f);
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || _direction == Vector2.zero)
                return;
            var forward = new Vector3(_direction.x, 0f, _direction.y);
            Vector3 next = transform.position + forward * (speed * Time.fixedDeltaTime);
            next.x = Mathf.Clamp(next.x, -arenaHalfExtent, arenaHalfExtent);
            next.z = Mathf.Clamp(next.z, -arenaHalfExtent, arenaHalfExtent);
            transform.SetPositionAndRotation(next, Quaternion.LookRotation(forward));
        }
    }
}
