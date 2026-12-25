using UnityEngine;

namespace Palace
{
    // The scenery of the second ten no-table worlds. p.x runs -1.5 to 1.5 and p.y -0.75 to 0.75.
    public static partial class ThemeArt
    {
        private static Color MoreScenes(TableWorld world, Vector2 p)
        {
            switch (world)
            {
                case TableWorld.Candy: return CandyLand(p);
                case TableWorld.Clock: return EngineRoom(p);
                case TableWorld.Drive: return NeonRoad(p);
                case TableWorld.Frost: return IceCave(p);
                case TableWorld.Fire: return Volcano(p);
                case TableWorld.Carnival: return Fairground(p);
                case TableWorld.Storm: return StormSky(p);
                case TableWorld.Lotus: return LotusPond(p);
                case TableWorld.Pirate: return SmugglersBay(p);
                case TableWorld.Haunt: return ManorHill(p);
                default: return SkyScenes(world, p);
            }
        }

        // Sugar Kingdom: striped hills, candyfloss clouds and a gingerbread castle.
        private static Color CandyLand(Vector2 p)
        {
            Color c = Color.Lerp(C(0xC85A9A), C(0x341A66), K((p.y + 0.25f) * 1.15f));
            c += C(0xFFB0D0) * (Fall(p.x * 0.7f, p.y - 0.02f, 2.6f) * 0.28f) + C(0xFFF4E0) * (Stars(p, 0.06f, 0.76f) * 0.8f * K(p.y * 3f));
            for (int i = 0; i < 2; i++) // candyfloss
            {
                float x = p.x * (1.3f + i * 0.4f) + i * 2f, h = 0.2f - 0.16f * i + 0.13f * Mathf.Abs(Mathf.Sin(x * 2.1f)) + 0.06f * Mathf.Abs(Mathf.Sin(x * 5.3f + i)), d = p.y - h;
                Color floss = Color.Lerp(i == 0 ? C(0xB8609E) : C(0xF08AB8), i == 0 ? C(0x8A4490) : C(0xA04A92), K(-d * 4f)) * (0.88f + 0.24f * Rough(p.x * 9f, p.y * 9f));
                floss.a = 1f;
                Lay(ref c, floss, d, WorldPx * 5f);
            }
            // the castle
            Vector2 q = V(Mathf.Abs(p.x), p.y);
            float wall = Mathf.Max(q.x - 0.3f, p.y - 0.1f), tower = Mathf.Max(Mathf.Abs(q.x - 0.31f) - 0.065f, p.y - 0.24f), keep = Mathf.Max(q.x - 0.1f, p.y - 0.34f);
            float body = Mathf.Min(wall, Mathf.Min(tower, keep)), icing = 0.012f * Mathf.Sin(p.x * 90f);
            Color bread = Color.Lerp(C(0x6A2E1E), C(0xC4743C), K(0.65f + p.y * 1.2f + 0.3f * (Rough(p.x * 12f, p.y * 12f) - 0.5f)));
            if (Mathf.Abs(q.x - 0.31f) < 0.065f && p.y > 0.21f + icing || q.x < 0.1f && p.y > 0.31f + icing || p.y > 0.07f + icing && p.y < 0.1f && q.x > 0.1f && q.x < 0.245f) bread = C(0xFFE8F0);
            float lit = Mathf.Min(EmojiArt.Box(q - V(0.31f, 0.12f), V(0.02f, 0.035f), 0.02f), Mathf.Min(EmojiArt.Box(p - V(0f, 0.2f), V(0.028f, 0.045f), 0.026f), EmojiArt.Box(q - V(0.17f, 0f), V(0.018f, 0.03f), 0.016f)));
            bread = Color.Lerp(bread, C(0xFFE07A), K(0.5f - lit / WorldPx));
            bread.a = 1f;
            Lay(ref c, bread, body, WorldPx);
            for (int i = 0; i < 2; i++) // ice-cream roofs
            {
                float at = i == 0 ? 0.31f : 0f, y = i == 0 ? 0.24f : 0.34f, w = i == 0 ? 0.095f : 0.14f, tall = i == 0 ? 0.17f : 0.16f;
                float roof = Tri(q, V(at - w, y), V(at + w, y), V(at, y + tall));
                Color swirl = Mathf.Repeat((p.y - y) * 13f + q.x * 5f, 1f) < 0.5f ? C(0xFF7AB0) : C(0xFFF0F6);
                swirl.a = 1f;
                Lay(ref c, swirl, roof, WorldPx);
                Lay(ref c, C(0xE02848), Circle(q, at, y + tall, 0.022f), WorldPx);
            }
            for (int i = 0; i < 4; i++) // hills iced in stripes
            {
                float x = p.x * (1.5f + i * 0.1f) + i * 1.7f, h = -0.06f - 0.17f * i + Ridge(x, i) * 0.4f + 0.12f * Mathf.Pow(Mathf.Abs(p.x) / 1.5f, 2f), d = p.y - h;
                Color one = C(MoreList1[i]), two = C(MoreList2[i]);
                Color hill = Mathf.Repeat(d * 9f + 0.25f * Mathf.Sin(x * 2f), 1f) < 0.5f ? one : two;
                hill *= Mathf.Lerp(0.95f, 0.5f, K(-d * 2.2f));
                if (d > -0.022f - 0.012f * Mathf.Sin(x * 40f)) hill = C(0xFFEAF2); // icing running over the top
                else if (CodeCosmetics.Hash(Mathf.FloorToInt(p.x * 45f), Mathf.FloorToInt(p.y * 45f)) > 0.9f) // round sugar drops
                    hill = Color.Lerp(hill, Color.white, 0.45f * K((0.3f - V(Mathf.Repeat(p.x * 45f, 1f) - 0.5f, Mathf.Repeat(p.y * 45f, 1f) - 0.5f).magnitude) * 9f));
                hill.a = 1f;
                Lay(ref c, hill, d, WorldPx);
            }
            return c * 0.84f;
        }

        // Clockwork Heart: inside a giant clock, wheels behind wheels.
        private static Color EngineRoom(Vector2 p)
        {
            float glow = Fall(p.x * 0.75f, p.y - 0.04f, 1.7f);
            Color c = Color.Lerp(C(0x0C0705), C(0x4A2A12), Rough(p.x * 2.4f, p.y * 2.4f) * 0.7f + glow * 0.5f);
            for (int i = 0; i < 13; i++) // wheels too far back to turn
            {
                var at = V(-1.4f + 0.7f * (i % 5) + 0.35f * (i / 5 % 2), 0.55f - 0.5f * (i / 5)) + V(0.12f * Mathf.Sin(i * 4f), 0.1f * Mathf.Cos(i * 7f));
                float r = 0.17f + 0.14f * CodeCosmetics.Hash(i, 3);
                if ((p - at).magnitude > r * 1.25f) continue;
                Color cog = Cog(p - at, WorldPx, r, 14 + i % 3 * 4, i * 0.3f, C(i % 2 == 0 ? 0x8A5A28 : 0x6A4A3A));
                c = Color.Lerp(c, cog * (0.36f + 0.5f * glow), cog.a * 0.75f);
            }
            for (int i = 0; i < 4; i++) // pipes
            {
                float y = MoreList3[i] + 0.02f * i, half = 0.032f - 0.006f * (i % 2), d = Mathf.Abs(p.y - y) - half;
                float round = Mathf.Sqrt(K(1f - Mathf.Pow((p.y - y) / half, 2f))), joint = Mathf.Abs(Mathf.Repeat(p.x * 1.7f + i * 0.3f, 1f) - 0.5f);
                if (joint < 0.03f) d -= 0.009f;
                Color pipe = Color.Lerp(C(0x1E0F08), C(i % 2 == 0 ? 0xC07A3A : 0xA8683C), round * (0.4f + 0.4f * K((p.y - y) / half + 0.6f)));
                pipe *= 0.6f + 0.5f * glow;
                pipe.a = 1f;
                Lay(ref c, pipe, d, WorldPx);
            }
            for (int side = -1; side <= 1; side += 2) // riveted plates at the sides
            {
                float edge = 1.14f - p.x * side + 0.03f * Mathf.Sin(p.y * 4f);
                if (edge > 0.02f) continue;
                Vector2 bolt = V(Mathf.Abs(edge + 0.04f), (Mathf.Repeat(p.y * 7f, 1f) - 0.5f) / 7f);
                Color plate = Color.Lerp(C(0x24140C), C(0x5E3A1E), Rough(p.x * 5f, p.y * 14f)) * (1f - 0.4f * K(-edge * 3f));
                plate = Color.Lerp(plate, C(0xE8B060), K((0.013f - bolt.magnitude) * 200f) * 0.8f);
                plate += C(0xE8A050) * (Mathf.Exp(-Mathf.Abs(edge) * 120f) * 0.4f);
                plate.a = 1f;
                Lay(ref c, plate, edge, WorldPx);
            }
            return c + C(0xFF9A3A) * (glow * 0.16f);
        }

