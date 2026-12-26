using UnityEngine;

namespace Palace
{
    // Drawings for The All-Seeing world, all our own.
    public static partial class ThemeArt
    {
        public const float GreatEyeY = 0.04f;

        // Folds of dark cloth drawn back round the great eye, with closed eyes stitched into them.
        private static Color EyeDark(Vector2 p)
        {
            Vector2 q = V(p.x, (p.y - GreatEyeY) * 1.7f);
            float r = q.magnitude + 0.001f, a = Mathf.Atan2(q.y, q.x), n = Rough(p.x * 1.8f, p.y * 1.8f), fine = Rough(p.x * 5f + n * 2f, p.y * 5f);
            Color c = Color.Lerp(C(0x4A0A1E), C(0x07020E), K(r * 0.95f));
            c += C(0x5A1C8A) * (K(n * 1.9f - 0.75f) * K(r - 0.45f) * 0.6f) + C(0xC02A1A) * (Mathf.Exp(-r * 2.2f) * 0.4f);
            float fold = Mathf.Sin(r * 17f + n * 6f + 0.8f * Mathf.Sin(a * 5f)); // ripples running outwards
            c *= 0.72f + 0.34f * fold * K(r * 1.4f) + 0.25f * fine;
            c += C(0xFF9A5A) * (Mathf.Pow(K(fold), 9f) * 0.13f * K(1.5f - r));
            for (int i = 0; i < 14; i++) // sleeping lids
            {
                float t = i / 14f * Mathf.PI * 2f + 0.22f, far = 1.02f + 0.24f * CodeCosmetics.Hash(i, 71), s = 0.05f + 0.045f * CodeCosmetics.Hash(i, 72);
                Vector2 e = (p - V(Mathf.Cos(t) * far, GreatEyeY + Mathf.Sin(t) * far * 0.56f)) / s;
                if (Mathf.Abs(e.x) > 1.6f || Mathf.Abs(e.y) > 1.4f) continue;
                float lid = Mathf.Abs(e.y + 0.42f * (1f - e.x * e.x)), lash = Mathf.Abs(Mathf.Repeat(e.x * 3.5f, 1f) - 0.5f);
                float line = Mathf.Exp(-lid * 13f) * K((1.05f - Mathf.Abs(e.x)) * 8f);
                line += Mathf.Exp(-lash * 12f) * K((0.85f - Mathf.Abs(e.x)) * 6f) * K(-(e.y + 0.42f * (1f - e.x * e.x)) * 9f) * K((e.y + 0.80f) * 6f);
                c += C(0xFF8A5A) * (K(line) * 0.34f);
            }
            c += C(0xFFD8C0) * (Stars(p, 0.06f, 0.78f) * 0.4f * K(r - 0.5f));
            c.a = 1f;
            return c;
        }

        // An almond of dark glass with a burning rim, veined towards the corners.
        public static Color EyeBall(Vector2 p, float px)
        {
            float u = Mathf.Abs(p.x), open = Mathf.Pow(K(1f - u * u), 1.2f) * 0.44f, d = Mathf.Abs(p.y) - open, tip = K((1f - u) * 9f);
            float inside = K(0.5f - d / (px * 1.5f));
            float vein = Mathf.Pow(1f - Mathf.Abs(2f * Rough(p.x * 4f + 9f, p.y * 15f) - 1f), 9f) * K(u * 1.7f - 0.35f);
            Color c = Color.Lerp(C(0x4A0A14), C(0x0C0208), K(p.magnitude * 1.05f)) + C(0xFF3A28) * (vein * 0.5f);
            c *= 0.45f + 0.55f * K((open - Mathf.Abs(p.y)) * 9f); // shaded under the lids
            float rim = Mathf.Exp(-Mathf.Abs(d) * 75f), halo = Mathf.Exp(-Mathf.Max(0f, d) * 13f) * 0.45f;
            c = Color.Lerp(c, C(0xFFB060), rim * 0.95f);
            if (d > 0f) c = Color.Lerp(C(0xE02418), C(0xFFB060), rim);
            c.a = Mathf.Max(inside, Mathf.Max(rim, halo) * tip);
            return c;
        }

