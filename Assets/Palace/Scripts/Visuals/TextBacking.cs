using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    /// <summary>
    /// A dark rounded strip behind a line of text on the table, always just big enough for the words, so it reads
    /// clearly on every table design. Hidden while the text is hidden or empty.
    /// Its own file, named after the class, so Unity can find the script in built games.
    /// </summary>
    public sealed class TextBacking : MonoBehaviour
    {
        public static readonly Color Dark = new Color(0.03f, 0.02f, 0.02f, 0.8f);

        private TextMeshProUGUI text;
        private Image strip;
        private string fittedText;
        private float fittedSize;
        private Vector2 fittedBox;

        public static void Add(TextMeshProUGUI text)
        {
            if (text == null || text.GetComponent<TextBacking>() != null) return;
            var backing = text.gameObject.AddComponent<TextBacking>();
            backing.text = text;
            backing.strip = UIBuild.Image("TextBacking", text.transform.parent, FxSprites.Bubble, Dark, Vector2.zero, Vector2.zero);
            backing.strip.type = Image.Type.Sliced;
            backing.strip.pixelsPerUnitMultiplier = 1.5f;
            backing.strip.raycastTarget = false;
            backing.strip.transform.SetSiblingIndex(text.transform.GetSiblingIndex()); // just behind the words
        }

        private void OnEnable() => fittedText = null;
        private void OnDisable() { if (strip != null) strip.enabled = false; }
        private void OnDestroy() { if (strip != null) Destroy(strip.gameObject); }

        private void LateUpdate()
        {
            if (text == null || strip == null) return;
            var rt = text.rectTransform;
            strip.rectTransform.anchorMin = rt.anchorMin;
            strip.rectTransform.anchorMax = rt.anchorMax;
            if (fittedText != text.text || fittedSize != text.fontSize || fittedBox != rt.rect.size)
            {
                text.ForceMeshUpdate();
                fittedText = text.text;
                fittedSize = text.fontSize;
                fittedBox = rt.rect.size;
                strip.enabled = !string.IsNullOrEmpty(fittedText);
                strip.rectTransform.sizeDelta = (Vector2)text.textBounds.size + new Vector2(28f, 12f);
            }
            if (strip.enabled) strip.rectTransform.anchoredPosition = rt.anchoredPosition + (Vector2)text.textBounds.center;
        }
    }
}
