using UnityEngine;

namespace Palace
{
    // The scenery of the no-table worlds (WorldView): one wide painting behind everything for each, and the pictures that move in front of it.
    public static partial class ThemeArt
    {
        private const float WorldPx = 3f / 1280f; // one painted pixel

        private static float Rough(float x, float y) => CodeCosmetics.Fbm(V(x + 40f, y + 40f)); // 0 to 1
        private static float Fall(float x, float y, float speed) => Mathf.Exp(-V(x, y).magnitude * speed);
        private static float K(float x) => Mathf.Clamp01(x);

        // The whole scene. p.x runs -1.5 to 1.5 and p.y -0.75 to 0.75 (the screen's units divided by 1000).
        public static Color WorldScene(TableWorld world, Vector2 p)
        {
            Color c;
            switch (world)
            {
                case TableWorld.Kraken: c = DeepSea(p); break;
                case TableWorld.Dragon: c = DragonCave(p); break;
                case TableWorld.Hole: c = Space(p); break;
                case TableWorld.Forest: c = MoonWood(p); break;
                case TableWorld.Train: c = Viaduct(p); break;
                case TableWorld.Moon: c = RedMoon(p); break;
                case TableWorld.Gold: c = Desert(p); break;
                case TableWorld.Paper: c = PaperHills(p); break;
                case TableWorld.Isles: c = CloudSea(p); break;
                case TableWorld.Circle: c = Sanctum(p); break;
                default: c = MoreScenes(world, p); break;
            }
            c *= 1f - 0.45f * K(V(p.x / 1.5f, p.y / 0.95f).magnitude - 0.45f); // darker towards the corners
            float grain = (CodeCosmetics.Hash(Mathf.RoundToInt(p.x * 9000f), Mathf.RoundToInt(p.y * 9000f)) - 0.5f) / 90f; // hides steps in the dark shades
            return new Color(K(c.r + grain), K(c.g + grain), K(c.b + grain), 1f);
        }

        private static float Stars(Vector2 p, float cell, float rare)
        {
            Vector2 q = p / cell;
            int x = Mathf.FloorToInt(q.x), y = Mathf.FloorToInt(q.y);
            float h = CodeCosmetics.Hash(x, y);
            if (h < rare) return 0f;
            var at = V(CodeCosmetics.Hash(x + 71, y), CodeCosmetics.Hash(x, y + 53)) * 0.7f + V(0.15f, 0.15f);
            float d = (q - V(x, y) - at).magnitude * cell, size = 0.0016f + 0.0032f * Mathf.Pow(CodeCosmetics.Hash(x + 9, y + 9), 4f);
            return K(1.2f - d / (size + WorldPx * 0.6f)) * (0.35f + 0.65f * CodeCosmetics.Hash(x + 3, y + 17));
        }

        // A round moon with craters; returns how much of it covers this point.
        private static float MoonAt(Vector2 p, float x, float y, float r, out float shade)
        {
            Vector2 q = (p - V(x, y)) / r;
            shade = 0.72f + 0.5f * (Rough(q.x * 1.7f + x * 9f, q.y * 1.7f) - 0.35f) - 0.3f * K(Rough(q.x * 3.4f, q.y * 3.4f + 7f) * 3f - 1.75f) - 0.25f * K(q.magnitude - 0.55f);
            return K(0.5f - (q.magnitude - 1f) * r / WorldPx);
        }

        // Kraken's Deep: light falling from far above onto drowned rocks.
        private static Color DeepSea(Vector2 p)
        {
            float up = K((p.y + 0.75f) / 1.5f), ang = (p.x - 0.1f) / (1.9f - p.y);
            Color c = Color.Lerp(C(0x01060C), C(0x0B4A56), Mathf.Pow(up, 1.4f));
            c += C(0x2FB0A8) * (Fall(p.x * 0.7f, p.y - 0.9f, 2f) * 0.6f);
            float shaft = Mathf.Sin(ang * 26f) + 0.6f * Mathf.Sin(ang * 47f + 1f) + 0.4f * Mathf.Sin(ang * 90f + 2f);
            c += C(0x7FF0E4) * (K(shaft * 0.55f) * 0.17f * up * up);
            c *= 0.75f + 0.5f * Rough(p.x * 2f, p.y * 2f);
            for (int i = 0; i < 3; i++)
            {
                float h = -0.62f - 0.07f * i + (0.42f - 0.08f * i) * Mathf.Pow(Mathf.Abs(p.x) / 1.5f, 2.2f) + 0.2f * (Rough(p.x * (2.2f + i) + i * 9f, i) - 0.5f);
                float d = p.y - h;
                Color rock = Color.Lerp(C(0x06303A), C(0x010406), i * 0.45f + K(-d * 2.4f)) * (0.7f + 0.6f * Rough(p.x * 7f, p.y * 9f + i));
                rock += C(0x2FC0B4) * (Mathf.Exp(-Mathf.Abs(d) * 60f) * 0.16f * (1f - i * 0.3f));
                rock.a = 1f;
                Lay(ref c, rock, d, WorldPx);
            }
            return c;
        }

        // Dragon's Hollow: a cavern lit by green fire, its floor deep in gold.
        private static Color DragonCave(Vector2 p)
        {
            float wall = Rough(p.x * 3f, p.y * 3.4f), crack = Mathf.Abs(Rough(p.x * 5f + 9f, p.y * 6f) - 0.5f);
            Color c = Color.Lerp(C(0x020A07), C(0x12382A), wall) * (0.55f + 0.45f * K(crack * 9f));
            c += C(0x1FD070) * (Fall(p.x * 0.55f, p.y + 0.62f, 2.3f) * 0.5f + Fall(p.x * 0.8f, p.y - 0.05f, 3.2f) * 0.18f);
            for (int layer = 0; layer < 2; layer++) // stone teeth hanging from the roof
            {
                float cell = layer == 0 ? 0.13f : 0.21f, q = p.x / cell + layer * 0.37f;
                float best = 9f;
                for (int n = -1; n <= 1; n++)
                {
                    int i = Mathf.FloorToInt(q) + n;
                    float at = i + 0.3f + 0.4f * CodeCosmetics.Hash(i, 3 + layer), len = 0.1f + 0.26f * CodeCosmetics.Hash(i, 11 + layer) + 0.34f * Mathf.Pow(Mathf.Abs(p.x) / 1.5f, 2f);
                    float down = (0.77f - p.y) / len;
                    best = Mathf.Min(best, (Mathf.Abs(q - at) * cell - 0.075f * (1f + layer * 0.5f) * Mathf.Pow(K(1f - down), 0.8f)) + (down > 1f ? (down - 1f) * len : 0f));
                }
                Color stone = Color.Lerp(C(0x0E2C22), C(0x020705), layer * 0.55f + 0.4f * K((p.y - 0.4f) * 3f));
                stone += C(0x35E890) * (Mathf.Exp(-Mathf.Abs(best) * 130f) * 0.22f);
                stone.a = 1f;
                Lay(ref c, stone, best, WorldPx);
            }
            float heap = -0.56f + 0.05f * Mathf.Sin(p.x * 5f + 1f) + 0.03f * Mathf.Sin(p.x * 13f) + 0.2f * Mathf.Pow(Mathf.Abs(p.x) / 1.5f, 2f), g = p.y - heap;
            if (g < WorldPx)
            {
                Vector2 q = V(p.x / 0.036f, p.y / 0.022f); // coins, lying every way
                int row = Mathf.FloorToInt(q.y);
                q.x += (row & 1) * 0.5f;
                int col = Mathf.FloorToInt(q.x);
                float h = CodeCosmetics.Hash(col, row);
                Vector2 f = V(q.x - col - 0.5f, (q.y - row - 0.5f) * (0.8f + h * 0.7f));
                float coin = K((0.52f - f.magnitude) * 7f), shine = K(0.6f - (f - V(-0.15f, 0.2f)).magnitude * 1.6f);
                Color gold = Color.Lerp(C(0x2A1604), Color.Lerp(C(0xA8691A), C(0xFFD35A), h * h + shine * 0.6f), coin);
                gold = Color.Lerp(gold, C(0x37E88C) * 0.8f, 0.16f) * Mathf.Lerp(0.95f, 0.3f, K(-g * 4f));
                gold.a = 1f;
                Lay(ref c, gold, g, WorldPx);
            }
            return c;
        }