        // The crowd's eyes: a ring of rays round a sharp pupil. kind 0 burns gold, 1 is violet.
        public static Color WatchIris(Vector2 p, float px, int kind)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), rays = 0.5f + 0.5f * Mathf.Sin(a * 26f + 3f * Mathf.Sin(r * 8f));
            Color hot = C(kind == 0 ? 0xFFD070 : 0xE8B0FF), deep = C(kind == 0 ? 0xC02008 : 0x5A1AA0);
            Color c = Color.Lerp(hot, deep, K(r * 1.25f - 0.1f));
            c = Color.Lerp(c, deep * 0.45f, rays * 0.5f * K(r * 1.8f - 0.3f));
            c += hot * (Bump(r, 0.46f, 0.04f) * 0.5f);
            c = Color.Lerp(c, C(0x080006), K((r - 0.76f) * 14f));
            c.a = K((0.87f - r) / px);
            float halo = Mathf.Exp(-Mathf.Max(0f, r - 0.86f) * 16f) * 0.5f * K((1f - r) * 12f);
            if (c.a < halo) { c = deep * 1.4f; c.a = halo; }
            Lay(ref c, C(0x080006), Spike(p, 0.62f, 0.2f), px);
            Lay(ref c, Color.white, V(p.x + 0.26f, p.y - 0.34f).magnitude - 0.075f, px);
            return c;
        }

        // Below 0 inside a four-pointed star, tall and narrow.
        private static float Spike(Vector2 p, float tall, float wide)
        {
            float x = Mathf.Sqrt(Mathf.Abs(p.x) / wide), y = Mathf.Sqrt(Mathf.Abs(p.y) / tall);
            return (x + y - 1f) * wide * 0.7f;
        }

        // The great eye, in rings: ember red outside, molten gold within.
        public static Color GreatIris(Vector2 p, float px)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), n = Rough(Mathf.Cos(a) * 5f + r * 2f, Mathf.Sin(a) * 5f);
            Color c = Color.Lerp(C(0xFFE08A), C(0xE0480E), K(r * 1.7f - 0.35f + (n - 0.5f) * 0.5f));
            c = Color.Lerp(c, C(0x5A0410), K(r * 2.6f - 1.5f));
            float strand = Rough(a * 14f + 60f, r * 2.4f);
            c *= 0.55f + 0.85f * strand;
            c += C(0xFFF0B0) * (Bump(r, 0.52f + 0.05f * Mathf.Sin(a * 13f), 0.03f) * 0.55f);
            c = Color.Lerp(c, C(0x0A0004), K((r - 0.80f) * 9f));
            c.a = K((0.95f - r) / px * 0.5f);
            return c;
        }

        // Fine bright threads from the pupil outwards.
        public static Color IrisFibres(Vector2 p, float px)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f) + 0.5f, light = 0f;
            for (int i = 0; i < 2; i++)
            {
                float count = i == 0 ? 60f : 96f, turn = a * count + (i == 0 ? 0.5f : -0.7f) * r * 3f;
                int which = Mathf.FloorToInt(turn);
                which = (which % (int)count + (int)count) % (int)count;
                float reach = 0.55f + 0.3f * CodeCosmetics.Hash(which, 81 + i), d = Mathf.Abs(Mathf.Repeat(turn, 1f) - 0.5f) / count * 6.28f * r;
                light += Mathf.Exp(-d * 190f) * K((reach - r) * 5f) * K((r - 0.26f) * 9f) * (0.4f + 0.6f * CodeCosmetics.Hash(which, 83 + i));
            }
            return new Color(1f, 1f, 1f, K(light));
        }

        // A pupil shaped like a dark eight-pointed star, edged with light.
        public static Color StarPupil(Vector2 p, float px)
        {
            var q = V((p.x + p.y) * 0.7071f, (p.y - p.x) * 0.7071f);
            float d = Mathf.Min(Mathf.Min(Spike(p, 0.92f, 0.62f), Spike(q, 0.62f, 0.62f)), p.magnitude - 0.34f);
            Color c = C(0x080004);
            c += C(0xFF6A20) * (Mathf.Exp(-Mathf.Abs(d) * 22f) * 0.7f);
            c.a = Mathf.Max(K(0.5f - d / px), Mathf.Exp(-Mathf.Max(0f, d) * 26f) * 0.75f * K((1f - p.magnitude) * 8f));
            if (d > 0f) { float a = c.a; c = C(0xFFA040); c.a = a; }
            return c;
        }

        // Two thin hoops with small open eyes strung between them.
        public static Color WatchRing(Vector2 p, float px)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f) + 0.5f;
            const float beads = 24f;
            float light = Bump(r, 0.955f, 0.005f) + Bump(r, 0.845f, 0.004f), cell = Mathf.Repeat(a * beads, 1f) - 0.5f;
            Vector2 e = V(cell / beads * 6.28f * 0.9f, r - 0.9f) / 0.075f;
            if (Mathf.FloorToInt(a * beads) % 2 == 0)
            {
                float open = 0.42f * K(1f - e.x * e.x);
                light += K(Mathf.Exp(-Mathf.Abs(Mathf.Abs(e.y) - open) * 12f) * K((1f - Mathf.Abs(e.x)) * 9f)) + K((0.2f - e.magnitude) * 14f);
            }
            else light += K((0.13f - e.magnitude) * 14f);
            return new Color(1f, 1f, 1f, K(light));
        }
    }
}
