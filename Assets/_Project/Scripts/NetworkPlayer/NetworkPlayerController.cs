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
        PlayerInteraction _interaction;
        LedgeRescue _rescue;
        readonly NetworkVariable<Vector3> _lip = new();
        readonly NetworkVariable<LedgePhase> _ledge = new();
        readonly NetworkVariable<RescueOffer> _offer = new(default, NetworkVariableReadPermission.Owner);
        readonly NetworkVariable<bool> _heavy = new(false, NetworkVariableReadPermission.Owner);
        float _hintCheck;
        NetworkPlayerView _view;
        Vector2 _lastDirection;
        bool _lastSprint;

        public override void OnNetworkSpawn()
        {
            _movement = GetComponent<PlayerMovement>();
            _input = GetComponent<LocalPlayerInput>();
            _grab = GetComponent<PlayerGrab>();
            _rescue = GetComponent<LedgeRescue>();
            _interaction = GetComponent<PlayerInteraction>();
            _interaction.enabled = IsServer;
            _grab.enabled = IsServer;

            GetComponent<CharacterController>().enabled = IsServer;
            _movement.enabled = IsServer;
            GetComponent<PlayerAnimation>().enabled = IsServer;
            if (IsServer)
            {
                _movement.Impact += ImpactRpc;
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
            _rescue.Interrupt();
            if (IsServer)
            {
                _movement.Impact -= ImpactRpc;
                _grab.ForceRelease();
            }
            if (_view == null)
                return;
            _view.Unbind();
            _input.GrabRequested -= SendGrab;
            _input.LocomotionRequested -= SendInput;
            _input.enabled = false;
            _view = null;
        }

        void LateUpdate()
        {
            if (!IsSpawned)
                return;
            if (IsServer)
            {
                _lip.Value = _rescue.Lip;
                _ledge.Value = _rescue.Phase;
                _heavy.Value = _rescue.IsHeavy;
                if (Time.time >= _hintCheck)
                {
                    _hintCheck = Time.time + 0.08f;
                    var target = _interaction.FindRescueTarget(_rescue);
                    _offer.Value = target == null ? RescueOffer.None :
                        _rescue.NeedsBrace(target) ? RescueOffer.Brace : RescueOffer.Pull;
                }
            }
            else
            {
                _rescue.Lip = _lip.Value;
                _rescue.SetPhase(_ledge.Value);
                if (IsLocalPlayer)
                    _rescue.IsHeavy = _heavy.Value;
            }
            if (IsLocalPlayer)
                _rescue.Offer = _offer.Value;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void ToggleHeavyRpc()
        {
            if (_rescue.Phase != LedgePhase.Free)
                return;
            _rescue.IsHeavy = !_rescue.IsHeavy;
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        void ImpactRpc(ImpactKind kind, Vector3 direction, float strength)
        {
            GetComponentInChildren<LocomotionBalance>()?.ReactToImpact(kind, direction, strength);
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
