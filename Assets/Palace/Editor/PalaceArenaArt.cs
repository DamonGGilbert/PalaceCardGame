using UnityEditor;
using UnityEngine;
using static Palace.EditorTools.PalaceArtGenerator;

namespace Palace.EditorTools
{
    /// <summary>
    /// The "arena" tables: a mid-priced range (1,800 to 3,000 coins) between the plain pub tables and the premium
    /// range, each with its own theme painted onto the felt (sunset, forest, frozen lake, desert, lava, cherry
    /// blossom, velvet). Painted in code like the premium range, through the same table art (wooden rail, brush
    /// strokes on the felt). Your chosen table also shows behind the main menu.
    /// Prices here are before Cosmetics.PriceMultiplier (x10).
    /// </summary>
    public static class PalaceArenaArt
    {
        public static readonly (string id, string name, int price)[] Tables =
        {
            ("sunset", "Sunset Boulevard", 180), ("forest", "Forest Glade", 200), ("frost", "Frozen Lake", 220),
            ("desert", "Desert Dunes", 220), ("blossom", "Cherry Blossom", 250), ("velvet", "Midnight Velvet", 260),
            ("lava", "Lava Rock", 300)
        };

        public const string FilePrefix = "arena_table_";
        private const float Aspect = 1808f / 784f; // the felt's width / height

        [MenuItem("Palace/Setup/Paint Arena Tables", priority = 36)]
        public static void RegenerateMenu()
        {
            Generate();
            AssetDatabase.Refresh();
            foreach (var (id, _, _) in Tables) ConfigureSprite(FilePrefix + id, 2048);
            var lib = AssetDatabase.LoadAssetAtPath<CosmeticLibrary>(LibraryPath);
            if (lib != null)
            {
                AddToLibrary(lib);
                PalaceTableStore.Organise(lib);
                EditorUtility.SetDirty(lib);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Palace] Arena tables painted.");
        }

        public static void Generate()
        {
            try
            {
                foreach (var (id, _, _) in Tables)
                {
                    string theme = id;
                    PalacePubArt.FeltPaint = (u, v) => Paint(theme, u * Aspect, v);
                    Render(FilePrefix + id, 2048, 1024, PalacePubArt.TableColor);
                }
            }
            finally { PalacePubArt.FeltPaint = null; }
        }

        /// <summary>Adds the arena tables after the pub tables, before the premium range and the flags.</summary>
        public static void AddToLibrary(CosmeticLibrary lib)
        {
            lib.tables.RemoveAll(t => t.id.StartsWith("table_arena_"));
            var items = new System.Collections.Generic.List<TableSkin>();
            foreach (var (id, name, price) in Tables)
            {
                Sprite s = LoadSprite(FilePrefix + id);
                if (s != null) items.Add(new TableSkin { id = "table_arena_" + id, displayName = name, price = price, table = s, preview = s });
            }
            int at = lib.tables.FindIndex(t => t.id.StartsWith("table_premium_"));
            if (at < 0) at = lib.tables.FindIndex(t => t.id.StartsWith("table_flag_"));
            lib.tables.InsertRange(at < 0 ? lib.tables.Count : at, items);
        }

        // ------------------------------------------------------------------ the themes
        // (x, y): x 0..Aspect across the felt, y 0..1 up it. Colours are bright: the brush shading darkens them.

        private static Color Paint(string theme, float x, float y)
        {
            switch (theme)
            {
                case "sunset": return Sunset(x, y);
                case "forest": return Forest(x, y);
                case "frost": return Frost(x, y);
                case "desert": return Desert(x, y);
                case "blossom": return Blossom(x, y);
                case "velvet": return Velvet(x, y);
                default: return Lava(x, y);
            }
        }

        private static float N(float x, float y, int octaves, int seed) => PalacePubArt.Grain(x * 4f, y * 4f, octaves, seed);

        /// <summary>A warm evening sky: violet at the top, orange through the middle, gold at the bottom, soft streaks of cloud.</summary>
        private static Color Sunset(float x, float y)
        {
            float t = Mathf.Clamp01(y + (N(x * 0.6f, y * 0.25f, 3, 701) - 0.5f) * 0.12f);
            Color c = t > 0.55f ? Color.Lerp(Hex(0xF07A3E), Hex(0x6B3A8C), (t - 0.55f) / 0.45f)
                                : Color.Lerp(Hex(0xFFC35A), Hex(0xF07A3E), t / 0.55f);
            float streak = Mathf.Clamp01((N(x * 0.15f, y * 2.2f, 3, 702) - 0.55f) * 3f);
            return Color.Lerp(c, Hex(0xFFD9A8), streak * 0.35f);
        }

        /// <summary>A forest floor in dappled sunlight: deep greens with patches of light.</summary>
        private static Color Forest(float x, float y)
        {
            float n = N(x * 0.8f, y * 0.8f, 4, 711);
            Color c = Color.Lerp(Hex(0x24603A), Hex(0x3E8A4A), n);
            float light = Mathf.Clamp01((N(x * 0.5f, y * 0.5f, 3, 712) - 0.58f) * 5f);
            c = Color.Lerp(c, Hex(0x9BD06A), light * 0.6f);
            float shade = Mathf.Clamp01((0.42f - N(x * 1.6f, y * 1.6f, 2, 713)) * 4f);
            return Color.Lerp(c, Hex(0x173D25), shade * 0.5f);
        }