        // Edge of Nothing: a violet and orange cloud of gas across the stars.
        private static Color Space(Vector2 p)
        {
            float tilt = p.y - p.x * 0.33f, wide = Mathf.Exp(-tilt * tilt * 4.5f);
            float warp = Rough(p.x * 1.4f, p.y * 1.4f), n = Rough(p.x * 1.9f + warp * 1.6f, p.y * 1.9f + warp), m = Rough(p.x * 3.6f - warp * 2f, p.y * 3.6f + 9f);
            Color c = C(0x04030E);
            c += C(0x6A2AC8) * (n * n * wide * 0.85f);
            c += C(0xFF6A2A) * (K(m * 1.9f - 0.75f) * wide * n * 0.62f);
            c += C(0x1E5AD0) * (K(1.2f - n * 1.7f) * 0.16f);
            c *= 1f - 0.55f * K(Rough(p.x * 4.5f + 3f, p.y * 4.5f + warp * 3f) * 2.6f - 1.45f) * wide; // dust in front of it
            c += C(0xFFF2E0) * (Stars(p, 0.05f, 0.72f) * 0.9f + Stars(p + V(0.3f, 0.7f), 0.021f, 0.9f) * 0.5f);
            return c;
        }

        // Firefly Forest: old trees fading into moonlit mist.
        private static Color MoonWood(Vector2 p)
        {
            Color c = Color.Lerp(C(0x1C5F74), C(0x061A2C), K(V((p.x - 0.55f) * 0.62f, p.y - 0.36f).magnitude * 1.15f));
            c += C(0xE8FFF0) * (Stars(p, 0.06f, 0.75f) * 0.5f * K(p.y * 2f));
            float moon = MoonAt(p, 0.55f, 0.36f, 0.17f, out float shade);
            c += C(0xBFF5E8) * (Fall(p.x - 0.55f, p.y - 0.36f, 4.2f) * 0.55f);
            c = Color.Lerp(c, C(0xE6FFF2) * shade, moon);
            for (int i = 0; i < 4; i++)
            {
                float near = i / 3f, cell = 0.15f + 0.1f * i, q = p.x / cell + i * 0.41f, best = 9f;
                Color wood = Color.Lerp(C(0x17505E), C(0x020A0D), Mathf.Pow(near, 0.7f));
                for (int n = -1; n <= 1; n++)
                {
                    int id = Mathf.FloorToInt(q) + n;
                    float h = CodeCosmetics.Hash(id, 20 + i), at = (id + 0.25f + 0.5f * h - i * 0.41f) * cell;
                    if (i > 1 && Mathf.Abs(at) < 0.5f + 0.15f * (i - 2)) continue; // a clearing in the middle
                    if (Mathf.Abs(p.x - at) > 0.36f) continue;
                    float bend = 0.03f * Mathf.Sin(p.y * 3f + h * 20f) * (1f + near), foot = Mathf.Exp(-(p.y + 0.5f + 0.05f * i) * 7f) * 0.028f;
                    float half = (0.011f + 0.02f * near) * (0.7f + 0.6f * h) + foot + 0.012f * K(p.y * 2f);
                    best = Mathf.Min(best, Mathf.Abs(p.x - at - bend) - half);
                    for (int b = 0; b < 3; b++) // boughs
                    {
                        float side = CodeCosmetics.Hash(id + b * 7, 31 + i) < 0.5f ? -1f : 1f, y = 0.12f + b * 0.17f + 0.1f * h;
                        best = Mathf.Min(best, Cone(p, V(at + bend, y), V(at + side * (0.13f + 0.09f * near), y + 0.13f), 0.007f + 0.009f * near, 0.001f));
                    }
                }
                float leaves = 0.62f - 0.05f * i - p.y - 0.32f * (Rough(p.x * 4f + i * 5f, p.y * 5f) - 0.5f) - 0.3f * Mathf.Pow(Mathf.Abs(p.x) / 1.5f, 2f) * (0.5f + near);
                float ground = p.y + 0.36f + 0.09f * i - 0.05f * Mathf.Sin(p.x * (2f + i) + i) - 0.03f * Rough(p.x * 14f, i);
                Lay(ref c, wood, Mathf.Min(best, Mathf.Min(leaves * 0.7f, ground)), WorldPx * 1.4f);
                float mist = K(Rough(p.x * 1.5f + i * 3f, p.y * 4f) * 1.5f - 0.35f) * Mathf.Exp(-Mathf.Abs(p.y + 0.24f + 0.08f * i) * 4.5f);
                c = Color.Lerp(c, C(0x5FC4C0), mist * 0.36f * (1f - near * 0.6f));
            }
            return c;
        }

