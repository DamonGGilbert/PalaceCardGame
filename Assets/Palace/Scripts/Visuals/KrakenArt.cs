using UnityEngine;

namespace Palace
{
    // The Kraken set's drawings: tentacles with suckers, the beast's head, and a whirlpool.
    public static partial class ThemeArt
    {
        // One tentacle: points along its middle, how thick it is at each, and a running count of suckers.
        public sealed class Arm
        {
            public Vector2[] At;
            public float[] Half, Count;
            public Vector2 Min, Max;
            public float Way; // which side the suckers are on
        }

        // Builds a tentacle from its root. curl is roughly how many turns the tip makes (minus = clockwise); wave (0 to 1, looping) sways it.
        public static Arm Tentacle(Vector2 root, float heading, float length, float thick, float curl, float sway, float wave)
        {
            const int n = 30;
            var arm = new Arm { At = new Vector2[n + 1], Half = new float[n + 1], Count = new float[n + 1], Min = root, Max = root, Way = curl < 0f ? -1f : 1f };
            float turned = 0f, before = 0f, count = 0f;
            Vector2 p = root;
            for (int i = 0; i <= n; i++)
            {
                float s = 1f - Mathf.Pow(1f - i / (float)n, 1.7f), step = s - before; // short steps near the tip, where it curls tightest
                float half = thick * (0.08f + 0.92f * Mathf.Pow(1f - s, 0.75f));
                if (i > 0)
                {
                    float mid = (s + before) * 0.5f;
                    turned += curl * Mathf.PI * 2f * (0.1f + 5f * mid * mid * mid * mid) * step;
                    float a = heading * Mathf.Deg2Rad + turned + sway * mid * Mathf.Sin(wave * Mathf.PI * 2f - mid * 4f);
                    p += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (length * step);
                    count += length * step / (half * 1.05f);
                }
                arm.At[i] = p;
                arm.Half[i] = half;
                arm.Count[i] = count;
                arm.Min = Vector2.Min(arm.Min, p - Vector2.one * (half + 0.03f));
                arm.Max = Vector2.Max(arm.Max, p + Vector2.one * (half + 0.03f));
                before = s;
            }
            return arm;
        }

        // Paints a tentacle over what's there.
        public static void LayArm(ref Color dst, Arm arm, Vector2 p, float px, Color skin, Color pale)
        {
            if (p.x < arm.Min.x || p.y < arm.Min.y || p.x > arm.Max.x || p.y > arm.Max.y) return;
            float best = 99f, v = 0f, count = 0f;
            for (int i = 0; i < arm.At.Length - 1; i++)
            {
                Vector2 a = arm.At[i], ab = arm.At[i + 1] - a, ap = p - a;
                float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / Mathf.Max(1e-8f, ab.sqrMagnitude)), half = Mathf.Lerp(arm.Half[i], arm.Half[i + 1], t);
                float away = (ap - ab * t).magnitude, d = away - half;
                if (d >= best) continue;
                best = d;
                v = Mathf.Clamp(away / half, 0f, 1.2f) * (ab.x * ap.y - ab.y * ap.x < 0f ? -1f : 1f) * arm.Way; // + is the sucker side
                count = Mathf.Lerp(arm.Count[i], arm.Count[i + 1], t);
            }
            float line = Mathf.Max(px * 1.3f, 0.012f);
            if (best > line + px) return;
            Lay(ref dst, new Color(skin.r * 0.2f, skin.g * 0.12f, skin.b * 0.2f, 1f), best - line, px);
            Color c = Color.Lerp(skin * 0.62f, Color.Lerp(skin, Color.white, 0.22f), Mathf.Exp(-(v + 0.35f) * (v + 0.35f) * 4.5f));
            c = Color.Lerp(c, pale * (0.95f - 0.25f * Mathf.Clamp01(v)), Mathf.Clamp01((v - 0.12f) * 9f));
            float cup = new Vector2((count - Mathf.Floor(count) - 0.5f) * 1.05f, v - 0.58f).magnitude;
            c = Color.Lerp(c, skin * 0.75f, Mathf.Clamp01((0.36f - cup) * 14f));
            c = Color.Lerp(c, Color.Lerp(pale, Color.white, 0.5f), Mathf.Clamp01((0.27f - cup) * 14f));
            c = Color.Lerp(c, skin * 0.45f, Mathf.Clamp01((0.13f - cup) * 14f));
            c.a = 1f;
            Lay(ref dst, c, best, px);
        }

