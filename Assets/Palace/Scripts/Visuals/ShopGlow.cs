using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The Shop and Customise buttons drift from violet to blue to pink. Animations off: they stay violet.
    public sealed class ShopGlow : MonoBehaviour
    {
        private static readonly Color[] Colours = { new Color(0.56f, 0.20f, 0.96f), new Color(0.05f, 0.46f, 0.95f), new Color(0.93f, 0.14f, 0.52f) };
        private const float Each = 2.6f; // seconds from one colour to the next

        private Graphic face, halo;

        public static void On(Button button)
        {
            // A bright face with a gold rim in place of the wood.
            var rim = (Image)button.targetGraphic;
            rim.sprite = FxSprites.Bubble;
            rim.color = UIKit.Gold;
            var inside = UIBuild.StretchImage("Face", button.transform, FxSprites.Bubble, Color.white);
            inside.type = Image.Type.Sliced;
            inside.raycastTarget = false;
            inside.rectTransform.offsetMin = Vector2.one * 4f;
            inside.rectTransform.offsetMax = Vector2.one * -4f;
            inside.transform.SetAsFirstSibling();
            button.targetGraphic = inside;
            var word = button.transform.Find("Text")?.GetComponent<TextMeshProUGUI>();
            if (word != null)
            {
                word.color = Color.white;
                word.outlineWidth = 0.16f;
                word.outlineColor = new Color32(20, 0, 40, 200);
            }
            var rt = (RectTransform)button.transform;
            var light = UIBuild.Image("Glow", rt.parent, FxSprites.Dot, Color.clear, rt.sizeDelta * new Vector2(1.6f, 2.8f), Vector2.zero);
            light.raycastTarget = false;
            light.rectTransform.anchorMin = light.rectTransform.anchorMax = rt.anchorMin;
            light.rectTransform.anchoredPosition = rt.anchoredPosition;
            light.transform.SetSiblingIndex(rt.GetSiblingIndex()); // behind the button
            var glow = button.gameObject.AddComponent<ShopGlow>();
            glow.face = inside;
            glow.halo = light;
            glow.Tint(Colours[0], 0.7f);
            MenuFx.Shine(button);
        }

        private void LateUpdate()
        {
            if (!UIMotion.Enabled) { Tint(Colours[0], 0.7f); return; }
            float t = Time.unscaledTime / Each;
            int i = (int)t % Colours.Length;
            Tint(Color.Lerp(Colours[i], Colours[(i + 1) % Colours.Length], Mathf.SmoothStep(0f, 1f, t % 1f)), 0.7f + 0.25f * Mathf.Sin(Time.unscaledTime * 2.2f));
        }

        private void Tint(Color c, float glow)
        {
            face.color = c;
            if (halo == null) return;
            // The light grows with the button as it pops in, so it's never there on its own.
            float shown = Mathf.Clamp01(transform.localScale.x);
            halo.color = new Color(c.r, c.g, c.b, glow * shown * shown);
            halo.transform.localScale = Vector3.one * shown;
        }

        private void OnDisable()
        {
            if (halo != null) halo.color = Color.clear;
        }
    }
}
