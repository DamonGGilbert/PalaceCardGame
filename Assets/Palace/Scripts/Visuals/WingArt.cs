using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The Aurora Wings set, earned from level 60 to 100 and never sold.
    public static partial class ThemeArt
    {
        private static float Rough(float x, float y) => CodeCosmetics.Fbm(V(x + 40f, y + 40f)); // 0 to 1
        private static float K(float x) => Mathf.Clamp01(x);
        private static Color Fade(Color c, float alpha) { c.a = alpha; return c; }

        public const int WingLayers = 3; // long feathers, middle ones, then the small gold ones on top
        public static int WingCount(int layer) => 14 - layer * 2;

        // One feather of a right-hand wing. open: 0 folded, 1 spread.
        public static void WingFeather(int layer, int i, float open, out Vector2 at, out float angle, out float length)
        {
            float k = i / (WingCount(layer) - 1f);
            Vector2 tip = V(Mathf.LerpUnclamped(0.20f, 0.56f, open), Mathf.LerpUnclamped(0.34f, 0.42f, open)), bend = V(0.10f, 0.46f);
            at = bend * (2f * k * (1f - k)) + tip * (k * k);
            angle = Mathf.LerpUnclamped(-98f + 14f * k, Mathf.Lerp(-100f, 36f, Mathf.Pow(k, 1.1f)), open);
            length = Mathf.Lerp(0.40f, 0.74f, k) * (layer == 0 ? 1f : layer == 1 ? 0.66f : 0.36f);
        }

        private static readonly Color[] WingRoot = { C(0x6A3AF0), C(0xE85AC0), C(0xFFF6DC) };
        private static readonly Color[] WingEnd = { C(0x5CFFE6), C(0xC4A0FF), C(0xFFB84A) };

        // How far a point is outside a feather lying along x from 0 to 1 (y in the same units).
        private static float FeatherShape(float x, float y)
        {
            float wide = 0.155f * Mathf.Sqrt(K(x * 5f + 0.12f)) * Mathf.Pow(K(1f - x), 0.45f);
            return x < 0f ? V(x, y).magnitude - 0.04f : x > 1f ? V(x - 1f, y).magnitude : Mathf.Abs(y) - wide;
        }

        private static Color FeatherInk(int layer, float x, float y)
        {
            Color c = Color.Lerp(WingRoot[layer], WingEnd[layer], Mathf.SmoothStep(0f, 1f, x * 1.1f));
            float side = K(Mathf.Abs(y) * 8f), barb = 0.5f + 0.5f * Mathf.Sin((x - Mathf.Abs(y) * 1.4f) * 78f);
            c *= 0.74f + 0.34f * side + 0.12f * barb * side;
            c += Color.white * (0.65f * Mathf.Exp(-Mathf.Abs(y) * 95f) * (1f - x * 0.6f) + 0.25f * Mathf.Pow(K(x), 4f));
            c.a = 1f;
            return c;
        }

        // A right-hand wing, shoulder at (0, 0): about 1.2 across, 0.85 up and 0.35 down.
        public static Color Wing(Vector2 p, float px, float open, float hue = 0f)
        {
            Color c = Color.clear;
            float near = 9f;
            if (p.x > -0.3f && p.x < 1.5f && p.y > -0.75f && p.y < 1.2f)
                for (int layer = 0; layer < WingLayers; layer++)
                    for (int i = WingCount(layer) - 1; i >= 0; i--)
                    {
                        WingFeather(layer, i, open, out Vector2 at, out float angle, out float length);
                        Vector2 q = p - at;
                        if (q.sqrMagnitude > (length + 0.25f) * (length + 0.25f)) continue;
                        float a = angle * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                        float x = (q.x * cos + q.y * sin) / length, y = (q.y * cos - q.x * sin) / length, d = FeatherShape(x, y) * length;
                        near = Mathf.Min(near, d);
                        if (d > 0.03f) continue;
                        Lay(ref c, new Color(0.10f, 0.02f, 0.22f, 0.5f), d - 0.012f, 0.02f); // a soft edge, so each feather stands off the next
                        Color ink = FeatherInk(layer, x, y);
                        if (hue > 0f && layer < 2) { ink = Color.Lerp(ink, Color.Lerp(C(0xFF7AC8), C(0x7AF0FF), 0.5f + 0.5f * Mathf.Sin(hue * Mathf.PI * 2f + x * 3f + i * 0.5f)), 0.35f); ink.a = 1f; }
                        Lay(ref c, ink, d, px);
                    }
            float glow = 0.45f * Mathf.Exp(-Mathf.Max(0f, near) * 12f) * (1f - c.a), all = c.a + glow;
            if (all <= 0.002f) return Color.clear;
            Color shine = Color.Lerp(C(0xB070FF), C(0x6AF0FF), K(p.x));
            Color rgb = (c * c.a + shine * glow) / all;
            return new Color(rgb.r, rgb.g, rgb.b, all);
        }

        // The wing as a picture. The shoulder is at WingPivot, and the picture is 1.24 units across.
        public static readonly Vector2 WingPivot = new Vector2(0.032f, 0.298f);

        private static readonly float[] SpireAt = { -0.74f, -0.38f, 0f, 0.38f, 0.74f };
        private static readonly float[] SpireTall = { 0.24f, 0.34f, 0.60f, 0.34f, 0.24f };
        private static readonly int[] SpireGem = { 0x6AF0FF, 0xFF7AC8, 0xB48CFF, 0xFF7AC8, 0x6AF0FF };

        // The crown of stars: five gold spires, a star burning on each, and gems the colours of the wings.
        public static Color StarCrown(Vector2 p, float px)
        {
            float edge = K((1f - Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y))) * 6f); // room for its glow
            p = V(p.x * 1.18f, p.y * 1.18f - 0.04f);
            px *= 1.18f;
            float flare = 1f + 0.16f * (p.y + 0.5f), x = p.x / flare, dip = -0.62f + 0.10f * x * x; // it curves round towards you
            float top = -9f, star = 9f, gem = 9f;
            int which = 0;
            for (int i = 0; i < 5; i++)
            {
                float off = Mathf.Abs(x - SpireAt[i]);
                top = Mathf.Max(top, SpireTall[i] - 0.62f * Mathf.Pow(K(off / 0.21f), 0.62f) * (SpireTall[i] + 0.3f));
                Vector2 at = V(SpireAt[i] * (1f + 0.16f * (SpireTall[i] + 0.5f)), SpireTall[i] + 0.10f);
                float size = i == 2 ? 0.20f : 0.135f;
                star = Mathf.Min(star, EmojiArt.Polygon((p - at) / size, EmojiArt.Star) * size);
                float g = V((x - SpireAt[i]) / 0.7f, p.y - (SpireTall[i] * 0.42f - 0.20f)).magnitude - (i == 2 ? 0.105f : 0.075f);
                if (g < gem) { gem = g; which = i; }
            }
            top = Mathf.Max(top, -0.28f);
            float body = Mathf.Max(Mathf.Max(Mathf.Abs(x) - 0.80f, dip - p.y), (p.y - top) * 0.24f), band = Mathf.Max(Mathf.Abs(x) - 0.82f, Mathf.Abs(p.y - dip - 0.13f) - 0.125f);
            float gold = Mathf.Min(body, band);
            Color c = Fade(C(0xFFE3A0), 0.6f * Mathf.Exp(-Mathf.Max(0f, Mathf.Min(star, Mathf.Min(band, Mathf.Max(body, (p.y - top) * 0.8f)))) * 13f) * edge);
            Color metal = Color.Lerp(C(0xA85F14), C(0xFFF4C0), K(0.5f + 0.42f * Mathf.Sin(x * 7f + 1.1f) + 0.35f * p.y));
            metal.a = 1f;
            Lay(ref c, C(0x5A2A06), gold - 0.022f, px * 1.3f);
            Lay(ref c, metal, body, px);
            Lay(ref c, Color.Lerp(metal, C(0xFFF8DC), 0.7f), Mathf.Max(body, Mathf.Abs(body + 0.035f) - 0.010f), px);
            Lay(ref c, Color.Lerp(C(0xC27A1E), C(0xFFE9A0), K(0.55f + 0.4f * Mathf.Cos(x * 5f) - 0.8f * Mathf.Abs(p.y - dip - 0.13f) * 4f)), band, px);
            float pearl = Mathf.Repeat(x * 5.5f, 1f) - 0.5f;
            Lay(ref c, C(0xFFFDF4), Mathf.Max(V(pearl / 5.5f, p.y - dip - 0.13f).magnitude - 0.055f, Mathf.Abs(x) - 0.74f), px);
            Color stone = C(SpireGem[which]);
            Lay(ref c, C(0x5A2A06), gem - 0.02f, px);
            Color lit = Color.Lerp(stone * 0.6f, Color.white, K(0.35f - gem * 1.5f + (p.y - x * 0.5f) * 0.4f) * 0.6f);
            lit.a = 1f;
            Lay(ref c, lit, gem, px);
            Lay(ref c, C(0xFFB52E), star - 0.022f, px * 1.5f);
            Lay(ref c, Color.Lerp(C(0xFFFFFF), C(0xFFE58A), K(0.4f + star * 7f)), star, px);
            return c;
        }

        // Soft white light, brightest up the middle and fading at the foot.
        public static Color SoftPillar(Vector2 p)
        {
            float x = Mathf.Abs(p.x), streak = 0.6f + 0.4f * Rough(p.x * 6f, 3f);
            return new Color(1f, 1f, 1f, Mathf.Exp(-x * x * 4.5f) * streak * K((1f - x) * 4f) * K((p.y + 1f) * 0.8f) * K((1f - p.y) * 2f));
        }

        // An ace of spades with wings.
        public static Color WingedAce(Vector2 p, float px)
        {
            Vector2 w = V(Mathf.Abs(p.x) - 0.16f, p.y + 0.02f) / 0.74f;
            Color c = Wing(w, px / 0.74f, 1f);
            c.a *= K((1f - Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y))) * 9f);
            float card = EmojiArt.Box(p - V(0f, -0.10f), V(0.30f, 0.42f), 0.06f);
            Lay(ref c, C(0x4A2A06), card - 0.02f, px * 1.5f);
            Lay(ref c, C(0xFFC85A), card, px);
            Lay(ref c, Color.Lerp(C(0xE8DCF8), Color.white, K(0.6f + p.y)), card + 0.028f, px);
            Vector2 q = p - V(0f, -0.10f);
            float spade = Mathf.Min(EmojiArt.Heart(V(q.x, -(q.y - 0.24f)) / 0.42f) * 0.42f, EmojiArt.Polygon(q, AceFoot));
            Lay(ref c, C(0x2A1060), spade, px);
            return c;
        }

        private static readonly Vector2[] AceFoot = { V(0f, 0.0f), V(0.09f, -0.25f), V(-0.09f, -0.25f) };

        // How far outside a sharp four-pointed star a point is.
        public static float SharpStar(Vector2 p)
        {
            float s = Mathf.Sqrt(Mathf.Abs(p.x)) + Mathf.Sqrt(Mathf.Abs(p.y));
            return (s * s - 1f) * 0.4f;
        }

    }

    // Two wings built feather by feather, so every feather moves by itself.
    public sealed class FeatherWings
    {
        private readonly Image[] feathers;
        private readonly int[] layers, places;
        private readonly RectTransform[] sides = new RectTransform[2];
        private readonly float size;
        public readonly RectTransform Root;

        // size: how long "1" is in ThemeArt.WingFeather (a wing reaches about 1.2 times that).
        public FeatherWings(Transform parent, float size, Vector2 at)
        {
            this.size = size;
            Root = UIBuild.Rect("Wings", parent, Vector2.zero, at);
            int each = 0, n = 0;
            for (int l = 0; l < ThemeArt.WingLayers; l++) each += ThemeArt.WingCount(l);
            feathers = new Image[each * 2];
            layers = new int[each * 2];
            places = new int[each * 2];
            for (int s = 0; s < 2; s++)
            {
                sides[s] = UIBuild.Rect("Wing", Root, Vector2.zero, Vector2.zero);
                sides[s].localScale = new Vector3(s == 0 ? 1f : -1f, 1f, 1f);
                for (int l = 0; l < ThemeArt.WingLayers; l++)
                    for (int i = ThemeArt.WingCount(l) - 1; i >= 0; i--)
                    {
                        var img = UIBuild.Image("Feather", sides[s], BurnArt.Feather(l), Color.clear, Vector2.zero, Vector2.zero);
                        img.raycastTarget = false;
                        img.rectTransform.pivot = new Vector2(0.03f / 1.04f, 0.5f);
                        feathers[n] = img;
                        layers[n] = l;
                        places[n++] = i;
                    }
            }
        }

        // open: 0 folded to 1 spread (a little past is fine). beat: degrees the whole wing is raised.
        public void Pose(float open, float beat, float time, float alpha)
        {
            for (int s = 0; s < 2; s++) if (sides[s] != null) sides[s].localEulerAngles = new Vector3(0f, 0f, s == 0 ? beat : -beat);
            for (int n = 0; n < feathers.Length; n++)
            {
                if (feathers[n] == null) return;
                int l = layers[n], i = places[n];
                float k = i / (ThemeArt.WingCount(l) - 1f), late = Mathf.Sin(time * 1.5f - k * 1.7f - l * 0.5f);
                ThemeArt.WingFeather(l, i, open + 0.05f * late * open, out Vector2 at, out float angle, out float length);
                var rt = feathers[n].rectTransform;
                rt.anchoredPosition = at * size;
                rt.localEulerAngles = new Vector3(0f, 0f, angle - beat * 0.25f * k + 2.5f * late);
                rt.sizeDelta = new Vector2(length * size * 1.04f, length * size * 0.416f);
                float tint = 0.5f + 0.5f * Mathf.Sin(time * 0.7f + k * 3f + l); // the light runs along the wing
                Color c = l == 2 ? Color.Lerp(Color.white, new Color(1f, 0.95f, 0.84f), tint) : Color.Lerp(Color.white, new Color(1f, 0.86f, 0.97f), tint);
                c.a = alpha;
                feathers[n].color = c;
            }
        }
    }
}
