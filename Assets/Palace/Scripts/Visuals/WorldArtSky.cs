using UnityEngine;

namespace Palace
{
    // The scenery and moving pictures of the deep-sky worlds. Scenes: p.x runs -1.5 to 1.5 and p.y -0.75 to 0.75.
    public static partial class ThemeArt
    {
        public const float EclipseY = 0.07f, EclipseR = 0.29f;

        private static Color SkyScenes(TableWorld world, Vector2 p)
        {
            switch (world)
            {
                case TableWorld.Eclipse: return EclipsePlain(p);
                case TableWorld.Twins: return TwinSky(p);
                case TableWorld.Pulsar: return StarShell(p);
                case TableWorld.Wormhole: return Throat(p);
                case TableWorld.Shatter: return BrokenSky(p);
                default: return PowerScenes(world, p);
            }
        }

        // Bright threads, like smoke seen edge-on: 0 to 1.
        private static float Threads(float x, float y, float sharp) => Mathf.Pow(K(1f - Mathf.Abs(2f * Rough(x, y) - 1f) * 1.25f), sharp);
        private static float Bump(float x, float middle, float width) { x = (x - middle) / width; return Mathf.Exp(-x * x); }

        // How bright the sun's crown is in a direction, at r times the size of the dark disc.
        private static float Crown(float a, float r, float seed)
        {
            float cx = Mathf.Cos(a), cy = Mathf.Sin(a), bend = (r - 1f) * 0.22f;
            float broad = Rough(cx * 1.5f + seed, cy * 1.5f + bend), fine = Threads(cx * 6f + seed, cy * 6f + bend * 2f, 2f);
            float reach = 0.16f + 1.5f * Mathf.Pow(broad, 2.6f);
            return Mathf.Exp(-Mathf.Max(0f, r - 1f) / reach) * (0.5f + 0.75f * fine);
        }

