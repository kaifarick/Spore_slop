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
        LedgeRescue _rescue;

        System.Func<Vector3> _readReserves;
        System.Action<float> _adjustSatiety;
        System.Action _toggleHeavy;

        public CreatureVitals Vitals { get; private set; }

        void Awake()
        {
            if (player != null)
                Vitals = player.GetComponent<CreatureVitals>();
        }

        public void Bind(PlayerMovement target, System.Func<Vector3> readReserves,
            System.Action<float> adjustSatiety, System.Action toggleHeavy = null)
        {
            player = target;
            _rescue = target != null ? target.GetComponent<LedgeRescue>() : null;
            Vitals = target != null ? target.GetComponent<CreatureVitals>() : null;
            _readReserves = readReserves;
            _adjustSatiety = adjustSatiety;
            _toggleHeavy = toggleHeavy;
        }

        internal bool IsHeavy => _rescue != null && _rescue.IsHeavy;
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
        }

        void UpdateLedgeHint()
        {
            if (ledgeHint == null)
                return;
            string text = _rescue == null ? null : _rescue.Phase switch
            {
                LedgePhase.Teetering => "Шаг назад или прыжок!",
                LedgePhase.Slipping or LedgePhase.Hanging => "Зови на помощь!",
                LedgePhase.Bracing => "Тяни! Двигайся от края",
                LedgePhase.Straining => "Тянешь напарника вниз!",
                LedgePhase.Free when _rescue.Offer == RescueOffer.Brace => "Тяжёлый!  E, затем от края",
                LedgePhase.Free when _rescue.Offer == RescueOffer.Pull => "E  ·  Вытянуть напарника",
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
