using UnityEngine;

namespace Palace
{
    // The drawings of Sugar Rush, Pharaoh's Gold, Emerald Dragon and Event Horizon. Everything sits within about 1 either way.
    public static partial class ThemeArt
    {
        private static Color Solid(Color c) => new Color(c.r, c.g, c.b, 1f);

        // A cone with round ends: thick at a, thinner at b.
        private static float Cone(Vector2 p, Vector2 a, Vector2 b, float ra, float rb)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - a - ab * t).magnitude - Mathf.Lerp(ra, rb, t);
        }

        // Two shapes melted together.
        private static float Melt(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        // Sugar Rush

        // A shiny ball of swirled sugar.
        public static Color Gobstopper(Vector2 p, float px, Color one, Color two)
        {
            float r = p.magnitude;
            Color c = Color.clear;
            Lay(ref c, C(0x7A1F55), r - 0.94f, px);
            float swirl = Mathf.Sin(Mathf.Atan2(p.y, p.x) * 6f + r * 5f);
            Color body = Color.Lerp(one, two, Mathf.Clamp01(0.5f + swirl * 5f));
            body = Color.Lerp(body, body * 0.6f, Mathf.Clamp01((V(p.x + 0.25f, p.y - 0.3f).magnitude - 0.55f) * 1.1f));
            body = Color.Lerp(body, Color.white, Mathf.Clamp01(-Oval(Turn(p, -35f), -0.42f, 0.42f, 0.2f, 0.11f) * 14f) * 0.85f);
            body.a = 1f;
            Lay(ref c, body, r - 0.88f, px);
            return c;
        }

        // A spiral lollipop on a stick. turn winds the spiral.
        public static Color Lollipop(Vector2 p, float px, float turn, Color one, Color two)
        {
            Color c = Color.clear, dark = C(0x7A1F55);
            Lay(ref c, dark, Line(p, 0f, 0f, 0f, -0.94f, 0.065f), px);
            Lay(ref c, Color.Lerp(C(0xFFF6EA), C(0xE6CFC4), Mathf.Clamp01(p.x * 12f + 0.5f)), Line(p, 0f, 0f, 0f, -0.94f, 0.038f), px);
            Vector2 q = p - V(0f, 0.34f);
            float r = q.magnitude;
            Lay(ref c, dark, r - 0.62f, px);
            float swirl = Mathf.Sin(Mathf.Atan2(q.y, q.x) * 2f + r * 17f - turn * Mathf.PI * 2f);
            Color body = Color.Lerp(one, two, Mathf.Clamp01(0.5f + swirl * 3.5f));
            body = Color.Lerp(body, body * 0.72f, Mathf.Clamp01((V(q.x + 0.15f, q.y - 0.18f).magnitude - 0.42f) * 2.2f));
            body = Color.Lerp(body, Color.white, Mathf.Clamp01(-Oval(Turn(q, -35f), -0.3f, 0.26f, 0.13f, 0.06f) * 22f) * 0.8f);
            body.a = 1f;
            Lay(ref c, body, r - 0.575f, px);
            return c;
        }

        // A wrapped sweet with twisted ends.
        public static Color Sweet(Vector2 p, float px, Color skin)
        {
            Color c = Color.clear, dark = skin * 0.35f;
            dark.a = 1f;
            float ax = Mathf.Abs(p.x);
            float ends = Mathf.Max(Mathf.Abs(p.y) - (ax - 0.32f) * 0.8f, ax - 0.9f + 0.05f * Mathf.Cos(p.y * 26f));
            ends = Mathf.Max(ends, 0.36f - ax);
            float ball = Oval(p, 0f, 0f, 0.5f, 0.42f);
            Lay(ref c, dark, Min(ends, ball) - 0.045f, px);
            Color twist = Color.Lerp(skin, Color.white, 0.35f + 0.3f * Mathf.Sin(p.y / Mathf.Max(0.05f, ax - 0.3f) * 9f));
            twist.a = 1f;
            Lay(ref c, twist, ends, px);
            Color body = Color.Lerp(skin, Color.white, Mathf.Clamp01(Mathf.Sin((p.x + p.y * 0.6f) * 14f) * 4f) * 0.75f);
            body = Color.Lerp(body, body * 0.7f, Mathf.Clamp01(-p.y * 2f));
            body = Color.Lerp(body, Color.white, Mathf.Clamp01(-Oval(p, -0.16f, 0.2f, 0.16f, 0.07f) * 26f) * 0.85f);
            body.a = 1f;
            Lay(ref c, body, ball, px);
            return c;
        }

        // Pharaoh's Gold

        // A winged scarab holding up the sun. flap folds the wings (1 = wide open).
        public static Color Scarab(Vector2 p, float px, float flap)
        {
            Color c = Color.clear, dark = C(0x2A1606), gold = C(0xF2BE3C), blue = C(0x1D49B8), teal = C(0x23A8A0), red = C(0xC8372C);
            float ax = Mathf.Abs(p.x) / Mathf.Max(0.25f, flap);
            Vector2 w = V(ax, p.y + 0.16f);
            float r = w.magnitude, a = Mathf.Atan2(w.y, w.x) * Mathf.Rad2Deg; // the wing is a fan of feathers
            float wing = Mathf.Max(Mathf.Max(r - 0.98f + 0.05f * Mathf.Abs(Mathf.Sin(a * 0.105f)), 0.14f - r), Mathf.Max(-4f - a, a - 52f) * 0.0175f * r);
            Lay(ref c, dark, wing - 0.03f, px);
            Color feather = r < 0.42f ? gold : r < 0.6f ? red : r < 0.8f ? teal : blue;
            float quill = Mathf.Abs(Mathf.Repeat(a / 9.5f, 1f) - 0.5f), band = Mathf.Min(Mathf.Abs(r - 0.42f), Mathf.Min(Mathf.Abs(r - 0.6f), Mathf.Abs(r - 0.8f)));
            feather = Color.Lerp(feather, gold, Mathf.Clamp01((quill - 0.42f) * 14f) * 0.9f);
            feather = Color.Lerp(feather, C(0xFFE39A), Mathf.Clamp01(1.4f - band / 0.016f));
            feather.a = 1f;
            Lay(ref c, feather, wing, px);

            float mx = Mathf.Abs(p.x);
            float legs = Min(Line(V(mx, p.y), 0.14f, 0.18f, 0.3f, 0.5f, 0.032f), Line(V(mx, p.y), 0.14f, -0.42f, 0.3f, -0.7f, 0.032f));
            Lay(ref c, dark, legs - 0.02f, px);
            Lay(ref c, gold, legs, px);
            float shell = Oval(p, 0f, -0.2f, 0.27f, 0.38f), head = Oval(p, 0f, 0.22f, 0.17f, 0.13f);
            Lay(ref c, dark, Min(shell, head) - 0.035f, px);
            Color back = Color.Lerp(C(0x12318A), C(0x4C86F0), Mathf.Clamp01(1f - V(p.x + 0.1f, p.y + 0.08f).magnitude * 2.6f));
            back = Color.Lerp(back, gold, Mathf.Clamp01(1.5f - Mathf.Abs(shell + 0.03f) / 0.02f));
            if (p.y < 0.02f) back = Color.Lerp(back, gold, Mathf.Clamp01(1.5f - mx / 0.014f));
            back = Color.Lerp(back, gold, Mathf.Clamp01(1.5f - Mathf.Abs(p.y - 0.02f) / 0.016f));
            back.a = 1f;
            Lay(ref c, back, shell, px);
            Lay(ref c, gold, head, px);
            float sun = Circle(p, 0f, 0.62f, 0.2f);
            Lay(ref c, dark, sun - 0.035f, px);
            Lay(ref c, Color.Lerp(C(0xFF5A2A), C(0xFFD35A), Mathf.Clamp01(-sun * 7f)), sun, px);
            return c;
        }

        // Carved picture signs, one in each square of a grid (0 to 5).
        private static float Glyph(int which, Vector2 q)
        {
            float ax = Mathf.Abs(q.x);
            switch (which)
            {
                case 0: // an eye with its tail
                    return Min(Min(Mathf.Abs(Mathf.Max(Circle(q, 0f, -0.32f, 0.52f), Circle(q, 0f, 0.42f, 0.52f))) - 0.035f, Circle(q, 0f, 0.05f, 0.1f)), Min(Line(q, 0f, -0.1f, 0.04f, -0.34f, 0.035f), Line(q, 0.1f, -0.08f, 0.32f, -0.32f, 0.035f)));
                case 1: // an ankh
                    return Min(Mathf.Abs(Oval(q, 0f, 0.2f, 0.13f, 0.18f)) - 0.04f, Min(Line(q, 0f, 0f, 0f, -0.38f, 0.045f), Line(q, -0.2f, -0.04f, 0.2f, -0.04f, 0.045f)));
                case 2: // water
                {
                    float wave = 0.07f * (Mathf.Abs(Mathf.Repeat(q.x * 4f, 1f) - 0.5f) * 4f - 1f);
                    float d = Min(Mathf.Abs(q.y - 0.2f - wave), Min(Mathf.Abs(q.y - wave), Mathf.Abs(q.y + 0.2f - wave))) - 0.035f;
                    return Mathf.Max(d, ax - 0.36f);
                }
                case 3: // the sun
                    return Min(Circle(q, 0f, 0f, 0.09f), Mathf.Abs(q.magnitude - 0.28f) - 0.04f);
                case 4: // a pyramid
                    return Min(Mathf.Max(Mathf.Abs(q.y + 0.04f + ax * 1.25f - 0.36f) * 0.62f - 0.04f, -0.32f - q.y), Mathf.Max(Mathf.Abs(q.y + 0.3f) - 0.04f, ax - 0.46f));
                default: // a feather
                    return Min(Line(q, 0f, -0.38f, 0f, 0.3f, 0.03f), Mathf.Abs(Oval(q, 0.05f, 0.1f, 0.15f, 0.26f)) - 0.035f);
            }
        }

        // A sandstone slab covered in carvings; or just its carvings, alight.
        public static Color Slab(Vector2 p, float px, bool alight)
        {
            Vector2 g = V((p.x + 0.84f) / 0.56f, (p.y + 0.84f) / 0.42f);
            int cx = Mathf.Clamp(Mathf.FloorToInt(g.x), 0, 2), cy = Mathf.Clamp(Mathf.FloorToInt(g.y), 0, 3);
            Vector2 q = V((g.x - cx - 0.5f) * 1.33f, g.y - cy - 0.5f);
            float carve = Glyph((cx * 5 + cy * 7 + cx * cy) % 6, q) * 0.42f, box = EmojiArt.Box(p, V(0.97f, 0.97f), 0.06f);
            if (alight)
            {
                Color glow = Color.Lerp(C(0xFFB52E), Color.white, Mathf.Clamp01(-carve * 40f));
                glow.a = Mathf.Max(Mathf.Clamp01(0.5f - carve / px), Mathf.Exp(-Mathf.Max(0f, carve) * 24f) * 0.6f) * Mathf.Clamp01(-box * 14f);
                return glow;
            }
            Color c = Color.clear;
            float grain = CodeCosmetics.Noise(p * 9f + V(4f, 8f)) * 0.6f + CodeCosmetics.Noise(p * 31f) * 0.4f;
            Color stone = Color.Lerp(C(0xA9773A), C(0xE2B872), grain);
            stone = Color.Lerp(stone, C(0xF6D9A0), Mathf.Clamp01(1f - Mathf.Abs(box + 0.02f) / 0.02f) * 0.7f);
            stone = Color.Lerp(stone, C(0x6E4618), Mathf.Clamp01(1.5f - Mathf.Abs(box + 0.09f) / 0.014f) * 0.8f);
            stone = Color.Lerp(stone, C(0xFBE3B2), Mathf.Clamp01(0.5f - Glyph((cx * 5 + cy * 7 + cx * cy) % 6, q + V(-0.03f, 0.04f)) * 0.42f / px) * 0.6f); // light catching the lower edge
            stone = Color.Lerp(stone, C(0x5A3710), Mathf.Clamp01(0.5f - carve / px));
            stone.a = 1f;
            Lay(ref c, C(0x3A230A), box, px);
            Lay(ref c, stone, box + 0.025f, px);
            return c;
        }

        // Emerald Dragon

        // Overlapping scales, one per unit: how far across the scale this point is (0 middle, 1 edge), and a number for that scale.
        public static float ScaleTile(Vector2 p, out float id)
        {
            int iy = Mathf.FloorToInt(p.y);
            for (int row = iy + 1; row >= iy - 1; row--) // upper rows lie over lower ones
            {
                float shift = (row & 1) * 0.5f;
                int col = Mathf.RoundToInt(p.x - shift);
                float d = V(p.x - col - shift, (p.y - row) * 0.82f).magnitude / 0.66f;
                if (d > 1f) continue;
                id = Mathf.Repeat(Mathf.Sin(col * 12.99f + row * 78.23f) * 43758.55f, 1f);
                return d;
            }
            id = 0f;
            return 1f;
        }

        // The dragon's head and neck from the side, facing right. jaw: 0 shut, 1 wide open.
        public static Color Dragon(Vector2 p, float px, float jaw, Color skin, Color gold)
        {
            Color c = Color.clear, dark = skin * 0.16f, bone = C(0xFFF3D0);
            dark.a = 1f;
            if (Cone(p, V(-1.05f, -1.05f), V(-0.42f, 0.1f), 0.5f, 0.45f) > 0f && p.y < (p.x > -0.2f ? -0.75f : -0.6f) || p.y > 0.6f && p.x > 0.05f || p.y > 0.42f && p.x > 0.35f) return c; // empty air
            Vector2 hinge = V(-0.2f, -0.02f);
            float drop = Mathf.Lerp(8f, 40f, jaw);
            Vector2 j = Turn(p - hinge, drop); // the lower jaw's own frame, pointing along +x
            float neck = Cone(p, V(-1.0f, -1.05f), V(-0.42f, 0f), 0.38f, 0.27f);
            float skull = Circle(p, -0.27f, 0.16f, 0.32f), snout = Cone(p, V(-0.12f, 0.17f), V(0.56f, 0.09f), 0.24f, 0.13f);
            float head = Melt(Melt(neck, skull, 0.1f), Melt(snout, Circle(p, 0.6f, 0.17f, 0.09f), 0.05f), 0.08f);
            float chin = Cone(j, V(0f, -0.03f), V(0.7f, 0f), 0.16f, 0.06f);

            // spines down the back of the neck, and the far horn
            float spines = 9f;
            for (int i = 0; i < 5 && p.x < -0.4f; i++)
            {
                float t = i / 4f;
                Vector2 at = Vector2.Lerp(V(-0.55f, 0.3f), V(-1.12f, -0.62f), t);
                spines = Min(spines, Cone(p, at, at + V(-0.2f, 0.17f - t * 0.05f), 0.09f, 0.005f));
            }
            Lay(ref c, dark, spines - 0.03f, px);
            Lay(ref c, Solid(gold * 0.8f), spines, px);
            float far = Min(Cone(p, V(-0.2f, 0.4f), V(-0.42f, 0.72f), 0.08f, 0.055f), Cone(p, V(-0.42f, 0.72f), V(-0.7f, 0.86f), 0.055f, 0.005f));
            Lay(ref c, dark, far - 0.03f, px);
            Lay(ref c, Solid(bone * 0.7f), far, px);

            // the mouth, the lower jaw and its teeth
            float mouth = Cone(p, hinge + V(0.05f, -0.02f), V(0.42f, -0.02f - 0.17f * jaw), 0.15f, 0.05f + 0.06f * jaw);
            Lay(ref c, C(0x5A0A14), mouth, px);
            Lay(ref c, dark, chin - 0.03f, px);
            Color under = Color.Lerp(skin * 0.75f, gold, 0.22f);
            under.a = 1f;
            Lay(ref c, under, chin, px);
            for (int i = 0; i < 4 && p.x > 0f && p.y < 0.2f; i++)
            {
                float x = 0.3f + i * 0.12f, tall = i == 3 ? 0.13f : 0.085f;
                float tooth = Cone(j, V(x, 0.05f), V(x + 0.015f, 0.05f + tall), 0.032f, 0.003f);
                Lay(ref c, bone, tooth, px);
            }
            for (int i = 0; i < 5 && p.x > 0f && p.y < 0.1f && p.y > -0.3f; i++) // the upper teeth hang from under the snout
            {
                float x = 0.08f + i * 0.12f, tall = i == 4 ? 0.16f : 0.1f, y = Mathf.Lerp(-0.03f, -0.02f, i / 4f);
                Lay(ref c, dark, Cone(p, V(x, y), V(x + 0.01f, y - tall), 0.04f, 0.004f) - 0.018f, px);
                Lay(ref c, bone, Cone(p, V(x, y), V(x + 0.01f, y - tall), 0.036f, 0.003f), px);
            }

            // the head and neck, in scales
            Lay(ref c, dark, head - 0.032f, px);
            float edge = ScaleTile(Turn(p, -20f) * 8.5f, out float id);
            Color body = Color.Lerp(skin * 0.55f, Color.Lerp(skin, Color.white, 0.2f), Mathf.Clamp01(0.45f + p.y * 0.75f + p.x * 0.12f + (id - 0.5f) * 0.18f));
            body = Color.Lerp(body, body * 0.6f, Mathf.Clamp01((edge - 0.74f) * 4f));
            float belly = Mathf.Clamp01((p.x * 0.86f - p.y * 0.52f + 0.2f) * 7f) * Mathf.Clamp01((-0.14f - p.y) * 9f); // the paler plates down the throat
            body = Color.Lerp(body, Color.Lerp(gold, skin, 0.3f) * (0.75f + 0.25f * Mathf.Clamp01(Mathf.Abs(Mathf.Repeat((p.x * 0.52f + p.y * 0.86f) * 7f, 1f) - 0.5f) * 5f)), belly);
            body.a = 1f;
            Lay(ref c, body, head, px);

            // the near horn, brow, eye and nostril
            float horn = Min(Cone(p, V(-0.36f, 0.38f), V(-0.62f, 0.68f), 0.1f, 0.07f), Cone(p, V(-0.62f, 0.68f), V(-0.96f, 0.78f), 0.07f, 0.005f));
            Lay(ref c, dark, horn - 0.03f, px);
            Color ivory = Color.Lerp(bone, gold, 0.35f + 0.35f * Mathf.Sin((p.x - p.y) * 34f));
            ivory.a = 1f;
            Lay(ref c, ivory, horn, px);
            Vector2 e = Turn(p - V(-0.02f, 0.21f), 14f);
            float eye = Mathf.Max(Circle(e, 0f, -0.08f, 0.15f), Circle(e, 0f, 0.09f, 0.15f));
            Lay(ref c, dark, eye - 0.04f, px);
            Lay(ref c, Color.Lerp(C(0xFFA41E), C(0xFFF7A8), Mathf.Clamp01(1f - e.magnitude * 9f)), eye, px);
            Lay(ref c, dark, Mathf.Max(Oval(e, 0.01f, 0f, 0.018f, 0.07f), eye), px);
            Lay(ref c, dark, Cone(p, V(-0.2f, 0.33f), V(0.17f, 0.265f), 0.045f, 0.02f), px);
            Lay(ref c, dark, Oval(Turn(p - V(0.59f, 0.17f), 30f), 0f, 0f, 0.05f, 0.025f), px);
            c.a *= Mathf.Clamp01((p.x + p.y + 1.72f) * 2.6f); // the neck fades away at the corner
            return c;
        }

        // Solid emerald: flat facets, each catching the light its own way.
        public static Color Crystal(Vector2 p)
        {
            Vector2 q = V(p.x * 2.1f + p.y * 0.35f, p.y * 2.6f - p.x * 0.4f);
            float ix = Mathf.Floor(q.x), iy = Mathf.Floor(q.y), fx = q.x - ix, fy = q.y - iy;
            bool lean = Mathf.Repeat(ix + iy, 2f) < 1f, upper = lean ? fx + fy > 1f : fy > fx;
            float shade = Mathf.Repeat(Mathf.Sin(ix * 12.99f + iy * 78.23f + (upper ? 37f : 0f)) * 43758.55f, 1f);
            float seam = Mathf.Min(Mathf.Min(Mathf.Min(fx, 1f - fx), Mathf.Min(fy, 1f - fy)), Mathf.Abs(lean ? fx + fy - 1f : fy - fx) * 0.7f);
            Color c = Color.Lerp(C(0x04653A), C(0x3CF09A), shade * shade * 0.85f + 0.08f * (p.y + 1f));
            c = Color.Lerp(c, C(0xDFFFEA), Mathf.Clamp01(1f - seam * 26f) * 0.6f);
            c.a = 1f;
            return c;
        }

        // One cut gem, white and grey so it can be tinted.
        public static Color Gem(Vector2 p, float px)
        {
            float ax = Mathf.Abs(p.x), d = Mathf.Max(ax * 0.62f + Mathf.Abs(p.y + 0.12f) * 0.62f - 0.52f, p.y - 0.42f);
            Color c = Color.clear;
            float shade = p.y > 0.12f ? (ax < 0.3f ? 1f : 0.86f) : p.x < -0.2f ? 0.95f : p.x < 0.2f ? 0.78f : 0.6f;
            Lay(ref c, new Color(0.3f, 0.34f, 0.32f, 1f), d - 0.07f, px);
            Lay(ref c, new Color(shade, shade, shade, 1f), d, px);
            return c;
        }

        // Event Horizon

        // How hot the glowing gas is, from the hole outwards.
        public static Color Gas(float r)
        {
            Color c = Color.Lerp(C(0xFFF8E0), C(0xFFB040), Mathf.Clamp01((r - 0.36f) * 5.5f));
            c = Color.Lerp(c, C(0xF0407A), Mathf.Clamp01((r - 0.54f) * 4f));
            return Color.Lerp(c, C(0x6A2AD8), Mathf.Clamp01((r - 0.76f) * 4f));
        }

        // The gas from above, winding inwards; clear in the middle. turn spins it.
        public static Color GasDisc(Vector2 p, float turn)
        {
            float r = p.magnitude;
            if (r > 1f || r < 0.24f) return Color.clear;
            float a = Mathf.Atan2(p.y, p.x), w = turn * Mathf.PI * 2f;
            float streak = 0.5f + 0.28f * Mathf.Sin(a * 3f + Mathf.Log(r) * 9f + w) + 0.22f * Mathf.Sin(a * 7f + Mathf.Log(r) * 23f + w * 2f);
            Color c = Color.Lerp(Gas(r) * 0.55f, Color.Lerp(Gas(r), Color.white, 0.25f), streak);
            c.a = Mathf.Clamp01((r - 0.3f) * 14f) * Mathf.Clamp01((1f - r) * 2.6f) * (0.35f + 0.65f * streak);
            return c;
        }

        // A black hole seen nearly edge-on: gas behind, the light bent up over the top, the black middle, and gas in front.
        public static Color BlackHole(Vector2 p, float px, float turn, bool back)
        {
            Color c = Color.clear;
            float r = p.magnitude;
            const float flat = 0.27f;
            Color disc = GasDisc(V(p.x, p.y / flat), turn);
            float glow = Mathf.Exp(-Mathf.Max(0f, r - 0.34f) * 6.5f) * 0.55f;
            c = new Color(1f, 0.5f, 0.35f, glow * Mathf.Clamp01((1f - r) * 5f));
            if (back) c = Over2(c, disc);
            float bent = (r - 0.44f) / 0.075f, arc = Mathf.Exp(-bent * bent) * Mathf.Clamp01(p.y * 5f + 0.55f); // light from behind, bent round
            c = Over2(c, new Color(1f, 0.72f, 0.42f, arc * 0.9f));
            Lay(ref c, Color.black, r - 0.33f, px);
            Lay(ref c, C(0xFFF2D2), Mathf.Abs(r - 0.335f) - 0.012f, px);
            disc.a *= Mathf.Clamp01(-p.y * 60f + 0.5f);
            c = Over2(c, disc);
            return c;
        }

        // Lays one see-through colour over another.
        private static Color Over2(Color under, Color art)
        {
            float a = art.a + under.a * (1f - art.a);
            if (a < 0.0001f) return Color.clear;
            Color c = (art * art.a + under * (under.a * (1f - art.a))) / a;
            c.a = a;
            return c;
        }
    }
}
