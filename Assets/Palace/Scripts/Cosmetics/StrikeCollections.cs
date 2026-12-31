using System;
using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    // The Strike range: themed sets, a piece in every section of the shop.
    public static class StrikeCollections
    {
        // These only set the order things are listed in; the real prices are in ShopPrices.
        public const int NamePrice = 500, DeckPrice = 700, BannerPrice = 1000, FramePrice = 1100, BackPrice = 1200,
                         TablePrice = 1500, WinPrice = 1800, BurnPrice = 2000;

        public sealed class Set
        {
            public string key, name;
            public string line, backName, bannerName;    // a line about the set, and what its card back and banner are called
            public int paper, shade, edge, ink;          // the card face (paper colours and border ink)
            public Color red, black;                     // the suit inks on that paper
            public Color nameFace, nameOutline;
            public float nameOutlineWidth;
            public FrameAnimation frameAnim;
            public bool grandFrame;
            public FxStyle burn;
            public string burnName;
            public CelebrationStyle win;
            public string winName;
            public int about; // 10 = every item costs about 10,000 coins (9,000 to 11,000), 12 = about 12,000 (11,000 to 13,000), 14 = about 14,000 (13,000 to 15,000); 0 = the usual 5,000 to 20,000

            // Tables don't move, so they cost 4,000 coins less than the rest of their set and have no gold star.
            public int TableCost => Price(TablePrice) - 400;

            public int Price(int usual) => about > 0 ? Mathf.Clamp(usual, about * 100 - 100, about * 100 + 100) : usual;

            public bool cheap; // a budget set: its pictures don't move, and the whole set costs 17,000 coins (CheapPrices)

            public string BackId => "cb_strike_" + key;
            public string BannerId => "cbn_strike_" + key;
            public string TableId => "table_strike_" + key;
            public string DeckId => "deck_strike_" + key;
            public string NameId => "name_strike_" + key;
            public string FrameId => "frame_strike_" + key;
            public string BurnId => "fx_strike_" + key;
            public string WinId => "win_strike_" + key;
        }

        // What each piece of a budget set costs, before Cosmetics.PriceMultiplier (x10). They add up to 1,700.
        public static Dictionary<string, int> CheapPrices()
        {
            var prices = new Dictionary<string, int>();
            foreach (var set in All)
                if (set.cheap)
                    foreach (var (id, price) in new[] { (set.BurnId, 400), (set.TableId, 300), (set.WinId, 250), (set.BackId, 200), (set.BannerId, 150), (set.FrameId, 150), (set.DeckId, 150), (set.NameId, 100) })
                        prices[id] = price;
            return prices;
        }

        private static List<Set> all;
        public static List<Set> All => all ?? (all = Build());

        // The set an item belongs to, or null.
        public static Set Of(string id)
        {
            const string mark = "_strike_";
            int at = id.IndexOf(mark, StringComparison.Ordinal);
            return at < 0 ? null : All.Find(s => s.key == id.Substring(at + mark.Length));
        }

        public static Color C(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);

        private static List<Set> Build() => new List<Set>
        {
            new Set
            {
                key = "circuit", name = "Neon Circuit",
                line = "A city of chips by night, its streets running with light.",
                backName = "Chip City", bannerName = "Chip City by Night",
                paper = 0x0A0F16, shade = 0x05080C, edge = 0x19E6FF, ink = 0x19E6FF,
                red = new Color(1f, 0.45f, 0.65f), black = new Color(0.6f, 0.95f, 1f),
                nameFace = C(0x5FF2FF), nameOutline = C(0x04303A), nameOutlineWidth = 0.28f,
                frameAnim = FrameAnimation.Pulse,
                burn = FxStyle.Overload, burnName = "Overload", win = CelebrationStyle.NeonSurge, winName = "Neon Surge"
            },
            new Set
            {
                key = "inferno", name = "Inferno",
                line = "Living fire on chains, over cracked lava.",
                backName = "The Brazier", bannerName = "Three Braziers",
                paper = 0x1A0A06, shade = 0x100503, edge = 0xFF6A1A, ink = 0xFFB24A,
                red = new Color(1f, 0.55f, 0.32f), black = new Color(1f, 0.88f, 0.66f),
                nameFace = C(0xFFB03A), nameOutline = C(0x3A0A02), nameOutlineWidth = 0.3f,
                frameAnim = FrameAnimation.Flicker,
                burn = FxStyle.Inferno, burnName = "Inferno", win = CelebrationStyle.Firestorm, winName = "Firestorm"
            },
            new Set
            {
                key = "carbon", name = "Carbon Strike",
                line = "Woven carbon, racing stripes and wheels that really spin.",
                backName = "Spun Alloy", bannerName = "Front Axle",
                paper = 0x1A1B20, shade = 0x101114, edge = 0xE0202E, ink = 0xE0202E,
                red = new Color(1f, 0.38f, 0.4f), black = new Color(0.92f, 0.93f, 0.96f),
                nameFace = Color.white, nameOutline = C(0xC0101C), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Shimmer,
                burn = FxStyle.CarbonStrike, burnName = "Carbon Strike", win = CelebrationStyle.CheckeredFlag, winName = "Chequered Flag"
            },
            new Set
            {
                key = "frost", name = "Frostbite",
                line = "Great shards of ice breaking up through the snow.",
                backName = "Icebreaker", bannerName = "The Ice Cave",
                paper = 0xEAF5FB, shade = 0xC8DCE8, edge = 0x5A8AB0, ink = 0x2A5A80,
                red = new Color(0.70f, 0.06f, 0.18f), black = new Color(0.06f, 0.14f, 0.26f),
                nameFace = C(0xDDF6FF), nameOutline = C(0x1A4A6A), nameOutlineWidth = 0.3f,
                frameAnim = FrameAnimation.Sparkle,
                burn = FxStyle.Frostbite, burnName = "Frostbite", win = CelebrationStyle.Blizzard, winName = "Blizzard"
            },
            new Set
            {
                key = "biohazard", name = "Biohazard",
                line = "Something green, bubbling behind bolted glass.",
                backName = "Specimen Tank", bannerName = "Do Not Tap the Glass",
                paper = 0x10140C, shade = 0x080A06, edge = 0x7CFF3A, ink = 0xB8FF5A,
                red = new Color(1f, 0.82f, 0.3f), black = new Color(0.62f, 1f, 0.42f),
                nameFace = C(0x9CFF4A), nameOutline = C(0x1A3A06), nameOutlineWidth = 0.3f,
                frameAnim = FrameAnimation.Pulse,
                burn = FxStyle.Biohazard, burnName = "Biohazard", win = CelebrationStyle.ToxicBloom, winName = "Toxic Bloom"
            },
            new Set
            {
                key = "thunder", name = "Thunderstrike",
                line = "Gold bolts out of a black sky.",
                backName = "Gold Bolt", bannerName = "Storm Front",
                paper = 0x0C1330, shade = 0x070B1E, edge = 0x3AB8FF, ink = 0x8AD8FF,
                red = new Color(1f, 0.52f, 0.58f), black = new Color(0.76f, 0.9f, 1f),
                nameFace = C(0x8AD8FF), nameOutline = C(0x0A1A50), nameOutlineWidth = 0.3f,
                frameAnim = FrameAnimation.Flicker,
                burn = FxStyle.Thunderstrike, burnName = "Thunderstrike", win = CelebrationStyle.Thunderclap, winName = "Thunderclap"
            },
            new Set
            {
                key = "blast", name = "Blast Crew",
                line = "A round black bomb, a fizzing fuse and one almighty bang.",
                backName = "Lit Fuse", bannerName = "Handle With Care",
                paper = 0xD2A672, shade = 0xB8895A, edge = 0x5A3A1E, ink = 0x3A2410,
                red = new Color(0.48f, 0.07f, 0f), black = new Color(0.1f, 0.06f, 0.02f),
                nameFace = C(0xFFC72A), nameOutline = C(0x3A2210), nameOutlineWidth = 0.36f,
                frameAnim = FrameAnimation.Spin,
                burn = FxStyle.Kaboom, burnName = "Kaboom", win = CelebrationStyle.PaintBomb, winName = "Paint Bomb"
            },
            new Set
            {
                key = "sanctuary", name = "Sanctuary",
                line = "The heart of the old wood, with the sun coming through.",
                backName = "The Old Oak", bannerName = "Lantern Wood",
                paper = 0xF2FBF5, shade = 0xD6EEDD, edge = 0x3FA870, ink = 0x1E7A4A,
                red = new Color(0.7f, 0.1f, 0.2f), black = new Color(0.05f, 0.24f, 0.14f),
                nameFace = C(0xB8FFD8), nameOutline = C(0x0A4A2A), nameOutlineWidth = 0.3f,
                frameAnim = FrameAnimation.Sparkle,
                burn = FxStyle.Sanctuary, burnName = "Sanctuary", win = CelebrationStyle.HealingBloom, winName = "Healing Bloom"
            },
            new Set
            {
                key = "veil", name = "Shadow Veil",
                line = "A silver moon through violet mist, over beds of amethyst.",
                backName = "Behind the Mist", bannerName = "Phases of the Moon",
                paper = 0x15141E, shade = 0x0C0B12, edge = 0x6A62B0, ink = 0xB8B4E8,
                red = new Color(1f, 0.52f, 0.64f), black = new Color(0.85f, 0.85f, 0.96f),
                nameFace = C(0xC8C4F0), nameOutline = C(0x0A0814), nameOutlineWidth = 0.3f,
                frameAnim = FrameAnimation.Pulse,
                burn = FxStyle.ShadowVeil, burnName = "Shadow Veil", win = CelebrationStyle.SmokeBomb, winName = "Smoke Bomb"
            },
            new Set
            {
                key = "ronin", name = "Sky Ronin",
                line = "A sword, a red sun and a gate above the clouds.",
                backName = "Gate Above the Clouds", bannerName = "The Drawn Blade",
                paper = 0xF4FBFC, shade = 0xD8EEF2, edge = 0x2AA8A0, ink = 0x16706A,
                red = new Color(0.72f, 0.08f, 0.2f), black = new Color(0.04f, 0.2f, 0.24f),
                nameFace = Color.white, nameOutline = C(0x0E6A66), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Spin,
                burn = FxStyle.Gale, burnName = "Gale", win = CelebrationStyle.GaleForce, winName = "Gale Force"
            },
            new Set
            {
                // A mermaid with sword and shield rising from the waves (in the spirit of Warsaw's mermaid, the Syrenka).
                key = "syrenka", name = "Syrenka",
                line = "A mermaid's tail among pearls and shells.",
                backName = "Tail & Pearls", bannerName = "Tail of the Sea",
                paper = 0xF3F7F6, shade = 0xD3E6E5, edge = 0xC9A24A, ink = 0x0E5A64,
                red = new Color(0.76f, 0.08f, 0.15f), black = new Color(0.03f, 0.18f, 0.25f),
                nameFace = C(0xF6D36A), nameOutline = C(0x0A3A4A), nameOutlineWidth = 0.3f,
                frameAnim = FrameAnimation.Spin,
                burn = FxStyle.TidalWave, burnName = "Tidal Wave", win = CelebrationStyle.PearlTide, winName = "Pearl Tide"
            },
            new Set
            {
                // A cowboy spinning a lasso at sunset, with a tooled-leather banner and a wanted-poster card face.
                key = "frontier", name = "Wild West",
                line = "Tooled saddle leather and a sheriff's star.",
                backName = "Sheriff's Saddle", bannerName = "Sheriff's Buckle",
                paper = 0xF0DDB2, shade = 0xD8BC84, edge = 0x8A5424, ink = 0x6E3C18,
                red = new Color(0.62f, 0.09f, 0.05f), black = new Color(0.17f, 0.10f, 0.05f),
                nameFace = C(0xFFCF70), nameOutline = C(0x4A230C), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Spin,
                burn = FxStyle.Stampede, burnName = "Stampede", win = CelebrationStyle.Hoedown, winName = "Hoedown"
            },
            new Set
            {
                // A treble clef on stage over a dancing equaliser, with a piano-key banner and a sheet-music card face.
                key = "encore", name = "Encore",
                line = "The last record of the night, and the piano it was played on.",
                backName = "Long Player", bannerName = "Eighty-Eight Keys",
                paper = 0xF8F1E2, shade = 0xE4D7C2, edge = 0x6A2A8A, ink = 0x3E1C70,
                red = new Color(0.78f, 0.05f, 0.34f), black = new Color(0.13f, 0.08f, 0.32f),
                nameFace = C(0xFFB0E0), nameOutline = C(0x3A0E5A), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Spin, grandFrame = true,
                burn = FxStyle.Crescendo, burnName = "Crescendo", win = CelebrationStyle.Melody, winName = "Victory Melody"
            },
            new Set
            {
                // Matchday: a floodlit football, a pitch table, a knitted scarf banner and frame. The red team...
                key = "matchred", name = "Matchday Red",
                line = "The ball hits the back of the net.",
                backName = "Back of the Net", bannerName = "Red Scarf",
                paper = 0xFBF6F0, shade = 0xEBDCD6, edge = 0xC41A28, ink = 0x8E0F1B,
                red = new Color(0.80f, 0.06f, 0.11f), black = new Color(0.16f, 0.05f, 0.07f),
                nameFace = C(0xFFE9E6), nameOutline = C(0x8E0F1B), nameOutlineWidth = 0.34f,
                frameAnim = FrameAnimation.Spin, grandFrame = true,
                burn = FxStyle.RedStrike, burnName = "Top Corner", win = CelebrationStyle.RedGoal, winName = "Red Roar"
            },
            new Set
            {
                // ...and the blue team.
                key = "matchblue", name = "Matchday Blue",
                line = "The shirt on its peg before kick-off.",
                backName = "Shirt on the Peg", bannerName = "Blue Scarf",
                paper = 0xF4F8FD, shade = 0xD8E3F2, edge = 0x1B57CE, ink = 0x0F3A94,
                red = new Color(0.78f, 0.07f, 0.16f), black = new Color(0.04f, 0.12f, 0.33f),
                nameFace = C(0xE6F0FF), nameOutline = C(0x0F3A94), nameOutlineWidth = 0.34f,
                frameAnim = FrameAnimation.Spin, grandFrame = true,
                burn = FxStyle.BlueStrike, burnName = "Screamer", win = CelebrationStyle.BlueGoal, winName = "Blue Roar"
            },
            new Set
            {
                // ...and the white team, with black and gold.
                key = "matchwhite", name = "Matchday White",
                line = "The cup, dressed in ribbons.",
                backName = "The Cup", bannerName = "White Scarf",
                paper = 0xFDFDFB, shade = 0xE3E6EC, edge = 0x1E2330, ink = 0x1E2330,
                red = new Color(0.80f, 0.07f, 0.13f), black = new Color(0.07f, 0.08f, 0.12f),
                nameFace = Color.white, nameOutline = C(0x1E2330), nameOutlineWidth = 0.34f,
                frameAnim = FrameAnimation.Spin, grandFrame = true,
                burn = FxStyle.WhiteStrike, burnName = "Worldie", win = CelebrationStyle.WhiteGoal, winName = "White Roar"
            },
            new Set
            {
                // Synthwave: a striped sun behind neon wire mountains and a grid road rushing towards you.
                key = "sunset", name = "Sunset Drive",
                line = "One last run down the coast with the top down.",
                backName = "Top Down", bannerName = "Chasing the Sunset",
                paper = 0x150A2A, shade = 0x0C0618, edge = 0xFF2E9A, ink = 0x29F3FF,
                red = new Color(1f, 0.35f, 0.7f), black = new Color(0.45f, 0.95f, 1f),
                nameFace = C(0xFF6EC8), nameOutline = C(0x1A0630), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Pulse,
                burn = FxStyle.NightDrive, burnName = "Night Drive", win = CelebrationStyle.SunsetRush, winName = "Horizon Rush"
            },
            new Set
            {
                // Vaporwave: a pastel sunset, a neon triangle, palm trees, a checked floor and a glitch rolling through.
                key = "vapor", name = "Vapour Dream",
                line = "Chrome, marble and pink clouds from a dream of 1986.",
                backName = "Marble Dream", bannerName = "Chrome Plaza",
                paper = 0xFFF2FA, shade = 0xF2D8EE, edge = 0xB967FF, ink = 0x7A3AD0,
                red = new Color(0.95f, 0.22f, 0.6f), black = new Color(0.22f, 0.12f, 0.48f),
                nameFace = C(0x8FF8FF), nameOutline = C(0x5A1E8A), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Shimmer,
                burn = FxStyle.Glitch, burnName = "Glitch Out", win = CelebrationStyle.VaporDream, winName = "Dreamwave"
            },
            new Set
            {
                // A dark underworld look: koi circling under a blood-red moon, gold waves, red lanterns and an oni mask.
                key = "clan", name = "Crimson Clan",
                line = "Red lacquer and gold waves, with two koi circling.",
                backName = "Circling Koi", bannerName = "Peonies & Koi",
                paper = 0x15111A, shade = 0x0B080E, edge = 0xE2B04A, ink = 0xE2B04A,
                red = new Color(1f, 0.32f, 0.38f), black = new Color(0.94f, 0.9f, 0.82f),
                nameFace = C(0xF2C76A), nameOutline = C(0x3A0610), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Spin,
                burn = FxStyle.Katana, burnName = "Katana", win = CelebrationStyle.OniRising, winName = "Oni Rising"
            },
            new Set
            {
                // A magician's stage: velvet curtains, a spotlight, trick cards and a rabbit popping out of a top hat.
                key = "magic", name = "Grand Illusion", about = 10,
                line = "The curtain goes up, and out come the cards. And the rabbit.",
                backName = "Rabbit in the Hat", bannerName = "Nothing Up My Sleeve",
                paper = 0xFFF9EC, shade = 0xEDE0F2, edge = 0x7A2AC8, ink = 0x5A1A9A,
                red = new Color(0.80f, 0.06f, 0.28f), black = new Color(0.17f, 0.06f, 0.32f),
                nameFace = C(0xFFE08A), nameOutline = C(0x3A0E66), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Sparkle,
                burn = FxStyle.VanishingAct, burnName = "Vanishing Act", win = CelebrationStyle.GrandFinale, winName = "Grand Finale"
            },
            new Set
            {
                // A machine of brass, copper and steel cogs, all turning together over riveted iron.
                key = "cog", name = "Clockwork", about = 10,
                line = "Wheels, gauges and copper pipe behind a watchmaker's glass.",
                backName = "Watchmaker's Glass", bannerName = "Meshing Gears",
                paper = 0xEFE2C8, shade = 0xD3BE96, edge = 0x8A5A22, ink = 0x5A3A16,
                red = new Color(0.66f, 0.15f, 0.05f), black = new Color(0.16f, 0.12f, 0.09f),
                nameFace = C(0xF0C268), nameOutline = C(0x3A2210), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Spin, grandFrame = true,
                burn = FxStyle.CogCrusher, burnName = "Cog Crusher", win = CelebrationStyle.FullSteam, winName = "Full Steam"
            },
            new Set
            {
                // Heavy rain in the dark, bouncing off a yellow umbrella and ringing in the puddles.
                key = "rain", name = "Downpour", about = 10,
                line = "Bright umbrellas from above, on wet cobbles.",
                backName = "Umbrella Season", bannerName = "Brolly Weather",
                paper = 0x101C2E, shade = 0x0A1220, edge = 0x7CC4F0, ink = 0xA8DCFF,
                red = new Color(1f, 0.72f, 0.22f), black = new Color(0.78f, 0.93f, 1f),
                nameFace = C(0xCDEBFF), nameOutline = C(0x123456), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Spin,
                burn = FxStyle.Downpour, burnName = "Downpour", win = CelebrationStyle.Cloudburst, winName = "Cloudburst"
            },
            new Set
            {
                // Glowing blue veins forking out of a beating core.
                key = "vein", name = "Azure Veins", about = 10,
                line = "A geode split open, its blue light running out through the rock.",
                backName = "Split Geode", bannerName = "The Blue Seam",
                paper = 0x070D1E, shade = 0x040814, edge = 0x3A9AFF, ink = 0x7CCBFF,
                red = new Color(1f, 0.45f, 0.6f), black = new Color(0.62f, 0.9f, 1f),
                nameFace = C(0x8ADCFF), nameOutline = C(0x06205A), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Pulse,
                burn = FxStyle.VeinSurge, burnName = "Vein Surge", win = CelebrationStyle.AzureAwakening, winName = "Azure Awakening"
            },
            new Set
            {
                // The sea monster of old sailors' tales: coral-red arms curling through deep green water.
                key = "kraken", name = "Kraken", about = 10,
                line = "An old sea chart, and the part of it nobody comes back from.",
                backName = "Here Be Monsters", bannerName = "The Last Galleon",
                paper = 0x0A2A33, shade = 0x051A21, edge = 0xE8644A, ink = 0xFFB59A,
                red = new Color(1f, 0.5f, 0.38f), black = new Color(0.62f, 0.95f, 0.9f),
                nameFace = C(0xFF9A7A), nameOutline = C(0x05303A), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Spin, grandFrame = true,
                burn = FxStyle.KrakenGrip, burnName = "Kraken's Grip", win = CelebrationStyle.FromTheDeep, winName = "From the Deep"
            },
            new Set
            {
                // A sweet shop: spiral lollipops, wrapped sweets and a giant gobstopper.
                key = "candy", name = "Sugar Rush", about = 10,
                line = "The biggest lolly in the shop, and everything else in the jar.",
                backName = "The Big Lolly", bannerName = "Sweetshop Window",
                paper = 0xFFF7FB, shade = 0xFFDCEB, edge = 0xFF5AA0, ink = 0xE0307E,
                red = new Color(0.93f, 0.13f, 0.42f), black = new Color(0.05f, 0.46f, 0.44f),
                nameFace = C(0xFF7AB8), nameOutline = C(0x7A1050), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Spin,
                burn = FxStyle.Gobstopper, burnName = "Gobstopper", win = CelebrationStyle.SweetVictory, winName = "Sweet Victory"
            },
            new Set
            {
                // Pyramids under a golden sun, winged scarabs and carved sandstone.
                key = "pharaoh", name = "Pharaoh's Gold", about = 10,
                line = "A winged scarab holding up the sun, over the pyramids.",
                backName = "Winged Scarab", bannerName = "Night at the Pyramids",
                paper = 0xF7E6BE, shade = 0xE2C587, edge = 0x1D49B8, ink = 0x173A94,
                red = new Color(0.72f, 0.16f, 0.10f), black = new Color(0.07f, 0.14f, 0.38f),
                nameFace = C(0xFFD35A), nameOutline = C(0x12256E), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Sparkle,
                burn = FxStyle.SealedTomb, burnName = "Sealed Tomb", win = CelebrationStyle.PharaohRise, winName = "Rise of the Pharaoh"
            },
            new Set
            {
                // Glittering green scales, a great golden eye and cards bitten into gems.
                key = "dragon", name = "Emerald Dragon", about = 12,
                line = "The dragon keeps its emerald.",
                backName = "Keeper of the Stone", bannerName = "Chasing the Emerald",
                paper = 0x07281E, shade = 0x03170F, edge = 0xE0B040, ink = 0xF0C85A,
                red = new Color(1f, 0.62f, 0.25f), black = new Color(0.62f, 1f, 0.74f),
                nameFace = C(0x7CFFB0), nameOutline = C(0x04402A), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Shimmer, grandFrame = true,
                burn = FxStyle.DragonBite, burnName = "Dragon's Bite", win = CelebrationStyle.DragonRoar, winName = "Dragon's Roar"
            },
            new Set
            {
                // A black hole ringed with burning gas, dragging the stars in.
                key = "hole", name = "Event Horizon", about = 12,
                line = "Light falling round and round, and never getting out.",
                backName = "The Long Fall", bannerName = "Edge of Everything",
                paper = 0x0D0818, shade = 0x06030C, edge = 0xFFA050, ink = 0xFFC48A,
                red = new Color(1f, 0.42f, 0.55f), black = new Color(1f, 0.84f, 0.58f),
                nameFace = C(0xFFB45A), nameOutline = C(0x4A1060), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Spin, grandFrame = true,
                burn = FxStyle.Spaghettified, burnName = "Spaghettified", win = CelebrationStyle.Supernova, winName = "Supernova"
            },
            new Set
            {
                // A world of cut and folded paper, and cards that turn into cranes and fly off.
                key = "paper", name = "Origami Garden", about = 14,
                line = "Folded cranes over a pleated paper sun.",
                backName = "Pleated Sun", bannerName = "Flight of Cranes",
                paper = 0xFFFAF0, shade = 0xF6E6D4, edge = 0xF0705E, ink = 0x4A2A66,
                red = new Color(0.90f, 0.29f, 0.22f), black = new Color(0.25f, 0.15f, 0.40f),
                nameFace = C(0xFF8A74), nameOutline = C(0x3A1A52), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Shimmer, grandFrame = true,
                burn = FxStyle.PaperCranes, burnName = "Paper Cranes", win = CelebrationStyle.ThousandCranes, winName = "Thousand Cranes"
            },
            new Set
            {
                // A spectral steam train out of a moonlit wood.
                key = "train", name = "Ghost Train", about = 14,
                line = "The last service of the night. It isn't on the timetable.",
                backName = "The Last Service", bannerName = "Over the Viaduct",
                paper = 0x0C1722, shade = 0x060D15, edge = 0x39E6C8, ink = 0xB8FFE8,
                red = new Color(1f, 0.45f, 0.42f), black = new Color(0.55f, 1f, 0.89f),
                nameFace = C(0x7CFFE4), nameOutline = C(0x06323A), nameOutlineWidth = 0.32f,
                frameAnim = FrameAnimation.Spin, grandFrame = true,
                burn = FxStyle.AllAboard, burnName = "All Aboard", win = CelebrationStyle.MidnightArrival, winName = "Midnight Arrival"
            },
            new Set
            {
                // For lovers of country music: a guitar, a hat and stamping boots in a lamplit barn.
                key = "barn", name = "Country Barn", cheap = true,
                line = "Red doors, fresh hay and somebody guarding it.",
                backName = "Red Barn Doors", bannerName = "Sunflower Farm",
                paper = 0xF8E8C8, shade = 0xE6CC9C, edge = 0x8A4420, ink = 0x6A2E14,
                red = new Color(0.74f, 0.16f, 0.10f), black = new Color(0.25f, 0.13f, 0.07f),
                nameFace = C(0xFFCB6E), nameOutline = C(0x4A1C0C), nameOutlineWidth = 0.32f,
                burn = FxStyle.BootStomp, burnName = "Boot Stomp", win = CelebrationStyle.BarnDance, winName = "Barn Dance"
            },
            new Set
            {
                // For lovers of big, clever rock: three players, one enormous drum kit.
                key = "trio", name = "Power Trio", cheap = true,
                line = "Guitar, bass and drums, and an amp turned up to ten.",
                backName = "Turned Up to Ten", bannerName = "Soundcheck",
                paper = 0x14102C, shade = 0x0A0818, edge = 0x7A5CFF, ink = 0x8FE6FF,
                red = new Color(1f, 0.42f, 0.70f), black = new Color(0.60f, 0.92f, 1f),
                nameFace = C(0x8FE6FF), nameOutline = C(0x2A1070), nameOutlineWidth = 0.32f,
                burn = FxStyle.DrumSolo, burnName = "Drum Solo", win = CelebrationStyle.StandingOvation, winName = "Standing Ovation"
            },
            new Set
            {
                // For gardeners: sunflowers, roses and poppies along a picket fence.
                key = "garden", name = "Cottage Garden", cheap = true,
                line = "Roses round the door and the kettle on.",
                backName = "Roses Round the Door", bannerName = "The Thatched Cottage",
                paper = 0xFFFDF2, shade = 0xE4F0D2, edge = 0x5CA848, ink = 0x3A7A34,
                red = new Color(0.86f, 0.18f, 0.40f), black = new Color(0.13f, 0.34f, 0.18f),
                nameFace = C(0xFFB4D0), nameOutline = C(0x1E5A24), nameOutlineWidth = 0.32f,
                burn = FxStyle.FullBloom, burnName = "Full Bloom", win = CelebrationStyle.GardenParty, winName = "Garden Party"
            },
            new Set
            {
                // From Poland: Warsaw's mermaid, cut-paper cockerels and folk embroidery in red and white.
                key = "folk", name = "Warsaw Folk", cheap = true,
                line = "Two cockerels and a garden, all from scissors and paper.",
                backName = "Two Cockerels", bannerName = "Cockerels & Blooms",
                paper = 0xFFFAF2, shade = 0xF6DFD6, edge = 0xC8142E, ink = 0xC8142E,
                red = new Color(0.80f, 0.07f, 0.18f), black = new Color(0.10f, 0.30f, 0.20f),
                nameFace = C(0xFFFFFF), nameOutline = C(0xB00E26), nameOutlineWidth = 0.34f,
                burn = FxStyle.MermaidSword, burnName = "Mermaid's Sword", win = CelebrationStyle.FolkFestival, winName = "Folk Festival"
            },
            new Set
            {
                // For cooks: a pan of breakfast on a checked tablecloth.
                key = "chef", name = "Head Chef", cheap = true,
                line = "Straight out of the oven and on to the board.",
                backName = "Out of the Oven", bannerName = "Lunch Is Served",
                paper = 0xFFFDF8, shade = 0xE8EEEA, edge = 0x2A9488, ink = 0x1E7268,
                red = new Color(0.88f, 0.22f, 0.14f), black = new Color(0.10f, 0.32f, 0.30f),
                nameFace = C(0xFFFDF4), nameOutline = C(0x146258), nameOutlineWidth = 0.34f,
                burn = FxStyle.FlamingPan, burnName = "Flaming Pan", win = CelebrationStyle.ChefsSpecial, winName = "Chef's Special"
            }
        };
    }
}
