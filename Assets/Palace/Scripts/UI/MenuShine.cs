using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // A band of light that sweeps across a button every few seconds.
    public sealed class MenuShine : MonoBehaviour
    {
        private const float Every = 8f, Takes = 0.9f; // now and then, not all the time
        private RectTransform band;
        private Image image;
        private float width, start;

        private void Awake()
        {
            var size = ((RectTransform)transform).sizeDelta;
            width = size.x;
            var window = UIBuild.Rect("Shine", transform, size - new Vector2(14f, 14f), Vector2.zero);
            window.gameObject.AddComponent<RectMask2D>();
            window.SetAsFirstSibling(); // under the words
            image = UIBuild.Image("Band", window, FxSprites.Dot, new Color(1f, 1f, 0.92f, 0.35f), new Vector2(110f, size.y * 3.4f), Vector2.zero);
            band = image.rectTransform;
            band.localEulerAngles = new Vector3(0f, 0f, -18f);
            image.enabled = false;
            start = Random.value * Every;
        }

        private void Update()
        {
            float t = Mathf.Repeat(Time.unscaledTime + start, Every) / Takes;
            bool on = UIMotion.Enabled && t < 1f;
            if (image.enabled != on) image.enabled = on;
            if (on) band.anchoredPosition = new Vector2(Mathf.Lerp(-0.5f, 0.5f, t) * (width + 260f), 0f);
        }
    }
}
