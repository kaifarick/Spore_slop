using System.Collections.Generic;
using SporeSlop.Genetics;
using SporeSlop.NetworkPlay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SporeSlop.UI
{
    // Private, read-only view. Navigation follows one path so a wide family never needs
    // an exponentially growing number of widgets. Both branches remain reachable.
    internal sealed class LineagePanel
    {
        const int VisibleGenerations = 32;
        readonly Stack<Lineage> _path = new();
        readonly UnityEngine.UI.Text _template;
        readonly RectTransform _panel;
        readonly UnityEngine.UI.Text _caption, _first, _second, _focus, _route, _footer, _empty;
        readonly RectTransform _branches;
        readonly UnityEngine.UI.Text _timeline;
        readonly UnityEngine.UI.Text _birth;
        NetworkGenes _local;
        Lineage _root;
        CreatureProfile _profile;
        static readonly Color Ink = new(.08f, .14f, .15f, .98f);
        static readonly Color Slate = new(.16f, .25f, .25f);
        static readonly Color Gold = new(1f, .81f, .51f);
        int _archive;
        Lineage _selected, _active;
        public bool Open => _panel.gameObject.activeSelf;

        public LineagePanel(UnityEngine.UI.Text template, CreatureProfile profile)
        {
            _profile = profile;
            _template = template;
            _panel = Box(template.transform.parent, "Lineage", 0, 0, 600, 346, Ink);
            Box(_panel, "Rim", 0, 171, 600, 4, Gold);
            _caption = Label(_panel, "Title", 141, 20, Gold);
            _branches = Box(_panel, "Parents", 0, 64, 548, 90, Color.clear);
            _first = Card("FirstParent", -141, () => Follow(_selected.First));
            _second = Card("SecondParent", 141, () => Follow(_selected.Second));
            Box(_branches, "Bridge", 0, -44, 284, 2, Gold);
            Box(_branches, "Stem", 0, -53, 2, 18, Gold);
            Box(_branches, "Left", -141, -39, 2, 10, Gold);
            Box(_branches, "Right", 141, -39, 2, 10, Gold);
            _empty = Label(_panel, "Founder", 64, 19, Color.white);
            var focus = Box(_panel, "Individual", 0, -32, 400, 68, new Color(.26f, .30f, .24f));
            _focus = Label(focus, "Identity", 0, 20, Gold);
            _route = Label(_panel, "Path", -90, 16, Color.white);
            // The header, cards and active body stay pinned to the panel's upper edge.
            foreach (RectTransform item in _panel)
            {
                item.anchorMin = item.anchorMax = new Vector2(.5f, 1);
                item.anchoredPosition -= new Vector2(0, _panel.sizeDelta.y * .5f);
            }
            _footer = Label(_panel, "Controls", -138, 16, new Color(.79f, .90f, .84f));
            _footer.rectTransform.anchorMin = _footer.rectTransform.anchorMax = new Vector2(.5f, 0);
            _footer.rectTransform.anchoredPosition = new Vector2(0, 35);
            _timeline = Label(_panel, "Generations", -105, 16, new Color(.8f, .9f, .86f));
            _timeline.rectTransform.sizeDelta = new Vector2(576, 115);
            _birth = Label(_panel, "At birth", 0, 16, Gold);
            var born = _birth.rectTransform;
            born.anchorMin = born.anchorMax = born.pivot = new Vector2(.5f, 1);
            born.anchoredPosition = new Vector2(0, -282);
            _panel.gameObject.SetActive(false);
        }

        static RectTransform Box(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var box = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var rect = (RectTransform)box.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
            var image = box.GetComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        UnityEngine.UI.Text Label(RectTransform parent, string name, float y, int size, Color tint)
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Text));
            var text = item.GetComponent<UnityEngine.UI.Text>();
            var rect = text.rectTransform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(parent.sizeDelta.x - 12, 62);
            rect.anchoredPosition = new Vector2(0, y);
            text.font = _template.font;
            text.fontSize = size;
            text.color = tint;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        UnityEngine.UI.Text Card(string name, float x, UnityEngine.Events.UnityAction onClick)
        {
            var card = Box(_branches, name, x, 0, 266, 70, Slate);
            var image = card.GetComponent<UnityEngine.UI.Image>();
            image.raycastTarget = true;
            var button = card.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            return Label(card, "Name", 0, 18, Color.white);
        }

        int _minutes = -1;
        double _extension = -1;

        public void Bind(CreatureProfile profile, bool close)
        {
            if (_profile == profile && !close) return;
            _profile = profile;
            _path.Clear();
            _panel.gameObject.SetActive(false);
        }

        public void Tick(Keyboard keys, NetworkGenes local)
        {
            _local = local;
            if (_profile.Active == null)
                return;
            if (keys?.lKey.wasPressedThisFrame == true || (Open && keys?.escapeKey.wasPressedThisFrame == true))
            {
                _panel.gameObject.SetActive(!Open);
                if (Open) SelectLine(0);
                return;
            }
            if (!Open) return;
            if (_active.Id != _profile.Active.Family.Id) SelectLine(0);
            else if (_archive == 0 && _path.Count == 0 &&
                     (_minutes != (int)(_profile.Active.AgeSeconds / 60) || _extension != _profile.Active.ExtensionSeconds))
                ShowAge();
            if (keys == null) return;
            if (keys.tabKey.wasPressedThisFrame)
                SelectLine((_archive + 1) % (_profile.History.Count + 1));
            else if (keys.backspaceKey.wasPressedThisFrame && _path.Count > 0)
            {
                _selected = _path.Pop();
                Render();
            }
            else if (keys.uKey.wasPressedThisFrame) Follow(_selected.First);
            else if (keys.iKey.wasPressedThisFrame) Follow(_selected.Second);
        }

        void SelectLine(int archive)
        {
            _archive = archive;
            _active = _profile.Active.Family;
            _root = archive == 0 ? _active : _profile.History[_profile.History.Count - archive];
            _selected = _root;
            _path.Clear();
            Render();
        }

        void Follow(Lineage parent)
        {
            if (parent == null || _path.Count + 1 >= VisibleGenerations) return;
            _path.Push(_selected);
            _selected = parent;
            Render();
        }

        static string Name(Lineage person) => $"Плюх {NetworkGenes.Short(person.Id)}   ·   Поколение {person.Generation}";

        // The sender is always the first parent. Following that edge gives this player's
        // actual succession, including the descendants of a selected older individual.
        void ShowSuccession()
        {
            var chain = new List<Lineage>(VisibleGenerations);
            for (var node = _root; node != null && chain.Count < VisibleGenerations; node = node.First)
                chain.Add(node);
            int extra = chain.Count == 1 ? 0 : 30 + 22 * ((chain.Count + 7) / 8);
            float traits = 0;
            bool show = _archive == 0 && _path.Count == 0 && _local && _local.CreatureId == _selected.Id &&
                _local.BirthTraits != null;
            _birth.gameObject.SetActive(show);
            if (show)
            {
                var list = _local.BirthTraits;
                string names = list.Length == 0 ? "Без видимых мутаций" : string.Join("  ·  ", list);
                _birth.text = $"При рождении   ·   {_local.FormName}   ·   {names}";
                traits = Mathf.Ceil(_birth.preferredHeight) + 10;
                _birth.rectTransform.sizeDelta = new Vector2(588, traits);
            }
            _timeline.rectTransform.anchoredPosition = new Vector2(0, -105 - traits / 2);
            _panel.sizeDelta = new Vector2(600, 346 + extra + traits);
            PlaytestUI.Fit(_panel);
            _timeline.gameObject.SetActive(extra > 0);
            if (extra == 0) return;
            var text = new System.Text.StringBuilder("Линия Плюхов   ·   от старших к младшим");
            for (int i = 0; i < chain.Count; i++)
            {
                var node = chain[chain.Count - i - 1];
                text.Append(i % 8 == 0 ? "\n" : "   ·   ");
                string code = NetworkGenes.Short(node.Id);
                text.Append(node == _selected ? $"<color=#FFCF82><b>{code}</b></color>" : code);
            }
            _timeline.text = text.ToString();
        }

        void ShowAge()
        {
            var body = _profile.Active;
            _minutes = (int)(body.AgeSeconds / 60);
            _extension = body.ExtensionSeconds;
            string bonus = _extension > 0 ? $"   ·   Сок +{_extension / 60:0} мин" : "";
            _route.text = $"Возраст {_minutes} мин   ·   Природный срок {body.Longevity.NaturalSeconds / 60} мин{bonus}";
        }

        void Render()
        {
            ShowSuccession();
            _caption.text = _archive == 0 ? "МОЯ РОДОСЛОВНАЯ" :
                $"АРХИВ    ·    ЛИНИЯ {_archive} ИЗ {_profile.History.Count}";
            bool limit = _path.Count + 1 >= VisibleGenerations;
            bool parents = !limit && _selected.First != null;
            _branches.gameObject.SetActive(parents);
            _empty.gameObject.SetActive(!parents);
            if (parents)
            {
                _first.text = $"<color=#FFCF82>U    Первый родитель</color>\n{Name(_selected.First)}";
                _second.text = $"<color=#FFCF82>I    Второй родитель</color>\n{Name(_selected.Second)}";
            }
            else _empty.text = _selected.First == null
                ? "Основатель линии\nНет известных предков"
                : $"Глубина просмотра   ·   {VisibleGenerations} поколения";
            _focus.text = (_path.Count > 0 ? "Предок" : _archive == 0 ? "Сейчас играете" : "Последний Плюх линии")
                + "\n" + Name(_selected);
            _route.text = _path.Count > 0 ? $"Потомок   ·   {Name(_path.Peek())}" :
                "Линия завершена";
            if (_archive == 0 && _path.Count == 0) ShowAge();
            _footer.text = (_path.Count > 0 ? "Backspace   Назад      " : "") +
                (_profile.History.Count > 0 ? "Tab   Сменить линию      " : "") + "L   Закрыть";
        }
    }
}
