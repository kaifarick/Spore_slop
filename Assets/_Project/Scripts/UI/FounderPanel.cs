using SporeSlop.NetworkPlay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static SporeSlop.UI.PlaytestUI;

namespace SporeSlop.UI
{
    internal sealed class FounderPanel
    {
        readonly ProfileSession _profile;
        readonly RectTransform _panel;
        readonly Button[] _cards;
        readonly Text _title, _subtitle, _confirmLabel;
        readonly Button _confirm;
        readonly GameObject[] _lan;
        NetworkNest _nest;
        int _selected;

        public FounderPanel(ProfileSession profile, GameObject menu, Button host, Button join, InputField address)
        {
            _profile = profile;
            _panel = (RectTransform)menu.transform;
            Place(_panel, 0, 0, 876, 398);
            menu.GetComponent<Image>().color = Ink;
            Box(_panel, "Rim", 0, 197, 876, 4, Gold);
            _title = Label(_panel, "", -96, 153, 620, 30, Color.white, TextAnchor.MiddleLeft);
            Label(_panel, "БЕЗ СОХРАНЕНИЙ", 288, 153, 236, 16, Mint, TextAnchor.MiddleRight);
            _subtitle = Label(_panel, "", 0, 115, 812, 18, Mint, TextAnchor.MiddleLeft);
            _cards = new Button[profile.Forms.Length];
            float stride = 824f / _cards.Length;
            for (int i = 0; i < _cards.Length; i++)
            {
                int index = i;
                var form = profile.Forms[i];
                var card = _cards[i] = Action(_panel, "Founder " + form.id, (i - (_cards.Length - 1) * .5f) * stride,
                    -3, stride - 10, 184, () => Select(index));
                var photo = Box(card.transform, "Portrait", 0, 17, stride - 18, 142, Color.clear)
                    .gameObject.AddComponent<RawImage>();
                photo.texture = form.portrait;
                photo.raycastTarget = false;
                Label(card.transform, $"{i + 1}  {form.displayName}", 0, -72, stride - 14, 17, Color.white);
            }

            _panel.Find("Host address label").gameObject.SetActive(false);
            var ipLabel = Label(_panel, "IP", -74, -145, 44, 18, Mint).gameObject;
            _lan = new[] { host.gameObject, join.gameObject, ipLabel, address.gameObject };
            Place((RectTransform)address.transform, 54, -145, 202, 48);
            address.placeholder.GetComponent<Text>().text = "IP хоста";
            SetButton(host, -270, 272, "H   Создать забег", true);
            SetButton(join, 289, 234, "J   Подключиться", false);
            _confirm = Action(_panel, "Confirm founder", 0, -145, 340, 48, Confirm);
            _confirm.image.color = Gold;
            _confirmLabel = Label(_confirm.transform, "", 0, 0, 334, 20, Ink);
            Select(System.Array.FindIndex(profile.Forms, f => f.id == profile.NextFounder));
        }

        static void SetButton(Button button, int x, int w, string text, bool primary)
        {
            Place((RectTransform)button.transform, x, -145, w, 48);
            button.image.color = primary ? Gold : Slate;
            var label = button.GetComponentInChildren<Text>();
            label.text = text;
            label.fontSize = 20;
            label.color = primary ? Ink : Color.white;
        }

        void Select(int index)
        {
            if ((uint)index >= _cards.Length) return;
            _selected = index;
            if (_nest == null) _profile.SelectFounder(index);
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].image.color = i == index ? Gold : Slate;
                _cards[i].GetComponentInChildren<Text>().color = i == index ? Ink : Color.white;
            }
        }

        void Confirm()
        {
            if (_nest != null && _nest.Choice != 0) _nest.ChooseFounder(_selected);
        }

        public void Tick(Keyboard keys, NetworkNest nest)
        {
            Fit(_panel);
            bool died = nest != null;
            if (_nest != nest || _title.text.Length == 0 || _confirm.gameObject.activeSelf != died)
            {
                _nest = nest;
                foreach (var control in _lan) control.SetActive(!died);
                _confirm.gameObject.SetActive(died);
                if (!died) Select(_selected);
            }
            bool restart = died && nest.NewRun;
            _title.text = !died ? "Выбери Плюха" : restart ? "Стая погибла. Новый забег" : "Твой Плюх погиб";
            _subtitle.text = !died ? "Выбери мышью или цифрой. Можно играть одному или в компании до четырёх." :
                restart ? "Мир обновился. Каждый выбирает нового Плюха и начинает свою линию." :
                "Выбери нового Плюха, чтобы вернуться к стае в этом забеге.";
            _confirmLabel.text = restart ? "Enter   Начать новый забег" : "Enter   Вернуться в стаю";
            if (keys == null) return;
            for (int i = 0; i < Mathf.Min(9, _cards.Length); i++)
                if (keys[Key.Digit1 + i].wasPressedThisFrame) Select(i);
            if (died && keys.enterKey.wasPressedThisFrame) Confirm();
        }
    }
}