        // Midnight Line: a stone viaduct over a misty valley.
        public const float RailY = 0.2f;
        private static Color Viaduct(Vector2 p)
        {
            Color c = Color.Lerp(C(0x1A4A5C), C(0x040A18), K((p.y + 0.15f) * 1.15f));
            c += C(0xE8FFFA) * (Stars(p, 0.05f, 0.74f) * 0.8f * K(p.y * 3f));
            c += C(0x9FF5E0) * (Fall(p.x + 0.62f, p.y - 0.42f, 3.8f) * 0.5f);
            float moon = MoonAt(p, -0.62f, 0.42f, 0.2f, out float shade);
            c = Color.Lerp(c, C(0xDCFFF4) * shade, moon);
            c = Color.Lerp(c, C(0x3E8C96), K(Rough(p.x * 1.3f, p.y * 5f) * 2.4f - 1.2f) * 0.4f * K(p.y * 3f + 0.3f)); // thin cloud
            for (int i = 0; i < 3; i++) // hills, then a pine wood
            {
                float x = p.x + i * 0.77f, h = 0.1f - 0.12f * i + Ridge(x * 1.5f, i) * 0.55f;
                Color hill = Color.Lerp(C(0x1B4654), C(0x061219), i * 0.42f);
                if (i > 0)
                {
                    float cell = 0.03f + 0.012f * i, q = x / cell, tip = -9f;
                    for (int n = -1; n <= 1; n++)
                    {
                        int id = Mathf.FloorToInt(q) + n;
                        float tall = (0.05f + 0.07f * CodeCosmetics.Hash(id, i)) * (0.7f + 0.5f * i), away = Mathf.Abs(q - id - 0.5f) * cell;
                        float saw = 0.012f * Mathf.Repeat((p.y - h) / 0.022f, 1f);
                        tip = Mathf.Max(tip, h + tall - away * 3.4f + saw - 0.01f);
                    }
                    h = Mathf.Max(h, tip);
                }
                Lay(ref c, hill, p.y - h, WorldPx * 1.3f);
                c = Color.Lerp(c, C(0x4FB0AC), Mathf.Exp(-Mathf.Abs(p.y + 0.12f + 0.12f * i) * 6f) * 0.25f * Rough(p.x * 2f + i, p.y * 5f));
            }
            // the viaduct
            float bay = Mathf.Repeat(p.x + 0.17f, 0.34f) - 0.17f, deck = Mathf.Max(p.y - RailY, RailY - 0.035f - p.y);
            float arch = V(bay, p.y - (RailY - 0.2f)).magnitude - 0.135f; // below 0 = the opening
            float opening = p.y < RailY - 0.2f ? Mathf.Abs(bay) - 0.135f : arch;
            float stone = Mathf.Max(p.y - RailY + 0.034f, -opening), all = Mathf.Min(deck, stone);
            Vector2 brick = V(p.x / 0.046f + (Mathf.FloorToInt(p.y / 0.02f) & 1) * 0.5f, p.y / 0.02f);
            float joint = Mathf.Min(Mathf.Abs(Mathf.Repeat(brick.x, 1f) - 0.5f) * 2f, Mathf.Abs(Mathf.Repeat(brick.y, 1f) - 0.5f) * 1.4f);
            Color wall = Color.Lerp(C(0x0E242E), C(0x1E4450), Rough(p.x * 9f, p.y * 9f)) * (joint > 0.62f ? 0.7f : 1f);
            wall += C(0x7FF0DC) * (Mathf.Exp(-Mathf.Abs(all) * 160f) * 0.3f);
            wall.a = 1f;
            Lay(ref c, wall, all, WorldPx);
            float fog = K((-0.12f - p.y) * 2.6f) * (0.45f + 0.75f * Rough(p.x * 1.8f, p.y * 3.4f));
            return Color.Lerp(c, C(0x1D5E64), K(fog * 0.9f));
        }

        // Crimson Moon: a huge red moon over black mountains and still water.
        private static Color RedMoon(Vector2 p)
        {
            const float shore = -0.17f;
            bool water = p.y < shore;
            Vector2 q = water ? V(p.x + 0.012f * Mathf.Sin(p.y * 190f + 5f * Rough(p.x * 5f, p.y * 9f)), 2f * shore - p.y) : p;
            Color c = Color.Lerp(C(0x5A0E18), C(0x0B0208), K(V(q.x * 0.6f, q.y - 0.2f).magnitude * 1.2f));
            c += C(0xFF5A3A) * (Fall(q.x, q.y - 0.2f, 2.6f) * 0.34f);
            c += C(0xFFD8C8) * (Stars(q, 0.06f, 0.8f) * 0.5f);
            float moon = MoonAt(q, 0f, 0.2f, 0.4f, out float shade);
            c = Color.Lerp(c, Color.Lerp(C(0x8E1220), C(0xF0603A), K(shade)), moon * 0.92f);
            float cloud = K(Rough(q.x * 1.2f, q.y * 7f) * 2.6f - 1.35f);
            c = Color.Lerp(c, C(0x24060E), cloud * 0.62f);
            for (int i = 0; i < 2; i++)
            {
                float peak = i == 0 ? Mathf.Max(0.36f - Mathf.Abs(q.x + 0.78f) * 0.62f, 0.27f - Mathf.Abs(q.x - 0.92f) * 0.5f) : 0f;
                float h = shore + Mathf.Max(0.05f, peak - 0.02f) * (i == 0 ? 1f : 0.7f) + 0.05f * (Rough(q.x * (5f + i * 6f), i * 4f) - 0.4f) + (i == 0 ? 0f : 0.06f * Mathf.Pow(Mathf.Abs(q.x), 2f));
                Color rock = i == 0 ? C(0x2E0812) : C(0x100308);
                if (i == 0 && q.y > shore + 0.22f + 0.03f * Mathf.Sin(q.x * 60f)) rock = C(0x9A4A48); // snow, red in this light
                Lay(ref c, rock, q.y - h, WorldPx * 1.3f);
            }
            if (water)
            {
                float deep = K((shore - p.y) * 1.9f);
                c = Color.Lerp(c * 0.62f, C(0x0A0206), deep * 0.72f);
                float glint = K(Mathf.Sin(p.y * 260f + 9f * Rough(p.x * 4f, p.y * 14f)) * 3f - 2f) * Mathf.Exp(-p.x * p.x * 7f);
                c += C(0xFF8A5A) * (glint * 0.3f * (1f - deep * 0.6f));
            }
            for (int i = 0; i < 9 && Mathf.Abs(p.x) > 0.72f; i++) // bamboo at the sides
            {
                float side = i % 2 == 0 ? -1f : 1f, at = side * (0.93f + 0.065f * i), lean = side * 0.05f * p.y, half = 0.010f + 0.004f * (i % 3);
                if (Mathf.Abs(p.x - at) > 0.25f) continue;
                float d = Mathf.Abs(p.x - at - lean) - half - 0.004f * Mathf.Exp(-Mathf.Abs(Mathf.Repeat(p.y / 0.19f + i * 0.31f, 1f) - 0.5f) * 40f);
                Color cane = Color.Lerp(C(0x12030A), C(0x4A1018), K((p.x - at - lean) * -side / half * 0.6f));
                Lay(ref c, cane, d, WorldPx);
                for (int leaf = 0; leaf < 5; leaf++)
                {
                    var root = V(at + side * 0.05f * (0.7f - leaf * 0.3f), 0.68f - leaf * 0.28f - i * 0.03f);
                    float way = (leaf + i) % 2 == 0 ? 1f : -1f;
                    Lay(ref c, C(0x0E0207), Mathf.Min(Cone(p, root, root + V(way * 0.12f, -0.05f), 0.011f, 0.001f), Cone(p, root, root + V(way * 0.08f, -0.1f), 0.01f, 0.001f)), WorldPx);
                }
            }
            return c;
        }

