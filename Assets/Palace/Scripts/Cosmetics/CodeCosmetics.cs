using System;
using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    // The repeating pictures card backs and banners can be painted with.
    public enum Motif
    {
        Plain, Stripes, Pinstripes, Racing, Checks, Dots, Hearts, Stars, Flowers, Paws, Chevrons, Waves, Argyle,
        Tartan, Honeycomb, Camo, Starfield, Glitter, Leopard, Tiger, Clouds, Sprinkles, Bolts, Flames, Rainbow,
        Bubbles, Butterflies,
        Rift,   // glowing cracks in a dark surface (the violet set)
        Eyes,   // watching eyes that blink (the all-seeing set)
        Snowflakes, Clover, Eggs, Pumpkins,  // seasonal events
        Circuit, Grid, Planets,              // sci-fi
        Scales, Moons,                       // fantasy
        Harlequin, Sunburst, Triangles,      // geometric
        // The Strike range (ten collections, see BuildBacks)
        Carbon, Shards, Hazard, Bombs, Splats, Leaves, Smoke, Wind,
        Mermaid, TailScales,                 // Syrenka (the mermaid collection)
        Cowboy, Rodeo,                       // Wild West (the cowboy collection)
        Melody, Keyboard,                    // Encore (the music collection)
        Stadium, Pitch, Scarf,               // Matchday Red and Matchday Blue (the football collections)
        Outrun, Vapor, Koi,                  // Sunset Drive, Vapour Dream, Crimson Clan (ThemeMotifs)
        Magician, Cogs, Rain, Veins,         // Grand Illusion, Clockwork, Downpour, Azure Veins (ThemeMotifsSets)
        Kraken,                              // Kraken (KrakenMotif)
        Candy, Pyramids, DragonEye, Hole,    // Sugar Rush, Pharaoh's Gold, Emerald Dragon, Event Horizon (ThemeMotifsMore)
        Origami, GhostTrain,                 // Origami Garden, Ghost Train (ThemeMotifsStory)
        // Whole pictures for the older backs and banners (ThemeMotifsBacks)
        GoldSeal, HeartsRise, Silk, MirrorBall, Spiral, FireWall, GreatButterfly, RingedWorld, MoonLake, EnchantedWood,
        IceStar, GreatSun, Storm, Fireworks, Heartbeat, Lantern, SnowyWood, Satin, MilkyWay, DrakeHide, Chip, LaserHall,
        EnergyDome, BrokenPane, GoldPot, PaintedEgg, BigLolly, SeaSunset, UnderSea, PineRidge, NeonTubes, Confetti, Sparklers, Cobwebs, GreatEye,
        AuroraWings, // the level rewards (ThemeMotifsWings)
        Barn, Stage, Garden, Folk, Kitchen // Country Barn, Power Trio, Cottage Garden, Warsaw Folk, Head Chef (ThemeMotifsHobbies)
    }

    // How an animated design moves (the animated ones are the expensive ones).
    public enum ArtMotion { None, Shimmer, Rainbow, Twinkle, Pulse, Flicker, Drift, Flash, Fall, Swirl, Sweep, Tide }

    // A picture that loops through frames (see CosmeticAnimator).
    public interface IAnimatedArt
    {
        int FrameCount { get; }
        float FramesPerSecond { get; }
        // The frame, painted now if it isn't yet (can take a moment: use TryFrame where lots show at once).
        Sprite Frame(int index);
        // The frame if it's painted, otherwise null and it's painted in the background (urgent: nothing is showing yet).
        Sprite TryFrame(int index, bool urgent);
    }

    // The frames of a design painted in code, each painted the first time it's needed and then kept.
    public sealed class DrawnFrames
    {
        private readonly Sprite[] sprites;
        private readonly bool[] painting;
        private readonly Func<float, Color32[]> paint;     // pure maths, safe on the painter threads
        private readonly Func<Color32[], Sprite> make;     // the texture: main thread only

        public DrawnFrames(int count, Func<float, Color32[]> paint, Func<Color32[], Sprite> make)
        {
            sprites = new Sprite[Mathf.Max(1, count)];
            painting = new bool[sprites.Length];
            this.paint = paint;
            this.make = make;
        }

        private bool Ready(int i) => sprites[i] != null && sprites[i].texture != null; // the texture can be thrown away (see DrawnTextures)
        private float At(int i) => i / (float)sprites.Length;

        public Sprite Get(int index)
        {
            int i = Mathf.Clamp(index, 0, sprites.Length - 1);
            if (!Ready(i)) sprites[i] = make(paint(At(i)));
            return sprites[i];
        }

        public Sprite TryGet(int index, bool urgent)
        {
            int i = Mathf.Clamp(index, 0, sprites.Length - 1);
            if (Ready(i)) return sprites[i];
            if (!painting[i])
            {
                painting[i] = true;
                float t = At(i);
                ArtPainter.Queue(() => paint(t), px =>
                {
                    painting[i] = false;
                    if (!Ready(i)) sprites[i] = make(px ?? paint(t)); // null: the painter failed, so paint it here
                }, urgent, () => painting[i] = false);
            }
            return null;
        }

        // Throws every frame away, unless one is showing somewhere.
        public void Release(HashSet<Sprite> inUse)
        {
            foreach (var s in sprites) if (s != null && inUse.Contains(s)) return;
            for (int i = 0; i < sprites.Length; i++)
            {
                DrawnArt.Destroy(sprites[i]);
                sprites[i] = null;
            }
        }
    }

    // A design: the motif, its three colours, the size of one repeat (pixels) and how it moves.
    public struct ArtStyle
    {
        public Motif motif;
        public Color a, b, c;
        public float cell;
        public ArtMotion motion;
    }

    // A card back painted in code, drawn the first time it's needed. Animated ones loop through frames.
    public sealed class CodeBack : BackSkin, IAnimatedArt, IDrawnArt
    {
        public ArtStyle style;
        private DrawnFrames frames;
        private DrawnFrames Frames => frames ?? (frames = new DrawnFrames(FrameCount, t => CodeCosmetics.PaintBack(style, t), px => CodeCosmetics.MakeBack(px, id)));
        public void ReleaseArt(HashSet<Sprite> inUse) => frames?.Release(inUse);

        public override Sprite Back => Frame(0);
        public int FrameCount => CodeCosmetics.FrameCount(style.motion);
        public float FramesPerSecond => CodeCosmetics.Fps(style.motion);

        public Sprite Frame(int index) => Frames.Get(index);
        public Sprite TryFrame(int index, bool urgent) => Frames.TryGet(index, urgent);
    }

    // A name banner painted in code, drawn the first time it's needed. Animated ones loop through frames.
    public sealed class CodeBanner : BannerSkin, IAnimatedArt, IDrawnArt
    {
        public ArtStyle style;
        private DrawnFrames frames;
        private DrawnFrames Frames => frames ?? (frames = new DrawnFrames(FrameCount, t => CodeCosmetics.PaintBanner(style, t), px => CodeCosmetics.MakeBanner(px, id)));
        public void ReleaseArt(HashSet<Sprite> inUse) => frames?.Release(inUse);

        public override Sprite Plate => Frame(0);
        public int FrameCount => CodeCosmetics.FrameCount(style.motion);
        public float FramesPerSecond => CodeCosmetics.Fps(style.motion);

        public Sprite Frame(int index) => Frames.Get(index);
        public Sprite TryFrame(int index, bool urgent) => Frames.TryGet(index, urgent);
    }

    // Card backs and banners drawn entirely in code (no image files): cute, girly, cool and classic designs at the lowest prices.
    public static partial class CodeCosmetics
    {
        private static List<BackSkin> backs;
        private static List<BannerSkin> banners;

        public static List<BackSkin> Backs => backs ?? (backs = BuildBacks());
        public static List<BannerSkin> Banners => banners ?? (banners = BuildBanners());

        private static Color C(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);

        private static ArtStyle S(Motif m, int a, int b, int c, float cell, ArtMotion motion = ArtMotion.None) =>
            new ArtStyle { motif = m, a = C(a), b = C(b), c = C(c), cell = cell, motion = motion };

        // the designs

        private static List<BackSkin> BuildBacks()
        {
            CodeBack B(string id, string name, int price, ArtStyle s) =>
                new CodeBack { id = id, displayName = name, price = price, style = s, premium = s.motion != ArtMotion.None };
            // A seasonal event reward: never sold (price is only a placeholder; Customise shows the event instead), no PREMIUM badge.
            CodeBack E(string id, string name, ArtStyle s) => new CodeBack { id = id, displayName = name, price = 1, style = s, premium = false };
            var list = BuildBackList(B, E);
            // The Strike range (animated, 12,000 coins), before the seasonal rewards.
            int at = list.FindIndex(x => x.id.StartsWith("cb_event_"));
            var strike = StrikeCollections.All.ConvertAll(set => (BackSkin)B(set.BackId, set.name, set.Price(StrikeCollections.BackPrice), set.back));
            list.InsertRange(at < 0 ? list.Count : at, strike);
            list.Add(LevelRewards.Earn((BackSkin)B(LevelRewards.Back, "Aurora Wings", 1, S(Motif.AuroraWings, 0x060626, 0x2A1A6E, 0xFFE2B0, 100, ArtMotion.Tide))));
            return list;
        }

        private static List<BackSkin> BuildBackList(System.Func<string, string, int, ArtStyle, CodeBack> B, System.Func<string, string, ArtStyle, CodeBack> E)
        {
            return new List<BackSkin>
            {
                // Classic and cool (1,000-2,000 coins)
                B("cb_navy_stripes", "Navy Stripes", 100, S(Motif.Stripes, 0x1E2F5C, 0x2F4C8F, 0xFFFFFF, 26)),
                B("cb_red_checks", "Red Checks", 100, S(Motif.Checks, 0xB32630, 0xE8E2D4, 0xFFFFFF, 22)),
                B("cb_chevron", "Chevron", 100, S(Motif.Chevrons, 0x2A6F6B, 0xE9DFC8, 0xFFFFFF, 30)),
                B("cb_argyle", "Argyle", 125, S(Motif.Argyle, 0x245A3A, 0x3E8A5A, 0xE9DFC8, 36)),
                B("cb_waves", "Ocean Waves", 125, S(Motif.Waves, 0x1569A8, 0x5EC4E8, 0xFFFFFF, 28)),
                B("cb_camo", "Camo", 125, S(Motif.Camo, 0x5B6B3A, 0x3B4526, 0x8C8A5A, 30)),
                B("cb_bubbles", "Bubbles", 125, S(Motif.Bubbles, 0x1B4F8C, 0x2F86C9, 0xCFF3FF, 34)),
                B("cb_tartan", "Tartan", 150, S(Motif.Tartan, 0xA3202B, 0x1F3B2B, 0xF2D46A, 40)),
                B("cb_honeycomb", "Honeycomb", 150, S(Motif.Honeycomb, 0x2A2118, 0x3A2E20, 0xE8B33A, 24)),
                B("cb_thunder", "Thunder", 150, S(Motif.Storm, 0x262A4A, 0xFFD23A, 0xFFFFFF, 100)),
                B("cb_starry", "Starry Night", 200, S(Motif.MilkyWay, 0x0B1030, 0x2B1D5C, 0xFFF4C8, 100)),
                B("cb_tiger", "Tiger", 200, S(Motif.Tiger, 0xE8892A, 0xF6C26B, 0x1A1410, 40)),
                B("cb_flames", "Hot Flames", 200, S(Motif.FireWall, 0x2A0E08, 0xFF6A1A, 0xFFD24A, 100)),
                // Cute and girly (1,000-2,000 coins)
                B("cb_pink_hearts", "Pink Hearts", 100, S(Motif.Hearts, 0xF7C6D9, 0xE8467A, 0xFFFFFF, 36)),
                B("cb_pastel_dots", "Pastel Dots", 100, S(Motif.Dots, 0xFFF1E6, 0xF4A8C4, 0xFFFFFF, 30)),
                B("cb_mint_dots", "Mint Dots", 100, S(Motif.Dots, 0xD8F5EA, 0x3FBF96, 0xFFFFFF, 30)),
                B("cb_lilac_stars", "Lilac Stars", 100, S(Motif.Stars, 0xD9C8F2, 0x8E5CD9, 0xFFFFFF, 38)),
                B("cb_clouds", "Cloudy Sky", 100, S(Motif.Clouds, 0x7EC8F2, 0xBDE6FF, 0xFFFFFF, 60)),
                B("cb_flowers", "Flower Garden", 125, S(Motif.Flowers, 0xBFE6B8, 0xF28AB2, 0xFFD54A, 40)),
                B("cb_paws", "Paw Prints", 125, S(Motif.Paws, 0xF6E3C8, 0x8A5A3A, 0xFFFFFF, 44)),
                B("cb_sprinkles", "Sprinkles", 125, S(Motif.Sprinkles, 0xFBD3E3, 0xFFFFFF, 0xFFFFFF, 34)),
                B("cb_rainbow", "Rainbow", 150, S(Motif.Rainbow, 0xFFFFFF, 0xFFFFFF, 0xFFFFFF, 40)),
                B("cb_butterflies", "Butterflies", 150, S(Motif.Butterflies, 0xE6F4FF, 0xA77BEB, 0x3A2A5A, 44)),
                B("cb_pink_leopard", "Pink Leopard", 200, S(Motif.Leopard, 0xF9C8DA, 0xF29BBE, 0x6A2448, 34)),
                B("cb_rose_glitter", "Rose Glitter", 200, S(Motif.Glitter, 0xE89AB4, 0xB85A80, 0xFFFFFF, 18)),
                // Animated (4,500-6,000 coins)
                B("cb_anim_gold", "Golden Shimmer", 450, S(Motif.GoldSeal, 0x4A3412, 0x241606, 0xF2C24D, 100, ArtMotion.Tide)),
                B("cb_anim_hearts", "Floating Hearts", 450, S(Motif.HeartsRise, 0xF9D2E2, 0xE8467A, 0xFFFFFF, 100, ArtMotion.Tide)),
                B("cb_anim_rainbow", "Rainbow Flow", 500, S(Motif.Silk, 0xFFFFFF, 0xFFFFFF, 0xFFFFFF, 100, ArtMotion.Tide)),
                B("cb_anim_glitter", "Disco Glitter", 500, S(Motif.MirrorBall, 0x7A3FD1, 0x2B1D6A, 0xFFFFFF, 100, ArtMotion.Tide)),
                B("cb_anim_galaxy", "Twinkling Galaxy", 550, S(Motif.Spiral, 0x0A0E2A, 0x3A1D6A, 0xFFF4C8, 100, ArtMotion.Tide)),
                B("cb_anim_flames", "Blazing", 600, S(Motif.FireWall, 0x1E0A06, 0xFF5A14, 0xFFD24A, 100, ArtMotion.Tide)),
                // The violet set and the all-seeing set (animated, 6,500-7,000 coins)
                B("cb_anim_violet_rift", "Violet Dominion", 650, S(Motif.BrokenPane, 0x1E0A34, 0x7A2FE0, 0xF0DCFF, 100, ArtMotion.Tide)),
                B("cb_anim_chrysalis", "Chrysalis", 650, S(Motif.GreatButterfly, 0x0E0619, 0x6B2BC8, 0xD8B8FF, 100, ArtMotion.Tide)),
                B("cb_anim_all_seeing", "The All-Seeing", 700, S(Motif.GreatEye, 0x070406, 0x5A0A14, 0xFF2A32, 100, ArtMotion.Tide)),
                // Solid colours (2,000 coins): one colour, shaded a little lighter at the top
                B("cb_solid_black", "Jet Black", 200, S(Motif.Satin, 0x26262C, 0x0C0C0F, 0xFFFFFF, 100)),
                B("cb_solid_white", "Pearl White", 200, S(Motif.Satin, 0xFFFFFF, 0xD6DAE2, 0xFFFFFF, 100)),
                B("cb_solid_royal", "Royal Blue", 200, S(Motif.Satin, 0x3462D8, 0x1A3A8F, 0xFFFFFF, 100)),
                B("cb_solid_crimson", "Crimson", 200, S(Motif.Satin, 0xD0303F, 0x82141F, 0xFFFFFF, 100)),
                B("cb_solid_forest", "Forest Green", 200, S(Motif.Satin, 0x358A4E, 0x1A4E2B, 0xFFFFFF, 100)),
                B("cb_solid_purple", "Royal Purple", 200, S(Motif.Satin, 0x8A4AD0, 0x4A2380, 0xFFFFFF, 100)),
                B("cb_solid_teal", "Teal", 200, S(Motif.Satin, 0x22B4AE, 0x10706C, 0xFFFFFF, 100)),
                B("cb_solid_orange", "Sunset Orange", 200, S(Motif.Satin, 0xF59A3A, 0xC0561A, 0xFFFFFF, 100)),
                B("cb_solid_pink", "Bubblegum Pink", 200, S(Motif.Satin, 0xF79AC2, 0xD0588C, 0xFFFFFF, 100)),
                // Geometric (6,000-6,500 coins)
                B("cb_harlequin", "Harlequin", 600, S(Motif.Harlequin, 0x8A1E30, 0x1C1A26, 0xE8C46A, 40)),
                B("cb_sunburst", "Sunburst", 600, S(Motif.GreatSun, 0xF2B53A, 0xE08A1A, 0xFFF3C8, 100)),
                B("cb_prism", "Prism", 650, S(Motif.Triangles, 0x2A6FB8, 0x7AC4E8, 0xFFFFFF, 48)),
                // Sci-fi (7,000-8,500 coins)
                B("cb_circuit", "Circuit Board", 700, S(Motif.Chip, 0x0B3A2A, 0x3AE08A, 0xE0FFEE, 100)),
                B("cb_laser_grid", "Laser Grid", 750, S(Motif.LaserHall, 0x050A18, 0x1AC8FF, 0xC8F6FF, 100)),
                B("cb_hex_shield", "Hex Shield", 750, S(Motif.EnergyDome, 0x0A1A2A, 0x123A56, 0x3AD8FF, 100)),
                B("cb_cyber_circuit", "Cyber Circuit", 800, S(Motif.Chip, 0x140A26, 0xC83AF0, 0x8AF8FF, 100)),
                B("cb_deep_space", "Deep Space", 850, S(Motif.RingedWorld, 0x05061A, 0x160E3A, 0xF0A868, 100)),
                // Fantasy (7,000-10,000 coins)
                B("cb_mystic", "Mystic Diamonds", 700, S(Motif.Harlequin, 0x3E1C62, 0x180A2C, 0xE8C46A, 40)),
                B("cb_moonlit", "Moonlit Sky", 800, S(Motif.MoonLake, 0x13205A, 0x0A1030, 0xF2E2A8, 100)),
                B("cb_enchanted", "Enchanted Night", 850, S(Motif.EnchantedWood, 0x35124F, 0x170828, 0xDCC8FF, 100)),
                B("cb_wyvern", "Wyvern Scales", 900, S(Motif.DrakeHide, 0x1A4A2A, 0x6CC070, 0xE8C46A, 100)),
                B("cb_ruby_drake", "Ruby Drake", 950, S(Motif.DrakeHide, 0x5A0C16, 0xE0465A, 0xF2C46A, 100)),
                B("cb_frost_crystal", "Frost Crystal", 1000, S(Motif.IceStar, 0x8ACCEC, 0xEAF8FF, 0xFFFFFF, 100)),
                // Seasonal event rewards (earned during the event, never sold: see SeasonalEvents)
                E("cb_event_winter", "Snowfall", S(Motif.SnowyWood, 0x163463, 0x2E5C9A, 0xFFFFFF, 100, ArtMotion.Tide)),
                E("cb_event_newyear", "Midnight Fireworks", S(Motif.Fireworks, 0x05060F, 0x1C1440, 0xFFD86B, 100, ArtMotion.Tide)),
                E("cb_event_valentine", "Heartbeat", S(Motif.Heartbeat, 0x3A0A1A, 0xE8467A, 0xFFB3C8, 100, ArtMotion.Tide)),
                E("cb_event_clover", "Pot of Gold", S(Motif.GoldPot, 0x0F3D1E, 0x2FA84F, 0xFFD24A, 100, ArtMotion.Tide)),
                E("cb_event_easter", "Egg Hunt", S(Motif.PaintedEgg, 0xD8F5EA, 0xF4A8C4, 0x7FC8F0, 100, ArtMotion.Tide)),
                E("cb_event_summer", "Ice Lolly", S(Motif.BigLolly, 0x0E7FA8, 0x40C4E0, 0xE8FFFF, 100, ArtMotion.Tide)),
                E("cb_event_halloween", "Pumpkin Patch", S(Motif.Lantern, 0x120818, 0xFF8A1A, 0x2E8B3A, 100, ArtMotion.Tide)),
                E("cb_event_bonfire", "Bonfire", S(Motif.FireWall, 0x1A0703, 0xFF3D14, 0xFFC93A, 100, ArtMotion.Tide))
            };
        }

        private static List<BannerSkin> BuildBanners()
        {
            CodeBanner N(string id, string name, int price, ArtStyle s) =>
                new CodeBanner { id = id, displayName = name, price = price, style = s, text = Color.white, textOutline = 0.28f, premium = s.motion != ArtMotion.None };
            CodeBanner EN(string id, string name, ArtStyle s) =>
                new CodeBanner { id = id, displayName = name, price = 1, style = s, text = Color.white, textOutline = 0.28f, premium = false };
            var list = BuildBannerList(N, EN);
            // The Strike range (animated, 10,000 coins), before the seasonal rewards.
            int at = list.FindIndex(x => x.id.StartsWith("cbn_event_"));
            var strike = StrikeCollections.All.ConvertAll(set => (BannerSkin)N(set.BannerId, set.name, set.Price(StrikeCollections.BannerPrice), set.banner));
            list.InsertRange(at < 0 ? list.Count : at, strike);
            list.Add(LevelRewards.Earn((BannerSkin)N(LevelRewards.Banner, "Aurora Wings", 1, S(Motif.AuroraWings, 0x060626, 0x2A1A6E, 0xFFE2B0, 44, ArtMotion.Tide))));
            return list;
        }

        private static List<BannerSkin> BuildBannerList(System.Func<string, string, int, ArtStyle, CodeBanner> N, System.Func<string, string, ArtStyle, CodeBanner> EN)
        {
            return new List<BannerSkin>
            {
                // Classic and cool (1,000-2,000 coins)
                N("cbn_sunset", "Sunset", 100, S(Motif.SeaSunset, 0xFF8A3A, 0xC2306A, 0xFFF0B0, 44)),
                N("cbn_ocean", "Ocean", 100, S(Motif.UnderSea, 0x2FC4D6, 0x1F4FA8, 0xE8FFFF, 44)),
                N("cbn_forest", "Forest", 100, S(Motif.PineRidge, 0x9AD08A, 0x1B5A34, 0xF2FFD8, 44)),
                N("cbn_pinstripe", "Pinstripe", 100, S(Motif.Pinstripes, 0x1C2A4A, 0x1C2A4A, 0x8FA6D9, 16)),
                N("cbn_chevron", "Chevron", 100, S(Motif.Chevrons, 0x2A6F6B, 0x3E9A93, 0xFFFFFF, 26)),
                N("cbn_racing", "Racing Stripes", 125, S(Motif.Racing, 0xC2202A, 0xFFFFFF, 0x1A1A1A, 30)),
                N("cbn_waves", "Waves", 125, S(Motif.Waves, 0x1569A8, 0x4FB6E0, 0xFFFFFF, 26)),
                N("cbn_camo", "Camo", 125, S(Motif.Camo, 0x5B6B3A, 0x3B4526, 0x8C8A5A, 26)),
                N("cbn_checkered", "Chequered Flag", 150, S(Motif.Checks, 0x1A1A1A, 0xF2F2F2, 0xFFFFFF, 16)),
                N("cbn_tartan", "Tartan", 150, S(Motif.Tartan, 0xA3202B, 0x1F3B2B, 0xF2D46A, 34)),
                N("cbn_carbon", "Carbon", 150, S(Motif.Honeycomb, 0x1A1C20, 0x23262C, 0x3A3F48, 16)),
                N("cbn_thunder", "Thunder", 150, S(Motif.Storm, 0x262A4A, 0xFFD23A, 0xFFFFFF, 44)),
                N("cbn_starry", "Starry Night", 200, S(Motif.MilkyWay, 0x0B1030, 0x2B1D5C, 0xFFF4C8, 44)),
                N("cbn_tiger", "Tiger", 200, S(Motif.Tiger, 0xE8892A, 0xF6C26B, 0x1A1410, 34)),
                N("cbn_flames", "Hot Flames", 200, S(Motif.FireWall, 0x2A0E08, 0xFF6A1A, 0xFFD24A, 44)),
                // Cute and girly (1,000-2,000 coins)
                N("cbn_pink_hearts", "Pink Hearts", 100, S(Motif.Hearts, 0xF29BBE, 0xFFFFFF, 0xFFFFFF, 48)),
                N("cbn_polka", "Polka Dots", 100, S(Motif.Dots, 0xE8467A, 0xFFFFFF, 0xFFFFFF, 40)),
                N("cbn_mint", "Mint Dots", 100, S(Motif.Dots, 0x3FBF96, 0xD8F5EA, 0xFFFFFF, 40)),
                N("cbn_lilac_stars", "Lilac Stars", 100, S(Motif.Stars, 0x9A6AD9, 0xE9DDFB, 0xFFFFFF, 48)),
                N("cbn_bubblegum", "Bubblegum", 100, S(Motif.Stripes, 0xF7A8C8, 0x9AD6F2, 0xFFFFFF, 22)),
                N("cbn_clouds", "Cotton Clouds", 100, S(Motif.Clouds, 0x7EC8F2, 0xBDE6FF, 0xFFFFFF, 48)),
                N("cbn_paws", "Paw Prints", 125, S(Motif.Paws, 0xC98A5A, 0xFFF1E0, 0xFFFFFF, 48)),
                N("cbn_sprinkles", "Sprinkles", 125, S(Motif.Sprinkles, 0xF3A6C6, 0xFFFFFF, 0xFFFFFF, 28)),
                N("cbn_flowers", "Lavender Flowers", 125, S(Motif.Flowers, 0xB89BE0, 0xFFFFFF, 0xFFD54A, 48)),
                N("cbn_rainbow", "Pastel Rainbow", 150, S(Motif.Rainbow, 0xFFFFFF, 0xFFFFFF, 0xFFFFFF, 34)),
                N("cbn_butterflies", "Butterflies", 150, S(Motif.Butterflies, 0x8FD0F2, 0xFFFFFF, 0x2A3A5A, 48)),
                N("cbn_pink_leopard", "Pink Leopard", 200, S(Motif.Leopard, 0xF9C8DA, 0xF29BBE, 0x6A2448, 40)),
                N("cbn_rose_glitter", "Rose Glitter", 200, S(Motif.Glitter, 0xE89AB4, 0xB85A80, 0xFFFFFF, 14)),
                // Animated (4,500-6,000 coins)
                N("cbn_anim_gold", "Golden Shimmer", 450, S(Motif.GoldSeal, 0x5A3E12, 0x2E1C08, 0xF2C24D, 44, ArtMotion.Tide)),
                N("cbn_anim_hearts", "Floating Hearts", 450, S(Motif.HeartsRise, 0xF6B4CE, 0xE8467A, 0xFFFFFF, 44, ArtMotion.Tide)),
                N("cbn_anim_rainbow", "Rainbow Flow", 500, S(Motif.Silk, 0xFFFFFF, 0xFFFFFF, 0xFFFFFF, 44, ArtMotion.Tide)),
                N("cbn_anim_glitter", "Disco Glitter", 500, S(Motif.MirrorBall, 0x7A3FD1, 0x2B1D6A, 0xFFFFFF, 44, ArtMotion.Tide)),
                N("cbn_anim_neon", "Neon Pulse", 550, S(Motif.NeonTubes, 0x120A24, 0xFF4FD8, 0x4FE3FF, 44, ArtMotion.Tide)),
                N("cbn_anim_galaxy", "Twinkling Galaxy", 550, S(Motif.Spiral, 0x0A0E2A, 0x3A1D6A, 0xFFF4C8, 44, ArtMotion.Tide)),
                N("cbn_anim_flames", "Blazing", 600, S(Motif.FireWall, 0x1E0A06, 0xFF5A14, 0xFFD24A, 44, ArtMotion.Tide)),
                N("cbn_anim_violet_rift", "Violet Dominion", 650, S(Motif.BrokenPane, 0x1E0A34, 0x7A2FE0, 0xF0DCFF, 44, ArtMotion.Tide)),
                N("cbn_anim_all_seeing", "The All-Seeing", 700, S(Motif.GreatEye, 0x070406, 0x5A0A14, 0xFF2A32, 44, ArtMotion.Tide)),
                // Seasonal event rewards
                EN("cbn_event_winter", "Candy Cane", S(Motif.Stripes, 0xD7263D, 0xFFFFFF, 0xFFFFFF, 16)),
                EN("cbn_event_newyear", "Gold Confetti", S(Motif.Confetti, 0x2A1E08, 0x5A4310, 0xFFE07A, 44, ArtMotion.Tide)),
                EN("cbn_event_valentine", "Love Letters", S(Motif.Hearts, 0xF7C6D9, 0xD81B60, 0xFFFFFF, 30)),
                EN("cbn_event_clover", "Shamrock", S(Motif.Clover, 0x1E6B34, 0x46C86A, 0xF2D46A, 30)),
                EN("cbn_event_easter", "Pastel Picnic", S(Motif.Eggs, 0xFFF1E6, 0xB8E0D2, 0xF4A8C4, 32)),
                EN("cbn_event_summer", "Beach Day", S(Motif.Waves, 0x1FA2C8, 0x7FDBEA, 0xFFF1C1, 26)),
                EN("cbn_event_halloween", "Cobweb Night", S(Motif.Cobwebs, 0x1E0F2E, 0xFF7A1A, 0xE8E0FF, 44)),
                EN("cbn_event_bonfire", "Sparkler", S(Motif.Sparklers, 0x1A0E06, 0x40200A, 0xFFB347, 44, ArtMotion.Tide))
            };
        }

        // animation timing

        public static int FrameCount(ArtMotion m)
        {
            switch (m)
            {
                case ArtMotion.None: return 1;
                case ArtMotion.Twinkle: case ArtMotion.Flicker: return 8;
                case ArtMotion.Pulse: return 10;
                case ArtMotion.Swirl: case ArtMotion.Sweep: case ArtMotion.Tide: return 16;
                default: return 12;
            }
        }

        public static float Fps(ArtMotion m)
        {
            switch (m)
            {
                case ArtMotion.Rainbow: case ArtMotion.Twinkle: return 6f;
                case ArtMotion.Flicker: return 12f;
                case ArtMotion.Shimmer: return 10f;
                default: return 8f;
            }
        }

        // drawing

        private const int BackW = 196, BackH = 274, BannerW = 384, BannerH = 96;
        private static readonly Color Cream = new Color(0.95f, 0.91f, 0.82f);
        private static readonly Color GoldLine = new Color(0.84f, 0.67f, 0.30f);

        // A card back: a cream border with rounded corners, a thin gold frame and the design inside.
        public static Sprite DrawBack(ArtStyle s, float t, string name) => MakeBack(PaintBack(s, t), name);
        public static Sprite MakeBack(Color32[] px, string name) => Make(px, BackW, BackH, 100f, Vector4.zero, name);

        // The card back's pixels only (no texture), so it can be painted away from the main thread.
        public static Color32[] PaintBack(ArtStyle s, float t)
        {
            var px = new Color32[BackW * BackH];
            float hw = BackW * 0.5f, hh = BackH * 0.5f;
            ArtPainter.Rows(BackH, y =>
            {
                for (int x = 0; x < BackW; x++)
                {
                    var p = new Vector2(x + 0.5f - hw, y + 0.5f - hh);
                    float outer = Box(p, new Vector2(hw - 1f, hh - 1f), 17f);
                    if (outer > 1f) { px[y * BackW + x] = new Color32(0, 0, 0, 0); continue; }
                    float v = (y + 0.5f) / BackH, u = (x + 0.5f) / BackW;
                    Color col = Cream * (0.96f + 0.06f * v);
                    float inner = Box(p, new Vector2(hw - 8f, hh - 8f), 10f);
                    if (inner < 1f)
                    {
                        Color art = Design(s, p, u, v, t);
                        if (s.motif < Motif.Carbon) // the simple patterns: soft light from the top left, darker round the edge
                        {
                            float lamp = 1.10f - 0.30f * ((u - 0.3f) * (u - 0.3f) + (v - 0.8f) * (v - 0.8f)), rim = Mathf.Clamp01(1f + inner / 26f);
                            art *= lamp * (1f - 0.24f * rim * rim);
                            art.a = 1f;
                        }
                        col = Color.Lerp(col, art, Cover(inner));
                    }
                    float frame = Mathf.Abs(Box(p, new Vector2(hw - 14f, hh - 14f), 6f)) - 0.8f;
                    col = Color.Lerp(col, GoldLine, Cover(frame) * 0.85f);
                    col = Color.Lerp(col, new Color(0.62f, 0.55f, 0.44f), Cover(Mathf.Abs(outer + 0.6f) - 0.6f) * 0.8f); // the card edge
                    col.a = Mathf.Clamp01(0.5f - outer);
                    px[y * BackW + x] = col;
                }
            });
            return px;
        }

        // A name banner: rounded, a gold rim, the design inside with a little light on top.
        public static Sprite DrawBanner(ArtStyle s, float t, string name) => MakeBanner(PaintBanner(s, t), name);
        public static Sprite MakeBanner(Color32[] px, string name) => Make(px, BannerW, BannerH, 150f, new Vector4(32f, 32f, 32f, 32f), name);

        // The banner's pixels only (no texture), so it can be painted away from the main thread.
        public static Color32[] PaintBanner(ArtStyle s, float t)
        {
            var px = new Color32[BannerW * BannerH];
            float hw = BannerW * 0.5f, hh = BannerH * 0.5f;
            ArtPainter.Rows(BannerH, y =>
            {
                for (int x = 0; x < BannerW; x++)
                {
                    var p = new Vector2(x + 0.5f - hw, y + 0.5f - hh);
                    float outer = Box(p, new Vector2(hw - 1f, hh - 1f), 24f);
                    if (outer > 1f) { px[y * BannerW + x] = new Color32(0, 0, 0, 0); continue; }
                    float v = (y + 0.5f) / BannerH, u = (x + 0.5f) / BannerW;
                    Color col = Color.Lerp(new Color(0.62f, 0.44f, 0.16f), new Color(0.98f, 0.84f, 0.45f), v); // the gold rim
                    float inner = Box(p, new Vector2(hw - 6f, hh - 6f), 19f);
                    if (inner < 1f)
                    {
                        Color d = Design(s, p, u, v, t);
                        d = Color.Lerp(d, Color.white, Mathf.Clamp01((v - 0.62f) * 0.45f));  // light along the top
                        d *= 0.82f + 0.18f * Mathf.Clamp01(v * 2.2f);                          // shade along the bottom
                        d.a = 1f;
                        col = Color.Lerp(col, d, Cover(inner));
                    }
                    col = Color.Lerp(col, new Color(0.35f, 0.24f, 0.08f), Cover(Mathf.Abs(outer + 0.6f) - 0.6f) * 0.7f);
                    col.a = Mathf.Clamp01(0.5f - outer);
                    px[y * BannerW + x] = col;
                }
            });
            return px;
        }

        private static Sprite Make(Color32[] px, int w, int h, float ppu, Vector4 border, string name)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px);
            tex.Apply(false, false); // keep a copy in memory: Android can wipe graphics memory when the game is paused (an ad, switching apps) and restores from it
            DrawnTextures.Track(tex); // restored if the phone wipes graphics memory
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
        }

        // The design at a point (p in pixels from the centre; u, v 0-1 across the picture; t 0-1 through the loop).
        private static Color Design(ArtStyle s, Vector2 p, float u, float v, float t)
        {
            float cell = Mathf.Max(4f, s.cell);
            Vector2 q = p / cell;
            if (s.motion == ArtMotion.Drift) q.y -= t * 2f;                 // floats upwards (2 rows = one seamless loop)
            if (s.motion == ArtMotion.Fall) q.y += t * 2f;                  // drips downwards
            if (s.motion == ArtMotion.Sweep) q.x -= t * 4f;                 // blows sideways (the wind repeats every 4 cells)
            if (s.motion == ArtMotion.Flicker) q.y -= t;                    // flames rise
            float tw = s.motion == ArtMotion.Twinkle ? t : 0f;
            loopT = s.motion == ArtMotion.Swirl || s.motion == ArtMotion.Twinkle || s.motion == ArtMotion.Tide ? t : -1f;
            Color col = Paint(s, q, cell, u, v, tw);

            switch (s.motion)
            {
                case ArtMotion.Shimmer:
                {
                    float phase = t * 1.6f - 0.3f;
                    float d = ((u + v) * 0.5f - phase) / 0.07f;
                    col = Color.Lerp(col, Color.white, Mathf.Exp(-d * d) * 0.6f);
                    break;
                }
                case ArtMotion.Rainbow:
                {
                    Color.RGBToHSV(col, out float h, out float sat, out float val);
                    col = Color.HSVToRGB(Mathf.Repeat(h + t, 1f), sat, val);
                    break;
                }
                case ArtMotion.Pulse:
                    col *= 0.8f + 0.35f * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f));
                    break;
                case ArtMotion.Flash:
                {
                    // Lightning: a bright double flash halfway through each loop (the still picture is the calm frame).
                    float f = Mathf.Max(Mathf.Clamp01(1f - Mathf.Abs(t - 0.5f) / 0.07f), Mathf.Clamp01(1f - Mathf.Abs(t - 0.68f) / 0.05f) * 0.6f);
                    col = Color.Lerp(col, Color.Lerp(col, s.c, 0.6f) * 1.4f, f);
                    break;
                }
            }
            col.a = 1f;
            return col;
        }

        // The design at a point, still (used by the editor to paint the matching table felt): p in pixels from the centre.
        public static Color Sample(ArtStyle s, Vector2 p, float u, float v)
        {
            var still = s;
            still.motion = ArtMotion.None;
            return Design(still, p, u, v, 0f);
        }

        // Where the current frame is in its loop (0-1), for the designs that move inside themselves (smoke, sparks); -1 = still.
        [System.ThreadStatic] private static float loopT; // one per painter thread (set at the start of every Design call)
        private static Vector2 LoopCircle(float radius) => loopT < 0f ? Vector2.zero
            : new Vector2(Mathf.Cos(loopT * Mathf.PI * 2f), Mathf.Sin(loopT * Mathf.PI * 2f)) * radius;

        private static Color Paint(ArtStyle s, Vector2 q, float cell, float u, float v, float tw)
        {
            Color a = s.a, b = s.b, c = s.c;
            switch (s.motif)
            {
                case Motif.Plain:
                    return Color.Lerp(b, a, v);

                case Motif.Stripes:
                {
                    float f = Frac((q.x + q.y) * 0.7071f);
                    return Color.Lerp(a, b, Cover((Mathf.Abs(f - 0.5f) - 0.25f) * cell));
                }
                case Motif.Pinstripes:
                {
                    Color bg = Color.Lerp(a * 0.8f, a * 1.15f, v);
                    float line = (0.5f - Mathf.Abs(Frac(q.x) - 0.5f)) * cell - 0.9f;
                    return Color.Lerp(bg, c, Cover(line) * 0.8f);
                }
                case Motif.Racing:
                {
                    float band = (Mathf.Abs(v - 0.5f) - 0.13f) * 96f;
                    Color col = Color.Lerp(a, b, Cover(band));
                    float edge = Mathf.Abs(Mathf.Abs(v - 0.5f) - 0.17f) * 96f - 1.2f;
                    return Color.Lerp(col, c, Cover(edge));
                }
                case Motif.Checks:
                {
                    int ix = Mathf.FloorToInt(q.x), iy = Mathf.FloorToInt(q.y);
                    Color col = ((ix + iy) & 1) == 0 ? a : b;
                    float edge = Mathf.Min(0.5f - Mathf.Abs(Frac(q.x) - 0.5f), 0.5f - Mathf.Abs(Frac(q.y) - 0.5f)) * cell;
                    return Color.Lerp((a + b) * 0.5f, col, Mathf.Clamp01(edge * 2f));
                }
                case Motif.Dots:
                {
                    Vector2 l = Local(q, true);
                    return Puffy(a, b, l.magnitude - 0.27f, l / 0.27f, cell);
                }
                case Motif.Hearts:
                {
                    Vector2 l = Local(q, true);
                    float size = cell < 60f && s.motion == ArtMotion.None ? 0.46f : 0.36f; // plump
                    float d = EmojiArt.Heart(new Vector2(l.x, l.y + 0.2f * size / 0.36f) / size) * size;
                    return Puffy(a, b, d, l / 0.26f, cell);
                }
                case Motif.Stars:
                {
                    Vector2 l = Local(q, true);
                    float d = EmojiArt.Polygon(l / 0.38f, EmojiArt.Star) * 0.38f;
                    return Puffy(a, b, d, l / 0.3f, cell);
                }
                case Motif.Flowers:
                {
                    Vector2 l = Local(q, true);
                    float petals = float.MaxValue;
                    for (int i = 0; i < 5; i++)
                    {
                        float ang = i * Mathf.PI * 0.4f + Mathf.PI * 0.5f;
                        petals = Mathf.Min(petals, (l - new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.16f).magnitude - 0.12f);
                    }
                    Color col = Puffy(a, Color.Lerp(Color.Lerp(b, Color.white, 0.25f), b, l.magnitude * 5f), petals, l / 0.3f, cell);
                    return Color.Lerp(col, Color.Lerp(c, new Color(0.9f, 0.5f, 0.1f), l.magnitude * 5f), Cover((l.magnitude - 0.08f) * cell));
                }
                case Motif.Paws:
                {
                    Vector2 l = EmojiArt.Rotate(Local(q, true), (Mathf.FloorToInt(q.y) & 1) == 0 ? -18f : 18f);
                    float d = (l - new Vector2(0f, -0.1f)).magnitude - 0.15f;
                    d = Mathf.Min(d, (l - new Vector2(-0.18f, 0.08f)).magnitude - 0.065f);
                    d = Mathf.Min(d, (l - new Vector2(-0.065f, 0.19f)).magnitude - 0.07f);
                    d = Mathf.Min(d, (l - new Vector2(0.065f, 0.19f)).magnitude - 0.07f);
                    d = Mathf.Min(d, (l - new Vector2(0.18f, 0.08f)).magnitude - 0.065f);
                    return Puffy(a, b, d, l / 0.26f, cell);
                }
                case Motif.Chevrons:
                {
                    float f = Frac(q.y + Mathf.Abs(Frac(q.x) - 0.5f));
                    return Color.Lerp(a, b, Cover((Mathf.Abs(f - 0.5f) - 0.25f) * cell * 0.9f));
                }
                case Motif.Waves:
                {
                    float f = Frac(q.y + 0.16f * Mathf.Sin(q.x * Mathf.PI * 2f));
                    Color col = Color.Lerp(a, b, Cover((Mathf.Abs(f - 0.5f) - 0.22f) * cell));
                    return Color.Lerp(col, c, Cover((Mathf.Abs(f - 0.28f) - 0.025f) * cell) * 0.7f);
                }
                case Motif.Argyle:
                {
                    Vector2 r = EmojiArt.Rotate(q, 45f) * 1.4142f;
                    int ix = Mathf.FloorToInt(r.x), iy = Mathf.FloorToInt(r.y);
                    Color col = ((ix + iy) & 1) == 0 ? a : b;
                    float line = Mathf.Min(0.5f - Mathf.Abs(Frac(r.x) - 0.5f), 0.5f - Mathf.Abs(Frac(r.y) - 0.5f)) * cell * 0.7f;
                    bool dash = Frac((r.x + r.y) * 2f) < 0.6f;
                    return Color.Lerp(col, c, dash ? Cover(line - 0.8f) * 0.8f : 0f);
                }
                case Motif.Tartan:
                {
                    float fx = Frac(q.x), fy = Frac(q.y);
                    Color col = a;
                    if (fx < 0.34f) col = Color.Lerp(col, b, 0.55f);
                    if (fy < 0.34f) col = Color.Lerp(col, b, 0.55f);
                    if (Mathf.Abs(fx - 0.67f) * cell < 1.2f || Mathf.Abs(fy - 0.67f) * cell < 1.2f) col = Color.Lerp(col, c, 0.75f);
                    return col;
                }
                case Motif.Honeycomb:
                {
                    var r = new Vector2(1f, 1.732f);
                    Vector2 h = r * 0.5f;
                    Vector2 g1 = Mod(q, r) - h, g2 = Mod(q - h, r) - h;
                    Vector2 g = g1.sqrMagnitude < g2.sqrMagnitude ? g1 : g2;
                    float hex = Mathf.Max(Mathf.Abs(g.x) * 0.5f + Mathf.Abs(g.y) * 0.866f, Mathf.Abs(g.x));
                    Color fill = Color.Lerp(a, b, Hash(Mathf.FloorToInt(q.x * 2f), Mathf.FloorToInt(q.y)) * 0.6f);
                    return Color.Lerp(fill, c, Cover((0.5f - hex) * cell - 1.3f));
                }
                case Motif.Camo:
                {
                    float n1 = Fbm(q * 0.7f), n2 = Fbm(q * 0.7f + new Vector2(17.3f, 4.1f));
                    Color col = Color.Lerp(a, b, Smooth(0.52f, 0.56f, n1));
                    return Color.Lerp(col, c, Smooth(0.58f, 0.62f, n2));
                }
                case Motif.Starfield:
                {
                    Color col = Color.Lerp(b, a, v);
                    col = Color.Lerp(col, c, Mathf.Clamp01(Fbm(q * 0.35f) - 0.45f) * 0.35f);   // a faint nebula
                    return col + Sparkles(q, c, 0.38f, 0.09f, tw);
                }
                case Motif.Glitter:
                {
                    Color col = Color.Lerp(b, a, Mathf.Clamp01(v * 0.7f + Fbm(q * 0.25f) * 0.5f));
                    return col + Sparkles(q, c, 0.5f, 0.14f, tw) * 0.9f;
                }
                case Motif.Leopard:
                {
                    Vector2 l = Local(q, true);
                    float wob = (Hash(Mathf.FloorToInt(q.x * 3f), Mathf.FloorToInt(q.y * 3f)) - 0.5f) * 0.04f;
                    float d = l.magnitude + wob;
                    Color col = Color.Lerp(a, b, Cover((d - 0.2f) * cell));
                    bool gap = Frac(Mathf.Atan2(l.y, l.x) / (Mathf.PI * 2f) * 3f + Hash(Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y))) < 0.18f;
                    return gap ? col : Color.Lerp(col, c, Cover((Mathf.Abs(d - 0.26f) - 0.055f) * cell));
                }
                case Motif.Tiger:
                {
                    float f = Frac(q.y * 0.8f + Fbm(q * 0.45f) * 1.3f);
                    Color bg = Color.Lerp(a, b, Mathf.Abs(u - 0.5f) * 1.2f);
                    return Color.Lerp(bg, c, Cover((Mathf.Abs(f - 0.5f) - 0.1f - 0.06f * Fbm(q * 1.3f)) * cell));
                }
                case Motif.Clouds:
                {
                    Color col = Color.Lerp(a, b, v);
                    Vector2 l = Local(q, true);
                    float d = Mathf.Min((l - new Vector2(-0.14f, -0.05f)).magnitude - 0.13f, (l - new Vector2(0.02f, 0.04f)).magnitude - 0.17f);
                    d = Mathf.Min(d, (l - new Vector2(0.17f, -0.04f)).magnitude - 0.12f);
                    d = Mathf.Min(d, EmojiArt.Box(l - new Vector2(0.01f, -0.09f), new Vector2(0.28f, 0.06f), 0.06f));
                    return Color.Lerp(col, c, Cover(d * cell) * 0.95f);
                }
                case Motif.Sprinkles:
                {
                    Color col = a;
                    for (int k = 0; k < 2; k++)
                    {
                        Vector2 qq = q + new Vector2(k * 0.5f, k * 0.37f);
                        int ix = Mathf.FloorToInt(qq.x), iy = Mathf.FloorToInt(qq.y);
                        Vector2 l = new Vector2(Frac(qq.x), Frac(qq.y)) - new Vector2(0.3f + Hash(ix, iy) * 0.4f, 0.3f + Hash(iy, ix + 7) * 0.4f);
                        l = EmojiArt.Rotate(l, Hash(ix + 3, iy) * 180f);
                        float d = EmojiArt.Box(l, new Vector2(0.16f, 0.045f), 0.045f);
                        col = Color.Lerp(col, SprinkleColours[(int)(Hash(ix, iy + 11) * SprinkleColours.Length) % SprinkleColours.Length], Cover(d * cell));
                    }
                    return col;
                }
                case Motif.Bolts:
                {
                    Vector2 l = Local(q, true) / 0.42f;
                    float d = EmojiArt.Polygon(l, Bolt) * 0.42f;
                    Color col = Color.Lerp(a, Color.Lerp(a, b, 0.35f), Cover((d - 0.05f) * cell));  // a soft glow round it
                    return Color.Lerp(col, b, Cover(d * cell));
                }
                case Motif.Flames:
                {
                    Color col = Color.Lerp(a * 1.4f, a, v);
                    Vector2 l = new Vector2(Frac(q.x) - 0.5f, Frac(q.y) - 0.5f);
                    float d = EmojiArt.Polygon(l / 0.4f, EmojiArt.Flame) * 0.4f;
                    col = Color.Lerp(col, b, Cover(d * cell));
                    float inner = EmojiArt.Polygon(new Vector2(l.x, l.y + 0.12f) / 0.22f, EmojiArt.Flame) * 0.22f;
                    return Color.Lerp(col, c, Cover(inner * cell));
                }
                case Motif.Rainbow:
                {
                    float hue = Frac((q.x + q.y) * 0.12f);
                    return Color.HSVToRGB(hue, 0.45f, 1f);
                }
                case Motif.Bubbles:
                {
                    Color col = Color.Lerp(b, a, v);
                    int ix = Mathf.FloorToInt(q.x), iy = Mathf.FloorToInt(q.y);
                    Vector2 l = new Vector2(Frac(q.x), Frac(q.y)) - new Vector2(0.5f, 0.5f);
                    float r = 0.16f + Hash(ix, iy) * 0.2f;
                    float ring = Mathf.Abs(l.magnitude - r) - 0.025f;
                    col = Color.Lerp(col, c, Cover(ring * cell) * 0.75f);
                    return Color.Lerp(col, Color.white, Cover(((l - new Vector2(-r * 0.4f, r * 0.4f)).magnitude - r * 0.18f) * cell) * 0.8f);
                }
                case Motif.Rift:
                {
                    // Cracked dark glass: glowing light leaks along the edges between irregular cells.
                    Vector2 g = q * 0.55f;
                    int gx = Mathf.FloorToInt(g.x), gy = Mathf.FloorToInt(g.y);
                    float f1 = 9f, f2 = 9f;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int cx = gx + ox, cy = gy + oy;
                            Vector2 pt = new Vector2(cx + 0.15f + Hash(cx, cy) * 0.7f, cy + 0.15f + Hash(cy + 31, cx) * 0.7f);
                            float d = (g - pt).magnitude;
                            if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) f2 = d;
                        }
                    float edge = f2 - f1;                                                    // 0 on a crack
                    Color col = Color.Lerp(a * 0.55f, a, Fbm(q * 0.3f));                     // the dark surface, faintly clouded
                    col = Color.Lerp(col, b, Mathf.Exp(-edge * 9f) * 0.85f);                 // the glow round each crack
                    return Color.Lerp(col, c, Cover((edge - 0.035f) * cell * 0.55f));        // the bright core
                }
                case Motif.Eyes:
                {
                    // Dark smoke full of eyes. Each eye blinks now and then (tw goes round the animation loop).
                    Color col = Color.Lerp(a, Color.Lerp(a, b, 0.35f), Mathf.Clamp01(Fbm(q * 0.4f) * 1.3f - 0.35f));
                    int ix = Mathf.FloorToInt(q.y) & 1;
                    float sx = q.x + (ix == 1 ? 0.5f : 0f);
                    int ex = Mathf.FloorToInt(sx), ey = Mathf.FloorToInt(q.y);
                    Vector2 l = new Vector2(Frac(sx) - 0.5f, Frac(q.y) - 0.5f);
                    float h = Hash(ex, ey);
                    float scale = 0.75f + h * 0.4f;
                    l /= scale;
                    float open = 1f;
                    float phase = Frac(tw + h);                                             // a quick blink, once round the loop
                    if (phase < 0.1f) open = Mathf.Abs(phase / 0.05f - 1f);
                    float w = 0.36f, ht = 0.17f * open;
                    float k = Mathf.Clamp01(1f - (l.x / w) * (l.x / w));
                    float lid = (Mathf.Abs(l.y) - ht * k) * scale;                           // < 0 inside the eye
                    if (Mathf.Abs(l.x) > w) lid = new Vector2(Mathf.Abs(l.x) - w, l.y).magnitude * scale; // past the corner: distance to the corner point
                    Color eye = Color.Lerp(new Color(0.92f, 0.88f, 0.82f), new Color(0.6f, 0.55f, 0.5f), (l.y + 0.17f) * 2f); // the white, shaded
                    float ir = l.magnitude;
                    eye = Color.Lerp(eye, Color.Lerp(c, c * 0.45f, ir / 0.13f), Cover((ir - 0.13f) * cell * scale)); // the glowing iris
                    float pupil = new Vector2(l.x * 2.6f, l.y * 0.9f).magnitude;                                      // a narrow slit pupil
                    eye = Color.Lerp(eye, Color.black, Cover((pupil - 0.11f) * cell * scale * 0.5f));
                    col = Color.Lerp(col, c * 0.5f, Mathf.Exp(-Mathf.Max(0f, lid) * 14f) * 0.35f * open); // a faint glow round open eyes
                    col = Color.Lerp(col, eye, Cover(lid * cell));
                    Color line = Color.Lerp(c * 0.75f, new Color(0.05f, 0.02f, 0.03f), open);  // dark outline; a shut eye shows as a red lid
                    return Color.Lerp(col, line, Cover((Mathf.Abs(lid) - 0.012f - 0.01f * (1f - open)) * cell));
                }
                case Motif.Snowflakes:
                {
                    // Six-armed snowflakes of different sizes on a winter sky, with a little sparkle.
                    Color col = Color.Lerp(a, b, v);
                    int ix = Mathf.FloorToInt(q.x + ((Mathf.FloorToInt(q.y) & 1) == 1 ? 0.5f : 0f)), iy = Mathf.FloorToInt(q.y);
                    Vector2 l = EmojiArt.Rotate(Local(q, true), Hash(ix, iy) * 60f);
                    float size = 0.22f + Hash(iy + 3, ix) * 0.14f;
                    float d = 9f;
                    for (int k = 0; k < 6; k++)
                    {
                        float ang = k * Mathf.PI / 3f;
                        Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                        d = Mathf.Min(d, EmojiArt.Segment(l, Vector2.zero, dir * size));
                        // two little branches on each arm
                        Vector2 mid = dir * size * 0.6f;
                        Vector2 side = new Vector2(Mathf.Cos(ang + 0.7f), Mathf.Sin(ang + 0.7f)) * size * 0.28f;
                        Vector2 side2 = new Vector2(Mathf.Cos(ang - 0.7f), Mathf.Sin(ang - 0.7f)) * size * 0.28f;
                        d = Mathf.Min(d, Mathf.Min(EmojiArt.Segment(l, mid, mid + side), EmojiArt.Segment(l, mid, mid + side2)));
                    }
                    col = Color.Lerp(col, Color.Lerp(col, c, 0.35f), Mathf.Clamp01(1f - (d - 0.03f) * 12f)); // a soft glow
                    col = Color.Lerp(col, c, Cover((d - 0.022f) * cell));
                    return col + Sparkles(q, c, 0.25f, 0.07f, tw) * 0.6f;
                }
                case Motif.Clover:
                {
                    // Four-leaf clovers with little stems, and a few gold glints.
                    Color col = Color.Lerp(a * 0.9f, a, v);
                    Vector2 l = EmojiArt.Rotate(Local(q, true), (Mathf.FloorToInt(q.y) & 1) == 0 ? 20f : -20f);
                    float leaf = 9f;
                    for (int k = 0; k < 4; k++)
                    {
                        float ang = k * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                        Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                        // a heart-ish leaf: two circles side by side along the leaf
                        Vector2 perp = new Vector2(-dir.y, dir.x);
                        leaf = Mathf.Min(leaf, Mathf.Min(EmojiArt.Circle(l, dir * 0.11f + perp * 0.045f, 0.075f), EmojiArt.Circle(l, dir * 0.11f - perp * 0.045f, 0.075f)));
                    }
                    float stem = EmojiArt.Segment(l, Vector2.zero, new Vector2(0.06f, -0.27f)) - 0.018f;
                    col = Color.Lerp(col, b * 0.75f, Cover(stem * cell));
                    col = Color.Lerp(col, Color.Lerp(b, Color.white, Mathf.Clamp01(-leaf * 4f)), Cover(leaf * cell));
                    return col + Sparkles(q, c, 0.3f, 0.08f, tw) * 0.8f;
                }
                case Motif.Eggs:
                {
                    // Painted eggs: a zigzag band and dots, alternating colours.
                    Color bg = Color.Lerp(a, Color.Lerp(a, b, 0.3f), v);
                    int ix = Mathf.FloorToInt(q.x + ((Mathf.FloorToInt(q.y) & 1) == 1 ? 0.5f : 0f)), iy = Mathf.FloorToInt(q.y);
                    Vector2 l = EmojiArt.Rotate(Local(q, true), (Hash(ix, iy) - 0.5f) * 30f);
                    float squash = 1f - 0.18f * Mathf.Clamp(l.y / 0.3f, -1f, 1f);       // narrower at the top
                    float egg = new Vector2(l.x / (0.2f * squash), l.y / 0.28f).magnitude - 1f;
                    bool alt = ((ix + iy) & 1) == 0;
                    Color shell = alt ? b : c;
                    Color band = alt ? c : b;
                    float zig = Mathf.Abs(l.y - 0.03f * Mathf.Sign(Mathf.Sin(l.x * 40f)) * Mathf.Abs(Mathf.Sin(l.x * 40f))) - 0.035f;
                    Color e = Color.Lerp(shell, band, Cover(zig * cell));
                    float dots = Mathf.Min(EmojiArt.Circle(l, new Vector2(-0.07f, 0.13f), 0.025f), EmojiArt.Circle(l, new Vector2(0.07f, -0.13f), 0.025f));
                    e = Color.Lerp(e, Color.white, Cover(dots * cell) * 0.9f);
                    e = Color.Lerp(e, Color.white, Mathf.Clamp01(1f - new Vector2(l.x + 0.07f, l.y - 0.1f).magnitude / 0.08f) * 0.35f); // shine
                    return Color.Lerp(bg, e, Cover(egg * 0.2f * cell));
                }
                case Motif.Pumpkins:
                {
                    // Glowing jack-o'-lanterns on a dark night.
                    Color col = Color.Lerp(a, a * 1.6f, v * 0.5f);
                    Vector2 l = Local(q, true);
                    float body = Mathf.Min(new Vector2(l.x / 0.15f, (l.y + 0.03f) / 0.2f).magnitude - 1f,
                                  Mathf.Min(new Vector2((l.x + 0.1f) / 0.12f, (l.y + 0.03f) / 0.18f).magnitude - 1f,
                                            new Vector2((l.x - 0.1f) / 0.12f, (l.y + 0.03f) / 0.18f).magnitude - 1f));
                    float stem = EmojiArt.Box(l - new Vector2(0.01f, 0.2f), new Vector2(0.025f, 0.05f), 0.01f);
                    float ribs = Mathf.Abs(Mathf.Sin(l.x * 30f)) * 0.25f;
                    Color skin = Color.Lerp(b, b * 0.7f, ribs);
                    col = Color.Lerp(col, Color.Lerp(col, b, 0.4f), Mathf.Exp(-Mathf.Max(0f, body) * 6f) * 0.5f);  // the glow round it
                    col = Color.Lerp(col, c, Cover(stem * cell));
                    col = Color.Lerp(col, skin, Cover(body * 0.15f * cell));
                    // the carved face, lit from inside
                    Vector2 m = new Vector2(Mathf.Abs(l.x), l.y);
                    float eye = EmojiArt.Polygon(m - new Vector2(0.065f, 0.02f), Triangle);
                    float mouth = Mathf.Max(EmojiArt.Arc(l, new Vector2(0f, 0.02f), 0.1f, 200f, 340f) - 0.022f, -body);
                    Color glow = new Color(1f, 0.9f, 0.4f);
                    if (body < 0f) col = Color.Lerp(col, glow, Cover(Mathf.Min(eye, mouth) * cell));
                    return col;
                }
                case Motif.Circuit:
                {
                    // Circuit board: traces run between neighbouring cells, with a pad where they meet.
                    int ix = Mathf.FloorToInt(q.x), iy = Mathf.FloorToInt(q.y);
                    Vector2 l = new Vector2(Frac(q.x) - 0.5f, Frac(q.y) - 0.5f);
                    bool right = Hash(ix, iy + 31) > 0.42f, left = Hash(ix - 1, iy + 31) > 0.42f;
                    bool up = Hash(ix + 17, iy) > 0.42f, down = Hash(ix + 17, iy - 1) > 0.42f;
                    float d = float.MaxValue;
                    if (right) d = Mathf.Min(d, Seg(l, Vector2.zero, new Vector2(0.5f, 0f)));
                    if (left) d = Mathf.Min(d, Seg(l, Vector2.zero, new Vector2(-0.5f, 0f)));
                    if (up) d = Mathf.Min(d, Seg(l, Vector2.zero, new Vector2(0f, 0.5f)));
                    if (down) d = Mathf.Min(d, Seg(l, Vector2.zero, new Vector2(0f, -0.5f)));
                    Color col = Color.Lerp(a * 0.85f, a * 1.15f, v);
                    if (d < float.MaxValue)
                    {
                        col = Color.Lerp(col, b, Mathf.Clamp01(0.25f - d) * 0.6f);            // a soft glow round the traces
                        col = Color.Lerp(col, b, Cover((d - 0.045f) * cell));                 // the trace
                        col = Color.Lerp(col, b, Cover((l.magnitude - 0.12f) * cell));        // the pad
                        col = Color.Lerp(col, c, Cover((l.magnitude - 0.055f) * cell));       // its bright centre
                    }
                    return col;
                }
                case Motif.Grid:
                {
                    // Laser grid: glowing lines on a dark background, brighter towards the bottom.
                    float gx = 0.5f - Mathf.Abs(Frac(q.x) - 0.5f), gy = 0.5f - Mathf.Abs(Frac(q.y) - 0.5f);
                    float dist = Mathf.Min(gx, gy) * cell;
                    Color col = Color.Lerp(a, a * 1.6f + b * 0.12f, 1f - v);
                    col += b * Mathf.Exp(-dist / 3.5f) * 0.55f;
                    col = Color.Lerp(col, c, Cover(dist - 0.7f));
                    float node = new Vector2(gx, gy).magnitude * cell;
                    return Color.Lerp(col, Color.white, Cover(node - 2.2f) * 0.9f);
                }
                case Motif.Planets:
                {
                    // Deep space: stars, with a planet (some ringed) in about one cell in three.
                    int ix = Mathf.FloorToInt(q.x), iy = Mathf.FloorToInt(q.y);
                    Vector2 l = new Vector2(Frac(q.x) - 0.5f, Frac(q.y) - 0.5f);
                    Color col = Color.Lerp(b, a, v);
                    col = Color.Lerp(col, b * 1.8f, Mathf.Clamp01(Fbm(q * 0.6f) - 0.5f) * 0.6f);
                    col += Sparkles(q * 1.6f + new Vector2(0.31f, 0.77f), Color.white, 0.32f, 0.07f, tw);
                    float h = Hash(ix + 3, iy + 7);
                    if (h < 0.38f)
                    {
                        float r = 0.13f + 0.12f * Hash(iy + 2, ix + 1);
                        Vector2 o = new Vector2((Hash(ix + 9, iy) - 0.5f) * 0.28f, (Hash(ix, iy + 9) - 0.5f) * 0.28f);
                        Vector2 d = l - o;
                        Color planet = Color.Lerp(c, Color.Lerp(c, b * 2f + new Color(0.2f, 0.3f, 0.5f), 0.6f), Hash(ix + 5, iy + 5));
                        planet = Color.Lerp(planet, planet * 0.7f, Mathf.Clamp01(Mathf.Sin((d.y / r) * 6f + Hash(ix, iy) * 6f)) * 0.3f); // bands
                        float shade = Mathf.Clamp01(0.55f + Vector2.Dot(d / r, new Vector2(-0.5f, 0.6f)) * 0.6f);
                        bool ringed = h < 0.16f;
                        float ring = ringed ? Mathf.Abs(new Vector2(d.x, d.y * 3.2f).magnitude - r * 1.55f) - 0.022f : float.MaxValue;
                        if (ringed && d.y > 0f) col = Color.Lerp(col, c * 1.1f, Cover(ring * cell) * 0.85f);        // ring behind
                        col = Color.Lerp(col, planet * shade, Cover((d.magnitude - r) * cell));
                        if (ringed && d.y <= 0f) col = Color.Lerp(col, c * 1.1f, Cover(ring * cell) * 0.85f);       // ring in front
                    }
                    return col;
                }
                case Motif.Scales:
                {
                    // Dragon scales: rows of rounded scales, each lighter in the middle with a bright rim.
                    Vector2 l = Local(new Vector2(q.x, q.y * 1.4f), true);
                    const float R = 0.62f;
                    Vector2 own = new Vector2(0f, -0.5f);
                    float dd = (l - own).magnitude;
                    if (dd >= R) dd = (l - new Vector2(l.x < 0f ? -0.5f : 0.5f, 0.5f)).magnitude;  // the scale above, peeking out
                    Color col = Color.Lerp(b, a, Smooth(0.1f, 1f, dd / R));
                    return Color.Lerp(col, c, Cover((Mathf.Abs(dd - R) * cell) - 0.9f) * 0.9f);
                }
                case Motif.Moons:
                {
                    // Crescent moons among the stars.
                    Vector2 l = Local(q, true);
                    float moon = Mathf.Max(l.magnitude - 0.24f, -((l - new Vector2(0.1f, 0.07f)).magnitude - 0.21f));
                    Color col = Color.Lerp(b, a, v);
                    col += Sparkles(q * 1.4f + new Vector2(0.37f, 0.11f), Color.Lerp(c, Color.white, 0.5f), 0.26f, 0.07f, tw);
                    col = Color.Lerp(col, c * 0.55f, Mathf.Clamp01(0.06f - moon) * 3f * 0.4f);   // a faint glow
                    return Color.Lerp(col, c, Cover(moon * cell));
                }
                case Motif.Harlequin:
                {
                    // Harlequin diamonds with fine gold lines between them.
                    Vector2 r = EmojiArt.Rotate(new Vector2(q.x, q.y * 0.62f), 45f) * 1.4142f;
                    int ix = Mathf.FloorToInt(r.x), iy = Mathf.FloorToInt(r.y);
                    Color col = ((ix + iy) & 1) == 0 ? a : b;
                    float edge = Mathf.Min(0.5f - Mathf.Abs(Frac(r.x) - 0.5f), 0.5f - Mathf.Abs(Frac(r.y) - 0.5f)) * cell * 0.62f;
                    return Color.Lerp(col, c, Cover(edge - 0.6f));
                }
                case Motif.Sunburst:
                {
                    // Rays from the middle of the card (cell = how many rays), with a glow at the centre.
                    Vector2 p = q * cell;
                    float rays = Mathf.Max(6f, cell);
                    float f = Frac(Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f) * rays);
                    float across = Mathf.PI * 2f * p.magnitude / rays; // pixels across one ray here
                    Color col = Color.Lerp(a, b, Cover((Mathf.Abs(f - 0.5f) - 0.25f) * across));
                    return Color.Lerp(col, c, Mathf.Clamp01(1f - p.magnitude / 70f) * 0.85f);
                }
                case Motif.Triangles:
                {
                    // Prism: a grid of triangles in shades between the first two colours, with faint edges.
                    Vector2 tq = new Vector2(q.x + q.y * 0.5774f, q.y * 1.1547f);
                    int ix = Mathf.FloorToInt(tq.x), iy = Mathf.FloorToInt(tq.y);
                    float fx = Frac(tq.x), fy = Frac(tq.y);
                    bool upper = fx + fy > 1f;
                    Color col = Color.Lerp(a, b, Hash(ix * 2 + (upper ? 1 : 0), iy));
                    float e = Mathf.Min(Mathf.Min(fx, fy), Mathf.Min(1f - fx, 1f - fy));
                    e = Mathf.Min(e, Mathf.Abs(1f - fx - fy) * 0.7071f) * cell * 0.87f;
                    return Color.Lerp(col, c, Cover(e - 0.5f) * 0.55f);
                }
                case Motif.Carbon:
                {
                    // Carbon fibre (a woven checker of glossy strands) with one bold racing slash across the picture.
                    int ix = Mathf.FloorToInt(q.x), iy = Mathf.FloorToInt(q.y);
                    bool across = ((ix + iy) & 1) == 0;
                    float f = across ? Frac(q.y) : Frac(q.x);
                    float gloss = Mathf.Sin(f * Mathf.PI);
                    Color col = Color.Lerp(a, b, gloss * gloss);
                    col = Color.Lerp(col, b * 1.5f, Mathf.Pow(gloss, 8f) * 0.35f);
                    float slash = Mathf.Abs((u - 0.5f) * 0.8f - (v - 0.5f)) - 0.11f;       // a diagonal band, in picture units
                    col = Color.Lerp(col, c, Mathf.Clamp01(0.5f - slash * 220f));
                    float trim = Mathf.Abs(slash - 0.035f) * 220f - 1.1f;                    // a thin stripe beside it
                    return Color.Lerp(col, Color.Lerp(c, Color.white, 0.5f), Cover(trim) * 0.9f);
                }
                case Motif.Shards:
                {
                    // Cracked ice: cells of frozen glass split by glowing cracks.
                    int ix = Mathf.FloorToInt(q.x), iy = Mathf.FloorToInt(q.y);
                    float f1 = 9f, f2 = 9f;
                    int owner = 0;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int cx = ix + ox, cy = iy + oy;
                            Vector2 pt = new Vector2(cx + 0.15f + Hash(cx, cy) * 0.7f, cy + 0.15f + Hash(cy + 13, cx) * 0.7f);
                            float d = (q - pt).magnitude;
                            if (d < f1) { f2 = f1; f1 = d; owner = cx * 31 + cy; }
                            else if (d < f2) f2 = d;
                        }
                    float edge = (f2 - f1) * cell;
                    Color col = Color.Lerp(a, Color.Lerp(a, b, 0.35f), Hash(owner, 5) * 0.8f + v * 0.3f);
                    col = Color.Lerp(col, b, Mathf.Exp(-edge * 0.35f) * 0.75f);
                    return Color.Lerp(col, c, Cover(edge - 0.9f));
                }
                case Motif.Hazard:
                {
                    // Warning signs: a three-lobed hazard symbol in each repeat over faint warning stripes.
                    Color col = Frac((q.x + q.y) * 1.5f) < 0.5f ? Color.Lerp(a, c, 0.08f) : a;
                    Vector2 l = Local(q, true);
                    float d = float.MaxValue;
                    for (int i = 0; i < 3; i++)
                    {
                        float ang = Mathf.PI * 0.5f + i * Mathf.PI * 2f / 3f;
                        Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                        float lobe = (l - dir * 0.12f).magnitude - 0.13f;
                        float cut = 0.075f - (l - dir * 0.165f).magnitude;                        // the hollow in each lobe
                        d = Mathf.Min(d, Mathf.Max(lobe, cut));
                    }
                    d = Mathf.Max(d, 0.045f - l.magnitude);                                       // the hole in the middle
                    d = Mathf.Min(d, Mathf.Abs(l.magnitude - 0.13f) - 0.018f);                    // the ring through the lobes
                    col = Color.Lerp(col, b * 0.5f, Mathf.Clamp01(0.12f - d) * 2f);              // a soft glow
                    return Color.Lerp(col, b, Cover(d * cell));
                }
                case Motif.Bombs:
                {
                    // Cartoon bombs with fizzing fuses (the sparks flicker when animated), on paint-spattered card.
                    Color col = Color.Lerp(a * 0.92f, a * 1.05f, Fbm(q * 0.8f));
                    Vector2 l = EmojiArt.Rotate(Local(q, true), (Mathf.FloorToInt(q.y) & 1) == 0 ? -14f : 14f);
                    float body = (l - new Vector2(0f, -0.05f)).magnitude - 0.19f;
                    float cap = EmojiArt.Box(l - new Vector2(0.09f, 0.13f), new Vector2(0.045f, 0.03f), 0.01f);
                    float fuse = EmojiArt.Segment(l, new Vector2(0.11f, 0.16f), new Vector2(0.17f, 0.25f)) - 0.018f;
                    col = Color.Lerp(col, b * 0.6f, Cover((body - 0.02f) * cell) * 0.35f);       // a shadow
                    col = Color.Lerp(col, b, Cover(Mathf.Min(body, cap) * cell));
                    col = Color.Lerp(col, Color.Lerp(b, Color.white, 0.55f),
                        Cover(((l - new Vector2(-0.07f, 0.02f)).magnitude - 0.05f) * cell) * 0.8f); // shine
                    col = Color.Lerp(col, new Color(0.85f, 0.72f, 0.5f), Cover(fuse * cell));
                    float fizz = loopT < 0f ? 1f : 0.55f + 0.45f * Mathf.Sin((loopT * 2f + Hash(Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y))) * Mathf.PI * 2f);
                    Vector2 sp = l - new Vector2(0.18f, 0.27f);
                    float spark = EmojiArt.Polygon(sp / (0.07f + 0.03f * fizz), EmojiArt.Star) * (0.07f + 0.03f * fizz);
                    col = Color.Lerp(col, c, Cover(spark * cell));
                    return Color.Lerp(col, Color.Lerp(c, Color.white, 0.7f), Cover((sp.magnitude - 0.025f) * cell) * fizz);
                }
                case Motif.Splats:
                {
                    // Paint bombs: splats of two colours with spatter and a drip, on grungy card.
                    Color col = Color.Lerp(a * 0.85f, a * 1.1f, Fbm(q * 1.3f));
                    int iy = Mathf.FloorToInt(q.y);
                    int ix = Mathf.FloorToInt(q.x + ((iy & 1) == 1 ? 0.5f : 0f));
                    Vector2 l = Local(q, true);
                    float h = Hash(ix, iy);
                    float r = 0.13f + h * 0.07f;
                    float d = l.magnitude - r - 0.025f * Mathf.Sin(Mathf.Atan2(l.y, l.x) * 7f + h * 9f);
                    for (int k = 0; k < 6; k++)
                    {
                        float ang = (k + Hash(ix + k, iy)) * Mathf.PI / 3f;
                        Vector2 o = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (r + 0.07f + Hash(iy, ix + k) * 0.06f);
                        d = Mathf.Min(d, (l - o).magnitude - (0.018f + Hash(ix + 3 * k, iy + 1) * 0.02f));
                    }
                    d = Mathf.Min(d, EmojiArt.Box(l - new Vector2(0.03f, -r - 0.05f * h), new Vector2(0.022f, 0.06f + 0.05f * h), 0.022f)); // the drip
                    return Color.Lerp(col, h < 0.5f ? b : c, Cover(d * cell));
                }
                case Motif.Leaves:
                {
                    // Healing leaves drifting on a soft glow, with tiny motes of light.
                    Color col = Color.Lerp(a, Color.Lerp(a, b, 0.35f), v);
                    col += Sparkles(q * 1.3f + new Vector2(0.4f, 0.1f), c * 0.9f, 0.3f, 0.08f, tw);
                    int iy = Mathf.FloorToInt(q.y);
                    int ix = Mathf.FloorToInt(q.x + ((iy & 1) == 1 ? 0.5f : 0f));
                    Vector2 l = EmojiArt.Rotate(Local(q, true), 20f + Hash(ix, iy) * 120f);
                    float leaf = Mathf.Max((l - new Vector2(0f, 0.15f)).magnitude, (l + new Vector2(0f, 0.15f)).magnitude) - 0.3f; // two arcs meeting at points
                    Color leafCol = Color.Lerp(b, Color.Lerp(b, c, 0.4f), Mathf.Clamp01(l.x * 2f + 0.5f));
                    col = Color.Lerp(col, b * 0.6f, Mathf.Clamp01(0.08f - leaf) * 3f * 0.4f);        // a soft green glow
                    col = Color.Lerp(col, leafCol, Cover(leaf * cell));
                    float vein = Mathf.Abs(l.y) - 0.008f;                                          // the leaf lies along x
                    return Color.Lerp(col, c, Cover(vein * cell) * Cover(leaf * cell) * 0.6f * Mathf.Clamp01((0.24f - Mathf.Abs(l.x)) * 6f));
                }
                case Motif.Smoke:
                {
                    // Drifting smoke that curls round on itself (a seamless loop when animated).
                    Vector2 swirl = LoopCircle(0.55f);
                    float n = Fbm(q * 0.45f + swirl);
                    float n2 = Fbm(q * 0.9f + new Vector2(3.3f, 1.7f) - swirl * 0.8f);
                    Color col = Color.Lerp(a, b, Smooth(0.3f, 0.78f, n));
                    col = Color.Lerp(col, c, Smooth(0.6f, 0.74f, n2) * 0.35f);
                    return Color.Lerp(col, c, Smooth(0.7f, 0.76f, n) * 0.25f);
                }
                case Motif.Wind:
                {
                    // Gusts: long tapered streaks of wind sweeping across (they repeat every 4 cells sideways).
                    Color col = Color.Lerp(a, a * 1.45f, v);
                    for (int k = 0; k < 3; k++)
                    {
                        float y = q.y + 0.22f * Mathf.Sin(q.x * Mathf.PI * 0.5f + k * 2.1f);
                        int row = Mathf.FloorToInt(y + k * 0.37f);
                        float f = Frac(y + k * 0.37f);
                        float along = Frac(q.x * 0.25f + Hash(row, k) );
                        if (along > 0.6f) continue;
                        float taper = Mathf.Sin(along / 0.6f * Mathf.PI);
                        float d = (Mathf.Abs(f - 0.5f) * cell) - 1.6f * taper;
                        col = Color.Lerp(col, k == 1 ? c : b, Cover(d) * taper);
                    }
                    return col;
                }
                case Motif.Mermaid:
                    return Mermaid(s, q, cell);
                case Motif.Cowboy: return Cowboy(s, q, cell);
                case Motif.Rodeo: return Rodeo(s, q, cell, v);
                case Motif.Melody: return Melody(s, q, cell);
                case Motif.Keyboard: return Keyboard(s, q, cell, u, v);
                case Motif.Stadium: return Stadium(s, q, cell);
                case Motif.Pitch: return Pitch(s, q * cell);
                case Motif.Scarf: return Scarf(s, u, v);
                case Motif.Outrun: return Outrun(s, q, cell);
                case Motif.Vapor: return Vapor(s, q, cell);
                case Motif.Koi: return Koi(s, q, cell);
                case Motif.Magician: return Magician(s, q, cell);
                case Motif.Cogs: return Cogs(s, q, cell);
                case Motif.Rain: return Rain(s, q, cell);
                case Motif.Veins: return Veins(s, q, cell);
                case Motif.Kraken: return Kraken(s, q, cell);
                case Motif.Origami: return Origami(s, q, cell);
                case Motif.GhostTrain: return GhostTrain(s, q, cell);
                case Motif.GoldSeal: return GoldSeal(s, q, cell);
                case Motif.HeartsRise: return HeartsRise(s, q, cell);
                case Motif.Silk: return Silk(s, q, cell);
                case Motif.MirrorBall: return MirrorBall(s, q, cell);
                case Motif.Spiral: return Spiral(s, q, cell);
                case Motif.FireWall: return FireWall(s, q, cell);
                case Motif.GreatButterfly: return GreatButterfly(s, q, cell);
                case Motif.RingedWorld: return RingedWorld(s, q, cell);
                case Motif.MoonLake: return MoonLake(s, q, cell);
                case Motif.EnchantedWood: return EnchantedWood(s, q, cell);
                case Motif.IceStar: return IceStar(s, q, cell);
                case Motif.GreatSun: return GreatSun(s, q, cell);
                case Motif.Storm: return Storm(s, q, cell);
                case Motif.Fireworks: return Fireworks(s, q, cell);
                case Motif.Heartbeat: return Heartbeat(s, q, cell);
                case Motif.Lantern: return Lantern(s, q, cell);
                case Motif.SnowyWood: return SnowyWood(s, q, cell);
                case Motif.Satin: return Satin(s, q, cell);
                case Motif.MilkyWay: return MilkyWay(s, q, cell);
                case Motif.DrakeHide: return DrakeHide(s, q, cell);
                case Motif.Chip: return Chip(s, q, cell);
                case Motif.LaserHall: return LaserHall(s, q, cell);
                case Motif.EnergyDome: return EnergyDome(s, q, cell);
                case Motif.BrokenPane: return BrokenPane(s, q, cell);
                case Motif.GoldPot: return GoldPot(s, q, cell);
                case Motif.PaintedEgg: return PaintedEgg(s, q, cell);
                case Motif.BigLolly: return BigLolly(s, q, cell);
                case Motif.SeaSunset: return SeaSunset(s, q, cell);
                case Motif.UnderSea: return UnderSea(s, q, cell);
                case Motif.PineRidge: return PineRidge(s, q, cell);
                case Motif.NeonTubes: return NeonTubes(s, q, cell);
                case Motif.Confetti: return Confetti(s, q, cell);
                case Motif.Sparklers: return Sparklers(s, q, cell);
                case Motif.GreatEye: return GreatEye(s, q, cell);
                case Motif.Cobwebs: return Cobwebs(s, q, cell);
                case Motif.Candy: return Candy(s, q, cell);
                case Motif.Pyramids: return Pyramids(s, q, cell);
                case Motif.DragonEye: return DragonEye(s, q, cell);
                case Motif.Hole: return Hole(s, q, cell);
                case Motif.AuroraWings: return AuroraWings(s, q, cell);
                case Motif.Barn: return Barn(s, q, cell);
                case Motif.Stage: return Stage(s, q, cell);
                case Motif.Garden: return Garden(s, q, cell);
                case Motif.Folk: return Folk(s, q, cell);
                case Motif.Kitchen: return Kitchen(s, q, cell);
                case Motif.TailScales:
                {
                    // Mermaid-tail scales: rounded scales with gold rims, a sheen of colour rolling across them and a few glints.
                    float T = loopT < 0f ? 0f : loopT;
                    float w = T * Mathf.PI * 2f;
                    Vector2 l = Local(new Vector2(q.x, q.y * 1.4f), true);
                    const float R = 0.62f;
                    float dd = (l - new Vector2(0f, -0.5f)).magnitude;
                    if (dd >= R) dd = (l - new Vector2(l.x < 0f ? -0.5f : 0.5f, 0.5f)).magnitude;
                    Color col = Color.Lerp(b, a, Smooth(0.05f, 1f, dd / R));
                    float sheen = 0.5f + 0.5f * Mathf.Sin(w - q.x * 0.55f - q.y * 0.35f);
                    Color irid = Color.Lerp(Color.Lerp(b, new Color(0.62f, 0.5f, 0.95f), 0.45f), Color.Lerp(b, c, 0.55f), sheen);
                    col = Color.Lerp(col, irid * 1.15f, Mathf.Pow(sheen, 3f) * 0.55f * (1f - Mathf.Clamp01(dd / R)));
                    col = Color.Lerp(col, c, Cover((Mathf.Abs(dd - R) * cell) - 0.8f) * 0.85f);
                    return col + Sparkles(q * 1.2f + new Vector2(0.21f, 0.63f), Color.white, 0.18f, 0.07f, loopT < 0f ? 0f : T);
                }
                default: // butterflies
                {
                    Vector2 l = EmojiArt.Rotate(Local(q, true), (Mathf.FloorToInt(q.y) & 1) == 0 ? 15f : -15f);
                    Vector2 m = new Vector2(Mathf.Abs(l.x), l.y);
                    float wings = Mathf.Min((m - new Vector2(0.13f, 0.08f)).magnitude - 0.13f, (m - new Vector2(0.1f, -0.11f)).magnitude - 0.09f);
                    Color col = Color.Lerp(a, b, Cover(wings * cell));
                    return Color.Lerp(col, c, Cover((EmojiArt.Segment(l, new Vector2(0f, -0.16f), new Vector2(0f, 0.16f)) - 0.025f) * cell));
                }
            }
        }


        // Syrenka: the mermaid with sword and shield

        private static readonly Color Pearl = new Color(0.97f, 0.9f, 0.84f);
        private static readonly Color Crimson = new Color(0.78f, 0.1f, 0.16f);

        // A mermaid rising from the waves with a raised sword and a round shield (an original design in the spirit of Warsaw's mermaid).
        private static Color Mermaid(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = loopT < 0f ? 0f : loopT;
            float w = T * Mathf.PI * 2f;
            float sway = Mathf.Sin(w);

            // The sea: deep at the bottom, lighter up towards the surface, with soft rays of light.
            Color col = Color.Lerp(a, Color.Lerp(a, b, 0.5f), Mathf.Clamp01(0.45f + l.y * 0.3f));
            float ray = Mathf.Sin(l.x * 2.6f + l.y * 0.8f + sway * 0.2f) * Mathf.Sin(l.x * 4.7f - l.y * 0.5f + 1.3f);
            col = Color.Lerp(col, Color.Lerp(b, Color.white, 0.45f), Mathf.Clamp01(ray - 0.3f) * 0.3f * Mathf.Clamp01(l.y * 0.4f + 0.7f));

            // Rising bubbles: streams in columns (each loop moves them two rows, and the pattern repeats every two rows).
            {
                const float k = 3.2f;
                int bx = Mathf.FloorToInt(l.x * k);
                Vector2 bq = new Vector2(l.x * k, l.y * k - T * 2f + Hash(bx, 77) * 2f);   // each column at its own height
                int by = Mathf.FloorToInt(bq.y);
                float h = Hash(bx + 41, (by & 1) + 17);
                if (h < 0.3f)
                {
                    Vector2 centre = new Vector2(bx + 0.25f + 0.5f * Hash((by & 1) + 3, bx) + 0.07f * Mathf.Sin(w + h * 20f), by + 0.5f);
                    float r = 0.06f + 0.08f * Hash(bx + 7, (by & 1));
                    Vector2 d = bq - centre;
                    float ppu = cell / k;
                    col = Color.Lerp(col, Color.Lerp(b, Color.white, 0.55f), Cover(Mathf.Abs(d.magnitude - r) * ppu - 0.5f) * 0.5f);
                    col = Color.Lerp(col, Color.white, Cover(((d - new Vector2(-r * 0.4f, r * 0.4f)).magnitude - r * 0.22f) * ppu) * 0.75f);
                }
            }

            // The figure (distances in cells; drawn back to front, each part with a fine dark edge).
            Vector2 sword = new Vector2(-0.33f, 0.94f).normalized;
            Vector2 hand = new Vector2(0.25f, 0.8f);
            Vector2 tip = hand + sword * 0.46f;
            Vector2 fin = new Vector2(0.1f + 0.03f * sway, -0.86f);

            float hair = Mathf.Min(Mathf.Min(
                Seg(l, new Vector2(0.01f, 0.7f), new Vector2(-0.13f, 0.5f)) - 0.085f,
                Seg(l, new Vector2(-0.05f, 0.64f), new Vector2(-0.19f + 0.02f * sway, 0.36f)) - 0.06f),
                Seg(l, new Vector2(-0.12f, 0.46f), new Vector2(-0.23f + 0.035f * sway, 0.24f)) - 0.038f);

            float tail = 9f, along = 0f;
            Vector2 prev = Bezier(new Vector2(0f, 0.08f), new Vector2(-0.34f, -0.28f), new Vector2(0.36f, -0.5f), fin, 0f);
            for (int i = 1; i <= 14; i++)
            {
                float st = i / 14f;
                Vector2 cur = Bezier(new Vector2(0f, 0.08f), new Vector2(-0.34f, -0.28f), new Vector2(0.36f, -0.5f), fin, st);
                float d = Seg(l, prev, cur) - Mathf.Lerp(0.105f, 0.035f, st);
                if (d < tail) { tail = d; along = st; }
                prev = cur;
            }
            Vector2 fl = EmojiArt.Rotate(l - (fin + new Vector2(-0.1f, -0.07f)), 35f + 6f * sway);
            Vector2 fr = EmojiArt.Rotate(l - (fin + new Vector2(0.1f, -0.06f)), -30f + 6f * sway);
            float finD = Mathf.Min(Ellipse(fl, new Vector2(0.14f, 0.055f)), Ellipse(fr, new Vector2(0.14f, 0.055f)));

            float body = Mathf.Min(Mathf.Min(
                Seg(l, new Vector2(0f, 0.4f), new Vector2(0f, 0.24f)) - 0.11f,
                Seg(l, new Vector2(0f, 0.24f), new Vector2(0f, 0.07f)) - 0.088f),
                Seg(l, new Vector2(-0.11f, 0.41f), new Vector2(0.11f, 0.41f)) - 0.05f);
            body = Mathf.Min(body, Seg(l, new Vector2(0.01f, 0.52f), new Vector2(0.01f, 0.42f)) - 0.04f);       // neck
            float head = (l - new Vector2(0.02f, 0.62f)).magnitude - 0.11f;
            float shieldArm = Seg(l, new Vector2(-0.1f, 0.41f), new Vector2(-0.26f, 0.3f)) - 0.038f;
            float swordArm = Mathf.Min(
                Seg(l, new Vector2(0.1f, 0.42f), new Vector2(0.27f, 0.56f)) - 0.04f,
                Seg(l, new Vector2(0.27f, 0.56f), hand) - 0.034f);
            swordArm = Mathf.Min(swordArm, (l - hand).magnitude - 0.042f);

            Vector2 guardAt = hand + sword * 0.06f, across = new Vector2(sword.y, -sword.x);
            float blade = Seg(l, guardAt, tip) - Mathf.Lerp(0.026f, 0.006f, Mathf.Clamp01(Vector2.Dot(l - guardAt, sword) / 0.4f));
            float guard = Seg(l, guardAt - across * 0.085f, guardAt + across * 0.085f) - 0.017f;
            float pommel = (l - (hand - sword * 0.06f)).magnitude - 0.026f;
            Vector2 shieldAt = new Vector2(-0.3f, 0.24f);
            float shield = (l - shieldAt).magnitude - 0.19f;

            float all = Mathf.Min(Mathf.Min(Mathf.Min(hair, tail), Mathf.Min(finD, body)), Mathf.Min(Mathf.Min(head, shieldArm), Mathf.Min(swordArm, shield)));
            all = Mathf.Min(all, Mathf.Min(blade, Mathf.Min(guard, pommel)));

            // A soft golden glow round her, breathing with the loop.
            col = Color.Lerp(col, c * 0.75f, Mathf.Clamp01(1f - Mathf.Max(0f, all) / 0.22f) * (0.32f + 0.1f * sway));

            Color edge = Color.Lerp(a, Color.black, 0.5f);
            Color hairCol = Color.Lerp(c, new Color(0.55f, 0.32f, 0.12f), 0.35f);
            col = Part(col, hair, hairCol * (0.85f + 0.2f * Mathf.Clamp01(-l.x * 2f)), edge, cell);

            // The tail: teal-silver scales that turn gold towards the fin, catching the light.
            Vector2 sq = Local(new Vector2(l.x * 17f, l.y * 24f), true);
            float scale = Mathf.Abs((sq - new Vector2(0f, -0.5f)).magnitude - 0.6f);
            Color tailCol = Color.Lerp(Color.Lerp(b, Color.white, 0.25f), Color.Lerp(b, c, 0.6f), Smooth(0.35f, 1f, along));
            tailCol = Color.Lerp(tailCol, tailCol * 0.62f, Cover(scale * cell / 17f - 0.6f) * 0.7f);
            tailCol = Color.Lerp(tailCol, Color.white, Mathf.Pow(0.5f + 0.5f * Mathf.Sin(w - along * 6f), 6f) * 0.35f);
            col = Part(col, tail, tailCol, edge, cell);
            float rib = Mathf.Abs(Frac(Mathf.Atan2(l.y - fin.y, l.x - fin.x) * 3.2f) - 0.5f);
            col = Part(col, finD, Color.Lerp(Color.Lerp(b, c, 0.5f), Color.Lerp(c, Color.white, 0.3f), rib * 1.4f), edge, cell);

            Color skin = Pearl * (0.86f + 0.14f * Mathf.Clamp01(0.5f - l.x * 1.5f + (l.y - 0.4f)));
            col = Part(col, shieldArm, skin, edge, cell);
            col = Part(col, body, skin, edge, cell);
            col = Part(col, head, skin, edge, cell);
            col = Color.Lerp(col, new Color(0.15f, 0.1f, 0.12f), Cover((Ellipse(l - new Vector2(0.07f, 0.615f), new Vector2(0.016f, 0.011f))) * cell));   // her eye, looking up at the sword
            col = Part(col, Mathf.Max(head + 0.004f, 0.61f - l.y + 0.45f * (l.x - 0.02f)), hairCol, edge, cell, 0.4f); // hair over the top of the head
            col = Part(col, swordArm, skin, edge, cell);

            // The sword (gold hilt, bright blade) with a glint at the tip.
            Color gold = Color.Lerp(c, Color.white, 0.15f);
            col = Part(col, blade, Color.Lerp(new Color(0.86f, 0.9f, 0.95f), Color.white, Mathf.Clamp01(Vector2.Dot(l - guardAt, across) * 40f + 0.5f)), edge, cell);
            col = Part(col, guard, gold, edge, cell);
            col = Part(col, pommel, gold, edge, cell);

            // The shield: a red field, a gold rim and boss.
            float rimIn = (l - shieldAt).magnitude - 0.15f;
            Color field = Crimson * (0.85f + 0.3f * Mathf.Clamp01(0.5f - (l - shieldAt).x * 2f + (l - shieldAt).y * 2f));
            col = Part(col, shield, gold, edge, cell);
            col = Color.Lerp(col, field, Cover(rimIn * cell));
            col = Color.Lerp(col, Color.Lerp(c, Color.white, 0.4f), Cover(((l - shieldAt - new Vector2(-0.015f, 0.015f)).magnitude - 0.045f) * cell));

            float glint = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(w * 2f), 5f);
            if (loopT < 0f) glint = 0.35f;
            Vector2 gd = l - tip;
            float star = Mathf.Clamp01(1f - Mathf.Abs(gd.x) / 0.09f) * Mathf.Clamp01(1f - Mathf.Abs(gd.y) * cell / 1.6f)
                       + Mathf.Clamp01(1f - Mathf.Abs(gd.y) / 0.09f) * Mathf.Clamp01(1f - Mathf.Abs(gd.x) * cell / 1.6f)
                       + Mathf.Clamp01(1f - gd.magnitude / 0.035f);
            col = Color.Lerp(col, Color.white, Mathf.Clamp01(star) * glint);

            // The waves she rises from, rolling across the bottom, in front of the end of her tail.
            float waveY = -0.98f + 0.05f * Mathf.Sin(l.x * 6.5f + w) + 0.025f * Mathf.Sin(l.x * 13f - w * 2f);
            float wd = (l.y - waveY) * cell;
            if (wd < 2f)
            {
                Color water = Color.Lerp(Color.Lerp(b, a, 0.25f), a, Mathf.Clamp01((waveY - l.y) * 1.2f));
                water = Color.Lerp(water, Color.Lerp(b, Color.white, 0.4f), Mathf.Clamp01(Mathf.Sin(l.x * 9f - w + l.y * 20f) - 0.75f) * 0.8f);
                col = Color.Lerp(col, water, Cover(wd));
                col = Color.Lerp(col, Color.Lerp(b, Color.white, 0.75f), Cover(Mathf.Abs(wd) - 1.3f) * 0.9f);   // foam on the crest
            }
            return col;
        }

        // Wild West: the lasso rider at sunset

        private static readonly Color Bandana = new Color(0.72f, 0.12f, 0.10f);

        // A cowboy spinning a lasso at sunset, with mesas, cacti and a rolling tumbleweed (a seamless loop when animated).
        private static Color Cowboy(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = loopT < 0f ? 0f : loopT;
            float w = T * Mathf.PI * 2f;
            float sway = Mathf.Sin(w);
            const float horizon = -0.5f;

            // The sky, the first stars and the big banded sun.
            float up = Mathf.Clamp01((l.y - horizon) / 1.85f);
            Color col = Color.Lerp(Color.Lerp(b, c, 0.45f), Color.Lerp(b, a, 0.45f), Smooth(0f, 0.5f, up));
            col = Color.Lerp(col, a, Smooth(0.4f, 1f, up));
            col += Sparkles(l * 3.1f + new Vector2(0.3f, 0.1f), Color.white, 0.22f, 0.09f, loopT < 0f ? 0f : T) * Smooth(0.5f, 0.95f, up);
            Vector2 sun = new Vector2(0f, 0.02f);
            float sd = (l - sun).magnitude;
            col = Color.Lerp(col, c, Mathf.Exp(-Mathf.Max(0f, sd - 0.56f) * 3.4f) * (0.55f + 0.06f * sway));
            float band = (l.y - sun.y + 0.5f) * 8f;
            float gap = l.y < sun.y + 0.12f ? Mathf.Abs(Frac(band) - 0.5f) - 0.5f + 0.24f * Mathf.Clamp01((sun.y + 0.12f - l.y) * 1.6f) : -1f;
            Color disc = Color.Lerp(Color.Lerp(b, c, 0.5f), Color.Lerp(c, Color.white, 0.45f), Mathf.Clamp01((l.y - sun.y) * 0.9f + 0.5f));
            col = Color.Lerp(col, disc, Cover((sd - 0.56f) * cell) * (1f - Cover(-gap / 8f * cell)));

            // Flat-topped mesas along the horizon, two rows deep.
            for (int layer = 0; layer < 2; layer++)
            {
                float period = layer == 0 ? 1.15f : 1.7f;
                float mx = l.x + (layer == 0 ? 0.35f : 0.9f);
                int mi = Mathf.FloorToInt(mx / period);
                float m = Frac(mx / period) - 0.5f;
                float half = 0.2f + 0.14f * Hash(mi + 3, layer + 11), tall = (layer == 0 ? 0.3f : 0.2f) + 0.14f * Hash(mi + 9, layer + 5);
                float rise = 1f - Smooth(half * 0.72f, half * 1.25f, Mathf.Abs(m));
                float step = 0.14f * (1f - Smooth(half * 1.1f, half * 2f, Mathf.Abs(m)));
                float top = horizon + Mathf.Max(tall * rise, step) + 0.012f * (Noise(new Vector2(l.x * 14f, layer * 7f)) - 0.5f);
                Color rock = Color.Lerp(Color.Lerp(b, a, layer == 0 ? 0.42f : 0.66f), c, 0.14f * Mathf.Clamp01(1f - Mathf.Abs(Frac((l.y + 0.02f * Noise(l * 9f)) * 13f) - 0.5f) * 3f));
                col = Color.Lerp(col, rock, Cover((l.y - top) * cell));
            }

            // The desert floor with long ripples of sand.
            float dune = horizon - 0.06f + 0.03f * Mathf.Sin(l.x * 2.3f + 0.6f);
            if ((l.y - dune) * cell < 1f)
            {
                float down = Mathf.Clamp01((dune - l.y) / 0.9f);
                Color sand = Color.Lerp(Color.Lerp(b, a, 0.3f), Color.Lerp(a, Color.black, 0.35f), Smooth(0f, 0.9f, down));
                sand = Color.Lerp(sand, Color.Lerp(b, c, 0.4f), Mathf.Clamp01(Mathf.Sin(l.y * 46f + Mathf.Sin(l.x * 5f) * 1.6f) - 0.55f) * 0.5f * (1f - down));
                col = Color.Lerp(col, sand, Cover((l.y - dune) * cell));
            }

            // Tall cacti either side (and on across the table).
            Color night = Color.Lerp(a, Color.black, 0.45f), rim = Color.Lerp(b, c, 0.55f);
            {
                const float period = 1.4f;
                int ci = Mathf.FloorToInt(l.x / period);
                float k = 0.82f + 0.36f * Hash(ci + 21, 4);
                float side = (ci & 1) == 0 ? 1f : -1f;
                Vector2 p = (l - new Vector2((ci + 0.5f) * period, -0.8f + 0.12f * Hash(ci + 2, 8))) / k;
                p.x *= side;
                float d = Seg(p, Vector2.zero, new Vector2(0f, 0.66f)) - 0.07f;
                d = Mathf.Min(d, Mathf.Min(Seg(p, new Vector2(0f, 0.24f), new Vector2(0.2f, 0.28f)) - 0.045f, Seg(p, new Vector2(0.2f, 0.28f), new Vector2(0.2f, 0.5f)) - 0.048f));
                d = Mathf.Min(d, Mathf.Min(Seg(p, new Vector2(0f, 0.36f), new Vector2(-0.17f, 0.38f)) - 0.04f, Seg(p, new Vector2(-0.17f, 0.38f), new Vector2(-0.17f, 0.54f)) - 0.043f));
                Color cactus = Color.Lerp(new Color(0.13f, 0.24f, 0.15f), night, 0.35f);
                cactus = Color.Lerp(cactus, cactus * 1.7f, Mathf.Clamp01(Mathf.Sin(p.x * 95f) - 0.3f) * 0.6f);
                col = Color.Lerp(col, cactus, Cover(d * k * cell));
                col = Color.Lerp(col, rim, Cover(Mathf.Abs(d * k * cell + 0.9f) - 0.7f) * 0.65f * Mathf.Clamp01(0.6f - p.x * side * Mathf.Sign((ci + 0.5f)) * 5f));
            }

            // The rider's lasso: a loop of rope turning overhead, with a bright knot running round it.
            Vector2 hand = new Vector2(0.33f + 0.012f * sway, 0.44f);
            Vector2 ringAt = new Vector2(0.06f + 0.03f * Mathf.Cos(w), 0.93f);
            Vector2 rp = EmojiArt.Rotate(l - ringAt, 8f * sway - 6f);
            Vector2 radii = new Vector2(0.5f, 0.15f + 0.02f * Mathf.Cos(w));
            float oval = Mathf.Abs(new Vector2(rp.x / radii.x, rp.y / radii.y).magnitude - 1f);
            float slope = new Vector2(rp.x / (radii.x * radii.x), rp.y / (radii.y * radii.y)).magnitude / Mathf.Max(0.001f, new Vector2(rp.x / radii.x, rp.y / radii.y).magnitude);
            float rope = Mathf.Min(oval / Mathf.Max(0.5f, slope), Seg(l, hand, ringAt + EmojiArt.Rotate(new Vector2(radii.x * 0.62f, -radii.y * 0.78f), -(8f * sway - 6f)))) - 0.014f;
            float twist = 0.7f + 0.3f * Mathf.Sin((l.x + l.y) * 90f - w * 4f);
            col = Color.Lerp(col, night, Cover((rope - 0.009f) * cell) * 0.8f);
            col = Color.Lerp(col, Color.Lerp(c, Color.white, 0.35f) * twist, Cover(rope * cell));
            float knotA = -w;
            Vector2 knot = new Vector2(Mathf.Cos(knotA) * radii.x, Mathf.Sin(knotA) * radii.y);
            col = Color.Lerp(col, Color.white, Cover(((rp - knot).magnitude - 0.024f) * cell) * 0.9f);

            // The cowboy, back to front: boots and legs, the raised arm, the poncho, bandana, face and hat.
            float legs = Mathf.Min(Seg(l, new Vector2(-0.08f, -0.36f), new Vector2(-0.13f, -0.8f)), Seg(l, new Vector2(0.08f, -0.36f), new Vector2(0.14f, -0.8f))) - 0.052f;
            float boots = Mathf.Min(Ellipse(l - new Vector2(-0.175f, -0.83f), new Vector2(0.1f, 0.036f)), Ellipse(l - new Vector2(0.185f, -0.83f), new Vector2(0.1f, 0.036f)));
            float arm = Mathf.Min(Seg(l, new Vector2(0.12f, 0.08f), new Vector2(0.31f, 0.17f)) - 0.048f, Seg(l, new Vector2(0.31f, 0.17f), hand) - 0.038f);
            float shadow = Ellipse(l - new Vector2(0.02f, -0.86f), new Vector2(0.42f, 0.045f));
            col = Color.Lerp(col, Color.Lerp(a, Color.black, 0.6f), Mathf.Clamp01(0.5f - shadow * 12f) * 0.7f);
            Color denim = Color.Lerp(new Color(0.16f, 0.2f, 0.36f), night, 0.35f), hide = new Color(0.36f, 0.19f, 0.09f);
            col = Part(col, legs, denim, night, cell);
            col = Part(col, boots, hide, night, cell);
            col = Part(col, arm, Color.Lerp(hide, c, 0.18f), night, cell);
            col = Part(col, (l - hand).magnitude - 0.045f, new Color(0.82f, 0.56f, 0.38f), night, cell);

            float hem = 0.02f * sway;
            float poncho = EmojiArt.Polygon(l, new[] { new Vector2(-0.12f, 0.17f), new Vector2(0.12f, 0.17f), new Vector2(0.24f, 0.02f), new Vector2(0.33f + hem, -0.36f), new Vector2(0f, -0.48f), new Vector2(-0.33f + hem, -0.36f), new Vector2(-0.24f, 0.02f) }) - 0.02f;
            float fold = l.y + Mathf.Abs(l.x) * 0.36f;
            Color cloth = Color.Lerp(Bandana, night, 0.25f + 0.25f * Mathf.Clamp01(l.x * 2f + 0.3f));
            float zig = Mathf.Abs(Frac(l.x * 9f) - 0.5f) * 0.055f;
            cloth = Color.Lerp(cloth, Color.Lerp(c, Color.white, 0.2f), Cover((Mathf.Abs(fold + 0.23f - zig) - 0.02f) * cell));
            cloth = Color.Lerp(cloth, new Color(0.12f, 0.42f, 0.42f), Cover((Mathf.Abs(fold + 0.32f) - 0.022f) * cell));
            cloth = Color.Lerp(cloth, c, Cover((Mathf.Abs(fold + 0.12f) - 0.012f) * cell));
            col = Part(col, poncho, cloth, night, cell);

            col = Part(col, (l - new Vector2(0f, 0.27f)).magnitude - 0.098f, new Color(0.82f, 0.56f, 0.38f), night, cell);
            float scarf = EmojiArt.Polygon(l, new[] { new Vector2(-0.11f, 0.25f), new Vector2(0.11f, 0.25f), new Vector2(0.07f, 0.15f), new Vector2(0f, 0.07f), new Vector2(-0.07f, 0.15f) }) - 0.008f;
            col = Part(col, scarf, Color.Lerp(new Color(0.12f, 0.42f, 0.42f), Color.white, 0.08f), night, cell);

            Vector2 hp = l - new Vector2(0f, 0.345f);
            float brim = Ellipse(new Vector2(hp.x, hp.y - 0.95f * hp.x * hp.x), new Vector2(0.29f, 0.04f));
            float crown = EmojiArt.Polygon(hp, new[] { new Vector2(-0.135f, 0f), new Vector2(0.135f, 0f), new Vector2(0.105f, 0.2f), new Vector2(0.05f, 0.225f), new Vector2(0f, 0.195f), new Vector2(-0.05f, 0.225f), new Vector2(-0.105f, 0.2f) }) - 0.012f;
            Color felt = Color.Lerp(hide, c, 0.3f + 0.2f * Mathf.Clamp01(-hp.x * 3f));
            col = Part(col, crown, felt, night, cell);
            col = Color.Lerp(col, night, Cover(Mathf.Max(crown, Mathf.Abs(hp.y - 0.045f) - 0.02f) * cell));
            col = Part(col, brim, felt * 1.08f, night, cell);
            col = Color.Lerp(col, Color.Lerp(c, Color.white, 0.5f), Cover(EmojiArt.Polygon((hp - new Vector2(0f, 0.047f)) / 0.036f, EmojiArt.Star) * 0.036f * cell));

            // A tumbleweed bowling along in front (once across per loop).
            {
                float tx = Frac((0.62f + T * 3.2f + 1.6f) / 3.2f) * 3.2f - 1.6f;
                Vector2 p = l - new Vector2(tx, -1.02f + 0.07f * Mathf.Abs(Mathf.Sin(w * 2f)));
                float r = p.magnitude;
                if (r < 0.16f)
                {
                    float twig = 9f;
                    for (int i = 0; i < 7; i++)
                    {
                        Vector2 q = EmojiArt.Rotate(p, T * 720f + i * 51f) - new Vector2(0.014f * (i % 3), 0f);
                        twig = Mathf.Min(twig, Mathf.Abs(Ellipse(q, new Vector2(0.125f, 0.035f + 0.018f * (i % 4)))));
                    }
                    col = Color.Lerp(col, night, Cover((r - 0.12f) * cell) * 0.3f);
                    col = Color.Lerp(col, Color.Lerp(hide, c, 0.62f), Cover((twig - 0.006f) * cell) * 0.95f);
                }
            }
            return col;
        }

        // Tooled leather with gold horseshoes and sheriff stars, and a row of stitching top and bottom.
        private static Color Rodeo(ArtStyle s, Vector2 q, float cell, float v)
        {
            Color a = s.a, b = s.b, c = s.c;
            float grain = Fbm(q * 3.2f) * 0.6f + Noise(q * 22f) * 0.4f;
            Color col = Color.Lerp(Color.Lerp(a, b, 0.35f), a * 1.12f, grain);
            Vector2 l = Local(q, true);
            int ix = Mathf.FloorToInt(q.x + ((Mathf.FloorToInt(q.y) & 1) == 1 ? 0.5f : 0f)), iy = Mathf.FloorToInt(q.y);
            bool shoe = ((ix + iy) & 1) == 0;
            float d;
            Color metal = Color.Lerp(c * 0.82f, Color.Lerp(c, Color.white, 0.4f), Mathf.Clamp01(l.y * 1.8f + 0.5f));
            if (shoe)
            {
                d = EmojiArt.Arc(l, new Vector2(0f, 0.01f), 0.2f, 125f, 415f) - 0.058f;
                for (int i = 0; i < 6; i++)
                {
                    float ang = (160f + i * 44f) * Mathf.Deg2Rad;
                    metal = Color.Lerp(metal, b * 0.6f, Cover(((l - new Vector2(Mathf.Cos(ang) * 0.2f, 0.01f + Mathf.Sin(ang) * 0.2f)).magnitude - 0.018f) * cell));
                }
            }
            else
            {
                d = EmojiArt.Polygon(l / 0.25f, EmojiArt.Star) * 0.25f;
                for (int i = 0; i < 5; i++)
                {
                    float ang = (90f + i * 72f) * Mathf.Deg2Rad;
                    d = Mathf.Min(d, (l - new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.25f).magnitude - 0.034f);
                }
                metal = Color.Lerp(metal, b * 0.8f, Cover((Mathf.Abs(l.magnitude - 0.095f) - 0.012f) * cell) * 0.8f);
            }
            col = Color.Lerp(col, b * 0.55f, Mathf.Clamp01(1f - Mathf.Max(0f, d - 0.01f) / 0.05f) * 0.75f);      // pressed into the leather
            col = Color.Lerp(col, metal, Cover(d * cell));
            float row = Mathf.Abs(Mathf.Abs(v - 0.5f) - 0.4f) * 96f;
            float stitch = Mathf.Max(row - 1.3f, (Mathf.Abs(Frac(q.x * cell / 12f) - 0.5f) - 0.3f) * 12f);
            return Color.Lerp(col, Color.Lerp(c, Color.white, 0.45f), Cover(stitch) * 0.9f);
        }

        // Encore: a treble clef on stage, with notes riding the stave over a dancing equaliser and a piano (a seamless loop when animated)
        private static Color Melody(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = loopT < 0f ? 0f : loopT;
            float w = T * Mathf.PI * 2f;
            const float keysTop = -0.9f, space = 0.2f;

            // The dark stage, warm light from below and two swaying spotlights.
            float up = Mathf.Clamp01((l.y - keysTop) / 2.2f);
            Color col = Color.Lerp(Color.Lerp(a, b, 0.42f), a, Smooth(0f, 0.75f, up));
            for (int i = 0; i < 3; i++)
            {
                float from = -0.75f + i * 0.75f + Mathf.Floor(l.x / 2.25f + 0.5f) * 2.25f;
                Vector2 p = l - new Vector2(from, 1.55f);
                float lean = (1 - i) * 0.32f + 0.14f * Mathf.Sin(w + i * 2.1f);
                float beam = Mathf.Abs(p.x + p.y * lean) / (0.06f - p.y * 0.13f);
                Color light = i == 0 ? MusicArt.Colours[0] : i == 1 ? c : MusicArt.Colours[1];
                col += light * (0.2f * Mathf.Exp(-beam * beam * 1.4f) * Smooth(-2.4f, 0.2f, p.y));
            }
            col += Sparkles(l * 2.6f + new Vector2(0.4f, 0.7f), Color.white, 0.3f, 0.08f, loopT < 0f ? 0f : T) * Smooth(0.1f, 0.6f, up);

            // The equaliser: lit blocks, each bar dancing to its own beat.
            {
                const float wide = 0.115f, tall = 0.052f;
                int bar = Mathf.FloorToInt(l.x / wide);
                float bx = (Frac(l.x / wide) - 0.5f) * wide, h = Hash(bar + 41, 7);
                float level = 0.1f + 0.34f * (0.5f + 0.5f * Mathf.Sin(w * (1 + (bar & 1)) + h * 6.28f)) * (0.55f + 0.45f * Hash(bar + 3, 19));
                float by = l.y - keysTop;
                int block = Mathf.FloorToInt(by / tall);
                if (by > 0f && (block + 0.5f) * tall < level)
                {
                    float d = Box(new Vector2(bx, (Frac(by / tall) - 0.5f) * tall), new Vector2(wide * 0.38f, tall * 0.34f), 0.008f);
                    Color lit = Color.Lerp(MusicArt.Colours[0], b, Mathf.Clamp01(block * tall / 0.4f));
                    col = Color.Lerp(col, lit, Cover(d * cell) * 0.8f);
                }
            }

            // The stave flows across, with notes riding along it.
            float Wave(float x) => 0.055f * Mathf.Sin(x * 2.1f + w);
            float gLine = -0.04f;
            float sy = l.y - gLine - Wave(l.x);
            for (int i = -1; i <= 3; i++)
                col = Color.Lerp(col, Color.Lerp(c, Color.white, 0.35f), Cover((Mathf.Abs(sy - i * space) - 0.006f) * cell) * 0.7f);
            {
                const float gap = 0.6f;
                float nx = l.x + T * gap * 2f + 0.28f;
                int n = Mathf.FloorToInt(nx / gap);
                for (int k = 0; k < 2; k++)
                {
                    if (n == 0 && loopT < 0f) { n += Frac(nx / gap) < 0.5f ? -1 : 1; continue; } // still pictures keep the middle clear for the clef
                    int kind = ((n & 1) + 2) % 2;
                    float place = kind == 0 ? 1.5f : 0.5f;
                    float centre = (n + 0.5f) * gap - T * gap * 2f - 0.28f;
                    Vector2 p = (l - new Vector2(centre, gLine + Wave(centre) + place * space + 0.62f * 0.45f)) / 0.45f;
                    float d = MusicArt.Note(p, kind == 0 ? 1 : 2) * 0.45f;
                    Color ink = kind == 0 ? MusicArt.Colours[0] : MusicArt.Colours[1];
                    col += ink * (0.22f * Mathf.Exp(-Mathf.Max(0f, d) * 16f));
                    col = Part(col, d, Color.Lerp(ink, Color.white, 0.2f), a, cell);
                    n += Frac(nx / gap) < 0.5f ? -1 : 1;
                }
            }

            // The golden clef, glowing in the middle.
            {
                Vector2 p = new Vector2(l.x + 0.01f, l.y - gLine - Wave(0f)) / space;
                if (Mathf.Abs(p.x) < 4.5f && p.y > -5f && p.y < 7.5f)
                {
                    float d = MusicArt.Clef(p) * space;
                    col += c * ((0.34f + 0.12f * Mathf.Sin(w)) * Mathf.Exp(-Mathf.Max(0f, d) * 7f));
                    Color gold = Color.Lerp(Color.Lerp(b, c, 0.75f), Color.Lerp(c, Color.white, 0.55f), Mathf.Clamp01(0.5f + p.y * 0.1f - p.x * 0.16f));
                    col = Color.Lerp(col, a * 0.5f, Cover((d - 0.022f) * cell) * 0.85f);
                    col = Color.Lerp(col, gold, Cover(d * cell));
                }
            }

            if (l.y < keysTop + 0.02f) col = PianoKeys(col, l.x, l.y - keysTop, 0.165f, 0.5f, a, b, cell, w);
            return col;
        }

        // A run of piano keys hanging down from y = 0, with a couple lit up as if they're being played.
        private static Color PianoKeys(Color col, float x, float y, float wide, float length, Color dark, Color lit, float cell, float w)
        {
            int key = Mathf.FloorToInt(x / wide);
            float kx = (Frac(x / wide) - 0.5f) * wide;
            float glow = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(w + Hash(key + 13, 5) * 6.28f), 6f) * (Hash(key + 2, 31) < 0.45f ? 1f : 0f);
            Color white = Color.Lerp(new Color(0.97f, 0.95f, 0.92f), new Color(0.78f, 0.75f, 0.8f), Mathf.Clamp01(-y / length));
            white = Color.Lerp(white, Color.Lerp(MusicArt.Colours[((key % 6) + 6) % 6], Color.white, 0.2f), glow * 0.85f);
            col = Color.Lerp(col, dark * 0.55f, Cover(y * cell));
            col = Color.Lerp(col, white, Cover(Mathf.Max(y + 0.035f, Mathf.Abs(kx) - wide * 0.5f + 0.008f) * cell));
            // Black keys sit between the whites, missing after every third and seventh.
            int edge = Mathf.FloorToInt(x / wide + 0.5f), note = ((edge % 7) + 7) % 7;
            if (note != 0 && note != 3)
            {
                float bx = x - edge * wide;
                float d = Mathf.Max(Mathf.Abs(bx) - wide * 0.3f, Mathf.Max(y + 0.035f, -y - length * 0.55f));
                Color black = Color.Lerp(new Color(0.07f, 0.05f, 0.1f), new Color(0.32f, 0.28f, 0.4f), Cover((Mathf.Abs(bx + wide * 0.08f) - wide * 0.08f) * cell) * 0.6f);
                col = Color.Lerp(col, black, Cover(d * cell));
            }
            // A glowing strip where the keys meet the stage.
            return Color.Lerp(col, Color.Lerp(lit, Color.white, 0.3f), Cover((Mathf.Abs(y + 0.018f) - 0.012f) * cell));
        }

        // Encore's banner: a stave of little notes over a piano keyboard, dark behind the name.
        private static Color Keyboard(ArtStyle s, Vector2 q, float cell, float u, float v)
        {
            Color a = s.a, b = s.b, c = s.c;
            Color col = Color.Lerp(Color.Lerp(a, b, 0.5f), a, Smooth(0.2f, 0.9f, v));
            col = Color.Lerp(col, Color.Lerp(a, b, 0.75f), Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 2f) * 0.5f);
            float staff = (v - 0.62f) * 96f - 4f * Mathf.Sin(u * 9f);
            for (int i = -2; i <= 2; i++) col = Color.Lerp(col, c, Cover(Mathf.Abs(staff - i * 9f) - 0.35f) * 0.5f);
            float gap = 46f / cell;
            int n = Mathf.FloorToInt(q.x / gap);
            float centre = (n + 0.5f) * gap;
            float lift = (0.62f * 96f - 48f + 4f * Mathf.Sin(((centre * cell) / 384f + 0.5f) * 9f) + (((n * 5) % 4 + 4) % 4 - 1.5f) * 6f) / cell;
            Vector2 p = new Vector2((q.x - centre) * cell, (q.y - lift) * cell) / 17f;
            float d = MusicArt.Note(p, ((n % 3) + 3) % 3) * 17f;
            col = Color.Lerp(col, Color.Lerp(MusicArt.Colours[((n % 6) + 6) % 6], a, 0.12f), Cover(d) * 0.9f);
            float ky = (v - 0.27f) * 96f / cell;
            return ky < 0.05f ? PianoKeys(col, q.x, ky, 15f / cell, 28f / cell, a, c, cell, 0f) : col;
        }

        // Matchday: a spinning football on the pitch under the floodlights, with the goal and a bouncing crowd behind (a seamless loop when animated)
        private static Color Stadium(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = loopT < 0f ? 0f : loopT;
            float w = T * Mathf.PI * 2f;
            const float goalLine = -0.3f, standTop = 0.72f;

            // The night sky, glowing in the team's colour over the roof.
            float up = Mathf.Clamp01((l.y - standTop) / 0.6f);
            Color col = Color.Lerp(Color.Lerp(a, b, 0.75f), a, Smooth(0f, 1f, up));
            col += Sparkles(l * 2.8f + new Vector2(0.2f, 0.5f), Color.white, 0.2f, 0.08f, T) * Smooth(0.2f, 0.7f, up);

            // The crowd: rows of fans in the team's colours, with a wave going round.
            if (l.y < standTop + 0.02f && l.y > goalLine)
            {
                col = Color.Lerp(a * 0.8f, Color.Lerp(a, b, 0.35f), Mathf.Clamp01((l.y - goalLine) / 1.1f));
                const float wide = 0.105f, tall = 0.088f;
                int row = Mathf.FloorToInt((l.y - goalLine) / tall);
                for (int r = row + 1; r >= row - 1; r--)
                {
                    float shift = (r & 1) == 0 ? 0f : 0.5f;
                    int seat = Mathf.FloorToInt(l.x / wide + shift);
                    float h = Hash(seat + 57, r + 13);
                    float jump = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(w - seat * 0.55f + h * 1.2f), 4f) * 0.035f;
                    var fan = new Vector2((seat + 0.5f - shift) * wide, goalLine + (r + 0.5f) * tall + jump);
                    Vector2 p = l - fan;
                    Color shirt = h < 0.5f ? b : h < 0.72f ? Color.Lerp(b, a, 0.35f) : h < 0.92f ? new Color(0.92f, 0.92f, 0.94f) : c;
                    Color skin = Color.Lerp(new Color(0.94f, 0.76f, 0.62f), new Color(0.42f, 0.27f, 0.18f), Hash(r + 5, seat + 91));
                    float body = Mathf.Max(Ellipse(p - new Vector2(0f, -0.045f), new Vector2(0.044f, 0.05f)), -p.y - 0.07f);
                    float dim = 0.5f + 0.4f * Mathf.Clamp01((fan.y - goalLine) / 0.9f);
                    col = Part(col, body, shirt * dim, a * 0.5f, cell, 0.5f);
                    col = Part(col, (p - new Vector2(0f, 0.018f)).magnitude - 0.024f, skin * dim, a * 0.5f, cell, 0.4f);
                }
                col += Sparkles(l * 2.1f + new Vector2(0.77f, 0.31f), Color.white, 0.2f, 0.13f, loopT < 0f ? 0f : T) * 0.9f; // camera flashes
                col = Color.Lerp(col, a * 0.5f, Cover((Mathf.Abs(l.y - standTop) - 0.018f) * cell));                           // the roof edge
            }

            // Floodlights either side, their beams crossing over the pitch.
            for (int i = -1; i <= 1; i += 2)
            {
                var lamp = new Vector2(i * 0.62f, 1.0f);
                Vector2 p = EmojiArt.Rotate(l - lamp, i * 14f);
                if (l.y > standTop - 0.02f) col = Color.Lerp(col, a * 0.45f, Cover((Seg(l, lamp, new Vector2(i * 0.68f, standTop)) - 0.016f) * cell));
                float away = (l - lamp).magnitude;
                var aim = new Vector2(-i * 0.5f, -0.87f);
                float along = Vector2.Dot(l - lamp, aim), side = Mathf.Abs((l.x - lamp.x) * aim.y - (l.y - lamp.y) * aim.x);
                if (along > 0f) col += c * (0.16f * Mathf.Exp(-Mathf.Pow(side / (0.1f + along * 0.28f), 2f)) * Mathf.Clamp01(1.3f - along * 0.6f));
                col += Color.white * (0.3f * Mathf.Exp(-away * 5f));
                col = Color.Lerp(col, a * 0.5f, Cover(Box(p, new Vector2(0.19f, 0.11f), 0.015f) * cell));
                var bulb = new Vector2((Frac(p.x / 0.09f) - 0.5f) * 0.09f, (Frac(p.y / 0.09f + 0.5f) - 0.5f) * 0.09f);
                if (Mathf.Abs(p.x) < 0.18f && Mathf.Abs(p.y) < 0.135f)
                    col = Color.Lerp(col, Color.Lerp(c, Color.white, 0.8f), Cover((bulb.magnitude - 0.034f) * cell));
            }

            // The pitch: mown stripes getting wider towards you, and the penalty box.
            float near = goalLine - l.y;
            if (near > -0.02f)
            {
                Color grass = Color.Lerp(new Color(0.10f, 0.36f, 0.16f), new Color(0.17f, 0.55f, 0.22f), Mathf.Clamp01(near * 1.2f));
                float mow = Mathf.Pow(Mathf.Max(0f, near), 0.62f) * 6.5f;
                grass *= Mathf.FloorToInt(mow) % 2 == 0 ? 1f : 0.82f;
                grass = Color.Lerp(grass, b, 0.1f);
                var chalk = new Color(0.95f, 0.98f, 0.95f);
                float spread = 1f + near * 0.75f, wide = 0.006f + near * 0.012f;
                float line = Mathf.Abs(near - 0.012f) - 0.008f;
                line = Mathf.Min(line, Mathf.Max(Mathf.Abs(near - 0.5f) - wide, Mathf.Abs(l.x) - 0.9f * spread));
                line = Mathf.Min(line, Mathf.Max(Mathf.Abs(Mathf.Abs(l.x) - 0.9f * spread) - wide, near - 0.5f));
                grass = Color.Lerp(grass, chalk, Cover(line * cell) * 0.85f);
                col = Color.Lerp(col, grass, Cover(-near * cell));
            }

            // The goal, its net rippling.
            {
                const float half = 0.7f, bar = 0.36f;
                var p = new Vector2(l.x, l.y);
                float ripple = 0.012f * Mathf.Sin(w + p.x * 5f + p.y * 4f);
                if (Mathf.Abs(p.x) < half && p.y < bar && p.y > goalLine)
                {
                    const float mesh = 0.085f;
                    float nx = (0.5f - Mathf.Abs(Frac((p.x + p.y + ripple) / mesh) - 0.5f)) * mesh * 0.7f;
                    float ny = (0.5f - Mathf.Abs(Frac((p.x - p.y - ripple) / mesh) - 0.5f)) * mesh * 0.7f;
                    col = Color.Lerp(col, a * 0.6f, 0.3f);
                    col = Color.Lerp(col, Color.white, Cover((Mathf.Min(nx, ny) - 0.004f) * cell) * 0.55f);
                }
                float post = Mathf.Min(Seg(p, new Vector2(-half, goalLine), new Vector2(-half, bar)), Seg(p, new Vector2(half, goalLine), new Vector2(half, bar)));
                post = Mathf.Min(post, Seg(p, new Vector2(-half, bar), new Vector2(half, bar))) - 0.026f;
                col = Part(col, post, new Color(0.97f, 0.98f, 1f), a * 0.6f, cell);
            }

            // The ball, bouncing gently as it spins.
            {
                const float R = 0.43f;
                float lift = 0.5f + 0.5f * Mathf.Sin(w);
                float shadow = Ellipse(l - new Vector2(0.03f, -0.98f), new Vector2(0.42f - 0.07f * lift, 0.07f));
                col = Color.Lerp(col, new Color(0.02f, 0.08f, 0.03f), Mathf.Clamp01(0.5f - shadow * 14f) * (0.65f - 0.2f * lift));
                Vector2 p = l - new Vector2(0f, -0.46f + 0.07f * lift);
                float d = p.magnitude - R;
                col += b * (0.5f * Mathf.Exp(-Mathf.Max(0f, d) * 8f));
                if (d < 0.05f)
                {
                    col = Color.Lerp(col, a * 0.5f, Cover((d - 0.012f) * cell));
                    col = Color.Lerp(col, FootballArt.Ball(p / R, T, Color.Lerp(a, Color.black, 0.35f), R * cell), Cover(d * cell));
                }
            }
            return col;
        }

        // Matchday's table: the whole pitch seen from above, in the team's colour.
        private static Color Pitch(ArtStyle s, Vector2 p)
        {
            Color a = s.a, b = s.b, c = s.c;
            const float endX = 904f, box = 215f, boxHalf = 205f, small = 95f, smallHalf = 105f, spot = 160f, wide = 2.6f;
            float ax = Mathf.Abs(p.x), ay = Mathf.Abs(p.y);
            bool light = (Mathf.FloorToInt(p.x / 113f) & 1) == 0;                                                   // mown stripes
            Color col = Color.Lerp(b, a, light ? 0.12f : 0.4f);
            col = Color.Lerp(col, light ? col * 1.1f : col * 0.92f, (Mathf.FloorToInt(p.y / 98f) & 1) == 0 ? 0.6f : 0f);
            col *= 0.9f + 0.2f * Noise(p * 0.16f);
            float middle = Mathf.Exp(-(p.x * p.x + p.y * p.y * 2f) / 420000f);
            col = Color.Lerp(col * 0.78f, col * 1.12f, middle);

            float line = Mathf.Abs(p.x) - wide;                                                                     // halfway
            line = Mathf.Min(line, Mathf.Abs(p.magnitude - 168f) - wide);                                           // centre circle
            line = Mathf.Min(line, p.magnitude - 8f);
            float fromEnd = endX - 60f - ax;                                                                        // the ends are rounded, so the goal line sits in a little
            float Corner(float deep, float half) => Mathf.Max(fromEnd - deep, ay - half);
            line = Mathf.Min(line, Mathf.Abs(Corner(box, boxHalf)) - wide);
            line = Mathf.Min(line, Mathf.Abs(Corner(small, smallHalf)) - wide);
            float arc = Mathf.Abs(new Vector2(fromEnd - spot, p.y).magnitude - 118f) - wide;
            if (fromEnd > box) line = Mathf.Min(line, arc);
            col = Color.Lerp(col, Color.Lerp(c, Color.white, 0.5f), Cover(line) * 0.85f);

            // A ball waiting on each penalty spot.
            const float R = 36f;
            var ball = new Vector2((fromEnd - spot) * -Mathf.Sign(p.x), p.y);
            float d = ball.magnitude - R;
            col = Color.Lerp(col, a * 0.35f, Mathf.Clamp01(1f - ((ball - new Vector2(7f, -9f)).magnitude - R + 6f) / 14f) * 0.6f);
            if (d < 1f) col = Color.Lerp(col, FootballArt.Ball(ball / R, 0f, Color.Lerp(a, Color.black, 0.35f), R), Cover(d));
            return col;
        }

        // Matchday's banner: a knitted football scarf with white bars, a ball at each end and a fringe.
        private static Color Scarf(ArtStyle s, float u, float v)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = loopT < 0f ? 0f : loopT;
            float x = (u - 0.5f) * 384f, y = (v - 0.5f) * 96f, ax = Mathf.Abs(x);
            float fold = 2.2f * Mathf.Sin(u * 11f + T * Mathf.PI * 2f);                                             // it ripples in the wind
            Color col = Color.Lerp(b * 0.82f, b, v);
            float bar = Mathf.Min(Mathf.Abs(ax - 94f) - 3.5f, Mathf.Abs(ax - 107f) - 3.5f);
            col = Color.Lerp(col, c, Cover(bar));
            col = Color.Lerp(col, c, Cover(Mathf.Abs(Mathf.Abs(y) - 34f) - 1.8f) * (ax < 90f ? 0.9f : 0f));          // a thin line along each edge
            col = Color.Lerp(col, Color.Lerp(b, a, 0.55f), Cover(Mathf.Max(Mathf.Abs(y) - 24f, ax - 84f)) * 0.55f);  // a darker middle behind the name

            // Knitting: little V stitches.
            float sx = Mathf.Abs(Frac(x / 6f) - 0.5f) * 6f, sy = Frac((y + fold + sx * 1.1f) / 4.5f);
            col *= 0.86f + 0.22f * Mathf.Clamp01(Mathf.Sin(sy * Mathf.PI) * 1.2f) - 0.14f * Mathf.Clamp01(1f - sx * 1.4f);
            col *= 1f + 0.12f * Mathf.Sin(u * 11f + T * Mathf.PI * 2f);

            if (ax > 170f)
            {
                // The fringe: loose strands with dark gaps between them.
                float strand = Frac((y + (ax - 170f) * 0.12f * Mathf.Sin(Mathf.Floor(y / 7f) * 2.3f + T * Mathf.PI * 2f)) / 7f);
                Color wool = Mathf.FloorToInt(y / 7f) % 2 == 0 ? b : c;
                col = Color.Lerp(a * 0.6f, wool * (0.75f + 0.35f * Mathf.Sin(strand * Mathf.PI)), Cover((Mathf.Abs(strand - 0.5f) - 0.4f) * 7f));
            }
            const float R = 24f;
            var ball = new Vector2(ax - 141f, y);
            float d = ball.magnitude - R;
            col = Color.Lerp(col, a * 0.4f, Mathf.Clamp01(1f - (d - 1f) / 5f) * 0.7f);
            if (d < 1f) col = Color.Lerp(col, FootballArt.Ball(new Vector2(x - Mathf.Sign(x) * 141f, y) / R, T, Color.Lerp(a, Color.black, 0.35f), R), Cover(d));
            return col;
        }

        // Paints one part of a figure: its fill, then a fine dark edge so overlapping parts stay readable.
        private static Color Part(Color col, float d, Color fill, Color edge, float cell, float edgeStrength = 0.75f)
        {
            float px = d * cell;
            col = Color.Lerp(col, fill, Cover(px));
            return Color.Lerp(col, edge, Cover(Mathf.Abs(px + 0.4f) - 0.45f) * edgeStrength);
        }

        private static float Ellipse(Vector2 p, Vector2 radii) => (new Vector2(p.x / radii.x, p.y / radii.y).magnitude - 1f) * Mathf.Min(radii.x, radii.y);

        private static Vector2 Bezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float m = 1f - t;
            return m * m * m * p0 + 3f * m * m * t * p1 + 3f * m * t * t * p2 + t * t * t * p3;
        }

        private static readonly Color[] SprinkleColours =
        {
            new Color(0.96f, 0.36f, 0.55f), new Color(1f, 0.82f, 0.25f), new Color(0.35f, 0.7f, 0.98f),
            new Color(0.45f, 0.85f, 0.5f), new Color(0.72f, 0.5f, 0.95f), new Color(1f, 1f, 1f)
        };

        // A pumpkin's carved eye.
        private static readonly Vector2[] Triangle =
        {
            new Vector2(-0.035f, -0.025f), new Vector2(0.035f, -0.025f), new Vector2(0f, 0.04f)
        };

        private static readonly Vector2[] Bolt =
        {
            new Vector2(0.12f, 0.66f), new Vector2(-0.34f, -0.04f), new Vector2(-0.02f, -0.04f),
            new Vector2(-0.14f, -0.66f), new Vector2(0.34f, 0.08f), new Vector2(0.02f, 0.08f)
        };

        // helpers

        // Position within the current repeat, centred on (0, 0); every other row is shifted half a repeat.
        // A small shape that looks raised: a soft shadow round it, lit from the top left, rounder at its edge. at is -1 to 1 across it.
        private static Color Puffy(Color ground, Color fill, float d, Vector2 at, float cell)
        {
            Color col = Color.Lerp(ground, Color.Lerp(ground, fill, 0.5f) * 0.72f, 0.45f * Mathf.Exp(-Mathf.Max(0f, d + 0.03f * at.y) * 17f));
            Color skin = Color.Lerp(fill, Color.white, Mathf.Clamp01(0.16f + 0.26f * (at.y - at.x)));
            skin = Color.Lerp(skin, fill * 0.72f, Mathf.Clamp01(0.10f + 0.40f * (at.x - at.y)) * Mathf.Clamp01(1f + d * 9f));
            Vector2 g = at - new Vector2(-0.36f, 0.40f);
            skin = Color.Lerp(skin, Color.white, 0.75f * Mathf.Exp(-g.sqrMagnitude * 22f));
            return Color.Lerp(col, skin, Cover(d * cell));
        }

        private static Vector2 Local(Vector2 q, bool offsetRows)
        {
            float x = q.x + (offsetRows && (Mathf.FloorToInt(q.y) & 1) == 1 ? 0.5f : 0f);
            return new Vector2(Frac(x) - 0.5f, Frac(q.y) - 0.5f);
        }

        // Little sparkles scattered over the design; tw (0-1) makes them twinkle round a loop.
        private static Color Sparkles(Vector2 q, Color c, float density, float size, float tw)
        {
            Vector2 g = q * 2f;
            int ix = Mathf.FloorToInt(g.x), iy = Mathf.FloorToInt(g.y);
            float h = Hash(ix, iy);
            if (h > density) return Color.clear;
            Vector2 centre = new Vector2(ix + 0.2f + Hash(iy, ix) * 0.6f, iy + 0.2f + Hash(ix + 5, iy + 9) * 0.6f);
            Vector2 d = g - centre;
            float bright = 0.4f + 0.6f * h / Mathf.Max(0.001f, density);
            if (tw > 0f || loopT >= 0f) bright *= Mathf.Pow(0.5f + 0.5f * Mathf.Sin((tw + h * 7f) * Mathf.PI * 2f), 2f);
            float core = Mathf.Clamp01(1f - d.magnitude / size);
            float cross = Mathf.Clamp01(1f - Mathf.Abs(d.x) / (size * 2.2f)) * Mathf.Clamp01(1f - Mathf.Abs(d.y) / (size * 0.25f))
                        + Mathf.Clamp01(1f - Mathf.Abs(d.y) / (size * 2.2f)) * Mathf.Clamp01(1f - Mathf.Abs(d.x) / (size * 0.25f));
            float a = Mathf.Clamp01(core * core * 1.5f + cross * 0.6f) * bright;
            return new Color(c.r * a, c.g * a, c.b * a, 0f);
        }

        private static float Cover(float distancePx) => Mathf.Clamp01(0.5f - distancePx);

        // Distance from p to the line segment a-b.
        private static float Seg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * k)).magnitude;
        }
        private static float Frac(float x) => x - Mathf.Floor(x);
        private static float Smooth(float e0, float e1, float x) { float k = Mathf.Clamp01((x - e0) / (e1 - e0)); return k * k * (3f - 2f * k); }
        private static Vector2 Mod(Vector2 p, Vector2 m) => new Vector2(p.x - m.x * Mathf.Floor(p.x / m.x), p.y - m.y * Mathf.Floor(p.y / m.y));

        private static float Box(Vector2 p, Vector2 half, float radius) => EmojiArt.Box(p, half, radius);

        internal static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        internal static float Noise(Vector2 p)
        {
            int ix = Mathf.FloorToInt(p.x), iy = Mathf.FloorToInt(p.y);
            float fx = p.x - ix, fy = p.y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        internal static float Fbm(Vector2 p) => Noise(p) * 0.55f + Noise(p * 2.1f + new Vector2(3.1f, 7.7f)) * 0.3f + Noise(p * 4.3f + new Vector2(11.2f, 2.3f)) * 0.15f;
    }
}
