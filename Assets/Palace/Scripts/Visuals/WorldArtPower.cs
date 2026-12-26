using UnityEngine;

namespace Palace
{
    // Three worlds of overwhelming power, all our own: every path there could be, a hall where nothing is where it seems, and a star that splits the land.
    public static partial class ThemeArt
    {
        private static Color PowerScenes(TableWorld world, Vector2 p)
        {
            switch (world)
            {
                case TableWorld.Fates: return FateSky(p);
                case TableWorld.Mirrors: return MirrorHall(p);
                case TableWorld.Heaven: return HighSky(p);
                case TableWorld.Eyes: return EyeDark(p);
                default: return SplitLand(p);
            }
        }

        // Thousand Fates: threads that fork again and again on their way out. WorldView sends lights along the same paths.
        public const int FateRoots = 7;
        public const float FateStart = 0.17f, FateY = 0.04f;
        public static float FateBend(float r) => 0.022f * Mathf.Sin(r * 7f) + 0.05f * r;

        private static float FateThread(Vector2 q, float r, out float fork)
        {
            fork = 0f;
            float deep = Mathf.Log(r / FateStart, 2f);
            if (deep < 0f) return 0f;
            int level = Mathf.FloorToInt(deep);
            float t = deep - level, count = FateRoots * (1 << level), arc = Mathf.PI * 2f * r / count;
            float turn = Mathf.Repeat(Mathf.Atan2(q.y, q.x) / (Mathf.PI * 2f) - FateBend(r), 1f) * count;
            int cell = Mathf.FloorToInt(turn);
            float across = turn - cell - 0.5f, open = 0.25f * Mathf.SmoothStep(0f, 1f, t), d = Mathf.Abs(Mathf.Abs(across) - open) * arc;
            float strong = 0.35f + 0.65f * Mathf.Lerp(CodeCosmetics.Hash(cell >> 1, level + 59), CodeCosmetics.Hash(cell, level + 60), t);
            fork = Mathf.Exp(-V(across * arc, t * r * 0.69f).magnitude * 60f) + Mathf.Exp(-V((Mathf.Abs(across) - 0.25f) * arc, (1f - t) * r * 0.69f).magnitude * 60f); // where it last split, and where it will next
            fork *= K(deep * 4f);
            return (Mathf.Exp(-d * 420f) + 0.28f * Mathf.Exp(-d * 60f)) * strong * Mathf.Pow(0.82f, deep) * K(deep * 5f);
        }

        private static Color FateSky(Vector2 p)
        {
            Vector2 q = p - V(0f, FateY);
            float r = q.magnitude + 0.001f, warp = Rough(p.x * 1.7f, p.y * 1.7f), n = Rough(p.x * 2.8f + warp * 2f, p.y * 2.8f);
            Color c = Color.Lerp(C(0x0E3A40), C(0x03090F), K(r * 0.95f));
            c += C(0x1E9A8C) * (n * n * Mathf.Exp(-r * 1.1f) * 0.6f) + C(0x7A5AC0) * (K(n * 1.8f - 0.8f) * K(r - 0.35f) * 0.28f);
            c += C(0xFFE6B0) * (Mathf.Exp(-r * 4.2f) * 0.75f);
            float thread = FateThread(q, r, out float fork);
            c += Color.Lerp(C(0xFFF4D8), C(0xE8A83A), K(r * 1.3f)) * (thread * 0.85f) + C(0xFFF8E0) * (fork * 0.95f);
            c += C(0xE8FFF8) * (Stars(p, 0.052f, 0.76f) * 0.7f);
            return c;
        }

