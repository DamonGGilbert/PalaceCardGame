using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    // Small, friendly menu animations: screens pop open, buttons pop in one after another and squish when pressed.
    public static class UIMotion
    {
        public static bool Enabled => GameSettings.AnimationScale > 0f;

        // A screen opening: a quick fade and a soft "pop" from slightly smaller.
        public static IEnumerator Appear(Transform screen)
        {
            if (!Enabled || screen == null) yield break;
            if (screen.parent != null && screen.parent.TryGetComponent(out FitScreen fit)) screen = fit.transform; // the wood opens with what's on it
            // TryGetComponent, not "GetComponent ??
            if (!screen.TryGetComponent(out CanvasGroup group)) group = screen.gameObject.AddComponent<CanvasGroup>();
            Sheen(screen);
            float t = 0f;
            const float duration = 0.3f;
            while (t < duration && screen != null)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                group.alpha = Mathf.Clamp01(k * 2f);
                screen.localScale = Vector3.one * Mathf.LerpUnclamped(0.88f, 1f, BackOut(k));
                yield return null;
            }
            if (screen == null) yield break;
            group.alpha = 1f;
            screen.localScale = Vector3.one;
        }

        // A band of light sweeps across a screen as it opens.
        private static void Sheen(Transform screen)
        {
            Vector2 size = ((RectTransform)screen).rect.size;
            if (size.x < 200f || size.x > 2400f) return;
            var window = UIBuild.Rect("Sheen", screen, size - new Vector2(24f, 24f), Vector2.zero);
            window.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var band = UIBuild.Image("Band", window, FxSprites.Dot, Color.clear, new Vector2(420f, size.y * 2.4f), Vector2.zero);
            band.raycastTarget = false;
            band.rectTransform.localEulerAngles = new Vector3(0f, 0f, -20f);
            CoroutineHost.Run(Sweep(window.gameObject, band, size.x * 0.5f + 320f));
        }

        private static IEnumerator Sweep(GameObject window, UnityEngine.UI.Image band, float far)
        {
            yield return Tween.Run(0.6f, t =>
            {
                if (band == null) return;
                band.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-far, far, t), 0f);
                band.color = new Color(1f, 0.96f, 0.82f, 0.34f * Mathf.Sin(t * Mathf.PI));
            }, Tween.EaseInOut);
            if (window != null) Object.Destroy(window);
        }

        // Buttons pop in one after another (a little bounce each).
        public static IEnumerator PopIn(IList<Transform> items, float gap = 0.05f)
        {
            if (!Enabled) yield break;
            foreach (var item in items) if (item != null) item.localScale = Vector3.zero;
            for (int i = 0; i < items.Count; i++)
            {
                Transform item = items[i];
                if (item != null) CoroutineHost.Run(Pop(item)); // outlives the coroutine that started it
                yield return new WaitForSecondsRealtime(gap);
            }
        }

        private static IEnumerator Pop(Transform item)
        {
            float t = 0f;
            const float duration = 0.32f;
            while (t < duration && item != null)
            {
                t += Time.unscaledDeltaTime;
                item.localScale = Vector3.one * BackOut(Mathf.Clamp01(t / duration));
                yield return null;
            }
            if (item != null) item.localScale = Vector3.one;
        }

        // Ease-out with a small overshoot, for a bouncy feel.
        public static float BackOut(float k)
        {
            const float s = 1.9f;
            k -= 1f;
            return k * k * ((s + 1f) * k + s) + 1f;
        }
    }
}