        // Valley of Gold: three pyramids under the stars, light pouring up from the tallest.
        private static Color Desert(Vector2 p)
        {
            const float floor = -0.14f;
            float up = K((p.y - floor) / 0.9f);
            Color c = Color.Lerp(C(0x9A4A1E), Color.Lerp(C(0x3A1C4A), C(0x06071E), K(up * 1.7f - 0.5f)), K(up * 2.4f));
            c += C(0xFFF0D0) * (Stars(p, 0.05f, 0.7f) * K(up * 2f - 0.4f));
            c += C(0xFFC050) * (Mathf.Exp(-Mathf.Abs(p.x) / (0.012f + 0.05f * K(p.y - 0.3f))) * K((p.y - 0.36f) * 9f) * 0.75f + Fall(p.x, p.y - 0.38f, 5f) * 0.4f);
            for (int i = 0; i < 3; i++)
            {
                float at = i == 0 ? 1.0f : i == 1 ? -0.92f : 0f, tip = i == 0 ? 0.17f : i == 1 ? 0.23f : 0.38f, slope = 0.78f;
                float d = (p.y - (tip - Mathf.Abs(p.x - at) * slope)) * 0.79f, ridge = p.x - at - (tip - p.y) * 0.24f; // the corner facing us
                float course = Mathf.Repeat(p.y / 0.026f, 1f), block = Mathf.Repeat(p.x / 0.055f + (Mathf.FloorToInt(p.y / 0.026f) & 1) * 0.5f, 1f);
                Color face = ridge < 0f ? Color.Lerp(C(0x7A431A), C(0xD08A35), K((p.y - floor) * 1.9f)) : Color.Lerp(C(0x2A1410), C(0x4A2616), K((p.y - floor) * 2f));
                face *= (0.82f + 0.36f * Rough(p.x * 16f, p.y * 16f)) * (course < 0.12f || block < 0.05f ? 0.72f : 1f);
                if (i < 2) face = Color.Lerp(face, C(0x5A2E2C), 0.35f); // farther off
                if (p.y > tip - 0.06f) face = Color.Lerp(C(0xFFB030), C(0xFFF6C8), ridge < 0f ? 0.7f : 0f); // the gold cap
                face.a = 1f;
                Lay(ref c, face, d, WorldPx);
            }
            for (int i = 0; i < 3; i++)
            {
                float h = floor - 0.13f * i + 0.07f * Mathf.Sin(p.x * (2.1f + i * 0.6f) + i * 2.2f) + 0.02f * Mathf.Sin(p.x * 6f + i), d = p.y - h;
                Color sand = Color.Lerp(C(0x9C5A22), C(0x1C0B08), K(-d * 2.6f + i * 0.17f));
                sand *= 0.88f + 0.2f * Mathf.Sin(p.y * 150f + p.x * 22f + 6f * Rough(p.x * 3f, p.y * 5f)) * K(-d * 9f);
                sand = Color.Lerp(sand, C(0xFFC46A), Mathf.Exp(-Mathf.Abs(d) * 90f) * 0.4f);
                sand.a = 1f;
                Lay(ref c, sand, d, WorldPx * 1.3f);
            }
            return c;
        }

        // Paper Sky: hills cut from coloured paper under a folded sun.
        private static Color PaperHills(Vector2 p)
        {
            Vector2 s = p - V(0f, 0.2f);
            float r = s.magnitude, a = Mathf.Atan2(s.y, s.x) / (Mathf.PI * 2f);
            Color c = Color.Lerp(C(0x6A3A78), C(0x1C1038), K(r * 0.95f)) * (Mathf.Repeat(a * 18f, 1f) < 0.5f ? 1f : 0.88f); // the sky, folded like a fan
            float gone = Mathf.Repeat(a * 32f, 1f), sun = r - 0.27f + 0.012f * Mathf.Abs(gone - 0.5f);
            c = Color.Lerp(c, C(0x120820), K(1f - Mathf.Max(0f, (p - V(0.02f, 0.18f)).magnitude - 0.27f) / 0.06f) * 0.5f);
            Color fold = Color.Lerp(C(0xC85A54), C(0xF2A070), gone < 0.5f ? 0.85f : 0.3f) * (r < 0.17f ? 1.08f : 0.95f);
            fold.a = 1f;
            Lay(ref c, fold, sun, WorldPx);
            for (int i = 0; i < 5; i++)
            {
                float x = p.x * (1.5f + i * 0.12f) + i, h = -0.02f - 0.13f * i + Ridge(x, i) * 0.55f + 0.1f * Mathf.Pow(Mathf.Abs(p.x) / 1.5f, 2f), d = p.y - h;
                c = Color.Lerp(c, C(0x0C0418), K(1f - d / 0.05f) * 0.5f); // its shadow on what's behind
                Color paper = i == 0 ? C(0x9A4A78) : i == 1 ? C(0x7A3878) : i == 2 ? C(0x56296A) : i == 3 ? C(0x38205A) : C(0x211444);
                paper *= Mathf.Repeat(x * 0.9f + d * 0.8f, 1f) < 0.5f ? 1f : 0.9f;
                paper = Color.Lerp(paper, C(0xFFD0C0), K(1.3f - Mathf.Abs(d) / 0.004f) * 0.55f);
                paper.a = 1f;
                Lay(ref c, paper, d, WorldPx);
            }
            return c * (0.95f + 0.1f * CodeCosmetics.Noise(p * 160f)); // the grain of the paper
        }

