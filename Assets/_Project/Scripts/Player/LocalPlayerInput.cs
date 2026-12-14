using UnityEngine;
using UnityEngine.InputSystem;

namespace SporeSlop.Player
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public class LocalPlayerInput : MonoBehaviour
    {
        [SerializeField] Key debugToggleKey = Key.R;

        InputSystem_Actions _actions;
        PlayerMovement _movement;
        PlayerGrab _grab;
        PlayerRagdoll _ragdoll;

        public event System.Action<Vector2, bool, bool> LocomotionRequested;

        public event System.Action<bool> GrabRequested;

        public Vector2 Look => isActiveAndEnabled ? _actions.Player.Look.ReadValue<Vector2>() : Vector2.zero;
        public bool IsGamepadLook => isActiveAndEnabled && _actions.Player.Look.activeControl?.device is Gamepad;

        void Awake()
        {
            _actions = new InputSystem_Actions();
            _movement = GetComponent<PlayerMovement>();
            _grab = GetComponent<PlayerGrab>();
            _ragdoll = GetComponent<PlayerRagdoll>();
        }

        void OnEnable() => _actions.Player.Enable();

        void OnDisable()
        {
            _actions.Player.Disable();
            if (LocomotionRequested != null)
                LocomotionRequested(Vector2.zero, false, false);
            else if (_movement != null)
                _movement.SetMoveInput(Vector2.zero, false);
        }

        void OnDestroy() => _actions.Dispose();

        void Update()
        {
            var actions = _actions.Player;
            if (LocomotionRequested != null)
                LocomotionRequested(actions.Move.ReadValue<Vector2>(), actions.Sprint.IsPressed(), actions.Jump.WasPressedThisFrame());
            else if (_movement != null && _movement.isActiveAndEnabled)
            {
                _movement.SetMoveInput(actions.Move.ReadValue<Vector2>(), actions.Sprint.IsPressed());
                if (actions.Jump.WasPressedThisFrame())
                    _movement.TryJump();
            }

            if (GrabRequested != null)
            {
                if (actions.Attack.WasPressedThisFrame())
                    GrabRequested(true);
                else if (actions.Interact.WasPressedThisFrame())
                    GrabRequested(false);
            }
            else if (_grab != null && _grab.isActiveAndEnabled)
            {
                if (_grab.Held != null && actions.Attack.WasPressedThisFrame())
                    _grab.Throw();
                else if (actions.Interact.WasPressedThisFrame())
                    _grab.Interact();
            }

            if (_ragdoll != null && _ragdoll.isActiveAndEnabled && Keyboard.current != null &&
                debugToggleKey != Key.None && Keyboard.current[debugToggleKey].wasPressedThisFrame)
                _ragdoll.ToggleRagdoll();
        }
    }
}
