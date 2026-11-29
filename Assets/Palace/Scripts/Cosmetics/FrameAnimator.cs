using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    /// <summary>
    /// Moves an animated avatar frame: a neon pulse, a spinning rainbow, twinkling gold sparkles, a
    /// flickering fire ring or a frosty shimmer. Respects Settings > Animations (Off = still).
    /// Its own file, named after the class, so Unity can find the script in built games.
    /// </summary>
    public sealed class FrameAnimator : MonoBehaviour
    {
        private FrameAnimation mode;
        private Color a, b;
        private Image image;
        private RectTransform rt;
        private readonly List<Image> sparkles = new List<Image>();
        private float time, phase;

        /// <summary>Show this frame's animation on the image (or stop animating for a still frame).</summary>
        public static void Apply(Image frame, FrameSkin skin)
        {
            var anim = frame.GetComponent<FrameAnimator>();
            if (skin == null || skin.animation == FrameAnimation.None)
            {
                if (anim != null) anim.Stop();
                return;
            }
            if (anim == null) anim = frame.gameObject.AddComponent<FrameAnimator>();
            anim.Setup(frame, skin);
        }

        private void Setup(Image frame, FrameSkin skin)
        {
            Stop();
            enabled = true;
            image = frame;
            rt = frame.rectTransform;
            mode = skin.animation;
            a = skin.colour;
            b = skin.colour2;
            phase = Random.value * 10f;
            if (mode == FrameAnimation.Sparkle)
            {
                // Four twinkles sitting on the ring.
                float radius = rt.sizeDelta.x * 0.5f * (AvatarFrames.Inner + AvatarFrames.Outer) * 0.5f;
                for (int i = 0; i < 4; i++)
                {
                    float ang = (i * 90f + 45f) * Mathf.Deg2Rad;
                    var s = UIBuild.Image("Sparkle", rt, FxSprites.Sparkle, new Color(1f, 0.95f, 0.75f, 0f),
                        Vector2.one * rt.sizeDelta.x * 0.26f, new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * radius);
                    s.raycastTarget = false;
                    sparkles.Add(s);
                }
            }
        }

        private void Stop()
        {
            foreach (var s in sparkles) if (s != null) Destroy(s.gameObject);
            sparkles.Clear();
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                rt.localEulerAngles = Vector3.zero;
            }
            if (image != null) image.color = Color.white;
            enabled = false;
        }

        private void Update()
        {
            if (image == null) return;
            if (!UIMotion.Enabled)
            {
                rt.localScale = Vector3.one;
                image.color = Color.white;
                foreach (var s in sparkles) s.color = new Color(1f, 0.95f, 0.75f, 0.8f);
                return;
            }
            time += Time.unscaledDeltaTime;
            float t = time + phase;
            switch (mode)
            {
                case FrameAnimation.Pulse:
                {
                    float s = Mathf.Sin(t * 3.2f);
                    rt.localScale = Vector3.one * (1f + 0.05f * s);
                    image.color = new Color(1f, 1f, 1f, 0.78f + 0.22f * s);
                    break;
                }
                case FrameAnimation.Spin:
                    rt.localEulerAngles = new Vector3(0f, 0f, -t * 70f);
                    break;
                case FrameAnimation.Sparkle:
                    for (int i = 0; i < sparkles.Count; i++)
                    {
                        float tw = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.4f + i * 1.7f)), 4f);
                        sparkles[i].color = new Color(1f, 0.95f, 0.75f, tw);
                        sparkles[i].rectTransform.localScale = Vector3.one * (0.6f + 0.6f * tw);
                    }
                    image.color = Color.Lerp(Color.white, new Color(1f, 0.97f, 0.85f), 0.5f + 0.5f * Mathf.Sin(t * 1.3f));
                    break;
                case FrameAnimation.Flicker:
                {
                    float n = Mathf.PerlinNoise(t * 4f, phase);
                    rt.localScale = Vector3.one * (0.98f + 0.06f * n);
                    image.color = new Color(1f, 0.85f + 0.15f * n, 0.75f + 0.25f * n, 0.8f + 0.2f * n);
                    break;
                }
                case FrameAnimation.Shimmer:
                    rt.localEulerAngles = new Vector3(0f, 0f, -t * 18f);
                    image.color = new Color(1f, 1f, 1f, 0.75f + 0.25f * Mathf.Sin(t * 2.2f));
                    break;
            }
        }
    }
}
