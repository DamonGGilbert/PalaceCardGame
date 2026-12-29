using UnityEngine;
using static Palace.EmojiArt;

namespace Palace
{
    // The badge for Quick Duel, drawn in code.
    public static class DailyArt
    {
        private const int Size = 384;
        private static Sprite duel;

        public static Sprite QuickDuel => duel != null ? duel : duel = AvatarArt.Make("daily_duel", (u, v) => PaintDuel(V(u, v)), Size);

        private static Vector2 V(float x, float y) => new Vector2(x, y);
        private static Color C(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

        private const float Px = 2f / Size;

        // Lays a colour on where the distance is below 0, with a clean edge at this size.
        private static void Lay(ref Color under, Color c, float distance)
        {
            float a = c.a * Mathf.Clamp01(0.5f - distance / Px);
            if (a <= 0f) return;
            float all = a + under.a * (1f - a);
            Color mixed = (c * a + under * (under.a * (1f - a))) / all;
            mixed.a = all;
            under = mixed;
        }

        private static void Rim(ref Color c, Vector2 p)
        {
            float r = p.magnitude;
            Lay(ref c, C(0x5A3208), Mathf.Abs(r - 0.90f) - 0.085f);
            Lay(ref c, Color.Lerp(C(0xC77F16), C(0xFFE28A), Mathf.Clamp01(0.5f + p.y * 0.6f - p.x * 0.15f)), Mathf.Abs(r - 0.90f) - 0.065f);
            Lay(ref c, new Color(1f, 0.97f, 0.8f, 0.6f), Mathf.Abs(r - 0.925f) - 0.012f);
        }

        private static float Spade(Vector2 p)
        {
            var up = V(p.x, 0.62f - p.y); // an upside-down heart on a stalk
            float stalk = Polygon(p, new[] { V(-0.05f, 0f), V(0.05f, 0f), V(0.20f, -0.62f), V(-0.20f, -0.62f) });
            return Mathf.Min(Heart(up), stalk);
        }

        // Quick Duel: blue spade against red heart, split by a bolt.
        private static Color PaintDuel(Vector2 p)
        {
            Color c = Color.clear;
            float disc = p.magnitude - 0.86f;
            float split = p.x - p.y * 0.30f; // the line between the two sides
            float shade = Mathf.Clamp01(p.y * 0.5f + 0.5f);
            Lay(ref c, split < 0f ? Color.Lerp(C(0x0C2C78), C(0x2F86E8), shade) : Color.Lerp(C(0x7A0F1C), C(0xEE4A3E), shade), disc);

            // Speed lines rushing in from both sides.
            float line = Mathf.Abs(Mathf.Repeat(p.y * 5f, 1f) - 0.5f) / 5f - 0.016f, edge = Mathf.Abs(p.x);
            float reach = 0.55f + 0.12f * Mathf.Sin(Mathf.Floor(p.y * 5f) * 2.4f);
            Lay(ref c, new Color(1f, 1f, 1f, 0.20f), Mathf.Max(disc, line, reach - edge));

            const float big = 0.44f;
            var left = Rotate(p - V(-0.43f, 0.04f), 10f) / big;
            float spade = Spade(left + V(0f, 0.06f)) * big;
            Lay(ref c, new Color(0f, 0.05f, 0.2f, 0.55f), Mathf.Max(disc, spade - 0.035f));
            Lay(ref c, Color.white, Mathf.Max(disc, spade));
            var right = Rotate(p - V(0.44f, -0.04f), -10f) / (big * 1.02f);
            float heart = Heart(right + V(0f, 0.52f)) * big * 1.02f;
            Lay(ref c, new Color(0.25f, 0f, 0.02f, 0.55f), Mathf.Max(disc, heart - 0.035f));
            Lay(ref c, Color.white, Mathf.Max(disc, heart));

            Rim(ref c, p);
            float bolt = Polygon(p, new[] { V(0.36f, 0.99f), V(-0.17f, 0.06f), V(0.05f, 0.09f), V(-0.36f, -0.99f), V(0.19f, 0.02f), V(-0.03f, -0.02f) });
            Lay(ref c, C(0x3A1A02), bolt - 0.055f);
            Lay(ref c, Color.Lerp(C(0xFFB020), C(0xFFF6B8), Mathf.Clamp01(p.y * 0.5f + 0.5f)), bolt);
            return c;
        }
    }
}