        // Total Eclipse: a ring of standing stones on a dark plain, sunset glowing all the way round.
        private static Color EclipsePlain(Vector2 p)
        {
            const float land = -0.36f;
            Vector2 q = p - V(0f, EclipseY);
            float r = q.magnitude;
            Color c = Color.Lerp(C(0x33204E), C(0x050718), Mathf.Pow(K((p.y + 0.3f) / 0.95f), 0.65f));
            c += C(0x3A62C8) * (Mathf.Exp(-r * 1.9f) * 0.5f);
            c += C(0xFF7A34) * (Mathf.Exp(-Mathf.Abs(p.y - land) * 7.5f) * 0.85f) + C(0xFFC46A) * (Mathf.Exp(-Mathf.Abs(p.y - land) * 26f) * 0.4f);
            c += C(0xF4F6FF) * (Stars(p, 0.055f, 0.74f) * 0.85f * K(p.y * 3f + 0.7f) * K(r * 3f - 0.9f));
            float cloud = K(Rough(p.x * 1.3f, p.y * 9f) * 2.8f - 1.45f) * K(1.1f - (p.y - land) * 2.2f);
            c = Color.Lerp(c, Color.Lerp(C(0xE8683A), C(0x1E1230), K((p.y - land) * 3f + 0.25f)), cloud * 0.6f);
            if (r > EclipseR * 0.9f) c += Color.Lerp(C(0xFFF0D0), C(0x9ABEFF), K(r * 1.7f - 0.5f)) * (Crown(Mathf.Atan2(q.y, q.x), r / EclipseR, 3f) * 0.5f);
            for (int i = 0; i < 2; i++) // far hills
            {
                float h = land + 0.015f - 0.03f * i + Ridge(p.x * 1.2f + i * 2f, i + 1) * (0.5f - 0.16f * i);
                Lay(ref c, Color.Lerp(C(0x4A2038), C(0x170B1E), i * 0.75f), p.y - h, WorldPx * 1.3f);
            }
            float rise = land - 0.05f + 0.035f * Mathf.Pow(Mathf.Abs(p.x), 2f) + 0.012f * (Rough(p.x * 9f, 3f) - 0.5f);
            Color soil = Color.Lerp(C(0x241226), C(0x05030B), K((rise - p.y) * 3.4f)) * (0.65f + 0.7f * Rough(p.x * 5f, p.y * 16f));
            soil += C(0xBFD4FF) * (Mathf.Exp(-Mathf.Abs(p.x) * 2.6f) * Mathf.Exp(-(rise - p.y) * 5f) * 0.34f * Threads(p.x * 4f, p.y * 22f, 1.5f)); // the crown's light on the ground
            soil.a = 1f;
            Lay(ref c, soil, p.y - rise, WorldPx);
            for (int i = 0; i < 12; i++) // the stones, far ones first
            {
                float side = i % 2 == 0 ? -1f : 1f, near = (i / 2) / 5f, h = CodeCosmetics.Hash(i, 77);
                float at = side * Mathf.Lerp(0.5f, 1.32f, Mathf.Pow(near, 0.85f)), foot = Mathf.Lerp(-0.40f, -0.62f, near), tall = Mathf.Lerp(0.15f, 0.72f, Mathf.Pow(near, 0.9f)) * (0.85f + 0.3f * h), half = Mathf.Lerp(0.022f, 0.082f, near);
                if (Mathf.Abs(p.x - at) > half * 5f) continue;
                float up = (p.y - foot) / tall, lean = side * (h - 0.4f) * 0.06f * up, away = p.x - at - lean;
                float rough = 0.10f * half * (Rough(p.y * 14f + i * 5f, i) - 0.5f) * 4f;
                float d = Mathf.Max(Mathf.Abs(away) - half * (1.05f - 0.24f * up) - rough, p.y - foot - tall - away * (h - 0.5f) * 0.9f);
                d = Mathf.Max(d, foot - 0.02f - p.y);
                Color stone = Color.Lerp(C(0x2C1A34), C(0x0A0612), near) * (0.6f + 0.8f * Rough(p.x * 11f, p.y * 11f + i));
                stone += C(0xFFB070) * (K(-side * away / half * 1.6f - 0.55f) * 0.38f); // lit from the middle
                stone += C(0x8FB4FF) * (Mathf.Exp(-Mathf.Abs(d) * 150f) * 0.3f * K(up * 4f));
                stone = Color.Lerp(C(0x0D0713), stone, K(up * 5f + 0.1f)); // sunk in the ground
                stone.a = 1f;
                Lay(ref c, stone, d, WorldPx);
                if (i > 3 && d < 0f)
                {
                    float size = half * 0.62f, sign = Rune(V((away + 0f) / size, (up - 0.63f) * tall / size), SkyList1[i]) * size;
                    c += C(0x9AD0FF) * (K(0.5f - sign / WorldPx) * 0.8f + Mathf.Exp(-Mathf.Max(0f, sign) * 70f) * 0.4f);
                }
            }
            return c;
        }

        // The crown on its own, to turn slowly behind the dark disc (which is 0.42 across here).
        public static Color SunCrown(Vector2 p, float seed)
        {
            float r = p.magnitude / 0.42f;
            if (r < 0.9f || r > 2.4f) return Color.clear;
            float light = Crown(Mathf.Atan2(p.y, p.x), r, seed);
            Color c = Color.Lerp(C(0xFFFFFF), Color.Lerp(C(0xFFE2B0), C(0x8FB8FF), K(r - 1.3f)), K(r * 2.4f - 2.4f));
            c.a = K(light * 1.15f) * Mathf.SmoothStep(0f, 1f, K((2.36f - r) * 0.95f));
            return c;
        }

        // The dark disc: black, a breath of grey seas on it, and a thin burning rim.
        public static Color DarkDisc(Vector2 p, float px)
        {
            float r = p.magnitude;
            var c = new Color(1f, 0.42f, 0.5f, Mathf.Exp(-Mathf.Max(0f, r - 0.86f) * 34f) * 0.9f * K((0.99f - r) * 20f));
            Color dark = C(0x04050C) + C(0x2A3A66) * (0.22f * Rough(p.x * 2.6f + 5f, p.y * 2.6f) * K(1f - r));
            dark.a = 1f;
            Lay(ref c, C(0xFFE8D8), r - 0.868f, px * 1.5f);
            Lay(ref c, dark, r - 0.856f, px * 1.5f);
            return c;
        }

