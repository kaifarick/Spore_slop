using SporeSlop.Genetics;
using SporeSlop.NetworkPlay;
using SporeSlop.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static SporeSlop.UI.PlaytestUI;

namespace SporeSlop.UI
{
    // Local phenotype workbench. No network session, profile or random inheritance.
    public sealed class PlyukhDebug : MonoBehaviour
    {
        [SerializeField] NetworkGenes rulesSource;
        [SerializeField] PlayerMovement player;
        [SerializeField] Camera view;
        [SerializeField] RectTransform canvas;

        DiploidGenome _rules;
        PlyukhAppearance _appearance;
        PlayerGrab _grab;
        MutationActions _actions;
        LocalPlayerInput _input;
        RectTransform _panel;
        Text _model, _stats, _cost;
        Text[] _labels;
        CreatureForm[] _choices;
        Button[] _forms;
        int[] _levels;
        float _growth = 1;
        float _yaw = 198, _pitch = 12, _distance = 4;
        readonly System.Random _draw = new();

        void Start()
        {
            _rules = rulesSource.CreateRules();
            _appearance = player.GetComponentInChildren<PlyukhAppearance>();
            _grab = player.GetComponent<PlayerGrab>();
            _actions = player.GetComponent<MutationActions>();
            _input = player.GetComponent<LocalPlayerInput>();
            _input.GrabRequested += Interact;
            player.GetComponent<CreatureVitals>().enabled = false;
            player.SetCameraTransform(view.transform);
            _levels = new int[_rules.Loci.Count];
            _labels = new Text[_levels.Length];
            BuildPanel();
            ChangeForm(0);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnDestroy()
        {
            if (_input != null) _input.GrabRequested -= Interact;
        }

        void Interact(bool throwing)
        {
            if (!_grab.isActiveAndEnabled) return;
            if (!throwing) _grab.Interact();
            else if (!OverPanel() || Keyboard.current?.enterKey.wasPressedThisFrame == true) _grab.Throw();
        }

        bool OverPanel() => _panel.gameObject.activeSelf && Mouse.current != null &&
            RectTransformUtility.RectangleContainsScreenPoint(_panel, Mouse.current.position.ReadValue());

        void BuildPanel()
        {
            _panel = Box(canvas, "Mutation panel", 0, 0, 346, 680, Ink);
            _panel.anchorMin = _panel.anchorMax = _panel.pivot = new Vector2(0, .5f);
            _panel.anchoredPosition = new Vector2(14, 0);
            Box(_panel, "Rim", 0, 338, 346, 4, Gold);
            _model = Label(_panel, "", 0, 301, 310, 24, Color.white, TextAnchor.MiddleLeft);
            _choices = _appearance.SelectableForms();
            _forms = new Button[_choices.Length];
            for (int i = 0; i < _forms.Length; i++)
            {
                int index = i;
                float step = 314f / _forms.Length;
                var card = _forms[i] = Action(_panel, "Preview " + _choices[i].id,
                    (i + .5f) * step - 157, 241, step - 5, 58, () => ChangeForm(index));
                var photo = Box(card.transform, "Portrait", 0, 0, 52, 52, Color.clear)
                    .gameObject.AddComponent<RawImage>();
                photo.texture = _choices[i].portrait;
                photo.raycastTarget = false;
            }
            float y = 188;
            foreach (bool proportions in new[] { false, true })
            {
                Label(_panel, proportions ? "ПРОПОРЦИИ     −2 … +2" : "МУТАЦИИ", 0, y, 310, 16, Mint, TextAnchor.MiddleLeft);
                for (int i = 0; i < _levels.Length; i++)
                {
                    int index = i;
                    var locus = _rules.Loci[i];
                    if ((locus.Dimension != Proportion.None) != proportions) continue;
                    y -= 29;
                    if (!proportions)
                    {
                        var toggle = Action(_panel, locus.Id, 0, y, 310, 26, () => Change(index, 1 - _levels[index]));
                        _labels[i] = Label(toggle.transform, "", 0, 0, 284, 17, Color.white, TextAnchor.MiddleLeft);
                    }
                    else
                    {
                        _labels[i] = Label(_panel, "", -51, y, 208, 17, Color.white, TextAnchor.MiddleLeft);
                        var minus = Action(_panel, locus.Id + " minus", 81, y, 46, 30, () => Change(index, _levels[index] - 1));
                        var plus = Action(_panel, locus.Id + " plus", 132, y, 46, 30, () => Change(index, _levels[index] + 1));
                        Label(minus.transform, "−", 0, 0, 42, 21, Color.white);
                        Label(plus.transform, "+", 0, 0, 42, 21, Color.white);
                    }
                }
                y -= 30;
            }
            var random = Action(_panel, "Random traits", -80, -198, 150, 36, Randomize);
            Label(random.transform, "Случайные", 0, 0, 144, 18, Gold);
            var reset = Action(_panel, "Clear traits", 80, -198, 150, 36, ResetTraits);
            Label(reset.transform, "Сбросить", 0, 0, 144, 18, Color.white);
            _stats = Label(_panel, "", 0, -244, 320, 16, Mint);
            _cost = Label(_panel, "", 0, -269, 320, 16, Mint);
            Label(_panel, $"1–{_choices.Length}   Основа     Tab   Скрыть панель", 0, -309, 320, 16, Color.white);
            var hint = Box(canvas, "Lab keys", 0, 0, 566, 86, Ink);
            hint.anchorMin = hint.anchorMax = hint.pivot = new Vector2(1, 0);
            hint.anchoredPosition = new Vector2(-14, 14);
            Label(hint, "C   Чих      V   Хвост-пружина      V → E → C   Подача", 0, 25, 550, 17, Gold);
            Label(hint, "ПКМ   Обзор     Колесо   Зум     WASD · Shift · Пробел", 0, 0, 550, 17, Color.white);
            Label(hint, "E   Взять / отпустить    ЛКМ / Enter   Бросить    R   Упасть    Tab   Меню", 0, -25, 552, 16, Mint);
        }

        void ChangeForm(int index)
        {
            var form = _choices[index];
            _appearance.BindForm(form.id, _rules);
            _model.text = $"Основа   /   {form.displayName}";
            for (int i = 0; i < _forms.Length; i++)
                _forms[i].image.color = i == index ? Gold : Slate;
            Apply(false);
        }

        void Change(int index, int value)
        {
            value = Mathf.Clamp(value, -2, 2);
            if (_levels[index] == value) return;
            _levels[index] = value;
            Apply(true);
        }

        void ResetTraits()
        {
            System.Array.Clear(_levels, 0, _levels.Length);
            Apply(true);
        }

        void Randomize()
        {
            for (int i = 0; i < _levels.Length; i++)
                _levels[i] = _rules.Loci[i].Dimension == Proportion.None ? _draw.Next(2) : _draw.Next(-2, 3);
            Apply(true);
        }

        void Apply(bool animate)
        {
            ushort visible = 0, opposite = 0, strong = 0;
            for (int i = 0; i < _levels.Length; i++)
            {
                var locus = _rules.Loci[i];
                int level = _levels[i];
                ushort bit = _rules.VisibleBit(locus);
                if (level != 0) visible |= bit;
                if (level < 0) opposite |= bit;
                if (Mathf.Abs(level) == 2) strong |= bit;
                _labels[i].color = level == 0 ? Color.white : Gold;
                string neutral = locus.Dimension switch
                {
                    Proportion.ArmLength => "Лапы", Proportion.LegLength => "Ноги",
                    Proportion.HeadSize => "Голова", _ => "Корпус"
                };
                _labels[i].text = locus.Dimension == Proportion.None
                    ? (level == 0 ? "—    " : "+     ") + locus.DisplayName
                    : $"{level:+0;-0; 0}    {(level == 0 ? neutral : level > 0 ? locus.DisplayName : locus.OppositeName)}";
            }
            var expression = new BodyExpression(visible, opposite, strong);
            NetworkGenes.ApplyTraits(_rules.Resolve(expression), player, _grab);
            _growth = animate ? 0 : 1;
            _appearance.Show(_rules, expression, animate ? rulesSource.GrowthSeconds : 0);
            _stats.text = $"Бег {player.SprintSpeed:0.0}    Прыжок {player.JumpHeight:0.00}    Бросок {_grab.ThrowSpeed:0.0}";
            _cost.text = $"Расход {player.SprintDrain:0.0}/с    Отшатывание {player.StaggerDistance:0.00} м";
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys?.tabKey.wasPressedThisFrame == true) _panel.gameObject.SetActive(!_panel.gameObject.activeSelf);
            if (keys != null)
                for (int i = 0; i < Mathf.Min(9, _forms.Length); i++)
                    if (keys[Key.Digit1 + i].wasPressedThisFrame) ChangeForm(i);
            if (keys?.cKey.wasPressedThisFrame == true) _actions.TryUse(MutationAction.Sneeze);
            if (keys?.vKey.wasPressedThisFrame == true) _actions.TryUse(MutationAction.SpringTail);
            if (_growth >= 1) return;
            _growth = Mathf.Min(1, _growth + Time.deltaTime / rulesSource.GrowthSeconds);
            _appearance.Blend(Mathf.SmoothStep(0, 1, _growth));
        }

        void LateUpdate()
        {
            Fit(_panel);
            var mouse = Mouse.current;
            if (mouse != null && !OverPanel())
            {
                if (mouse.rightButton.isPressed)
                {
                    var delta = mouse.delta.ReadValue() * .2f;
                    _yaw += delta.x;
                    _pitch = Mathf.Clamp(_pitch - delta.y, -8, 70);
                }
                _distance = Mathf.Clamp(_distance - mouse.scroll.ReadValue().y * .35f, 1.8f, 10);
            }
            var rotation = Quaternion.Euler(_pitch, _yaw, 0);
            var center = player.transform.position + Vector3.up * .05f;
            float offset = _panel.gameObject.activeSelf ? .26f * _distance : 0;
            view.transform.SetPositionAndRotation(center - rotation * new Vector3(offset, 0, _distance), rotation);
        }
    }
}
