using UnityEngine;
using UnityEngine.UI;

namespace SporeSlop.UI
{
    internal static class PlaytestUI
    {
        public static readonly Color Ink = new(.055f, .117f, .13f, .98f);
        public static readonly Color Slate = new(.14f, .235f, .25f);
        public static readonly Color Gold = new(1f, .8f, .45f);
        public static readonly Color Mint = new(.69f, .84f, .8f);

        public static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
        }

        public static RectTransform Box(Transform parent, string name, float x, float y, float w, float h, Color fill)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            Place(rect, x, y, w, h);
            if (fill.a > 0)
                rect.gameObject.AddComponent<Image>().color = fill;
            return rect;
        }

        public static Text Label(Transform parent, string text, float x, float y, float w, int size, Color tint,
            TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rect = Box(parent, "Label", x, y, w, size * 1.6f, Color.clear);
            var label = rect.gameObject.AddComponent<Text>();
            label.raycastTarget = false;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.color = tint;
            label.alignment = align;
            label.text = text;
            return label;
        }

        public static Button Action(Transform parent, string name, float x, float y, float w, float h,
            UnityEngine.Events.UnityAction click)
        {
            var rect = Box(parent, name, x, y, w, h, Slate);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(click);
            return button;
        }

        public static void Fit(RectTransform panel)
        {
            var area = ((RectTransform)panel.parent).rect;
            panel.localScale = Vector3.one * Mathf.Min(1f, Mathf.Min((area.width - 24) / panel.sizeDelta.x,
                (area.height - 24) / panel.sizeDelta.y));
        }
    }
}
