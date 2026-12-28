using UnityEditor;
using UnityEngine;
using static Palace.EditorTools.PalaceArtGenerator;

namespace Palace.EditorTools
{
    // The Strike range's tables and card faces (see StrikeCollections): each table has its collection's design painted onto the felt.
    public static class PalaceStrikeArt
    {
        public const string TablePrefix = "strike_table_", FacePrefix = "strike_face_";
        private const float FeltW = 1808f, FeltH = 784f;

        [MenuItem("Palace/Setup/Paint Strike Collections", priority = 37)]
        public static void RegenerateMenu()
        {
            Generate();
            AssetDatabase.Refresh();
            foreach (var set in StrikeCollections.All)
            {
                ConfigureSprite(TablePrefix + set.key, 2048);
                ConfigureSprite(FacePrefix + set.key, 512);
            }
            var lib = AssetDatabase.LoadAssetAtPath<CosmeticLibrary>(LibraryPath);
            if (lib != null)
            {
                AddToLibrary(lib);
                PalaceTableStore.Organise(lib);
                EditorUtility.SetDirty(lib);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Palace] Strike collections painted.");
        }

        public static void Generate()
        {
            string[] args = System.Environment.GetCommandLineArgs(); // -palace-only key,key paints just those
            int at = System.Array.IndexOf(args, "-palace-only");
            var sets = at < 0 ? StrikeCollections.All : StrikeCollections.All.FindAll(s => System.Array.IndexOf(args[at + 1].Split(','), s.key) >= 0);
            try
            {
                foreach (var set in sets)
                {
                    var style = set.felt;
                    // The felt's brush shading darkens the design a lot, so lift it a little first.
                    PalacePubArt.FeltPaint = (u, v) =>
                    {
                        Color c = CodeCosmetics.Sample(style, new Vector2((u - 0.5f) * FeltW, (v - 0.5f) * FeltH), u, v);
                        return new Color(Mathf.Min(1f, c.r * 1.25f + 0.03f), Mathf.Min(1f, c.g * 1.25f + 0.03f), Mathf.Min(1f, c.b * 1.25f + 0.03f), 1f);
                    };
                    Render(TablePrefix + set.key, 2048, 1024, PalacePubArt.TableColor);
                }
                PalacePubArt.FeltPaint = null;

                foreach (var set in sets)
                {
                    var s = set;
                    PalacePubArt.WithPaper(StrikeCollections.C(s.paper), StrikeCollections.C(s.shade), StrikeCollections.C(s.edge), StrikeCollections.C(s.ink),
                        () => Render(FacePrefix + s.key, 280, 392, PalacePubArt.CardFaceColor));
                }
            }
            finally { PalacePubArt.FeltPaint = null; }
        }

        // The tables go after the premium range (before the flags); the decks go after the premium decks.
        public static void AddToLibrary(CosmeticLibrary lib)
        {
            lib.tables.RemoveAll(t => t.id.StartsWith("table_strike_"));
            lib.decks.RemoveAll(d => d.id.StartsWith("deck_strike_"));

            var tables = new System.Collections.Generic.List<TableSkin>();
            foreach (var set in StrikeCollections.All)
            {
                Sprite s = LoadSprite(TablePrefix + set.key);
                if (s != null)
                    tables.Add(new TableSkin { id = set.TableId, displayName = set.name, price = set.TableCost, table = s, preview = s });
            }
            int at = lib.tables.FindIndex(t => t.id.StartsWith("table_flag_"));
            lib.tables.InsertRange(at < 0 ? lib.tables.Count : at, tables);

            foreach (var set in StrikeCollections.All)
            {
                Sprite face = LoadSprite(FacePrefix + set.key);
                if (face == null) continue;
                lib.decks.Add(new DeckSkin
                {
                    id = set.DeckId, displayName = set.name, price = set.Price(StrikeCollections.DeckPrice), face = face, preview = face, premium = true,
                    hearts = LoadSprite("pub_suit_hearts"), diamonds = LoadSprite("pub_suit_diamonds"),
                    spades = LoadSprite("pub_suit_spades"), clubs = LoadSprite("pub_suit_clubs"),
                    jack = LoadSprite("pub_icon_jack"), queen = LoadSprite("pub_icon_queen"), king = LoadSprite("pub_icon_king"),
                    red = set.red, black = set.black
                });
            }
        }
    }
}
