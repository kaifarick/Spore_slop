using UnityEngine;
using UnityEngine.InputSystem;
using static SporeSlop.UI.PlaytestUI;

namespace SporeSlop.UI
{
    internal sealed class ControlsPanel
    {
        readonly RectTransform _panel;
        public bool Open => _panel.gameObject.activeSelf;

        public ControlsPanel(Transform root, bool activeMutations, bool persistent)
        {
            _panel = Box(root, "Controls", 0, 0, 824, 416, Ink);
            var layer = _panel.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = 50;
            Box(_panel, "Rim", 0, 206, 824, 4, Gold);
            Label(_panel, "Управление", -200, 164, 362, 30, Color.white, TextAnchor.MiddleLeft);
            Label(_panel, "Esc    Курсор     ·     F1 / Esc    Закрыть", 200, 164, 362, 18, Mint, TextAnchor.MiddleRight);
            Column(-380, "ДВИЖЕНИЕ И ПРЕДМЕТЫ",
                ("WASD / стрелки", "Идти, упереться в валун"), ("Мышь", "Осмотреться"),
                ("Л. Shift / Пробел", "Бежать / прыгнуть"), ("E", "Взять / поймать / отпустить"),
                ("E у растения", "Тряхнуть / поглотить спору"),
                ("E с орехом", "Угостить краба"),
                ("ЛКМ / Enter", "Бросить предмет"), ("Q", "Еда / сок / яйцо в гнездо"),
                ("T", "Предложить плечи / сесть"),
                ("E у торца", "Повернуть / нести вдвоём"),
                activeMutations ? ("C / V", "Чих / хвост-пружина") : ("На глине", "Тормозить против хода"));
            Column(18, "ГНЕЗДО И РОДОСЛОВНАЯ",
                ("Q с материалом", "Выбрать место / положить"),
                ("F рядом", "Зачатие / согласиться"), ("G", "Назад / снять готовность"),
                ("B у гнезда", "Выбрать / изменить яйцо"), ("Z / X", "Листать яйца"),
                ("Y при выборе", "Готов к общему финалу"), ("L", "Родословная"),
                ("U / I", "Открыть ветвь родителя"), ("Backspace / Tab", "Назад / архив"),
                ("N", "Где гнездо / как собрать"),
                ("F2", activeMutations && !persistent ? "Сытость и мутации" : "Настроить сытость"));
            _panel.gameObject.SetActive(false);
        }

        void Column(float x, string title, params (string key, string action)[] rows)
        {
            Label(_panel, title, x + 188, 111, 376, 17, Gold, TextAnchor.MiddleLeft);
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 73 - 28 * i;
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
