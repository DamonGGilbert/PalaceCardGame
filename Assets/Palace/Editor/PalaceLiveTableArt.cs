using UnityEditor;
using UnityEngine;
using static Palace.EditorTools.PalaceArtGenerator;

namespace Palace.EditorTools
{
    /// <summary>
    /// Paints the felt of the five animated tables (LiveTables) and adds them to the catalogue at 25,000 coins.
    /// The movement itself is added in the game (TableLifeFx), so the pictures are still images like every table.
    /// </summary>
    public static class PalaceLiveTableArt
    {
        public const string TablePrefix = "live_table_";
        private const float FeltW = 1808f, FeltH = 784f;

        [MenuItem("Palace/Setup/Paint Animated Tables", priority = 38)]
        public static void RegenerateMenu()
        {
            try
            {
                foreach (var set in LiveTables.All)
                {
                    var style = set.felt;
                    PalacePubArt.FeltPaint = (u, v) =>
                    {
                        Color c = CodeCosmetics.Sample(style, new Vector2((u - 0.5f) * FeltW, (v - 0.5f) * FeltH), u, v);
                        return new Color(Mathf.Min(1f, c.r * 1.25f + 0.03f), Mathf.Min(1f, c.g * 1.25f + 0.03f), Mathf.Min(1f, c.b * 1.25f + 0.03f), 1f);
                    };
                    Render(TablePrefix + set.key, 2048, 1024, PalacePubArt.TableColor);
                }
            }
            finally { PalacePubArt.FeltPaint = null; }

            AssetDatabase.Refresh();
            foreach (var set in LiveTables.All) ConfigureSprite(TablePrefix + set.key, 2048);
            var lib = AssetDatabase.LoadAssetAtPath<CosmeticLibrary>(LibraryPath);
            if (lib != null)
            {
                AddToLibrary(lib);
                PalaceTableStore.Organise(lib);
                EditorUtility.SetDirty(lib);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Palace] Animated tables painted.");
        }

        /// <summary>The animated tables go first in the premium range (before the Strike tables).</summary>
        public static void AddToLibrary(CosmeticLibrary lib)
        {
            lib.tables.RemoveAll(t => t.id.StartsWith(LiveTables.IdPrefix));
            var tables = new System.Collections.Generic.List<TableSkin>();
            foreach (var set in LiveTables.All)
            {
                Sprite s = LoadSprite(TablePrefix + set.key);
                if (s != null)
                    tables.Add(new TableSkin
                    {
                        id = set.Id, displayName = set.name, price = LiveTables.Price, table = s, preview = s, premium = true,
                        life = set.life
                    });
            }
            int at = lib.tables.FindIndex(t => t.id.StartsWith("table_strike_"));
            if (at < 0) at = lib.tables.FindIndex(t => t.id.StartsWith("table_flag_"));
            lib.tables.InsertRange(at < 0 ? lib.tables.Count : at, tables);
        }
    }
}
