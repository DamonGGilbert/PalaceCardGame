using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Gold dust floating up behind the main menu.
    public sealed class MenuDrift : MonoBehaviour
    {
        private const int Dust = 22;
        private readonly RectTransform[] items = new RectTransform[Dust];
        private readonly Image[] images = new Image[Dust];
        private readonly Vector4[] path = new Vector4[Dust]; // x, starting point, speed, sway

        private void Awake()
        {
            for (int i = 0; i < items.Length; i++)
            {
                images[i] = UIBuild.Image("Drift", transform, FxSprites.Dot, Color.clear, Vector2.one * Random.Range(8f, 20f), Vector2.zero);
                items[i] = images[i].rectTransform;
                path[i] = new Vector4(Random.Range(-0.5f, 0.5f), Random.value, Random.Range(0.03f, 0.07f), Random.Range(0f, 6.3f));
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
                float glint = 0.55f + 0.35f * Mathf.Sin(time * 2.2f + p.w);
                images[i].color = new Color(1f, 0.82f, 0.42f, Mathf.Sin(up * Mathf.PI) * glint);
            }
        }
    }
}