        // A loop of fire standing on the rim.
        public static Color FireLoop(Vector2 p, float px)
        {
            float n = Rough(p.x * 4f, p.y * 4f), m = V(p.x / 0.6f, (p.y + 0.95f) / 1.4f).magnitude + (n - 0.5f) * 0.5f, up = K((p.y + 1f) * 0.5f);
            float a = (Mathf.Exp(-Mathf.Abs(m - 0.86f) * 9f) + 0.5f * K(1.1f - m) * (1f - up) + 0.9f * Mathf.Exp(-up * 7f) * K(1.2f - Mathf.Abs(p.x) * 1.3f)) * K((1f - Mathf.Abs(p.x)) * 6f) * K((1f - p.y) * 6f);
            Color c = Color.Lerp(C(0xFF3A6A), C(0xFFE0D0), a * a);
            c.a = K(a * 1.2f);
            return c;
        }

        // Twin Abyss: two arms of gas, one gold and one blue, wound round the same middle.
        private static Color TwinSky(Vector2 p)
        {
            Vector2 q = Turn(p - V(0f, 0.04f), 14f);
            q.y *= 1.75f;
            float r = q.magnitude + 0.02f, warp = Rough(p.x * 2.4f, p.y * 2.4f), a = Mathf.Atan2(q.y, q.x) + Mathf.Log(r) * 2.1f + warp * 1.1f;
            float arm = Mathf.Cos(a), n = Rough(p.x * 4f + warp * 2f, p.y * 4f), strand = Threads(p.x * 3f + warp, p.y * 5f - warp * 2f, 2.4f);
            float fade = Mathf.Exp(-r * 0.75f) * K(r * 3f);
            Color c = C(0x04030D);
            c += Color.Lerp(C(0xC83A1E), C(0xFFC060), strand) * (Mathf.Pow(K(arm), 1.6f) * fade * (0.25f + n) * 0.95f);
            c += Color.Lerp(C(0x2438D8), C(0x5AE0FF), strand) * (Mathf.Pow(K(-arm), 1.6f) * fade * (0.25f + n) * 0.95f);
            c += C(0x7A2AA8) * (Bump(arm, 0f, 0.4f) * fade * n * 0.4f);
            c *= 1f - 0.5f * K(Rough(p.x * 6f + 3f, p.y * 8f + warp * 4f) * 2.6f - 1.4f);
            c += C(0xF4F0FF) * (Stars(p, 0.05f, 0.7f) * 0.95f + Stars(p + V(0.3f, 0.7f), 0.021f, 0.88f) * 0.55f);
            return c;
        }

        // A flat disc of gas in two colours, seen from above; it's squashed and turned in the view.
        public static Color GasWheel(Vector2 p, Color hot, Color cool)
        {
            float r = p.magnitude;
            if (r > 1f || r < 0.26f) return Color.clear;
            float a = Mathf.Atan2(p.y, p.x) + Mathf.Log(r) * 3.2f;
            float streak = Threads(Mathf.Cos(a) * 1.7f + r * 6f, Mathf.Sin(a) * 1.7f + r * 6f, 1.3f), ring = 0.6f + 0.4f * Mathf.Sin(r * 58f + 4f * streak);
            Color c = Color.Lerp(Color.Lerp(Color.white, hot, K((r - 0.32f) * 5f)), cool, K((r - 0.5f) * 2.4f));
            c = Color.Lerp(c * 0.55f, Color.Lerp(c, Color.white, 0.3f), streak * ring);
            c.a = K((r - 0.29f) * 14f) * Mathf.Pow(K((1f - r) * 1.9f), 1.2f) * (0.5f + 0.5f * streak);
            return c;
        }

