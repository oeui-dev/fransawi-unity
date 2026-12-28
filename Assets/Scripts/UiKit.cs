using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L7it
{
    // The panels the systems need are built from code, the way the HUD already is: no prefab to
    // lose, no scene to wire. One font, the same one the world signs use.
    public static class UiKit
    {
        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        public static Canvas NewCanvas(string name, int order)
        {
            var go = new GameObject(name);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920f, 1080f);
            s.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color, bool raycast = false)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            if (color.a > 0f)
            {
                var img = go.AddComponent<Image>();
                img.color = color;
                img.raycastTarget = raycast;
            }
            return rt;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject("label");
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var t = go.AddComponent<Text>();
            t.font = Sign.Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button Btn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var rt = Panel(parent, "btn", anchor, anchor, pos, size, new Color(0.07f, 0.08f, 0.09f, 0.90f), true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = rt.GetComponent<Image>();
            var colors = b.colors;
            colors.highlightedColor = new Color(0.18f, 0.22f, 0.24f, 1f);
            colors.pressedColor = new Color(0.26f, 0.21f, 0.10f, 1f);
            colors.disabledColor = new Color(0.10f, 0.10f, 0.10f, 0.55f);
            b.colors = colors;
            if (action != null) b.onClick.AddListener(action);
            var t = Label(rt, label, 26, new Color(0.96f, 0.95f, 0.90f), TextAnchor.MiddleCenter, FontStyle.Bold);
            t.raycastTarget = false;
            return b;
        }

        // Greyed out, not hidden: the player has to see what he cannot say yet.
        public static void Grey(Button b, bool grey)
        {
            if (b == null) return;
            var img = b.GetComponent<Image>();
            if (img != null) img.color = grey ? new Color(0.10f, 0.10f, 0.11f, 0.72f) : new Color(0.07f, 0.08f, 0.09f, 0.90f);
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.color = grey ? new Color(0.52f, 0.50f, 0.46f, 1f) : new Color(0.96f, 0.95f, 0.90f, 1f);
            b.interactable = !grey;
        }
    }
}