        // Neon Horizon: a striped sun sinking behind a city, and a glowing grid running to meet it.
        public const float RoadY = -0.03f;
        private static Color NeonRoad(Vector2 p)
        {
            Color c;
            if (p.y > RoadY)
            {
                float up = p.y - RoadY;
                c = Color.Lerp(C(0xE03A8A), Color.Lerp(C(0x4A1470), C(0x0A0424), K(up * 1.9f - 0.45f)), K(up * 2.6f));
                c += C(0xFFE8FF) * (Stars(p, 0.05f, 0.7f) * K(up * 3f - 0.5f));
                Color sun = RetroSun((p - V(0f, 0.2f)) / 0.5f, WorldPx / 0.5f, 0f);
                c = Color.Lerp(c, sun, sun.a);
                for (int i = 0; i < 2; i++) // the city, with its lights on
                {
                    float cell = 0.075f - 0.02f * i, x = p.x / cell + i * 0.5f;
                    int id = Mathf.FloorToInt(x);
                    float tall = (0.03f + 0.2f * Mathf.Pow(CodeCosmetics.Hash(id, 60 + i), 1.6f)) * (0.35f + 1f * K(Mathf.Abs(p.x) * 1.3f - 0.1f)) * (1f - 0.35f * i);
                    float d = Mathf.Max(up - tall, Mathf.Abs(x - id - 0.5f) * cell - cell * 0.47f);
                    Color block = Color.Lerp(C(0x3A0E5A), C(0x12062A), i);
                    Vector2 w = V(Mathf.Repeat(p.x / 0.011f, 1f), Mathf.Repeat(up / 0.015f, 1f));
                    if (w.x > 0.3f && w.y > 0.4f && d < -0.004f && CodeCosmetics.Hash(Mathf.FloorToInt(p.x / 0.011f), Mathf.FloorToInt(up / 0.015f)) > 0.66f) block = CodeCosmetics.Hash(id, 9) > 0.5f ? C(0xFF8AE0) : C(0x7AF0FF);
                    Lay(ref c, block, d, WorldPx);
                }
            }
            else
            {
                float down = RoadY - p.y, z = 0.05f / (down + 0.012f), x = p.x * z * 38f, line = Mathf.Abs(Mathf.Repeat(x + 0.5f, 1f) - 0.5f) / (z * 38f);
                c = Color.Lerp(C(0x2A0A50), C(0x07021A), K(down * 2f)) + C(0xFF3AA0) * (Mathf.Exp(-down * 9f) * 0.5f);
                c += C(0xFF4AD8) * ((Mathf.Exp(-line * 420f) + Mathf.Exp(-line * 60f) * 0.24f) * K(down * 14f));
                c += C(0xFFB04A) * (Mathf.Exp(-p.x * p.x * 26f) * 0.2f * Mathf.Exp(-down * 2f)); // the sun on the road
            }
            return c + C(0xFF7AC8) * (Mathf.Exp(-Mathf.Abs(p.y - RoadY) * 110f) * 0.8f);
        }

        // A wall of ice in flat facets: x and y are where, and the result is how light that facet is.
        private static float Facet(float x, float y, out float seam)
        {
            float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy;
            bool lean = Mathf.Repeat(ix + iy, 2f) < 1f, upper = lean ? fx + fy > 1f : fy > fx;
            seam = Mathf.Min(Mathf.Min(Mathf.Min(fx, 1f - fx), Mathf.Min(fy, 1f - fy)), Mathf.Abs(lean ? fx + fy - 1f : fy - fx) * 0.7f);
            return CodeCosmetics.Hash((int)ix * 2 + (upper ? 1 : 0), (int)iy + 77);
        }

        // Frostlight Cavern: looking out of a cave of blue ice at mountains and dancing lights.
        private static Color IceCave(Vector2 p)
        {
            Color c = Color.Lerp(C(0x1A5A8A), C(0x050C28), K((p.y + 0.15f) * 1.5f));
            c += Color.white * (Stars(p, 0.05f, 0.7f) * K(p.y * 3f + 0.2f));
            for (int i = 0; i < 2; i++)
            {
                float line = 0.16f + 0.15f * i + 0.08f * Mathf.Sin(p.x * (3f + i) + i * 2f), d = p.y - line, glow = d > 0f ? Mathf.Exp(-d * 6f) : Mathf.Exp(d * 30f);
                c += (i == 0 ? C(0x4AFFC0) : C(0x7A9AFF)) * (glow * (0.34f + 0.16f * Mathf.Sin(p.x * 55f + 8f * Rough(p.x * 4f, i))));
            }
            for (int i = 0; i < 2; i++) // far peaks
            {
                float x = p.x * (1.7f + i) + i * 1.3f, peak = Mathf.Abs(Mathf.Repeat(x * 1.3f, 1f) - 0.5f) * 0.5f + Mathf.Abs(Mathf.Repeat(x * 3.1f + 0.2f, 1f) - 0.5f) * 0.14f, h = -0.2f - 0.1f * i + peak, d = p.y - h;
                Color snow = Mathf.Repeat(x * 1.3f, 1f) < 0.5f ? C(0xA8DCF6) : C(0x3E78B0);
                snow = Color.Lerp(snow, C(0x1C4478), K(-d * 3f + i * 0.15f));
                snow.a = 1f;
                Lay(ref c, snow, d, WorldPx);
            }
            float warp = 0.1f * (Rough(p.x * 5f, p.y * 5f) - 0.5f), mouth = 0.80f - V(p.x / 1.32f, (p.y - 0.02f) / 0.66f).magnitude; // above 0 = the opening
            float light = Facet(p.x * 7f + p.y * 2f + warp * 5f, p.y * 8f - p.x * 1.4f, out float seam), wall = mouth + warp + (light - 0.5f) * 0.05f;
            float deep = K(-wall * 1.8f);
            Color ice = Color.Lerp(C(0x0A2C5E), C(0x7AD0FF), light * light * 0.75f + 0.25f * (1f - deep) * light) * (1.05f - 0.62f * deep);
            ice = Color.Lerp(ice, C(0xDFF8FF), K(1f - seam * 24f) * 0.4f * (1f - deep));
            ice += C(0x8AF0FF) * (Mathf.Exp(-Mathf.Abs(wall) * 26f) * 0.45f);
            ice.a = 1f;
            Lay(ref c, ice, wall * 0.6f, WorldPx);
            float tooth = Mathf.Repeat(p.x * 6.5f, 1f), id = CodeCosmetics.Hash(Mathf.FloorToInt(p.x * 6.5f), 91), hang = (0.77f - p.y) / (0.12f + 0.26f * id + 0.1f * Mathf.Abs(p.x)); // icicles
            Color icicle = Color.Lerp(C(0x3E8AC8), C(0xE8FBFF), K(0.5f - (tooth - 0.4f) * 2.4f));
            Lay(ref c, icicle, (Mathf.Abs(tooth - 0.5f) - 0.3f * Mathf.Pow(K(1f - hang), 1.3f)) / 6.5f + (hang > 1f ? 0.1f : 0f), WorldPx);
            return c;
        }