        // The dark middle of a hole, its light in any colour.
        public static Color DarkHeart(Vector2 p, float px, Color glow, Color rim)
        {
            float r = p.magnitude, arc = Bump(r, 0.44f, 0.07f) * K(p.y * 5f + 0.55f);
            Color c = Fade(glow, Mathf.Exp(-Mathf.Max(0f, r - 0.34f) * 6.5f) * 0.6f * K((1f - r) * 5f));
            c = Over2(c, Fade(Color.Lerp(glow, rim, 0.55f), arc * 0.95f));
            Lay(ref c, new Color(0.004f, 0.002f, 0.012f), r - 0.33f, px);
            Lay(ref c, Fade(rim, K(p.y * 4f + 0.55f)), Mathf.Abs(r - 0.335f) - 0.01f, px);
            return c;
        }

        private static Color Fade(Color c, float alpha) { c.a = alpha; return c; }

        // A soft thin ring running outwards.
        public static Color Ripple(Vector2 p) => new Color(1f, 1f, 1f, Bump(p.magnitude, 0.95f, 0.011f) + 0.22f * Bump(p.magnitude, 0.9f, 0.05f));

        // Heart of a Star: the glowing shell a star threw off when it burst.
        private static Color StarShell(Vector2 p)
        {
            Vector2 q = V(p.x * 0.8f, p.y * 1.12f - 0.045f);
            float r = q.magnitude, warp = Rough(p.x * 2.2f + 7f, p.y * 2.2f), n = Rough(p.x * 3.6f + warp * 2f, p.y * 3.6f);
            float web = Threads(p.x * 4.2f + warp * 1.6f, p.y * 4.2f - warp, 5f), web2 = Threads(p.x * 8f - warp * 2f, p.y * 8f + 5f, 4f);
            float a = Mathf.Atan2(q.y, q.x), spoke = Threads(Mathf.Cos(a) * 9f, Mathf.Sin(a) * 9f + r * 0.6f, 2f), edge = 0.60f + 0.16f * (warp - 0.5f);
            Color c = C(0x03040F);
            c += C(0x1450B8) * (Mathf.Exp(-r * 2.6f) * 0.55f) + C(0x18B8B0) * (Bump(r, 0.36f, 0.17f) * (0.15f + n * 0.75f) * 0.75f);
            c += C(0x9AFFE8) * (Bump(r, 0.38f, 0.16f) * spoke * 0.24f);
            c += C(0xFF8A3A) * (Bump(r, edge - 0.08f, 0.10f) * (0.12f + web * 0.95f + web2 * 0.4f) * 0.9f);
            c += C(0xE8204A) * (Bump(r, edge + 0.05f, 0.15f) * (0.16f + web * 0.8f + web2 * 0.45f + n * 0.3f) * 0.85f);
            c += C(0x7A2AD8) * (Bump(r, edge + 0.24f, 0.22f) * n * 0.4f);
            c += C(0xF2F6FF) * (Stars(p, 0.05f, 0.7f) * 0.95f + Stars(p + V(0.4f, 0.2f), 0.022f, 0.89f) * 0.55f);
            return c;
        }

        // A small fierce star, white in the middle.
        public static Color FierceStar(Vector2 p, float px)
        {
            float r = p.magnitude, boil = Rough(p.x * 7f, p.y * 7f);
            Color c = Fade(C(0x6AB8FF), Mathf.Exp(-Mathf.Max(0f, r - 0.3f) * 6f) * 0.85f * K((1f - r) * 4f));
            Color skin = Color.Lerp(C(0xFFFFFF), C(0x7AD0FF), K(r * 2.6f - 0.25f + (boil - 0.5f) * 0.9f));
            skin.a = 1f;
            Lay(ref c, skin, r - 0.31f, px * 3f);
            return c;
        }

