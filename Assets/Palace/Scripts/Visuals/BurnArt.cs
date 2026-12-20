using System;
using System.Collections.Generic;
using UnityEngine;
using static Palace.EmojiArt;

namespace Palace
{
    // The cartoon characters and props in the burn effects (TableFxShows.cs), drawn in code the first time they're needed. Everyone faces right.
    public static class BurnArt
    {
        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        private static Sprite Get(string name, int size, Func<Vector2, Color> paint)
        {
            if (cache.TryGetValue(name, out var s) && s != null) return s;
            return cache[name] = AvatarArt.Make("burn_" + name, (u, v) => paint(new Vector2(u, v)), size);
        }

        private static readonly Color Ink = new Color(0.13f, 0.10f, 0.15f);
        private static readonly Color Cream = new Color(0.99f, 0.96f, 0.90f);

        private static Vector2 V(float x, float y) => new Vector2(x, y);
        private static Color C(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);
        private static float Oval(Vector2 p, float x, float y, float rx, float ry) => (V((p.x - x) / rx, (p.y - y) / ry).magnitude - 1f) * Mathf.Min(rx, ry);
        private static float Line(Vector2 p, float ax, float ay, float bx, float by, float half) => Segment(p, V(ax, ay), V(bx, by)) - half;
        private static float Block(Vector2 p, float x, float y, float hx, float hy, float round, float turn = 0f) => Box(Rotate(p - V(x, y), turn), V(hx, hy), round);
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
                case FxStyle.Abduction: return Saucer;
                case FxStyle.Water: return Shark;
                case FxStyle.Inferno: return Dragon;
                case FxStyle.Shadow: return Hand;
                case FxStyle.GoldRush: return ChestOpen;
                case FxStyle.Kaboom: return Bomb;
                case FxStyle.Confetti: return Balloon;
                case FxStyle.Galaxy: case FxStyle.Gale: return Vortex;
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
                case FxStyle.Classic: _ = Match; break;
                case FxStyle.Quickdraw: _ = Shooter; _ = Blaster; _ = Cross; break;
                case FxStyle.Snow: _ = Snowball; break;
                case FxStyle.Shredder: _ = Shredder; break;
                case FxStyle.Bonk: _ = Mallet; break;
                case FxStyle.Frog: _ = Frog; break;
                case FxStyle.Abduction: _ = Saucer; _ = Beam; break;
                case FxStyle.Biohazard: _ = Flask; _ = Goo; break;
                case FxStyle.Water: _ = Shark; break;
                case FxStyle.Inferno: _ = Dragon; break;
                case FxStyle.Shadow: _ = Hand; break;
                case FxStyle.GoldRush: _ = ChestOpen; _ = ChestShut; break;
                case FxStyle.Kaboom: _ = Bomb; break;
                case FxStyle.Confetti: _ = Balloon; break;
                case FxStyle.Galaxy: case FxStyle.Gale: _ = Vortex; break;
                case FxStyle.TidalWave: _ = Wave; break;
                case FxStyle.Frostbite: _ = Ice; break;
                case FxStyle.Lightning: case FxStyle.Thunderstrike: _ = Bolt; _ = CharacterArt.Loose("Grumpy Cloud"); break;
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

        // A spiral of light round a dark middle. White, to be tinted.
        public static Sprite Vortex => Get("vortex", 256, p =>
        {
            float r = p.magnitude;
            if (r > 1f) return Color.clear;
            float arm = 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(p.y, p.x) * 3f - Mathf.Log(Mathf.Max(r, 0.02f)) * 5f);
            float light = Mathf.Pow(arm, 2f) * Mathf.Clamp01(r * 4f - 0.5f), a = Mathf.Clamp01((1f - r) * 2.2f);
            return new Color(light, light, light, a * Mathf.Max(light, 0.75f * Mathf.Clamp01(1.4f - r * 1.6f)));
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

        public static Sprite Bolt => Get("bolt", 128, p =>
        {
            var zig = new[] { V(0.10f, 1f), V(-0.42f, 0.12f), V(-0.04f, 0.16f), V(-0.30f, -0.34f), V(0.02f, -0.30f), V(-0.10f, -1f), V(0.46f, 0.00f), V(0.12f, -0.04f), V(0.42f, 0.46f), V(0.14f, 0.42f), V(0.44f, 1f) };
            Color c = Color.clear;
            float d = Polygon(p, zig);
            Layer(ref c, new Color(0.9f, 0.9f, 0.9f), d);
            Layer(ref c, Color.white, d + 0.06f);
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
