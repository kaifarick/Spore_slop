using UnityEngine;
using UnityEngine.InputSystem;
using static SporeSlop.UI.PlaytestUI;

namespace SporeSlop.UI
{
    internal sealed class ControlsPanel
    {
        readonly RectTransform _panel;
        public bool Open => _panel.gameObject.activeSelf;

        public ControlsPanel(Transform root)
        {
            _panel = Box(root, "Controls", 0, 0, 824, 416, Ink);
            var layer = _panel.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = 50;
            Box(_panel, "Rim", 0, 206, 824, 4, Gold);
            Label(_panel, "Управление", -200, 164, 362, 30, Color.white, TextAnchor.MiddleLeft);
            Label(_panel, "F1 / Esc    Закрыть", 200, 164, 362, 18, Mint, TextAnchor.MiddleRight);
            Column(-380, "ДВИЖЕНИЕ И ПРЕДМЕТЫ",
                ("WASD / стрелки", "Двигаться"), ("Мышь", "Осмотреться"),
                ("Л. Shift / Пробел", "Бежать / прыгнуть"), ("E", "Взять, поймать, отпустить"),
                ("E у споры", "Поглотить"),
                ("ЛКМ / Enter", "Бросить предмет"), ("Q", "Выпить сок плода"),
                ("Esc / ЛКМ", "Курсор / вернуться"),
                ("C / V", "Чих / хвост-пружина"));
            Column(18, "ГНЕЗДО И РОДОСЛОВНАЯ",
                ("F", "Пригласить или принять"), ("G", "Отказаться / назад"),
                ("B", "Осмотреть яйца"), ("Z / X", "Листать яйца"),
                ("Y", "Переродиться"), ("L", "Родословная"),
                ("U / I", "Открыть ветвь родителя"), ("Backspace / Tab", "Назад / архив"),
                ("F2", "Сытость и мутации"));
            _panel.gameObject.SetActive(false);
        }

        void Column(float x, string title, params (string key, string action)[] rows)
        {
            Label(_panel, title, x + 188, 111, 376, 17, Gold, TextAnchor.MiddleLeft);
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 73 - 30 * i;
                Label(_panel, rows[i].key, x + 70, y, 140, 17, Mint, TextAnchor.MiddleLeft);
                Label(_panel, rows[i].action, x + 259, y, 242, 17, Color.white, TextAnchor.MiddleLeft);
            }
        }

        public void Tick(Keyboard keys, bool blocked)
        {
            if (blocked || (Open && keys?.escapeKey.wasPressedThisFrame == true))
                _panel.gameObject.SetActive(false);
            else if (keys?.f1Key.wasPressedThisFrame == true)
                _panel.gameObject.SetActive(!Open);
            if (Open) Fit(_panel);
        }
    }
}
