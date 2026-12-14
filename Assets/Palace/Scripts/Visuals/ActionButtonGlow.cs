using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    /// <summary>
    /// The big action button in the corner (PLAY, END TURN, PICK UP PILE...): it pops in when it appears and glows
    /// softly while it waits, so it's hard to miss. With animations off it just shows a steady glow.
    /// </summary>
    public sealed class ActionButtonGlow : MonoBehaviour
    {
        private Color colour = new Color(1f, 0.82f, 0.35f, 1f);
        private Image glow;
        private float shownAt;

        public static void Add(Button button, Color colour)
        {
            if (button == null) return;
            var g = button.gameObject.AddComponent<ActionButtonGlow>();
            g.colour = colour;
            g.MakeGlow();
            g.Sync();
        }

        private void MakeGlow()
        {
            if (glow != null || transform.parent == null) return;
            var rt = (RectTransform)transform;
            glow = UIBuild.Image(name + " Glow", transform.parent, FxSprites.Dot, new Color(colour.r, colour.g, colour.b, 0f),
                rt.sizeDelta + new Vector2(170f, 130f), Vector2.zero);
            var g = glow.rectTransform;
            g.anchorMin = rt.anchorMin;
            g.anchorMax = rt.anchorMax;
            g.pivot = new Vector2(0.5f, 0.5f);
            g.anchoredPosition = rt.anchoredPosition + new Vector2((0.5f - rt.pivot.x) * rt.sizeDelta.x, (0.5f - rt.pivot.y) * rt.sizeDelta.y);
            glow.transform.SetSiblingIndex(transform.GetSiblingIndex()); // just behind the button
        }

        private void Sync()
        {
            if (glow != null) glow.gameObject.SetActive(isActiveAndEnabled);
        }

        private void OnEnable()
        {
            shownAt = Time.unscaledTime;
            Sync();
        }

        private void OnDisable()
        {
            transform.localScale = Vector3.one;
            Sync();
        }

        private void OnDestroy()
        {
            if (glow != null) Destroy(glow.gameObject);
        }

        private void Update()
        {
            if (glow == null) return;
            float t = Time.unscaledTime - shownAt;
            if (!UIMotion.Enabled)
            {
                transform.localScale = Vector3.one;
                glow.color = new Color(colour.r, colour.g, colour.b, 0.5f);
                return;
            }
            const float pop = 0.35f;
            float wave = 0.5f + 0.5f * Mathf.Sin(t * 4.2f);
            float scale = t < pop ? Mathf.LerpUnclamped(0.55f, 1f, EaseOutBack(t / pop)) : 1f + 0.035f * wave;
            transform.localScale = Vector3.one * scale;
            float alpha = 0.3f + 0.4f * wave;
            if (t < 0.6f) alpha = Mathf.Max(alpha, 1f - t / 0.6f); // a bright flash as it arrives
            glow.color = new Color(colour.r, colour.g, colour.b, alpha);
            glow.rectTransform.localScale = Vector3.one * (0.95f + 0.12f * wave);
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
