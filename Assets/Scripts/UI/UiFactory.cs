using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BlockOut.UI
{
    /// <summary>
    /// Small helpers that build uGUI elements from code with one shared look, so the menu scene
    /// and the in-game HUD need no UI prefabs or imported fonts.
    /// </summary>
    public static class UiFactory
    {
        public static readonly Color PanelColor = new Color(0.16f, 0.12f, 0.09f, 0.88f);
        public static readonly Color ButtonColor = new Color(1f, 0.62f, 0.22f, 1f);
        public static readonly Color ButtonTextColor = new Color(0.2f, 0.12f, 0.05f, 1f);
        public static readonly Color TextColor = new Color(0.25f, 0.17f, 0.1f, 1f);
        public static readonly Color AccentColor = new Color(0.85f, 0.42f, 0.08f, 1f);
        public static readonly Color WarningColor = new Color(0.85f, 0.2f, 0.15f, 1f);

        private static Font font;
        public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        public static Canvas CreateCanvas(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        /// <summary>A rect that fills its parent; with a colour it also blocks clicks behind it.</summary>
        public static GameObject CreateFullScreen(Transform parent, string name, Color? color = null)
        {
            var go = color.HasValue
                ? new GameObject(name, typeof(RectTransform), typeof(Image))
                : new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            if (color.HasValue) go.GetComponent<Image>().color = color.Value;
            return go;
        }

        public static Image CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text CreateText(Transform parent, string name, int size, TextAnchor align, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.color = TextColor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Button CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick, out Text labelText, int fontSize = 24)
        {
            var go = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = ButtonColor;
            var button = go.GetComponent<Button>();
            if (onClick != null) button.onClick.AddListener(onClick);
            labelText = CreateText(go.transform, "Label", fontSize, TextAnchor.MiddleCenter, FontStyle.Bold);
            labelText.text = label;
            labelText.color = ButtonTextColor;
            var rt = labelText.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return button;
        }

        public static Button CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick, int fontSize = 24) =>
            CreateButton(parent, label, onClick, out _, fontSize);

        public static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        public static void Anchor(Component c, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size) =>
            Anchor((RectTransform)c.transform, anchor, pivot, position, size);
    }
}
