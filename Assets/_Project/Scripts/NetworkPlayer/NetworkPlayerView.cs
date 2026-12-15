using SporeSlop.Player;
using SporeSlop.PlayerCamera;
using SporeSlop.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SporeSlop.NetworkPlay
{
    public sealed class NetworkPlayerView : MonoBehaviour
    {
        [SerializeField] CinemachineCamera followCamera;
        [SerializeField] PlayerCameraInput look;
        [SerializeField] Camera output;
        [SerializeField] PlayerVitalsHUD hud;
        CheatPanel _cheats;
        bool _panelWasOpen;
        bool _cursorFree;

        public bool AcceptsInput => Application.isFocused && !_cursorFree && !_cheats.IsOpen;

        public void Bind(LocalPlayerInput input, Transform target, float heading)
        {
            var reserves = input.GetComponent<NetworkPlayerVitals>();
            hud.Bind(input.GetComponent<PlayerMovement>(), reserves.ReadReserves, reserves.AdjustSatiety,
                input.GetComponent<NetworkPlayerController>().ToggleHeavyRpc);
            _cheats = hud.GetComponent<CheatPanel>();
            _panelWasOpen = false;
            hud.gameObject.SetActive(true);
            followCamera.Follow = target;
            look.BindPlayer(input);
            look.SetMenuOpen(false);
            look.enabled = true;
            look.PanTilt.PanAxis.Value = heading;
            _cursorFree = false;
        }

        public void Unbind()
        {
            hud.gameObject.SetActive(false);
            hud.Bind(null, null, null);
            look.enabled = false;
            look.BindPlayer(null);
            followCamera.Follow = null;
        }

        public Vector2 WorldDirection(Vector2 move)
        {
            var direction = Quaternion.Euler(0, output.transform.eulerAngles.y, 0) * new Vector3(move.x, 0, move.y);
            return new Vector2(direction.x, direction.z);
        }

        void Update()
        {
            if (!look.enabled || !Application.isFocused)
                return;
            if (_panelWasOpen != _cheats.IsOpen)
            {
                _panelWasOpen = _cheats.IsOpen;
                look.SetMenuOpen(_cursorFree || _panelWasOpen);
                return;
            }
            if (_panelWasOpen)
                return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                _cursorFree = true;
            else if (_cursorFree && Mouse.current?.leftButton.wasPressedThisFrame == true)
                _cursorFree = false;
            else
                return;

            look.SetMenuOpen(_cursorFree);
        }
    }
}
