using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Palace
{
    public enum CosmeticCategory { Table, Deck, CardBack, Banner, NameStyle, Effects, Font, Celebration, Frame }

    /// <summary>Burn effects. Add new ones at the end (online play sends the item id, saves keep ids).</summary>
    public enum FxStyle
    {
        Classic, Water, Neon, Frost, GoldRush, Galaxy, Toxic, Confetti, Lightning, Shadow, Rift, Eyes, Snow, Bats,
        // The Strike range (StrikeCollections)
        Overload, Inferno, CarbonStrike, Frostbite, Biohazard, Thunderstrike, Kaboom, Sanctuary, ShadowVeil, Gale,
        TidalWave, Stampede
    }

    /// <summary>What plays when a player wins the round.</summary>
    public enum CelebrationStyle
    {
        Confetti, Fireworks, CoinShower, Starburst, Bubbles,
        // The Strike range (StrikeCollections)
        NeonSurge, Firestorm, CheckeredFlag, Blizzard, ToxicBloom, Thunderclap, PaintBomb, HealingBloom, SmokeBomb, GaleForce,
        PearlTide, Hoedown
    }

    [Serializable]
    public class CosmeticItem
    {
        public string id;
        public string displayName;
        public int price;            // in coins; 0 = free / owned from the start
        public Sprite preview;       // shown on the Customise screen
        public bool storeOnly;       // only from a real-money pack (none at the moment: everything is bought with coins)
        public bool premium;         // the luxury range: shown with a PREMIUM badge
    }

    [Serializable] public class TableSkin : CosmeticItem
    {
        public Sprite table;         // only for old libraries; tables are now loaded on demand from tablePath
        public string tablePath;     // Resources path, e.g. "Tables/flag_table_poland"
        public bool animatedWater;   // shimmering caustics over the felt
        public TableLife life;       // an animated table (LiveTables): what moves over the felt

        // Tables are big (2048 x 1024), so only the one you're using is in memory: it's loaded when
        // first needed and released when you switch to another (Cosmetics.ApplyThemes).
        [NonSerialized] private Sprite loaded;

        public Sprite Load()
        {
            if (table != null) return table;
            if (loaded == null && !string.IsNullOrEmpty(tablePath)) loaded = Resources.Load<Sprite>(tablePath);
            return loaded;
        }

        public void Release() => loaded = null;
    }

    [Serializable] public class DeckSkin : CosmeticItem
    {
        public Sprite face, hearts, diamonds, spades, clubs, jack, queen, king;
        public Color red = Color.red, black = Color.black;
    }

    [Serializable] public class BackSkin : CosmeticItem
    {
        public Sprite back;

        /// <summary>The card back picture (designs made in code draw it the first time it's needed).</summary>
        public virtual Sprite Back => back;
    }

    [Serializable] public class BannerSkin : CosmeticItem
    {
        public Sprite plate;
        public Color tint = Color.white;
        public Color text = Color.white;
        [Range(0f, 0.5f)] public float textOutline;   // dark outline so a name reads on a busy banner (flags)

        /// <summary>The banner picture (designs made in code draw it the first time it's needed).</summary>
        public virtual Sprite Plate => plate;
    }

    [Serializable] public class NameStyle : CosmeticItem
    {
        public Color face = Color.white;
        public Color outline = Color.black;
        [Range(0f, 0.5f)] public float outlineWidth;
    }

    [Serializable] public class EffectSkin : CosmeticItem
    {
        public FxStyle style;
    }

    /// <summary>A font for your name on your seat (shown to everyone at the table, online too).</summary>
    [Serializable] public class FontSkin : CosmeticItem
    {
        public TMP_FontAsset font;
        public float sizeScale = 1f;   // some display fonts run large or small
    }

    [Serializable] public class CelebrationSkin : CosmeticItem
    {
        public CelebrationStyle style;
    }

    /// <summary>
    /// Every cosmetic in the game. Lives at Assets/Palace/Resources/CosmeticLibrary.asset and is
    /// filled in by Palace > Setup > 2 - Generate Art. To add an item: add an entry here (or in the
    /// generator) with a unique id and a price; the Customise screen picks it up automatically.
    /// </summary>
    [CreateAssetMenu(menuName = "Palace/Cosmetic Library", fileName = "CosmeticLibrary")]
    public class CosmeticLibrary : ScriptableObject
    {
        public List<TableSkin> tables = new List<TableSkin>();
        public List<DeckSkin> decks = new List<DeckSkin>();
        public List<BackSkin> backs = new List<BackSkin>();
        public List<BannerSkin> banners = new List<BannerSkin>();
        public List<NameStyle> nameStyles = new List<NameStyle>();
        public List<EffectSkin> effects = new List<EffectSkin>();
        public List<FontSkin> fonts = new List<FontSkin>();
        public List<CelebrationSkin> celebrations = new List<CelebrationSkin>();

        [Tooltip("Tileable light-ripple texture for animated water tables.")]
        public Texture2D waterCaustics;
        [Tooltip("White stadium shape matching the felt, used to keep the water inside the rail.")]
        public Sprite feltMask;

        private static CosmeticLibrary loaded;

        public static CosmeticLibrary Instance
        {
            get
            {
                if (loaded == null)
                {
                    loaded = Resources.Load<CosmeticLibrary>("CosmeticLibrary");
                    if (loaded != null) loaded.AddBuiltIns();
                }
                return loaded;
            }
        }

        /// <summary>
        /// Effects and celebrations are drawn entirely in code, so they're listed here rather than by
        /// Generate Art: they appear straight away without regenerating anything. Prices are before
        /// Cosmetics.PriceMultiplier (x10), so 400 here = 4,000 coins in the game.
        /// </summary>
        private static readonly (string id, string name, int price, FxStyle style)[] CodeEffects =
        {
            ("fx_neon", "Neon", 400, FxStyle.Neon),
            ("fx_frost", "Frost", 400, FxStyle.Frost),
            ("fx_gold", "Gold Rush", 600, FxStyle.GoldRush),
            ("fx_galaxy", "Galaxy", 600, FxStyle.Galaxy),
            ("fx_toxic", "Toxic", 450, FxStyle.Toxic),
            ("fx_confetti", "Party", 500, FxStyle.Confetti),
            ("fx_lightning", "Lightning", 700, FxStyle.Lightning),
            ("fx_shadow", "Shadow", 700, FxStyle.Shadow),
            ("fx_violet_rift", "Violet Rift", 800, FxStyle.Rift),
            ("fx_all_seeing", "All-Seeing", 800, FxStyle.Eyes),
            // Seasonal event rewards (earned during the event, never sold)
            ("fx_event_winter", "Snowstorm", 1, FxStyle.Snow),
            ("fx_event_halloween", "Bat Swarm", 1, FxStyle.Bats)
        };

        private static readonly (string id, string name, int price, CelebrationStyle style)[] CodeCelebrations =
        {
            ("win_confetti", "Confetti", 0, CelebrationStyle.Confetti),
            ("win_fireworks", "Fireworks", 500, CelebrationStyle.Fireworks),
            ("win_coins", "Coin Shower", 500, CelebrationStyle.CoinShower),
            ("win_starburst", "Starburst", 400, CelebrationStyle.Starburst),
            ("win_bubbles", "Bubbles", 350, CelebrationStyle.Bubbles)
        };

        private static readonly (string id, string name, Color face)[] FreeNameColours =
        {
            ("name_col_white", "White", new Color(1f, 1f, 1f)),
            ("name_col_yellow", "Sunshine", new Color(1f, 0.9f, 0.3f)),
            ("name_col_sky", "Sky", new Color(0.5f, 0.85f, 1f)),
            ("name_col_mint", "Mint", new Color(0.55f, 1f, 0.6f)),
            ("name_col_pink", "Rose", new Color(1f, 0.6f, 0.8f)),
        };

        private void AddBuiltIns()
        {
            // Free name colours, each with a dark edge so it reads on any banner.
            int at = Mathf.Min(1, nameStyles.Count); // straight after "Plain"
            foreach (var (id, label, face) in FreeNameColours)
                if (!nameStyles.Exists(n => n.id == id))
                    nameStyles.Insert(at++, new NameStyle { id = id, displayName = label, price = 0, face = face, outline = new Color(0.05f, 0.03f, 0.02f, 1f), outlineWidth = 0.24f });
            if (!fonts.Exists(f => f.id == "font_default")) // the game's own font, free (the name fonts come from Generate Art)
                fonts.Insert(0, new FontSkin { id = "font_default", displayName = "Classic", price = 0, font = null });
            // The old Supporter Pack items are now ordinary (expensive) coin items, even in a library
            // generated before the shop was simplified.
            foreach (var item in banners)
                if (item.id == "banner_supporter" && item.storeOnly) { item.storeOnly = false; item.price = 800; item.displayName = "Royal Gold"; }
            foreach (var item in nameStyles)
                if (item.id == "name_royal" && item.storeOnly) { item.storeOnly = false; item.price = 600; item.displayName = "Royal"; }

            foreach (var (id, name, price, style) in CodeEffects)
                if (!effects.Exists(e => e.id == id))
                    effects.Add(new EffectSkin { id = id, displayName = name, price = price, style = style });
            foreach (var (id, name, price, style) in CodeCelebrations)
                if (!celebrations.Exists(c => c.id == id))
                    celebrations.Add(new CelebrationSkin { id = id, displayName = name, price = price, style = style });

            // The Strike range: a name style, burn and win for each collection (their backs, banners and frames are
            // added with the other code designs; tables and card faces come from Generate Art / PalaceStrikeArt).
            foreach (var set in StrikeCollections.All)
            {
                if (!nameStyles.Exists(n => n.id == set.NameId))
                    nameStyles.Add(new NameStyle
                    {
                        id = set.NameId, displayName = set.name, price = StrikeCollections.NamePrice,
                        face = set.nameFace, outline = set.nameOutline, outlineWidth = set.nameOutlineWidth
                    });
                if (!effects.Exists(e => e.id == set.BurnId))
                    effects.Add(new EffectSkin { id = set.BurnId, displayName = set.burnName, price = StrikeCollections.BurnPrice, style = set.burn, premium = true });
                if (!celebrations.Exists(c => c.id == set.WinId))
                    celebrations.Add(new CelebrationSkin { id = set.WinId, displayName = set.winName, price = StrikeCollections.WinPrice, style = set.win, premium = true });
            }

            // Card backs and banners drawn in code (cute, girly, cool and classic designs; the animated ones are dear).
            // When Unity reloads its scripts (after a code change, in the editor only) it keeps these lists but turns the
            // code designs into plain entries with no picture, which showed as white banners: swap those for the real ones.
            backs.RemoveAll(x => !(x is CodeBack) && CodeCosmetics.Backs.Exists(b => b.id == x.id));
            banners.RemoveAll(x => !(x is CodeBanner) && CodeCosmetics.Banners.Exists(b => b.id == x.id));
            foreach (var b in CodeCosmetics.Backs)
                if (!backs.Exists(x => x.id == b.id)) backs.Add(b);
            foreach (var b in CodeCosmetics.Banners)
                if (!banners.Exists(x => x.id == b.id)) banners.Add(b);

            // The long run of country flags goes at the end of each list, so the other designs come first.
            FlagsLast(tables);
            FlagsLast(backs);
            FlagsLast(banners);
        }

        private static void FlagsLast<T>(List<T> list) where T : CosmeticItem
        {
            var flags = list.FindAll(i => i.id.Contains("_flag_"));
            if (flags.Count == 0) return;
            list.RemoveAll(i => i.id.Contains("_flag_"));
            list.AddRange(flags);
        }

        public CosmeticItem Find(CosmeticCategory category, string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var item in Items(category)) if (item.id == id) return item;
            return null;
        }

        public IReadOnlyList<CosmeticItem> Items(CosmeticCategory category)
        {
            switch (category)
            {
                case CosmeticCategory.Table: return tables;
                case CosmeticCategory.Deck: return decks;
                case CosmeticCategory.CardBack: return backs;
                case CosmeticCategory.Banner: return banners;
                case CosmeticCategory.NameStyle: return nameStyles;
                case CosmeticCategory.Font: return fonts;
                case CosmeticCategory.Celebration: return celebrations;
                case CosmeticCategory.Frame: return AvatarFrames.Items; // made in code (Cosmetics/AvatarFrames.cs)
                default: return effects;
            }
        }
    }
}
