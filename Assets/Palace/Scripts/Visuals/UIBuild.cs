using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Small helpers for creating uGUI objects from code.
    public static class UIBuild
    {
        public const int UILayer = 5;

        public static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            return Rect(name, parent, size, position, new Vector2(0.5f, 0.5f));
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UILayer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            return rt;
        }

        // Gives something that animates every frame (arrows, water, flying cards) its own canvas.
        public static void OwnCanvas(GameObject go)
        {
            if (!go.TryGetComponent(out Canvas _)) go.AddComponent<Canvas>();
        }

        // A rect that fills its parent, optionally inset by a margin.
        public static RectTransform Stretch(string name, Transform parent, float inset = 0f)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image Image(string name, Transform parent, Sprite sprite, Color color, Vector2 size, Vector2 position)
        {
            var img = Rect(name, parent, size, position).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Image StretchImage(string name, Transform parent, Sprite sprite, Color color, float inset = 0f)
        {
            var img = Stretch(name, parent, inset).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        // Always outline text through here. TextMeshPro crashes if it's outlined while hidden, unless its renderer has been asked for first.
        public static void Outline(TextMeshProUGUI text, float width, Color32 colour)
        {
            _ = text.canvasRenderer;
            text.outlineWidth = width;
            text.outlineColor = colour;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, string text, float fontSize, Color color,
            Vector2 size, Vector2 position, TextAlignmentOptions alignment, TMP_FontAsset font = null, bool bold = false,
            bool uiText = true)
        {
            var tmp = Rect(name, parent, size, position).gameObject.AddComponent<TextMeshProUGUI>();
            if (font == null) font = UIKit.Font; // one lettering everywhere
            if (font == null && TMP_Settings.instance != null) font = TMP_Settings.defaultFontAsset;
            if (font != null) tmp.font = font;
            // UI text is scaled (Settings > Text size). Card indices are not.
            tmp.text = uiText ? Loc.T(text) : text;
            tmp.fontSize = fontSize;
            if (uiText) Fit(tmp, fontSize, size);
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            // Truncate hides a line that's too tall, which made big titles vanish, so let text draw past its box.
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return tmp;
        }

        // Labels shrink, never grow, so their text always fits the box.
        public static void Fit(TextMeshProUGUI tmp, float baseSize, Vector2 box)
        {
            float scale = Application.isPlaying ? GameSettings.TextScale : 1f;
            if (baseSize < 26f) baseSize += (26f - baseSize) * 0.5f; // the small print was too small on a phone
            tmp.fontSize = baseSize * scale;
            if (box.x <= 0f || box.y <= 0f) return; // stretched boxes are sized later; keep the fixed size

            // Every label shrinks to stay inside its box (in every language), but never grows.
            float lineHeight = baseSize * scale * 1.3f;
            if (box.y < lineHeight) tmp.rectTransform.sizeDelta = new Vector2(box.x, lineHeight);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMax = baseSize * scale;
            tmp.fontSizeMin = baseSize * 0.45f; // (only reached when the text would otherwise spill out)
        }

        public static void SetActive(Component c, bool active)
        {
            if (c != null && c.gameObject.activeSelf != active) c.gameObject.SetActive(active);
        }
    }
}
