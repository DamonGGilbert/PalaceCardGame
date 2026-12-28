using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    // The Strike range: thirty themed collections (tactical, neon, explosive, healing, stealth, the mermaid, the cowboy, music, football, synthwave, the clan...), each with a matching table.
    public static class StrikeCollections
    {
        // Prices before Cosmetics.PriceMultiplier (x10): only for the order things are shown and priced in; the real prices are set in ShopPrices.
        public const int NamePrice = 500, DeckPrice = 700, BannerPrice = 1000, FramePrice = 1100, BackPrice = 1200,
                         TablePrice = 1500, WinPrice = 1800, BurnPrice = 2000;

        public sealed class Set
        {
            public string key, name;
            public ArtStyle back, banner, felt;
            public int paper, shade, edge, ink;          // the card face (paper colours and border ink)
            public Color red, black;                     // the suit inks on that paper
            public Color nameFace, nameOutline;
            public float nameOutlineWidth;
            public FramePattern framePattern;
            public FrameAnimation frameAnim;
            public Color frameA, frameB;
            public FxStyle burn;
            public string burnName;
            public CelebrationStyle win;
            public string winName;
            public int about; // 10 = every item costs about 10,000 coins (9,000 to 11,000), 12 = about 12,000 (11,000 to 13,000), 14 = about 14,000 (13,000 to 15,000); 0 = the usual 5,000 to 20,000

            // Tables don't move, so they cost 4,000 coins less than the rest of their set and have no PREMIUM tag.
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

        public static Color C(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);

        private static ArtStyle S(Motif m, int a, int b, int c, float cell, ArtMotion motion = ArtMotion.None) =>
            new ArtStyle { motif = m, a = C(a), b = C(b), c = C(c), cell = cell, motion = motion };

        private static List<Set> Build() => new List<Set>
        {
            new Set
            {
                key = "circuit", name = "Neon Circuit",
                back = S(Motif.Circuit, 0x070B12, 0x19E6FF, 0xE8FFFF, 30, ArtMotion.Pulse),
                banner = S(Motif.Circuit, 0x070B12, 0x19E6FF, 0xE8FFFF, 26, ArtMotion.Pulse),
                felt = S(Motif.Circuit, 0x0A1620, 0x19B8D8, 0xC8FAFF, 70),
                paper = 0x0A0F16, shade = 0x05080C, edge = 0x19E6FF, ink = 0x19E6FF,
                red = new Color(1f, 0.45f, 0.65f), black = new Color(0.6f, 0.95f, 1f),
                nameFace = C(0x5FF2FF), nameOutline = C(0x04303A), nameOutlineWidth = 0.28f,
                framePattern = FramePattern.Circuit, frameAnim = FrameAnimation.Pulse, frameA = C(0x19E6FF), frameB = C(0x0A4A5A),
                burn = FxStyle.Overload, burnName = "Overload", win = CelebrationStyle.NeonSurge, winName = "Neon Surge"
            },
            new Set
            {
                key = "inferno", name = "Inferno",
                back = S(Motif.Rift, 0x120604, 0xFF5A14, 0xFFE08A, 56, ArtMotion.Pulse),
                banner = S(Motif.Rift, 0x120604, 0xFF5A14, 0xFFE08A, 48, ArtMotion.Pulse),
                felt = S(Motif.Rift, 0x1A0A06, 0xD8480E, 0xFFC86A, 120),
                paper = 0x1A0A06, shade = 0x100503, edge = 0xFF6A1A, ink = 0xFFB24A,
                red = new Color(1f, 0.55f, 0.32f), black = new Color(1f, 0.88f, 0.66f),
                nameFace = C(0xFFB03A), nameOutline = C(0x3A0A02), nameOutlineWidth = 0.3f,
                framePattern = FramePattern.Fire, frameAnim = FrameAnimation.Flicker, frameA = C(0x2A0A04), frameB = C(0xFF7A1A),
                burn = FxStyle.Inferno, burnName = "Inferno", win = CelebrationStyle.Firestorm, winName = "Firestorm"
            },
            new Set
            {
                key = "carbon", name = "Carbon Strike",
                back = S(Motif.Carbon, 0x131418, 0x2C2F36, 0xE0202E, 9, ArtMotion.Shimmer),
                banner = S(Motif.Carbon, 0x131418, 0x2C2F36, 0xE0202E, 8, ArtMotion.Shimmer),
                felt = S(Motif.Carbon, 0x15161A, 0x2A2D33, 0xC81A26, 14),
                paper = 0x1A1B20, shade = 0x101114, edge = 0xE0202E, ink = 0xE0202E,
                red = new Color(1f, 0.38f, 0.4f), black = new Color(0.92f, 0.93f, 0.96f),
                nameFace = Color.white, nameOutline = C(0xC0101C), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Weave, frameAnim = FrameAnimation.Shimmer, frameA = C(0xE0202E), frameB = C(0xC8CCD4),
                burn = FxStyle.CarbonStrike, burnName = "Carbon Strike", win = CelebrationStyle.CheckeredFlag, winName = "Chequered Flag"
            },
            new Set
            {
                key = "frost", name = "Frostbite",
                back = S(Motif.Shards, 0x1C2734, 0x6FB8E8, 0xF0FCFF, 36, ArtMotion.Shimmer),
                banner = S(Motif.Shards, 0x1C2734, 0x6FB8E8, 0xF0FCFF, 30, ArtMotion.Shimmer),
                felt = S(Motif.Shards, 0x1E3040, 0x5A9AC8, 0xDDF4FF, 90),
                paper = 0xEAF5FB, shade = 0xC8DCE8, edge = 0x5A8AB0, ink = 0x2A5A80,
                red = new Color(0.70f, 0.06f, 0.18f), black = new Color(0.06f, 0.14f, 0.26f),
                nameFace = C(0xDDF6FF), nameOutline = C(0x1A4A6A), nameOutlineWidth = 0.3f,
                framePattern = FramePattern.Ice, frameAnim = FrameAnimation.Sparkle, frameA = C(0xE6FBFF), frameB = C(0x5A9AC8),
                burn = FxStyle.Frostbite, burnName = "Frostbite", win = CelebrationStyle.Blizzard, winName = "Blizzard"
            },
            new Set
            {
                key = "biohazard", name = "Biohazard",
                back = S(Motif.Hazard, 0x12160F, 0x7CFF3A, 0xF2E03A, 46, ArtMotion.Pulse),
                banner = S(Motif.Hazard, 0x12160F, 0x7CFF3A, 0xF2E03A, 40, ArtMotion.Pulse),
                felt = S(Motif.Hazard, 0x161C12, 0x5ACC2A, 0xD8C83A, 110),
                paper = 0x10140C, shade = 0x080A06, edge = 0x7CFF3A, ink = 0xB8FF5A,
                red = new Color(1f, 0.82f, 0.3f), black = new Color(0.62f, 1f, 0.42f),
                nameFace = C(0x9CFF4A), nameOutline = C(0x1A3A06), nameOutlineWidth = 0.3f,
                framePattern = FramePattern.Hazard, frameAnim = FrameAnimation.Pulse, frameA = C(0x7CFF3A), frameB = C(0x12160F),
                burn = FxStyle.Biohazard, burnName = "Biohazard", win = CelebrationStyle.ToxicBloom, winName = "Toxic Bloom"
            },
            new Set
            {
                key = "thunder", name = "Thunderstrike",
                back = S(Motif.Bolts, 0x0A1030, 0x3AB8FF, 0xEAF6FF, 44, ArtMotion.Flash),
                banner = S(Motif.Bolts, 0x0A1030, 0x3AB8FF, 0xEAF6FF, 44, ArtMotion.Flash),
                felt = S(Motif.Bolts, 0x0E1640, 0x2A8AD8, 0xD8F0FF, 110),
                paper = 0x0C1330, shade = 0x070B1E, edge = 0x3AB8FF, ink = 0x8AD8FF,
                red = new Color(1f, 0.52f, 0.58f), black = new Color(0.76f, 0.9f, 1f),
                nameFace = C(0x8AD8FF), nameOutline = C(0x0A1A50), nameOutlineWidth = 0.3f,
                framePattern = FramePattern.Bolt, frameAnim = FrameAnimation.Flicker, frameA = C(0x0A1030), frameB = C(0x6AD0FF),
                burn = FxStyle.Thunderstrike, burnName = "Thunderstrike", win = CelebrationStyle.Thunderclap, winName = "Thunderclap"
            },
            new Set
            {
                key = "blast", name = "Blast Crew",
                back = S(Motif.Bombs, 0xE8A820, 0x3A2416, 0xFF6A1A, 92, ArtMotion.Twinkle),
                banner = S(Motif.Splats, 0x4A2E1A, 0xF2B522, 0xFF6A1A, 40, ArtMotion.Fall),
                felt = S(Motif.Splats, 0x5A3A22, 0xE8A820, 0xF0641A, 120),
                paper = 0xD2A672, shade = 0xB8895A, edge = 0x5A3A1E, ink = 0x3A2410,
                red = new Color(0.48f, 0.07f, 0f), black = new Color(0.1f, 0.06f, 0.02f),
                nameFace = C(0xFFC72A), nameOutline = C(0x3A2210), nameOutlineWidth = 0.36f,
                framePattern = FramePattern.Hazard, frameAnim = FrameAnimation.Spin, frameA = C(0xF2B522), frameB = C(0x3A2416),
                burn = FxStyle.Kaboom, burnName = "Kaboom", win = CelebrationStyle.PaintBomb, winName = "Paint Bomb"
            },
            new Set
            {
                key = "sanctuary", name = "Sanctuary",
                back = S(Motif.Leaves, 0x0E3B2C, 0x3FD98A, 0xE8FFF2, 44, ArtMotion.Drift),
                banner = S(Motif.Leaves, 0x0E3B2C, 0x3FD98A, 0xE8FFF2, 40, ArtMotion.Drift),
                felt = S(Motif.Leaves, 0x124A36, 0x36B878, 0xD8FFE8, 110),
                paper = 0xF2FBF5, shade = 0xD6EEDD, edge = 0x3FA870, ink = 0x1E7A4A,
                red = new Color(0.7f, 0.1f, 0.2f), black = new Color(0.05f, 0.24f, 0.14f),
                nameFace = C(0xB8FFD8), nameOutline = C(0x0A4A2A), nameOutlineWidth = 0.3f,
                framePattern = FramePattern.Laurel, frameAnim = FrameAnimation.Sparkle, frameA = C(0xE8FFF2), frameB = C(0x3FD98A),
                burn = FxStyle.Sanctuary, burnName = "Sanctuary", win = CelebrationStyle.HealingBloom, winName = "Healing Bloom"
            },
            new Set
            {
                key = "veil", name = "Shadow Veil",
                back = S(Motif.Smoke, 0x08080E, 0x34306A, 0xC8CCE8, 60, ArtMotion.Swirl),
                banner = S(Motif.Smoke, 0x08080E, 0x34306A, 0xC8CCE8, 50, ArtMotion.Swirl),
                felt = S(Motif.Smoke, 0x0E0E16, 0x2E2A58, 0x9A9AC8, 160),
                paper = 0x15141E, shade = 0x0C0B12, edge = 0x6A62B0, ink = 0xB8B4E8,
                red = new Color(1f, 0.52f, 0.64f), black = new Color(0.85f, 0.85f, 0.96f),
                nameFace = C(0xC8C4F0), nameOutline = C(0x0A0814), nameOutlineWidth = 0.3f,
                framePattern = FramePattern.Smoke, frameAnim = FrameAnimation.Pulse, frameA = C(0x2E2A5A), frameB = C(0xC8CCE8),
                burn = FxStyle.ShadowVeil, burnName = "Shadow Veil", win = CelebrationStyle.SmokeBomb, winName = "Smoke Bomb"
            },
            new Set
            {
                key = "ronin", name = "Sky Ronin",
                back = S(Motif.Wind, 0x0D2A36, 0x4FE0D0, 0xFFFFFF, 34, ArtMotion.Sweep),
                banner = S(Motif.Wind, 0x0D2A36, 0x4FE0D0, 0xFFFFFF, 30, ArtMotion.Sweep),
                felt = S(Motif.Wind, 0x123A48, 0x3AC0B4, 0xE8FFFF, 80),
                paper = 0xF4FBFC, shade = 0xD8EEF2, edge = 0x2AA8A0, ink = 0x16706A,
                red = new Color(0.72f, 0.08f, 0.2f), black = new Color(0.04f, 0.2f, 0.24f),
                nameFace = Color.white, nameOutline = C(0x0E6A66), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Wind, frameAnim = FrameAnimation.Spin, frameA = C(0x4FE0D0), frameB = Color.white,
                burn = FxStyle.Gale, burnName = "Gale", win = CelebrationStyle.GaleForce, winName = "Gale Force"
            },
            new Set
            {
                // A mermaid with sword and shield rising from the waves (in the spirit of Warsaw's mermaid, the Syrenka).
                key = "syrenka", name = "Syrenka",
                back = S(Motif.Mermaid, 0x06142E, 0x1E9FB4, 0xF2C84B, 100, ArtMotion.Tide),
                banner = S(Motif.TailScales, 0x0A3050, 0x2FC6C8, 0xF2C84B, 26, ArtMotion.Tide),
                felt = S(Motif.Mermaid, 0x071A36, 0x1A8EA4, 0xE8C04A, 300),
                paper = 0xF3F7F6, shade = 0xD3E6E5, edge = 0xC9A24A, ink = 0x0E5A64,
                red = new Color(0.76f, 0.08f, 0.15f), black = new Color(0.03f, 0.18f, 0.25f),
                nameFace = C(0xF6D36A), nameOutline = C(0x0A3A4A), nameOutlineWidth = 0.3f,
                framePattern = FramePattern.Waves, frameAnim = FrameAnimation.Spin, frameA = C(0x0E4E66), frameB = C(0xF2C84B),
                burn = FxStyle.TidalWave, burnName = "Tidal Wave", win = CelebrationStyle.PearlTide, winName = "Pearl Tide"
            },
            new Set
            {
                // A cowboy spinning a lasso at sunset, with a tooled-leather banner and a wanted-poster card face.
                key = "frontier", name = "Wild West",
                back = S(Motif.Cowboy, 0x2E1030, 0xE8601C, 0xFFD27A, 100, ArtMotion.Tide),
                banner = S(Motif.Rodeo, 0x8A4A22, 0x42200E, 0xF0BE55, 48, ArtMotion.Shimmer),
                felt = S(Motif.Cowboy, 0x2E1030, 0xD85818, 0xFFCB70, 300),
                paper = 0xF0DDB2, shade = 0xD8BC84, edge = 0x8A5424, ink = 0x6E3C18,
                red = new Color(0.62f, 0.09f, 0.05f), black = new Color(0.17f, 0.10f, 0.05f),
                nameFace = C(0xFFCF70), nameOutline = C(0x4A230C), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Rope, frameAnim = FrameAnimation.Spin, frameA = C(0xE6B878), frameB = C(0x6A3C18),
                burn = FxStyle.Stampede, burnName = "Stampede", win = CelebrationStyle.Hoedown, winName = "Hoedown"
            },
            new Set
            {
                // A treble clef on stage over a dancing equaliser, with a piano-key banner and a sheet-music card face.
                key = "encore", name = "Encore",
                back = S(Motif.Melody, 0x140A32, 0xD6339A, 0xFFD667, 100, ArtMotion.Tide),
                banner = S(Motif.Keyboard, 0x1A0C40, 0xB42C8C, 0xFFD667, 40, ArtMotion.Shimmer),
                felt = S(Motif.Melody, 0x160B38, 0xC82E90, 0xFFD060, 300),
                paper = 0xF8F1E2, shade = 0xE4D7C2, edge = 0x6A2A8A, ink = 0x3E1C70,
                red = new Color(0.78f, 0.05f, 0.34f), black = new Color(0.13f, 0.08f, 0.32f),
                nameFace = C(0xFFB0E0), nameOutline = C(0x3A0E5A), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Vinyl, frameAnim = FrameAnimation.Spin, frameA = C(0x1C1436), frameB = C(0xFFD667),
                burn = FxStyle.Crescendo, burnName = "Crescendo", win = CelebrationStyle.Melody, winName = "Victory Melody"
            },
            new Set
            {
                // A spinning football under the floodlights, a pitch table, a knitted scarf banner and a ball-and-scarf frame: the red team...
                key = "matchred", name = "Matchday Red",
                back = S(Motif.Stadium, 0x24050A, 0xD8202C, 0xFFF1D6, 100, ArtMotion.Tide),
                banner = S(Motif.Scarf, 0x3C060C, 0xCE1B28, 0xF7F3EC, 40, ArtMotion.Tide),
                felt = S(Motif.Pitch, 0x52070F, 0xB81A26, 0xFFF4EA, 100),
                paper = 0xFBF6F0, shade = 0xEBDCD6, edge = 0xC41A28, ink = 0x8E0F1B,
                red = new Color(0.80f, 0.06f, 0.11f), black = new Color(0.16f, 0.05f, 0.07f),
                nameFace = C(0xFFE9E6), nameOutline = C(0x8E0F1B), nameOutlineWidth = 0.34f,
                framePattern = FramePattern.Football, frameAnim = FrameAnimation.Spin, frameA = C(0xD8202C), frameB = C(0xF7F3EC),
                burn = FxStyle.RedStrike, burnName = "Top Corner", win = CelebrationStyle.RedGoal, winName = "Red Roar"
            },
            new Set
            {
                // ...and the blue team.
                key = "matchblue", name = "Matchday Blue",
                back = S(Motif.Stadium, 0x050E2C, 0x1F62E0, 0xEAF3FF, 100, ArtMotion.Tide),
                banner = S(Motif.Scarf, 0x061440, 0x1B57CE, 0xF2F6FC, 40, ArtMotion.Tide),
                felt = S(Motif.Pitch, 0x081D58, 0x1A50BC, 0xEEF5FF, 100),
                paper = 0xF4F8FD, shade = 0xD8E3F2, edge = 0x1B57CE, ink = 0x0F3A94,
                red = new Color(0.78f, 0.07f, 0.16f), black = new Color(0.04f, 0.12f, 0.33f),
                nameFace = C(0xE6F0FF), nameOutline = C(0x0F3A94), nameOutlineWidth = 0.34f,
                framePattern = FramePattern.Football, frameAnim = FrameAnimation.Spin, frameA = C(0x1F62E0), frameB = C(0xF2F6FC),
                burn = FxStyle.BlueStrike, burnName = "Screamer", win = CelebrationStyle.BlueGoal, winName = "Blue Roar"
            },
            new Set
            {
                // ...and the white team, with black and gold.
                key = "matchwhite", name = "Matchday White",
                back = S(Motif.Stadium, 0x10131C, 0xD9DFEA, 0xFFE2A0, 100, ArtMotion.Tide),
                banner = S(Motif.Scarf, 0x1A1E2A, 0xF1F3F7, 0x1E2330, 40, ArtMotion.Tide),
                felt = S(Motif.Pitch, 0x3A4152, 0xA9B2C2, 0xFFFFFF, 100),
                paper = 0xFDFDFB, shade = 0xE3E6EC, edge = 0x1E2330, ink = 0x1E2330,
                red = new Color(0.80f, 0.07f, 0.13f), black = new Color(0.07f, 0.08f, 0.12f),
                nameFace = Color.white, nameOutline = C(0x1E2330), nameOutlineWidth = 0.34f,
                framePattern = FramePattern.Football, frameAnim = FrameAnimation.Spin, frameA = C(0x1E2330), frameB = C(0xF6F7FA),
                burn = FxStyle.WhiteStrike, burnName = "Worldie", win = CelebrationStyle.WhiteGoal, winName = "White Roar"
            },
            new Set
            {
                // Synthwave: a striped sun behind neon wire mountains and a grid road rushing towards you.
                key = "sunset", name = "Sunset Drive",
                back = S(Motif.Outrun, 0x1A0838, 0xFF2E9A, 0x29F3FF, 100, ArtMotion.Tide),
                banner = S(Motif.Outrun, 0x1A0838, 0xFF2E9A, 0x29F3FF, 44, ArtMotion.Tide),
                felt = S(Motif.Outrun, 0x1E0A40, 0xE82A8E, 0x2AD8F0, 330),
                paper = 0x150A2A, shade = 0x0C0618, edge = 0xFF2E9A, ink = 0x29F3FF,
                red = new Color(1f, 0.35f, 0.7f), black = new Color(0.45f, 0.95f, 1f),
                nameFace = C(0xFF6EC8), nameOutline = C(0x1A0630), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Neon, frameAnim = FrameAnimation.Pulse, frameA = C(0xFF2E9A), frameB = C(0x29F3FF),
                burn = FxStyle.NightDrive, burnName = "Night Drive", win = CelebrationStyle.SunsetRush, winName = "Horizon Rush"
            },
            new Set
            {
                // Vaporwave: a pastel sunset, a neon triangle, palm trees, a checked floor and a glitch rolling through.
                key = "vapor", name = "Vapour Dream",
                back = S(Motif.Vapor, 0x3A1D7A, 0xFF6EC7, 0x3AF0FF, 100, ArtMotion.Tide),
                banner = S(Motif.Vapor, 0x3A1D7A, 0xFF6EC7, 0x3AF0FF, 44, ArtMotion.Tide),
                felt = S(Motif.Vapor, 0x34196E, 0xE85FB4, 0x34D8E8, 330),
                paper = 0xFFF2FA, shade = 0xF2D8EE, edge = 0xB967FF, ink = 0x7A3AD0,
                red = new Color(0.95f, 0.22f, 0.6f), black = new Color(0.22f, 0.12f, 0.48f),
                nameFace = C(0x8FF8FF), nameOutline = C(0x5A1E8A), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Checker, frameAnim = FrameAnimation.Shimmer, frameA = C(0xFF6EC7), frameB = C(0x3AF0FF),
                burn = FxStyle.Glitch, burnName = "Glitch Out", win = CelebrationStyle.VaporDream, winName = "Dreamwave"
            },
            new Set
            {
                // A dark underworld look: koi circling under a blood-red moon, gold waves, red lanterns and an oni mask.
                key = "clan", name = "Crimson Clan",
                back = S(Motif.Koi, 0x0B0912, 0xB0102A, 0xE2B04A, 100, ArtMotion.Tide),
                banner = S(Motif.Koi, 0x0B0912, 0xB0102A, 0xE2B04A, 44, ArtMotion.Tide),
                felt = S(Motif.Koi, 0x0E0B14, 0x9A0E24, 0xD8A84A, 330),
                paper = 0x15111A, shade = 0x0B080E, edge = 0xE2B04A, ink = 0xE2B04A,
                red = new Color(1f, 0.32f, 0.38f), black = new Color(0.94f, 0.9f, 0.82f),
                nameFace = C(0xF2C76A), nameOutline = C(0x3A0610), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Blossom, frameAnim = FrameAnimation.Flicker, frameA = C(0xB0102A), frameB = C(0xE2B04A),
                burn = FxStyle.Katana, burnName = "Katana", win = CelebrationStyle.OniRising, winName = "Oni Rising"
            },
            new Set
            {
                // A magician's stage: velvet curtains, a spotlight, trick cards and a rabbit popping out of a top hat.
                key = "magic", name = "Grand Illusion", about = 10,
                back = S(Motif.Magician, 0x140A30, 0x6A1FB0, 0xF2C84B, 100, ArtMotion.Tide),
                banner = S(Motif.Magician, 0x140A30, 0x6A1FB0, 0xF2C84B, 44, ArtMotion.Tide),
                felt = S(Motif.Magician, 0x180C38, 0x5E1C9C, 0xE8BC44, 330),
                paper = 0xFFF9EC, shade = 0xEDE0F2, edge = 0x7A2AC8, ink = 0x5A1A9A,
                red = new Color(0.80f, 0.06f, 0.28f), black = new Color(0.17f, 0.06f, 0.32f),
                nameFace = C(0xFFE08A), nameOutline = C(0x3A0E66), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Arcane, frameAnim = FrameAnimation.Sparkle, frameA = C(0x5A1A9A), frameB = C(0xF2C84B),
                burn = FxStyle.VanishingAct, burnName = "Vanishing Act", win = CelebrationStyle.GrandFinale, winName = "Grand Finale"
            },
            new Set
            {
                // A machine of brass, copper and steel cogs, all turning together over riveted iron.
                key = "cog", name = "Clockwork", about = 10,
                back = S(Motif.Cogs, 0x1D1A1C, 0xC2683A, 0xE0AE4E, 100, ArtMotion.Tide),
                banner = S(Motif.Cogs, 0x1D1A1C, 0xC2683A, 0xE0AE4E, 44, ArtMotion.Tide),
                felt = S(Motif.Cogs, 0x211D1F, 0xA85A32, 0xC4963F, 330),
                paper = 0xEFE2C8, shade = 0xD3BE96, edge = 0x8A5A22, ink = 0x5A3A16,
                red = new Color(0.66f, 0.15f, 0.05f), black = new Color(0.16f, 0.12f, 0.09f),
                nameFace = C(0xF0C268), nameOutline = C(0x3A2210), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Cog, frameAnim = FrameAnimation.Spin, frameA = C(0x9A5A2A), frameB = C(0xF0C66A),
                burn = FxStyle.CogCrusher, burnName = "Cog Crusher", win = CelebrationStyle.FullSteam, winName = "Full Steam"
            },
            new Set
            {
                // Heavy rain in the dark, bouncing off a yellow umbrella and ringing in the puddles.
                key = "rain", name = "Downpour", about = 10,
                back = S(Motif.Rain, 0x0A1424, 0x2C5A8C, 0xCDEBFF, 100, ArtMotion.Tide),
                banner = S(Motif.Rain, 0x0A1424, 0x2C5A8C, 0xCDEBFF, 44, ArtMotion.Tide),
                felt = S(Motif.Rain, 0x0C182A, 0x2A5480, 0xC0E2F8, 330),
                paper = 0x101C2E, shade = 0x0A1220, edge = 0x7CC4F0, ink = 0xA8DCFF,
                red = new Color(1f, 0.72f, 0.22f), black = new Color(0.78f, 0.93f, 1f),
                nameFace = C(0xCDEBFF), nameOutline = C(0x123456), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Waves, frameAnim = FrameAnimation.Spin, frameA = C(0x2C5A8C), frameB = C(0xCDEBFF),
                burn = FxStyle.Downpour, burnName = "Downpour", win = CelebrationStyle.Cloudburst, winName = "Cloudburst"
            },
            new Set
            {
                // Glowing blue veins forking out of a beating core.
                key = "vein", name = "Azure Veins", about = 10,
                back = S(Motif.Veins, 0x040A1C, 0x1E7BFF, 0xC4F2FF, 100, ArtMotion.Tide),
                banner = S(Motif.Veins, 0x040A1C, 0x1E7BFF, 0xC4F2FF, 44, ArtMotion.Tide),
                felt = S(Motif.Veins, 0x060E24, 0x1C6CE0, 0xB4E8FF, 330),
                paper = 0x070D1E, shade = 0x040814, edge = 0x3A9AFF, ink = 0x7CCBFF,
                red = new Color(1f, 0.45f, 0.6f), black = new Color(0.62f, 0.9f, 1f),
                nameFace = C(0x8ADCFF), nameOutline = C(0x06205A), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Rift, frameAnim = FrameAnimation.Pulse, frameA = C(0x061030), frameB = C(0x5AB8FF),
                burn = FxStyle.VeinSurge, burnName = "Vein Surge", win = CelebrationStyle.AzureAwakening, winName = "Azure Awakening"
            },
            new Set
            {
                // The sea monster of old sailors' tales: coral-red arms curling through deep green water.
                key = "kraken", name = "Kraken", about = 10,
                back = S(Motif.Kraken, 0x052A34, 0xE8503A, 0xFFD9B8, 100, ArtMotion.Tide),
                banner = S(Motif.Kraken, 0x052A34, 0xE8503A, 0xFFD9B8, 44, ArtMotion.Tide),
                felt = S(Motif.Kraken, 0x06303A, 0xC24634, 0xE8BFA0, 330),
                paper = 0x0A2A33, shade = 0x051A21, edge = 0xE8644A, ink = 0xFFB59A,
                red = new Color(1f, 0.5f, 0.38f), black = new Color(0.62f, 0.95f, 0.9f),
                nameFace = C(0xFF9A7A), nameOutline = C(0x05303A), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Tentacle, frameAnim = FrameAnimation.Spin, frameA = C(0xE8503A), frameB = C(0xFFD9B8),
                burn = FxStyle.KrakenGrip, burnName = "Kraken's Grip", win = CelebrationStyle.FromTheDeep, winName = "From the Deep"
            },
            new Set
            {
                // A sweet shop: spiral lollipops, wrapped sweets and a giant gobstopper.
                key = "candy", name = "Sugar Rush", about = 10,
                back = S(Motif.Candy, 0xFF9CC8, 0xFFD3E6, 0xFFFFFF, 100, ArtMotion.Tide),
                banner = S(Motif.Candy, 0xF586B8, 0xFFBEDA, 0xFFFFFF, 44, ArtMotion.Tide),
                felt = S(Motif.Candy, 0xD8709E, 0xE896BA, 0xFFE4F0, 330),
                paper = 0xFFF7FB, shade = 0xFFDCEB, edge = 0xFF5AA0, ink = 0xE0307E,
                red = new Color(0.93f, 0.13f, 0.42f), black = new Color(0.05f, 0.46f, 0.44f),
                nameFace = C(0xFF7AB8), nameOutline = C(0x7A1050), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Candy, frameAnim = FrameAnimation.Spin, frameA = C(0xFF4C98), frameB = C(0xFFF4F8),
                burn = FxStyle.Gobstopper, burnName = "Gobstopper", win = CelebrationStyle.SweetVictory, winName = "Sweet Victory"
            },
            new Set
            {
                // Pyramids under a golden sun, winged scarabs and carved sandstone.
                key = "pharaoh", name = "Pharaoh's Gold", about = 10,
                back = S(Motif.Pyramids, 0x101A4E, 0xD9912E, 0xFFDF8A, 100, ArtMotion.Tide),
                banner = S(Motif.Pyramids, 0x101A4E, 0xD9912E, 0xFFDF8A, 44, ArtMotion.Tide),
                felt = S(Motif.Pyramids, 0x121C50, 0xB87828, 0xE8C672, 330),
                paper = 0xF7E6BE, shade = 0xE2C587, edge = 0x1D49B8, ink = 0x173A94,
                red = new Color(0.72f, 0.16f, 0.10f), black = new Color(0.07f, 0.14f, 0.38f),
                nameFace = C(0xFFD35A), nameOutline = C(0x12256E), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Collar, frameAnim = FrameAnimation.Sparkle, frameA = C(0x1D49B8), frameB = C(0xF2BE3C),
                burn = FxStyle.SealedTomb, burnName = "Sealed Tomb", win = CelebrationStyle.PharaohRise, winName = "Rise of the Pharaoh"
            },
            new Set
            {
                // Glittering green scales, a great golden eye and cards bitten into gems.
                key = "dragon", name = "Emerald Dragon", about = 12,
                back = S(Motif.DragonEye, 0x03291E, 0x18A868, 0xC8FF9A, 100, ArtMotion.Tide),
                banner = S(Motif.DragonEye, 0x03291E, 0x18A868, 0xC8FF9A, 44, ArtMotion.Tide),
                felt = S(Motif.DragonEye, 0x042A20, 0x138A56, 0xA8E080, 330),
                paper = 0x07281E, shade = 0x03170F, edge = 0xE0B040, ink = 0xF0C85A,
                red = new Color(1f, 0.62f, 0.25f), black = new Color(0.62f, 1f, 0.74f),
                nameFace = C(0x7CFFB0), nameOutline = C(0x04402A), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.DragonScales, frameAnim = FrameAnimation.Shimmer, frameA = C(0x0E7A4A), frameB = C(0x9AFFB8),
                burn = FxStyle.DragonBite, burnName = "Dragon's Bite", win = CelebrationStyle.DragonRoar, winName = "Dragon's Roar"
            },
            new Set
            {
                // A black hole ringed with burning gas, dragging the stars in.
                key = "hole", name = "Event Horizon", about = 12,
                back = S(Motif.Hole, 0x07040F, 0x3A1A6E, 0xFF9A6A, 100, ArtMotion.Tide),
                banner = S(Motif.Hole, 0x07040F, 0x3A1A6E, 0xFF9A6A, 44, ArtMotion.Tide),
                felt = S(Motif.Hole, 0x0A0616, 0x341862, 0xE88A60, 330),
                paper = 0x0D0818, shade = 0x06030C, edge = 0xFFA050, ink = 0xFFC48A,
                red = new Color(1f, 0.42f, 0.55f), black = new Color(1f, 0.84f, 0.58f),
                nameFace = C(0xFFB45A), nameOutline = C(0x4A1060), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Gas, frameAnim = FrameAnimation.Spin, frameA = C(0xFF8A40), frameB = C(0x7A30E0),
                burn = FxStyle.Spaghettified, burnName = "Spaghettified", win = CelebrationStyle.Supernova, winName = "Supernova"
            },
            new Set
            {
                // A world of cut and folded paper, and cards that turn into cranes and fly off.
                key = "paper", name = "Origami Garden", about = 14,
                back = S(Motif.Origami, 0x4A2A66, 0xF08A7A, 0xFFE2B4, 100, ArtMotion.Tide),
                banner = S(Motif.Origami, 0x4A2A66, 0xF08A7A, 0xFFE2B4, 44, ArtMotion.Tide),
                felt = S(Motif.Origami, 0x3E2458, 0xC86E68, 0xE8BE94, 330),
                paper = 0xFFFAF0, shade = 0xF6E6D4, edge = 0xF0705E, ink = 0x4A2A66,
                red = new Color(0.90f, 0.29f, 0.22f), black = new Color(0.25f, 0.15f, 0.40f),
                nameFace = C(0xFF8A74), nameOutline = C(0x3A1A52), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Folds, frameAnim = FrameAnimation.Shimmer, frameA = C(0xF0705E), frameB = C(0xFFD27A),
                burn = FxStyle.PaperCranes, burnName = "Paper Cranes", win = CelebrationStyle.ThousandCranes, winName = "Thousand Cranes"
            },
            new Set
            {
                // A spectral steam train out of a moonlit wood.
                key = "train", name = "Ghost Train", about = 14,
                back = S(Motif.GhostTrain, 0x060D1C, 0x1F7C7C, 0xB8FFE8, 100, ArtMotion.Tide),
                banner = S(Motif.GhostTrain, 0x060D1C, 0x1F7C7C, 0xB8FFE8, 44, ArtMotion.Tide),
                felt = S(Motif.GhostTrain, 0x07101E, 0x1B6668, 0x9CDCC8, 330),
                paper = 0x0C1722, shade = 0x060D15, edge = 0x39E6C8, ink = 0xB8FFE8,
                red = new Color(1f, 0.45f, 0.42f), black = new Color(0.55f, 1f, 0.89f),
                nameFace = C(0x7CFFE4), nameOutline = C(0x06323A), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Rails, frameAnim = FrameAnimation.Spin, frameA = C(0xB07850), frameB = C(0x39E6C8),
                burn = FxStyle.AllAboard, burnName = "All Aboard", win = CelebrationStyle.MidnightArrival, winName = "Midnight Arrival"
            },
            new Set
            {
                // For lovers of country music: a guitar, a hat and stamping boots in a lamplit barn.
                key = "barn", name = "Country Barn", cheap = true,
                back = S(Motif.Barn, 0x4A1C10, 0x8E3E22, 0xFFC868, 100),
                banner = S(Motif.Barn, 0x4A1C10, 0x8E3E22, 0xFFC868, 44),
                felt = S(Motif.Barn, 0x4A1C10, 0x8A3C20, 0xF0B858, 330),
                paper = 0xF8E8C8, shade = 0xE6CC9C, edge = 0x8A4420, ink = 0x6A2E14,
                red = new Color(0.74f, 0.16f, 0.10f), black = new Color(0.25f, 0.13f, 0.07f),
                nameFace = C(0xFFCB6E), nameOutline = C(0x4A1C0C), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Leather, frameA = C(0x9A5226), frameB = C(0xF6C552),
                burn = FxStyle.BootStomp, burnName = "Boot Stomp", win = CelebrationStyle.BarnDance, winName = "Barn Dance"
            },
            new Set
            {
                // For lovers of big, clever rock: three players, one enormous drum kit.
                key = "trio", name = "Power Trio", cheap = true,
                back = S(Motif.Stage, 0x0B0920, 0x5A34E0, 0x4AD8FF, 100),
                banner = S(Motif.Stage, 0x0B0920, 0x5A34E0, 0x4AD8FF, 44),
                felt = S(Motif.Stage, 0x0D0B26, 0x4E2CC8, 0x3EC0E8, 330),
                paper = 0x14102C, shade = 0x0A0818, edge = 0x7A5CFF, ink = 0x8FE6FF,
                red = new Color(1f, 0.42f, 0.70f), black = new Color(0.60f, 0.92f, 1f),
                nameFace = C(0x8FE6FF), nameOutline = C(0x2A1070), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Brass, frameA = C(0xE0A83C), frameB = C(0xE02A5A),
                burn = FxStyle.DrumSolo, burnName = "Drum Solo", win = CelebrationStyle.StandingOvation, winName = "Standing Ovation"
            },
            new Set
            {
                // For gardeners: sunflowers, roses and poppies along a picket fence.
                key = "garden", name = "Cottage Garden", cheap = true,
                back = S(Motif.Garden, 0x6AB8E8, 0x5CA848, 0xFFF2CC, 100),
                banner = S(Motif.Garden, 0x6AB8E8, 0x5CA848, 0xFFF2CC, 44),
                felt = S(Motif.Garden, 0x6AB8E8, 0x4C9A40, 0xFFF2CC, 330),
                paper = 0xFFFDF2, shade = 0xE4F0D2, edge = 0x5CA848, ink = 0x3A7A34,
                red = new Color(0.86f, 0.18f, 0.40f), black = new Color(0.13f, 0.34f, 0.18f),
                nameFace = C(0xFFB4D0), nameOutline = C(0x1E5A24), nameOutlineWidth = 0.32f,
                framePattern = FramePattern.Garland, frameA = C(0xFF7AA8), frameB = C(0x4FA83E),
                burn = FxStyle.FullBloom, burnName = "Full Bloom", win = CelebrationStyle.GardenParty, winName = "Garden Party"
            },
            new Set
            {
                // From Poland: Warsaw's mermaid, cut-paper cockerels and folk embroidery in red and white.
                key = "folk", name = "Warsaw Folk", cheap = true,
                back = S(Motif.Folk, 0xC8142E, 0xFFF6EA, 0xF6B82A, 100),
                banner = S(Motif.Folk, 0xC8142E, 0xFFF6EA, 0xF6B82A, 44),
                felt = S(Motif.Folk, 0xB41228, 0xFFF0E0, 0xE8A822, 330),
                paper = 0xFFFAF2, shade = 0xF6DFD6, edge = 0xC8142E, ink = 0xC8142E,
                red = new Color(0.80f, 0.07f, 0.18f), black = new Color(0.10f, 0.30f, 0.20f),
                nameFace = C(0xFFFFFF), nameOutline = C(0xB00E26), nameOutlineWidth = 0.34f,
                framePattern = FramePattern.Enamel, frameA = C(0xC8142E), frameB = C(0xFFF6EA),
                burn = FxStyle.MermaidSword, burnName = "Mermaid's Sword", win = CelebrationStyle.FolkFestival, winName = "Folk Festival"
            },
            new Set
            {
                // For cooks: a pan of breakfast on a checked tablecloth.
                key = "chef", name = "Head Chef", cheap = true,
                back = S(Motif.Kitchen, 0x2A9488, 0xFFF8EA, 0xE8563C, 100),
                banner = S(Motif.Kitchen, 0x2A9488, 0xFFF8EA, 0xE8563C, 44),
                felt = S(Motif.Kitchen, 0x24857A, 0xF0E8D8, 0xE8563C, 330),
                paper = 0xFFFDF8, shade = 0xE8EEEA, edge = 0x2A9488, ink = 0x1E7268,
                red = new Color(0.88f, 0.22f, 0.14f), black = new Color(0.10f, 0.32f, 0.30f),
                nameFace = C(0xFFFDF4), nameOutline = C(0x146258), nameOutlineWidth = 0.34f,
                framePattern = FramePattern.China, frameA = C(0xF6F8FC), frameB = C(0x2A7AC8),
                burn = FxStyle.FlamingPan, burnName = "Flaming Pan", win = CelebrationStyle.ChefsSpecial, winName = "Chef's Special"
            }
        };
    }
}
