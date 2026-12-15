using SporeSlop.Player;
using SporeSlop.PlayerCamera;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SporeSlop.UI
{
    [RequireComponent(typeof(PlayerVitalsHUD))]
    [DefaultExecutionOrder(-100)]
    public class CheatPanel : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] GameObject openHint;
        [SerializeField] PlayerCameraInput cameraInput;
        [SerializeField] UnityEngine.UI.Text weightLabel;
        PlayerVitalsHUD _hud;
        LocalPlayerInput _suspendedInput;
        bool _open;

        public bool IsOpen => _open;

        void Awake() => _hud = GetComponent<PlayerVitalsHUD>();

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (keyboard.f2Key.wasPressedThisFrame)
                SetOpen(!_open);
            else if (_open && keyboard.escapeKey.wasPressedThisFrame)
                SetOpen(false);
            if (_open && weightLabel != null)
                weightLabel.text = _hud.IsHeavy ? "Вес  ·  Тяжёлый" : "Вес  ·  Обычный";
        }

        void SetOpen(bool open)
        {
            if (open && _hud.Vitals == null)
                return;

            _open = open;
            if (panel != null)
                panel.SetActive(open);
            if (openHint != null)
                openHint.SetActive(!open);
            if (cameraInput != null)
                cameraInput.SetMenuOpen(open);

            if (open)
            {
                var input = _hud.Vitals.GetComponent<LocalPlayerInput>();
                if (input != null && input.enabled)
                {
                    _suspendedInput = input;
                    input.enabled = false;
                }
            }
            else if (_suspendedInput != null)
            {
                _suspendedInput.enabled = true;
                _suspendedInput = null;
            }
        }

        public void ToggleHeavy()
        {
            if (_open && _hud.Vitals != null)
                _hud.ToggleHeavy();
        }

        public void AdjustSatiety(float amount)
        {
            if (_open && _hud.Vitals != null)
                _hud.AdjustSatiety(amount);
        }

        void OnDisable()
        {
            if (_open)
                SetOpen(false);
        }
    }
}
