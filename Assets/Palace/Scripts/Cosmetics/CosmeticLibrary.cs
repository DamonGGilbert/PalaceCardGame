using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    public enum CosmeticCategory { Table, Deck, CardBack, Banner, NameStyle, Effects, Font, Celebration, Frame }

    // Burn effects. Add new ones at the end (online play sends the item id, saves keep ids).
    public enum FxStyle
    {
        Classic, Water, Neon, Frost /* retired */, GoldRush, Galaxy, Toxic /* retired */, Confetti, Lightning, Shadow, Rift, Eyes, Snow, Bats,
        // The Strike range (StrikeCollections)
        Overload, Inferno, CarbonStrike, Frostbite, Biohazard, Thunderstrike, Kaboom, Sanctuary, ShadowVeil, Gale,
        TidalWave, Stampede, Crescendo, RedStrike, BlueStrike, Quickdraw,
        Shredder, Bonk, Frog, Abduction,
        NightDrive, Glitch, Katana, // Sunset Drive, Vapour Dream, Crimson Clan
        VanishingAct, CogCrusher, Downpour, VeinSurge, WhiteStrike, KrakenGrip, // Grand Illusion, Clockwork, Downpour, Azure Veins, Matchday White, Kraken
        Gobstopper, SealedTomb, DragonBite, Spaghettified, // Sugar Rush, Pharaoh's Gold, Emerald Dragon, Event Horizon
        PaperCranes, AllAboard, // Origami Garden, Ghost Train
        Illusion, // Shattered Illusion, to go with the Hall of Illusions
        Ascension, // the level 80 reward (LevelRewards)
        BootStomp, DrumSolo, FullBloom, MermaidSword, FlamingPan, // Country Barn, Power Trio, Cottage Garden, Warsaw Folk, Head Chef
        TonWeight, Knockout, CleanSweep, BurntToast // the silly ones (TableFxSlapstick)
    }

    // What plays when a player wins the round.
    public enum CelebrationStyle
    {
        Confetti, Fireworks, CoinShower, Starburst, Bubbles,
        // The Strike range (StrikeCollections)
        NeonSurge, Firestorm, CheckeredFlag, Blizzard, ToxicBloom, Thunderclap, PaintBomb, HealingBloom, SmokeBomb, GaleForce,
        PearlTide, Hoedown, Melody, RedGoal, BlueGoal, AllSeeing,
        SunsetRush, VaporDream, OniRising,
        GrandFinale, FullSteam, Cloudburst, AzureAwakening, WhiteGoal, FromTheDeep,
        SweetVictory, PharaohRise, DragonRoar, Supernova, ThousandCranes, MidnightArrival,
        TakeFlight, // the level 90 reward (LevelRewards)
        BarnDance, StandingOvation, GardenParty, FolkFestival, ChefsSpecial
    }

    [Serializable]
    public class CosmeticItem
    {
        public string id;
        public string displayName;
        public int price;            // in coins; 0 = free / owned from the start
        public Sprite preview;       // shown on the Customise screen
        public bool storeOnly;       // can't be bought with coins: the level rewards (LevelRewards)
        public bool premium;         // animated items and the sets they belong to: shown with a gold star
        [NonSerialized] public string collection; // the family it belongs to, shown under its name (null: none)
        [NonSerialized] public string about;      // a line about it, shown with the big picture
    }

    // An item with a picture of its own in Resources, loaded the first time it's shown.
    public abstract class PictureSkin : CosmeticItem
    {
        private Sprite picture;

        protected abstract string Folder { get; }
        protected virtual float Shape => 1f; // width over height as it's shown; the files are stretched to a size phones can squeeze
        public string Path => Folder + "/" + id;
        public Sprite Picture => picture != null ? picture : picture = Resources.Load<Sprite>(Path);
        public void Release() => picture = null;

        // Starts reading the picture in, so it's there by the time it's scrolled to.
        public void LoadAhead()
        {
            if (picture != null) return;
            Resources.LoadAsync<Sprite>(Path);
            if (LivingLooks.Of(this) != null) Resources.LoadAsync<Texture2D>(Path + "_map");
        }

        // Puts the picture up, moving if this is one that moves.
        public void ShowOn(Image image)
        {
            image.sprite = Picture;
            LivingPicture.Show(image, Path, LivingLooks.Of(this), Shape);
        }
    }

    [Serializable] public class TableSkin : CosmeticItem
    {
        public string tablePath;     // Resources path, e.g. "Tables/flag_table_poland"
        public bool animatedWater;   // shimmering caustics over the felt
        [NonSerialized] public TableWorld world; // no table at all: a world to play in (Worlds; listed in code, never saved in the library)

        // Tables are big (2048 x 1024), so only the one in use stays in memory.
        [NonSerialized] private Sprite loaded;

        public Sprite Load()
        {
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

    public class BackSkin : PictureSkin
    {
        protected override string Folder => "Backs";
        protected override float Shape => CardView.Width / CardView.Height;
    }

    public class BannerSkin : PictureSkin
    {
        protected override string Folder => "Banners";
        protected override float Shape => 4f;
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

    // A font for your name on your seat (shown to everyone at the table, online too).
    [Serializable] public class FontSkin : CosmeticItem
    {
        public TMP_FontAsset font;
        public float sizeScale = 1f;   // some display fonts run large or small
    }

    [Serializable] public class CelebrationSkin : CosmeticItem
    {
        public CelebrationStyle style;
    }

    // Every cosmetic in the game. The asset holds the tables, decks, lettering and fonts; the rest are listed in code and added when it's loaded.
    [CreateAssetMenu(menuName = "Palace/Cosmetic Library", fileName = "CosmeticLibrary")]
    public class CosmeticLibrary : ScriptableObject
    {
        public List<TableSkin> tables = new List<TableSkin>();
        public List<DeckSkin> decks = new List<DeckSkin>();
        [NonSerialized] public List<BackSkin> backs = new List<BackSkin>();       // these two are listed in CardDesigns
        [NonSerialized] public List<BannerSkin> banners = new List<BannerSkin>();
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

        // Effects and wins are drawn in code, so they're listed here.
        private static readonly (string id, string name, int price, FxStyle style)[] CodeEffects =
        {
            ("fx_neon", "Neon", 400, FxStyle.Neon),
            ("fx_shredder", "Shredder", 400, FxStyle.Shredder),
            ("fx_bonk", "Big Bonk", 450, FxStyle.Bonk),
            ("fx_gold", "Gold Rush", 600, FxStyle.GoldRush),
            ("fx_galaxy", "Galaxy", 600, FxStyle.Galaxy),
            ("fx_confetti", "Party", 500, FxStyle.Confetti),
            ("fx_lightning", "Lightning", 700, FxStyle.Lightning),
            ("fx_shadow", "Shadow", 700, FxStyle.Shadow),
            ("fx_violet_rift", "Violet Rift", 800, FxStyle.Rift),
            ("fx_all_seeing", "All-Seeing", 800, FxStyle.Eyes),
            ("fx_frog", "Hungry Frog", 800, FxStyle.Frog),
            ("fx_ton", "One Ton", 1000, FxStyle.TonWeight),
            ("fx_knockout", "Knockout", 900, FxStyle.Knockout),
            ("fx_sweep", "Clean Sweep", 800, FxStyle.CleanSweep),
            ("fx_toast", "Burnt Toast", 700, FxStyle.BurntToast),
            ("fx_quickdraw", "Quickdraw", 1200, FxStyle.Quickdraw),
            ("fx_abduction", "Alien Abduction", 1200, FxStyle.Abduction),
            ("fx_illusion", "Shattered Illusion", 2000, FxStyle.Illusion),
            // Seasonal event rewards (earned during the event, never sold)
            ("fx_event_winter", "Snowstorm", 1, FxStyle.Snow),
            ("fx_event_halloween", "Bat Swarm", 1, FxStyle.Bats)
        };

        // The line under a burn's name in its big preview.
        private static string AboutBurn(FxStyle style)
        {
            switch (style)
            {
                case FxStyle.TonWeight: return "Look out below! Nobody gets away for long.";
                case FxStyle.Knockout: return "Go on, have a look in the box. What's the worst that could happen?";
                case FxStyle.CleanSweep: return "Every last card, straight up the nozzle.";
                case FxStyle.BurntToast: return "Who had it on the highest number?";
                default: return null;
            }
        }

        // Retired items and what their owners get instead. Saves keep the old ids, so never remove a line.
        public static readonly Dictionary<string, string> Retired = new Dictionary<string, string>
        {
            { "fx_frost", "fx_shredder" },
            { "fx_toxic", "fx_bonk" }
        };

        private static readonly (string id, string name, int price, CelebrationStyle style)[] CodeCelebrations =
        {
            ("win_confetti", "Confetti", 0, CelebrationStyle.Confetti),
            ("win_fireworks", "Fireworks", 500, CelebrationStyle.Fireworks),
            ("win_coins", "Coin Shower", 500, CelebrationStyle.CoinShower),
            ("win_starburst", "Starburst", 400, CelebrationStyle.Starburst),
            ("win_bubbles", "Bubbles", 350, CelebrationStyle.Bubbles),
            ("win_all_seeing", "All-Seeing", 800, CelebrationStyle.AllSeeing)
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
            // Free name colours, each with a dark edge.
            int at = Mathf.Min(1, nameStyles.Count); // straight after "Plain"
            foreach (var (id, label, face) in FreeNameColours)
                if (!nameStyles.Exists(n => n.id == id))
                    nameStyles.Insert(at++, new NameStyle { id = id, displayName = label, price = 0, face = face, outline = new Color(0.05f, 0.03f, 0.02f, 1f), outlineWidth = 0.24f });
            if (!fonts.Exists(f => f.id == "font_default")) // the game's own font, free
                fonts.Insert(0, new FontSkin { id = "font_default", displayName = "Classic", price = 0, font = null });
            // The old Supporter Pack lettering is an ordinary coin item now, even in an older library.
            foreach (var item in nameStyles)
                if (item.id == "name_royal" && item.storeOnly) { item.storeOnly = false; item.price = 600; item.displayName = "Royal"; }
            foreach (var item in fonts)
                if (item.displayName == "Black Ops") item.displayName = "Commando"; // our own name for this font

            foreach (var (id, name, price, style) in CodeEffects)
                if (!effects.Exists(e => e.id == id))
                    effects.Add(new EffectSkin { id = id, displayName = name, price = price, style = style, about = AboutBurn(style), premium = style == FxStyle.Quickdraw || style == FxStyle.Abduction || style == FxStyle.Illusion });
            foreach (var (id, name, price, style) in CodeCelebrations)
                if (!celebrations.Exists(c => c.id == id))
                    celebrations.Add(new CelebrationSkin { id = id, displayName = name, price = price, style = style, premium = style == CelebrationStyle.AllSeeing });

            // The Strike range: a name style, burn and win for each collection.
            foreach (var set in StrikeCollections.All)
            {
                if (!nameStyles.Exists(n => n.id == set.NameId))
                    nameStyles.Add(new NameStyle
                    {
                        id = set.NameId, displayName = set.name, price = set.Price(StrikeCollections.NamePrice), premium = true,
                        face = set.nameFace, outline = set.nameOutline, outlineWidth = set.nameOutlineWidth
                    });
                if (!effects.Exists(e => e.id == set.BurnId))
                    effects.Add(new EffectSkin { id = set.BurnId, displayName = set.burnName, price = set.Price(StrikeCollections.BurnPrice), style = set.burn, premium = true });
                if (!celebrations.Exists(c => c.id == set.WinId))
                    celebrations.Add(new CelebrationSkin { id = set.WinId, displayName = set.winName, price = set.Price(StrikeCollections.WinPrice), style = set.win, premium = true });
            }

            Worlds.AddTo(tables); // the no-table worlds
            LevelRewards.AddTo(this);

            backs = CardDesigns.Backs();
            banners = CardDesigns.Banners();

            // Everything in a set says which one it's from.
            foreach (CosmeticCategory c in Enum.GetValues(typeof(CosmeticCategory)))
                foreach (var item in Items(c))
                    if (item.collection == null) item.collection = StrikeCollections.Of(item.id)?.name;

            ShopPrices.Apply(this);
            FlagsLast(tables); // a long run of them, so the other designs come first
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