        // The star's field: loops of light standing out from both poles.
        public static Color FieldLines(Vector2 p, float px)
        {
            float r = p.magnitude, s = Mathf.Abs(p.x) / Mathf.Max(r, 0.001f), glow = 0f; // the poles point up and down
            if (r < 0.05f) return Color.clear;
            for (int i = 0; i < 5; i++)
            {
                float size = 0.3f + 0.16f * i, d = Mathf.Abs(r - size * s * s) * Mathf.Max(0.25f, s);
                glow += (Mathf.Exp(-d * 95f) * 0.6f + Mathf.Exp(-d * 24f) * 0.16f) * (1f - i * 0.14f);
            }
            return Fade(Color.Lerp(C(0x5AA8FF), C(0xE8FBFF), K(glow)), K(glow) * K((0.98f - r) * 6f) * K(r * 5f - 0.3f));
        }

        // A beam that widens upwards from the bottom of its picture.
        public static Color StarBeam(Vector2 p)
        {
            float up = (p.y + 1f) * 0.5f, wide = 0.012f + 0.17f * up, x = Mathf.Abs(p.x) / wide;
            float core = Mathf.Exp(-x * x * 7f), soft = Mathf.Exp(-x * x * 1.6f);
            return Fade(Color.Lerp(C(0x4A9CFF), Color.white, core * 0.9f), (core * 0.7f + soft * 0.4f) * Mathf.Pow(1f - up, 1.1f) * K((1f - Mathf.Abs(p.x)) * 6f));
        }

        // The Wormhole: the walls of a twisting tunnel of light.
        private static Color Throat(Vector2 p)
        {
            Vector2 q = p - V(0f, 0.04f);
            float r = q.magnitude + 0.004f, deep = -Mathf.Log(r), a = Mathf.Atan2(q.y, q.x) + deep * 1.15f;
            float cx = Mathf.Cos(a), cy = Mathf.Sin(a);
            float wall = Threads(cx * 3.4f + deep * 0.5f, cy * 3.4f + deep * 0.8f, 2.2f), fine = Threads(cx * 9f + deep, cy * 9f - deep * 0.7f, 3f), blot = Rough(cx * 1.4f + deep * 1.3f, cy * 1.4f - deep);
            Color tone = Color.Lerp(Color.Lerp(C(0x2A0A5E), C(0xB02AD0), K(blot * 2f - 0.6f)), C(0x22D8F0), K(deep * 0.62f - 0.1f));
            Color c = tone * (0.10f + 0.75f * wall + 0.4f * fine) * (0.35f + 0.55f * K(deep * 0.7f + 0.2f));
            c += C(0xFFB45A) * (Mathf.Pow(K(cx), 5f) * wall * 0.42f);
            c *= 0.8f + 0.28f * Mathf.Sin(deep * 15f + blot * 3f);
            c += C(0xBFF4FF) * (Mathf.Exp(-Mathf.Abs(r - 0.24f) * 12f) * 0.55f);
            c += C(0xFFFFFF) * (Stars(p, 0.06f, 0.82f) * 0.6f);
            return c;
        }

        // One stretch of the tunnel wall, rushing past.
        public static Color ThroatRing(Vector2 p)
        {
            float r = p.magnitude;
            if (r < 0.3f || r > 1f) return Color.clear;
            float deep = -Mathf.Log(r), a = Mathf.Atan2(p.y, p.x) + deep * 1.4f, strand = Threads(Mathf.Cos(a) * 5f + deep, Mathf.Sin(a) * 5f, 4f);
            Color c = Color.Lerp(C(0x9A3CFF), C(0x5AE4FF), K(strand * 1.3f - 0.1f));
            c.a = strand * K((r - 0.3f) * 3.2f) * K((1f - r) * 5f) * 0.85f;
            return c;
        }