        // Floating Isles: dusk above a sea of cloud, with two moons and dancing lights.
        private static Color CloudSea(Vector2 p)
        {
            float up = K((p.y + 0.75f) / 1.5f);
            Color c = Color.Lerp(Color.Lerp(C(0xC8708E), C(0x3E5AA8), K(up * 2.3f - 0.35f)), C(0x0B1038), K(up * 1.7f - 0.62f));
            c += Color.white * (Stars(p, 0.055f, 0.72f) * K(up * 3f - 1.6f));
            for (int i = 0; i < 2; i++) // curtains of light
            {
                float line = 0.38f + 0.13f * i + 0.09f * Mathf.Sin(p.x * (2.4f + i) + i * 2f) + 0.04f * Mathf.Sin(p.x * 7f + i), d = p.y - line;
                float glow = d > 0f ? Mathf.Exp(-d * 6f) : Mathf.Exp(d * 34f);
                c += (i == 0 ? C(0x3CF0B8) : C(0xB07AFF)) * (glow * (0.24f + 0.14f * Mathf.Sin(p.x * 60f + 9f * Rough(p.x * 5f, 2f))));
            }
            for (int i = 0; i < 2; i++)
            {
                float moon = MoonAt(p, i == 0 ? -0.34f : -0.08f, i == 0 ? 0.47f : 0.58f, i == 0 ? 0.13f : 0.05f, out float shade);
                c = Color.Lerp(c, (i == 0 ? C(0xFFE8D0) : C(0xBFD8FF)) * shade, moon * 0.95f);
            }
            for (int i = 0; i < 4; i++) // heaped clouds
            {
                float x = p.x * (1.5f + i * 0.3f) + i * 3f, puff = Mathf.Abs(Mathf.Sin(x * 3.3f)) * 0.07f + Mathf.Abs(Mathf.Sin(x * 7.1f + i)) * 0.045f + 0.1f * Rough(x * 2f, i);
                float h = -0.28f - 0.12f * i + puff, d = p.y - h;
                Color cloud = Color.Lerp(i % 2 == 0 ? C(0xE89AB0) : C(0xB87CB4), C(0x3A2C6E), K(-d * 3.6f + i * 0.2f));
                cloud = Color.Lerp(cloud, C(0xFFE6DC), Mathf.Exp(-Mathf.Abs(d) * 50f) * 0.55f * (1f - i * 0.2f));
                cloud.a = 0.93f;
                Lay(ref c, cloud, d, WorldPx * 4f);
            }
            return c * 0.86f;
        }

        // Wizard's Circle: a ruined hall of tall arches, open to the night.
        private static Color Sanctum(Vector2 p)
        {
            const float floor = -0.3f;
            float glow = Fall(p.x * 0.8f, p.y + 0.05f, 1.9f);
            if (p.y < floor) // flagstones running away from us
            {
                float z = 0.1f / Mathf.Max(0.02f, floor - p.y + 0.03f), sx = p.x * z * 9f;
                float gap = Mathf.Min(Mathf.Abs(Mathf.Repeat(sx, 1f) - 0.5f), Mathf.Abs(Mathf.Repeat(z * 7f, 1f) - 0.5f));
                int id = Mathf.FloorToInt(sx) * 7 + Mathf.FloorToInt(z * 7f);
                Color slab = Color.Lerp(C(0x150E2A), C(0x33265C), CodeCosmetics.Hash(id, 5)) * (0.7f + 0.5f * Rough(sx * 2f, z * 20f));
                if (gap > 0.47f) slab *= 0.5f;
                return slab * (0.6f + 1.3f * glow) + C(0x8A4CFF) * (glow * 0.26f);
            }
            float bay = Mathf.Repeat(p.x + 0.25f, 0.5f) - 0.25f, ax = Mathf.Abs(bay);
            float point = V(ax + 0.13f, p.y - 0.2f).magnitude - 0.30f, straight = ax - 0.17f; // two circles meeting at the top
            float window = Mathf.Max(p.y > 0.2f ? point : straight, floor + 0.07f - p.y);
            Color night = Color.Lerp(C(0x2A3C9A), C(0x080A26), K((p.y + 0.2f) * 1.5f));
            night += C(0xC060FF) * (K(Rough(p.x * 2.2f, p.y * 2.2f) * 2f - 0.8f) * 0.3f);
            night += Color.white * Stars(p, 0.045f, 0.68f);
            float mull = Mathf.Min(Mathf.Abs(bay), Mathf.Abs(V(bay, p.y - 0.33f).magnitude - 0.075f)) - 0.006f; // stone tracery
            if (p.y > 0.26f && V(bay, p.y - 0.33f).magnitude < 0.07f) mull = 1f;
            Vector2 brick = V(p.x / 0.1f + (Mathf.FloorToInt(p.y / 0.05f) & 1) * 0.5f, p.y / 0.05f);
            Color wall = Color.Lerp(C(0x120B24), C(0x2C2050), Rough(p.x * 6f, p.y * 6f)) * (Mathf.Repeat(brick.x, 1f) < 0.04f || Mathf.Repeat(brick.y, 1f) < 0.08f ? 0.65f : 1f);
            wall *= 0.75f + 1.1f * glow;
            float column = 0.25f - ax; // round pillars between the windows
            if (column < 0.045f) wall = Color.Lerp(C(0x0E081C), C(0x5A4490), Mathf.Sqrt(K(1f - Mathf.Pow(column / 0.045f, 2f))) * (bay > 0f ? 0.75f : 0.5f)) * (0.65f + glow);
            wall += C(0xB48CFF) * (Mathf.Exp(-Mathf.Abs(window) * 90f) * 0.24f);
            wall.a = night.a = 1f;
            Color c = wall;
            Lay(ref c, night, window, WorldPx);
            Lay(ref c, C(0x150E28), Mathf.Max(mull, window), WorldPx);
            return c + C(0x8A4CFF) * (glow * 0.13f);
        }

        // what moves in front

        // A dragon's eyelids: a slanted opening in a wall of scales. The scales fade out at the edges.
        public static Color DragonLid(Vector2 p, float px)
        {
            float k = Mathf.Pow(K(1f - p.x * p.x / 0.74f), 1.1f) * 0.36f, y = p.y - 0.05f * Mathf.Sin(p.x * 2.4f), d = Mathf.Abs(y) - k;
            float edge = ScaleTile(p * 9f, out float id), away = Mathf.Max(0f, d);
            Color skin = Color.Lerp(C(0x0A5A38), C(0x35D890), id * 0.5f + 0.2f) * (1f - 0.6f * K((edge - 0.72f) * 4f));
            skin = Color.Lerp(skin, C(0xF0D070), Mathf.Exp(-away * 40f) * 0.7f);
            skin.a = K(1f - away * 3.4f) * K((1f - p.magnitude) * 4f) * 0.9f;
            Color c = skin;
            Lay(ref c, C(0x03140C), d, px);
            return c;
        }