        // Ember Falls: a mountain split with fire, over a lake of cracked lava.
        private static Color Volcano(Vector2 p)
        {
            float smoke = Rough(p.x * 1.7f + 0.4f * Rough(p.x * 3f, p.y * 3f), p.y * 2.6f);
            Color c = Color.Lerp(C(0x5A1808), C(0x0C0406), K((p.y + 0.2f) * 1.25f));
            c = Color.Lerp(c, C(0x2A1210), K(smoke * 1.9f - 0.6f) * 0.8f) + C(0xFF6A1E) * (Fall(p.x * 1.1f, p.y - 0.42f, 3.4f) * 0.75f + K(smoke * 2f - 1f) * Fall(p.x * 0.8f, p.y - 0.35f, 2.6f) * 0.5f);
            float slope = 0.44f - Mathf.Pow(Mathf.Abs(p.x) / 1.2f, 0.62f) * 0.82f + 0.03f * (Rough(p.x * 9f, 1f) - 0.5f), d = Mathf.Max(p.y - slope, p.y - 0.29f + 0.03f * Mathf.Sin(p.x * 30f));
            float run = Mathf.Abs(Rough(p.x * 5f + 2f, p.y * 1.7f + Mathf.Abs(p.x) * 2f) - 0.5f), hot = Mathf.Exp(-run * 46f) * K(0.9f - Mathf.Abs(p.x) * 1.1f);
            Color rock = Color.Lerp(C(0x0A0406), C(0x3E1812), Rough(p.x * 7f, p.y * 7f) * 0.9f + 0.2f * K(p.y));
            rock = Color.Lerp(rock, Color.Lerp(C(0xE83A0A), C(0xFFE07A), hot), hot) + C(0xFF5A14) * (Mathf.Exp(-Mathf.Max(0f, 0.29f - p.y) * 9f) * 0.3f);
            rock.a = 1f;
            Lay(ref c, rock, d, WorldPx * 1.4f);
            float shore = -0.3f + 0.015f * Mathf.Sin(p.x * 11f);
            if (p.y < shore)
            {
                float z = 0.3f / (shore - p.y + 0.12f), crack = Mathf.Abs(Rough(p.x * z * 3f, z * 5f) - 0.5f), melt = Mathf.Exp(-crack * 24f);
                Color crust = Color.Lerp(C(0x140606), C(0x3A140C), Rough(p.x * z * 9f, z * 14f));
                c = Color.Lerp(crust, Color.Lerp(C(0xF0480C), C(0xFFE888), melt * melt), melt) + C(0xFF7A1E) * (Mathf.Exp(-(shore - p.y) * 16f) * 0.6f);
            }
            for (int side = -1; side <= 1; side += 2) // pillars of black rock
            {
                float x = p.x * side, cell = 0.085f, n = Mathf.Floor(x / cell), top = -0.62f + 0.62f * Mathf.Pow(K((n * cell - 0.62f) / 0.8f), 0.8f) * 1.6f + 0.13f * CodeCosmetics.Hash((int)n, 12 + side), f = x / cell - n;
                if (x < 0.62f) continue;
                Color stone = Color.Lerp(C(0x2E1614), C(0x080304), K(f * 1.3f)) * (0.8f + 0.4f * Rough(p.x * 8f, p.y * 14f));
                stone += C(0xFF6A1E) * (Mathf.Exp(-f * 9f) * 0.24f * K(0.4f - p.y));
                stone.a = 1f;
                Lay(ref c, stone, Mathf.Max(p.y - top, Mathf.Abs(f - 0.5f) * cell - cell * 0.485f), WorldPx);
            }
            return c;
        }

        // Midnight Carnival: striped tents under a sky of lights.
        private static Color Fairground(Vector2 p)
        {
            const float ground = -0.34f;
            Color c = Color.Lerp(C(0x5A2A7A), C(0x080A2A), K((p.y - ground) * 1.25f));
            c += C(0xFFF0D8) * (Stars(p, 0.05f, 0.7f) * K(p.y * 2f + 0.4f)) + C(0xFFA04A) * (Mathf.Exp(-Mathf.Abs(p.y - ground) * 5f) * 0.3f);
            float moon = MoonAt(p, -0.95f, 0.5f, 0.1f, out float shade);
            c = Color.Lerp(c, C(0xFFF0D0) * shade, moon);
            for (int i = 0; i < 5; i++) // from the far ones to the near ones
            {
                float at = MoreList4[i], w = MoreList5[i], tall = MoreList6[i];
                if (i == 4) continue; // the middle stays clear for the cards
                float x = p.x - at, eave = ground + tall, peak = eave + tall * 0.85f;
                if (Mathf.Abs(x) > w * 1.3f || p.y > peak + 0.1f || p.y < ground) continue;
                float wall = Mathf.Max(Mathf.Abs(x) - w * (0.92f + 0.06f * K((p.y - ground) / tall)), p.y - eave), u = K((p.y - eave) / (peak - eave));
                float roof = Mathf.Max(Mathf.Abs(x) - w * 1.08f * Mathf.Pow(1f - u, 1.35f), Mathf.Max(eave - p.y, p.y - peak));
                float angle = p.y > eave ? x / Mathf.Max(0.02f, w * 1.08f * Mathf.Pow(1f - u, 1.35f)) : x / w;
                bool red = Mathf.Repeat(Mathf.Asin(Mathf.Clamp(angle, -1f, 1f)) * 3.2f, 1f) < 0.5f;
                Color cloth = (red ? C(i % 2 == 0 ? 0xC8283C : 0x2A6AC0) : C(0xFFEBCB)) * (0.42f + 0.4f * K(1f - Mathf.Abs(angle + 0.25f)) + 0.12f * i / 4f);
                float door = Mathf.Max(Mathf.Abs(x) - 0.05f - 0.1f * K((eave - 0.03f - p.y) / tall), p.y - eave + 0.03f);
                cloth = Color.Lerp(cloth, C(0xFFC25A), K(0.5f - door / WorldPx) * 0.9f);
                float bunting = Mathf.Abs(p.y - eave) - 0.02f * Mathf.Abs(Mathf.Sin(x * 60f));
                if (bunting < 0f && p.y <= eave) cloth = C(0xF0B840) * 0.8f;
                cloth.a = 1f;
                Lay(ref c, cloth, Mathf.Min(wall, roof), WorldPx);
                Vector2 flag = p - V(at, peak);
                Lay(ref c, C(0xFFD060), Mathf.Min(Mathf.Max(Mathf.Abs(flag.x) - 0.003f, Mathf.Max(-flag.y, flag.y - 0.08f)), Tri(flag, V(0f, 0.08f), V(0f, 0.04f), V(0.07f, 0.055f))), WorldPx);
                float bulb = V((Mathf.Repeat(x * 22f, 1f) - 0.5f) / 22f, p.y - eave - 0.008f).magnitude;
                if (Mathf.Abs(x) < w * 1.05f) c += C(0xFFE0A0) * (Mathf.Exp(-bulb * 150f) * 0.9f);
            }
            if (p.y < ground)
            {
                float down = ground - p.y, z = 0.12f / (down + 0.05f);
                c = Color.Lerp(C(0x4A2A48), C(0x120A20), K(down * 2.2f)) * (0.8f + 0.4f * Rough(p.x * z * 6f, z * 9f)) + C(0xFFA04A) * (Mathf.Exp(-down * 8f) * 0.22f);
            }
            return c;
        }

        // Eye of the Storm: a great wheel of cloud above a black sea.
        private static Color StormSky(Vector2 p)
        {
            Vector2 q = V(p.x, (p.y - 0.3f) * 2.1f);
            float r = q.magnitude + 0.001f, a = Mathf.Atan2(q.y, q.x), wind = a + Mathf.Log(r + 0.05f) * 2.3f;
            float arms = 0.5f + 0.5f * Mathf.Sin(wind * 3f), lump = Rough(r * 5f + Mathf.Cos(wind) * 1.6f, Mathf.Sin(wind) * 1.6f + r * 2f), body = K(arms * 0.55f + lump * 0.8f - 0.25f);
            Color c = Color.Lerp(C(0x070C18), C(0x4A6484), body) * (0.55f + 0.75f * Mathf.Exp(-r * 1.1f));
            c += C(0xBFE4FF) * (Mathf.Exp(-r * r * 26f) * 0.85f + Mathf.Exp(-r * 3.2f) * 0.3f * arms);
            c += C(0x7A5AE0) * (K(lump * 2f - 1f) * 0.22f);
            for (int i = 0; i < 2; i++) // the horizon and a far swell; nearer waves move by themselves
            {
                float h = -0.24f - 0.08f * i + 0.012f * Mathf.Sin(p.x * (14f + i * 5f) + i), d = p.y - h;
                Color sea = Color.Lerp(C(0x1E3E58), C(0x040A14), K(-d * 4f)) + C(0xBFE4FF) * (Mathf.Exp(-p.x * p.x * 9f) * 0.12f * K(Mathf.Sin(p.y * 240f + Rough(p.x * 6f, p.y * 20f) * 9f)));
                sea.a = 1f;
                Lay(ref c, sea, d, WorldPx);
            }
            float cliff = p.y + 0.17f + 0.9f * K(0.9f - p.x) + 0.05f * (Rough(p.x * 12f, 5f) - 0.5f); // the lighthouse rock
            Color rock = Color.Lerp(C(0x1E2A36), C(0x05080E), K(-cliff * 3f)) * (0.7f + 0.6f * Rough(p.x * 11f, p.y * 9f));
            rock.a = 1f;
            Lay(ref c, rock, cliff * 0.7f, WorldPx);
            return c;
        }

