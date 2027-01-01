using System;
using System.Collections.Generic;
using UnityEngine;
using static Palace.EmojiArt;

namespace Palace
{
    // Characters and props for the burns, drawn when first needed. Everyone faces right.
    public static class BurnArt
    {
        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        private static Sprite Get(string name, int size, Func<Vector2, Color> paint)
        {
            if (cache.TryGetValue(name, out var s) && s != null) return s;
            return cache[name] = AvatarArt.Make("burn_" + name, (u, v) => paint(new Vector2(u, v)), size);
        }

        // Lets go of the pictures painted for browsing the shop that nothing is showing.
        public static void ReleaseUnused(HashSet<Sprite> inUse)
        {
            foreach (var entry in new List<KeyValuePair<string, Sprite>>(cache))
            {
                if (entry.Value == null || inUse.Contains(entry.Value) || !AvatarArt.Browsed("burn_" + entry.Key)) continue;
                cache.Remove(entry.Key);
                DrawnArt.Destroy(entry.Value);
            }
        }

        private static readonly Color Ink = new Color(0.13f, 0.10f, 0.15f);
        private static readonly Color Cream = new Color(0.99f, 0.96f, 0.90f);

        private static Vector2 V(float x, float y) => new Vector2(x, y);
        private static Color C(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);
        private static float Oval(Vector2 p, float x, float y, float rx, float ry) => (V((p.x - x) / rx, (p.y - y) / ry).magnitude - 1f) * Mathf.Min(rx, ry);
        private static float Line(Vector2 p, float ax, float ay, float bx, float by, float half) => Segment(p, V(ax, ay), V(bx, by)) - half;
        private static float Block(Vector2 p, float x, float y, float hx, float hy, float round, float turn = 0f) => Box(Rotate(p - V(x, y), turn), V(hx, hy), round);
        private static float Min(float a, float b) => a < b ? a : b;
        private static float Min(float a, float b, float c) => Min(Min(a, b), c);
        private static float Min(float a, float b, float c, float d) => Min(Min(a, b), Min(c, d));
        private static float Min(float a, float b, float c, float d, float e) => Min(Min(a, b, c), Min(d, e));
        private static float Min(params float[] d) { float m = d[0]; foreach (float x in d) m = Mathf.Min(m, x); return m; }

        // The one picture that says what a burn does, for its tile in Customise. Null for those that have none.
        public static Sprite Star(FxStyle style)
        {
            switch (style)
            {
                case FxStyle.Classic: return Match;
                case FxStyle.Quickdraw: return Shooter;
                case FxStyle.Biohazard: return Flask;
                case FxStyle.Snow: return Snowball;
                case FxStyle.Shredder: return Shredder;
                case FxStyle.Bonk: return Mallet;
                case FxStyle.Frog: return Frog;
                case FxStyle.NightDrive: return RetroSun;
                case FxStyle.Katana: return Katana;
                case FxStyle.VanishingAct: return RabbitHat;
                case FxStyle.CogCrusher: return BigCog;
                case FxStyle.Downpour: return Umbrella;
                case FxStyle.VeinSurge: return VeinWeb;
                case FxStyle.KrakenGrip: return Kraken;
                case FxStyle.BootStomp: return Boot;
                case FxStyle.DrumSolo: return DrumKit;
                case FxStyle.FullBloom: return Bloom(0);
                case FxStyle.MermaidSword: return Syrenka;
                case FxStyle.FlamingPan: return PanTop;
                case FxStyle.PaperCranes: return Crane(CraneFrames - 1);
                case FxStyle.AllAboard: return TrainFront;
                case FxStyle.Gobstopper: return Gobstopper;
                case FxStyle.SealedTomb: return Scarab;
                case FxStyle.DragonBite: return EmeraldDragon(DragonFrames - 1);
                case FxStyle.Spaghettified: return BlackHoleWhole;
                case FxStyle.Illusion: return BrokenGlass;
                case FxStyle.Ascension: return WingedCard;
                case FxStyle.Abduction: return Saucer;
                case FxStyle.Water: return Shark;
                case FxStyle.Inferno: return Dragon;
                case FxStyle.Shadow: return Hand;
                case FxStyle.GoldRush: return ChestOpen;
                case FxStyle.Kaboom: return Bomb;
                case FxStyle.Confetti: return Balloon;
                case FxStyle.Galaxy: return Galaxy;
                case FxStyle.Gale: return Tornado(0);
                case FxStyle.CarbonStrike: return RaceCar;
                case FxStyle.Rift: return Tear;
                case FxStyle.Overload: return MicroChip;
                case FxStyle.TidalWave: return Wave;
                case FxStyle.Frostbite: return Ice;
                case FxStyle.Lightning: case FxStyle.Thunderstrike: return CharacterArt.Loose("Grumpy Cloud");
                default: return null;
            }
        }

        // Draws the styles in play ahead of time, so the first burn doesn't stutter.
        public static void Warm(FxStyle style)
        {
            switch (style)
            {
                case FxStyle.Classic: _ = Match; for (int i = 0; i < FlameFrames; i++) _ = Flames(i); break;
                case FxStyle.Rift: _ = Tear; break;
                case FxStyle.Overload: _ = MicroChip; break;
                case FxStyle.Eyes: _ = EyeWhite; _ = EyeIris; _ = EyeSocket; break;
                case FxStyle.Quickdraw: _ = Shooter; _ = Blaster; _ = Cross; break;
                case FxStyle.Snow: _ = Snowball; break;
                case FxStyle.Shredder: _ = Shredder; break;
                case FxStyle.Bonk: _ = Mallet; break;
                case FxStyle.Frog: _ = Frog; break;
                case FxStyle.NightDrive: _ = RetroSun; break;
                case FxStyle.Katana: _ = Katana; _ = FxSprites.Petal; break;
                case FxStyle.VanishingAct: _ = HatBack; _ = HatFront; _ = Rabbit; _ = Wand; break;
                case FxStyle.CogCrusher: _ = BigCog; break;
                case FxStyle.Downpour: _ = FxSprites.RainLine; _ = FxSprites.Puff; break;
                case FxStyle.VeinSurge: _ = VeinWeb; break;
                case FxStyle.BootStomp: _ = Boot; break;
                case FxStyle.DrumSolo: _ = Drumstick; break;
                case FxStyle.FullBloom: _ = WateringCan; for (int i = 0; i < 5; i++) _ = Stem(i); break;
                case FxStyle.MermaidSword: _ = Syrenka; _ = Bloom(3); _ = Bloom(5); break;
                case FxStyle.FlamingPan: _ = PanSide; for (int i = 0; i < ThemeArt.Foods; i++) _ = Food(i); break;
                case FxStyle.PaperCranes: for (int i = 0; i < 3; i++) _ = Folded(i); for (int i = 0; i < CraneFrames; i++) _ = Crane(i); break;
                case FxStyle.AllAboard: _ = TrainSide; _ = Wagon; _ = TrainWheel; break;
                case FxStyle.Gobstopper: _ = Gobstopper; for (int i = 0; i < 5; i++) _ = Sweet(i); break;
                case FxStyle.SealedTomb: _ = Slab; _ = SlabGlow; break;
                case FxStyle.DragonBite: _ = Crystal; _ = Gem; for (int i = 0; i < DragonFrames; i++) _ = EmeraldDragon(i); break;
                case FxStyle.Spaghettified: _ = GasDisc; _ = BlackHole; break;
                case FxStyle.KrakenGrip: _ = Whirlpool; for (int i = 0; i < ThemeArt.ArmFrames; i++) _ = Tentacle(i); break;
                case FxStyle.Abduction: _ = Saucer; _ = Beam; break;
                case FxStyle.Biohazard: _ = Flask; _ = Goo; break;
                case FxStyle.Water: _ = Shark; break;
                case FxStyle.Inferno: _ = Dragon; break;
                case FxStyle.Shadow: _ = Hand; break;
                case FxStyle.GoldRush: _ = ChestOpen; _ = ChestShut; break;
                case FxStyle.Kaboom: _ = Bomb; break;
                case FxStyle.Confetti: _ = Balloon; break;
                case FxStyle.Galaxy: _ = Galaxy; break;
                case FxStyle.Gale: for (int i = 0; i < TornadoFrames; i++) _ = Tornado(i); break;
                case FxStyle.CarbonStrike: _ = RaceCar; _ = RaceWheel; break;
                case FxStyle.Illusion: _ = IllusionHall; break;
                case FxStyle.Ascension: _ = AuroraWing; _ = HaloRing; _ = LightPillar; for (int i = 0; i < ThemeArt.WingLayers; i++) _ = Feather(i); break;
                case FxStyle.TidalWave: _ = Wave; break;
                case FxStyle.Frostbite: _ = Ice; break;
                case FxStyle.Lightning: case FxStyle.Thunderstrike: _ = CharacterArt.Loose("Grumpy Cloud"); break;
            }
        }

        // A bandit raccoon in a cowboy hat, one eye shut to aim.
        public static Sprite Shooter => Get("shooter", 256, p =>
        {
            Color c = Color.clear, fur = C(0x9A97A3), dark = C(0x3B3644), hat = C(0x8A5528);
            float ears = Min(Circle(p, V(-0.36f, 0.36f), 0.15f), Circle(p, V(0.24f, 0.40f), 0.13f));
            float head = Min(Oval(p, -0.04f, 0.10f, 0.47f, 0.37f), Oval(p, 0.34f, 0.00f, 0.25f, 0.17f));
            float body = Polygon(p, new[] { V(-0.30f, -0.18f), V(0.28f, -0.18f), V(0.56f, -1.2f), V(-0.62f, -1.2f) }) - 0.04f;
            float brim = Oval(Rotate(p, 4f), 0.02f, 0.44f, 0.66f, 0.10f);
            float crown = Block(p, -0.02f, 0.66f, 0.30f, 0.22f, 0.13f, 4f);
            Layer(ref c, Ink, Min(ears, head, body, brim, crown) - 0.045f);
            Layer(ref c, C(0xB5482E), body);
            Layer(ref c, C(0xF2C24D), Mathf.Max(body, Mathf.Abs(p.y + 0.62f) - 0.05f));
            Layer(ref c, C(0x3E8C8A), Mathf.Max(body, Mathf.Abs(p.y + 0.78f) - 0.05f));
            Layer(ref c, fur, ears);
            Layer(ref c, C(0xE7A8A8), Min(Circle(p, V(-0.36f, 0.34f), 0.07f), Circle(p, V(0.24f, 0.38f), 0.06f)));
            Layer(ref c, fur, head);
            Layer(ref c, Cream, Mathf.Max(head, Oval(p, 0.28f, -0.04f, 0.32f, 0.19f)));
            Layer(ref c, dark, Mathf.Max(head, Oval(p, 0.02f, 0.14f, 0.46f, 0.13f)));
            Layer(ref c, Cream, Circle(p, V(0.22f, 0.15f), 0.095f));
            Layer(ref c, Ink, Circle(p, V(0.25f, 0.15f), 0.05f));
            Layer(ref c, Cream, Min(Line(p, -0.20f, 0.17f, -0.10f, 0.12f, 0.018f), Line(p, -0.20f, 0.09f, -0.10f, 0.12f, 0.018f)));
            Layer(ref c, Ink, Circle(p, V(0.57f, 0.05f), 0.07f));
            Layer(ref c, Ink, Line(p, 0.26f, -0.10f, 0.46f, -0.07f, 0.016f));
            Layer(ref c, C(0xD23A3A), Polygon(p, new[] { V(-0.34f, -0.18f), V(0.32f, -0.18f), V(0.02f, -0.50f) }) - 0.03f);
            Layer(ref c, hat, crown);
            Layer(ref c, C(0xF2C24D), Mathf.Max(crown, Mathf.Abs(p.y - 0.53f) - 0.045f));
            Layer(ref c, hat * 1.15f, brim);
            return c;
        });

