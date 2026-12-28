using UnityEngine;

namespace Palace
{
    // The drawings of Country Barn, Power Trio, Cottage Garden, Warsaw Folk and Head Chef. Everything sits within about 1 either way.
    public static partial class ThemeArt
    {
        private static readonly Color Bark = C(0x24120A), Chrome = C(0xDDE4EE), Steel = C(0x7C8798);

        // Country Barn

        // A steel-string guitar standing upright.
        public static Color Guitar(Vector2 p, float px)
        {
            Color c = Color.clear;
            var m = V(Mathf.Abs(p.x), p.y);
            float body = Melt(Circle(p, 0f, -0.5f, 0.42f), Circle(p, 0f, -0.02f, 0.29f), 0.16f), neck = EmojiArt.Box(p - V(0f, 0.4f), V(0.055f, 0.36f), 0.01f);
            float head = EmojiArt.Polygon(p, new[] { V(-0.075f, 0.68f), V(0.075f, 0.68f), V(0.105f, 0.95f), V(-0.105f, 0.95f) }) - 0.012f;
            float pegs = Min(Oval(m, 0.155f, 0.75f, 0.045f, 0.026f), Min(Oval(m, 0.16f, 0.83f, 0.045f, 0.026f), Oval(m, 0.165f, 0.91f, 0.045f, 0.026f)));
            Lay(ref c, Bark, Min(Min(body, neck), Min(head, pegs)) - 0.03f, px);
            Lay(ref c, C(0xF0E4C8), pegs, px);
            float edge = Mathf.Clamp01(1f + body / 0.3f), grain = CodeCosmetics.Noise(V(p.x * 34f, p.y * 2.5f));
            Color wood = Color.Lerp(C(0xF6BC62), C(0x9A4416), edge * edge) * (0.92f + 0.16f * grain);
            wood = Color.Lerp(wood, Color.white, 0.22f * Mathf.Exp(-V(p.x + 0.2f, p.y + 0.35f).sqrMagnitude * 14f));
            Lay(ref c, Solid(wood), body, px);
            Lay(ref c, C(0xFFF0CC), Mathf.Abs(body + 0.026f) - 0.008f, px);
            Lay(ref c, C(0x4A1E0C), Mathf.Max(Oval(Turn(p - V(0.16f, -0.32f), 18f), 0f, 0f, 0.1f, 0.17f), body + 0.05f), px);
            Lay(ref c, C(0xE8C98A), Circle(p, 0f, -0.2f, 0.145f), px);
            Lay(ref c, C(0x5A2A10), Circle(p, 0f, -0.2f, 0.13f), px);
            Lay(ref c, C(0x140804), Circle(p, 0f, -0.2f, 0.11f), px);
            Lay(ref c, C(0x2A140A), EmojiArt.Box(p - V(0f, -0.66f), V(0.16f, 0.03f), 0.015f), px);
            Lay(ref c, C(0x4A2412), neck, px);
            Lay(ref c, C(0xE0D0A4), Mathf.Max(neck, Mathf.Abs(Mathf.Repeat(p.y / 0.07f, 1f) - 0.5f) * 0.07f - 0.005f), px);
            Lay(ref c, C(0x3A1A0C), head, px);
            Lay(ref c, C(0xF2C24D), EmojiArt.Polygon((p - V(0f, 0.83f)) / 0.06f, EmojiArt.Star) * 0.06f, px);
            float wires = Mathf.Max(Mathf.Abs(Mathf.Repeat(p.x / 0.02f, 1f) - 0.5f) * 0.02f - 0.0035f, Mathf.Max(m.x - 0.04f, Mathf.Abs(p.y - 0.02f) - 0.68f));
            Lay(ref c, new Color(1f, 0.97f, 0.88f, 0.75f), wires, px);
            return c;
        }

        private static readonly Vector2[] BootShape =
        {
            V(-0.42f, 0.86f), V(-0.12f, 0.72f), V(0.2f, 0.86f), V(0.13f, 0.25f), V(0.14f, -0.08f), V(0.4f, -0.32f), V(0.82f, -0.54f), V(0.88f, -0.68f),
            V(0.3f, -0.7f), V(-0.04f, -0.64f), V(-0.4f, -0.64f), V(-0.46f, -0.42f), V(-0.35f, -0.02f), V(-0.37f, 0.4f)
        };
        private static readonly Vector2[] BootSole = { V(0.92f, -0.66f), V(0.86f, -0.76f), V(0.28f, -0.79f), V(-0.08f, -0.72f), V(-0.08f, -0.64f), V(0.3f, -0.68f) };
        private static readonly Vector2[] BootHeel = { V(-0.45f, -0.63f), V(-0.06f, -0.63f), V(-0.12f, -0.92f), V(-0.4f, -0.92f) };

        // A stitched cowboy boot, toe to the right. The heel stands at -0.94.
        public static Color Boot(Vector2 p, float px)
        {
            Color c = Color.clear;
            float boot = EmojiArt.Polygon(p, BootShape) - 0.025f, sole = Min(EmojiArt.Polygon(p, BootSole), EmojiArt.Polygon(p, BootHeel)) - 0.012f;
            Lay(ref c, Bark, Min(boot, sole) - 0.035f, px);
            Lay(ref c, C(0x5A2E16), sole, px);
            Color hide = Color.Lerp(C(0x9A4A1E), C(0xD88640), Mathf.Clamp01(0.55f - p.x * 0.7f + p.y * 0.15f)) * (0.93f + 0.14f * CodeCosmetics.Noise(p * 9f));
            Lay(ref c, Solid(hide), boot, px);
            float toe = Mathf.Max(boot + 0.02f, 0.42f - p.x - 0.25f * (p.y + 0.5f)), back = Mathf.Max(boot + 0.02f, Oval(p, -0.42f, -0.5f, 0.2f, 0.26f));
            Lay(ref c, C(0x7A3414), Min(toe, back), px);
            Color thread = C(0xFFE0A0);
            Lay(ref c, thread, Mathf.Max(boot, Mathf.Abs(boot + 0.05f) - 0.008f), px);
            // the stitched flourish on the leg, with a star
            var f = V(Mathf.Abs(p.x + 0.12f), p.y);
            float curl = Min(EmojiArt.Arc(f, V(0f, 0.12f), 0.17f, -70f, 80f), Min(EmojiArt.Arc(f, V(0f, -0.06f), 0.14f, -80f, 60f), EmojiArt.Arc(f, V(0.02f, 0.62f), 0.13f, -90f, 20f)));
            Lay(ref c, thread, Mathf.Max(curl - 0.011f, boot + 0.06f), px);
            float star = EmojiArt.Polygon(Turn(p - V(-0.12f, 0.42f), 4f) / 0.15f, EmojiArt.Star) * 0.15f;
            Lay(ref c, Bark, star - 0.02f, px);
            Lay(ref c, C(0xF6C552), star, px);
            Lay(ref c, new Color(1f, 1f, 1f, 0.28f), Mathf.Max(boot + 0.05f, EmojiArt.Segment(p, V(-0.28f, 0.66f), V(-0.27f, 0f)) - 0.018f), px);
            return c;
        }