        // Moonlit Lotus: a still pond under willows.
        private static Color LotusPond(Vector2 p)
        {
            const float bank = 0.12f;
            bool water = p.y < bank;
            float my = water ? 2f * bank - p.y : p.y;
            Vector2 q = water ? V(p.x + 0.006f * Mathf.Sin(p.y * 150f + 4f * Rough(p.x * 4f, p.y * 10f)), my) : p;
            Color c = Color.Lerp(C(0x2E5A8A), C(0x0A1034), K((q.y - 0.1f) * 1.6f));
            c += Color.white * (Stars(q, 0.05f, 0.72f) * 0.8f) + C(0xC8D8FF) * (Fall(q.x, q.y - 0.52f, 3.2f) * 0.5f);
            float moon = MoonAt(q, 0f, 0.52f, 0.16f, out float shade);
            c = Color.Lerp(c, C(0xFFF6E0) * shade, moon);
            for (int i = 0; i < 2; i++) // misty hills
                Lay(ref c, Color.Lerp(C(0x2A5078), C(0x10203E), i), q.y - (0.24f - 0.06f * i + Ridge(q.x * (1.6f + i), i + 2) * 0.4f), WorldPx * 2f);
            if (water)
            {
                float down = bank - p.y;
                c = Color.Lerp(c * 0.72f, C(0x07142C), K(down * 0.95f));
                c += C(0xCFE4FF) * (K(Mathf.Sin(p.y * 210f + 8f * Rough(p.x * 5f, p.y * 16f)) * 3f - 2.2f) * Mathf.Exp(-p.x * p.x * 9f) * 0.35f);
                float z = 0.22f / (down + 0.06f); // lily pads, smaller farther off
                Vector2 cell = V(p.x * z * 3.6f, z * 5.4f);
                int ix = Mathf.FloorToInt(cell.x), iy = Mathf.FloorToInt(cell.y);
                Vector2 f = V(cell.x - ix - 0.5f, cell.y - iy - 0.5f);
                float pad = V(f.x, f.y * 0.9f).magnitude - 0.38f;
                if (down > 0.04f && CodeCosmetics.Hash(ix, iy + 9) > 0.6f && !(Mathf.Abs(Mathf.Atan2(f.y, f.x) - CodeCosmetics.Hash(ix, iy) * 3f) < 0.2f))
                {
                    Color leaf = Color.Lerp(C(0x0E4A48), C(0x3E9A78), K(0.5f + f.y + 0.4f * Mathf.Cos(Mathf.Atan2(f.y, f.x) * 9f))) * 0.85f;
                    leaf = Color.Lerp(leaf, C(0xA8F0C8), K(1f - Mathf.Abs(pad + 0.03f) * 26f) * 0.5f);
                    leaf.a = 0.95f;
                    Lay(ref c, leaf, pad * 0.06f, WorldPx);
                }
            }
            else Lay(ref c, C(0x081428), p.y - bank - 0.022f - 0.03f * Rough(p.x * 30f, 2f), WorldPx); // reeds on the far bank
            float side = Mathf.Abs(p.x);
            if (side > 0.62f) // willow branches hanging at the edges
            {
                float strand = Mathf.Abs(Mathf.Repeat(p.x * 21f + 0.6f * Mathf.Sin(p.y * 3f + p.x * 4f), 1f) - 0.5f), id = CodeCosmetics.Hash(Mathf.FloorToInt(p.x * 21f + 0.6f * Mathf.Sin(p.y * 3f + p.x * 4f)), 41);
                float end = 0.62f - 1.25f * Mathf.Pow(K((side - 0.62f) / 0.85f), 0.8f) * (0.5f + 0.6f * id), leaf = 0.1f + 0.2f * Mathf.Abs(Mathf.Sin(p.y * 70f + id * 9f));
                Color green = Color.Lerp(C(0x0A2A3A), C(0x2E7A6A), id * K(p.y + 0.8f));
                Lay(ref c, green, Mathf.Max((strand - leaf) / 21f, end - p.y), WorldPx);
            }
            return c;
        }

        // Ghost Ship Bay: moonlit water between black cliffs, treasure on the sand.
        private static Color SmugglersBay(Vector2 p)
        {
            const float line = -0.06f;
            Color c = Color.Lerp(C(0x1E6A6A), C(0x050C1E), K((p.y - line) * 1.35f));
            c += Color.white * (Stars(p, 0.05f, 0.72f) * 0.8f * K(p.y * 3f)) + C(0xB8FFE0) * (Fall(p.x - 0.42f, p.y - 0.4f, 3f) * 0.5f);
            float moon = MoonAt(p, 0.42f, 0.4f, 0.15f, out float shade);
            c = Color.Lerp(c, C(0xE8FFE8) * shade, moon);
            c = Color.Lerp(c, C(0x123A46), K(Rough(p.x * 1.4f, p.y * 6f) * 2.6f - 1.4f) * 0.7f * K(p.y * 4f));
            if (p.y < line)
            {
                float down = line - p.y, ripple = Mathf.Sin(p.y * 230f / (1f + down * 3f) + 9f * Rough(p.x * 5f, p.y * 13f));
                c = Color.Lerp(C(0x1A5A5E), C(0x04101C), K(down * 2.4f)) + C(0xC8FFE4) * (K(ripple * 3f - 2f) * (Mathf.Exp(-(p.x - 0.42f) * (p.x - 0.42f) * 16f) * 0.5f + 0.05f));
            }
            for (int side = -1; side <= 1; side += 2) // cliffs, with caves
            {
                if (p.x * side < 0.3f) continue;
                float x = p.x * side - 0.86f, rough = Rough(p.x * 5f + 3f, p.y * 4f), edge = 0.2f * (rough - 0.5f) - x - 0.28f * K(-p.y * 1.4f) + 0.16f * p.y, top = p.y - 0.42f - 0.5f * K(x) + 0.12f * (Rough(p.x * 9f, 2f) - 0.5f);
                float d = Mathf.Max(edge, top);
                Color rock = Color.Lerp(C(0x04090E), C(0x24424A), Rough(p.x * 8f, p.y * 11f) * K(1.1f + d * 2.2f)) + C(0x7AE8C8) * (Mathf.Exp(-Mathf.Abs(d) * 70f) * 0.2f);
                Vector2 cave = V(p.x * side - 1.12f, p.y + 0.02f);
                float mouth = Mathf.Max(V(cave.x / 0.085f, cave.y / 0.12f).magnitude + 0.25f * (rough - 0.5f) - 1f, (-0.06f - cave.y) * 9f);
                rock = Color.Lerp(rock, Color.Lerp(C(0xFFB04A), C(0x3A1408), K((cave - V(0f, -0.04f)).magnitude * 8f)), K(-mouth * 16f)); // a lantern inside
                rock.a = 1f;
                Lay(ref c, rock, d * 0.7f, WorldPx);
            }
            float beach = p.y + 0.52f - 0.05f * Mathf.Sin(p.x * 2.2f + 0.5f) - 0.12f * Mathf.Pow(Mathf.Abs(p.x) / 1.5f, 2f);
            Color sand = Color.Lerp(C(0x8A7A58), C(0x2A2A2C), K(-beach * 3.6f)) * (0.85f + 0.3f * Rough(p.x * 12f, p.y * 22f));
            sand += C(0xD8FFF0) * (Mathf.Exp(-Mathf.Abs(beach) * 70f) * 0.4f); // foam
            sand.a = 1f;
            Lay(ref c, sand, beach, WorldPx * 1.4f);
            return c;
        }

