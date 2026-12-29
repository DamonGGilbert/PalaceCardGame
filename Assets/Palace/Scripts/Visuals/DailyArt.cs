using UnityEngine;
using static Palace.EmojiArt;

namespace Palace
{
    // Quick Duel's badge and the pictures on the main menu's round buttons, drawn in code.
    public static class DailyArt
    {
        private const int Size = 384;
        private static Sprite duel, gift, star;

        public static Sprite QuickDuel => duel != null ? duel : duel = AvatarArt.Make("daily_duel", (u, v) => PaintDuel(V(u, v)), Size);

        public static Sprite Gift => gift != null ? gift : gift = AvatarArt.Make("daily_gift", (u, v) => PaintGift(V(u, v)), Size);
        public static Sprite Star => star != null ? star : star = AvatarArt.Make("daily_star", (u, v) => PaintStar(V(u, v)), Size);

        private static float Block(Vector2 p, float x, float y, float halfWide, float halfHigh, float round) => Box(p - V(x, y), V(halfWide, halfHigh), round);

        // A present: violet box, gold ribbon and bow.
        private static Color PaintGift(Vector2 p)
        {
            Color c = Color.clear, ink = C(0x2A1450);
            float box = Block(p, 0f, -0.36f, 0.66f, 0.50f, 0.09f), lid = Block(p, 0f, 0.20f, 0.80f, 0.17f, 0.08f);
            // Two loops of ribbon leaning out from the knot.
            float Loop(float side)
            {
                var q = Rotate(V(p.x * side, p.y) - V(0.27f, 0.60f), -28f);
                return (V(q.x / 0.34f, q.y / 0.21f).magnitude - 1f) * 0.21f;
            }
            float loops = Mathf.Min(Loop(1f), Loop(-1f)), knot = Block(p, 0f, 0.44f, 0.12f, 0.12f, 0.06f);
            Lay(ref c, ink, Mathf.Min(Mathf.Min(box, lid), Mathf.Min(loops, knot)) - 0.05f);
            Lay(ref c, C(0xE89A1C), loops);
            Lay(ref c, ink, loops + 0.095f);
            Lay(ref c, Color.Lerp(C(0x5B2FC0), C(0x8A5BF0), Mathf.Clamp01(p.y + 0.9f)), box);
            Lay(ref c, new Color(0f, 0f, 0f, 0.28f), Mathf.Max(box, -(p.y + 0.06f)));
            Lay(ref c, C(0xF2B431), Mathf.Max(box, Mathf.Abs(p.x) - 0.13f));
            Lay(ref c, ink, lid - 0.025f);
            Lay(ref c, Color.Lerp(C(0x7A48E6), C(0xA47CFF), Mathf.Clamp01(p.y * 3f)), lid);
            Lay(ref c, C(0xFFD25E), Mathf.Max(lid, Mathf.Abs(p.x) - 0.15f));
            Lay(ref c, C(0xFFD25E), knot);
            Lay(ref c, new Color(1f, 1f, 1f, 0.35f), Mathf.Max(lid, Mathf.Abs(p.y - 0.30f) - 0.02f));
            return c;
        }

        // A plump star in greys, to be coloured for the event.
        private static Color PaintStar(Vector2 p)
        {
            Color c = Color.clear;
            var points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f, r = i % 2 == 0 ? 0.80f : 0.42f;
                points[i] = V(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 0.05f);
            }
            float shape = Polygon(p, points) - 0.09f;
            Lay(ref c, new Color(0.42f, 0.42f, 0.42f), shape);
            Lay(ref c, new Color(0.93f, 0.93f, 0.93f), shape + 0.05f);
            Lay(ref c, Color.white, Mathf.Max(shape + 0.12f, -p.y - p.x * 0.4f));
            return c;
        }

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