        // The eye itself: gold fire round an upright slit.
        public static Color DragonIris(Vector2 p, float px)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), rays = 0.5f + 0.5f * Mathf.Sin(a * 26f + Mathf.Sin(r * 11f) * 2f);
            Color c = Color.Lerp(C(0xFFF2A0), C(0x2FB84A), K(r * 1.3f - 0.15f));
            c = Color.Lerp(c, C(0xFFB01E), rays * 0.6f * K(1.5f - r * 1.5f));
            c.a = K((0.9f - r) * 30f);
            Lay(ref c, C(0x052010), Mathf.Abs(r - 0.86f) - 0.03f, px);
            Lay(ref c, C(0x020604), V(p.x / 0.13f, p.y / 0.76f).magnitude * 0.13f - 0.13f, px);
            Lay(ref c, new Color(1f, 1f, 0.9f, 0.85f), Oval(p, -0.28f, 0.36f, 0.1f, 0.14f), px);
            return c;
        }

        // The middle of a black hole: the dark, its bright rim, and the light bent over the top. The gas is a picture of its own.
        public static Color HoleCore(Vector2 p, float px)
        {
            float r = p.magnitude, bent = (r - 0.44f) / 0.075f, arc = Mathf.Exp(-bent * bent) * K(p.y * 5f + 0.55f);
            var c = new Color(1f, 0.5f, 0.35f, Mathf.Exp(-Mathf.Max(0f, r - 0.34f) * 6.5f) * 0.55f * K((1f - r) * 5f));
            c = Over2(c, new Color(1f, 0.72f, 0.42f, arc * 0.9f));
            Lay(ref c, new Color(0.004f, 0.002f, 0.012f), r - 0.33f, px);
            Lay(ref c, C(0xFFF2D2), Mathf.Abs(r - 0.335f) - 0.01f, px);
            return c;
        }

        // A planet lit from the left, with a ring if asked.
        public static Color Planet(Vector2 p, float px, Color light, Color dark, bool ring)
        {
            Color c = Color.clear;
            Vector2 q = Turn(p, 18f);
            float body = ring ? 0.5f : 0.9f, oval = V(q.x, q.y / 0.24f).magnitude;
            Color band = Color.Lerp(light, Color.white, 0.3f + 0.3f * Mathf.Sin(oval * 60f));
            band.a = 0.75f * K((oval - 0.62f) * 30f) * K((0.97f - oval) * 30f) * (Mathf.Abs(oval - 0.81f) < 0.012f ? 0.2f : 1f);
            float r = p.magnitude;
            Color ground = Color.Lerp(dark, light, K(0.5f + 0.4f * Mathf.Sin(q.y / body * 9f + 2.5f * Rough(q.x * 3f, q.y * 5f)) + 0.3f * (Rough(q.x * 6f, q.y * 9f) - 0.5f)));
            ground *= Mathf.Lerp(0.08f, 1.1f, K(0.62f - (p.x * 0.75f - p.y * 0.5f) / body * 0.75f));
            ground.a = 1f;
            Lay(ref c, ground, r - body, px);
            if (ring && (q.y < 0f || r > body)) c = Over2(c, band);
            return c;
        }

        // A bubble: a thin bright skin with a shine on it.
        public static Color Bubble(Vector2 p, float px)
        {
            float r = p.magnitude;
            var c = new Color(1f, 1f, 1f, (0.08f + 0.6f * Mathf.Pow(K(r / 0.88f), 6f)) * K((0.9f - r) / px * 0.7f + 0.5f));
            Lay(ref c, new Color(1f, 1f, 1f, 0.9f), Oval(Turn(p - V(-0.34f, 0.4f), 45f), 0f, 0f, 0.09f, 0.2f), px * 3f);
            return c;
        }

        // The train's headlight, spreading to the right.
        public static Color LampBeam(Vector2 p, float px)
        {
            float k = (p.x + 1f) * 0.5f, half = 0.05f + 0.5f * k, edge = Mathf.Abs(p.y) / half;
            return new Color(1f, 1f, 1f, K(1f - edge * edge) * Mathf.Pow(1f - k, 1.4f));
        }

        // A jellyfish, pale so it can be tinted.
        public static Color Jelly(Vector2 p, float px)
        {
            Color c = Color.clear;
            for (int i = 0; i < 6; i++)
            {
                float at = -0.4f + i * 0.16f, y = K((0.2f - p.y) / 1.15f), x = p.x - at * (1f - y * 0.3f) - 0.07f * Mathf.Sin(p.y * 7f + i * 1.7f);
                float d = Mathf.Abs(x) - (i % 2 == 0 ? 0.012f : 0.03f) * (1f - y);
                if (p.y < 0.2f && p.y > -0.95f) Lay(ref c, new Color(0.85f, 0.95f, 1f, 0.6f * (1f - y)), d, px * 2f);
            }
            float bell = Mathf.Max(Oval(p, 0f, 0.16f, 0.62f, 0.62f), 0.14f - p.y + 0.035f * Mathf.Cos(p.x * 22f)), rim = Mathf.Exp(bell * 9f);
            Lay(ref c, new Color(0.8f + 0.2f * rim, 0.9f + 0.1f * rim, 1f, 0.28f + 0.6f * rim), bell, px * 1.5f);
            Lay(ref c, new Color(1f, 1f, 1f, 0.5f), Oval(p, -0.22f, 0.5f, 0.1f, 0.06f), px * 4f);
            return c;
        }

        // A glowing mushroom.
        public static Color Mushroom(Vector2 p, float px, Color cap)
        {
            Color c = Color.clear;
            float stem = Mathf.Max(Mathf.Abs(p.x - 0.05f * Mathf.Sin(p.y * 3f)) - 0.13f - 0.08f * K(-0.4f - p.y), Mathf.Max(-0.92f - p.y, p.y - 0.1f));
            Color flesh = Color.Lerp(C(0x3A6A78), C(0xE6FFF6), K(0.55f - p.x * 2.4f) * K(p.y + 1.15f));
            flesh.a = 1f;
            Lay(ref c, flesh, stem, px);
            Vector2 q = V(p.x, p.y - 0.02f + 0.12f * p.x * p.x);
            float top = Mathf.Max(Oval(q, 0f, 0f, 0.86f, 0.74f), -q.y), gills = Oval(q, 0f, 0f, 0.84f, 0.13f);
            Color under = Color.Lerp(cap, Color.white, 0.55f) * (0.75f + 0.25f * Mathf.Sin(Mathf.Atan2(q.y - 0.3f, q.x) * 40f));
            under.a = 1f;
            Lay(ref c, under, gills, px);
            Color skin = Color.Lerp(cap * 0.45f, Color.Lerp(cap, Color.white, 0.35f), K(0.75f - V(p.x + 0.25f, q.y - 0.45f).magnitude * 0.9f));
            foreach (var spot in WorldList1)
                skin = Color.Lerp(skin, Color.Lerp(cap, Color.white, 0.8f), K((0.09f - V(q.x - spot.x, (q.y - spot.y) * 1.2f).magnitude) * 30f));
            skin.a = 1f;
            Lay(ref c, skin, top, px);
            return c;
        }

        // Two round owl eyes in the dark.
        public static Color OwlEyes(Vector2 p, float px, Color glow)
        {
            Color c = Color.clear;
            var e = V(Mathf.Abs(p.x) - 0.46f, p.y);
            float r = e.magnitude;
            c = new Color(glow.r, glow.g, glow.b, Mathf.Exp(-Mathf.Max(0f, r - 0.3f) * 9f) * 0.4f * K((0.52f - r) * 6f));
            Lay(ref c, Color.Lerp(Color.white, glow, K(r * 3.4f)), r - 0.3f, px);
            Lay(ref c, C(0x04100C), r - 0.13f, px);
            Lay(ref c, Color.white, Circle(V(p.x < 0f ? p.x + 0.46f : p.x - 0.46f, p.y), -0.05f, 0.06f, 0.04f), px);
            return c;
        }

        // A made-up magic sign: hoops, crescents and dots. All curves on purpose, so none can look like a real rune.
        private static float Rune(Vector2 q, int which)
        {
            float d;
            float way = CodeCosmetics.Hash(which, 2) < 0.5f ? -1f : 1f;
            Vector2 up = V(q.x * way, CodeCosmetics.Hash(which, 3) < 0.5f ? q.y : -q.y);
            switch (which % 6)
            {
                case 0: d = Mathf.Min(Mathf.Abs(Circle(up, 0f, 0.1f, 0.2f)) - 0.04f, EmojiArt.Arc(up, V(0f, -0.3f), 0.2f, 20f, 160f) - 0.04f); break;
                case 1: d = Mathf.Min(EmojiArt.Arc(up, V(0f, 0.18f), 0.2f, 300f, 540f) - 0.04f, EmojiArt.Arc(up, V(0f, -0.2f), 0.2f, 120f, 360f) - 0.04f); break;
                case 2: d = Mathf.Min(Mathf.Max(Circle(up, 0f, 0.02f, 0.32f), -Circle(up, 0.16f, 0.1f, 0.26f)), Circle(up, 0.14f, 0.1f, 0.06f)); break; // a crescent and its star
                case 3: d = Mathf.Min(Mathf.Abs(Circle(up, -0.13f, 0f, 0.17f)) - 0.035f, Mathf.Abs(Circle(up, 0.13f, 0f, 0.17f)) - 0.035f); break;
                case 4: d = Mathf.Min(EmojiArt.Arc(up, V(0f, -0.05f), 0.3f, 10f, 170f) - 0.04f, Mathf.Min(EmojiArt.Arc(up, V(0f, -0.12f), 0.16f, 10f, 170f) - 0.04f, Circle(up, 0f, -0.2f, 0.06f))); break;
                default: d = Mathf.Min(Mathf.Abs(Circle(up, 0f, 0f, 0.3f)) - 0.035f, Mathf.Min(Circle(up, 0f, 0.1f, 0.05f), Mathf.Min(Circle(up, -0.1f, -0.08f, 0.05f), Circle(up, 0.1f, -0.08f, 0.05f)))); break;
            }
            float dot = CodeCosmetics.Hash(which, 40);
            return dot < 0.5f ? Mathf.Min(d, Circle(up, 0f, dot < 0.25f ? 0.42f : -0.42f, 0.05f)) : d;
        }

        private static Color Lit(float d, float px) => new Color(1f, 1f, 1f, K(K(0.5f - d / px) + Mathf.Exp(-Mathf.Max(0f, d) * 34f) * 0.42f));

        public static Color OneRune(Vector2 p, float px, int which) => Lit(Rune(p * 0.62f, which) / 0.62f, px);

        // A ring of runes between two circles (or of carved picture signs, for the desert). White, to be tinted.
        public static Color RuneRing(Vector2 p, float px, bool carved)
        {
            float r = p.magnitude, turn = Mathf.Atan2(p.x, p.y) / (Mathf.PI * 2f);
            if (r > 0.999f || r < 0.6f) return Color.clear;
            const int count = 26;
            float at = Mathf.Repeat(turn, 1f) * count, across = (at - Mathf.Floor(at) - 0.5f) * Mathf.PI * 2f * 0.845f / count;
            var q = V(across, r - 0.845f) / 0.15f;
            float sign = (carved ? Glyph(Mathf.FloorToInt(at) % 6, q) : Rune(q, Mathf.FloorToInt(at) + 3)) * 0.15f;
            float rings = Mathf.Min(Mathf.Abs(r - 0.955f) - 0.006f, Mathf.Min(Mathf.Abs(r - 0.735f) - 0.004f, Mathf.Abs(r - 0.71f) - 0.0025f));
            float tick = Mathf.Max(Mathf.Abs(Mathf.Repeat(turn * count * 2f, 1f) - 0.5f) * r * Mathf.PI / count - 0.003f, Mathf.Abs(r - 0.68f) - 0.02f);
            return Lit(Mathf.Min(sign, Mathf.Min(rings, tick)), px);
        }

        // An eight-pointed star of straight lines inside a circle. White, to be tinted.
        public static Color StarRing(Vector2 p, float px)
        {
            float r = p.magnitude, d = Mathf.Abs(r - 0.93f) - 0.005f;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f, b = a + Mathf.PI * 0.75f;
                var one = V(Mathf.Cos(a), Mathf.Sin(a)) * 0.93f;
                d = Mathf.Min(d, EmojiArt.Segment(p, one, V(Mathf.Cos(b), Mathf.Sin(b)) * 0.93f) - 0.0035f);
                d = Mathf.Min(d, Mathf.Abs((p - one * 0.93f).magnitude - 0.05f) - 0.004f);
            }
            d = Mathf.Min(d, Mathf.Abs(r - 0.33f) - 0.004f);
            return Lit(d, px);
        }

        // A lump of land hanging in the sky: grass on top, bare rock and crystals underneath. kind picks its shape and what stands on it.
        public static Color Island(Vector2 p, float px, int kind)
        {
            Color c = Color.clear;
            float ax = Mathf.Abs(p.x), side = kind * 3.7f;
            if (kind % 3 == 0) // a tree
            {
                Lay(ref c, C(0x4A2C2E), Cone(p, V(0.12f, 0.05f), V(0.18f, 0.5f), 0.05f, 0.03f), px);
                float crown = Mathf.Min(Circle(p, 0.18f, 0.66f, 0.2f), Mathf.Min(Circle(p, 0f, 0.55f, 0.15f), Circle(p, 0.36f, 0.54f, 0.16f)));
                Color leaf = Color.Lerp(C(0x8A2E6A), C(0xFFA8CC), K(0.6f - V(p.x - 0.08f, p.y - 0.78f).magnitude * 1.5f + 0.5f * Rough(p.x * 12f, p.y * 12f)));
                leaf.a = 1f;
                Lay(ref c, leaf, crown + 0.03f * Mathf.Sin(p.x * 40f) * Mathf.Sin(p.y * 40f), px);
            }
            else if (kind % 3 == 1) // a tower with lit windows
            {
                float wall = Mathf.Max(Mathf.Abs(p.x + 0.1f) - 0.13f, Mathf.Max(0.02f - p.y, p.y - 0.56f)), roof = Tri(p, V(-0.3f, 0.55f), V(0.1f, 0.55f), V(-0.1f, 0.92f));
                float small = Mathf.Max(Mathf.Abs(p.x - 0.14f) - 0.08f, Mathf.Max(0.02f - p.y, p.y - 0.34f)), cap = Tri(p, V(0.02f, 0.33f), V(0.26f, 0.33f), V(0.14f, 0.56f));
                Color stone = Color.Lerp(C(0x4A4A80), C(0xC8C4E8), K(0.4f - (p.x + 0.1f) * 3f)) * (0.85f + 0.25f * Rough(p.x * 20f, p.y * 20f));
                stone.a = 1f;
                Lay(ref c, stone, Mathf.Min(wall, small), px);
                Lay(ref c, C(0x3A2A8A), Mathf.Min(roof, cap), px);
                Lay(ref c, C(0xFFD27A), Mathf.Min(EmojiArt.Box(p - V(-0.1f, 0.4f), V(0.03f, 0.05f), 0.02f), Mathf.Min(EmojiArt.Box(p - V(-0.1f, 0.2f), V(0.03f, 0.05f), 0.02f), EmojiArt.Box(p - V(0.14f, 0.22f), V(0.022f, 0.04f), 0.02f))), px);
            }
            else // a ring of old standing stones
            {
                float gate = Mathf.Min(Mathf.Max(Mathf.Abs(ax - 0.2f) - 0.055f, Mathf.Max(0.02f - p.y, p.y - 0.4f)), EmojiArt.Box(p - V(0f, 0.43f), V(0.31f, 0.045f), 0.02f));
                Color old = Color.Lerp(C(0x3E4470), C(0xA8AFD8), K(0.5f + p.y - p.x)) * (0.75f + 0.5f * Rough(p.x * 14f, p.y * 14f));
                old.a = 1f;
                float glow = Mathf.Max(ax - 0.15f, Mathf.Max(0.02f - p.y, p.y - 0.39f));
                Lay(ref c, new Color(0.45f, 0.95f, 1f, 0.55f), glow, px * 4f);
                Lay(ref c, old, gate, px);
            }
            float reach = 0.92f - 0.05f * Mathf.Abs(Mathf.Sin(p.x * 9f + side));
            float under = 0.06f - 0.95f * Mathf.Pow(K(1f - ax / reach), 0.75f) * (0.62f + 0.5f * Rough(p.x * 5f + side, 3f)); // its ragged underside
            float rock = Mathf.Max(ax - reach, Mathf.Max(p.y - 0.06f, under - p.y));
            float facet = Rough(p.x * 7f + side, p.y * 3f), crag = Mathf.Abs(Mathf.Repeat(p.x * 5f + p.y * 1.5f + facet * 2f, 1f) - 0.5f);
            Color body = Color.Lerp(C(0x2A2048), C(0x9A6E8E), K(0.35f - p.x * 0.45f + facet * 0.6f - crag * 0.6f + p.y * 0.4f));
            body.a = 1f;
            Lay(ref c, body, rock * 0.6f, px);
            foreach (var gem in WorldList2)
                Lay(ref c, Color.Lerp(C(0x36D8F0), C(0xE8FFFF), K((p.x - gem.x) * -14f + 0.5f)), Mathf.Max(Mathf.Abs(p.x - gem.x) * 1.7f + Mathf.Abs(p.y - gem.y) - 0.12f, rock * 0.3f), px);
            float grass = Mathf.Max(Oval(p, 0f, 0.05f, reach, 0.095f), 0f - 0.06f - p.y - 0.05f * Mathf.Abs(Mathf.Sin(p.x * 26f)));
            Color green = Color.Lerp(C(0x1E7A5C), C(0x9AF0A0), K(0.4f + (p.y - 0.02f) * 6f - p.x * 0.3f));
            green.a = 1f;
            Lay(ref c, green, grass, px);
            return c;
        }

        // A candle without its flame (that flickers by itself).
        public static Color Candle(Vector2 p, float px)
        {
            Color c = Color.clear;
            float wax = Mathf.Max(EmojiArt.Box(p - V(0f, -0.36f), V(0.17f, 0.56f), 0.05f), p.y - 0.17f - 0.03f * Mathf.Sin(p.x * 26f));
            float drip = Mathf.Min(Cone(p, V(-0.17f, 0.1f), V(-0.17f, -0.25f), 0.045f, 0.055f), Cone(p, V(0.13f, 0.1f), V(0.14f, -0.05f), 0.04f, 0.05f));
            Color body = Color.Lerp(C(0x9A7048), C(0xFFF2D2), K(0.6f - Mathf.Abs(p.x + 0.04f) * 2.2f + (p.y + 0.1f) * 0.5f));
            body.a = 1f;
            Lay(ref c, body, Mathf.Min(wax, drip), px);
            Lay(ref c, C(0x2A1A14), Line(p, 0f, 0.14f, 0.015f, 0.3f, 0.016f), px);
            return c;
        }

        public static Color CandleFlame(Vector2 p, float px)
        {
            float r = p.magnitude;
            var c = new Color(1f, 0.62f, 0.2f, Mathf.Exp(-r * 4.2f) * 0.75f * K((1f - r) * 3f));
            Lay(ref c, C(0xFF9A2E), EmojiArt.Drop(p, V(0f, -0.1f), 0.17f), px * 2f);
            Lay(ref c, C(0xFFF6C8), EmojiArt.Drop(p, V(0f, -0.13f), 0.1f), px * 2f);
            return c;
        }

        // A cloud cut from paper, and a paper star on its string.
        public static Color PaperCloud(Vector2 p, float px)
        {
            Color c = Color.clear;
            float d = Mathf.Max(Mathf.Min(Mathf.Min(Circle(p, -0.45f, -0.1f, 0.28f), Circle(p, -0.08f, 0.1f, 0.38f)), Mathf.Min(Circle(p, 0.36f, -0.02f, 0.3f), Circle(p, 0.66f, -0.16f, 0.2f))), -0.3f - p.y);
            c = new Color(0.05f, 0.02f, 0.1f, 0.45f * K(1f - Mathf.Max(0f, d) / 0.09f));
            Lay(ref c, Color.white * (Mathf.Repeat(p.x * 2.6f + p.y, 1f) < 0.5f ? 1f : 0.88f) + new Color(0f, 0f, 0f, 1f), d, px);
            return c;
        }

        public static Color PaperStar(Vector2 p, float px)
        {
            float a = Mathf.Repeat(Mathf.Atan2(p.x, p.y) / (Mathf.PI * 2f) * 5f, 1f), r = p.magnitude, half = Mathf.Abs(a - 0.5f) * 2f; // 1 at a point, 0 between two
            float d = (r - Mathf.Lerp(0.4f, 0.9f, Mathf.Pow(half, 1.35f))) * 0.6f;
            Color c = Color.clear, paper = Color.white * (a < 0.5f ? 0.74f : 1f);
            paper.a = 1f;
            Lay(ref c, paper, d, px);
            return c;
        }

        // Fixed lists used while painting: making them again for every pixel was slow.
        private static readonly Vector2[] WorldList1 = { V(-0.4f, 0.3f), V(-0.02f, 0.46f), V(0.38f, 0.26f), V(0.1f, 0.16f), V(-0.2f, 0.08f), V(0.62f, 0.1f), V(-0.66f, 0.1f) };
        private static readonly Vector2[] WorldList2 = { V(-0.36f, -0.24f), V(0.28f, -0.3f), V(0.02f, -0.52f) };
    }
}
