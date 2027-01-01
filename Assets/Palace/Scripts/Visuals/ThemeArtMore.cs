using UnityEngine;

namespace Palace
{
    // Drawings for Sugar Rush, Pharaoh's Gold, Emerald Dragon and Event Horizon, about 1 either way.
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
            float grain = ArtNoise.Noise(p * 9f + V(4f, 8f)) * 0.6f + ArtNoise.Noise(p * 31f) * 0.4f;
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

        // A black hole nearly edge-on, the light bent up over the top.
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