        // A chunky toy blaster that fires stars, with the paw holding it.
        public static Sprite Blaster => Get("blaster", 256, p =>
        {
            Color c = Color.clear;
            float barrel = Block(p, 0.12f, 0.12f, 0.58f, 0.15f, 0.08f), nose = Block(p, 0.80f, 0.12f, 0.12f, 0.24f, 0.07f);
            float tank = Circle(p, V(-0.10f, 0.38f), 0.22f), grip = Block(p, -0.36f, -0.26f, 0.12f, 0.30f, 0.07f, 12f);
            float guard = Mathf.Abs(Circle(p, V(-0.12f, -0.10f), 0.13f)) - 0.03f, paw = Oval(p, -0.36f, -0.20f, 0.20f, 0.17f);
            Layer(ref c, Ink, Min(barrel, nose, tank, grip, guard, paw) - 0.05f);
            Layer(ref c, C(0xFFD23A), tank);
            Layer(ref c, Cream, Circle(p, V(-0.16f, 0.45f), 0.06f));
            Layer(ref c, C(0x6A4024), grip);
            Layer(ref c, C(0x2E9E9A), barrel);
            Layer(ref c, C(0x7FD6CF), Mathf.Max(barrel, Mathf.Abs(p.y - 0.20f) - 0.025f));
            Layer(ref c, C(0xFF7A33), nose);
            Layer(ref c, C(0xFFB27A), Mathf.Max(nose, Mathf.Abs(p.y - 0.24f) - 0.03f));
            Layer(ref c, C(0x2E9E9A), guard);
            Layer(ref c, C(0x9A97A3), paw);
            Layer(ref c, Ink, Min(Line(p, -0.28f, -0.14f, -0.20f, -0.14f, 0.012f), Line(p, -0.28f, -0.22f, -0.20f, -0.22f, 0.012f)));
            return c;
        });