        /// <summary>Ice over deep water: pale blue with white cracks running through it.</summary>
        private static Color Frost(float x, float y)
        {
            Color c = Color.Lerp(Hex(0x6FB3DB), Hex(0xCDEBFA), N(x * 0.5f, y * 0.5f, 4, 721));
            float edge = Cells(x * 4f, y * 4f, 722);
            c = Color.Lerp(c, Color.white, Mathf.Clamp01(1f - edge * 40f) * 0.8f);
            c = Color.Lerp(c, Hex(0xE8F7FF), Mathf.Clamp01((N(x * 2f, y * 2f, 2, 723) - 0.6f) * 3f) * 0.4f); // frosty patches
            return c;
        }

        /// <summary>Rolling sand dunes: wavy ridges with a light side and a shadow side.</summary>
        private static Color Desert(float x, float y)
        {
            float warp = (N(x * 0.4f, y * 0.4f, 3, 731) - 0.5f) * 1.6f;
            float wave = Mathf.Sin((y * 9f + warp + x * 0.6f) * Mathf.PI);
            Color c = Color.Lerp(Hex(0xC9935A), Hex(0xF2D29A), 0.5f + 0.5f * wave);
            c = Color.Lerp(c, Hex(0xE8C285), (N(x * 3f, y * 3f, 2, 732) - 0.5f) * 0.6f + 0.2f); // grain in the sand
            return c;
        }

        /// <summary>Pale pink with cherry blossoms scattered across it.</summary>
        private static Color Blossom(float x, float y)
        {
            Color c = Color.Lerp(Hex(0xF6CFDB), Hex(0xFBE6EC), N(x * 0.6f, y * 0.6f, 3, 741));
            const float cell = 0.16f;
            int ix = Mathf.FloorToInt(x / cell), iy = Mathf.FloorToInt(y / cell);
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int cx = ix + ox, cy = iy + oy;
                    if (Hash(cx, cy, 742) > 0.45f) continue; // not every cell has a flower
                    Vector2 centre = new Vector2((cx + 0.2f + Hash(cx, cy, 743) * 0.6f) * cell, (cy + 0.2f + Hash(cx, cy, 744) * 0.6f) * cell);
                    Vector2 d = new Vector2(x, y) - centre;
                    float size = cell * (0.22f + Hash(cx, cy, 745) * 0.14f);
                    float ang = Mathf.Atan2(d.y, d.x) + Hash(cx, cy, 746) * 6.28f;
                    float petals = size * (0.65f + 0.35f * Mathf.Abs(Mathf.Cos(ang * 2.5f)));    // five rounded petals
                    float r = d.magnitude;
                    if (r < petals) c = Color.Lerp(Hex(0xF29BB8), Color.white, Mathf.Clamp01(1f - r / petals) * 0.7f);
                    if (r < size * 0.18f) c = Hex(0xE8B04A);                                   // the middle
                }
            return c;
        }

        /// <summary>Deep plum velvet, quilted in diamonds with a soft sheen.</summary>
        private static Color Velvet(float x, float y)
        {
            float u = (x + y) * 6f, v = (x - y) * 6f;
            float du = Mathf.Abs(u - Mathf.Round(u)), dv = Mathf.Abs(v - Mathf.Round(v));
            float seam = Mathf.Min(du, dv);
            float puff = Mathf.Clamp01(seam * 2.4f);
            Color c = Color.Lerp(Hex(0x4A1A5C), Hex(0x8A3FA6), puff);
            c = Color.Lerp(c, Hex(0x2A0C36), Mathf.Clamp01(1f - seam * 30f) * 0.6f);   // the stitched seams
            float sheen = Mathf.Clamp01((N(x * 0.3f, y * 0.3f, 2, 751) - 0.45f) * 2f);
            return Color.Lerp(c, Hex(0xB86FD0), sheen * 0.25f);
        }

        /// <summary>Dark volcanic rock split by glowing lava.</summary>
        private static Color Lava(float x, float y)
        {
            Color c = Color.Lerp(Hex(0x3A322E), Hex(0x5A4C44), N(x * 1.2f, y * 1.2f, 4, 761));
            float edge = Cells(x * 3f, y * 3f, 762);
            float glow = Mathf.Exp(-edge * 18f);
            c = Color.Lerp(c, Hex(0xE8501A), glow * 0.85f);
            return Color.Lerp(c, Hex(0xFFD24A), Mathf.Clamp01(1f - edge * 60f));
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Distance to the nearest edge between irregular cells (0 on an edge): cracks.</summary>
        private static float Cells(float x, float y, int seed)
        {
            int gx = Mathf.FloorToInt(x), gy = Mathf.FloorToInt(y);
            float f1 = 9f, f2 = 9f;
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int cx = gx + ox, cy = gy + oy;
                    float px = cx + 0.15f + Hash(cx, cy, seed) * 0.7f, py = cy + 0.15f + Hash(cy, cx, seed + 1) * 0.7f;
                    float d = Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                    if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) f2 = d;
                }
            return f2 - f1;
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        private static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}
