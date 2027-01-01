using UnityEngine;

namespace Palace
{
    // The Kraken set's drawings: tentacles with suckers, and a whirlpool.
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

        // A tentacle from its root. curl is roughly how many turns the tip makes; wave (0 to 1) sways it.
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

        // One tentacle standing up from the bottom; frame 0 nearly straight, the last tightly curled.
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