        // A great measuring ring: fine marks, longer ones between, and beads on a second band.
        public static Color FateRing(Vector2 p, float px, int kind)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f) + 0.5f;
            int marks = 72 + kind * 24;
            float edge = Mathf.Min(Mathf.Abs(r - 0.955f) - 0.012f, Mathf.Abs(r - 0.80f) - 0.006f), cell = Mathf.Repeat(a * marks, 1f) - 0.5f;
            int which = Mathf.FloorToInt(a * marks);
            float length = which % 6 == 0 ? 0.11f : which % 3 == 0 ? 0.07f : 0.035f;
            float mark = Mathf.Max(Mathf.Abs(cell) * Mathf.PI * 2f * r / marks - 0.0055f, Mathf.Max(0.945f - length - r, r - 0.945f));
            float seg = Mathf.PI * 2f / (6 + kind * 2), b = Mathf.Repeat(a * Mathf.PI * 2f, seg) - seg * 0.5f;
            Vector2 bead = V(Mathf.Cos(b), Mathf.Sin(b)) * r - V(0.80f, 0f);
            float ring = Mathf.Min(Mathf.Abs(bead.magnitude - 0.055f) - 0.009f, bead.magnitude - 0.02f);
            if (bead.magnitude < 0.055f) edge = Mathf.Max(edge, 0.04f - bead.magnitude); // the band stops for each bead
            float d = Mathf.Min(edge, Mathf.Min(mark, ring));
            Color c = Color.Lerp(C(0xB8791E), C(0xFFF3C8), 0.5f + 0.5f * Mathf.Sin(a * Mathf.PI * 4f + 1f + p.y));
            c.a = K(K(0.5f - d / px) + 0.35f * Mathf.Exp(-Mathf.Max(0f, d) * 46f));
            return c;
        }

        // The hourglass everything runs out from: gold ends, clear glass, and sand made of light.
        public static Color FateGlass(Vector2 p, float px)
        {
            float x = Mathf.Abs(p.x), y = Mathf.Abs(p.y), wide = 0.035f + 0.31f * Mathf.SmoothStep(0f, 1f, y / 0.5f) - 0.05f * K((y - 0.5f) * 5f);
            float glass = Mathf.Max((x - wide) * 0.75f, y - 0.68f), cap = Mathf.Max(x - 0.40f, Mathf.Abs(y - 0.72f) - 0.045f), lip = Mathf.Max(x - 0.31f, Mathf.Abs(y - 0.80f) - 0.035f);
            float post = Mathf.Max(Mathf.Abs(x - 0.365f) - 0.016f, y - 0.7f), gold = Mathf.Min(post, Mathf.Min(cap, lip)), all = Mathf.Min(glass, gold);
            Color c = Fade(C(0xFFE09A), Mathf.Exp(-Mathf.Max(0f, all) * 7f) * 0.7f * K((1f - p.magnitude) * 4f));
            Color inside = Color.Lerp(C(0x0F4A50), C(0x9AF4E4), K(Mathf.Pow(x / Mathf.Max(0.02f, wide), 3f) * 0.8f + 0.12f));
            float sand = p.y > 0f ? p.y - 0.33f + 0.10f * (1f - K(x * 4f)) : p.y + 0.36f - 0.2f * (1f - K(x * 3.2f)); // a dip above, a heap below
            float grain = 0.75f + 0.5f * CodeCosmetics.Hash(Mathf.FloorToInt((p.x + 1f) * 90f), Mathf.FloorToInt((p.y + 1f) * 90f));
            Lay(ref inside, Color.Lerp(C(0xF2A630), C(0xFFF4CC), K(0.9f - x * 2.2f)) * grain, sand, px * 2f);
            inside += C(0xFFF6D8) * (Mathf.Exp(-x * 75f) * (p.y < 0.3f ? 1f : 0f) + 0.5f * Mathf.Exp(-p.magnitude * 9f));
            inside += Color.white * (0.55f * Bump(p.x + 0.62f * wide, 0f, 0.022f));
            inside.a = 1f;
            Lay(ref c, inside, glass, px);
            Color metal = Color.Lerp(C(0x9A5A16), C(0xFFF3C4), K(0.5f + 0.5f * Mathf.Cos(p.x * 9f - 0.8f)));
            metal.a = 1f;
            Lay(ref c, metal, gold, px);
            return c;
        }

        public static Color Hall(Vector2 p) { Color c = MirrorHall(p); c.a = 1f; return c; } // for the burn that goes with it

        // Hall of Illusions: arches inside arches for ever, over a floor of black glass.
        private static Color MirrorHall(Vector2 p)
        {
            const float floor = -0.2f;
            bool below = p.y < floor;
            Vector2 q = below ? V(p.x + 0.006f * Mathf.Sin(p.y * 170f), 2f * floor - p.y) : p;
            Color c = Color.Lerp(C(0x8A46C8), C(0x150828), K(V(q.x * 0.55f, q.y - 0.02f).magnitude * 1.5f));
            c += C(0xD08AFF) * (Fall(q.x * 0.8f, q.y - 0.02f, 3.2f) * 0.75f) + C(0xA8FFE4) * (Fall(q.x, q.y + 0.1f, 5f) * 0.35f);
            for (int i = 7; i >= 0; i--) // the nearest arch is drawn last
            {
                float s = Mathf.Pow(0.72f, i), wide = 1.32f * s, tall = 0.62f * s, foot = floor;
                float sway = 0.05f * (1f - s) * Mathf.Sin(i * 1.9f);
                float x = q.x - sway, y = q.y - foot;
                float arch = y > tall * 0.45f ? V(x / wide, (y - tall * 0.45f) / (tall * 0.85f)).magnitude - 1f : Mathf.Abs(x) / wide - 1f;
                arch *= Mathf.Min(wide, tall);
                float rim = 0.055f * s + 0.004f, d = -arch; // above 0 = inside the opening
                if (d > 0.35f) continue;
                Color wall = Color.Lerp(C(0x7A48B4), C(0x120822), K(s * 1.1f)) * (0.6f + 0.6f * Rough(x / s * 3f + i * 7f, y / s * 3f));
                float band = Mathf.Abs(d + rim * 0.5f) - rim * 0.5f;
                Color silver = Color.Lerp(C(0x4A3470), C(0xF0E0FF), K(0.35f + 0.5f * Mathf.Sin(x / s * 7f + y / s * 9f + i))) * Mathf.Lerp(0.9f, 0.55f, s);
                wall.a = silver.a = 1f;
                Lay(ref c, wall, d, WorldPx);
                Lay(ref c, silver, band, WorldPx);
                c += Color.Lerp(C(0xC080FF), C(0xFF8AD0), i % 2) * (Mathf.Exp(-Mathf.Abs(d) / (0.05f * s + 0.006f)) * 0.24f);
            }
            if (below)
            {
                float deep = K((floor - p.y) * 1.8f);
                c = Color.Lerp(c * 0.62f, C(0x07050F), deep * 0.8f);
                float tile = Mathf.Min(Mathf.Abs(Mathf.Repeat(p.x / (floor - p.y + 0.06f) * 0.42f, 1f) - 0.5f), Mathf.Abs(Mathf.Repeat(0.34f / (floor - p.y + 0.06f), 1f) - 0.5f));
                c += C(0xFFC4DC) * (Mathf.Exp(-tile * 60f) * 0.10f * (1f - deep * 0.6f));
            }
            return c;
        }

        // A standing mirror; each one shows a different place, with still water in front. The last three are for the great mirror.
        public const int MirrorKinds = 6;
        private static float MirrorShape(Vector2 q) => (q.y > 0.28f ? V(q.x, (q.y - 0.28f) / 0.64f).magnitude - 1f : q.y < -0.6f ? V(q.x, (q.y + 0.6f) / 0.32f).magnitude - 1f : Mathf.Abs(q.x) - 1f) * 0.5f;

        public static Color Mirror(Vector2 p, float px, int kind)
        {
            Vector2 q = V(p.x / 0.56f, p.y);
            float shape = MirrorShape(q), d = shape + 0.02f, glass = shape + 0.115f;
            Color c = Fade(C(PowerList1[kind % 2]), 0.4f * Mathf.Exp(-Mathf.Max(0f, d) * 14f) * K((1f - Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y))) * 7f));
            Color silver = Color.Lerp(C(0x3E2A5E), C(0xF6EAFF), K(0.5f + 0.5f * Mathf.Sin(p.x * 6f + p.y * 9f) + 0.08f * Mathf.Sin((p.x - p.y) * 46f)));
            silver.a = 1f;
            Lay(ref c, silver, d, px * 1.3f);
            Color low = C(PowerList2[kind]), high = C(PowerList3[kind]);
            const float shore = -0.34f;
            bool wet = p.y < shore;
            Vector2 at = p;
            if (wet) p = V(p.x + 0.018f * Mathf.Sin(p.y * 95f + 3f * Mathf.Sin(p.x * 9f)), 2f * shore - p.y);
            Color inside = Color.Lerp(low, high, K(p.y * 0.62f + 0.5f + 0.3f * (Rough(p.x * 3f + kind * 7f, p.y * 5f) - 0.5f)));
            if (kind >= 6) inside += C(0xF4E8FF) * (Stars(p, 0.075f, 0.62f) * 0.8f * K(p.y * 3f));
            float land = p.y + 0.26f - 0.3f * (Rough(p.x * (2.5f + kind) + kind * 11f, kind) - 0.4f);
            Lay(ref inside, Color.Lerp(low, Color.black, 0.68f), land, px * 2f);
            float orb = Circle(p, kind >= 6 ? 0f : 0.12f - 0.08f * (kind % 4), 0.32f, kind >= 6 ? 0.2f : 0.12f + 0.02f * (kind % 3));
            inside += C(0xFFF4E4) * (K(0.5f - orb / px) * 0.75f + Mathf.Exp(-Mathf.Max(0f, orb) * 8f) * 0.28f) * (land > 0f ? 1f : 0f);
            if (wet)
            {
                inside *= 0.72f;
                float path = Mathf.Exp(-Mathf.Abs(at.x) * 9f) * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(at.y * 120f + 5f * Rough(at.x * 8f, at.y * 8f)), 3f);
                inside += C(0xFFF0FF) * (path * 0.6f + 0.35f * Mathf.Exp(-(shore - at.y) * 60f));
            }
            p = at;
            float sheen = p.x * 0.9f + p.y * 0.5f;
            inside += Color.white * (0.24f * Bump(sheen, 0.26f, 0.07f) + 0.15f * Bump(sheen, 0.42f, 0.025f));
            inside.a = 1f;
            Lay(ref c, inside, glass, px);
            return c;
        }

        // Starbreaker: a canyon torn open under a hole punched through the clouds.
        private static Color SplitLand(Vector2 p)
        {
            const float land = -0.3f;
            float x = Mathf.Abs(p.x);
            Color c = Color.Lerp(C(0x7A2A3E), C(0x070A20), K((p.y + 0.3f) * 1.25f + x * 0.22f));
            c += C(0xF4F0FF) * (Stars(p, 0.05f, 0.74f) * 0.8f * K(p.y * 2.4f));
            Vector2 ring = V(p.x, (p.y - 0.5f) / 0.3f); // clouds blown back in rings
            float r = ring.magnitude, a = Mathf.Atan2(ring.y, ring.x), puff = Rough(Mathf.Cos(a) * 2.4f + r * 1.4f, Mathf.Sin(a) * 2.4f - r * 2f);
            float cloud = K((0.5f + 0.5f * Mathf.Sin(r * 15f - puff * 5f)) * 0.7f + puff * 0.9f - 0.62f) * K((r - 0.24f) * 5f) * K((1.9f - r) * 1.4f);
            Color lit = Color.Lerp(C(0xFFE2A0), Color.Lerp(C(0xD05A3E), C(0x231A3C), K(r * 0.95f - 0.55f)), K(r * 1.6f - 0.3f));
            c = Color.Lerp(c, lit, cloud * 0.88f);
            c += C(0xFFC860) * (Mathf.Exp(-x * 5f) * 0.55f) + C(0xFF7A40) * (Fall(p.x * 0.6f, (p.y - land) * 1.3f, 2.6f) * 0.55f);
            for (int i = 0; i < 3; i++) // cliffs leaning away from the light
            {
                float out1 = x - (0.24f + 0.17f * i), h = land - 0.05f * i + (0.16f + 0.17f * i) * K(out1 * 3.4f) + 0.20f * K(out1 * 1.1f) + 0.14f * (Rough(p.x * (4f + i) + i * 9f, i + 3f) - 0.5f) * K(out1 * 5f);
                float strata = 0.8f + 0.35f * Mathf.Sin(p.y * 80f + 7f * Rough(p.x * 5f, p.y * 3f + i));
                Color rock = Color.Lerp(C(0x7A3236), C(0x0E0916), K(i * 0.36f + out1 * 0.75f)) * strata;
                rock += C(0xFFC46A) * (Mathf.Exp(-Mathf.Max(0f, out1) * 9f) * 0.42f * Rough(p.x * 13f, p.y * 13f));
                rock.a = 1f;
                Lay(ref c, rock, p.y - h, WorldPx * 1.2f);
                c += C(0xFFB45A) * (Mathf.Exp(-Mathf.Abs(p.y - h) * 90f) * 0.3f * K(1f - out1));
            }
            float ground = land - 0.12f + 0.06f * x - p.y;
            if (ground > 0f)
            {
                Vector2 g = V(p.x, (p.y - land + 0.08f) * 2.3f);
                float ga = Mathf.Atan2(g.y, g.x), gr = g.magnitude, wob = Rough(p.x * 6f, p.y * 9f) - 0.5f;
                float crack = Mathf.Abs(Mathf.Repeat(ga * 2.9f + wob * (0.8f + gr), 1f) - 0.5f) * (0.2f + gr);
                Color soil = Color.Lerp(C(0x3A1620), C(0x07050C), K(gr * 0.8f)) * (0.6f + 0.8f * Rough(p.x * 9f, p.y * 18f));
                soil += C(0xFFD070) * ((Mathf.Exp(-crack * 60f) * 1.1f + Mathf.Exp(-crack * 14f) * 0.26f) * K(1.35f - gr));
                soil.a = 1f;
                Lay(ref c, soil, -ground, WorldPx * 1.5f);
            }
            return c;
        }

        // The column of light: white down the middle, torn at the edges. It stretches to any height.
        public static Color LightPillar(Vector2 p)
        {
            float torn = Threads(p.x * 5f, p.y * 1.7f, 1.6f), wide = 0.26f + 0.3f * Mathf.Pow(K(-p.y), 6f) + 0.05f * torn, x = Mathf.Abs(p.x) / wide;
            float core = Mathf.Exp(-x * x * 3.2f), soft = Mathf.Exp(-x * 1.35f);
            return Fade(Color.Lerp(Color.Lerp(C(0xFF7A2E), C(0xFFD060), K(soft * 1.5f)), Color.white, core), K(core + soft * (0.35f + 0.65f * torn) * 0.7f) * K((1f - Mathf.Abs(p.x)) * 3f) * Mathf.SmoothStep(0f, 1f, K((p.y + 1f) * 4.5f - 0.5f * Mathf.Abs(p.x))));
        }

        // The star itself: four long points, four short, burning white.
        public static Color BreakerStar(Vector2 p, float px)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), four = Mathf.Abs(Mathf.Sin(a * 2f)), eight = Mathf.Abs(Mathf.Cos(a * 2f));
            float reach = 0.17f + 0.78f * Mathf.Pow(1f - four, 7f) + 0.34f * Mathf.Pow(1f - eight, 8f), d = r - reach;
            Color c = Fade(C(0xFFB83E), (Mathf.Exp(-Mathf.Max(0f, d) * 11f) * 0.7f + Mathf.Exp(-r * 4f) * 0.4f) * K((1f - r) * 6f));
            Color skin = Color.Lerp(C(0xFFFFFF), C(0xFFC23A), K(r * 1.5f - 0.12f));
            skin.a = 1f;
            Lay(ref c, skin, d * 0.45f, px * 2f);
            return c;
        }

        // Fixed lists used while painting: making them again for every pixel was slow.
        private static readonly int[] PowerList1 = { 0xC07AFF, 0xFF8AC8 };
        private static readonly int[] PowerList2 = { 0xFF7A3A, 0x0E4A3A, 0x2A3A8A, 0xB8E4F4, 0x6A0E1E, 0xF0C060, 0xE07AFF, 0xFF5A8A, 0x7AC8FF };
        private static readonly int[] PowerList3 = { 0x5A1A5E, 0x7AE8A0, 0x05060F, 0x4A7AB4, 0xFF9A3A, 0x3A8AA8, 0x1C0A48, 0x2A0838, 0x120E50 };
    }
}