        // Hollow Manor: a crooked house on a hill in front of an orange moon.
        private static Color ManorHill(Vector2 p)
        {
            Color c = Color.Lerp(C(0x4A2A6A), C(0x0A0618), K(V(p.x * 0.6f, p.y - 0.24f).magnitude * 1.25f));
            c += C(0xFFE8D0) * (Stars(p, 0.06f, 0.78f) * 0.6f) + C(0xFF9A3A) * (Fall(p.x, p.y - 0.26f, 2.8f) * 0.36f);
            float moon = MoonAt(p, 0f, 0.26f, 0.34f, out float shade);
            c = Color.Lerp(c, C(0xFFB45A) * shade, moon);
            c = Color.Lerp(c, C(0x1C0E30), K(Rough(p.x * 1.3f, p.y * 6f) * 2.5f - 1.3f) * 0.75f);
            float hill = p.y + 0.12f + 0.5f * p.x * p.x * 0.55f - 0.02f * Rough(p.x * 20f, 1f);
            // the house: a tall middle, two leaning towers and steep roofs
            float lean = p.x - 0.05f * (p.y + 0.1f), ax = Mathf.Abs(lean);
            float house = Mathf.Max(ax - 0.2f, Mathf.Max(p.y - 0.12f, -0.2f - p.y));
            house = Mathf.Min(house, Mathf.Max(ax - 0.07f, Mathf.Max(p.y - 0.27f, -p.y)));
            house = Mathf.Min(house, Mathf.Max(Mathf.Abs(ax - 0.23f) - 0.055f, Mathf.Max(p.y - (lean < 0f ? 0.2f : 0.15f), -0.2f - p.y)));
            var h = V(lean, p.y);
            house = Mathf.Min(house, Mathf.Min(Tri(h, V(-0.1f, 0.26f), V(0.1f, 0.26f), V(0f, 0.47f)), Mathf.Min(Tri(h, V(-0.31f, 0.19f), V(-0.15f, 0.19f), V(-0.23f, 0.39f)), Tri(h, V(0.15f, 0.14f), V(0.31f, 0.14f), V(0.23f, 0.32f)))));
            house = Mathf.Min(house, Mathf.Min(Tri(h, V(-0.17f, 0.11f), V(-0.06f, 0.11f), V(-0.115f, 0.2f)), Tri(h, V(0.06f, 0.11f), V(0.17f, 0.11f), V(0.115f, 0.2f))));
            Color dark = C(0x0C0716);
            Lay(ref c, dark, house, WorldPx);
            float pane = 9f;
            foreach (var w in MoreList7)
                pane = Mathf.Min(pane, EmojiArt.Box(h - w, V(0.017f, 0.03f), 0.016f));
            Lay(ref c, C(0xFFC23A), pane, WorldPx);
            c += C(0xFF9A2E) * (Mathf.Exp(-Mathf.Max(0f, pane) * 34f) * 0.3f);
            for (int i = 0; i < 3; i++)
            {
                float d = i == 0 ? hill : p.y + 0.24f + 0.15f * i - 0.06f * Mathf.Sin(p.x * (1.8f + i) + i * 2f) - 0.14f * Mathf.Pow(Mathf.Abs(p.x) / 1.5f, 2f) - 0.02f * Rough(p.x * 26f, i);
                Color earth = Color.Lerp(C(0x2A1844), C(0x0A0614), K(i * 0.3f - d * 1.4f));
                earth += C(0xFFA04A) * (Mathf.Exp(-Mathf.Abs(d) * 90f) * 0.16f);
                earth.a = 1f;
                Lay(ref c, earth, d, WorldPx);
                if (i == 1) // gravestones
                    for (int g = 0; g < 7; g++)
                    {
                        float at = -1.15f + g * 0.37f + 0.08f * Mathf.Sin(g * 5f), tilt = 0.25f * Mathf.Sin(g * 3f), y0 = -0.42f + 0.06f * Mathf.Sin(at * 2.8f + 2f) + 0.1f * at * at * 0.4f;
                        Vector2 s = Turn(p - V(at, y0 + 0.03f), tilt * 40f);
                        if (s.sqrMagnitude > 0.02f) continue;
                        float stone = g % 3 == 1 ? Mathf.Min(EmojiArt.Box(s, V(0.012f, 0.075f), 0.004f), EmojiArt.Box(s - V(0f, 0.025f), V(0.04f, 0.012f), 0.004f)) : Mathf.Max(Mathf.Min(Mathf.Max(Mathf.Abs(s.x) - 0.034f, s.y - 0.03f), Circle(s, 0f, 0.03f, 0.034f)), -0.08f - s.y);
                        Lay(ref c, Color.Lerp(C(0x3E3460), C(0x8A80B0), K(s.y * 6f + 0.4f)), stone, WorldPx);
                    }
            }
            for (int side = -1; side <= 1; side += 2) // bare trees reaching in
            {
                float x = p.x * side;
                if (x < 0.42f) continue;
                var m = V(x, p.y);
                float t = Cone(m, V(1.22f, -0.75f), V(1.12f, 0.1f), 0.075f, 0.04f);
                t = Mathf.Min(t, Mathf.Min(Cone(m, V(1.12f, 0.08f), V(0.86f, 0.36f), 0.04f, 0.014f), Cone(m, V(1.12f, 0.08f), V(1.24f, 0.5f), 0.04f, 0.016f)));
                t = Mathf.Min(t, Mathf.Min(Cone(m, V(0.86f, 0.36f), V(0.6f, 0.4f), 0.014f, 0.002f), Cone(m, V(0.86f, 0.36f), V(0.8f, 0.6f), 0.013f, 0.002f)));
                t = Mathf.Min(t, Mathf.Min(Cone(m, V(1.15f, -0.12f), V(0.88f, 0.03f), 0.03f, 0.008f), Cone(m, V(0.88f, 0.03f), V(0.72f, -0.02f), 0.008f, 0.001f)));
                t = Mathf.Min(t, Mathf.Min(Cone(m, V(1.24f, 0.5f), V(1.08f, 0.72f), 0.016f, 0.004f), Cone(m, V(1.2f, 0.36f), V(1.46f, 0.58f), 0.02f, 0.004f)));
                Lay(ref c, C(0x07040E), t, WorldPx);
            }
            return c;
        }

        // what moves in front

        // A clock face without hands: white and gold, to lie behind the cards.
        public static Color ClockFace(Vector2 p, float px)
        {
            float r = p.magnitude, turn = Mathf.Repeat(Mathf.Atan2(p.x, p.y) / (Mathf.PI * 2f), 1f);
            Color c = Color.clear, gold = C(0xF0B850);
            Lay(ref c, new Color(0.1f, 0.05f, 0.02f, 0.55f), r - 0.95f, px);
            Color rim = gold * (0.55f + 0.45f * Mathf.Cos((turn + 0.12f) * Mathf.PI * 2f));
            rim.a = 1f;
            Lay(ref c, rim, Mathf.Abs(r - 0.93f) - 0.035f, px);
            Lay(ref c, gold, Mathf.Abs(r - 0.6f) - 0.006f, px);
            float minute = (Mathf.Repeat(turn * 60f + 0.5f, 1f) - 0.5f) * r * Mathf.PI * 2f / 60f, hour = (Mathf.Repeat(turn * 12f + 0.5f, 1f) - 0.5f) * r * Mathf.PI * 2f / 12f;
            Lay(ref c, gold, Mathf.Max(Mathf.Abs(minute) - 0.004f, Mathf.Abs(r - 0.86f) - 0.018f), px);
            float mark = Mathf.Max(Mathf.Abs(hour) + Mathf.Abs(r - 0.74f) * 0.42f - 0.05f, Mathf.Abs(r - 0.74f) - 0.1f); // a long diamond for each hour
            Lay(ref c, C(0xFFE6A8), mark, px);
            Lay(ref c, gold, Mathf.Abs(r - 0.2f) - 0.01f, px);
            return c;
        }

        // A clock hand pointing up from the middle of the picture.
        public static Color ClockHand(Vector2 p, float px)
        {
            Color c = Color.clear;
            float d = Mathf.Min(Mathf.Max(Mathf.Abs(p.x) - 0.022f, Mathf.Max(-0.16f - p.y, p.y - 0.7f)), Mathf.Min(Mathf.Abs(V(p.x, p.y - 0.55f).magnitude - 0.075f) - 0.018f, Tri(p, V(-0.055f, 0.68f), V(0.055f, 0.68f), V(0f, 0.95f))));
            Lay(ref c, C(0x2A1408), d - 0.014f, px);
            Lay(ref c, Color.Lerp(C(0xB87A2A), C(0xFFE8A8), K(0.5f - p.x * 14f)), d, px);
            Lay(ref c, C(0xFFE8A8), p.magnitude - 0.05f, px);
            return c;
        }

        // A spiky cluster of ice crystals growing up from the bottom of the picture.
        public static Color IceCluster(Vector2 p, float px)
        {
            var c = new Color(0.45f, 0.85f, 1f, 0.34f * Mathf.Exp(-V(p.x, p.y + 0.5f).magnitude * 2.4f) * K((1f - p.magnitude) * 4f));
            for (int i = 0; i < 7; i++)
            {
                float lean = MoreList8[i], tall = MoreList9[i], half = 0.09f + 0.035f * (i / 2);
                Vector2 q = Turn(p - V(lean * -0.0035f, -0.95f), lean);
                float d = Mathf.Max(Mathf.Abs(q.x) - half * K((tall - q.y) / (half * 2.6f)), Mathf.Max(-q.y, q.y - tall));
                Color ice = q.x < -half * 0.25f ? C(0xE4FBFF) : q.x < half * 0.35f ? C(0x86D4FA) : C(0x3A86D0);
                ice = Color.Lerp(ice * 0.75f, ice, K(q.y / tall * 1.3f));
                ice.a = 0.97f;
                Lay(ref c, C(0x12407A), d - 0.012f, px);
                Lay(ref c, ice, d, px);
            }
            return c;
        }

