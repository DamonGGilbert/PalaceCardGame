using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    /// <summary>
    /// The moving part of an animated table (LiveTables): soft lights, embers, stars, neon or bubbles drifting over the
    /// painted felt, kept inside the rail by the felt-shaped mask. Light on purpose: a few dozen small images on their
    /// own canvas, nothing that catches taps. Holds still when animations are turned off in Settings.
    /// </summary>
    public class TableLifeFx : MonoBehaviour
    {
        private sealed class Bit
        {
            public RectTransform rt;
            public Image img;
            public Color color;
            public Vector2 home, size;
            public float speed, phase, scale = 1f, life;
        }

        private readonly List<Bit> bits = new List<Bit>();
        private TableLife life;
        private Vector2 area;
        private float time;
        private float nextShoot = 3f;
        private System.Random rng;

        public TableLife Life => life;

        /// <summary>Adds the moving layer over a table of this size (the mask is the felt's shape).</summary>
        public static TableLifeFx Create(Transform parent, Vector2 size, Vector2 position, Sprite feltMask, TableLife life, Texture2D caustics)
        {
            var maskImage = UIBuild.Image("TableLife", parent, feltMask, Color.white, size, position);
            maskImage.raycastTarget = false;
            UIBuild.OwnCanvas(maskImage.gameObject); // it moves every frame: keep it off the table's canvas
            var mask = maskImage.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;
            var fx = maskImage.gameObject.AddComponent<TableLifeFx>();
            fx.Build(life, size, caustics);
            return fx;
        }

        private void Build(TableLife kind, Vector2 size, Texture2D caustics)
        {
            life = kind;
            area = size;
            rng = new System.Random(1234 + (int)kind);
            switch (kind)
            {
                case TableLife.Aurora:
                    // Three wide ribbons of green and violet light that sway and breathe, and stars that twinkle.
                    Add(FxSprites.Dot, new Color(0.3f, 1f, 0.65f, 0.20f), new Vector2(1500f, 260f), new Vector2(-120f, 170f), 0.11f, 0f);
                    Add(FxSprites.Dot, new Color(0.2f, 0.85f, 0.9f, 0.16f), new Vector2(1300f, 200f), new Vector2(160f, 60f), 0.08f, 2f);
                    Add(FxSprites.Dot, new Color(0.7f, 0.4f, 1f, 0.14f), new Vector2(1200f, 220f), new Vector2(0f, 250f), 0.07f, 4f);
                    for (int i = 0; i < 34; i++)
                        Add(FxSprites.Sparkle, new Color(0.9f, 1f, 0.97f, 0.9f), Vector2.one * R(10f, 22f), RandomSpot(), R(0.6f, 1.6f), R(0f, 6.3f));
                    break;
                case TableLife.Embers:
                    // A slow red glow, and sparks rising and fading.
                    Add(FxSprites.Dot, new Color(1f, 0.3f, 0.05f, 0.10f), new Vector2(1500f, 700f), new Vector2(0f, -80f), 0.5f, 0f);
                    for (int i = 0; i < 46; i++)
                    {
                        Color c = Color.Lerp(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.85f, 0.35f), R(0f, 1f));
                        Add(FxSprites.Dot, c, Vector2.one * R(7f, 16f), RandomSpot(), R(40f, 95f), R(0f, 6.3f));
                    }
                    break;
                case TableLife.Space:
                    // Three layers of stars drifting at different speeds, and now and then a shooting star.
                    for (int i = 0; i < 70; i++)
                    {
                        int layer = i % 3;
                        float s = 3f + layer * 2.5f + R(0f, 2f);
                        Add(FxSprites.Dot, new Color(1f, 0.96f, 0.86f, 0.45f + layer * 0.2f), Vector2.one * s, RandomSpot(), 6f + layer * 9f, R(0f, 6.3f));
                    }
                    Add(FxSprites.Streak, new Color(1f, 0.95f, 0.8f, 0f), new Vector2(260f, 10f), new Vector2(-2000f, 0f), 0f, 0f); // the shooting star (hidden until it goes)
                    break;
                case TableLife.Neon:
                    // Bars of pink and blue light sweeping the grid, and dots blinking where the lines meet.
                    Add(FxSprites.Dot, new Color(0.2f, 0.9f, 1f, 0.35f), new Vector2(1900f, 26f), Vector2.zero, 120f, 0f);
                    Add(FxSprites.Dot, new Color(1f, 0.25f, 0.85f, 0.32f), new Vector2(26f, 1000f), Vector2.zero, 210f, 0f);
                    Add(FxSprites.Dot, new Color(1f, 0.25f, 0.85f, 0.08f), new Vector2(1700f, 760f), Vector2.zero, 1.4f, 0f); // the whole grid gently pulsing
                    for (int i = 0; i < 26; i++)
                    {
                        Vector2 at = new Vector2(Mathf.Round(R(-7f, 7f)) * 120f, Mathf.Round(R(-3f, 3f)) * 120f);
                        Add(FxSprites.Dot, i % 2 == 0 ? new Color(1f, 0.6f, 0.95f, 1f) : new Color(0.6f, 0.95f, 1f, 1f), Vector2.one * 22f, at, R(1.5f, 3.5f), R(0f, 6.3f));
                    }
                    break;
                case TableLife.Reef:
                    // Rippling light (the lagoon's caustics), slanting sun rays, and bubbles rising.
                    if (caustics != null)
                    {
                        var rippleA = Layer(caustics, new Color(0.75f, 1f, 0.97f, 0.13f));
                        var rippleB = Layer(caustics, new Color(0.6f, 0.95f, 1f, 0.08f));
                        ripples = new[] { rippleA, rippleB };
                    }
                    for (int i = 0; i < 4; i++)
                        Add(FxSprites.Streak, new Color(0.85f, 1f, 0.95f, 0.07f), new Vector2(1100f, 130f), new Vector2(-500f + i * 340f, 120f), 0.25f + i * 0.07f, i * 1.7f, -62f);
                    Sprite bubble = FxSprites.Bubble;
                    for (int i = 0; i < 30; i++)
                        Add(bubble, new Color(0.85f, 1f, 1f, 0.55f), Vector2.one * R(12f, 30f), RandomSpot(), R(35f, 80f), R(0f, 6.3f));
                    break;
            }
            Tick(0f);
        }

        private RawImage[] ripples;

        private RawImage Layer(Texture2D texture, Color color)
        {
            var rt = UIBuild.Stretch("Ripples", transform);
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.color = color;
            raw.raycastTarget = false;
            return raw;
        }

        private void Add(Sprite sprite, Color color, Vector2 size, Vector2 home, float speed, float phase, float angle = 0f)
        {
            var img = UIBuild.Image("Bit", transform, sprite, color, size, home);
            img.raycastTarget = false;
            if (angle != 0f) img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            bits.Add(new Bit { rt = img.rectTransform, img = img, color = color, home = home, size = size, speed = speed, phase = phase, life = R(0f, 1f) });
        }

        private float R(float min, float max) => min + (float)rng.NextDouble() * (max - min);
        private Vector2 RandomSpot() => new Vector2(R(-area.x * 0.5f, area.x * 0.5f), R(-area.y * 0.5f, area.y * 0.5f));

        private void Update()
        {
            if (!UIMotion.Enabled) return; // animations off: the layer holds still
            Tick(Time.unscaledDeltaTime);
        }

        private void Tick(float dt)
        {
            time += dt;
            float halfW = area.x * 0.5f, halfH = area.y * 0.5f;
            switch (life)
            {
                case TableLife.Aurora:
                    for (int i = 0; i < bits.Count; i++)
                    {
                        Bit b = bits[i];
                        if (i < 3)
                        {
                            float sway = Mathf.Sin(time * b.speed + b.phase);
                            b.rt.anchoredPosition = b.home + new Vector2(sway * 160f, Mathf.Sin(time * b.speed * 1.7f + b.phase) * 30f);
                            b.rt.sizeDelta = new Vector2(b.size.x, b.size.y * (1f + 0.25f * Mathf.Sin(time * b.speed * 2.3f + b.phase)));
                            b.rt.localRotation = Quaternion.Euler(0f, 0f, sway * 4f);
                            SetAlpha(b, b.color.a * (0.75f + 0.25f * Mathf.Sin(time * 0.6f + b.phase)));
                        }
                        else SetAlpha(b, b.color.a * Mathf.Clamp01(0.5f + 0.5f * Mathf.Sin(time * b.speed * 2f + b.phase)));
                    }
                    break;
                case TableLife.Embers:
                    for (int i = 0; i < bits.Count; i++)
                    {
                        Bit b = bits[i];
                        if (i == 0) { SetAlpha(b, b.color.a * (0.7f + 0.3f * Mathf.Sin(time * b.speed))); continue; }
                        b.life += dt * b.speed / area.y;
                        if (b.life > 1f) { b.life -= 1f; b.home.x = R(-halfW, halfW); }
                        float y = -halfH + b.life * area.y;
                        float x = b.home.x + Mathf.Sin(time * 1.3f + b.phase) * 26f;
                        b.rt.anchoredPosition = new Vector2(x, y);
                        float fade = Mathf.Sin(b.life * Mathf.PI); // in at the bottom, out at the top
                        SetAlpha(b, b.color.a * fade * (0.75f + 0.25f * Mathf.Sin(time * 9f + b.phase)));
                    }
                    break;
                case TableLife.Space:
                    for (int i = 0; i < bits.Count - 1; i++)
                    {
                        Bit b = bits[i];
                        float x = Mathf.Repeat(b.home.x + halfW + time * b.speed, area.x) - halfW;
                        b.rt.anchoredPosition = new Vector2(x, b.home.y);
                        SetAlpha(b, b.color.a * (0.7f + 0.3f * Mathf.Sin(time * 2f + b.phase)));
                    }
                    ShootingStar(bits[bits.Count - 1], halfW, halfH);
                    break;
                case TableLife.Neon:
                    for (int i = 0; i < bits.Count; i++)
                    {
                        Bit b = bits[i];
                        if (i == 0) b.rt.anchoredPosition = new Vector2(0f, halfH - Mathf.Repeat(time * b.speed, area.y + 100f) + 50f);
                        else if (i == 1) b.rt.anchoredPosition = new Vector2(-halfW + Mathf.Repeat(time * b.speed, area.x + 100f) - 50f, 0f);
                        else if (i == 2) SetAlpha(b, b.color.a * (0.5f + 0.5f * Mathf.Sin(time * b.speed)));
                        else
                        {
                            float on = Mathf.Sin(time * b.speed + b.phase);
                            SetAlpha(b, b.color.a * Mathf.Clamp01(on * 1.6f - 0.4f));
                        }
                    }
                    break;
                case TableLife.Reef:
                    if (ripples != null)
                    {
                        ripples[0].uvRect = new Rect(time * 0.012f, time * 0.008f, 2.2f, 1.1f);
                        ripples[1].uvRect = new Rect(-time * 0.009f + 0.37f, time * 0.011f + 0.21f, 1.7f, 0.85f);
                    }
                    for (int i = 0; i < bits.Count; i++)
                    {
                        Bit b = bits[i];
                        if (i < 4) { SetAlpha(b, b.color.a * (0.6f + 0.4f * Mathf.Sin(time * b.speed + b.phase))); continue; }
                        b.life += dt * b.speed / area.y;
                        if (b.life > 1f) { b.life -= 1f; b.home.x = R(-halfW, halfW); }
                        float y = -halfH + b.life * area.y;
                        b.rt.anchoredPosition = new Vector2(b.home.x + Mathf.Sin(time * 2f + b.phase) * 14f, y);
                        SetAlpha(b, b.color.a * Mathf.Clamp01(Mathf.Sin(b.life * Mathf.PI) * 1.5f));
                    }
                    break;
            }
        }

        /// <summary>Every few seconds a streak of light crosses the table and fades.</summary>
        private void ShootingStar(Bit b, float halfW, float halfH)
        {
            const float Lasts = 0.9f;
            if (time < nextShoot) { SetAlpha(b, 0f); return; }
            float t = (time - nextShoot) / Lasts;
            if (t >= 1f)
            {
                nextShoot = time + R(4f, 8f);
                b.home = new Vector2(R(-halfW * 0.8f, 0f), R(halfH * 0.1f, halfH * 0.8f));
                SetAlpha(b, 0f);
                return;
            }
            if (b.home.x < -halfW) b.home = new Vector2(R(-halfW * 0.8f, 0f), R(halfH * 0.1f, halfH * 0.8f));
            Vector2 dir = new Vector2(1f, -0.45f).normalized;
            b.rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            b.rt.anchoredPosition = b.home + dir * (t * 700f);
            SetAlpha(b, Mathf.Sin(t * Mathf.PI) * 0.9f);
        }

        private static void SetAlpha(Bit b, float a)
        {
            Color c = b.color;
            c.a = a;
            b.img.color = c;
        }
    }
}
