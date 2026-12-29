using UnityEngine;

namespace Palace
{
    // The gold marker behind the chosen section: it glides to the next one.
    public sealed class GlideTo : MonoBehaviour
    {
        private RectTransform rt;
        private Vector2 target;

        public void Go(Vector2 at)
        {
            if (rt == null)
            {
                rt = (RectTransform)transform;
                rt.anchoredPosition = at; // the first time it's simply there
            }
            target = at;
            enabled = true;
        }

        private void Update()
        {
            if (rt == null) return;
            Vector2 now = UIMotion.Enabled ? Vector2.Lerp(rt.anchoredPosition, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime)) : target;
            if ((now - target).sqrMagnitude < 0.25f) now = target;
            rt.anchoredPosition = now;
            if (now == target) enabled = false;
        }
    }

    // A tile arriving when a section opens: a quick fade and grow, one after another.
    public sealed class TileArrive : MonoBehaviour
    {
        private const float Lasts = 0.22f;
        private CanvasGroup group;
        private Vector3 full;
        private float began;

        public static void On(GameObject tile, int order)
        {
            if (!UIMotion.Enabled) return;
            var arrive = tile.AddComponent<TileArrive>();
            arrive.full = tile.transform.localScale;
            arrive.began = Time.unscaledTime + order * 0.025f;
            arrive.group = tile.AddComponent<CanvasGroup>();
            arrive.Show(0f);
        }

        private void Update()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - began) / Lasts);
            Show(Tween.EaseOutCubic(t));
            if (t < 1f) return;
            Destroy(group);
            Destroy(this);
        }

        private void Show(float t)
        {
            group.alpha = t;
            transform.localScale = full * (0.9f + 0.1f * t);
        }
    }
}