        // The beast's head: a tall mantle and two glowing, angry eyes. Within about 1 either way.
        public static Color KrakenHead(Vector2 p, float px, Color skin, float glow)
        {
            Color c = Color.clear;
            float ax = Mathf.Abs(p.x);
            float wide = 0.56f - 0.1f * Mathf.Clamp01(p.y) - 0.1f * Mathf.Clamp01(-p.y * 2f);
            float mantle = (V(p.x / wide, (p.y - 0.12f) / 0.82f).magnitude - 1f) * wide;
            float brow = Oval(V(ax, p.y), 0.3f, -0.28f, 0.27f, 0.24f);
            float d = Min(mantle, brow);
            Lay(ref c, new Color(skin.r * 0.2f, skin.g * 0.12f, skin.b * 0.2f, 1f), d - 0.03f, px);
            Color body = Color.Lerp(skin * 0.55f, skin * 1.08f, Mathf.Clamp01(0.75f - V(p.x + 0.14f, p.y - 0.4f).magnitude * 0.75f + 0.25f));
            body = Color.Lerp(body, Color.Lerp(skin, Color.white, 0.35f), Mathf.Clamp01(-Oval(p, -0.2f, 0.6f, 0.11f, 0.2f) * 9f) * 0.8f);
            foreach (var spot in new[] { V(0.24f, 0.5f), V(0.05f, 0.72f), V(-0.1f, 0.28f), V(0.3f, 0.2f), V(-0.33f, 0.18f) })
                body = Color.Lerp(body, skin * 0.6f, Mathf.Clamp01((0.075f - (p - spot).magnitude) * 30f) * 0.6f);
            body.a = 1f;
            Lay(ref c, body, d, px);

            // the eyes, cut off at a slant by heavy lids
            Vector2 e = V(ax - 0.29f, p.y + 0.24f);
            float eye = Mathf.Max(V(e.x / 0.17f, e.y / 0.15f).magnitude * 0.15f - 0.15f, e.y - 0.035f - e.x * 0.45f);
            Lay(ref c, new Color(0.12f, 0.02f, 0.05f, 1f), eye - 0.035f, px);
            Lay(ref c, Color.Lerp(C(0xFFC02E), C(0xFFF6B0), glow * Mathf.Clamp01(1f - e.magnitude * 7f)), eye, px);
            Lay(ref c, new Color(0.1f, 0.02f, 0.04f, 1f), Mathf.Max(V(e.x / 0.035f, (e.y + 0.02f) / 0.12f).magnitude * 0.035f - 0.035f, eye), px);
            return c;
        }

        // The whole beast: the head with six arms curling up round it (the win's big picture).
        private static readonly Arm[] HeroArms =
        {
            Tentacle(V(-0.16f, -0.2f), 200f, 1.35f, 0.11f, -0.95f, 0f, 0f), Tentacle(V(0.16f, -0.2f), -20f, 1.35f, 0.11f, 0.95f, 0f, 0f),
            Tentacle(V(-0.12f, -0.26f), 232f, 1.2f, 0.11f, -1.05f, 0f, 0f), Tentacle(V(0.12f, -0.26f), -52f, 1.2f, 0.11f, 1.05f, 0f, 0f),
            Tentacle(V(-0.05f, -0.28f), 262f, 1.0f, 0.1f, -1.1f, 0f, 0f), Tentacle(V(0.05f, -0.28f), -82f, 1.0f, 0.1f, 1.1f, 0f, 0f)
        };

        public static Color KrakenWhole(Vector2 p, float px)
        {
            Color c = Color.clear, skin = C(0xE8503A), pale = C(0xFFD9B8);
            for (int i = 0; i < HeroArms.Length; i++) LayArm(ref c, HeroArms[i], p, px, skin, pale);
            Color head = KrakenHead((p - V(0f, 0.2f)) / 0.62f, px / 0.62f, skin, 0.7f);
            Lay(ref c, new Color(head.r, head.g, head.b, head.a), -px, px);
            return c;
        }

        // One tentacle on its own, standing up from the bottom edge; frame 0 is nearly straight, the last is tightly curled.
        public const int ArmFrames = 8;
        private static readonly Arm[] Curling = BuildCurling();

        private static Arm[] BuildCurling()
        {
            var arms = new Arm[ArmFrames];
            for (int i = 0; i < ArmFrames; i++)
            {
                float k = i / (ArmFrames - 1f);
                arms[i] = Tentacle(V(0.12f, -1.04f), 90f, Mathf.Lerp(1.95f, 2.15f, k), 0.17f, Mathf.Lerp(0.18f, 1.15f, k), 0f, 0f);
            }
            return arms;
        }

        public static Color ArmFrame(int frame, Vector2 p, float px)
        {
            Color c = Color.clear;
            LayArm(ref c, Curling[frame], p, px, C(0xE8503A), C(0xFFD9B8));
            return c;
        }

        // A whirlpool from above: foam winding into a dark hole.
        public static Color Whirlpool(Vector2 p)
        {
            float r = p.magnitude;
            if (r > 1f) return Color.clear;
            float wind = Mathf.Atan2(p.y, p.x) * 3f + Mathf.Log(r + 0.06f) * 7f;
            float foam = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(wind), 5f) * Mathf.Clamp01(r * 1.6f) + 0.35f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(wind * 2f + 1f), 8f);
            Color c = Color.Lerp(C(0x010B12), C(0x0E6C7E), Mathf.Clamp01(r * 1.25f - 0.1f));
            c = Color.Lerp(c, C(0xC8FFF4), foam * 0.75f);
            c.a = Mathf.Clamp01((1f - r) * 4f);
            return c;
        }
    }
}
