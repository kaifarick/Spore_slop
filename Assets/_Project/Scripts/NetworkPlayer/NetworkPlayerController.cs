using SporeSlop.NetworkPickup;
using SporeSlop.Player;
using SporeSlop.PlayerCamera;
using Unity.Netcode;
using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    [DisallowMultipleComponent]
    public sealed class NetworkPlayerController : NetworkBehaviour
    {
        [SerializeField] Transform cameraTarget;
        PlayerMovement _movement;
        LocalPlayerInput _input;
        PlayerGrab _grab;
        NetworkPlayerView _view;
        Vector2 _lastDirection;
        bool _lastSprint;

        public override void OnNetworkSpawn()
        {
            _movement = GetComponent<PlayerMovement>();
            _input = GetComponent<LocalPlayerInput>();
            _grab = GetComponent<PlayerGrab>();
            GetComponent<PlayerInteraction>().enabled = IsServer;
            _grab.enabled = IsServer;

            GetComponent<CharacterController>().enabled = IsServer;
            _movement.enabled = IsServer;
            GetComponent<PlayerAnimation>().enabled = IsServer;
            if (IsServer)
            {
                var respawn = GetComponent<PlayerRespawn>();
                respawn.SetSpawnPoint(NetworkManager.GetComponent<PickupSession>().PlayerStart(OwnerClientId));
                respawn.enabled = true;
            }

            if (!IsLocalPlayer)
                return;

            _view = NetworkManager.GetComponent<NetworkPlayerView>();
            _view.Bind(_input, cameraTarget, transform.eulerAngles.y);
            GetComponent<CameraTargetLookYaw>().enabled = true;
            _input.LocomotionRequested += SendInput;
            _input.GrabRequested += SendGrab;
            _input.enabled = true;
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer)
                _grab.ForceRelease();
            if (_view == null)
                return;
            _view.Unbind();
            _input.GrabRequested -= SendGrab;
            _input.LocomotionRequested -= SendInput;
            _input.enabled = false;
            _view = null;
        }

        void SendGrab(bool throwHeld)
        {
            if (_view.AcceptsInput)
                GrabRpc(throwHeld);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void GrabRpc(bool throwHeld)
        {
            if (throwHeld)
                _grab.Throw();
            else
                _grab.Interact();
        }

        void SendInput(Vector2 move, bool sprint, bool jump)
        {
            if (!_view.AcceptsInput)
            {
                move = Vector2.zero;
                sprint = jump = false;
            }

            var direction = _view.WorldDirection(move);
            if ((direction - _lastDirection).sqrMagnitude < 0.0001f && sprint == _lastSprint && !jump)
                return;
            _lastDirection = direction;
            _lastSprint = sprint;
            MoveRpc(direction, sprint, jump);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void MoveRpc(Vector2 direction, bool sprint, bool jump)
        {
            if (!float.IsFinite(direction.x) || !float.IsFinite(direction.y))
                return;
            _movement.SetWorldMoveInput(Vector2.ClampMagnitude(direction, 1f), sprint);
            if (jump)
                _movement.TryJump();
        }
    }
}
