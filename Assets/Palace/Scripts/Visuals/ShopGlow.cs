using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The Shop button drifts slowly from violet to blue to pink. Animations off: it stays violet.
    public sealed class ShopGlow : MonoBehaviour
    {
        public static readonly Color Violet = new Color(0.50f, 0.20f, 0.88f);
        private static readonly Color[] Colours = { Violet, new Color(0.09f, 0.42f, 0.88f), new Color(0.86f, 0.17f, 0.50f) };
        private const float Each = 4f; // seconds from one colour to the next

        private Image face, halo;

        public static void On(Button button)
        {
            var rt = (RectTransform)button.transform;
            var glow = button.gameObject.AddComponent<ShopGlow>();
            glow.face = (Image)button.targetGraphic;
            glow.halo = UIBuild.Image("Glow", rt.parent, FxSprites.Dot, Color.clear, rt.sizeDelta * new Vector2(1.35f, 2.1f), rt.anchoredPosition);
            glow.halo.transform.SetSiblingIndex(rt.GetSiblingIndex()); // behind the button
        }

        private void LateUpdate()
        {
            Color c = Violet;
            if (UIMotion.Enabled)
            {
                float t = Time.unscaledTime / Each;
                int i = (int)t % Colours.Length;
                c = Color.Lerp(Colours[i], Colours[(i + 1) % Colours.Length], Mathf.SmoothStep(0f, 1f, t % 1f));
            }
            face.color = c;
            // The light grows with the button as it pops in, so it's never there on its own.
            float shown = Mathf.Clamp01(transform.localScale.x);
            halo.color = new Color(c.r, c.g, c.b, 0.42f * shown * shown);
            halo.transform.localScale = Vector3.one * shown;
        }
    }
}
