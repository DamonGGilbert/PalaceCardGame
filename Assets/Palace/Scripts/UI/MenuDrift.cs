using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Faint card suits and gold dust floating up behind the main menu.
    public sealed class MenuDrift : MonoBehaviour
    {
        private const int Suits = 12, Dust = 16;
        private readonly RectTransform[] items = new RectTransform[Suits + Dust];
        private readonly Image[] images = new Image[Suits + Dust];
        private readonly Vector4[] path = new Vector4[Suits + Dust]; // x, starting point, speed, sway

        private void Awake()
        {
            for (int i = 0; i < items.Length; i++)
            {
                bool suit = i < Suits;
                Sprite sprite = suit && FitScreen.SuitSprites != null ? FitScreen.SuitSprites[i % 4] : suit ? FxSprites.Sparkle : FxSprites.Dot;
                float size = suit ? Random.Range(54f, 120f) : Random.Range(8f, 20f);
                images[i] = UIBuild.Image("Drift", transform, sprite, Color.clear, Vector2.one * size, Vector2.zero);
                images[i].preserveAspect = true;
                items[i] = images[i].rectTransform;
                path[i] = new Vector4(Random.Range(-0.5f, 0.5f), Random.value, Random.Range(0.018f, 0.045f) * (suit ? 1f : 1.6f), Random.Range(0f, 6.3f));
            }
            Place(0f);
        }

        private void Update()
        {
            if (UIMotion.Enabled) Place(Time.unscaledTime);
        }

        private void Place(float time)
        {
            Vector2 area = ((RectTransform)transform).rect.size;
            if (area.x < 1f) area = new Vector2(1920f, 1080f);
            for (int i = 0; i < items.Length; i++)
            {
                Vector4 p = path[i];
                float up = Mathf.Repeat(p.y + time * p.z, 1f);
                items[i].anchoredPosition = new Vector2(p.x * area.x + Mathf.Sin(time * 0.5f + p.w) * 34f, (up - 0.5f) * area.y);
                items[i].localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(time * 0.35f + p.w) * 22f);
                float fade = Mathf.Sin(up * Mathf.PI);
                bool suit = i < Suits;
                float glint = suit ? 0.2f : 0.55f + 0.35f * Mathf.Sin(time * 2.2f + p.w);
                images[i].color = suit && i % 4 != 0 && i % 4 != 3 ? new Color(0.95f, 0.35f, 0.3f, fade * glint) : new Color(1f, 0.82f, 0.42f, fade * glint);
            }
        }
    }
}