        // A felt cowboy hat.
        public static Color CowboyHat(Vector2 p, float px)
        {
            Color c = Color.clear, felt = C(0xC89058);
            float brim = Oval(V(p.x, p.y + 0.3f - 0.42f * p.x * p.x), 0f, 0f, 0.95f, 0.15f);
            float crown = EmojiArt.Polygon(p, new[] { V(-0.48f, -0.3f), V(0.48f, -0.3f), V(0.38f, 0.34f), V(0.2f, 0.45f), V(0f, 0.34f), V(-0.2f, 0.45f), V(-0.38f, 0.34f) }) - 0.05f;
            Lay(ref c, Bark, Min(brim, crown) - 0.04f, px);
            Lay(ref c, Solid(Color.Lerp(felt, C(0xF0C48C), Mathf.Clamp01(0.4f - p.x + p.y * 0.4f)) * (0.95f + 0.1f * CodeCosmetics.Noise(p * 16f))), crown, px);
            Lay(ref c, new Color(0.35f, 0.18f, 0.08f, 0.45f), Mathf.Max(crown, EmojiArt.Segment(p, V(0f, 0.36f), V(0f, 0.02f)) - 0.05f), px);
            Lay(ref c, C(0x5A2010), Mathf.Max(crown, Mathf.Abs(p.y + 0.14f) - 0.075f), px);
            Lay(ref c, C(0xF6C552), EmojiArt.Polygon((p - V(0f, -0.13f)) / 0.075f, EmojiArt.Star) * 0.075f, px);
            Lay(ref c, Solid(Color.Lerp(felt * 0.72f, C(0xE8B478), Mathf.Clamp01(0.5f + (p.y + 0.3f - 0.42f * p.x * p.x) * 4f))), brim, px);
            return c;
        }

        // Power Trio

        // A solid-body electric guitar of our own shape, standing upright.
        public static Color Electric(Vector2 p, float px, Color paint)
        {
            Color c = Color.clear;
            float body = Melt(Circle(p, 0f, -0.6f, 0.31f), Melt(Cone(p, V(-0.06f, -0.45f), V(-0.27f, -0.02f), 0.2f, 0.05f), Cone(p, V(0.06f, -0.45f), V(0.25f, -0.14f), 0.2f, 0.05f), 0.05f), 0.1f);
            float neck = EmojiArt.Box(p - V(0f, 0.27f), V(0.045f, 0.46f), 0.01f);
            float head = EmojiArt.Polygon(p, new[] { V(-0.05f, 0.7f), V(0.05f, 0.7f), V(0.1f, 0.8f), V(0.02f, 0.97f), V(-0.12f, 0.9f) }) - 0.012f;
            float pegs = Min(Circle(p, -0.14f, 0.77f, 0.024f), Min(Circle(p, -0.16f, 0.85f, 0.024f), Circle(p, 0.13f, 0.86f, 0.024f)));
            Lay(ref c, C(0x07060F), Min(Min(body, neck), Min(head, pegs)) - 0.028f, px);
            Lay(ref c, Chrome, pegs, px);
            Color skin = Color.Lerp(paint, paint * 0.35f, Mathf.Pow(Mathf.Clamp01(1f + body / 0.2f), 2f));
            skin = Color.Lerp(skin, Color.white, 0.6f * Mathf.Clamp01(1f - Mathf.Abs(V(p.x - 0.1f, p.y + 0.4f).magnitude - 0.36f) / 0.035f) * Mathf.Clamp01(-p.x * 5f - 0.2f));
            Lay(ref c, Solid(skin), body, px);
            Lay(ref c, C(0xF4F2EA), Mathf.Max(body + 0.05f, Oval(p, 0.1f, -0.55f, 0.13f, 0.24f)), px);
            foreach (float y in new[] { -0.33f, -0.5f })
            {
                Lay(ref c, C(0x14121C), EmojiArt.Box(p - V(0f, y), V(0.085f, 0.04f), 0.012f), px);
                Lay(ref c, Chrome, EmojiArt.Box(p - V(0f, y), V(0.066f, 0.012f), 0.008f), px);
            }
            Lay(ref c, Chrome, EmojiArt.Box(p - V(0f, -0.66f), V(0.07f, 0.03f), 0.01f), px);
            Lay(ref c, Steel, Min(Circle(p, 0.17f, -0.62f, 0.026f), Circle(p, 0.14f, -0.72f, 0.026f)), px);
            Lay(ref c, C(0x3A2116), neck, px);
            Lay(ref c, Chrome, Mathf.Max(neck, Mathf.Abs(Mathf.Repeat(p.y / 0.075f, 1f) - 0.5f) * 0.075f - 0.005f), px);
            Lay(ref c, Solid(paint * 0.7f), head, px);
            Lay(ref c, new Color(0.95f, 0.97f, 1f, 0.7f), Mathf.Max(Mathf.Abs(Mathf.Repeat(p.x / 0.02f, 1f) - 0.5f) * 0.02f - 0.003f, Mathf.Max(Mathf.Abs(p.x) - 0.032f, Mathf.Abs(p.y - 0.03f) - 0.69f)), px);
            return c;
        }