        // The way out: another sky seen through a round window, a whole galaxy in it.
        public static Color FarSide(Vector2 p, float px)
        {
            float r = p.magnitude;
            Color c = Fade(C(0xA8F0FF), Mathf.Exp(-Mathf.Max(0f, r - 0.72f) * 11f) * 0.8f * K((1f - r) * 8f));
            Vector2 q = p * (1f + 0.5f * r * r); // bent like glass
            Vector2 g = Turn(q - V(0.05f, 0.04f), 24f);
            g.y *= 2.1f;
            float d = g.magnitude + 0.02f, a = Mathf.Atan2(g.y, g.x) + Mathf.Log(d) * 2.8f, arms = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(a * 2f), 2f);
            Color sky = Color.Lerp(C(0x0A3A6E), C(0x061026), K(q.magnitude)) + C(0x1E8AC0) * (Rough(q.x * 2.4f, q.y * 2.4f) * 0.32f);
            sky += Color.Lerp(C(0xFFF0C0), C(0x9A8AFF), K(d * 1.7f)) * ((arms * (0.5f + 0.8f * Rough(q.x * 9f, q.y * 9f)) + 0.25f) * Mathf.Exp(-d * 2.3f) * 1.1f);
            sky += C(0xFFF6DC) * Mathf.Exp(-d * 9f) + C(0xFFFFFF) * (Stars(q * 0.4f, 0.03f, 0.66f) * 0.9f);
            sky.a = 1f;
            Lay(ref c, sky, r - 0.72f, px);
            Lay(ref c, C(0xEFFFFF), Mathf.Abs(r - 0.725f) - 0.008f, px);
            return c;
        }

        // Shattered World: smoke and embers thrown across a green and amber sky.
        private static Color BrokenSky(Vector2 p)
        {
            float tilt = p.y + p.x * 0.42f, band = Mathf.Exp(-tilt * tilt * 5f), warp = Rough(p.x * 1.6f + 2f, p.y * 1.6f);
            float n = Rough(p.x * 2.6f + warp * 2f, p.y * 2.6f - warp), web = Threads(p.x * 3f + warp * 2f, p.y * 4.4f, 3f);
            Color c = Color.Lerp(C(0x04100F), C(0x04050F), K(p.y + 0.6f));
            c += C(0x0E9A86) * (n * n * (1f - band * 0.5f) * 0.55f);
            c += C(0xFF6A1E) * (band * (0.1f + web * 0.6f) * n * 0.95f) + C(0xFFC45A) * (Fall(p.x, p.y - 0.03f, 2.8f) * 0.34f);
            c *= 1f - 0.6f * K(Rough(p.x * 5f + 9f, p.y * 5f + warp * 3f) * 2.7f - 1.4f);
            c += C(0xF4FFF4) * (Stars(p, 0.05f, 0.72f) * 0.9f + Stars(p + V(0.6f, 0.1f), 0.022f, 0.9f) * 0.5f);
            return c;
        }

