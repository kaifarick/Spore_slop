using SporeSlop.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SporeSlop.NetworkPlay
{
    // One small roster while preparing, a shared countdown, then a short dawn fade.
    internal sealed class FlockPanel : System.IDisposable
    {
        readonly NetworkPlayerView _view;
        readonly Text[] _rows = new Text[5];
        readonly NetworkGenes[] _shown = new NetworkGenes[5];
        readonly string[] _states = new string[5];
        RectTransform _box, _veil, _bar;
        Text _title, _action;
        Image _light;
        const float RevealAt = 1.94f, RecapSeconds = 7.8f;
        bool _sideChosen, _right;
        float _dawn, _changed;
        readonly int[] _pages = new int[5];
        int _lastCount = -1, _lastTotal, _lastSecond, _lastNumber;
        bool _lastReady;

        public FlockPanel(NetworkPlayerView view) => _view = view;
        public bool ShowingBirth => _dawn > Time.time;
        public void Changed() => _changed = Time.unscaledTime + 4f;

        public void Dawn()
        {
            _changed = 0;
            _sideChosen = false;
            _dawn = Time.time + RecapSeconds;
            System.Array.Fill(_pages, -1);
        }

        void Create()
        {
            _box = PlaytestUI.Box(_view.Hud.transform, "Flock", 0, 0, 296, 174, PlaytestUI.Ink);
            _box.GetComponent<Image>().raycastTarget = false;
            _box.pivot = _box.anchorMin = _box.anchorMax = Vector2.up;
            _box.anchoredPosition = new Vector2(26, -120);
            _box.SetAsFirstSibling();
            _bar = PlaytestUI.Box(_box, "Time remaining", 0, 0, 296, 4, PlaytestUI.Gold);
            _bar.GetComponent<Image>().raycastTarget = false;
            _bar.anchorMin = _bar.anchorMax = _bar.pivot = Vector2.up;
            Text Line(int y, int size, Color color)
            {
                var label = PlaytestUI.Label(_box, "", 0, y, 270, size, color, TextAnchor.MiddleLeft);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, 1);
                return label;
            }
            _title = Line(-20, 20, PlaytestUI.Gold);
            _title.fontStyle = FontStyle.Bold;
            for (int i = 1; i < _rows.Length; ++i) _rows[i] = Line(0, 17, Color.white);
            _action = Line(0, 16, PlaytestUI.Mint);
        }

        void Fade(float alpha)
        {
            if (alpha > 0 && !_veil)
            {
                _veil = PlaytestUI.Box(_view.Hud.transform, "Dawn", 0, 0, 0, 0, Color.white);
                _veil.anchorMin = Vector2.zero;
                _veil.anchorMax = Vector2.one;
                _light = _veil.GetComponent<Image>();
                _light.raycastTarget = false;
            }
            if (!_veil) return;
            _veil.gameObject.SetActive(alpha > 0);
            if (alpha > 0) _light.color = new Color(1f, .87f, .62f, alpha);
        }

        public void Draw(FlockState state, NetworkGenes local, bool atNest, double now)
        {
            float dawn = _dawn - Time.time;
            bool changed = _changed > Time.unscaledTime && state.Ready == 0;
            bool countdown = state.EndsAt > 0;
            float left = (float)(state.EndsAt - now);
            float age = RecapSeconds - dawn;
            Fade(dawn > 0 ? Mathf.SmoothStep(1, 0, age / .35f) :
                countdown ? Mathf.SmoothStep(0, 1, 1f - left / .36f) : 0f);

            if (!local || !_view.ShowClutches ||
                (!changed && dawn <= 0 && state.Ready == 0 && (!atNest || state.Total < 2)))
            {
                if (_box) _box.gameObject.SetActive(false);
                return;
            }
            if (!_box) Create();
            _box.gameObject.SetActive(true);
            if (dawn > 0 && !countdown && !changed)
            {
                DrawBirth(local, age);
                return;
            }
            bool showRoster = !changed;
            bool together = countdown && !_view.Hud.NestPanel.gameObject.activeSelf;
            _box.anchorMin = _box.anchorMax = _box.pivot = new Vector2(together ? .5f : 0f, 1);
            _box.anchoredPosition = new Vector2(together ? 0 : 26, -120);
            _title.alignment = _action.alignment = together ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            _bar.gameObject.SetActive(countdown);
            if (countdown) _bar.localScale = new Vector3(Mathf.Clamp01(left / state.Duration), 1, 1);
            int lines = 0, ready = 0;
            for (int mark = 1; mark < _rows.Length; mark++)
            {
                var actor = _view.Clutches[mark];
                var row = _rows[mark];
                bool show = showRoster && !countdown && actor;
                row.gameObject.SetActive(show);
                if (!show) continue;
                bool chosen = state.Chosen(mark);
                if (chosen) ready++;
                string status = chosen ? state.Present(mark) ? "готов" : "готов, вдали" :
                    state.HasEgg(mark) ? "яйцо в гнезде" : "ждём яйцо";
                if (_shown[mark] != actor || _states[mark] != status)
                {
                    _shown[mark] = actor;
                    _states[mark] = status;
                    row.rectTransform.sizeDelta = new Vector2(270, 27);
                    string who = actor == local ? "Вы" : $"Игрок {actor.OwnerClientId}";
                    row.text = $"<color=#{NestShells.Ink(mark)}>{who}</color>   ·   {status}";
                    row.color = chosen ? PlaytestUI.Mint : Color.white;
                }
                row.rectTransform.anchoredPosition = new Vector2(0, -49 - 24 * lines++);
            }

            int seconds = countdown ? Mathf.Max(1, Mathf.CeilToInt(left)) : 0;
            if (changed) _title.text = "Состав стаи изменился";
            else if (state.Total < 2) _title.text = "Вы остались одни";
            else if (_lastCount != ready || _lastTotal != state.Total || _lastSecond != seconds || !_lastReady)
                _title.text = countdown ? $"Смена поколения   ·   {seconds} с" : $"Готовы к финалу    {ready} / {state.Total}";
            _lastCount = ready;
            _lastTotal = state.Total;
            _lastSecond = seconds;
            _lastReady = showRoster;
            int number = local.Choice.Number;
            if (changed) _action.text = state.Total == 1 ? "Для перехода нужны двое" : "Подтвердите выбор заново";
            else if (countdown) _action.text = "Все готовы   ·   G   Отменить переход";
            else if (state.Total < 2) _action.text = "Для перехода нужны двое";
            else if (local.Prompt.Action is NestAction.Answer or NestAction.Waiting)
                _action.text = "Сначала решите с приглашением";
            else if (ready == state.Total) _action.text = "Все к гнезду   ·   G   Отмена";
            else if (number != 0)
            {
                if (_lastNumber != number) _action.text = $"Яйцо №{number}   ·   G   Снять готовность";
            }
            else if (local.StoredEggs == 0) _action.text = "Принесите своё яйцо в гнездо";
            else _action.text = atNest ? "Выберите яйцо и подтвердите" : "N   Найти гнездо";
            _lastNumber = _action.text.StartsWith("Яйцо №", System.StringComparison.Ordinal) ? number : 0;
            _action.rectTransform.anchoredPosition = new Vector2(0, -55 - lines * 24);
            _box.sizeDelta = new Vector2(296, 76 + lines * 24);
        }

        void DrawBirth(NetworkGenes local, float age)
        {
            // First leave the whole frame to the shells. Then show one line per
            // player, paging through long lists instead of covering the beach.
            if (age < RevealAt)
            {
                _box.gameObject.SetActive(false);
                return;
            }
            _lastReady = false;
            _lastNumber = 0;
            if (!_sideChosen)
            {
                // Choose once so the recap never chases the camera across the screen.
                int balance = 0;
                foreach (var other in _view.Clutches)
                {
                    if (!other || other == local) continue;
                    var p = _view.Output.WorldToViewportPoint(other.transform.position + Vector3.up * .55f);
                    if (p.z > 0 && p.x >= 0 && p.x <= 1)
                        balance += p.x < .32f ? 1 : p.x > .68f ? -1 : 0;
                }
                _right = balance > 0;
                _sideChosen = true;
            }
            if (_view.Hud.NestPanel.gameObject.activeSelf) _right = false;
            _box.anchorMin = _box.anchorMax = _box.pivot = _right ? Vector2.one : Vector2.up;
            _box.anchoredPosition = new Vector2(_right ? -26 : 26, -120);
            _bar.gameObject.SetActive(false);
            _title.alignment = _action.alignment = TextAnchor.MiddleLeft;
            _title.text = "Новое поколение";
            _action.text = "L   Мои признаки и родословная";
            int lines = 0;
            for (int mark = 1; mark < _rows.Length; ++mark)
            {
                var actor = _view.Clutches[mark];
                var row = _rows[mark];
                bool show = actor && actor.BirthTraits != null && age >= RevealAt + (mark - 1) * .13f;
                row.gameObject.SetActive(show);
                if (!show) continue;
                var traits = actor.BirthTraits;
                int page = traits.Length == 0 ? 0 : Mathf.Min(traits.Length - 1, (int)((age - RevealAt) / 1.9f));
                if (_pages[mark] != page || _shown[mark] != actor)
                {
                    _shown[mark] = actor;
                    _states[mark] = null;
                    _pages[mark] = page;
                    string who = actor == local ? "Вы" : $"Игрок {actor.OwnerClientId}";
                    string visible = traits.Length == 0 ? "Без видимых мутаций" : traits[page];
                    if (traits.Length > 1) visible += $"   <size=14>{page + 1}/{traits.Length}</size>";
                    row.text = $"<color=#{NestShells.Ink(mark)}><b>{who}   ·   {actor.FormName}</b></color>\n{visible}";
                    row.rectTransform.sizeDelta = new Vector2(270, 46);
                    row.color = Color.white;
                }
                row.rectTransform.anchoredPosition = new Vector2(0, -61 - 48 * lines++);
            }
            _action.rectTransform.anchoredPosition = new Vector2(0, -54 - lines * 48);
            _box.sizeDelta = new Vector2(296, 75 + lines * 48);
        }

        public void Dispose()
        {
            if (_box) Object.Destroy(_box.gameObject);
            if (_veil) Object.Destroy(_veil.gameObject);
        }
    }
}