        private static void Drum(ref Color c, Vector2 p, float px, Color shell, Vector2 at, Vector2 half)
        {
            Vector2 q = p - at;
            float bend = 0.18f * half.x * (1f - Mathf.Clamp01(q.x * q.x / (half.x * half.x))), side = Mathf.Max(Mathf.Abs(q.x) - half.x, Mathf.Max(q.y - half.y, -q.y - half.y - bend));
            float skin = Oval(q, 0f, half.y, half.x, half.x * 0.24f);
            Lay(ref c, C(0x07060F), Min(side, skin) - 0.025f, px);
            float shine = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(q.x / half.x + 0.4f) * 2.2f), 2f);
            Lay(ref c, Solid(Color.Lerp(shell * (0.55f + 0.45f * Mathf.Sqrt(Mathf.Clamp01(1f - q.x * q.x / (half.x * half.x)))), Color.white, shine * 0.55f)), side, px);
            Lay(ref c, Chrome, Mathf.Max(side, Mathf.Abs(q.y + half.y + bend - 0.03f) - 0.022f), px);
            Lay(ref c, Chrome, Mathf.Max(side, Mathf.Abs(Mathf.Repeat(q.x / half.x * 1.5f, 1f) - 0.5f) * half.x / 1.5f - 0.012f), px);
            Lay(ref c, Chrome, skin, px);
            Lay(ref c, C(0xF6F4EC), skin + 0.022f, px);
        }

        private static void Cymbal(ref Color c, Vector2 p, float px, Vector2 at, float r, float tilt, Vector2 foot)
        {
            Lay(ref c, Steel, EmojiArt.Segment(p, at, foot) - 0.013f, px);
            Vector2 q = Turn(p - at, tilt);
            float plate = Oval(q, 0f, 0f, r, r * 0.2f);
            Lay(ref c, C(0x3A2408), plate - 0.016f, px);
            Color brass = Color.Lerp(C(0xC88A28), C(0xFFE79A), Mathf.Pow(0.5f + 0.5f * Mathf.Cos(q.x / r * 5f + 1.2f), 2f)) * (0.93f + 0.07f * Mathf.Sin(V(q.x, q.y * 5f).magnitude * 150f));
            Lay(ref c, Solid(brass), plate, px);
            Lay(ref c, C(0xFFF0B8), Oval(q, 0f, r * 0.07f, r * 0.2f, r * 0.1f), px);
        }

        // A big drum kit from the front.
        public static Color DrumKit(Vector2 p, float px, Color shell)
        {
            Color c = Color.clear;
            for (int side = -1; side <= 1; side += 2)
            {
                Cymbal(ref c, p, px, V(side * 0.42f, 0.74f), 0.3f, side * -8f, V(side * 0.46f, -0.7f));
                Cymbal(ref c, p, px, V(side * 0.76f, 0.42f), 0.24f, side * -14f, V(side * 0.72f, -0.7f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Drum(ref c, p, px, shell, V(side * 0.19f, 0.27f), V(0.17f, 0.12f));
                Drum(ref c, p, px, shell, V(side * 0.68f, -0.4f), V(0.23f, 0.24f));
            }
            float r = V(p.x, p.y + 0.31f).magnitude; // the bass drum
            Lay(ref c, C(0x07060F), r - 0.485f, px);
            Lay(ref c, Color.Lerp(Steel, Chrome, 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(p.y + 0.31f, p.x) * 4f + 0.6f)), r - 0.46f, px);
            Lay(ref c, Solid(shell), r - 0.425f, px);
            Lay(ref c, C(0x0D0B1C), r - 0.385f, px);
            float a = Mathf.Atan2(p.x, p.y + 0.31f) / (Mathf.PI * 2f);
            for (int k = -3; k <= 3; k++) // dancing bars of sound
            {
                float tall = k == 0 ? 0.22f : Mathf.Abs(k) == 1 ? 0.12f : Mathf.Abs(k) == 2 ? 0.17f : 0.07f;
                Lay(ref c, Color.Lerp(C(0x5AE0FF), C(0xFF5AB0), Mathf.Clamp01(Mathf.Abs(p.y + 0.31f) * 4.5f)), Line(p, k * 0.075f, -0.31f - tall, k * 0.075f, -0.31f + tall, 0.024f), px);
            }
            Lay(ref c, new Color(0.45f, 0.85f, 1f, 0.7f), Mathf.Max(Mathf.Abs(r - 0.36f) - 0.006f, Mathf.Abs(Mathf.Repeat(a * 24f, 1f) - 0.5f) - 0.32f), px);
            for (int side = -1; side <= 1; side += 2) Lay(ref c, Steel, Line(p, side * 0.38f, -0.6f, side * 0.5f, -0.82f, 0.018f), px);
            return c;
        }

        // A drumstick, its tip at the top.
        public static Color Drumstick(Vector2 p, float px)
        {
            Color c = Color.clear;
            float d = Min(Cone(p, V(0f, -0.88f), V(0f, 0.8f), 0.062f, 0.03f), Oval(p, 0f, 0.87f, 0.052f, 0.085f));
            Lay(ref c, Bark, d - 0.024f, px);
            Lay(ref c, Solid(Color.Lerp(C(0xC98A48), C(0xFFE0AC), Mathf.Clamp01(0.5f - p.x * 9f))), d, px);
            Lay(ref c, C(0x2A2438), Mathf.Max(d, p.y + 0.42f), px);
            return c;
        }

        // Cottage Garden

        // A ring of n petals about the middle.
        private static void Petals(ref Color c, Vector2 p, float px, int n, float size, float twist, Color inner, Color outer)
        {
            float len = p.magnitude;
            if (len > size + 0.06f) return;
            float a = Mathf.Atan2(p.x, p.y) / (Mathf.PI * 2f) * n + twist, k = a - Mathf.Round(a), d = len - size * (0.62f + 0.38f * Mathf.Sqrt(Mathf.Clamp01(1f - 4f * k * k)));
            Lay(ref c, Solid(inner * 0.42f), d - 0.022f, px);
            Color petal = Color.Lerp(inner, outer, Mathf.Clamp01(len / size * 1.15f - 0.15f)) * (1.04f - 0.3f * Mathf.Abs(k) + 0.06f * Mathf.Sin(k * 40f));
            Lay(ref c, Solid(petal), d, px);
            Lay(ref c, new Color(inner.r * 0.42f, inner.g * 0.42f, inner.b * 0.42f, 0.8f), Mathf.Max((0.5f - Mathf.Abs(k)) * len * Mathf.PI * 2f / n - 0.007f, d), px);
        }

        private static void Heart(ref Color c, Vector2 p, float px, float r, Color col)
        {
            Lay(ref c, Solid(col * 0.45f), p.magnitude - r - 0.018f, px);
            Lay(ref c, Solid(Color.Lerp(col * 0.8f, Color.Lerp(col, Color.white, 0.35f), Mathf.Clamp01(0.5f + (p.y - p.x) / r * 0.5f))), p.magnitude - r, px);
        }

        // A flower seen from the front: 0 sunflower, 1 rose, 2 daisy, 3 poppy, 4 cornflower, 5 a Polish folk-art flower.
        public const int Blooms = 6;
        public static Color Bloom(Vector2 p, float px, int kind)
        {
            Color c = Color.clear;
            if (kind == 0)
            {
                Petals(ref c, p, px, 15, 0.96f, 0.5f, C(0xE88A10), C(0xFFC21E));
                Petals(ref c, p, px, 15, 0.8f, 0f, C(0xF29A14), C(0xFFE04A));
                Heart(ref c, p, px, 0.4f, C(0x7A4418));
                for (int i = 1; i < 60; i++) // seeds in a spiral
                {
                    float r = 0.05f * Mathf.Sqrt(i) * 0.98f, a = i * 2.39996f;
                    if (r < 0.37f) Lay(ref c, i % 2 == 0 ? C(0x3E1E0A) : C(0xC07A2C), Circle(p, Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.018f), px);
                }
            }
            else if (kind == 1)
            {
                for (int i = 0; i < 5; i++) Petals(ref c, p - V(0.012f, -0.012f) * i, px, 5, 0.95f - 0.19f * i, i * 0.5f + 0.13f * i, C(0xC22A5E), Color.Lerp(C(0xFF8FB4), C(0xFFC4D6), i / 5f));
                Heart(ref c, p - V(0.05f, -0.05f), px, 0.08f, C(0xE0487E));
            }
            else if (kind == 2)
            {
                Petals(ref c, p, px, 13, 0.95f, 0f, C(0xD8DCEC), Color.white);
                Heart(ref c, p, px, 0.27f, C(0xFFC22A));
            }
            else if (kind == 3)
            {
                Petals(ref c, p, px, 4, 0.96f, 0.5f, C(0x8E0E18), C(0xE8302E));
                Petals(ref c, p, px, 4, 0.76f, 0f, C(0x8E0E18), C(0xFF5444));
                Heart(ref c, p, px, 0.2f, C(0x2E3A2A));
                float a = Mathf.Repeat(Mathf.Atan2(p.x, p.y) / (Mathf.PI * 2f) * 14f, 1f) - 0.5f;
                Lay(ref c, C(0x140C10), V(a * 0.13f, p.magnitude - 0.29f).magnitude - 0.026f, px);
            }
            else if (kind == 4)
            {
                Petals(ref c, p, px, 9, 0.93f, 0f, C(0x2A3AB0), C(0x6A8CFF));
                Petals(ref c, p, px, 7, 0.6f, 0.4f, C(0x4A2AA0), C(0x9A7CFF));
                Heart(ref c, p, px, 0.17f, C(0x3A1E78));
            }
            else
            {
                Petals(ref c, p, px, 8, 0.97f, 0f, C(0xC8102E), C(0xE62A3C));
                Petals(ref c, p, px, 8, 0.72f, 0.5f, C(0xFFE8D0), Color.white);
                Petals(ref c, p, px, 8, 0.52f, 0f, C(0x1E7A46), C(0x3AB064));
                Heart(ref c, p, px, 0.26f, C(0xF6B82A));
                Lay(ref c, C(0xC8102E), p.magnitude - 0.11f, px);
            }
            return c;
        }

        // A leaf with its foot at (0, 0), pointing up.
        private static void Leaf(ref Color c, Vector2 p, float px, float size, Color green)
        {
            float y = p.y / size, d = Mathf.Max(Mathf.Abs(p.x) - size * 0.26f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(y)), Mathf.Max(-p.y, p.y - size));
            Lay(ref c, Solid(green * 0.4f), d - 0.018f, px);
            Lay(ref c, Solid(green * (p.x < 0f ? 1.12f : 0.84f)), d, px);
            Lay(ref c, Solid(green * 0.55f), Mathf.Max(d, Mathf.Abs(p.x) - 0.007f), px);
        }

        // A cut flower with its stem and two leaves, for growing up out of the ground.
        public static Color Stem(Vector2 p, float px, int kind)
        {
            Color c = Color.clear, green = C(0x3E9A3C);
            float bend = 0.05f * Mathf.Sin(p.y * 2.4f + kind), stalk = Mathf.Max(Mathf.Abs(p.x - bend) - 0.035f, Mathf.Max(-0.98f - p.y, p.y - 0.5f));
            Lay(ref c, Solid(green * 0.4f), stalk - 0.018f, px);
            Lay(ref c, green, stalk, px);
            Leaf(ref c, Turn(p - V(0.02f, -0.62f), -52f), px, 0.5f, green);
            Leaf(ref c, Turn(p - V(0f, -0.36f), 55f), px, 0.44f, green);
            const float r = 0.44f;
            return Over2(c, Bloom((p - V(0f, 0.52f)) / r, px / r, kind));
        }

        // A watering can, its spout to the right.
        public static Color WateringCan(Vector2 p, float px)
        {
            Color c = Color.clear, tin = C(0x3FA08E);
            float body = Mathf.Max(Mathf.Abs(p.x + 0.22f) - 0.36f - 0.05f * (p.y + 0.3f), Mathf.Abs(p.y + 0.3f) - 0.36f) - 0.02f;
            float spout = Cone(p, V(0.1f, -0.42f), V(0.72f, 0.2f), 0.1f, 0.05f), rose = EmojiArt.Box(Turn(p - V(0.77f, 0.25f), 45f), V(0.06f, 0.17f), 0.03f);
            float handle = Min(Mathf.Abs(Oval(p, -0.5f, -0.12f, 0.34f, 0.36f)) - 0.035f, Mathf.Max(Mathf.Abs(Oval(p, -0.2f, 0.06f, 0.3f, 0.36f)) - 0.035f, -p.y));
            Lay(ref c, C(0x0E2A28), Min(Min(body, spout), Min(rose, handle)) - 0.03f, px);
            Lay(ref c, Solid(tin * 0.8f), handle, px);
            Lay(ref c, Solid(tin * 0.9f), spout, px);
            Lay(ref c, C(0xE8C25A), rose, px);
            Color side = Color.Lerp(tin * 0.62f, Color.Lerp(tin, Color.white, 0.35f), Mathf.Clamp01(1f - Mathf.Abs(p.x + 0.34f) * 2.4f));
            Lay(ref c, Solid(side), body, px);
            Lay(ref c, C(0xE8C25A), Mathf.Max(body, Mathf.Min(Mathf.Abs(p.y - 0.02f), Mathf.Abs(p.y + 0.61f)) - 0.022f), px);
            const float r = 0.19f;
            return Over2(c, Bloom((p - V(-0.22f, -0.29f)) / r, px / r, 2));
        }

        // Warsaw Folk

        // Warsaw's legendary mermaid with her sword and shield, in a folk waistcoat and a crown of flowers. Our own drawing.
        public static Color Syrenka(Vector2 p, float px)
        {
            p *= 1.08f;
            px *= 1.08f;
            Color c = Color.clear, ink = C(0x2A0E18), skin = C(0xFBDCC4), hairs = C(0xE0A63C), gold = C(0xF6C64A), tailOne = C(0x1E8A7A), tailTwo = C(0x7FE0C0);
            Vector2 hand = V(0.38f, 0.42f), blade = V(-0.24f, 0.97f).normalized;
            float hair = Min(Cone(p, V(-0.02f, 0.5f), V(-0.26f, 0.02f), 0.17f, 0.08f), Cone(p, V(0f, 0.5f), V(0.12f, 0.16f), 0.16f, 0.05f));
            // the tail curls down and round to the right
            float tail = 9f, along = 0f;
            Vector2 last = V(-0.02f, -0.16f);
            for (int i = 1; i <= 16; i++)
            {
                float t = i / 16f, m = 1f - t;
                Vector2 now = m * m * m * V(-0.02f, -0.16f) + 3f * m * m * t * V(-0.42f, -0.66f) + 3f * m * t * t * V(0.1f, -1.12f) + t * t * t * V(0.46f, -0.62f);
                float d = EmojiArt.Segment(p, last, now) - Mathf.Lerp(0.185f, 0.05f, t);
                if (d < tail) { tail = d; along = t; }
                last = now;
            }
            Vector2 fin = p - V(0.48f, -0.58f);
            float fins = Min(Oval(Turn(fin, 28f), -0.03f, 0.15f, 0.075f, 0.18f), Oval(Turn(fin, -52f), 0.03f, 0.15f, 0.075f, 0.18f));
            float body = Min(Cone(p, V(0f, 0.16f), V(-0.02f, -0.14f), 0.16f, 0.17f), EmojiArt.Segment(p, V(-0.13f, 0.17f), V(0.13f, 0.17f)) - 0.075f);
            float neck = EmojiArt.Segment(p, V(0f, 0.36f), V(0f, 0.2f)) - 0.055f, head = Oval(p, 0.01f, 0.48f, 0.135f, 0.155f);
            float swordArm = Min(EmojiArt.Segment(p, V(0.15f, 0.17f), V(0.35f, 0.14f)) - 0.05f, Cone(p, V(0.35f, 0.14f), hand, 0.05f, 0.042f)), shieldArm = EmojiArt.Segment(p, V(-0.15f, 0.17f), V(-0.32f, 0.02f)) - 0.05f;
            float sword = Cone(p, hand, hand + blade * 0.62f, 0.032f, 0.008f), guard = EmojiArt.Segment(p, hand + blade * 0.06f - V(blade.y, -blade.x) * 0.1f, hand + blade * 0.06f + V(blade.y, -blade.x) * 0.1f) - 0.022f;
            Vector2 disc = p - V(-0.42f, 0f);
            float shield = disc.magnitude - 0.24f;

            float all = Min(Min(Min(hair, tail), Min(fins, body)), Min(Min(head, neck), Min(Min(swordArm, shieldArm), Min(Min(sword, guard), shield))));
            Lay(ref c, ink, all - 0.026f, px);
            Lay(ref c, Solid(hairs * (0.86f + 0.14f * Mathf.Sin(p.x * 60f + p.y * 14f))), hair, px);
            Lay(ref c, Color.Lerp(tailTwo, gold, Mathf.Clamp01(Mathf.Abs(Mathf.Repeat(Mathf.Atan2(fin.y, fin.x) * 3f, 1f) - 0.5f) * 1.6f)), fins, px);
            Color scales = Color.Lerp(tailOne, tailTwo, 0.25f + 0.5f * along);
            float sx = p.x * 13f, sy = p.y * 13f, row = Mathf.Floor(sy), qx = Mathf.Repeat(sx + (Mathf.Repeat(row, 2f) < 1f ? 0f : 0.5f), 1f) - 0.5f, qy = Mathf.Repeat(sy, 1f) - 0.5f;
            scales = Color.Lerp(scales, gold, Mathf.Clamp01(1.3f - Mathf.Abs(V(qx, qy - 0.5f).magnitude - 0.62f) * 11f) * 0.7f);
            Lay(ref c, Solid(scales), tail, px);
            Lay(ref c, skin, Min(shieldArm, swordArm), px);
            Lay(ref c, ink, body - 0.012f, px);
            Lay(ref c, C(0xFFFFFF), body, px);
            float vest = Mathf.Max(body + 0.012f, Min(0.055f - Mathf.Abs(p.x), p.y - 0.1f)); // white blouse, black waistcoat laced in red
            Lay(ref c, C(0x1C1420), vest, px);
            Lay(ref c, C(0xE62A3C), Mathf.Max(body, Mathf.Max(Mathf.Abs(Mathf.Abs(p.x) - 0.75f * Mathf.Abs(Mathf.Repeat(p.y * 9f, 1f) - 0.5f) * 0.12f) - 0.009f, Mathf.Abs(p.y) - 0.1f)), px);
            Lay(ref c, gold, Mathf.Max(body, Mathf.Abs(p.y + 0.17f) - 0.028f), px);
            Lay(ref c, skin, neck, px);
            Lay(ref c, C(0xE62A3C), Mathf.Max(neck - 0.012f, Mathf.Abs(Mathf.Repeat(p.y, 0.05f) - 0.025f) * 0.6f + Mathf.Abs(p.y - 0.25f) - 0.026f), px); // coral beads
            Lay(ref c, ink, head - 0.014f, px);
            Lay(ref c, skin, head, px);
            Lay(ref c, hairs, Mathf.Max(head - 0.012f, 0.53f + 1.1f * Mathf.Abs(p.x - 0.04f) * 0.4f - p.y), px);
            var face = V(Mathf.Abs(p.x - 0.015f), p.y);
            Lay(ref c, ink, Oval(face, 0.052f, 0.475f, 0.015f, 0.02f), px);
            Lay(ref c, new Color(0.95f, 0.45f, 0.42f, 0.55f), Circle(face, 0.085f, 0.425f, 0.026f), px);
            Lay(ref c, C(0xC8203A), Mathf.Max(Circle(p, 0.015f, 0.425f, 0.032f), p.y - 0.42f), px);
            for (int i = 0; i < 5; i++) // the crown of flowers
            {
                float a = (i - 2f) * 31f * Mathf.Deg2Rad;
                const float r = 0.066f;
                c = Over2(c, Bloom((p - V(0.01f + Mathf.Sin(a) * 0.15f, 0.475f + Mathf.Cos(a) * 0.15f)) / r, px / r, i % 2 == 0 ? 3 : i == 1 ? 2 : 4));
            }
            Lay(ref c, Color.Lerp(C(0xB8C6D8), Color.white, Mathf.Clamp01(0.5f + Vector2.Dot(p - hand, V(blade.y, -blade.x)) * 40f)), Mathf.Max(sword, -Vector2.Dot(p - hand, blade)), px);
            Lay(ref c, gold, Min(guard, Circle(p, hand.x - blade.x * 0.07f, hand.y - blade.y * 0.07f, 0.03f)), px);
            Lay(ref c, skin, Circle(p, hand.x, hand.y, 0.046f), px);
            Lay(ref c, gold, shield, px);
            const float s = 0.2f;
            Lay(ref c, C(0xC8102E), shield + 0.035f, px);
            return Over2(c, Bloom(disc / s, px / s, 5));
        }

        private static readonly int[] Plumes = { 0x1E7A46, 0xF6B82A, 0xE62A3C, 0x2A62C8, 0xF07A28 };

        // A folk-art cockerel facing right, like the ones cut from coloured paper.
        public static Color Cockerel(Vector2 p, float px)
        {
            p = p * 1.17f + V(-0.17f, 0f); // room for the whole tail
            px *= 1.17f;
            Color c = Color.clear, ink = C(0x2A0E18), red = C(0xE62A3C), gold = C(0xF6B82A), cream = C(0xFFF6EA);
            for (int side = 0; side < 2; side++) // legs
            {
                float x = -0.06f + 0.2f * side, leg = Min(Line(p, x, -0.45f, x + 0.02f, -0.82f, 0.026f), Min(Line(p, x + 0.02f, -0.82f, x + 0.16f, -0.86f, 0.022f), Line(p, x + 0.02f, -0.82f, x - 0.09f, -0.87f, 0.022f)));
                Lay(ref c, ink, leg - 0.02f, px);
                Lay(ref c, gold, leg, px);
            }
            for (int i = 0; i < 5; i++) // the tail, one curved plume over another
            {
                Vector2 q = Turn(p - V(-0.22f, -0.12f), 108f - i * 21f), top = V(0f, 0.86f - 0.04f * Mathf.Abs(i - 2));
                q.x -= 0.34f * q.y * q.y;
                float plume = Cone(q, V(0f, 0.05f), top, 0.05f, 0.105f);
                Lay(ref c, cream, plume - 0.028f, px);
                Lay(ref c, C(Plumes[i]), plume, px);
                Lay(ref c, cream, Mathf.Max(plume + 0.03f, V(q.x, Mathf.Repeat(q.y, 0.16f) - 0.08f).magnitude - 0.026f), px);
            }
            float body = Melt(Oval(p, 0.02f, -0.18f, 0.42f, 0.32f), Cone(p, V(0.24f, -0.06f), V(0.42f, 0.46f), 0.2f, 0.125f), 0.08f);
            float comb = Min(Circle(p, 0.32f, 0.65f, 0.075f), Min(Circle(p, 0.43f, 0.69f, 0.08f), Circle(p, 0.53f, 0.63f, 0.065f))), wattle = Oval(p, 0.53f, 0.3f, 0.055f, 0.1f);
            float beak = Tri(p, V(0.52f, 0.52f), V(0.52f, 0.39f), V(0.74f, 0.44f));
            Lay(ref c, cream, Min(Min(body, comb), Min(wattle, beak)) - 0.032f, px);
            Lay(ref c, red, Min(comb, wattle), px);
            Lay(ref c, gold, beak, px);
            Lay(ref c, C(0x1C1420), body, px);
            float ruff = Mathf.Max(body + 0.02f, Mathf.Abs(Vector2.Dot(p - V(0.33f, 0.2f), V(0.33f, 0.94f))) - 0.1f);
            Lay(ref c, Mathf.Repeat((p.x - p.y * 0.35f) * 11f, 1f) < 0.5f ? red : gold, ruff, px);
            Lay(ref c, cream, Circle(p, 0.44f, 0.5f, 0.045f), px);
            Lay(ref c, ink, Circle(p, 0.45f, 0.5f, 0.022f), px);
            const float r = 0.25f;
            return Over2(c, Bloom((p - V(-0.03f, -0.19f)) / r, px / r, 5));
        }

        // Head Chef

        // A chef's tall white hat.
        public static Color ChefHat(Vector2 p, float px)
        {
            Color c = Color.clear, shade = C(0xB8C4D8);
            var m = V(Mathf.Abs(p.x), p.y);
            float puff = Min(Circle(m, 0.46f, 0.24f, 0.33f), Circle(p, 0f, 0.44f, 0.42f)), band = Mathf.Max(m.x - 0.52f - 0.05f * p.y, Mathf.Abs(p.y + 0.42f) - 0.32f) - 0.02f, all = Min(Melt(puff, band, 0.06f), EmojiArt.Box(p - V(0f, -0.02f), V(0.5f, 0.2f), 0.05f));
            Lay(ref c, C(0x26304A), all - 0.04f, px);
            Lay(ref c, Solid(Color.Lerp(Color.white, shade, Mathf.Clamp01(0.15f + p.x * 0.7f - p.y * 0.35f))), all, px);
            Lay(ref c, new Color(0.45f, 0.53f, 0.68f, 0.55f), Mathf.Max(all + 0.04f, Min(Mathf.Abs(Circle(p, 0f, 0.44f, 0.42f)) - 0.012f, 9f) + Mathf.Clamp01(p.y - 0.36f)), px);
            float pleat = Mathf.Abs(Mathf.Repeat(p.x * 5f + 0.5f, 1f) - 0.5f) / 5f;
            Lay(ref c, new Color(0.45f, 0.53f, 0.68f, 0.6f), Mathf.Max(pleat - 0.01f, Mathf.Max(all + 0.05f, Mathf.Abs(p.y + 0.18f) - 0.2f)), px);
            Lay(ref c, C(0xE8563C), Mathf.Max(band, Mathf.Abs(p.y + 0.6f) - 0.1f), px);
            Lay(ref c, new Color(1f, 1f, 1f, 0.35f), Mathf.Max(band, Mathf.Abs(p.y + 0.54f) - 0.014f), px);
            return c;
        }

        // Things to eat: 0 tomato, 1 fried egg, 2 mushroom, 3 chilli, 4 lemon, 5 pizza.
        public const int Foods = 6;
        public static Color Food(Vector2 p, float px, int kind)
        {
            Color c = Color.clear;
            float r = p.magnitude, a = Mathf.Atan2(p.x, p.y) / (Mathf.PI * 2f);
            if (kind == 0 || kind == 4) // a slice
            {
                bool lemon = kind == 4;
                int n = lemon ? 8 : 5;
                Color rind = lemon ? C(0xF6B818) : C(0xC81E1E), flesh = lemon ? C(0xFFF6C8) : C(0xF0503A), wet = lemon ? C(0xFFDA3A) : C(0xFF8A5A);
                Lay(ref c, Solid(rind * 0.42f), r - 0.93f, px);
                Lay(ref c, rind, r - 0.88f, px);
                Lay(ref c, flesh, r - 0.78f, px);
                float k = a * n - Mathf.Round(a * n), wedge = Mathf.Max(Mathf.Max(r - 0.68f, 0.16f - r), Mathf.Abs(k) / n * Mathf.PI * 2f * r - Mathf.PI / n * r + 0.055f) - 0.02f;
                Lay(ref c, Solid(Color.Lerp(wet, Color.white, 0.25f * Mathf.Clamp01(p.y - p.x))), wedge, px);
                float along = k / n * Mathf.PI * 2f * r;
                if (!lemon) Lay(ref c, C(0xFFE8A0), Min(Oval(V(Mathf.Abs(along), r), 0.1f, 0.5f, 0.035f, 0.06f), Oval(V(along, r), 0f, 0.36f, 0.03f, 0.055f)), px);
            }
            else if (kind == 1)
            {
                float blob = r - (0.76f + 0.09f * Mathf.Sin(a * 18.85f + 0.6f) + 0.05f * Mathf.Sin(a * 31.4f + 2f));
                Lay(ref c, C(0x8A6A48), blob - 0.045f, px);
                Lay(ref c, C(0xE8D2AC), blob, px);
                Lay(ref c, C(0xFFFDF6), blob + 0.05f, px);
                Lay(ref c, C(0xE88A10), Circle(p, 0.03f, 0.02f, 0.36f), px);
                Lay(ref c, Color.Lerp(C(0xFFB21E), C(0xFFD94A), Mathf.Clamp01(0.5f + (p.y - p.x) * 1.2f)), Circle(p, 0.03f, 0.02f, 0.33f), px);
                Lay(ref c, new Color(1f, 1f, 1f, 0.85f), Oval(Turn(p - V(-0.1f, 0.15f), 40f), 0f, 0f, 0.09f, 0.045f), px);
            }
            else if (kind == 2)
            {
                float cap = Mathf.Max(Oval(p, 0f, 0.05f, 0.85f, 0.7f), 0.02f - p.y - 0.12f * p.x * p.x), stem = Mathf.Max(Mathf.Abs(p.x) - 0.2f - 0.12f * p.y * p.y, Mathf.Max(p.y - 0.1f, -0.75f - p.y)) - 0.03f;
                Lay(ref c, C(0x3A2416), Min(cap, stem) - 0.045f, px);
                Lay(ref c, Color.Lerp(C(0xFFF4E0), C(0xD8BC98), Mathf.Clamp01(0.4f + p.x * 2f)), stem, px);
                Lay(ref c, Color.Lerp(C(0xE2B184), C(0x9A6238), Mathf.Clamp01(0.45f + p.x * 0.5f - p.y * 0.6f)), cap, px);
                Lay(ref c, new Color(1f, 1f, 1f, 0.4f), Oval(Turn(p - V(-0.34f, 0.42f), 35f), 0f, 0f, 0.2f, 0.08f), px);
            }
            else if (kind == 3)
            {
                var q = V(p.x, p.y + 0.5f * p.x * p.x - 0.12f);
                float pod = Cone(q, V(-0.42f, 0.05f), V(0.82f, 0.05f), 0.23f, 0.03f), stalk = Min(Cone(p, V(-0.56f, 0.03f), V(-0.88f, 0.36f), 0.075f, 0.045f), Oval(p, -0.6f, 0f, 0.13f, 0.2f));
                Lay(ref c, C(0x3A060A), Min(pod, stalk) - 0.04f, px);
                Lay(ref c, Color.Lerp(C(0xE8201E), C(0xA80C18), Mathf.Clamp01(0.5f - q.y * 3f)), pod, px);
                Lay(ref c, C(0x4AA03A), stalk, px);
                Lay(ref c, new Color(1f, 1f, 1f, 0.55f), Line(q, -0.4f, 0.14f, 0.2f, 0.12f, 0.022f), px);
            }
            else
            {
                float slice = Tri(p, V(-0.72f, 0.52f), V(0.72f, 0.52f), V(0f, -0.92f)) - 0.04f, crust = EmojiArt.Segment(p, V(-0.68f, 0.6f), V(0.68f, 0.6f)) - 0.17f;
                Lay(ref c, C(0x4A200C), Min(slice, crust) - 0.045f, px);
                Lay(ref c, Color.Lerp(C(0xFFC23A), C(0xFFE28A), CodeCosmetics.Noise(p * 7f)), slice, px);
                foreach (var (x, y) in new[] { (-0.28f, 0.22f), (0.3f, 0.12f), (0f, -0.34f) })
                {
                    float top = Mathf.Max(Circle(p, x, y, 0.19f), slice + 0.02f);
                    Lay(ref c, C(0x9A1A14), top, px);
                    Lay(ref c, C(0xE0452E), top + 0.028f, px);
                }
                Lay(ref c, C(0x3E9A3C), Min(Oval(Turn(p - V(0.04f, 0.34f), 60f), 0f, 0f, 0.06f, 0.12f), Oval(Turn(p - V(-0.14f, -0.12f), -30f), 0f, 0f, 0.05f, 0.1f)), px);
                Lay(ref c, Color.Lerp(C(0xC87A2E), C(0xF4C27C), Mathf.Clamp01(0.5f + (p.y - 0.6f) * 4f)), crust, px);
            }
            return c;
        }

        // An iron frying pan from above with breakfast in it, its handle up to the right.
        public static Color PanTop(Vector2 p, float px)
        {
            Color c = Color.clear;
            Vector2 mid = V(-0.16f, -0.16f), q = p - mid;
            float r = q.magnitude, handle = Cone(p, V(0.24f, 0.24f), V(0.84f, 0.84f), 0.075f, 0.1f);
            Lay(ref c, C(0x0C0E14), Min(r - 0.72f, handle - 0.035f), px);
            Lay(ref c, C(0x7A3A1C), handle, px);
            Lay(ref c, new Color(1f, 0.85f, 0.65f, 0.35f), Line(p, 0.42f, 0.48f, 0.78f, 0.84f, 0.018f), px);
            Lay(ref c, C(0x0C0E14), Circle(p, 0.83f, 0.83f, 0.035f), px);
            Lay(ref c, Color.Lerp(C(0x3A4150), C(0x7C8798), Mathf.Pow(0.5f + 0.5f * Mathf.Cos(Mathf.Atan2(q.y, q.x) * 2f + 1.4f), 3f)), r - 0.69f, px);
            Lay(ref c, Solid(Color.Lerp(C(0x1C2028), C(0x323844), Mathf.Clamp01(0.4f + q.y - q.x)) * (0.96f + 0.05f * Mathf.Sin(r * 90f))), r - 0.6f, px);
            (int kind, float x, float y, float size, float turn)[] meal = { (1, -0.18f, 0.14f, 0.34f, 0f), (1, 0.2f, -0.12f, 0.33f, 130f), (0, -0.24f, -0.3f, 0.19f, 20f), (2, 0.2f, 0.3f, 0.18f, -20f), (3, 0.02f, -0.45f, 0.19f, 12f) };
            foreach (var (kind, x, y, size, turn) in meal)
            {
                Vector2 f = Turn(q - V(x, y), turn) / size;
                if (Mathf.Abs(f.x) < 1f && Mathf.Abs(f.y) < 1f) c = Over2(c, Food(f, px / size, kind));
            }
            return c;
        }

        // The same pan from the side, its handle to the right. The dish runs from -0.8 to 0.36 and its rim is at 0.
        public static Color PanSide(Vector2 p, float px)
        {
            Color c = Color.clear;
            float dish = EmojiArt.Polygon(p, new[] { V(-0.82f, 0f), V(0.38f, 0f), V(0.26f, -0.26f), V(-0.7f, -0.26f) }) - 0.03f, handle = Cone(p, V(0.36f, -0.04f), V(0.94f, 0.14f), 0.045f, 0.06f);
            Lay(ref c, C(0x0C0E14), Min(dish, handle) - 0.03f, px);
            Lay(ref c, C(0x7A3A1C), handle, px);
            Lay(ref c, Solid(Color.Lerp(C(0x20242E), C(0x5A6474), Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(p.x + 0.45f) * 1.5f), 2f))), dish, px);
            Lay(ref c, C(0x8A95A6), EmojiArt.Segment(p, V(-0.82f, 0.005f), V(0.38f, 0.005f)) - 0.025f, px);
            return c;
        }
    }
}