        public const int WorldPieces = 10;
        public static Vector2 PieceAt(int i)
        {
            float a = (i + 0.7f * CodeCosmetics.Hash(i, 5)) * Mathf.PI * 2f / WorldPieces, r = i % 2 == 0 ? 0.36f + 0.1f * CodeCosmetics.Hash(i, 9) : 0.68f + 0.12f * CodeCosmetics.Hash(i, 9);
            return V(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        // One piece of a burst planet, where it used to be in the whole: land and sea outside, still molten where it broke.
        public static Color PlanetPiece(Vector2 p, float px, int piece)
        {
            float r = p.magnitude;
            Vector2 q = p + V(Rough(p.x * 5f, p.y * 5f) - 0.5f, Rough(p.x * 5f + 9f, p.y * 5f) - 0.5f) * 0.3f;
            float mine = (q - PieceAt(piece)).magnitude, other = 9f;
            for (int i = 0; i < WorldPieces; i++) if (i != piece) other = Mathf.Min(other, (q - PieceAt(i)).magnitude);
            float inside = Mathf.Min((other - mine) * 0.6f, q.magnitude - 0.17f); // how far in from the break
            float d = Mathf.Max(-inside, r - 0.92f);
            if (d > px * 2f) return Color.clear;
            float high = Mathf.Sqrt(K(1f - r * r / 0.85f)), fine = Rough(p.x * 8f, p.y * 8f), land = Rough(p.x * 2.1f + 3f, p.y * 2.1f) + (fine - 0.5f) * 0.16f;
            Color ground = Color.Lerp(Color.Lerp(C(0x08285E), C(0x2C94B4), K(land * 3f - 0.7f)), Color.Lerp(C(0x3C7A44), C(0xC0A068), K((land - 0.52f) * 5f + fine - 0.4f)), K((land - 0.5f) * 45f));
            ground = Color.Lerp(ground, C(0xE8F4F4), K(Threads(p.x * 2f + 8f + fine * 0.5f, p.y * 4.5f, 1.4f) * 1.5f - 0.65f) * 0.85f); // cloud
            float light = K(0.02f + 1.05f * (-p.x * 0.52f + p.y * 0.6f + high * 0.66f)) + 0.05f;
            ground *= light * (0.75f + 0.5f * fine);
            ground += C(0x7AD8FF) * (Bump(r, 0.92f, 0.07f) * light * 0.55f); // its air
            float crust = K(1f - (inside - 0.045f) / 0.03f);
            ground = Color.Lerp(ground, C(0x2A120C) * (0.6f + 0.9f * fine), crust);
            float near = K(1.35f - r * 1.15f), hot = Mathf.Exp(-Mathf.Max(0f, inside) * 42f) * (0.25f + 0.75f * near) + 0.55f * Threads(p.x * 3.4f + 6f, p.y * 3.4f, 40f) * near * K(1.3f - inside * 6f);
            ground += C(0xFF5A14) * (hot * 1.1f) + C(0xFFE08A) * (hot * hot * 0.8f);
            ground.a = 1f;
            Color c = Color.clear;
            Lay(ref c, ground, d, px * 1.3f);
            return c;
        }

        // The planet's heart: a ball of boiling light.
        public static Color MoltenHeart(Vector2 p, float px)
        {
            float r = p.magnitude, boil = Threads(p.x * 4f, p.y * 4f, 1.6f), deep = Rough(p.x * 3f + 4f, p.y * 3f);
            Color c = Fade(C(0xFF6A1E), Mathf.Exp(-Mathf.Max(0f, r - 0.5f) * 5f) * 0.8f * K((1f - r) * 3f));
            Color skin = Color.Lerp(C(0xC82A08), C(0xFFE89A), K(boil * 0.8f + deep * 0.7f - 0.15f + 0.3f * (0.5f - r)));
            skin.a = 1f;
            Lay(ref c, skin, r - 0.52f, px * 4f);
            return c;
        }

        // A lump of rock lit from the upper left, glowing underneath where it broke off.
        public static Color SpaceRock(Vector2 p, float px, int kind)
        {
            float a = Mathf.Atan2(p.y, p.x), r = p.magnitude, edge = 0.5f + 0.62f * (Rough(Mathf.Cos(a) * 1.5f + kind * 5f, Mathf.Sin(a) * 1.5f) - 0.3f);
            edge = Mathf.Min(edge, 0.94f);
            float bumps = Rough(p.x * 3.4f + kind * 3f, p.y * 3.4f), dent = K(Rough(p.x * 5f + kind, p.y * 5f + 8f) * 4f - 2.3f);
            float light = K(0.45f - p.x * 0.55f + p.y * 0.65f + (bumps - 0.5f) * 1.3f);
            Color rock = Color.Lerp(C(0x17100F), C(0x9A8478), light) * (1f - dent * 0.45f);
            rock += C(0xFF6A1E) * (K(p.x * 0.6f - p.y * 0.8f - 0.25f) * Threads(p.x * 4f, p.y * 4f + kind, 5f) * 1.2f);
            rock.a = 1f;
            Color c = Color.clear;
            Lay(ref c, rock, r - edge, px * 1.3f);
            return c;
        }

        // Fixed lists used while painting: making them again for every pixel was slow.
        private static readonly int[] SkyList1 = { 0, 0, 0, 0, 0, 2, 2, 3, 5, 0, 3, 5 };
    }
}
