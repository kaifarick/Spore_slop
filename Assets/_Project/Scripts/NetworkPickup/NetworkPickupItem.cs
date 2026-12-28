using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SporeSlop.NetworkPickup
{
    [RequireComponent(typeof(NetworkObject))]
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider), typeof(NetworkTransform))]
    public sealed class NetworkPickupItem : NetworkBehaviour
    {
        public const ulong NoHolder = ulong.MaxValue;
        public enum RequestResult : byte { None, PickedUp, AlreadyHeld, OutOfReach, Released, NotHolder, Thrown, StillMoving }

        [SerializeField, Min(0f)] float reach = 2f;
        [SerializeField] Vector3 carryOffset = new(0f, 1f, 0.55f);
        [SerializeField, Min(0f)] float throwSpeed = 6f;
        [SerializeField, Min(0f)] float throwLift = 2.5f;
        [SerializeField, Min(0.1f)] float resetDepth = 2f;

        Pose _restPose;
        readonly NetworkVariable<bool> _inFlight = new();
        Rigidbody _body;
        BoxCollider _collider;
        NetworkTransform _pose;
        public bool InFlight => _inFlight.Value;
        public ulong Holder { get; private set; } = NoHolder;
        public RequestResult LastResult { get; private set; }

        public override void OnNetworkSpawn()
        {
            if (!IsServer)
                return;
            _restPose = new Pose(transform.position, transform.rotation);
            _body = GetComponent<Rigidbody>();
            _collider = GetComponent<BoxCollider>();
            _pose = GetComponent<NetworkTransform>();
        }

        public override void OnNetworkObjectParentChanged(NetworkObject parent)
        {
            if (parent == null && Holder == NoHolder)
                return;
            Holder = parent == null ? NoHolder : parent.OwnerClientId;
            if (!IsServer)
                return;
            // Snap the NetworkTransform too, so interpolation cannot restore the previous parent's pose.
            if (parent != null)
                _pose.Teleport(carryOffset, Quaternion.identity, transform.localScale);
            else if (!InFlight)
                _pose.Teleport(_restPose.position, _restPose.rotation, transform.localScale);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestPickupRpc(RpcParams rpc = default)
        {
            ulong sender = rpc.Receive.SenderClientId;
            if (!NetworkManager.ConnectedClients.TryGetValue(sender, out var client) || client.PlayerObject == null)
                return;

            var result = RequestResult.AlreadyHeld;
            if (InFlight)
                result = RequestResult.StillMoving;
            else if (Holder == NoHolder)
            {
                Transform player = client.PlayerObject.transform;
                if ((player.position - transform.position).sqrMagnitude <= reach * reach)
                {
                    if (NetworkObject.TrySetParent(client.PlayerObject, false))
                        result = RequestResult.PickedUp;
                }
                else
                    result = RequestResult.OutOfReach;
            }
            ReplyRpc(result, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestThrowRpc(RpcParams rpc = default)
        {
            ulong sender = rpc.Receive.SenderClientId;
            if (!NetworkManager.ConnectedClients.TryGetValue(sender, out var client) || client.PlayerObject == null)
                return;

            var result = RequestResult.NotHolder;
            if (Holder == sender)
            {
                // Preserve the hand pose during this detach. Release and holder despawn return to the pad.
                Vector3 forward = client.PlayerObject.transform.forward;
                _inFlight.Value = true;
                if (NetworkObject.TryRemoveParent(true))
                {
                    _body.position = transform.position;
                    _body.rotation = transform.rotation;
                    _collider.enabled = true;
                    _body.isKinematic = false;
                    _body.interpolation = RigidbodyInterpolation.Interpolate;
                    _body.linearVelocity = forward * throwSpeed + Vector3.up * throwLift;
                    result = RequestResult.Thrown;
                }
                else
                    _inFlight.Value = false;
            }
            ReplyRpc(result, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || !InFlight)
                return;
            bool offPlatform = _body.position.y < _restPose.position.y - resetDepth;
            if (!offPlatform && !_body.IsSleeping())
                return;

            var landing = offPlatform ? _restPose : new Pose(_body.position, _body.rotation);
            _body.interpolation = RigidbodyInterpolation.None;
            _body.isKinematic = true;
            _collider.enabled = false;
            _pose.Teleport(landing.position, landing.rotation, transform.localScale);
            _inFlight.Value = false;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestReleaseRpc(RpcParams rpc = default)
        {
            ulong sender = rpc.Receive.SenderClientId;
            if (!NetworkManager.ConnectedClients.ContainsKey(sender))
                return;
            bool released = Holder == sender && NetworkObject.TryRemoveParent(false);
            ReplyRpc(released ? RequestResult.Released : RequestResult.NotHolder,
                RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        void ReplyRpc(RequestResult result, RpcParams rpc = default)
        {
            LastResult = result;
            if (result == RequestResult.PickedUp && IsClient)
                NetworkManager.GetComponent<PickupSession>().LocalProfile.RecordFirstPickup();
        }
    }
}
