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
        ForageRoute _route;
        PlayerInteraction _interaction;
        NetworkPlayerVitals _reserves;
        LedgeRescue _rescue;
        readonly NetworkVariable<Vector3> _lip = new();
        readonly NetworkVariable<ulong> _pushTarget = new(ulong.MaxValue);
        readonly NetworkVariable<bool> _bracing = new();
        readonly NetworkVariable<LedgePhase> _ledge = new();
        readonly NetworkVariable<RescueOffer> _offer = new(default, NetworkVariableReadPermission.Owner);
        readonly NetworkVariable<bool> _heavy = new(false, NetworkVariableReadPermission.Owner);
        float _hintCheck;
        NetworkPlayerView _view;
        SandSurface _sand;
        LocomotionBalance _balance;
        Vector2 _lastDirection;
        bool _lastSprint;
        LocalMotionPreview _preview;
        Vector2 _pendingDirection;
        bool _pendingSprint;
        int _repeatTicks;
        uint _sent, _jump, _received, _receivedJump;

        public override void OnNetworkSpawn()
        {
            _sent = _jump = _received = _receivedJump = 0;
            _lastDirection = Vector2.zero;
            _lastSprint = false;
            _repeatTicks = 0;
            _movement = GetComponent<PlayerMovement>();
            _sand = NetworkManager.GetComponent<SandSurface>();
            _balance = GetComponentInChildren<LocomotionBalance>(true);
            if (_sand && _balance)
            {
                _balance.Stepped += _sand.Step;
                _balance.Landed += _sand.Land;
            }
            _input = GetComponent<LocalPlayerInput>();
            _grab = GetComponent<PlayerGrab>();
            _route = NetworkManager.GetComponent<ForageRoute>();
            _movement.Route = _route;
            if (_route && _route.Brook) _route.Brook.Track(transform);
            _rescue = GetComponent<LedgeRescue>();
            _interaction = GetComponent<PlayerInteraction>();
            _reserves = GetComponent<NetworkPlayerVitals>();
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

            if (!IsServer)
            {
                _preview = new LocalMotionPreview(_movement, cameraTarget);
                NetworkManager.NetworkTickSystem.Tick += RepeatInput;
            }
            _view = NetworkManager.GetComponent<NetworkPlayerView>();
            _view.Bind(_input, cameraTarget, transform.eulerAngles.y);
            GetComponent<CameraTargetLookYaw>().enabled = true;
            _input.LocomotionRequested += SendInput;
            _input.GrabRequested += SendGrab;
            _input.enabled = true;
        }

        public override void OnNetworkDespawn()
        {
            if (_sand && _balance)
            {
                _balance.Stepped -= _sand.Step;
                _balance.Landed -= _sand.Land;
            }
            if (_route && _route.Brook) _route.Brook.Forget(transform);
            _movement.Route = null;
            _movement.Pushing = _movement.Bracing = null;
            _preview?.Reset();
            if (_preview != null)
                NetworkManager.NetworkTickSystem.Tick -= RepeatInput;
            _preview = null;
            _rescue.Interrupt();
            if (IsServer)
            {
                _movement.Impact -= ImpactRpc;
                _grab.ForceRelease();
            }
            if (_view == null)
                return;
            _view.Unbind(_input);
            _input.GrabRequested -= SendGrab;
            _input.LocomotionRequested -= SendInput;
            _input.enabled = false;
            _view = null;
        }

        void Update()
        {
            if (IsSpawned && !IsServer)
            {
                ulong id = _pushTarget.Value;
                var stone = _movement.HandContact;
                if (!stone || stone.NetworkObjectId != id)
                    stone = id != ulong.MaxValue && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var target)
                        ? target.GetComponent<RollingStone>() : null;
                _movement.Pushing = _bracing.Value ? null : stone;
                _movement.Bracing = _bracing.Value ? stone : null;
            }
            if (_preview == null)
                return;
            if (_ledge.Value != LedgePhase.Free || _movement.HandContact || _grab.Log || _movement.Ride.Paired)
                _preview.Reset();
            else
                _preview.Tick();
        }

        void LateUpdate()
        {
            _preview?.RestoreGait();
            if (IsSpawned && IsServer)
            {
                var stone = _movement.HandContact;
                _pushTarget.Value = stone ? stone.NetworkObjectId : ulong.MaxValue;
                _bracing.Value = _movement.Bracing != null;
            }
            if (!IsSpawned || !_rescue.isActiveAndEnabled)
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
            if (!_rescue.isActiveAndEnabled || _rescue.Phase != LedgePhase.Free)
                return;
            _rescue.IsHeavy = !_rescue.IsHeavy;
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        void ImpactRpc(ImpactKind kind, Vector3 direction, float strength)
        {
            if (kind != ImpactKind.Startle) _preview?.Reset();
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
            _reserves.Activity();
            if (throwHeld)
                _grab.Throw();
            else if (!TryBankSeed())
                _grab.Interact();
        }

        bool TryBankSeed()
        {
            // Only the optional return experiment intercepts an ordinary E release.
            return _route != null && _route.isActiveAndEnabled && _route.Run != null &&
                   _grab.Held != null && _grab.isActiveAndEnabled && !_rescue.Busy &&
                   _route.Run.TryDeliver(_grab);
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
            RequestMove(direction, sprint, jump);
        }

        void RequestMove(Vector2 direction, bool sprint, bool jump)
        {
            if (_ledge.Value == LedgePhase.Free && !_grab.Log && !_movement.Ride.Paired)
                _preview?.Begin(direction, jump);
            _sent++;
            if (jump)
                _jump = _sent;
            MoveRpc(direction, sprint, _sent, _jump);
            if (!IsServer)
            {
                _pendingDirection = direction;
                _pendingSprint = sprint;
                _repeatTicks = 2;
            }
        }

        // A lost reliable packet can otherwise keep the old sprint active until retransmission.
        // Echo only the newest state for two ticks, independent of the reliable queue.
        void RepeatInput()
        {
            if (_repeatTicks == 0)
                return;
            _repeatTicks--;
            RepeatMoveRpc(_pendingDirection, _pendingSprint, _sent, _jump);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void MoveRpc(Vector2 direction, bool sprint, uint sequence, uint jump) =>
            ApplyMove(direction, sprint, sequence, jump);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner, Delivery = RpcDelivery.Unreliable)]
        void RepeatMoveRpc(Vector2 direction, bool sprint, uint sequence, uint jump) =>
            ApplyMove(direction, sprint, sequence, jump);

        void ApplyMove(Vector2 direction, bool sprint, uint sequence, uint jump)
        {
            if (unchecked((int)(sequence - _received)) <= 0 ||
                !float.IsFinite(direction.x) || !float.IsFinite(direction.y))
                return;
            _received = sequence;
            _reserves.Moving = direction.sqrMagnitude > .0001f;
            _reserves.Activity();
            _movement.SetWorldMoveInput(Vector2.ClampMagnitude(direction, 1f), sprint);
            // An overtaking direction update also carries the last jump edge.
            if (unchecked((int)(jump - _receivedJump)) > 0 && unchecked((int)(sequence - jump)) >= 0)
            {
                _receivedJump = jump;
                // Use the host's measured one-way estimate, never a timestamp supplied by the guest.
                float transit = IsLocalPlayer ? 0f :
                    NetworkManager.NetworkConfig.NetworkTransport.GetCurrentRtt(OwnerClientId) * 0.0005f;
                _movement.QueueJump(transit);
            }
        }
    }
}
