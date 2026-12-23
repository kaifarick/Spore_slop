using SporeSlop.Genetics;
using SporeSlop.NetworkPlay;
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
        RectTransform _lab;
        NetworkGenes _genes;
        UnityEngine.UI.Button _sneeze, _tail;
        UnityEngine.UI.Text _copyLabel;
        (int sneeze, int tail) _shown = (-1, -1);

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
            if (_open && _lab != null && _lab.gameObject.activeSelf)
            {
                if (!_genes || !_genes.CanTestMutations) _lab.gameObject.SetActive(false);
                else
                {
                    var counts = (_genes.MyCopies(MutationAction.Sneeze), _genes.MyCopies(MutationAction.SpringTail));
                    if (_shown != counts)
                    {
                        _shown = counts;
                        _sneeze.interactable = _shown.sneeze == 0;
                        _tail.interactable = _shown.tail == 0;
                        _copyLabel.text = $"Чих  {_shown.sneeze}/2       Хвост  {_shown.tail}/2";
                    }
                }
            }
            if (_open && weightLabel != null && _hud.RescueEnabled)
                weightLabel.text = _hud.IsHeavy ? "Вес  ·  Тяжёлый" : "Вес  ·  Обычный";
        }

        void SetOpen(bool open)
        {
            if (open && _hud.Vitals == null)
                return;

            if (open && weightLabel != null)
                ShowWeightRow(_hud.RescueEnabled);
            _open = open;
            if (panel != null)
                panel.SetActive(open);
            if (openHint != null)
                openHint.SetActive(!open);
            if (cameraInput != null)
                cameraInput.SetMenuOpen(open);

            if (open)
            {
                ShowMutationLab();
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

        void ShowMutationLab()
        {
            _genes = _hud.Vitals.GetComponent<NetworkGenes>();
            bool available = _genes != null && _genes.CanTestMutations;
            if (available && _lab == null)
            {
                _lab = PlaytestUI.Box(panel.transform, "Mutation lab", 0, 0, 252, 114, PlaytestUI.Ink);
                _lab.anchorMin = _lab.anchorMax = _lab.pivot = new Vector2(.5f, 0);
                _lab.anchoredPosition = new Vector2(0, -120);
                PlaytestUI.Label(_lab, "Мои активные копии", 0, 94, 244, 16, PlaytestUI.Mint);
                _copyLabel = PlaytestUI.Label(_lab, "", 0, 69, 244, 17, Color.white);
                _sneeze = Button("Grant sneeze", "+ Чих   C", -59, MutationAction.Sneeze);
                _tail = Button("Grant tail", "+ Хвост   V", 59, MutationAction.SpringTail);
            }
            if (_lab != null) _lab.gameObject.SetActive(available);

            UnityEngine.UI.Button Button(string id, string label, float x, MutationAction action)
            {
                var button = PlaytestUI.Action(_lab, id, x, 30, 112, 38, () =>
                {
                    if (_open && _genes != null && _genes.CanTestMutations) _genes.TestMutationRpc(action);
                });
                PlaytestUI.Label(button.transform, label, 0, 0, 108, 16, PlaytestUI.Gold);
                return button;
            }
        }

        void ShowWeightRow(bool visible)
        {
            var row = weightLabel.transform.parent.gameObject;
            if (row.activeSelf == visible)
                return;
            row.SetActive(visible);
            // The authored F2 controls are anchored to the bottom of the panel.
            var rect = (RectTransform)panel.transform;
            Vector2 offset = Vector2.up * (visible ? 40f : -40f);
            rect.sizeDelta += offset;
            foreach (RectTransform child in rect)
                if (child.gameObject != row)
                    child.anchoredPosition += offset;
        }

        public void ToggleHeavy()
        {
            if (_open && _hud.RescueEnabled && _hud.Vitals != null)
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