        // A great six-armed snow crystal. White, to be tinted.
        public static Color SnowCrystal(Vector2 p, float px)
        {
            float r = p.magnitude, a = Mathf.Repeat(Mathf.Atan2(p.y, p.x) / (Mathf.PI / 3f) + 0.5f, 1f) - 0.5f;
            var q = V(Mathf.Cos(a * Mathf.PI / 3f), Mathf.Abs(Mathf.Sin(a * Mathf.PI / 3f))) * r; // one arm, folded in half
            float d = Line(q, 0.1f, 0f, 0.93f, 0f, 0.009f);
            for (int i = 0; i < 5; i++)
            {
                float at = 0.28f + i * 0.14f, len = MoreList10[i];
                d = Mathf.Min(d, Line(q, at, 0f, at + len * 0.6f, len * 0.85f, 0.007f));
            }
            d = Mathf.Min(d, Mathf.Min(Mathf.Abs(q.x - 0.17f) - 0.006f, Circle(q, 0.95f, 0f, 0.025f)));
            if (r > 0.97f) return Color.clear;
            return Lit(d, px);
        }

        // A bird of fire flying right. wing: 1 up, 0 down.
        public static Color FireBird(Vector2 p, float px, float wing)
        {
            float d = Cone(p, V(-0.12f, -0.02f), V(0.26f, 0.05f), 0.13f, 0.11f); // the body
            d = Melt(d, Cone(p, V(0.26f, 0.05f), V(0.48f, 0.22f), 0.09f, 0.075f), 0.05f);
            d = Mathf.Min(d, Cone(p, V(0.52f, 0.23f), V(0.68f, 0.18f), 0.035f, 0.004f)); // the beak
            for (int i = 0; i < 3; i++) d = Mathf.Min(d, Cone(p, V(0.46f, 0.27f), V(0.34f - i * 0.05f, 0.44f - i * 0.06f), 0.025f, 0.004f)); // its crest
            for (int i = 0; i < 4; i++) // the long tail
            {
                float y = -0.06f - 0.1f * i, sway = 0.05f * Mathf.Sin(i * 2f + wing * 3f);
                d = Melt(d, Cone(p, V(-0.15f, -0.03f), V(-0.62f, y * 0.7f + sway), 0.075f, 0.05f), 0.04f);
                d = Melt(d, Cone(p, V(-0.62f, y * 0.7f + sway), V(-0.97f + 0.06f * i, y * 1.9f + sway), 0.05f, 0.003f), 0.03f);
            }
            float up = Mathf.Lerp(-0.62f, 0.86f, wing);
            for (int i = 0; i < 6; i++) // feathers fanned along the wing
            {
                float k = i / 5f;
                Vector2 root = V(0.16f - 0.3f * k, 0.05f), tip = V(-0.02f - 0.62f * k, up * (1f - 0.62f * k * k));
                d = Melt(d, Cone(p, root, tip, 0.085f, 0.008f), 0.03f);
            }
            Color c = new Color(1f, 0.36f, 0.05f, Mathf.Exp(-Mathf.Max(0f, d) * 11f) * 0.42f * K((1f - Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y))) * 9f));
            Color fire = Color.Lerp(C(0xFFF6B8), C(0xFF7A14), K(1.15f + d * 11f));
            fire = Color.Lerp(fire, C(0xE8300A), K(V(p.x - 0.15f, p.y).magnitude * 1.1f - 0.3f) * 0.75f);
            fire.a = 1f;
            Lay(ref c, fire, d, px * 1.5f);
            Lay(ref c, C(0x3A0A04), Circle(p, 0.5f, 0.25f, 0.02f), px);
            return c;
        }

        // A fairground wheel without its cabins.
        public static Color BigWheel(Vector2 p, float px)
        {
            float r = p.magnitude, turn = Mathf.Repeat(Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f), 1f), spoke = (Mathf.Repeat(turn * 12f + 0.5f, 1f) - 0.5f) * Mathf.PI * 2f / 12f * r;
            Color c = Color.clear, steel = C(0x8A6AD0);
            float cross = Mathf.Abs(Mathf.Abs(Mathf.Repeat(turn * 12f, 1f) - 0.5f) * 2f - K((r - 0.62f) / 0.26f)) * r * 0.2f;
            Lay(ref c, steel, Mathf.Max(cross - 0.004f, Mathf.Abs(r - 0.75f) - 0.13f), px);
            Lay(ref c, steel, Mathf.Max(Mathf.Abs(spoke) - 0.007f, r - 0.9f), px);
            Lay(ref c, C(0xC8A8FF), Mathf.Min(Mathf.Abs(r - 0.9f) - 0.013f, Mathf.Abs(r - 0.62f) - 0.009f), px);
            float bulb = V((Mathf.Repeat(turn * 48f, 1f) - 0.5f) * Mathf.PI * 2f / 48f * 0.9f, r - 0.9f).magnitude;
            Lay(ref c, Mathf.FloorToInt(turn * 48f) % 2 == 0 ? C(0xFFE27A) : C(0xFF7AC0), bulb - 0.016f, px);
            Lay(ref c, C(0xFFD27A), r - 0.09f, px);
            Lay(ref c, C(0xB04A8A), Mathf.Abs(r - 0.06f) - 0.012f, px);
            return c;
        }

        // A little cabin with a striped roof; and a hot-air balloon.
        public static Color Cabin(Vector2 p, float px, Color paint)
        {
            Color c = Color.clear;
            float car = Mathf.Max(EmojiArt.Box(p - V(0f, -0.42f), V(0.56f, 0.32f), 0.16f), -0.8f - p.y), roof = Mathf.Max(Oval(p, 0f, 0.12f, 0.72f, 0.42f), 0.12f - p.y);
            Lay(ref c, C(0x2A1840), Mathf.Min(Line(p, -0.5f, 0.15f, -0.5f, -0.3f, 0.05f), Line(p, 0.5f, 0.15f, 0.5f, -0.3f, 0.05f)), px);
            Lay(ref c, C(0xFFE6A0) * 0.9f, Mathf.Max(Mathf.Abs(p.x) - 0.47f, Mathf.Max(p.y - 0.14f, -0.2f - p.y)), px);
            Color side = Color.Lerp(paint * 0.55f, paint, K(0.7f - p.x));
            side.a = 1f;
            Lay(ref c, side, car, px);
            Color cloth = Mathf.Repeat(p.x * 2.6f, 1f) < 0.5f ? paint : C(0xFFF4E0);
            cloth.a = 1f;
            Lay(ref c, cloth, roof, px);
            Lay(ref c, C(0xFFD27A), Circle(p, 0f, 0.6f, 0.09f), px);
            return c;
        }

        public static Color HotAirBalloon(Vector2 p, float px, Color one, Color two)
        {
            Color c = Color.clear;
            float half = 0.6f * Mathf.Sqrt(K(1f - Mathf.Pow((p.y - 0.34f) / 0.62f, 2f))) * (p.y < 0.34f ? 0.72f + 0.28f * K((p.y + 0.3f) / 0.64f) : 1f), bag = Mathf.Max(Mathf.Abs(p.x) - half, Mathf.Max(-0.26f - p.y, p.y - 0.96f));
            Lay(ref c, C(0x3A2430), Mathf.Min(Line(p, -0.26f, -0.2f, -0.12f, -0.64f, 0.014f), Line(p, 0.26f, -0.2f, 0.12f, -0.64f, 0.014f)), px);
            Lay(ref c, C(0xFFD27A), Oval(p, 0f, -0.36f, 0.05f, 0.09f), px * 2f); // the burner
            float gore = Mathf.Asin(Mathf.Clamp(p.x / Mathf.Max(0.01f, half), -1f, 1f)) * 2.2f;
            Color cloth = Mathf.Repeat(gore, 1f) < 0.5f ? one : two;
            cloth *= 0.5f + 0.55f * K(0.95f - V(p.x + 0.2f, p.y - 0.55f).magnitude * 0.85f) + 0.25f * K(-p.y * 3f);
            cloth.a = 1f;
            Lay(ref c, cloth, bag, px);
            Lay(ref c, C(0xF0B840), Mathf.Max(bag, Mathf.Abs(p.y - 0.34f + 0.12f * (1f - p.x * p.x * 2.4f)) - 0.035f), px);
            Color wicker = Color.Lerp(C(0x5A3418), C(0xB07A40), Mathf.Repeat(p.y * 18f, 1f));
            wicker.a = 1f;
            Lay(ref c, wicker, EmojiArt.Box(p - V(0f, -0.74f), V(0.14f, 0.12f), 0.03f), px);
            return c;
        }

        // A bolt of lightning with branches, from the top of the picture to the bottom.
        public static Color SkyBolt(Vector2 p, float px, int which)
        {
            float d = 9f;
            Vector2 a = V(0f, 1f);
            for (int i = 1; i <= 9; i++)
            {
                var b = V(0.34f * (CodeCosmetics.Hash(i, which) - 0.5f) + 0.12f * Mathf.Sin(i * 0.7f + which), 1f - i * 0.215f);
                d = Mathf.Min(d, EmojiArt.Segment(p, a, b) - 0.016f * (1.1f - i * 0.09f));
                if (i % 3 == 1)
                {
                    float way = CodeCosmetics.Hash(i, which + 5) < 0.5f ? -1f : 1f;
                    var mid = b + V(way * 0.2f, -0.17f);
                    d = Mathf.Min(d, Mathf.Min(EmojiArt.Segment(p, b, mid) - 0.007f, EmojiArt.Segment(p, mid, mid + V(way * 0.06f, -0.2f)) - 0.004f));
                }
                a = b;
            }
            float glow = Mathf.Exp(-Mathf.Max(0f, d) * 16f) * 0.6f * K((p.y + 1f) * 4f) * K((1f - Mathf.Abs(p.x)) * 6f);
            return Color.Lerp(new Color(0.6f, 0.65f, 1f, glow), new Color(1f, 1f, 1f, 1f), K(0.5f - d / (px * 2f)));
        }

        // One long wave, white-topped. It repeats exactly from side to side (four crests).
        public static Color SeaWave(Vector2 p, float px, Color deep, Color crest)
        {
            float x = p.x * Mathf.PI * 4f, top = 0.42f + 0.3f * (Mathf.Abs(Mathf.Sin(x * 0.5f)) - 0.6f) + 0.06f * Mathf.Sin(x * 2f + 1f), d = p.y - top;
            Color c = Color.Lerp(crest, deep, K(-d * 1.5f));
            c = Color.Lerp(c, Color.white, K(1f + d / 0.09f) * 0.55f);
            c.a = K(0.5f - d / (px * 1.5f)) * K((p.y + 1f) * 1.6f);
            return c;
        }

        // A lighthouse without its light.
        public static Color Lighthouse(Vector2 p, float px)
        {
            Color c = Color.clear;
            float half = 0.21f - 0.08f * K((p.y + 1f) / 1.5f), tower = Mathf.Max(Mathf.Abs(p.x) - half, p.y - 0.42f);
            Color wall = Mathf.Repeat(p.y * 2.1f + p.x * 0.35f, 1f) < 0.5f ? C(0xD0324A) : C(0xF4EEE4);
            wall *= Mathf.Lerp(0.32f, 0.95f, K(0.55f - p.x / half * 0.6f));
            wall.a = 1f;
            Lay(ref c, wall, tower, px);
            Lay(ref c, C(0xFFD98A), Mathf.Min(EmojiArt.Box(p - V(0f, 0.05f), V(0.025f, 0.05f), 0.02f), EmojiArt.Box(p - V(0f, -0.45f), V(0.03f, 0.055f), 0.02f)), px);
            Lay(ref c, C(0x1A2434), EmojiArt.Box(p - V(0f, 0.44f), V(0.2f, 0.025f), 0.01f), px);
            Lay(ref c, C(0xFFF2B0), EmojiArt.Box(p - V(0f, 0.58f), V(0.1f, 0.12f), 0.01f), px);
            float bars = Mathf.Max(Mathf.Abs(Mathf.Repeat(p.x * 14f + 0.5f, 1f) - 0.5f) / 14f - 0.007f, EmojiArt.Box(p - V(0f, 0.58f), V(0.1f, 0.12f), 0.01f));
            Lay(ref c, C(0x1A2434), bars, px);
            Lay(ref c, C(0x8A1E30), Mathf.Max(Oval(p, 0f, 0.7f, 0.15f, 0.16f), 0.7f - p.y), px);
            return c;
        }

        // A glowing lotus, seen from just above the water.
        public static Color Lotus(Vector2 p, float px, Color petal)
        {
            var c = new Color(petal.r, petal.g, petal.b, 0.35f * Mathf.Exp(-V(p.x, p.y * 1.4f).magnitude * 2.6f) * K((1f - p.magnitude) * 4f));
            for (int row = 0; row < 3; row++) // back petals first
            {
                if (row == 2) Lay(ref c, C(0xFFE07A), Oval(p, 0f, -0.12f, 0.16f, 0.12f), px * 3f);
                for (int i = 0; i < 7 - row; i++) // from the outside in
                {
                    int n = 7 - row, at = i % 2 == 0 ? i / 2 : n - 1 - i / 2;
                    float k = at / (n - 1f) * 2f - 1f, order = Mathf.Abs(k); // the outer ones lie flatter
                    float angle = k * (78f - row * 14f), len = (0.92f - row * 0.16f) * (1f - 0.16f * order), wide = 0.17f + 0.02f * row;
                    Vector2 q = Turn(p - V(k * 0.1f, -0.42f + 0.02f * row), -angle * -1f);
                    float t = q.y / len, d = Mathf.Max(Mathf.Abs(q.x) - wide * Mathf.Sin(K(t) * Mathf.PI * 0.94f + 0.12f) * (1.1f - 0.25f * K(t)), Mathf.Max(-q.y, q.y - len));
                    if (d > px * 2f) continue;
                    Color shade = Color.Lerp(Color.Lerp(petal, Color.white, 0.62f), petal * 0.8f, K(t * 1.15f - 0.1f));
                    shade = Color.Lerp(shade, petal * 0.55f, K(1f + d / 0.03f) * 0.55f);
                    shade *= 0.72f + 0.14f * row;
                    shade.a = 1f;
                    Lay(ref c, shade, d, px);
                }
            }
            return c;
        }

        // Half a butterfly's wings: the right-hand side, drawn so that squeezing the picture flaps it.
        public static Color Butterfly(Vector2 p, float px, Color wing)
        {
            Color c = Color.clear;
            var m = V(Mathf.Abs(p.x), p.y);
            float top = Mathf.Min(Cone(m, V(0.05f, 0.02f), V(0.6f, 0.5f), 0.05f, 0.25f), Cone(m, V(0.05f, 0.06f), V(0.74f, 0.7f), 0.03f, 0.13f)), low = Cone(m, V(0.04f, -0.05f), V(0.36f, -0.46f), 0.05f, 0.2f), d = Mathf.Min(top, low);
            c = new Color(wing.r, wing.g, wing.b, 0.22f * Mathf.Exp(-Mathf.Max(0f, d) * 9f) * K((1f - Mathf.Max(m.x, Mathf.Abs(p.y))) * 6f));
            Color body = Color.Lerp(Color.Lerp(wing, Color.white, 0.7f), wing, K(m.magnitude * 1.4f));
            body = Color.Lerp(body, wing * 0.34f, K(1f + d / 0.045f) * 0.85f);
            body = Color.Lerp(body, Color.white, K((0.05f - Mathf.Min(Circle(m, 0.72f, 0.56f, 0f), Circle(m, 0.42f, -0.52f, 0f))) * 40f));
            body.a = 1f;
            Lay(ref c, body, d, px);
            Lay(ref c, C(0x1A1030), Mathf.Min(Oval(p, 0f, 0f, 0.045f, 0.36f), Line(m, 0.02f, 0.32f, 0.16f, 0.62f, 0.01f)), px);
            return c;
        }

        // A ghost ship under ragged sails, heading right.
        public static Color GhostShip(Vector2 p, float px)
        {
            Color c = Color.clear;
            float deck = -0.42f + 0.16f * p.x * p.x + 0.08f * K(-p.x - 0.45f) * 4f, hull = Mathf.Max(p.y - deck, Mathf.Max(Mathf.Max(p.x - 0.72f - (p.y + 0.42f) * 0.9f, -0.8f - p.x + (p.y + 0.42f) * -0.16f), -0.84f - p.y));
            Color line = C(0x0A2A28);
            float masts = Mathf.Min(Line(p, -0.42f, -0.4f, -0.42f, 0.62f, 0.017f), Mathf.Min(Line(p, 0.04f, -0.4f, 0.04f, 0.88f, 0.02f), Line(p, 0.46f, -0.4f, 0.46f, 0.6f, 0.016f)));
            masts = Mathf.Min(masts, Line(p, 0.62f, -0.36f, 0.98f, -0.1f, 0.015f));
            float ropes = Mathf.Min(Line(p, 0.04f, 0.86f, 0.96f, -0.1f, 0.003f), Mathf.Min(Line(p, 0.04f, 0.86f, -0.78f, -0.3f, 0.003f), Line(p, 0.46f, 0.58f, 0.62f, -0.36f, 0.003f)));
            Lay(ref c, C(0x5AC0A8), ropes, px);
            Lay(ref c, line, masts, px);
            for (int m = 0; m < 3; m++)
                for (int s = 0; s < 2; s++)
                {
                    float at = MoreList11[m], y = MoreList12[m] + s * MoreList13[m], w = MoreList14[m] * (1f - 0.22f * s), h = MoreList15[m];
                    Vector2 q = p - V(at + 0.05f * Mathf.Cos((p.y - y) / h * 1.5f), y);
                    if (Mathf.Abs(q.x) > w + 0.02f || Mathf.Abs(q.y) > h + 0.02f) continue;
                    float tear = Rough(p.x * 13f + m * 5f, p.y * 9f + s * 3f), d = Mathf.Max(Mathf.Abs(q.x) - w, Mathf.Max(q.y - h, -h - q.y + 0.09f * tear));
                    if (d > px * 2f || tear > 0.67f) continue; // holes
                    Color sail = Color.Lerp(C(0x2A8A7A), C(0xD8FFF0), K(0.5f + q.y / h * 0.3f + q.x / w * 0.3f)) * (0.85f + 0.3f * tear);
                    sail.a = 0.88f;
                    Lay(ref c, sail, d, px);
                }
            Color wood = Color.Lerp(C(0x0A2422), C(0x2E6A5E), K(0.8f + (p.y - deck) * 2.2f)) * (Mathf.Repeat(p.y * 17f, 1f) < 0.12f ? 0.6f : 1f);
            wood.a = 1f;
            Lay(ref c, new Color(0.4f, 1f, 0.85f, 0.9f), hull - 0.012f, px * 2f);
            Lay(ref c, wood, hull, px);
            float port = V((Mathf.Repeat(p.x * 5.6f, 1f) - 0.5f) / 5.6f, p.y + 0.58f).magnitude - 0.028f;
            if (p.x > -0.68f && p.x < 0.5f) Lay(ref c, C(0xB8FFD8), Mathf.Max(port, hull), px);
            Lay(ref c, C(0xFFD27A), Mathf.Min(EmojiArt.Box(p - V(-0.7f, -0.3f), V(0.03f, 0.045f), 0.02f), Circle(p, 0.66f, -0.3f, 0.03f)), px);
            c.a *= K((p.y + 0.92f) * 7f); // the water hides its keel
            return c;
        }

        // A round little ghost, and a grinning pumpkin (alight or not).
        public static Color Spook(Vector2 p, float px)
        {
            float hem = -0.62f + 0.1f * Mathf.Sin(p.x * 13f), half = 0.46f + 0.07f * K(-p.y), d = Mathf.Max(p.y > 0.2f ? V(p.x, p.y - 0.2f).magnitude - 0.46f : Mathf.Abs(p.x) - half, hem - p.y);
            d = Mathf.Min(d, Mathf.Min(Oval(Turn(p - V(-0.55f, -0.02f), 30f), 0f, 0f, 0.17f, 0.09f), Oval(Turn(p - V(0.55f, 0.06f), 40f), 0f, 0f, 0.17f, 0.09f)));
            var c = new Color(0.75f, 0.85f, 1f, 0.36f * Mathf.Exp(-Mathf.Max(0f, d) * 6f) * K((1f - p.magnitude) * 5f));
            Color sheet = Color.Lerp(C(0x9AA8E8), C(0xF6FAFF), K(0.62f + p.y * 0.8f - p.x * 0.4f));
            sheet.a = 0.4f + 0.56f * K((p.y + 0.6f) * 1.2f);
            Lay(ref c, sheet, d, px);
            var m = V(Mathf.Abs(p.x), p.y);
            Color ink = C(0x1C1838);
            Lay(ref c, ink, Mathf.Min(Oval(m, 0.17f, 0.26f, 0.07f, 0.1f), Oval(p, 0f, 0.02f, 0.09f, 0.12f)), px);
            Lay(ref c, Color.white, Circle(p, -0.19f, 0.3f, 0.025f), px);
            Lay(ref c, Color.white, Circle(p, 0.15f, 0.3f, 0.025f), px);
            Lay(ref c, new Color(1f, 0.5f, 0.7f, 0.5f), Oval(m, 0.31f, 0.1f, 0.07f, 0.045f), px * 2f);
            return c;
        }

        public static Color Pumpkin(Vector2 p, float px, bool face)
        {
            Color c = Color.clear;
            var m = V(Mathf.Abs(p.x), p.y);
            float eye = Tri(m, V(0.13f, 0.02f), V(0.42f, 0.06f), V(0.3f, 0.3f)), nose = Tri(p, V(-0.07f, -0.08f), V(0.07f, -0.08f), V(0f, 0.05f));
            float grin = Mathf.Max(Oval(p, 0f, -0.12f, 0.52f, 0.36f), -Oval(p, 0f, 0.06f, 0.6f, 0.34f));
            float tooth = Mathf.Min(EmojiArt.Box(m - V(0.17f, -0.27f), V(0.045f, 0.045f), 0f), EmojiArt.Box(p - V(0f, -0.46f), V(0.05f, 0.04f), 0f));
            float hole = Mathf.Min(Mathf.Min(eye, nose), Mathf.Max(grin, -tooth));
            if (face) // only the light inside
            {
                c = new Color(1f, 0.62f, 0.16f, K(0.5f - hole / px) + Mathf.Exp(-Mathf.Max(0f, hole) * 13f) * 0.45f);
                return c;
            }
            float body = 9f;
            Color skin = C(0x8A3208);
            for (int i = 0; i < 5; i++)
            {
                float at = MoreList16[i], d = Oval(p, at, -0.12f, i < 2 ? 0.36f : 0.38f, 0.6f);
                Color rib = Color.Lerp(C(0xFFA02E), C(0x9A3606), K(V((p.x - at + 0.06f) * 2.1f, (p.y - 0.12f) * 1.1f).magnitude * 1.05f - 0.1f));
                rib.a = 1f;
                Lay(ref c, skin, d - 0.02f, px);
                Lay(ref c, rib, d, px);
                body = Mathf.Min(body, d);
            }
            Lay(ref c, C(0x3E6A2A), Cone(p, V(0f, 0.42f), V(0.12f, 0.76f), 0.09f, 0.055f), px);
            Lay(ref c, C(0x4A1604), hole - 0.02f, px);
            Lay(ref c, C(0xFFB43A), hole, px);
            return c;
        }

        // Fixed lists used while painting: making them again for every pixel was slow.
        private static readonly int[] MoreList1 = { 0xE86AA0, 0x7A5AD0, 0xD84A88, 0x4A2A80 };
        private static readonly int[] MoreList2 = { 0xF6A8C8, 0x9A7AE8, 0xF07AAC, 0x5E3A98 };
        private static readonly float[] MoreList3 = { 0.62f, 0.5f, -0.56f, -0.66f };
        private static readonly float[] MoreList4 = { -0.45f, 0.3f, -0.95f, 1.02f, 0f };
        private static readonly float[] MoreList5 = { 0.24f, 0.22f, 0.36f, 0.38f, 0.3f };
        private static readonly float[] MoreList6 = { 0.17f, 0.15f, 0.27f, 0.29f, 0.2f };
        private static readonly Vector2[] MoreList7 = { V(-0.23f, 0.1f), V(0.23f, 0.06f), V(0f, 0.19f), V(-0.115f, 0.03f), V(0.115f, 0.03f), V(0f, 0.36f) };
        private static readonly float[] MoreList8 = { -52f, 48f, -32f, 30f, -14f, 16f, 1f };
        private static readonly float[] MoreList9 = { 0.7f, 0.76f, 1.0f, 0.95f, 1.34f, 1.18f, 1.72f };
        private static readonly float[] MoreList10 = { 0.12f, 0.2f, 0.24f, 0.16f, 0.08f };
        private static readonly float[] MoreList11 = { -0.42f, 0.04f, 0.46f };
        private static readonly float[] MoreList12 = { 0.02f, 0.06f, 0f };
        private static readonly float[] MoreList13 = { 0.36f, 0.45f, 0.35f };
        private static readonly float[] MoreList14 = { 0.19f, 0.23f, 0.17f };
        private static readonly float[] MoreList15 = { 0.15f, 0.19f, 0.145f };
        private static readonly float[] MoreList16 = { -0.52f, 0.52f, -0.27f, 0.27f, 0f };
    }
}
