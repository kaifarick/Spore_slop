using SporeSlop.Player;
using UnityEngine;

namespace SporeSlop.UI
{
    public class PlayerVitalsHUD : MonoBehaviour
    {
        [SerializeField] PlayerMovement player;
        [SerializeField] RectTransform fill;
        [SerializeField] RectTransform satietyFill;
        [SerializeField] RectTransform healthFill;
        [SerializeField] UnityEngine.UI.Text ledgeHint;
        [SerializeField] UnityEngine.UI.Text nestHint;
        LedgeRescue _rescue;

        System.Func<Vector3> _readReserves;
        System.Action<float> _adjustSatiety;
        System.Action _toggleHeavy;
        System.Func<string> _mutationHint;
        System.Func<string> _nestHint;
        System.Func<string> _age;
        UnityEngine.UI.Text _ageLabel;
        RectTransform _ageBacking;

        public CreatureVitals Vitals { get; private set; }
        internal RectTransform NestPanel => (RectTransform)nestHint.transform.parent;
        internal RectTransform ActionPanel => (RectTransform)ledgeHint.transform.parent;

        void Awake()
        {
            if (player != null)
                Vitals = player.GetComponent<CreatureVitals>();
        }

        public void Bind(PlayerMovement target, System.Func<Vector3> readReserves,
            System.Action<float> adjustSatiety, System.Action toggleHeavy = null,
            System.Func<string> mutationHint = null, System.Func<string> nestMessage = null, System.Func<string> readAge = null)
        {
            player = target;
            _rescue = target != null ? target.GetComponent<LedgeRescue>() : null;
            Vitals = target != null ? target.GetComponent<CreatureVitals>() : null;
            _readReserves = readReserves;
            _adjustSatiety = adjustSatiety;
            _toggleHeavy = toggleHeavy;
            _mutationHint = mutationHint;
            _nestHint = nestMessage;
            _age = readAge;
            if (_ageLabel == null && _age != null && ledgeHint != null)
            {
                var backing = new GameObject("Lifetime backing", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                _ageBacking = (RectTransform)backing.transform;
                _ageBacking.SetParent(transform, false);
                _ageBacking.pivot = _ageBacking.anchorMin = _ageBacking.anchorMax = Vector2.zero;
                _ageBacking.anchoredPosition = new Vector2(28, 104);
                var image = backing.GetComponent<UnityEngine.UI.Image>();
                image.color = new Color(.07f, .12f, .13f, .9f);
                image.raycastTarget = false;
                _ageLabel = Instantiate(ledgeHint, transform, false);
                _ageLabel.name = "Lifetime";
                _ageLabel.alignment = TextAnchor.MiddleLeft;
                _ageLabel.fontSize = 17;
                _ageLabel.raycastTarget = false;
                var rect = _ageLabel.rectTransform;
                rect.pivot = rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.anchoredPosition = new Vector2(36, 104);
                rect.sizeDelta = new Vector2(218, 30);
            }
        }

        internal bool RescueEnabled => _rescue != null && _rescue.isActiveAndEnabled;
        internal bool IsHeavy => RescueEnabled && _rescue.IsHeavy;
        internal void ToggleHeavy() => _toggleHeavy?.Invoke();

        public void AdjustSatiety(float amount)
        {
            if (_adjustSatiety != null)
                _adjustSatiety(amount);
            else if (Vitals != null)
                Vitals.AdjustSatiety(amount);
        }

        void LateUpdate()
        {
            var reserves = _readReserves != null ? _readReserves() : new Vector3(
                player != null ? player.CurrentStamina : 0f,
                Vitals != null ? Vitals.Satiety : 0f,
                Vitals != null ? Vitals.Health : 0f);
            SetFill(fill, reserves.x, player != null ? player.MaxStamina : 0f);
            SetFill(satietyFill, reserves.y, Vitals != null ? Vitals.MaxSatiety : 0f);
            SetFill(healthFill, reserves.z, Vitals != null ? Vitals.MaxHealth : 0f);
            UpdateLedgeHint();
            if (_ageLabel != null)
            {
                string age = _age?.Invoke() ?? "";
                if (_ageLabel.text != age)
                {
                    _ageLabel.text = age;
                    float h = age.Length == 0 ? 0 : Mathf.Ceil(_ageLabel.preferredHeight) + 10;
                    _ageLabel.rectTransform.sizeDelta = new Vector2(218, h);
                    _ageBacking.sizeDelta = new Vector2(234, h);
                }
            }
            if (nestHint != null)
            {
                string message = _nestHint?.Invoke();
                var panel = nestHint.transform.parent.gameObject;
                if (panel.activeSelf != (message != null))
                    panel.SetActive(message != null);
                if (message != null)
                    nestHint.text = message;
            }
        }

        void UpdateLedgeHint()
        {
            if (ledgeHint == null)
                return;
            string text = !RescueEnabled ? _mutationHint?.Invoke() : _rescue.Phase switch
            {
                LedgePhase.Teetering => "Шаг назад или прыжок!",
                LedgePhase.Slipping or LedgePhase.Hanging => "Зови на помощь!",
                LedgePhase.Bracing => "Тяни! Двигайся от края",
                LedgePhase.Straining => "Тянешь напарника вниз!",
                LedgePhase.Free when _rescue.Offer == RescueOffer.Brace => "Тяжёлый!  E, затем от края",
                LedgePhase.Free when _rescue.Offer == RescueOffer.Pull => "E  ·  Вытянуть напарника",
                LedgePhase.Free => _mutationHint?.Invoke(),
                _ => null
            };
            var panel = ledgeHint.transform.parent.gameObject;
            if (panel.activeSelf != (text != null))
                panel.SetActive(text != null);
            if (text != null)
                ledgeHint.text = text;
        }

        static void SetFill(RectTransform bar, float value, float maximum)
        {
            if (bar == null)
                return;
            float fraction = maximum > 0f ? Mathf.Clamp01(value / maximum) : 0f;
            if (Mathf.Approximately(fraction, 1f))
                fraction = 1f;
            Vector2 anchor = bar.anchorMax;
            if (anchor.x != fraction)
                bar.anchorMax = new Vector2(fraction, anchor.y);
        }
    }
}