        // The aiming cross.
        public static Sprite Cross => Get("cross", 128, p =>
        {
            Color c = Color.clear;
            float r = p.magnitude, ring = Mathf.Abs(r - 0.66f) - 0.05f;
            float ticks = Mathf.Max(Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.y)) - 0.045f, Mathf.Abs(r - 0.66f) - 0.26f);
            float all = Min(ring, ticks, r - 0.07f);
            Layer(ref c, Cream, all - 0.05f);
            Layer(ref c, C(0xE5302E), all);
            return c;
        });

        // A round flask of something horrible.
        public static Sprite Flask => Get("flask", 192, p =>
        {
            Color c = Color.clear;
            float bulb = Circle(p, V(0f, -0.28f), 0.56f), neck = Block(p, 0f, 0.42f, 0.17f, 0.34f, 0.03f), rim = Block(p, 0f, 0.80f, 0.25f, 0.07f, 0.05f);
            float glass = Min(bulb, neck, rim);
            Layer(ref c, Ink, glass - 0.05f);
            Layer(ref c, C(0xCFEFF2), glass);
            Layer(ref c, C(0x6FD628), Mathf.Max(bulb + 0.06f, p.y + 0.12f + 0.03f * Mathf.Sin(p.x * 14f)));
            Layer(ref c, C(0xC8FF7A), Min(Circle(p, V(-0.2f, -0.4f), 0.08f), Circle(p, V(0.16f, -0.28f), 0.06f), Circle(p, V(0.08f, -0.58f), 0.05f)));
            Layer(ref c, Cream, Line(p, -0.36f, -0.20f, -0.28f, -0.04f, 0.035f));
            // a little skull, so nobody drinks it
            Layer(ref c, Cream, Min(Circle(p, V(0.06f, -0.34f), 0.17f), Block(p, 0.06f, -0.50f, 0.09f, 0.07f, 0.02f)));
            Layer(ref c, Ink, Min(Circle(p, V(0f, -0.35f), 0.05f), Circle(p, V(0.12f, -0.35f), 0.05f), Line(p, 0.06f, -0.48f, 0.06f, -0.55f, 0.012f)));
            return c;
        });

        // Goo running down: a solid top with drips. White, to be tinted.
        public static Sprite Goo => Get("goo", 128, p =>
        {
            float edge = -0.35f + 0.30f * Mathf.Sin(p.x * 6.5f + 0.8f) + 0.22f * Mathf.Sin(p.x * 11f + 2f);
            Color c = Color.clear;
            float d = Mathf.Max((edge - p.y) * 0.35f, Mathf.Abs(p.x) - 0.96f);
            Layer(ref c, new Color(0.86f, 0.86f, 0.86f), d);
            Layer(ref c, Color.white, Mathf.Max(d + 0.06f, Min(Oval(p, -0.55f, 0.35f, 0.09f, 0.22f), Oval(p, 0.25f, 0.5f, 0.07f, 0.16f), Oval(p, 0.62f, 0.1f, 0.06f, 0.14f))));
            return c;
        });

        public static Sprite Shark => Get("shark", 256, p =>
        {
            Color c = Color.clear, skin = C(0x5E86A8);
            float body = Oval(p, 0.02f, 0f, 0.80f, 0.36f);
            float tail = Polygon(p, new[] { V(-0.62f, 0.10f), V(-0.98f, 0.52f), V(-0.84f, 0.02f), V(-0.98f, -0.40f), V(-0.62f, -0.08f) }) - 0.02f;
            float fin = Polygon(p, new[] { V(-0.22f, 0.26f), V(-0.34f, 0.76f), V(0.20f, 0.28f) }) - 0.03f;
            float flipper = Polygon(p, new[] { V(-0.12f, -0.20f), V(-0.42f, -0.62f), V(0.12f, -0.28f) }) - 0.03f;
            float mouth = Polygon(p, new[] { V(0.22f, -0.06f), V(1.1f, 0.22f), V(1.1f, -0.46f) });
            Layer(ref c, Ink, Min(tail, fin, flipper, Mathf.Max(body, -mouth)) - 0.04f);
            Layer(ref c, skin * 0.85f, Min(tail, flipper));
            Layer(ref c, skin, fin);
            Layer(ref c, skin, body);
            Layer(ref c, Cream, Mathf.Max(body, Oval(p, 0.06f, -0.30f, 0.74f, 0.26f)));
            if (Mathf.Max(body, mouth) < 0.05f)
            {
                float inside = Mathf.Max(body, mouth);
                Layer(ref c, C(0x8E1F2F), inside);
                // teeth along both jaws
                float top = Mathf.Abs((p.x * 7f) % 1f - 0.5f), y0 = -0.06f + (p.x - 0.22f) * 0.318f, y1 = -0.06f - (p.x - 0.22f) * 0.4545f;
                Layer(ref c, Color.white, Mathf.Max(inside, (y0 - 0.17f * (1f - top * 2f) - p.y) * 0.6f));
                Layer(ref c, Color.white, Mathf.Max(inside, (p.y - y1 - 0.17f * (1f - top * 2f)) * 0.6f));
            }
            Layer(ref c, Cream, Circle(p, V(0.28f, 0.17f), 0.085f));
            Layer(ref c, Ink, Circle(p, V(0.31f, 0.17f), 0.05f));
            Layer(ref c, Ink, Line(p, 0.16f, 0.30f, 0.38f, 0.23f, 0.025f));
            for (int i = 0; i < 3; i++) Layer(ref c, skin * 0.6f, Line(p, -0.08f - i * 0.09f, 0.10f, -0.11f - i * 0.09f, -0.06f, 0.016f));
            return c;
        });

        public static Sprite Dragon => Get("dragon", 256, p =>
        {
            Color c = Color.clear, skin = C(0xD6432C), belly = C(0xF6B042);
            float neck = Polygon(p, new[] { V(-0.62f, -1.2f), V(0.02f, -1.2f), V(0.06f, -0.12f), V(-0.60f, 0.10f) }) - 0.03f;
            float skull = Oval(p, -0.20f, 0.16f, 0.46f, 0.38f);
            float snout = Block(p, 0.42f, 0.20f, 0.42f, 0.15f, 0.12f, 6f), jaw = Block(p, 0.28f, -0.34f, 0.40f, 0.09f, 0.08f, -20f);
            float horns = Min(Polygon(p, new[] { V(-0.44f, 0.40f), V(-0.86f, 0.86f), V(-0.22f, 0.50f) }), Polygon(p, new[] { V(-0.16f, 0.48f), V(-0.36f, 0.96f), V(0.06f, 0.46f) })) - 0.02f;
            float mouth = Polygon(p, new[] { V(-0.10f, 0.02f), V(0.80f, 0.08f), V(0.62f, -0.44f), V(0.02f, -0.22f) });
            float spikes = float.MaxValue;
            for (int i = 0; i < 4; i++) spikes = Mathf.Min(spikes, Polygon(p, new[] { V(-0.52f, 0.12f - i * 0.28f), V(-0.84f, 0.02f - i * 0.28f), V(-0.56f, -0.12f - i * 0.28f) }) - 0.02f);
            Layer(ref c, Ink, Min(neck, skull, snout, jaw, horns, spikes) - 0.045f);
            Layer(ref c, belly, Mathf.Min(spikes, horns));
            Layer(ref c, skin, neck);
            Layer(ref c, belly, Mathf.Max(neck, -0.16f - p.x + 0.04f * Mathf.Sin(p.y * 24f)));
            Layer(ref c, C(0x6E1220), mouth);
            Layer(ref c, C(0xFFB52E), Oval(p, 0.16f, -0.12f, 0.22f, 0.10f));
            Layer(ref c, skin * 0.88f, jaw);
            Layer(ref c, skin, Mathf.Min(skull, snout));
            for (int i = 0; i < 4; i++)
            {
                float x = 0.24f + i * 0.16f;
                Layer(ref c, Cream, Polygon(p, new[] { V(x - 0.05f, 0.10f), V(x + 0.05f, 0.11f), V(x, -0.04f) }));
            }
            Layer(ref c, Ink, Circle(p, V(0.72f, 0.28f), 0.045f));
            Layer(ref c, Cream, Circle(p, V(0.02f, 0.28f), 0.13f));
            Layer(ref c, Ink, Oval(p, 0.06f, 0.28f, 0.035f, 0.09f));
            Layer(ref c, Ink, Line(p, -0.16f, 0.46f, 0.16f, 0.36f, 0.035f));
            return c;
        });

        // A great shadowy hand reaching up.
        public static Sprite Hand => Get("hand", 256, p =>
        {
            Color c = Color.clear;
            float d = Min(Oval(p, 0f, -0.10f, 0.40f, 0.34f), Block(p, 0f, -0.75f, 0.20f, 0.45f, 0.10f));
            float claws = float.MaxValue;
            var fingers = new[] { (-0.30f, 0.08f, -0.44f, 0.52f), (-0.10f, 0.14f, -0.15f, 0.70f), (0.12f, 0.14f, 0.15f, 0.70f), (0.30f, 0.06f, 0.44f, 0.50f), (0.34f, -0.18f, 0.72f, 0.10f) };
            foreach (var (ax, ay, bx, by) in fingers)
            {
                d = Mathf.Min(d, Line(p, ax, ay, bx, by, 0.105f));
                Vector2 dir = (V(bx, by) - V(ax, ay)).normalized, side = V(-dir.y, dir.x) * 0.085f, at = V(bx, by) + dir * 0.05f;
                claws = Mathf.Min(claws, Polygon(p, new[] { at + side, at + dir * 0.24f, at - side }));
            }
            Layer(ref c, C(0xA06BFF), Mathf.Min(d, claws) - 0.045f);
            Layer(ref c, C(0x120C22), d);
            Layer(ref c, C(0xD9C8FF), claws);
            Layer(ref c, C(0x37245E), Min(Line(p, -0.20f, -0.16f, 0.16f, -0.24f, 0.02f), Line(p, -0.16f, -0.02f, 0.20f, -0.08f, 0.02f)));
            return c;
        });

        private static void ChestBase(ref Color c, Vector2 p)
        {
            float box = Block(p, 0f, -0.42f, 0.74f, 0.36f, 0.06f);
            Layer(ref c, C(0x8C5426), box);
            Layer(ref c, C(0x6E3F1A), Mathf.Max(box, Mathf.Abs(Mathf.Repeat(p.y, 0.24f) - 0.12f) - 0.012f));
            Layer(ref c, C(0xF2C24D), Mathf.Max(box, Min(Mathf.Abs(Mathf.Abs(p.x) - 0.52f) - 0.07f, Mathf.Abs(p.y + 0.09f) - 0.05f)));
            Layer(ref c, C(0xFFE08A), Block(p, 0f, -0.20f, 0.12f, 0.14f, 0.04f));
            Layer(ref c, Ink, Min(Circle(p, V(0f, -0.17f), 0.04f), Line(p, 0f, -0.18f, 0f, -0.26f, 0.018f)));
        }

        public static Sprite ChestOpen => Get("chest_open", 192, p =>
        {
            Color c = Color.clear;
            float lid = Block(p, 0f, 0.42f, 0.74f, 0.30f, 0.16f), all = Min(lid, Block(p, 0f, -0.42f, 0.74f, 0.36f, 0.06f), Block(p, 0f, 0f, 0.70f, 0.2f, 0.02f));
            Layer(ref c, Ink, all - 0.05f);
            Layer(ref c, C(0x5A3214), lid);
            Layer(ref c, C(0xF2C24D), Mathf.Abs(lid + 0.04f) - 0.035f);
            Layer(ref c, C(0x2A1608), Block(p, 0f, 0.05f, 0.68f, 0.18f, 0.02f));
            for (int i = -4; i <= 4; i++) // a heap of gold
            {
                float y = 0.10f - i * i * 0.012f;
                Layer(ref c, C(0xB97A12), Circle(p, V(i * 0.145f, y), 0.13f));
                Layer(ref c, C(0xFFD23A), Circle(p, V(i * 0.145f, y + 0.015f), 0.10f));
            }
            ChestBase(ref c, p);
            return c;
        });

        public static Sprite ChestShut => Get("chest_shut", 192, p =>
        {
            Color c = Color.clear;
            float lid = Mathf.Max(Block(p, 0f, -0.06f, 0.74f, 0.42f, 0.30f), -0.10f - p.y);
            Layer(ref c, Ink, Min(lid, Block(p, 0f, -0.42f, 0.74f, 0.36f, 0.06f)) - 0.05f);
            Layer(ref c, C(0xA0632F), lid);
            Layer(ref c, C(0xF2C24D), Mathf.Max(lid, Mathf.Abs(Mathf.Abs(p.x) - 0.52f) - 0.07f));
            ChestBase(ref c, p);
            return c;
        });

        // A round bomb that looks far too pleased with itself.
        public static Sprite Bomb => Get("bomb", 192, p =>
        {
            Color c = Color.clear;
            float ball = Circle(p, V(0f, -0.20f), 0.62f), cap = Block(p, 0.20f, 0.42f, 0.17f, 0.11f, 0.03f, -24f);
            float fuse = Min(Line(p, 0.24f, 0.52f, 0.34f, 0.74f, 0.035f), Line(p, 0.34f, 0.74f, 0.54f, 0.80f, 0.035f));
            Layer(ref c, Cream, Min(ball, cap, fuse) - 0.04f);
            Layer(ref c, C(0x2A2833), ball);
            Layer(ref c, C(0x4C4A5A), Mathf.Max(ball, -Circle(p, V(0.10f, -0.28f), 0.62f)));
            Layer(ref c, C(0x6A6878), cap);
            Layer(ref c, C(0xD9B98A), fuse);
            Layer(ref c, Cream, Oval(p, -0.34f, 0.10f, 0.08f, 0.13f));
            Layer(ref c, Cream, Min(Circle(p, V(-0.12f, -0.14f), 0.13f), Circle(p, V(0.24f, -0.14f), 0.13f)));
            Layer(ref c, Ink, Min(Circle(p, V(-0.08f, -0.16f), 0.06f), Circle(p, V(0.20f, -0.16f), 0.06f)));
            Layer(ref c, C(0xFF6A2A), Min(Line(p, -0.26f, 0.06f, -0.02f, -0.03f, 0.035f), Line(p, 0.38f, 0.06f, 0.14f, -0.03f, 0.035f)));
            Layer(ref c, Cream, Mathf.Max(Oval(p, 0.06f, -0.38f, 0.28f, 0.20f), p.y + 0.38f));
            Layer(ref c, Ink, Mathf.Max(Oval(p, 0.06f, -0.38f, 0.28f, 0.20f), Min(Mathf.Abs(p.x - 0.06f), Mathf.Abs(p.x + 0.08f), Mathf.Abs(p.x - 0.20f)) - 0.01f, p.y + 0.38f));
            return c;
        });

        // White-ish, to be tinted.
        public static Sprite Balloon => Get("balloon", 128, p =>
        {
            Color c = Color.clear;
            float b = Min(Oval(p, 0f, 0.16f, 0.64f, 0.76f), Polygon(p, new[] { V(0f, -0.54f), V(-0.14f, -0.76f), V(0.14f, -0.76f) }));
            Layer(ref c, new Color(0.35f, 0.35f, 0.35f), b - 0.04f);
            Layer(ref c, new Color(0.90f, 0.90f, 0.90f), b);
            Layer(ref c, Color.white, Oval(p, -0.24f, 0.46f, 0.12f, 0.20f));
            return c;
        });

        // A wave with a curling crest.
        public static Sprite Wave => Get("wave", 256, p =>
        {
            Color c = Color.clear;
            float back = Polygon(p, new[] { V(-1.1f, -1f), V(-1.1f, -0.72f), V(-0.62f, -0.30f), V(-0.30f, 0.25f), V(0.05f, 0.62f), V(0.35f, 0.55f), V(0.30f, -0.1f), V(0.46f, -0.62f), V(0.95f, -0.86f), V(0.95f, -1f) });
            float curl = Mathf.Max(Circle(p, V(0.20f, 0.30f), 0.50f), -Circle(p, V(0.44f, 0.10f), 0.40f));
            float d = Mathf.Min(back, curl);
            d = Mathf.Max(d, -Circle(p, V(0.46f, 0.02f), 0.36f));
            Layer(ref c, C(0x0D4F7A), d - 0.04f);
            Layer(ref c, Color.Lerp(C(0x1272A8), C(0x4FD0DA), Mathf.Clamp01(p.y * 0.6f + 0.55f)), d);
            for (int i = 0; i < 3; i++) Layer(ref c, new Color(1f, 1f, 1f, 0.35f), Mathf.Max(d, Mathf.Abs(Circle(p, V(0.55f, 0.02f), 0.55f + i * 0.2f)) - 0.02f));
            float foam = float.MaxValue;
            foreach (var (x, y, r) in new[] { (-0.18f, 0.62f, 0.11f), (0.02f, 0.76f, 0.14f), (0.24f, 0.80f, 0.15f), (0.46f, 0.72f, 0.14f), (0.63f, 0.56f, 0.12f), (0.71f, 0.38f, 0.10f), (0.5f, -0.78f, 0.12f), (0.72f, -0.84f, 0.12f), (0.9f, -0.9f, 0.09f) })
                foam = Mathf.Min(foam, Circle(p, V(x, y), r));
            Layer(ref c, Color.white, foam);
            return c;
        });

        // A packed snowball, with ridges so you can see it roll.
        public static Sprite Snowball => Get("snowball", 256, p =>
        {
            Color c = Color.clear;
            float a = Mathf.Atan2(p.y, p.x), lump = 0.90f + 0.022f * Mathf.Sin(a * 7f) + 0.014f * Mathf.Sin(a * 12f + 1f), d = p.magnitude - lump;
            Layer(ref c, C(0x8DB9DC), d - 0.05f);
            Layer(ref c, Color.Lerp(C(0xCFE6F6), Color.white, Mathf.Clamp01(1.35f - p.magnitude * 0.95f)), d);
            Color groove = new Color(0.60f, 0.78f, 0.91f, 0.75f);
            Layer(ref c, groove, Min(Arc(p, V(0.05f, 0.02f), 0.30f, 20f, 250f), Arc(p, V(-0.02f, 0.0f), 0.56f, 130f, 330f), Arc(p, V(0.0f, 0.04f), 0.72f, -50f, 80f)) - 0.028f);
            Layer(ref c, groove, Min(Circle(p, V(0.36f, 0.42f), 0.05f), Circle(p, V(-0.50f, -0.10f), 0.04f), Circle(p, V(0.22f, -0.60f), 0.045f), Circle(p, V(-0.12f, 0.70f), 0.035f)));
            return c;
        });

        // A paper shredder with a toothy grin: cards go in at the top, strips come out of its mouth.
        public static Sprite Shredder => Get("shredder", 256, p =>
        {
            Color c = Color.clear;
            float body = Block(p, 0f, -0.14f, 0.82f, 0.46f, 0.14f), lid = Block(p, 0f, 0.40f, 0.92f, 0.14f, 0.07f), feet = Min(Block(p, -0.52f, -0.64f, 0.16f, 0.07f, 0.04f), Block(p, 0.52f, -0.64f, 0.16f, 0.07f, 0.04f));
            Layer(ref c, Ink, Min(body, lid, feet) - 0.045f);
            Layer(ref c, C(0x2B3440), feet);
            Layer(ref c, Color.Lerp(C(0x3C6E9E), C(0x5FA0D6), Mathf.Clamp01(p.y + 0.6f)), body);
            Layer(ref c, C(0xE0584A), lid);
            Layer(ref c, C(0xF58A78), Mathf.Max(lid, Mathf.Abs(p.y - 0.48f) - 0.025f));
            Layer(ref c, Ink, Block(p, 0f, 0.40f, 0.62f, 0.035f, 0.03f));
            float eyes = Min(Circle(p, V(-0.30f, 0.06f), 0.15f), Circle(p, V(0.30f, 0.06f), 0.15f));
            Layer(ref c, Ink, eyes - 0.03f);
            Layer(ref c, Cream, eyes);
            Layer(ref c, Ink, Min(Circle(p, V(-0.26f, 0.08f), 0.07f), Circle(p, V(0.26f, 0.08f), 0.07f)));
            Layer(ref c, Ink, Min(Line(p, -0.48f, 0.27f, -0.16f, 0.17f, 0.035f), Line(p, 0.48f, 0.27f, 0.16f, 0.17f, 0.035f)));
            float mouth = Block(p, 0f, -0.34f, 0.60f, 0.15f, 0.08f), saw = Mathf.Abs(Mathf.Repeat(p.x * 6f, 1f) - 0.5f) * 2f;
            Layer(ref c, Ink, mouth - 0.02f);
            Layer(ref c, C(0x4A1420), mouth);
            Layer(ref c, Cream, Mathf.Max(mouth, -0.21f - 0.11f * saw - p.y));
            Layer(ref c, C(0x7BE36A), Circle(p, V(0.68f, -0.02f), 0.05f));
            return c;
        });

        // A great wooden mallet, handle down.
        public static Sprite Mallet => Get("mallet", 256, p =>
        {
            Color c = Color.clear;
            float handle = Block(p, 0f, -0.34f, 0.075f, 0.60f, 0.06f), head = Block(p, 0f, 0.58f, 0.60f, 0.32f, 0.12f);
            Layer(ref c, Ink, Min(handle, head) - 0.05f);
            Layer(ref c, C(0xC98F4E), handle);
            Layer(ref c, C(0xC23B32), Mathf.Max(handle, p.y + 0.62f));
            Layer(ref c, Color.Lerp(C(0x9A5A2A), C(0xD08A4A), Mathf.Clamp01((p.y - 0.26f) * 1.6f)), head);
            Layer(ref c, new Color(0.45f, 0.24f, 0.10f, 0.55f), Mathf.Max(head, Min(Mathf.Abs(p.y - 0.48f - 0.03f * Mathf.Sin(p.x * 7f)), Mathf.Abs(p.y - 0.68f - 0.03f * Mathf.Sin(p.x * 6f + 2f))) - 0.014f));
            Layer(ref c, C(0xF2C24D), Mathf.Max(head, Mathf.Abs(Mathf.Abs(p.x) - 0.40f) - 0.06f));
            Layer(ref c, C(0xFFE9A8), Mathf.Max(head, Mathf.Max(Mathf.Abs(Mathf.Abs(p.x) - 0.40f) - 0.06f, Mathf.Abs(p.y - 0.74f) - 0.04f)));
            return c;
        });

        // A very round frog.
        public static Sprite Frog => Get("frog", 256, p =>
        {
            Color c = Color.clear, skin = C(0x5DB947), dark = C(0x3C8A33);
            float body = Oval(p, -0.04f, -0.42f, 0.64f, 0.48f), head = Oval(p, 0.02f, 0.06f, 0.70f, 0.42f), lumps = Min(Circle(p, V(-0.28f, 0.46f), 0.25f), Circle(p, V(0.34f, 0.46f), 0.25f));
            float legs = Min(Oval(p, -0.58f, -0.62f, 0.27f, 0.28f), Oval(p, 0.50f, -0.64f, 0.24f, 0.26f)), feet = Min(Oval(p, -0.52f, -0.88f, 0.32f, 0.09f), Oval(p, 0.50f, -0.88f, 0.32f, 0.09f));
            Layer(ref c, Ink, Min(body, head, lumps, legs, feet) - 0.04f);
            Layer(ref c, skin, body);
            Layer(ref c, C(0xE6F2B0), Mathf.Max(body, Oval(p, 0.02f, -0.50f, 0.42f, 0.42f)));
            Layer(ref c, dark, legs);
            Layer(ref c, skin, Min(legs + 0.035f, feet));
            Layer(ref c, skin, Min(head, lumps));
            Layer(ref c, dark, Min(Circle(p, V(-0.52f, 0.16f), 0.05f), Circle(p, V(-0.42f, 0.27f), 0.035f), Circle(p, V(-0.58f, 0.03f), 0.035f)));
            Layer(ref c, Cream, Min(Circle(p, V(-0.26f, 0.49f), 0.17f), Circle(p, V(0.36f, 0.49f), 0.17f)));
            Layer(ref c, Ink, Min(Circle(p, V(-0.21f, 0.47f), 0.10f), Circle(p, V(0.41f, 0.47f), 0.10f)));
            Layer(ref c, Color.white, Min(Circle(p, V(-0.25f, 0.52f), 0.035f), Circle(p, V(0.37f, 0.52f), 0.035f)));
            Layer(ref c, new Color(1f, 0.55f, 0.55f, 0.55f), Min(Circle(p, V(-0.42f, -0.02f), 0.10f), Circle(p, V(0.58f, 0.02f), 0.08f)));
            Layer(ref c, Ink, Min(Circle(p, V(0.08f, 0.22f), 0.018f), Circle(p, V(0.18f, 0.22f), 0.018f)));
            float grin = Mathf.Max(Oval(p, 0.14f, 0.04f, 0.42f, 0.22f), p.y - 0.06f);
            Layer(ref c, Ink, grin - 0.02f);
            Layer(ref c, C(0x7A1F33), grin);
            Layer(ref c, C(0xFF7389), Mathf.Max(grin, Oval(p, 0.20f, -0.14f, 0.26f, 0.12f)));
            return c;
        });

        // A flying saucer with its little green pilot.
        public static Sprite Saucer => Get("saucer", 256, p =>
        {
            Color c = Color.clear;
            float dome = Mathf.Max(Oval(p, 0f, 0.14f, 0.44f, 0.56f), -p.y), hull = Oval(p, 0f, 0f, 0.94f, 0.25f), under = Oval(p, 0f, -0.17f, 0.46f, 0.15f);
            Layer(ref c, Ink, Min(dome, hull, under) - 0.04f);
            Layer(ref c, new Color(0.62f, 0.90f, 1f, 0.75f), dome);
            float alien = Min(Oval(p, 0f, 0.34f, 0.22f, 0.19f), Oval(p, 0f, 0.22f, 0.13f, 0.16f));
            Layer(ref c, Ink, Mathf.Max(alien - 0.025f, dome));
            Layer(ref c, C(0x7BDD5A), alien);
            Layer(ref c, Ink, Min(Oval(Rotate(p - V(-0.10f, 0.34f), -25f), 0f, 0f, 0.055f, 0.085f), Oval(Rotate(p - V(0.10f, 0.34f), 25f), 0f, 0f, 0.055f, 0.085f)));
            Layer(ref c, Color.white, Min(Circle(p, V(-0.09f, 0.38f), 0.018f), Circle(p, V(0.11f, 0.38f), 0.018f)));
            Layer(ref c, Ink, Line(p, -0.04f, 0.20f, 0.05f, 0.21f, 0.012f));
            Layer(ref c, new Color(1f, 1f, 1f, 0.6f), Mathf.Max(dome, Line(p, -0.30f, 0.28f, -0.20f, 0.52f, 0.03f)));
            Layer(ref c, C(0x6FF0A8), under);
            Layer(ref c, Color.Lerp(C(0x7E57C8), C(0xC9A8FF), Mathf.Clamp01(p.y * 2.2f + 0.5f)), hull);
            Layer(ref c, new Color(1f, 1f, 1f, 0.45f), Mathf.Max(hull, Mathf.Abs(p.y - 0.13f) - 0.018f));
            for (int i = -2; i <= 2; i++)
                Layer(ref c, i % 2 == 0 ? C(0xFFD64A) : C(0xFF6F91), Circle(p, V(i * 0.34f, -0.05f + 0.02f * i * i), 0.065f));
            return c;
        });

        // The saucer's beam: narrow at the top, wide at the bottom, fading out.
        public static Sprite Beam => Get("beam", 128, p =>
        {
            float down = (1f - p.y) * 0.5f, half = Mathf.Lerp(0.16f, 0.96f, down), side = Mathf.Clamp01((half - Mathf.Abs(p.x)) * 9f);
            float bands = 0.82f + 0.18f * Mathf.Sin(p.y * 26f);
            return new Color(1f, 1f, 1f, side * bands * Mathf.Lerp(0.85f, 0.28f, down) * Mathf.Clamp01((1f - down) * 9f));
        });

        // the big pictures in the win celebrations (TableFxWins.cs)

        // A fat gold coin with a spade pressed into it.
        public static Sprite BigCoin => Get("bigcoin", 192, p =>
        {
            Color c = Color.clear;
            float edge = Circle(p, Vector2.zero, 0.92f), face = Circle(p, Vector2.zero, 0.70f);
            Layer(ref c, C(0x8A4E0A), edge);
            Layer(ref c, Color.Lerp(C(0xE08E14), C(0xFFE98A), Mathf.Clamp01((p.y - p.x) * 0.5f + 0.5f)), edge + 0.05f);
            Layer(ref c, C(0xB86C0E), face - 0.03f);
            Layer(ref c, Color.Lerp(C(0xF2A41C), C(0xFFD95A), Mathf.Clamp01((p.y - p.x) * 0.6f + 0.5f)), face);
            float Spade(Vector2 q) => Min(Circle(q, V(-0.17f, -0.06f), 0.20f), Circle(q, V(0.17f, -0.06f), 0.20f), Polygon(q, new[] { V(-0.34f, 0.04f), V(0.34f, 0.04f), V(0f, 0.46f) }),
                Polygon(q, new[] { V(-0.16f, -0.40f), V(0.16f, -0.40f), V(0f, 0.02f) }));
            Layer(ref c, C(0xFFF0A8), Spade(p + V(-0.02f, 0.03f)));
            Layer(ref c, C(0xB5690C), Spade(p));
            Layer(ref c, new Color(1f, 1f, 0.9f, 0.5f), Mathf.Max(face, Mathf.Abs(p.x + p.y * 0.55f + 0.30f) - 0.09f));
            Layer(ref c, new Color(1f, 1f, 1f, 0.9f), Oval(Rotate(p, 42f), 0f, 0.80f, 0.20f, 0.045f));
            return c;
        });

        // A sack of coins for the shop: 1 small, 2 medium, 3 bursting.
        // The Remove Ads badge: a white disc in a red ring, with a slash over the letters.
        public static Sprite NoAdsDisc => Get("noadsdisc", 256, p =>
        {
            Color c = Color.clear;
            float r = p.magnitude;
            Layer(ref c, Ink, r - 0.96f);
            Layer(ref c, C(0xE0262E), r - 0.9f);
            Layer(ref c, Color.Lerp(Color.white, C(0xE9E2DA), Mathf.Clamp01(0.5f - p.y * 0.6f)), r - 0.7f);
            return c;
        });

        public static Sprite NoAdsSlash => Get("noadsslash", 256, p =>
        {
            Color c = Color.clear;
            Layer(ref c, Ink, Line(p, -0.6f, 0.6f, 0.6f, -0.6f, 0.13f));
            Layer(ref c, C(0xE0262E), Line(p, -0.62f, 0.62f, 0.62f, -0.62f, 0.08f));
            return c;
        });

        public static Sprite CoinBag(int fill) => Get("coinbag" + fill, 256, p =>
        {
            Color c = Color.clear;
            float s = fill == 1 ? 1.30f : fill == 2 ? 1.10f : 0.98f;
            var q = p * s + V(0f, fill == 1 ? -0.16f : -0.05f);
            float sack = Min(Oval(q, 0f, -0.22f, 0.62f, 0.56f), Block(q, 0f, -0.56f, 0.50f, 0.20f, 0.16f)), neck = Block(q, 0f, 0.30f, 0.24f, 0.10f, 0.05f);
            float top = Polygon(q, new[] { V(-0.20f, 0.34f), V(0.20f, 0.34f), V(0.40f, 0.62f), V(0.16f, 0.56f), V(0f, 0.68f), V(-0.16f, 0.56f), V(-0.40f, 0.62f) }) - 0.04f;
            void Gold(float x, float y, float r)
            {
                float d = Circle(p, V(x, y), r);
                Layer(ref c, C(0x7A420A), d - 0.02f);
                Layer(ref c, Color.Lerp(C(0xEE9E1C), C(0xFFE98A), Mathf.Clamp01((p.y - y - p.x + x) / r * 0.35f + 0.5f)), d);
                Layer(ref c, C(0xD6861A), Mathf.Abs(d + r * 0.28f) - 0.012f);
            }
            if (fill == 3) { Gold(-0.22f, 0.66f, 0.15f); Gold(0.24f, 0.70f, 0.15f); Gold(0.02f, 0.78f, 0.16f); }
            Layer(ref c, Ink, Min(sack, neck, top) - 0.045f);
            Layer(ref c, Color.Lerp(C(0x9A5A2A), C(0xD89A5A), Mathf.Clamp01(0.55f - q.x * 0.6f + q.y * 0.3f)), Min(sack, top));
            Layer(ref c, new Color(0.35f, 0.17f, 0.06f, 0.35f), Mathf.Max(sack, Mathf.Abs(q.x - 0.34f - 0.10f * q.y) - 0.03f));
            Layer(ref c, C(0xE2304A), neck);
            Layer(ref c, C(0xFFD34A), Circle(q, V(0f, -0.22f), 0.28f));
            Layer(ref c, C(0xB5690C), Min(Circle(q, V(-0.08f, -0.26f), 0.095f), Circle(q, V(0.08f, -0.26f), 0.095f), Polygon(q, new[] { V(-0.16f, -0.22f), V(0.16f, -0.22f), V(0f, -0.03f) }), Polygon(q, new[] { V(-0.07f, -0.42f), V(0.07f, -0.42f), V(0f, -0.22f) })));
            if (fill >= 2) { Gold(-0.66f, -0.72f, 0.16f); Gold(0.64f, -0.74f, 0.17f); }
            if (fill == 3) { Gold(-0.42f, -0.80f, 0.15f); Gold(0.38f, -0.82f, 0.14f); Gold(0.78f, -0.50f, 0.13f); Gold(-0.80f, -0.50f, 0.12f); }
            else if (fill == 1) Gold(0.52f, -0.62f, 0.14f);
            return c;
        });

        // A shiny soap bubble.
        public static Sprite BubbleBall => Get("bubbleball", 192, p =>
        {
            float r = p.magnitude / 0.92f;
            if (r > 1f) return Color.clear;
            Color c = Color.Lerp(C(0xBFF2FF), Color.Lerp(C(0xFFC4F0), C(0x7FE6FF), Mathf.Clamp01(p.x * 0.7f + 0.5f)), r);
            c.a = (0.10f + 0.75f * Mathf.Pow(r, 7f)) * Mathf.Clamp01((1f - r) * 24f);
            float shine = Min(Oval(Rotate(p, 40f), 0f, 0.62f, 0.26f, 0.10f), Circle(p, V(0.42f, -0.46f), 0.07f));
            Layer(ref c, new Color(1f, 1f, 1f, 0.9f), shine);
            return c;
        });

        // A step of the winners' podium: 0 gold, 1 silver, 2 bronze.
        public static Sprite PodiumBlock(int place) => Get("podium" + place, 256, p =>
        {
            Color light = C(new[] { 0xFFE795, 0xF2F6FC, 0xF6BE8C }[place]), dark = C(new[] { 0xC77A14, 0x7F8CA4, 0x96502A }[place]);
            float side = Mathf.Abs(p.x), d = side > 0.86f && p.y > 0.76f ? V((side - 0.86f) / 0.12f, (p.y - 0.76f) / 0.2f).magnitude - 1f : Mathf.Max((side - 0.98f) * 8f, (p.y - 0.96f) * 5f); // round shoulders
            Color c = Color.Lerp(dark, light, Mathf.Clamp01(0.42f + p.y * 0.62f));
            float sheen = Mathf.Repeat(p.x * 0.8f + p.y * 0.35f + 1.2f, 2f) - 1f;
            c = Color.Lerp(c, Color.white, 0.3f * Mathf.Exp(-sheen * sheen * 26f) + 0.12f * Mathf.Exp(-(sheen - 0.32f) * (sheen - 0.32f) * 160f));
            c = Color.Lerp(c, Color.white, 0.75f * Mathf.Clamp01((p.y - 0.86f) * 14f) * Mathf.Clamp01((0.94f - side) * 12f)); // the bright top edge
            c = Color.Lerp(c, dark * 0.7f, 0.55f * Mathf.Clamp01((side - 0.93f) * 22f));
            c.a = Mathf.Clamp01(0.5f - d * 9f);
            return c;
        });

        // A thick white ring, filled round to show how far through a level you are.
        public static Sprite LevelRing => Get("levelring", 256, p => new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - (Mathf.Abs(p.magnitude - 0.87f) - 0.1f) * 128f)));

        // The winner's crown.
        public static Sprite GoldCrown => Get("crown", 320, p =>
        {
            Color c = Color.clear;
            float band = Block(p, 0f, -0.56f, 0.74f, 0.15f, 0.08f);
            float points = Polygon(p, new[] { V(-0.70f, -0.5f), V(0.70f, -0.5f), V(0.84f, 0.34f), V(0.42f, -0.04f), V(0f, 0.62f), V(-0.42f, -0.04f), V(-0.84f, 0.34f) }) - 0.03f;
            float balls = Min(Circle(p, V(0f, 0.72f), 0.13f), Circle(p, V(-0.84f, 0.42f), 0.11f), Circle(p, V(0.84f, 0.42f), 0.11f));
            Layer(ref c, C(0x6B3A08), Min(band, points, balls) - 0.04f);
            Layer(ref c, Color.Lerp(C(0xF2A51E), C(0xFFE98A), Mathf.Clamp01(p.y * 0.7f + 0.55f)), points);
            Layer(ref c, new Color(1f, 1f, 0.85f, 0.55f), Mathf.Max(points, Line(p, -0.66f, 0.02f, -0.56f, -0.36f, 0.035f)));
            Layer(ref c, C(0xFFD34A), band);
            Layer(ref c, C(0xFFF2B0), Mathf.Max(band, Mathf.Abs(p.y + 0.47f) - 0.025f));
            Layer(ref c, C(0xE2304A), Min(balls, Oval(p, 0f, -0.16f, 0.13f, 0.17f)));
            Layer(ref c, C(0x2F7BEA), Min(Oval(p, -0.44f, -0.28f, 0.085f, 0.11f), Oval(p, 0.44f, -0.28f, 0.085f, 0.11f)));
            for (int i = -2; i <= 2; i++) Layer(ref c, i % 2 == 0 ? C(0x39C07A) : Color.white, Circle(p, V(i * 0.27f, -0.57f), 0.065f));
            Layer(ref c, new Color(1f, 1f, 1f, 0.85f), Min(Circle(p, V(-0.04f, 0.76f), 0.035f), Circle(p, V(-0.87f, 0.45f), 0.03f), Circle(p, V(0.81f, 0.45f), 0.03f), Circle(p, V(-0.04f, -0.10f), 0.035f)));
            return c;
        });

        // A gold cup with a 1 on it.
        public static Sprite Trophy => Get("trophy", 256, p =>
        {
            Color c = Color.clear;
            float cup = Mathf.Max(Oval(p, 0f, 0.62f, 0.52f, 0.92f), p.y - 0.66f), rim = Block(p, 0f, 0.68f, 0.58f, 0.07f, 0.05f);
            float ears = Min(Mathf.Abs(Oval(p, -0.56f, 0.32f, 0.26f, 0.28f)) - 0.05f, Mathf.Abs(Oval(p, 0.56f, 0.32f, 0.26f, 0.28f)) - 0.05f);
            float stem = Block(p, 0f, -0.40f, 0.09f, 0.18f, 0.03f), foot = Block(p, 0f, -0.60f, 0.30f, 0.07f, 0.04f), plinth = Block(p, 0f, -0.80f, 0.42f, 0.14f, 0.04f);
            Layer(ref c, C(0x6B3A08), Min(cup, rim, ears, stem, foot, plinth) - 0.04f);
            Layer(ref c, C(0xF0A92A), Min(ears, stem));
            Layer(ref c, Color.Lerp(C(0xEE9E1C), C(0xFFE681), Mathf.Clamp01(0.75f - Mathf.Abs(p.x + 0.16f) * 1.5f)), cup);
            Layer(ref c, C(0xFFE27A), Min(rim, foot));
            Layer(ref c, C(0x5A2F1A), plinth);
            Layer(ref c, C(0xFFD34A), Block(p, 0f, -0.80f, 0.22f, 0.06f, 0.02f));
            // The 1 reads the same when the right-hand cup is mirrored.
            Layer(ref c, C(0x8A4A0C), Min(Line(p, 0f, 0.44f, 0f, 0.00f, 0.065f), Line(p, -0.13f, 0.00f, 0.13f, 0.00f, 0.045f)));
            Layer(ref c, new Color(1f, 1f, 1f, 0.6f), Mathf.Max(cup, Line(p, -0.36f, 0.52f, -0.28f, 0.06f, 0.04f)));
            return c;
        });

        // A red rocket with a gold nose, standing up.
        public static Sprite Rocket => Get("rocket", 256, p =>
        {
            Color c = Color.clear;
            float body = Block(p, 0f, 0.06f, 0.22f, 0.46f, 0.10f), nose = Polygon(p, new[] { V(-0.28f, 0.48f), V(0.28f, 0.48f), V(0f, 0.92f) }) - 0.02f;
            float fins = Min(Polygon(p, new[] { V(-0.20f, -0.10f), V(-0.20f, -0.44f), V(-0.50f, -0.58f) }), Polygon(p, new[] { V(0.20f, -0.10f), V(0.20f, -0.44f), V(0.50f, -0.58f) })) - 0.03f;
            float flame = Min(Oval(p, 0f, -0.58f, 0.17f, 0.16f), Polygon(p, new[] { V(-0.15f, -0.62f), V(0.15f, -0.62f), V(0f, -0.94f) }));
            Layer(ref c, C(0xFF7A1E), flame - 0.03f);
            Layer(ref c, C(0xFFE067), flame + 0.05f);
            Layer(ref c, Ink, Min(body, nose, fins) - 0.04f);
            Layer(ref c, C(0x2F7BEA), fins);
            Layer(ref c, C(0xE2304A), body);
            Layer(ref c, Cream, Mathf.Max(body, Mathf.Abs(Mathf.Repeat(p.y * 3f + p.x * 1.6f, 1f) - 0.5f) - 0.22f));
            Layer(ref c, C(0xFFD34A), nose);
            Layer(ref c, new Color(1f, 1f, 1f, 0.5f), Mathf.Max(body, Mathf.Abs(p.x + 0.12f) - 0.025f));
            return c;
        });

        private static readonly Vector2[] FatStar = MakeFatStar();
        private static Vector2[] MakeFatStar()
        {
            var v = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * (0.5f + i / 5f), r = i % 2 == 0 ? 0.82f : 0.43f;
                v[i] = V(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            return v;
        }

        // A fat gold star, grinning.
        public static Sprite WinStar => Get("winstar", 256, p =>
        {
            Color c = Color.clear;
            float d = Polygon(p, FatStar) - 0.10f;
            Layer(ref c, C(0x8A4A0C), d - 0.045f);
            Layer(ref c, Color.Lerp(C(0xFFB01E), C(0xFFF09A), Mathf.Clamp01(p.y * 0.7f + 0.5f)), d);
            Layer(ref c, Ink, Min(Oval(p, -0.18f, 0.08f, 0.07f, 0.12f), Oval(p, 0.18f, 0.08f, 0.07f, 0.12f)));
            Layer(ref c, Color.white, Min(Circle(p, V(-0.20f, 0.13f), 0.028f), Circle(p, V(0.16f, 0.13f), 0.028f)));
            float grin = Mathf.Max(Circle(p, V(0f, -0.12f), 0.22f), p.y + 0.12f);
            Layer(ref c, Ink, grin - 0.02f);
            Layer(ref c, C(0xC2334A), grin);
            Layer(ref c, new Color(1f, 0.5f, 0.35f, 0.6f), Min(Circle(p, V(-0.36f, -0.06f), 0.07f), Circle(p, V(0.36f, -0.06f), 0.07f)));
            return c;
        });

        // A glowing neon 1 in a ring.
        public static Sprite NeonOne => Get("neonone", 256, p =>
        {
            float one = Min(Line(p, 0f, 0.48f, 0f, -0.44f, 0f), Line(p, -0.24f, -0.44f, 0.24f, -0.44f, 0f)), ring = Mathf.Abs(p.magnitude - 0.78f), d = Mathf.Min(one, ring);
            Color c = Color.Lerp(one < ring ? C(0x3DF2FF) : C(0xFF4FD8), Color.white, Mathf.Clamp01(1f - d * 22f));
            c.a = Mathf.Clamp01(Mathf.Clamp01(1.6f - d * 26f) + 0.5f * Mathf.Exp(-d * 13f)) * Mathf.Clamp01((1f - p.magnitude) * 8f);
            return c;
        });

        // A waving chequered flag on a pole.
        public static Sprite Flag => Get("flag", 256, p =>
        {
            Color c = Color.clear;
            var q = V(p.x, p.y - 0.07f * Mathf.Sin(p.x * 5f + 1f));
            float cloth = Block(q, 0.10f, 0.28f, 0.82f, 0.50f, 0.03f), pole = Line(p, -0.74f, -0.92f, -0.74f, 0.84f, 0.045f);
            Layer(ref c, Ink, Min(cloth, pole) - 0.035f);
            bool dark = (Mathf.FloorToInt((q.x + 2f) / 0.273f) + Mathf.FloorToInt((q.y + 2f) / 0.25f)) % 2 == 0;
            Layer(ref c, dark ? C(0x16161C) : Color.white, cloth);
            Layer(ref c, new Color(0f, 0f, 0f, 0.22f * Mathf.Clamp01(Mathf.Sin(p.x * 5f + 2.6f))), cloth);
            Layer(ref c, C(0xF03A42), pole);
            Layer(ref c, C(0xFFD34A), Circle(p, V(-0.74f, 0.86f), 0.08f));
            return c;
        });

        // One great snowflake.
        public static Sprite Flake => Get("flake", 256, p =>
        {
            Color c = Color.clear;
            float a = Mathf.Repeat(Mathf.Atan2(p.x, p.y) + Mathf.PI / 6f, Mathf.PI / 3f) - Mathf.PI / 6f, r = p.magnitude;
            var q = V(Mathf.Abs(Mathf.Sin(a) * r), Mathf.Cos(a) * r);
            float d = Min(Line(q, 0f, 0f, 0f, 0.86f, 0.045f), Line(q, 0f, 0.46f, 0.20f, 0.66f, 0.04f), Line(q, 0f, 0.66f, 0.13f, 0.80f, 0.035f), Line(q, 0f, 0.24f, 0.11f, 0.36f, 0.035f));
            Layer(ref c, C(0x3F8FD0), d - 0.04f);
            Layer(ref c, Color.Lerp(Color.white, C(0xBFE6FF), r), d);
            return c;
        });

        // A pink and white blossom.
        public static Sprite Flower => Get("flower", 256, p =>
        {
            Color c = Color.clear;
            float petals = float.MaxValue, leaves = float.MaxValue;
            for (int i = 0; i < 6; i++)
            {
                petals = Mathf.Min(petals, Oval(Rotate(p, i * 60f), 0f, 0.48f, 0.25f, 0.36f));
                leaves = Mathf.Min(leaves, Oval(Rotate(p, i * 60f + 30f), 0f, 0.62f, 0.14f, 0.32f));
            }
            Layer(ref c, C(0x1E6B40), Mathf.Min(petals, leaves) - 0.04f);
            Layer(ref c, C(0x4FD98A), leaves);
            Layer(ref c, C(0xB23A6E), petals - 0.03f);
            Layer(ref c, Color.Lerp(C(0xFFF6FA), C(0xFF9CC4), Mathf.Clamp01(1.25f - p.magnitude * 1.4f)), petals);
            Layer(ref c, C(0xE8A21E), Circle(p, Vector2.zero, 0.20f));
            Layer(ref c, C(0xFFE067), Circle(p, V(-0.03f, 0.03f), 0.15f));
            return c;
        });

        // The Aurora Wings level rewards (WingArt).
        public static Sprite AuroraWing => Resources.Load<Sprite>("Frames/part_wing");
        public static Sprite Feather(int layer) => feathers[layer] != null ? feathers[layer] : feathers[layer] = WorldStore.Take<Sprite>("Worlds/Bits/feather_" + layer);
        private static readonly Sprite[] feathers = new Sprite[ThemeArt.WingLayers];
        public static Sprite StarCrown => Resources.Load<Sprite>("Frames/part_crown");
        public static Sprite SkyCrown => skyCrown != null ? skyCrown : skyCrown = WorldStore.Take<Sprite>("Worlds/Bits/heaven_crown");
        private static Sprite skyCrown;
        public static Sprite HaloRing => haloRing != null ? haloRing : haloRing = WorldStore.Take<Sprite>("Worlds/Bits/heaven_ring");
        private static Sprite haloRing;
        public static Sprite LightPillar => Get("lightpillar", 192, p => ThemeArt.SoftPillar(p));
        public static Sprite WingedCard => Get("wingedcard", 256, p => ThemeArt.WingedAce(p, 2f / 256f));

        // The hall seen in the glass of Shattered Illusion.
        public static Texture2D IllusionHall => illusionHall != null ? illusionHall : illusionHall = WorldStore.Take<Texture2D>("Worlds/Mirrors_small");
        private static Texture2D illusionHall;

        // Violet glass, bursting: the pieces part further the nearer they are to the edge.
        public static Sprite BrokenGlass => Get("brokenglass", 256, p =>
        {
            Vector2 Seed(int x, int y) => V((x + ArtNoise.Hash(x + 40, y + 7)) * 0.36f, (y + ArtNoise.Hash(x + 9, y + 60)) * 0.36f);
            Vector2 q = p / (1f + 0.16f * p.magnitude), best = Vector2.zero;
            float near = 9f, second = 9f;
            int cx = Mathf.FloorToInt(q.x / 0.36f), cy = Mathf.FloorToInt(q.y / 0.36f), id = 0;
            for (int x = cx - 2; x <= cx + 2; x++)
                for (int y = cy - 2; y <= cy + 2; y++)
                {
                    Vector2 at = Seed(x, y);
                    float d = (q - at).sqrMagnitude;
                    if (d < near) { second = near; near = d; best = at; id = x * 31 + y; }
                    else if (d < second) second = d;
                }
            Color c = new Color(0.62f, 0.3f, 1f, 0.55f * Mathf.Exp(-p.sqrMagnitude * 3f));
            if (best.magnitude > 0.76f) return c;
            float edge = Mathf.Sqrt(second) - Mathf.Sqrt(near), gap = 0.012f + 0.09f * best.magnitude, shade = ArtNoise.Hash(id, 3);
            Color glass = Color.Lerp(C(0x5A22C8), C(0xE8C4FF), Mathf.Clamp01(0.25f + 0.5f * shade + 0.7f * (q.y - best.y) + 0.5f * (q.x - best.x)));
            Layer(ref c, Color.white, gap - edge);
            Layer(ref c, glass, gap + 0.04f - edge);
            return c;
        });

        // Fire, moving: a clump of flames with its foot at the bottom.
        public const int FlameFrames = 10;
        public static Sprite Flames(int frame)
        {
            frame = ((frame % FlameFrames) + FlameFrames) % FlameFrames;
            float t = frame / (float)FlameFrames;
            return Get("flames" + frame, 128, p =>
            {
                float h = (p.y + 1f) * 0.5f;
                float Rise(Vector2 at, float up) => Mathf.Lerp(ArtNoise.Cloud(at - V(0f, t * up)), ArtNoise.Cloud(at - V(0f, (t - 1f) * up)), t); // the last frame runs into the first
                var q = V(p.x * 2.1f + 5f, p.y + 5f);
                q.x += 0.5f * (Rise(q * 0.9f + V(9f, 3f), 0.9f) - 0.5f) * (0.4f + h);
                float large = Rise(q, 1.7f), fine = Rise(q * 2.3f + V(4f, 7f), 2.6f), across = Mathf.Abs(p.x) * (0.86f + 0.5f * h);
                float heat = 1.18f - h * 1.25f - across * across * 1.05f + (large - 0.5f) * 1.75f + (fine - 0.5f) * 0.7f;
                Color c = Color.Lerp(C(0xC8200A), C(0xFF6A12), Smooth(0.12f, 0.42f, heat));
                c = Color.Lerp(c, C(0xFFC234), Smooth(0.38f, 0.72f, heat));
                c = Color.Lerp(c, C(0xFFFADC), Smooth(0.75f, 1.15f, heat));
                c.a = Smooth(0.05f, 0.26f, heat) * Smooth(1f, 0.82f, Mathf.Abs(p.x)) * Smooth(1f, 0.88f, h) * Smooth(0f, 0.24f, h - 0.06f * Mathf.Sin(p.x * 7f));
                return c;
            });
        }

        // 0 to 1 as x goes from one number to the other, easing at both ends.
        private static float Smooth(float from, float to, float x)
        {
            float k = Mathf.Clamp01((x - from) / (to - from));
            return k * k * (3f - 2f * k);
        }

        // A turning tornado. It repeats three times round, so a third of a turn loops.
        public const int TornadoFrames = 8;
        public static Sprite Tornado(int frame)
        {
            frame = ((frame % TornadoFrames) + TornadoFrames) % TornadoFrames;
            float turned = frame / (float)TornadoFrames * Mathf.PI * 2f;
            return Get("tornado" + frame, 256, p =>
            {
                float h = (p.y + 1f) * 0.5f, wide = Mathf.Lerp(0.09f, 0.90f, Mathf.Pow(h, 1.45f)), x = (p.x - 0.09f * Mathf.Sin(h * 5.2f) * (1f - h)) / wide;
                float ragged = 1f + 0.16f * (ArtNoise.Noise(V(h * 22f, 3f + (x > 0f ? 9f : 0f))) - 0.5f);
                if (Mathf.Abs(x) > ragged) return Color.clear;
                float round = Mathf.Asin(Mathf.Clamp(x / ragged, -1f, 1f)), near = WindOn(round, h, turned), far = WindOn(Mathf.PI - round, h, turned);
                float side = Mathf.Abs(x / ragged), a = Mathf.Clamp01(near * 0.95f + far * 0.30f + 0.16f + 0.25f * side * side) * Mathf.Clamp01((1f - side) * 7f) * Mathf.Clamp01((1f - h) * 5f) * Mathf.Clamp01(h * 9f);
                Color c = Color.Lerp(C(0x1E6A72), C(0x6FE8DC), Mathf.Clamp01(near * 1.2f + 0.15f));
                c = Color.Lerp(c, Color.white, Mathf.Clamp01(near * 1.5f - 0.55f) * (0.75f - 0.25f * x));
                c *= 0.72f + 0.28f * Mathf.Cos(round + 0.6f);
                c.a = a;
                return c;
            });
        }

        private static float WindOn(float round, float h, float turned)
        {
            float a = round * 3f + turned + h * 7f;
            var q = V(Mathf.Sin(a), Mathf.Cos(a));
            float streak = ArtNoise.Noise(q * 0.9f + V(h * 30f + 5f, h * 17f + 9f)) * 0.65f + ArtNoise.Noise(q * 1.7f + V(h * 58f + 40f, 7f - h * 21f)) * 0.35f;
            return Mathf.Clamp01((streak - 0.36f) * 2.5f);
        }

        // A low black racing car, all wedge and wing, seen from the side.
        public static Sprite RaceCar => Get("racecar", 512, p =>
        {
            Color c = Color.clear;
            Color red = C(0xE8202E), steel = C(0xC9CED8);
            Layer(ref c, C(0x0B0B10), Min(Line(p, -0.80f, 0.06f, -0.86f, 0.27f, 0.016f), Line(p, -0.68f, 0.06f, -0.74f, 0.27f, 0.016f)));      // the wing, on its struts
            Layer(ref c, C(0x0B0B10), Block(p, -0.82f, 0.285f, 0.15f, 0.030f, 0.02f, -5f));
            Layer(ref c, red, Block(p, -0.82f, 0.290f, 0.13f, 0.012f, 0.01f, -5f));
            float body = Polygon(p, CarBody) - 0.02f;
            Layer(ref c, C(0x07070B), body - 0.012f);
            float weave = (Mathf.FloorToInt(p.x * 70f) + Mathf.FloorToInt(p.y * 70f)) % 2 == 0 ? 0.05f : 0f; // woven carbon
            Color skin = Color.Lerp(C(0x15161C), C(0x4A4E5C), Mathf.Clamp01((p.y + 0.02f) * 3.4f)) + new Color(weave, weave, weave * 1.2f, 0f);
            Layer(ref c, skin, body);
            Layer(ref c, C(0x9AA3B8), Mathf.Max(Mathf.Abs(body + 0.022f) - 0.006f, 0.02f - p.y));                                             // light along the top edge
            float dart = Mathf.Max(Polygon(p, CarDart), body + 0.012f);
            Layer(ref c, red, dart);
            Layer(ref c, Color.white, Mathf.Max(Mathf.Abs(dart + 0.004f) - 0.004f, body + 0.012f));
            Layer(ref c, C(0x05060A), Polygon(p, CarGlass) - 0.022f);
            Layer(ref c, Color.Lerp(C(0x16304C), C(0x8FD0FF), Mathf.Clamp01((p.y - 0.07f) * 5.5f + p.x * 0.8f)), Polygon(p, CarGlass) - 0.008f);
            Layer(ref c, new Color(1f, 1f, 1f, 0.7f), Line(p, 0.02f, 0.10f, 0.10f, 0.18f, 0.008f));
            for (int i = 0; i < 3; i++) Layer(ref c, C(0x05060A), Line(p, -0.40f + i * 0.07f, 0.01f, -0.36f + i * 0.07f, 0.08f, 0.012f));             // vents
            Layer(ref c, C(0x05060A), Block(p, 0.02f, -0.195f, 0.94f, 0.016f, 0.012f));
            Layer(ref c, red, Block(p, 0.0f, -0.178f, 0.34f, 0.007f, 0.004f));
            Layer(ref c, C(0xFFF6D8), Line(p, 0.72f, -0.035f, 0.84f, -0.070f, 0.018f));                                                       // lamps
            Layer(ref c, C(0xFF5048), Block(p, -0.925f, 0.045f, 0.012f, 0.05f, 0.01f));
            foreach (float x in CarWheels) Layer(ref c, C(0x030305), Oval(p, x, -0.125f, 0.182f, 0.182f));
            return c;
        });
        private static readonly Vector2[] CarBody =
        {
            V(0.95f, -0.17f), V(0.90f, -0.10f), V(0.66f, 0.01f), V(0.34f, 0.06f), V(0.14f, 0.20f), V(-0.06f, 0.235f), V(-0.30f, 0.17f), V(-0.62f, 0.10f), V(-0.90f, 0.09f), V(-0.91f, -0.15f), V(-0.40f, -0.18f), V(0.40f, -0.18f)
        };
        private static readonly Vector2[] CarGlass = { V(0.27f, 0.075f), V(0.12f, 0.175f), V(-0.05f, 0.205f), V(-0.15f, 0.175f), V(-0.10f, 0.09f) };
        private static readonly Vector2[] CarDart = { V(0.88f, -0.13f), V(0.36f, 0.015f), V(-0.88f, 0.045f), V(-0.88f, -0.02f), V(0.20f, -0.055f) };
        public static readonly float[] CarWheels = { 0.575f, -0.585f }; // where they go, as shares of half the car's length (and -0.14 down)

        public static Sprite RaceWheel => Get("racewheel", 128, p =>
        {
            Color c = Color.clear;
            float r = p.magnitude;
            Layer(ref c, C(0x0C0C10), r - 0.97f);
            Layer(ref c, C(0xE8202E), Mathf.Abs(r - 0.80f) - 0.035f);
            Layer(ref c, C(0x25262E), r - 0.64f);
            float a = Mathf.Repeat(Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f) * 5f, 1f) - 0.5f;
            Layer(ref c, Color.Lerp(C(0x7E8494), C(0xE8ECF4), 0.5f + 0.5f * p.y), Mathf.Max(Mathf.Abs(a) * r * 1.25f - 0.10f, r - 0.62f));
            Layer(ref c, C(0xC9CED8), Mathf.Abs(r - 0.62f) - 0.035f);
            Layer(ref c, C(0xE8202E), r - 0.13f);
            return c;
        });

        // A spiral galaxy, seen from above.
        public static Sprite Galaxy => Get("galaxy", 384, p =>
        {
            float r = p.magnitude + 0.0001f, a = Mathf.Atan2(p.y, p.x);
            if (r > 1f) return Color.clear;
            float dust = ArtNoise.Cloud(p * 5f + V(9f, 9f)), phase = 2f * a - 5.4f * Mathf.Log(r + 0.05f), arm = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(phase), 2f), edge = Smooth(1f, 0.25f, r);
            float light = edge * (0.14f + 1.5f * arm * (0.3f + 1.3f * dust)) + 1.4f * Mathf.Exp(-r * 8f);
            float star = ArtNoise.Hash(Mathf.FloorToInt((p.x + 2f) * 95f), Mathf.FloorToInt((p.y + 2f) * 95f)), twinkle = star > 0.975f ? edge * (0.4f + arm) : 0f;
            Color c = Color.Lerp(C(0xFFE9B8), Color.Lerp(C(0x7AA8FF), C(0xF07AE0), Smooth(0.42f, 0.62f, dust)), Smooth(0.04f, 0.5f, r));
            c = Color.Lerp(c, Color.white, Mathf.Clamp01(light - 0.7f + twinkle));
            c = Color.Lerp(C(0x2A1470), c, Mathf.Clamp01(light * 1.6f + twinkle));
            c.a = Mathf.Clamp01(light * 1.5f + twinkle + 0.45f * edge * Smooth(0.3f, 0.6f, dust));
            return c;
        });

        // A ragged tear in the air: stars and violet cloud inside, burning at the edges.
        public static Sprite Tear => Get("tear", 384, p =>
        {
            float along = Mathf.Clamp01(1f - p.x * p.x / 0.92f), rag = 0.10f * (ArtNoise.Cloud(V(p.x * 7f, p.y > 0f ? 3f : 30f)) * 2f - 1f) + 0.05f * (ArtNoise.Cloud(V(p.x * 19f, p.y > 0f ? 13f : 50f)) * 2f - 1f);
            float half = 0.56f * Mathf.Pow(along, 0.8f) + rag * Mathf.Clamp01(along * 3f), d = Mathf.Abs(p.y) - half;
            if (Mathf.Abs(p.x) > 0.96f) return Color.clear;
            if (d > 0f) return Color.Lerp(new Color(0.62f, 0.25f, 1f, 0.95f * Mathf.Exp(-d * 11f) * Mathf.Clamp01(along * 4f)), new Color(1f, 0.9f, 1f, 1f), Mathf.Exp(-d * 60f) * Mathf.Clamp01(along * 4f));
            float cloud = ArtNoise.Cloud(V(p.x * 4.5f + 3f, p.y * 2.2f + 8f)), cloud2 = ArtNoise.Cloud(V(p.x * 8f + 20f, p.y * 4f));
            Color c = Color.Lerp(C(0x05010E), C(0x4A14A0), Mathf.Clamp01(cloud * 2.4f - 0.85f));
            c = Color.Lerp(c, C(0xE05AE8), Mathf.Clamp01(cloud2 * 3f - 1.7f) * 0.55f);
            float star = ArtNoise.Hash(Mathf.FloorToInt((p.x + 2f) * 110f), Mathf.FloorToInt((p.y + 2f) * 50f));
            c = Color.Lerp(c, Color.white, star > 0.985f ? 0.9f : 0f);
            c = Color.Lerp(c, C(0xA04AFF), Mathf.Exp(d * 9f) * 0.8f);
            c = Color.Lerp(c, C(0xFFF0FF), Mathf.Exp(d * 34f));
            c.a = 1f;
            return c;
        });

        // The chip that overloads.
        public static Sprite MicroChip => Get("microchip", 256, p =>
        {
            Color c = Color.clear, glow = C(0x3AF0FF);
            var a = V(Mathf.Abs(p.x), Mathf.Abs(p.y));
            float side = a.x > a.y ? a.y : a.x, pin = Mathf.Abs(side / 0.17f - Mathf.Round(side / 0.17f)) * 0.17f - 0.042f;
            Layer(ref c, C(0xD8E4F0), Mathf.Max(pin, Mathf.Max(Mathf.Max(a.x, a.y) - 0.84f, side - 0.45f)));
            float body = Block(p, 0f, 0f, 0.64f, 0.64f, 0.07f);
            Layer(ref c, C(0x0A0E1C), body);
            Layer(ref c, Color.Lerp(C(0x1C2440), C(0x3A4674), Mathf.Clamp01(0.5f + p.y * 0.6f - p.x * 0.3f)), body + 0.05f);
            Layer(ref c, glow, Mathf.Abs(body + 0.14f) - 0.016f);
            Layer(ref c, new Color(glow.r, glow.g, glow.b, 0.35f), Circle(p, Vector2.zero, 0.36f));
            var bolt = new[] { V(0.08f, 0.36f), V(-0.22f, -0.04f), V(-0.03f, -0.04f), V(-0.08f, -0.36f), V(0.22f, 0.06f), V(0.03f, 0.06f) };
            Layer(ref c, Color.white, Polygon(p, bolt));
            Layer(ref c, glow, Circle(p, V(-0.42f, 0.42f), 0.035f));
            return c;
        });

        // The All-Seeing win's eyes in three layers: the white, the iris and the lids.
        private static float Almond(Vector2 p) => Mathf.Abs(p.x) >= 0.98f ? 1f : Mathf.Abs(p.y) - 0.46f * (1f - p.x * p.x / 0.96f); // < 0 inside the eye

        public static Sprite EyeWhite => Get("eyewhite", 192, p =>
        {
            Color c = Color.clear;
            float a = Almond(p);
            Layer(ref c, Color.Lerp(C(0xFFF1EA), C(0xC9837C), Mathf.Clamp01(1f + a * 4f)), a);
            return c;
        });

        public static Sprite EyeIris => Get("eyeiris", 160, p =>
        {
            Color c = Color.clear;
            float r = p.magnitude;
            Layer(ref c, C(0x3A0006), r - 0.92f);
            Layer(ref c, Color.Lerp(C(0xFF4A3A), C(0x8A0010), Mathf.Clamp01(r * 1.2f)), r - 0.84f);
            Layer(ref c, new Color(1f, 0.75f, 0.3f, 0.5f), Mathf.Abs(r - 0.42f) - 0.03f);
            Layer(ref c, C(0x0A0002), Oval(p, 0f, 0f, 0.16f, 0.66f));
            Layer(ref c, new Color(1f, 1f, 1f, 0.9f), Circle(p, V(-0.34f, 0.36f), 0.13f));
            return c;
        });

        public static Sprite EyeSocket => Get("eyesocket", 192, p =>
        {
            Color c = Color.clear;
            float a = Almond(p), blob = Oval(p, 0f, 0f, 0.99f, 0.66f);
            Layer(ref c, C(0x14020A), Mathf.Max(blob, -a + 0.004f));
            Layer(ref c, C(0x7A0A1A), Mathf.Max(Mathf.Abs(a - 0.03f) - 0.025f, blob));
            return c;
        });

        // The themed sets (ThemeArt): a koi, the oni mask, a lantern, a katana, the striped sun and a palm.
        public static Sprite Koi => Get("koi", 256, p => ThemeArt.Koi(p, 2f / 256f, 0f, C(0xC8162C), C(0xFFF6EC)));
        public static Sprite OniMask => Get("oni", 256, p => ThemeArt.Oni(p, 2f / 256f));
        public static Sprite Lantern => Get("lantern", 192, p => ThemeArt.Lantern(p, 2f / 192f));
        public static Sprite Katana => Get("katana", 512, p => ThemeArt.Katana(p, 2f / 512f));
        public static Sprite RetroSun => Get("retrosun", 256, p => ThemeArt.RetroSun(p, 2f / 256f, 0f));
        public static Sprite Palm => Get("palm", 256, p => new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - ThemeArt.PalmDistance(p, 0f) / (2f / 256f))));

        // Grand Illusion, Clockwork, Downpour and Azure Veins (ThemeArtSets).
        public static Sprite HatBack => Get("hatback", 256, p => ThemeArt.Hat(p, 2f / 256f, false));
        public static Sprite HatFront => Get("hatfront", 256, p => ThemeArt.Hat(p, 2f / 256f, true));
        public static Sprite Rabbit => Get("rabbit", 256, p => ThemeArt.Rabbit(p, 2f / 256f));
        public static Sprite RabbitHat => Get("rabbithat", 256, p => ThemeArt.RabbitInHat(p, 2f / 256f, 1f));
        public static Sprite Wand => Get("wand", 192, p => ThemeArt.Wand(p, 2f / 192f));
        public static Sprite TrickCard => Get("trickcard", 128, p => ThemeArt.TrickCard(p, 2f / 128f));
        public static Sprite BigCog => Get("bigcog", 256, p => ThemeArt.Cog(p, 2f / 256f, 0.83f, 14, 0f, C(0xE0AE4E)));
        public static Sprite Umbrella => Get("umbrella", 256, p => ThemeArt.Umbrella(p, 2f / 256f, C(0xFFC22E)));
        public static Sprite VeinWeb => Get("veinweb", 512, p => ThemeArt.VeinWeb(p, 2f / 512f));

        // Kraken (KrakenArt): the beast, one tentacle in eight stages of curling, and the whirlpool.
        public static Sprite Kraken => Get("kraken", 256, p => ThemeArt.KrakenWhole(p, 2f / 256f));
        public static Sprite Whirlpool => Get("whirlpool", 256, p => ThemeArt.Whirlpool(p));
        public static Sprite Tentacle(int frame)
        {
            frame = Mathf.Clamp(frame, 0, ThemeArt.ArmFrames - 1);
            return Get("tentacle" + frame, 256, p => ThemeArt.ArmFrame(frame, p, 2f / 256f));
        }

        // Sugar Rush, Pharaoh's Gold, Emerald Dragon and Event Horizon (ThemeArtMore).
        private static readonly int[] Sweets = { 0xFF5AA0, 0x3CC8B4, 0xFFB52E, 0x8A6AF0, 0xFF6A4A };
        public static Sprite Gobstopper => Get("gobstopper", 256, p => ThemeArt.Gobstopper(p, 2f / 256f, C(0xFF5AA0), C(0xFFF6FA)));
        public static Sprite Lollipop => Get("lollipop", 256, p => ThemeArt.Lollipop(p, 2f / 256f, 0f, C(0xFF4C98), C(0xFFF4F8)));
        public static Sprite Sweet(int kind)
        {
            kind = Mathf.Abs(kind) % Sweets.Length;
            return Get("sweet" + kind, 128, p => ThemeArt.Sweet(p, 2f / 128f, C(Sweets[kind])));
        }
        public static Sprite Scarab => Get("scarab", 256, p => ThemeArt.Scarab(p, 2f / 256f, 1f));
        public static Sprite Slab => Get("slab", 256, p => ThemeArt.Slab(p, 2f / 256f, false));
        public static Sprite SlabGlow => Get("slabglow", 256, p => ThemeArt.Slab(p, 2f / 256f, true));
        public const int DragonFrames = 3; // the jaw, from shut to wide open
        public static Sprite EmeraldDragon(int frame)
        {
            frame = Mathf.Clamp(frame, 0, DragonFrames - 1);
            return Get("emeralddragon" + frame, 320, p => ThemeArt.Dragon(p, 2f / 320f, frame / (DragonFrames - 1f), C(0x18A868), C(0xE8B840)));
        }
        public static Sprite Crystal => Get("crystal", 256, p => ThemeArt.Crystal(p));
        public static Sprite Emerald => Get("emerald", 256, p => ThemeArt.Gem(p, 2f / 256f) * new Color(0.2f, 0.95f, 0.55f));
        public static Sprite Gem => Get("gem", 64, p => ThemeArt.Gem(p, 2f / 64f));
        public static Sprite GasDisc => Get("gasdisc", 256, p => ThemeArt.GasDisc(p, 0f));
        public static Sprite BlackHole => Get("blackhole", 384, p => ThemeArt.BlackHole(p, 2f / 384f, 0f, false)); // the turning gas behind it is a picture of its own
        public static Sprite BlackHoleWhole => Get("blackholewhole", 256, p => ThemeArt.BlackHole(p, 2f / 256f, 0f, true));

        // Country Barn, Power Trio, Cottage Garden, Warsaw Folk and Head Chef (ThemeArtHobbies).
        public static Sprite Guitar => Get("guitar", 320, p => ThemeArt.Guitar(p, 2f / 320f));
        public static Sprite Boot => Get("boot", 256, p => ThemeArt.Boot(p, 2f / 256f));
        public static Sprite CowboyHat => Get("cowboyhat", 128, p => ThemeArt.CowboyHat(p, 2f / 128f));
        public static Sprite DrumKit => Get("drumkit", 320, p => ThemeArt.DrumKit(p, 2f / 320f, C(0xE02A5A)));
        public static Sprite Electric(int kind) => Get("electric" + kind, 256, p => ThemeArt.Electric(p, 2f / 256f, C(kind == 0 ? 0xFFB41E : 0x2AB8F0)));
        public static Sprite Drumstick => Get("drumstick", 192, p => ThemeArt.Drumstick(p, 2f / 192f));
        public static Sprite Bloom(int kind) => Get("bloom" + kind, kind == 0 ? 256 : 128, p => ThemeArt.Bloom(p, kind == 0 ? 2f / 256f : 2f / 128f, kind));
        public static Sprite Stem(int kind) => Get("stem" + kind, 256, p => ThemeArt.Stem(p, 2f / 256f, kind));
        public static Sprite WateringCan => Get("wateringcan", 192, p => ThemeArt.WateringCan(p, 2f / 192f));
        public static Sprite Syrenka => Get("syrenka", 320, p => ThemeArt.Syrenka(p, 2f / 320f));
        public static Sprite Cockerel => Get("cockerel", 256, p => ThemeArt.Cockerel(p, 2f / 256f));
        public static Sprite ChefHat => Get("chefhat", 256, p => ThemeArt.ChefHat(p, 2f / 256f));
        public static Sprite Food(int kind)
        {
            kind = Mathf.Abs(kind) % ThemeArt.Foods;
            return Get("food" + kind, 128, p => ThemeArt.Food(p, 2f / 128f, kind));
        }
        public static Sprite PanTop => Get("pantop", 256, p => ThemeArt.PanTop(p, 2f / 256f));
        public static Sprite PanSide => Get("panside", 256, p => ThemeArt.PanSide(p, 2f / 256f));

        // Origami Garden and Ghost Train (ThemeArtStory). The paper is white, to be tinted.
        public const int CraneFrames = 5; // wings down to wings up
        public static Sprite Crane(int frame)
        {
            frame = Mathf.Clamp(frame, 0, CraneFrames - 1);
            return Get("crane" + frame, 192, p => ThemeArt.Crane(p, 2f / 192f, frame / (CraneFrames - 1f), Color.white));
        }
        public static Sprite BigCrane => Get("bigcrane", 320, p => ThemeArt.Crane(p, 2f / 320f, 0.95f, C(0xFF6A5A)));
        public static Sprite Folded(int step) => Get("folded" + step, 192, p => ThemeArt.Folded(p, 2f / 192f, step, Color.white));
        public static Sprite PaperHill(int layer) => Get("paperhill" + layer, 256, p =>
        {
            float x = p.x * 2.6f, d = p.y - 0.72f - ThemeArt.Ridge(x, layer) * 0.9f, crease = Mathf.Repeat(x * 1.3f + d * 0.9f, 1f);
            var paper = Color.white * (crease < 0.5f ? 1f : 0.9f);
            paper = Color.Lerp(paper, Color.white, Mathf.Clamp01(1.4f - Mathf.Abs(d) / 0.012f));
            float cover = Mathf.Clamp01(0.5f - d * 128f);
            paper.a = cover;
            return cover > 0f ? paper : new Color(0f, 0f, 0f, 0.35f * Mathf.Clamp01(1f - d / 0.07f)); // its shadow on the hill behind
        });
        public static Sprite TrainFront => Get("trainfront", 384, p => ThemeArt.TrainFront(p, 2f / 384f, 1f));
        public static Sprite TrainSide => Get("trainside", 320, p => ThemeArt.TrainSide(p, 2f / 320f));
        public static Sprite Wagon => Get("wagon", 256, p => ThemeArt.Wagon(p, 2f / 256f));
        public static Sprite TrainWheel => Get("trainwheel", 128, p => ThemeArt.TrainWheel(p, 2f / 128f));

        // One velvet curtain: deep folds, gold along its right-hand edge.
        public static Sprite Curtain => Get("curtain", 256, p =>
        {
            float fold = 0.5f + 0.5f * Mathf.Sin(p.x * 24f + Mathf.Sin(p.y * 2f) * 0.6f), edge = 0.94f + 0.03f * Mathf.Sin(p.y * 7f);
            Color c = Color.Lerp(C(0x23083E), C(0x7E2ACC), fold * fold);
            if (p.x > edge - 0.07f) c = Color.Lerp(C(0xA8741C), C(0xFFE08A), fold);
            c.a = Mathf.Clamp01((edge - p.x) * 128f);
            return c;
        });

        // A lucky horseshoe, open end up.
        public static Sprite BigShoe => Get("bigshoe", 256, p =>
        {
            Color c = Color.clear;
            float bend = Oval(p, 0f, 0.02f, 0.58f, 0.66f), shoe = Mathf.Max(Mathf.Abs(bend) - 0.16f, -Block(p, 0f, 0.62f, 0.28f, 0.42f, 0.05f));
            Layer(ref c, C(0x4A2A12), shoe - 0.045f);
            Layer(ref c, Color.Lerp(C(0xC9822E), C(0xFFE08A), Mathf.Clamp01(0.5f + p.y * 0.4f - p.x * 0.4f)), shoe);
            Layer(ref c, new Color(0.45f, 0.24f, 0.08f, 0.6f), Mathf.Max(shoe, Mathf.Abs(bend) - 0.025f));
            foreach (var (x, y) in new[] { (-0.55f, 0.30f), (-0.56f, -0.10f), (-0.36f, -0.50f), (0.36f, -0.50f), (0.56f, -0.10f), (0.55f, 0.30f) }) Layer(ref c, C(0x3A200C), Circle(p, V(x, y), 0.055f));
            return c;
        });

        // A thick splat of paint (white, to be tinted).
        public static Sprite BigSplat => Get("bigsplat", 256, p =>
        {
            Color c = Color.clear;
            float a = Mathf.Atan2(p.y, p.x), d = p.magnitude - (0.50f + 0.09f * Mathf.Sin(a * 5f + 0.6f) + 0.06f * Mathf.Sin(a * 9f + 2f));
            d = Min(d, Circle(p, V(0.74f, 0.34f), 0.12f), Circle(p, V(-0.66f, 0.52f), 0.10f), Circle(p, V(-0.74f, -0.30f), 0.08f), Line(p, 0.14f, -0.3f, 0.14f, -0.72f, 0.07f), Line(p, -0.24f, -0.3f, -0.24f, -0.84f, 0.06f));
            Layer(ref c, new Color(0.78f, 0.78f, 0.78f), d);
            Layer(ref c, Color.white, d + 0.05f);
            return c;
        });

        // A see-through block of ice with cracks.
        public static Sprite Ice => Get("ice", 128, p =>
        {
            Color c = Color.clear;
            float b = Box(p, V(0.94f, 0.95f), 0.14f);
            Layer(ref c, new Color(0.62f, 0.86f, 1f, 0.72f), b);
            Layer(ref c, new Color(1f, 1f, 1f, 0.95f), Mathf.Abs(b + 0.05f) - 0.045f);
            Layer(ref c, new Color(1f, 1f, 1f, 0.5f), Mathf.Max(b, Min(Line(p, -0.9f, 0.1f, -0.1f, 0.9f, 0.07f), Line(p, -0.8f, -0.3f, 0.3f, 0.8f, 0.03f))));
            Layer(ref c, new Color(1f, 1f, 1f, 0.95f), Min(Line(p, 0.05f, 0.05f, 0.5f, 0.35f, 0.02f), Line(p, 0.05f, 0.05f, -0.35f, -0.3f, 0.02f), Line(p, 0.05f, 0.05f, 0.3f, -0.6f, 0.02f), Line(p, 0.3f, -0.6f, 0.6f, -0.7f, 0.015f), Line(p, -0.35f, -0.3f, -0.7f, -0.2f, 0.015f)));
            return c;
        });

        // A lit match, the flame at the top.
        public static Sprite Match => Get("match", 192, p =>
        {
            Color c = Color.clear;
            float stick = Block(p, 0f, -0.45f, 0.07f, 0.52f, 0.02f);
            Layer(ref c, Ink, stick - 0.035f);
            Layer(ref c, C(0xE8C48C), stick);
            Layer(ref c, C(0xFF7A1E), Min(Oval(p, 0f, 0.34f, 0.27f, 0.32f), Polygon(p, new[] { V(-0.22f, 0.46f), V(0.04f, 0.98f), V(0.22f, 0.46f) })));
            Layer(ref c, C(0xFFD23A), Min(Oval(p, 0f, 0.26f, 0.17f, 0.21f), Polygon(p, new[] { V(-0.13f, 0.34f), V(0.02f, 0.68f), V(0.13f, 0.34f) })));
            Layer(ref c, C(0xC4302B), Oval(p, 0f, 0.10f, 0.10f, 0.14f));
            return c;
        });
    }
}
