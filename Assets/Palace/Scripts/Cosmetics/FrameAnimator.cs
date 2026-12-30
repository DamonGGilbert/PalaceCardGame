using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Plays an animated avatar frame: the light on the ring, and whatever stands out from it (twinkles, embers, wings, a crown).
    public sealed class FrameAnimator : MonoBehaviour
    {
        private FrameAnimation mode;
        private RectTransform rt;
        private Image image;
        private readonly List<Image> sparkles = new List<Image>(), embers = new List<Image>(), regalia = new List<Image>();
        private float time, phase;

        // Show this frame's animation on the image (or stop animating for a still frame).
        public static void Apply(Image frame, FrameSkin skin)
        {
            var anim = frame.GetComponent<FrameAnimator>();
            bool moves = skin != null && skin.animation != FrameAnimation.None;
            LivingPicture.Show(frame, skin?.Path, moves ? LivingLooks.Ring(skin) : null);
            if (!moves)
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
            image = frame;
            rt = frame.rectTransform;
            mode = skin.animation;
            phase = Random.value * 10f;
            if (LivingLooks.Burning(skin.id))
                for (int i = 0; i < 5; i++) embers.Add(Child("Ember", FxSprites.Dot, 0.07f, Vector2.zero));
            Regalia(mode);
            if (mode == FrameAnimation.Sparkle)
            {
                // Four twinkles sitting on the ring.
                float radius = rt.sizeDelta.x * 0.5f * (AvatarFrames.Inner + AvatarFrames.Outer) * 0.5f;
                for (int i = 0; i < 4; i++)
                {
                    float ang = (i * 90f + 45f) * Mathf.Deg2Rad;
                    sparkles.Add(Child("Sparkle", FxSprites.Sparkle, 0.23f, new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * radius));
                }
            }
            enabled = embers.Count + sparkles.Count + regalia.Count > 0; // the ring itself needs no help
        }

        private Image Child(string name, Sprite sprite, float size, Vector2 at)
        {
            var img = UIBuild.Image(name, rt, sprite, Color.clear, Vector2.one * rt.sizeDelta.x * size, at);
            img.raycastTarget = false;
            return img;
        }

        // Wings either side of the picture, or a crown over it with stars going round.
        private void Regalia(FrameAnimation kind)
        {
            float w = rt.sizeDelta.x;
            if (kind == FrameAnimation.Wings)
                for (int k = 0; k < 2; k++)
                {
                    var wing = Part("Wing", w * 0.62f, () => BurnArt.AuroraWing);
                    wing.rectTransform.pivot = ThemeArt.WingPivot;
                    wing.rectTransform.anchoredPosition = new Vector2((k == 0 ? 1f : -1f) * w * 0.355f, -w * 0.09f);
                }
            if (kind != FrameAnimation.Crown) return;
            Part("Crown", w * 0.46f, () => BurnArt.StarCrown);
            for (int i = 0; i < 6; i++) Part("Star", w * 0.12f, () => FxSprites.Star);
        }

        private Image Part(string name, float size, System.Func<Sprite> picture)
        {
            var img = UIBuild.Image(name, rt, null, Color.white, Vector2.one * size, Vector2.zero);
            img.raycastTarget = false;
            img.enabled = false;
            AvatarArt.PaintSoon(picture, s => { if (img != null) { img.sprite = s; img.enabled = s != null; } });
            regalia.Add(img);
            return img;
        }

        private void MoveRegalia(float t)
        {
            float w = rt.sizeDelta.x;
            if (mode == FrameAnimation.Wings)
            {
                float beat = Mathf.Sin(t * 1.9f), flutter = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.55f)), 12f) * Mathf.Sin(t * 13f); // now and then, a quick flutter
                for (int k = 0; k < regalia.Count; k++)
                {
                    float way = k == 0 ? 1f : -1f;
                    regalia[k].rectTransform.localEulerAngles = new Vector3(0f, 0f, way * (6f * beat + 13f * flutter - 4f));
                    regalia[k].rectTransform.localScale = new Vector3(way * (0.94f + 0.07f * beat + 0.12f * flutter), 1f, 1f);
                }
                return;
            }
            for (int i = 0; i < regalia.Count; i++)
            {
                var part = regalia[i].rectTransform;
                if (i == 0)
                {
                    part.anchoredPosition = new Vector2(0f, w * (0.455f + 0.012f * Mathf.Sin(t * 1.8f)));
                    part.localEulerAngles = new Vector3(0f, 0f, 3f * Mathf.Sin(t * 1.1f));
                    continue;
                }
                float a = i / 6f * Mathf.PI * 2f + t * 0.8f; // tipped rings of stars
                part.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * w * 0.455f;
                part.localEulerAngles = new Vector3(0f, 0f, t * 60f + i * 30f);
                part.localScale = Vector3.one * (0.8f + 0.35f * Mathf.Sin(t * 3f + i * 1.9f));
                regalia[i].color = Color.Lerp(new Color(1f, 0.86f, 0.45f), new Color(0.75f, 0.96f, 1f), 0.5f + 0.5f * Mathf.Sin(t * 1.3f + i));
            }
        }

        // Embers drifting off a burning frame.
        private void Embers(float t)
        {
            float half = rt.sizeDelta.x * 0.5f;
            for (int i = 0; i < embers.Count; i++)
            {
                float life = Mathf.Repeat(t * (0.55f + 0.07f * i) + i * 0.37f, 1f), lap = Mathf.Floor(t * (0.55f + 0.07f * i) + i * 0.37f);
                float ang = lap * 2.4f + i * 1.31f, x = Mathf.Sin(ang) * half * 0.8f, y = Mathf.Cos(ang) * half * 0.8f;
                embers[i].rectTransform.anchoredPosition = new Vector2(x * (1f + 0.12f * life) + Mathf.Sin(life * 7f + i) * half * 0.03f, y + half * 0.42f * life);
                embers[i].rectTransform.localScale = Vector3.one * (1f - 0.6f * life);
                embers[i].color = Color.Lerp(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.3f, 0.05f), life) * new Color(1f, 1f, 1f, Mathf.Clamp01(life * 8f) * (1f - life));
            }
        }

        private void Twinkle(int i, float strength)
        {
            sparkles[i].color = new Color(1f, 0.95f, 0.75f, strength);
            sparkles[i].rectTransform.localScale = Vector3.one * (0.6f + 0.6f * strength);
        }

        private void Stop()
        {
            foreach (var parts in new[] { embers, regalia, sparkles })
            {
                foreach (var p in parts) if (p != null) Destroy(p.gameObject);
                parts.Clear();
            }
            enabled = false;
        }

        private void Update()
        {
            if (image == null) return;
            if (!UIMotion.Enabled)
            {
                for (int i = 0; i < sparkles.Count; i++) Twinkle(i, 0.8f);
                foreach (var e in embers) e.color = Color.clear;
                if (regalia.Count > 0) MoveRegalia(0f);
                return;
            }
            time += Time.unscaledDeltaTime;
            if (image.canvasRenderer.cull) return; // scrolled out of sight
            float t = time + phase;
            if (embers.Count > 0) Embers(t);
            if (regalia.Count > 0) MoveRegalia(t);
            for (int i = 0; i < sparkles.Count; i++) Twinkle(i, Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.4f + i * 1.7f)), 4f));
        }
    }
}
