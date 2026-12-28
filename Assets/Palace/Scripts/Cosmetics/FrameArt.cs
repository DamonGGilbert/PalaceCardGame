using UnityEngine;

namespace Palace
{
    // Paints the picture frames: polished rings, cut gems, laurel leaves, fire, ice and the rest. Every point is worked out from the shape, lit from the top left.
    // Lengths are fractions of the picture's half-size; v runs from -1 (the ring's inner edge) to 1 (its outer edge), and shapes may stick out past it.
    internal static partial class FrameArt
    {
        private const float Mid = (AvatarFrames.Inner + AvatarFrames.Outer) * 0.5f, W = (AvatarFrames.Outer - AvatarFrames.Inner) * 0.5f, Px = 2f / AvatarFrames.Size;
        private static readonly Vector3 Light = new Vector3(-0.47f, 0.66f, 0.59f);
        private static readonly Color Ink = new Color(0.05f, 0.04f, 0.08f);

        // One dot of the picture, and the way its light falls.
        private struct Spot
        {
            public Vector2 p, outward, along; // where it is; and which way is outwards and clockwise from there
            public float turn, r, v;
        }

        internal static bool Draws(FramePattern f)
        {
            switch (f)
            {
                case FramePattern.Rope: case FramePattern.Vinyl: case FramePattern.Football: return false; // painted in AvatarFrames
                default: return true;
            }
        }

        internal static Color At(FrameSkin f, float x, float y)
        {
            var s = new Spot { p = new Vector2(x, y), r = Mathf.Sqrt(x * x + y * y) };
            if (s.r < AvatarFrames.Inner - 0.07f || s.r > 1f) return Color.clear;
            s.turn = Mathf.Repeat(Mathf.Atan2(x, y) / (Mathf.PI * 2f), 1f);
            s.v = (s.r - Mid) / W;
            s.outward = s.p / s.r;
            s.along = new Vector2(s.outward.y, -s.outward.x);
            Color c = Color.clear, a = f.colour, b = f.colour2;
            switch (f.pattern)
            {
                case FramePattern.Solid: Plain(ref c, s, a, b); break;
                case FramePattern.Double: Pair(ref c, s, a, b); break;
                case FramePattern.Dotted: Beads(ref c, s, a, b); break;
                case FramePattern.Dashed: Links(ref c, s, a, b); break;
                case FramePattern.Gradient: Plain(ref c, s, Blend(s, a, b), Blend(s, a, b) * 0.55f); break;
                case FramePattern.Rainbow: Glass(ref c, s, Color.HSVToRGB(s.turn, 0.78f, 1f)); break;
                case FramePattern.Studs: Gems(ref c, s, a, b); break;
                case FramePattern.Laurel: Leaves(ref c, s, a, b); break;
                case FramePattern.Rift: Shards(ref c, s, a, b); break;
                case FramePattern.Eyes: Eyes(ref c, s, a, b); break;
                case FramePattern.Hazard: Tape(ref c, s, a, b); break;
                case FramePattern.Bolt: Lightning(ref c, s, a, b); break;
                case FramePattern.Waves: Sea(ref c, s, a, b); break;
                case FramePattern.Hearts: Hearts(ref c, s, a, b); break;
                case FramePattern.Stars: Stars(ref c, s, a, b); break;
                case FramePattern.Checker: Squares(ref c, s, a, b); break;
                case FramePattern.Fire: Fire(ref c, s, a, b); break;
                case FramePattern.Ice: Ice(ref c, s, a, b); break;
                case FramePattern.Circuit: Circuit(ref c, s, a, b); break;
                case FramePattern.Weave: Weave(ref c, s, a, b); break;
                case FramePattern.Smoke: Smoke(ref c, s, a, b); break;
                case FramePattern.Wind: Wind(ref c, s, a, b); break;
                case FramePattern.Neon: Neon(ref c, s, a, b); break;
                case FramePattern.Blossom: Blossom(ref c, s, a, b); break;
                case FramePattern.Arcane: Arcane(ref c, s, a, b); break;
                case FramePattern.Candy: Candy(ref c, s, a, b); break;
                case FramePattern.Collar: Collar(ref c, s, a, b); break;
                case FramePattern.Cog: Cog(ref c, s, a, b); break;
                case FramePattern.Tentacle: Coils(ref c, s, a, b); break;
                case FramePattern.DragonScales: Scales(ref c, s, a, b); break;
                case FramePattern.Gas: Gas(ref c, s); break;
                case FramePattern.Folds: Paper(ref c, s, a, b); break;
                case FramePattern.Rails: Rails(ref c, s, a, b); break;
                case FramePattern.Halo: Aurora(ref c, s, a, b); break;
                case FramePattern.Leather: Leather(ref c, s, a, b); break;
                case FramePattern.Brass: Brass(ref c, s, a, b); break;
                case FramePattern.Garland: Garland(ref c, s, a, b); break;
                case FramePattern.Enamel: Enamel(ref c, s, a, b); break;
                case FramePattern.China: China(ref c, s, a, b); break;
            }
            if (f.glow && (f.pattern != FramePattern.Laurel || Mathf.Abs(s.turn - 0.5f) < 0.47f)) Halo(ref c, s, f.pattern == FramePattern.Rainbow ? Color.HSVToRGB(s.turn, 0.6f, 1f) : f.pattern == FramePattern.Fire ? new Color(1f, 0.45f, 0.1f) : Vivid(a, b));
            c.a *= Mathf.Clamp01((1f - s.r) / 0.03f); // nothing is ever cut off by the edge of the picture
            return c;
        }

        // helpers

        private static void Put(ref Color dst, Color src, float d)
        {
            float a = Mathf.Clamp01(0.5f - d / Px) * src.a;
            if (a <= 0f) return;
            float o = a + dst.a * (1f - a);
            Color rgb = (src * a + dst * dst.a * (1f - a)) / o;
            dst = new Color(rgb.r, rgb.g, rgb.b, o);
        }

        // Light added on top (glows, sparks).
        private static void Shine(ref Color dst, Color light, float k)
        {
            if (k <= 0.003f) return;
            light.a = 1f;
            Put(ref dst, new Color(light.r, light.g, light.b, Mathf.Clamp01(k)), -1f);
        }

        private static Color Mix(Color a, Color b, float t) { Color c = Color.Lerp(a, b, t); c.a = 1f; return c; }
        private static Color Dim(Color c, float k) { c *= k; c.a = 1f; return c; }
        private static Color Pale(Color c, float t) => Mix(c, Color.white, t);
        private static Color Blend(Spot s, Color a, Color b) => Mix(a, b, 0.5f + 0.5f * Mathf.Sin(s.turn * Mathf.PI * 2f));
        private static Color Vivid(Color a, Color b)
        {
            Color.RGBToHSV(a, out _, out float sa, out float va);
            Color.RGBToHSV(b, out _, out float sb, out float vb);
            return sa * va > sb * vb ? a : b;
        }
        private static float Band(Spot s, float from, float to) => Mathf.Max(from - s.v, s.v - to) * W;
        private static float Rnd(int i, int j) => CodeCosmetics.Hash(i * 7 + 3, j * 13 + 5);

        // The nearest of n places spaced round the ring: x runs clockwise from it and y outwards from the middle of the ring.
        private static Vector2 Place(Spot s, int n, float shift, out int id)
        {
            float seg = s.turn * n + shift + 0.5f;
            id = Mathf.FloorToInt(seg);
            float a = (seg - id - 0.5f) / n * Mathf.PI * 2f;
            id = (id % n + n) % n;
            return new Vector2(Mathf.Sin(a) * s.r, Mathf.Cos(a) * s.r - Mid);
        }

        // How lit a rounded surface is: (x, y) is its slope, clockwise and outwards.
        private static Color Lit(Spot s, Color c, float x, float y, float gloss)
        {
            float z = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x - y * y));
            Vector2 flat = s.along * x + s.outward * y;
            float d = Mathf.Max(0f, flat.x * Light.x + flat.y * Light.y + z * Light.z);
            var col = Dim(c, 0.34f + 0.86f * d);
            float spec = d * d; spec *= spec; spec *= spec; spec *= spec;
            return Pale(col, Mathf.Clamp01(spec * gloss));
        }

        // A rounded tube running right round, between two edges.
        private static void Tube(ref Color c, Spot s, Color col, float from, float to, float gloss = 0.75f)
        {
            float d = Band(s, from, to);
            if (d > Px) return;
            float y = Mathf.Clamp((s.v - (from + to) * 0.5f) / ((to - from) * 0.5f), -0.98f, 0.98f);
            float sweep = 0.5f + 0.5f * Mathf.Cos((s.turn - 0.88f) * Mathf.PI * 4f); // light catches it at the top left and bottom right
            Put(ref c, Lit(s, Mix(Dim(col, 0.88f), Pale(col, 0.25f), sweep * sweep * sweep), 0f, y * 0.9f, gloss), d);
        }

        private static void Ball(ref Color c, Spot s, Color col, Vector2 q, float size, float gloss = 0.95f)
        {
            float d = q.magnitude - size;
            if (d > 2f * Px) return;
            Put(ref c, new Color(0f, 0f, 0f, 0.45f), d - 1.4f * Px);
            Put(ref c, Lit(s, col, q.x / size * 0.95f, q.y / size * 0.95f, gloss), d);
        }

        private static void Rims(ref Color c, Spot s, Color col, float width = 0.22f)
        {
            Tube(ref c, s, col, -1f, -1f + width);
            Tube(ref c, s, col, 1f - width, 1f);
        }

        private static void Halo(ref Color c, Spot s, Color glow)
        {
            float k = Mathf.Exp(-Mathf.Max(0f, Mathf.Abs(s.v) - 0.8f) * 0.95f) * 0.55f * Mathf.Clamp01((1f - s.r) / 0.1f) * Mathf.Clamp01((s.r - AvatarFrames.Inner + 0.07f) / 0.05f);
            float o = c.a + k * (1f - c.a);
            if (o <= 0f) return;
            Color rgb = (c * c.a + glow * (k * (1f - c.a))) / o;
            c = new Color(rgb.r, rgb.g, rgb.b, o);
        }

        // the frames

        private static void Plain(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, a, -1f, 1f, 0.85f);
            float cut = Mathf.Abs(s.v + 0.5f); // an engraved line, with a bright lip
            Put(ref c, new Color(b.r * 0.6f, b.g * 0.6f, b.b * 0.6f, 0.75f), (cut - 0.09f) * W);
            Put(ref c, new Color(1f, 1f, 1f, 0.35f), (Mathf.Abs(s.v + 0.31f) - 0.05f) * W);
        }

        private static void Pair(ref Color c, Spot s, Color a, Color b)
        {
            Put(ref c, Dim(b, 0.28f), Band(s, -0.95f, 0.95f));
            Tube(ref c, s, a, 0.3f, 1.05f, 0.9f);
            Tube(ref c, s, b, -1f, -0.45f, 0.9f);
            Ball(ref c, s, Pale(a, 0.15f), Place(s, 48, 0f, out _) - new Vector2(0f, -0.08f * W), W * 0.3f);
        }

        private static void Beads(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, b, -0.2f, 0.2f);
            Ball(ref c, s, b, Place(s, 18, 0.5f, out _), W * 0.55f);
            Ball(ref c, s, a, Place(s, 18, 0f, out _), W * 1.12f);
        }

        private static void Links(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, Dim(b, 0.8f), -0.35f, 0.35f);
            Vector2 q = Place(s, 14, 0f, out _);
            float half = Mathf.PI * Mid / 14f * 0.74f, d = EmojiArt.Box(q, new Vector2(half, W), W * 0.45f);
            Put(ref c, new Color(0f, 0f, 0f, 0.4f), d - 1.5f * Px);
            Put(ref c, Lit(s, a, Mathf.Pow(Mathf.Clamp(q.x / half, -1f, 1f), 5f) * 0.7f, Mathf.Clamp(q.y / W, -1f, 1f) * 0.8f, 0.9f), d);
            Put(ref c, new Color(b.r * 0.6f, b.g * 0.6f, b.b * 0.6f, 0.6f), Mathf.Abs(d + W * 0.38f) - 0.6f * Px);
        }

        // Coloured glass: deep at the edges and bright along the middle.
        private static void Glass(ref Color c, Spot s, Color col)
        {
            Tube(ref c, s, col, -1f, 1f, 1f);
            Shine(ref c, Pale(col, 0.55f), Mathf.Exp(-(s.v + 0.35f) * (s.v + 0.35f) * 16f) * 0.75f);
            Put(ref c, new Color(col.r * 0.45f, col.g * 0.45f, col.b * 0.45f, 0.7f), Mathf.Abs(Band(s, -0.93f, 0.93f)) - 0.7f * Px);
        }

        private static void Gems(ref Color c, Spot s, Color a, Color b)
        {
            Plain(ref c, s, a, Dim(a, 0.6f));
            Ball(ref c, s, Pale(a, 0.3f), Place(s, 24, 0f, out _), W * 0.32f);
            Vector2 q = Place(s, 8, 0f, out int id);
            Ball(ref c, s, a, q, W * 1.75f);
            Cut(ref c, s, id % 2 == 0 ? b : Mix(b, new Color(0.25f, 0.35f, 1f), 0.75f), q, W * 1.38f);
        }

        // Northern light under glass between two gold rims, with a star set at each corner and pearls between them.
        private static void Aurora(ref Color c, Spot s, Color a, Color b)
        {
            float wave = 0.5f + 0.5f * Mathf.Sin(s.turn * Mathf.PI * 6f + s.v * 1.2f);
            Color light = Mix(ThemeArt.C(0x54F0E0), ThemeArt.C(0xF26AC8), wave);
            Glass(ref c, s, Mix(light, b, 0.2f));
            Shine(ref c, Color.white, Mathf.Abs(s.v) < 0.7f ? Mathf.Pow(CodeCosmetics.Fbm(s.p * 9f + new Vector2(20f, 20f)), 3f) * 0.7f : 0f);
            Tube(ref c, s, a, -1.12f, -0.70f, 1f);
            Tube(ref c, s, a, 0.70f, 1.12f, 1f);
            Ball(ref c, s, Pale(a, 0.6f), Place(s, 24, 0.5f, out _), W * 0.26f);
            Vector2 q = Place(s, 8, 0f, out int id);
            float size = W * (id % 2 == 0 ? 2.1f : 1.3f), d = ThemeArt.SharpStar(q / size) * size;
            Put(ref c, new Color(0.30f, 0.10f, 0.32f, 0.85f), d - 1.6f * Px);
            Put(ref c, Mix(Color.white, a, Mathf.Clamp01(q.magnitude / size * 1.6f)), d);
        }

        // A cut gem: a flat top with eight sides, each catching the light its own way.
        private static void Cut(ref Color c, Spot s, Color col, Vector2 q, float size)
        {
            float d = q.magnitude - size;
            if (d > 2f * Px) return;
            Put(ref c, Dim(col, 0.2f), d - Px);
            float facet = Mathf.Round(Mathf.Atan2(q.x, q.y) / (Mathf.PI / 4f)) * (Mathf.PI / 4f);
            Vector2 way = s.along * Mathf.Sin(facet) + s.outward * Mathf.Cos(facet);
            float lit = way.x * Light.x + way.y * Light.y;
            Put(ref c, Mix(Dim(col, 0.45f), Pale(col, 0.45f), 0.5f + 0.6f * lit), d);
            float top = q.x * Mathf.Sin(facet) + q.y * Mathf.Cos(facet) - size * 0.52f;
            Put(ref c, Mix(col, Pale(col, 0.5f), 0.5f - lit * 0.8f), top);
            Put(ref c, new Color(1f, 1f, 1f, 0.6f), Mathf.Abs(top) - 0.35f * Px);
            Vector2 glint = s.along * q.x + s.outward * q.y - new Vector2(-0.3f, 0.36f) * size;
            Put(ref c, new Color(1f, 1f, 1f, 0.9f), glint.magnitude - size * 0.14f);
        }

        // Two branches curling up from a knot at the bottom until their tips nearly meet.
        private static void Leaves(ref Color c, Spot s, Color a, Color b)
        {
            float up = 1f - Mathf.Abs(s.turn - 0.5f) * 2f, side = s.turn < 0.5f ? 1f : -1f; // 1 at the bottom, 0 at the top
            up = 1f - up;                                                                  // 0 at the bottom, 1 at the top
            const int n = 11;
            const float reach = 0.95f, step = reach / n;
            if (up < reach) Tube(ref c, s, Mix(a, b, 0.35f), -0.2f, 0.2f);
            int near = Mathf.FloorToInt(up / step);
            float arc = Mathf.PI * Mid; // the length of half the ring
            for (int k = Mathf.Max(0, near - 2); k <= Mathf.Min(n - 1, near + 1); k++)
                for (int j = -1; j <= 1; j += 2)
                {
                    var q = new Vector2((up - (k + 0.1f) * step) * arc, (s.r - Mid) * j);      // x towards the tip of the branch
                    q = EmojiArt.Rotate(q, 36f);
                    float len = W * Mathf.Lerp(3.7f, 2.7f, k / (float)n), x = q.x / len;
                    if (x < 0f || x > 1f) continue;
                    float wide = len * 0.23f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(x), 0.8f)), 0.8f), d = Mathf.Abs(q.y) - wide;
                    Put(ref c, new Color(b.r * 0.2f, b.g * 0.2f, b.b * 0.2f, 0.85f), d - 1.2f * Px);
                    Color leaf = Mix(Dim(b, 0.75f), Pale(b, 0.35f), 0.35f + 0.35f * x + (q.y > 0f ? 0.25f : -0.2f));
                    Put(ref c, leaf, d);
                    Put(ref c, new Color(1f, 1f, 1f, 0.4f), Mathf.Max(Mathf.Abs(q.y) - 0.45f * Px, x * len - len * 0.85f));
                }
            for (int k = Mathf.Max(0, near - 1); k <= Mathf.Min(n - 2, near + 1); k++) // a berry where each pair of leaves joins
                if (k % 2 == 1) Ball(ref c, s, a, new Vector2((up - (k + 0.75f) * step) * arc * side, s.r - Mid - (k % 4 == 1 ? 1f : -1f) * W * 0.55f), W * 0.42f);
            var knot = new Vector2(s.p.x, s.p.y + Mid);
            for (int j = -1; j <= 1; j += 2)
            {
                var w = new Vector2(knot.x * j - W * 1.15f, knot.y);
                Ball(ref c, s, a, new Vector2(w.x * 0.8f, w.y * (1f + 0.7f * Mathf.Clamp01(0.5f - w.x / W))), W * 0.9f, 0.6f);
            }
            Ball(ref c, s, Pale(a, 0.2f), knot, W * 0.75f);
        }

        // Crystal splinters growing out of a dark band with a glowing crack through it.
        private static void Shards(ref Color c, Spot s, Color a, Color b)
        {
            for (int row = 0; row < 2; row++)
            {
                int n = row == 0 ? 34 : 21;
                Vector2 q = Place(s, n, row * 0.37f, out int id);
                float tall = W * (row == 0 ? 0.9f + 1.0f * Rnd(id, 1) : 1.2f + 1.7f * Rnd(id, 2)), wide = W * (row == 0 ? 0.42f : 0.62f), lean = (Rnd(id, 3) - 0.5f) * 0.7f;
                float y = (q.y - W * 0.6f) / tall, x = q.x - lean * (q.y - W * 0.6f);
                float d = Mathf.Abs(x) - wide * (1f - y);
                if (y < -0.1f) continue;
                Put(ref c, Dim(b, 0.22f), d - 1.1f * Px);
                Color face = x < 0f ? Mix(Dim(b, 0.55f), Pale(b, 0.65f), y) : Mix(Dim(b, 0.2f), Dim(b, 0.8f), y);
                Put(ref c, face, d);
            }
            Tube(ref c, s, Mix(a, b, 0.12f), -1f, 1f, 0.35f);
            float jag = 0f, seg = s.turn * 30f;
            int i = Mathf.FloorToInt(seg);
            jag = Mathf.Lerp(Rnd(i % 30, 5), Rnd((i + 1) % 30, 5), seg - i) * 1.5f - 0.75f;
            float off = Mathf.Abs(s.v - jag);
            Shine(ref c, b, Mathf.Exp(-off * 3.2f) * 0.85f);
            Put(ref c, Pale(b, 0.8f), (off - 0.13f) * W);
            float fork = Mathf.Abs((seg - i) - 0.5f - (s.v - jag) * 0.35f); // little cracks running off it
            if (i % 3 == 0) Shine(ref c, Pale(b, 0.4f), Mathf.Clamp01(1f - fork * 14f) * Mathf.Clamp01(1.1f - off) * 0.9f);
            Tube(ref c, s, Mix(a, b, 0.55f), -1f, -0.8f);
            Tube(ref c, s, Mix(a, b, 0.55f), 0.8f, 1f);
        }

        private static void Eyes(ref Color c, Spot s, Color a, Color b)
        {
            Vector2 q = Place(s, 8, 0f, out int id);
            float ew = W * 2.7f, k = Mathf.Clamp01(1f - q.x * q.x / (ew * ew));
            float lid = Mathf.Abs(q.y) - W * 1.35f * k;
            if (Mathf.Abs(q.x) < ew) // lashes of flame round each eye
            {
                float lash = Mathf.Repeat(q.x / ew * 4.5f, 1f) - 0.5f;
                Put(ref c, Dim(b, 0.45f), Mathf.Max(Mathf.Abs(lash) * 0.09f * (1f + (Mathf.Abs(q.y) - W * 1.35f * k) / W * 1.6f) - 0.022f, Mathf.Abs(q.y) - W * 1.35f * k - W * 0.8f * k));
            }
            Tube(ref c, s, Mix(a, b, 0.1f), -1f, 1f, 0.35f);
            float vein = CodeCosmetics.Noise(s.p * 16f + new Vector2(9f, 9f));
            Shine(ref c, b, Mathf.Clamp01(1f - Mathf.Abs(vein - 0.5f) * 16f) * 0.45f * Mathf.Clamp01(1.05f - Mathf.Abs(s.v)));
            if (Mathf.Abs(q.x) > ew) return;
            Put(ref c, Dim(a, 0.7f), lid - W * 0.28f);
            Put(ref c, Mix(new Color(0.98f, 0.93f, 0.86f), Dim(b, 0.6f), Mathf.Clamp01(q.x * q.x / (ew * ew) * 1.1f + Mathf.Max(0f, q.y / W) * 0.35f)), lid);
            var look = new Vector2(q.x - (Rnd(id, 4) - 0.5f) * W * 1.1f, q.y);
            float iris = look.magnitude;
            Put(ref c, Dim(b, 0.3f), Mathf.Max(iris - W * 0.98f, lid));
            float ray = 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(look.y, look.x) * 13f);
            Put(ref c, Mix(Pale(b, 0.45f), Dim(b, 0.75f), iris / W + ray * 0.25f - 0.2f), Mathf.Max(iris - W * 0.84f, lid));
            Put(ref c, Ink, Mathf.Max(new Vector2(look.x * 2.6f, look.y).magnitude - W * 0.72f, lid));
            Put(ref c, Color.white, (s.along * look.x + s.outward * look.y - new Vector2(-0.32f, 0.36f) * W).magnitude - W * 0.2f);
        }

        // Warning tape between steel rims, bolted down. Poison green drips.
        private static void Tape(ref Color c, Spot s, Color a, Color b)
        {
            bool toxic = a.g > a.r * 1.2f;
            Vector2 q;
            if (toxic)
            {
                q = Place(s, 26, 0.3f, out int id);
                float len = W * (0.9f + 2f * Rnd(id, 6)), thick = W * (0.32f + 0.14f * Rnd(id, 7));
                float d = Mathf.Max(EmojiArt.Segment(q, Vector2.zero, new Vector2(0f, len + W * 0.6f)) - thick * (q.y > len + W * 0.25f ? 1.2f : 0.85f), W * 0.5f - q.y);
                Put(ref c, Dim(a, 0.25f), d - Px);
                Put(ref c, Lit(s, a, Mathf.Clamp(q.x / thick, -1f, 1f) * 0.8f, 0.2f, 0.9f), d);
            }
            float stripe = Mathf.Repeat(s.turn * 22f - s.v * 0.28f, 1f), edge = (0.25f - Mathf.Abs(stripe - 0.5f)) * (Mathf.PI * 2f * Mid / 22f);
            Tube(ref c, s, a, -1f, 1f, 0.5f);
            if (edge > -Px && Mathf.Abs(s.v) < 1f)
            {
                Color dark = Lit(s, Pale(b, 0.05f), 0f, s.v * 0.85f, 0.6f);
                dark.a = Mathf.Clamp01(edge / Px + 0.5f);
                Put(ref c, dark, -1f);
            }
            float scuff = CodeCosmetics.Noise(s.p * 34f);
            if (scuff > 0.72f && Mathf.Abs(s.v) < 0.7f) Put(ref c, new Color(0.75f, 0.76f, 0.78f, (scuff - 0.72f) * 2f), -1f);
            var steel = toxic ? new Color(0.36f, 0.42f, 0.38f) : new Color(0.62f, 0.64f, 0.7f);
            Rims(ref c, s, steel, 0.3f);
            q = Place(s, 8, 0f, out _);
            Ball(ref c, s, steel, q, W * 0.62f);
            Put(ref c, Dim(steel, 0.35f), EmojiArt.Box(EmojiArt.Rotate(q, 35f), new Vector2(W * 0.38f, W * 0.07f), 0.001f));
        }

        // Live electricity: bolts running round a steel band and jumping off it.
        private static void Lightning(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, Mix(a, b, 0.14f), -1f, 1f, 0.5f);
            Rims(ref c, s, Mix(a, b, 0.4f), 0.24f);
            for (int k = 0; k < 3; k++)
            {
                int n = 26 + k * 7;
                float seg = s.turn * n, frac = seg - Mathf.Floor(seg);
                int i = Mathf.FloorToInt(seg);
                float swing = k == 0 ? 1.1f : 2.3f, p0 = (Rnd(i, 20 + k) - 0.5f) * 2f * swing, p1 = (Rnd((i + 1) % n, 20 + k) - 0.5f) * 2f * swing;
                float live = k == 0 ? 1f : Mathf.Clamp01(Mathf.Sin(s.turn * Mathf.PI * 2f * 3f + k * 2.4f) * 2.5f + 0.4f); // the two outer bolts come and go
                float slope = (p1 - p0) * W / (Mathf.PI * 2f * Mid / n), d = Mathf.Abs(s.v - Mathf.Lerp(p0, p1, frac)) * W / Mathf.Sqrt(1f + slope * slope);
                Shine(ref c, b, Mathf.Exp(-d / W * 2.6f) * 0.75f * live);
                Put(ref c, new Color(1f, 1f, 1f, live), d - (k == 0 ? 0.13f : 0.085f) * W);
            }
        }

        private static float Swell(float x, float high)
        {
            float a = x * Mathf.PI * 2f, lean = Mathf.Sin(a + 0.75f * Mathf.Sin(a + 0.6f)) * 0.5f + 0.5f;
            return 0.85f + high * lean * lean;
        }

        // Rolling water with foam on the crests, curling over the outside, and pearls riding it.
        private static void Sea(ref Color c, Spot s, Color a, Color b)
        {
            const int n = 11;
            float x = Mathf.Repeat(s.turn * n, 1f), back = Mathf.Repeat(x + 0.5f, 1f);
            float crest = Swell(x, 1.25f), far = Swell(back, 0.8f) + 0.15f; // two rows of waves, leaning the way they run
            Color deep = Mix(a, new Color(0.02f, 0.08f, 0.2f), 0.45f), foam = Pale(b, 0.35f);
            Put(ref c, Mix(deep, a, 0.6f), Band(s, -1f, far));
            Put(ref c, Mix(foam, a, 0.35f), Mathf.Abs(s.v - far) * W - 0.8f * Px);
            float d = Band(s, -1f, crest), down = crest - s.v;
            Color water = Mix(Pale(a, 0.42f), deep, Mathf.Clamp01(down * 0.42f));
            float line = Mathf.Sin((down * 2.2f + x * 1.5f) * Mathf.PI * 2f);
            water = Mix(water, Pale(a, 0.6f), Mathf.Clamp01(line - 0.72f) * 1.4f);
            Put(ref c, Dim(deep, 0.6f), d - 1.2f * Px);
            Put(ref c, water, d);
            Put(ref c, foam, Mathf.Max(Mathf.Abs(d) - (0.08f + 0.13f * Mathf.Clamp01(crest - 0.9f)) * W, -s.v * W));
            Tube(ref c, s, b, -1.05f, -0.72f, 0.9f);
            Vector2 q = Place(s, 7, 0.1f, out _);
            Ball(ref c, s, new Color(0.97f, 0.95f, 0.93f), q + new Vector2(0f, 0.05f * W), W * 0.68f);
        }

        private static void Hearts(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, b, -0.55f, 0.35f);
            Ball(ref c, s, Pale(b, 0.35f), Place(s, 27, 0f, out _) + new Vector2(0f, 0.1f * W), W * 0.3f);
            Vector2 q = Place(s, 9, 0f, out _);
            float size = W * 2.7f;
            Vector2 h = q / size + new Vector2(0f, 0.5f);
            float d = EmojiArt.Heart(h) * size;
            if (d > 3f * Px) return;
            Put(ref c, Dim(a, 0.25f), d - 1.3f * Px);
            float puff = Mathf.Clamp01(1f + d / (size * 0.24f)); // rounded at the edges, flat in the middle
            Vector2 way = q.sqrMagnitude > 0f ? q.normalized * puff * puff * 0.9f : Vector2.zero;
            Put(ref c, Lit(s, a, way.x, way.y, 0.8f), d);
            Vector2 glint = s.along * q.x + s.outward * (q.y - W * 0.1f) - new Vector2(-0.24f, 0.26f) * size * 0.75f;
            Put(ref c, new Color(1f, 1f, 1f, 0.85f), EmojiArt.Rotate(glint, 40f).magnitude - W * 0.24f);
        }

        // A star with every arm folded down the middle.
        private static void Star(ref Color c, Spot s, Color col, Vector2 q, float size)
        {
            float d = EmojiArt.Polygon(q / size, EmojiArt.Star) * size;
            if (d > 3f * Px) return;
            Put(ref c, Dim(col, 0.22f), d - 1.3f * Px);
            float ten = Mathf.Repeat(Mathf.Atan2(q.x, q.y) / (Mathf.PI * 2f) * 10f, 2f);
            Put(ref c, ten < 1f ? Mix(col, Dim(col, 0.62f), 0.85f) : Pale(col, 0.4f), d);
        }

        private static void Stars(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, b, -0.55f, 0.35f);
            Star(ref c, s, Pale(a, 0.2f), Place(s, 10, 0.5f, out _) + new Vector2(0f, 0.1f * W), W * 0.95f);
            Star(ref c, s, a, Place(s, 10, 0f, out _) - new Vector2(0f, 0.1f * W), W * 1.95f);
        }

        private static void Squares(ref Color c, Spot s, Color a, Color b)
        {
            float across = s.turn * 40f, up = (s.v + 1f) * 1.5f;
            int i = Mathf.FloorToInt(across), j = Mathf.Clamp(Mathf.FloorToInt(up), 0, 2);
            float fx = across - i - 0.5f, fy = up - j - 0.5f;
            Color tile = (i + j) % 2 == 0 ? a : b;
            Put(ref c, Lit(s, tile, Mathf.Pow(fx * 2f, 7f) * 0.55f, Mathf.Clamp(s.v * 0.55f + Mathf.Pow(Mathf.Clamp(fy * 2f, -1f, 1f), 7f) * 0.35f, -0.9f, 0.9f), 0.7f), Band(s, -1f, 1f));
            bool bright = Mathf.Min(a.maxColorComponent, b.maxColorComponent) > 0.9f && a.b > 0.7f && b.g > 0.9f;
            Rims(ref c, s, bright ? new Color(0.9f, 0.88f, 1f) : new Color(0.95f, 0.78f, 0.36f), 0.24f);
        }

        // Tongues of fire leaping off a ring of embers.
        private static void Fire(ref Color c, Spot s, Color a, Color b)
        {
            bool rock = a.maxColorComponent < 0.4f;
            float best = -9f;
            for (int row = 0; row < 3; row++)
            {
                int n = 15 + row * 6;
                for (int k = -1; k <= 1; k++)
                {
                    float seg = s.turn * n + row * 0.31f;
                    int id = Mathf.FloorToInt(seg) + k;
                    int key = (id % n + n) % n;
                    float tall = (row == 0 ? 2.2f : row == 1 ? 1.7f : 1.1f) * (0.55f + 0.75f * Rnd(key, 30 + row)), y = (s.v - 0.55f) / tall;
                    if (y > 1f) continue;
                    float x = (seg - id - 0.5f - Rnd(key, 40 + row) * 0.3f) * (Mathf.PI * 2f * Mid / n) / W;       // in ring half-widths
                    x += (Mathf.Sin(y * 3.4f + Rnd(key, 50) * 6f) * 0.35f + y * 0.55f) * Mathf.Clamp01(y);      // they bend as they rise
                    float wide = (row == 0 ? 0.95f : 0.75f) * Mathf.Pow(Mathf.Clamp01(1f - y), 0.75f);
                    best = Mathf.Max(best, (wide - Mathf.Abs(x)) * (0.45f + 0.55f * Mathf.Clamp01(1f - y)) + (1f - y) * 0.12f - 0.12f);
                }
            }
            if (s.v > 0f && best > -0.1f)
            {
                float heat = Mathf.Clamp01(best * 1.35f) * Mathf.Clamp01(1.25f - (s.v - 1f) * 0.24f);
                Color flame = heat < 0.4f ? Mix(new Color(0.78f, 0.1f, 0.03f), new Color(1f, 0.42f, 0.06f), heat / 0.4f) : Mix(new Color(1f, 0.42f, 0.06f), new Color(1f, 0.9f, 0.45f), (heat - 0.4f) / 0.6f);
                Put(ref c, flame, -best * W);
            }
            float lump = CodeCosmetics.Fbm(s.p * 13f + new Vector2(5f, 2f)), crack = Mathf.Abs(CodeCosmetics.Noise(s.p * 17f + new Vector2(31f, 8f)) - 0.5f);
            if (rock)
            {
                Tube(ref c, s, Mix(a, new Color(0.3f, 0.2f, 0.18f), lump), -1f, 0.95f, 0.3f);
                Shine(ref c, b, Mathf.Clamp01(1f - crack * 9f) * Mathf.Clamp01((1f - Mathf.Abs(s.v)) * 5f));
                Shine(ref c, new Color(1f, 0.9f, 0.5f), Mathf.Clamp01(1f - crack * 24f) * Mathf.Clamp01((1f - Mathf.Abs(s.v)) * 5f));
                return;
            }
            float swirl = 0.5f + 0.5f * Mathf.Sin(s.v * 3.4f + lump * 9f + s.turn * Mathf.PI * 2f * 6f);
            Color core = Mix(Mix(b, a, swirl), new Color(1f, 0.97f, 0.75f), Mathf.Clamp01(1f - Mathf.Abs(s.v + 0.25f) * 1.8f) * 0.8f);
            Put(ref c, core, Band(s, -1f, 0.95f));
            Put(ref c, new Color(0.7f, 0.12f, 0.02f, 0.8f), Mathf.Max(Band(s, -1f, 0.95f), (s.v + 0.9f) * W));
        }

        // Clear ice, frosted inside, with clusters of crystals growing out of it.
        private static void Ice(ref Color c, Spot s, Color a, Color b)
        {
            for (int row = 0; row < 3; row++)
            {
                int n = row == 0 ? 30 : row == 1 ? 24 : 12;
                Vector2 q = Place(s, n, row * 0.29f, out int id);
                float tall = W * (row == 2 ? 1.9f + 1.1f * Rnd(id, 60) : 0.8f + 1.2f * Rnd(id, 61 + row)), wide = W * (row == 2 ? 0.5f : 0.38f), lean = (Rnd(id, 64) - 0.5f) * 0.9f;
                float y = q.y - W * 0.6f, x = q.x - lean * y;
                if (y < 0f) continue;
                float d = Mathf.Abs(x) - wide * Mathf.Clamp01((tall - y) / (wide * 1.9f));                      // straight sides, then a point
                if (y > tall) continue;
                Put(ref c, Dim(b, 0.45f), d - 1.1f * Px);
                Put(ref c, x < -wide * 0.25f ? Pale(a, 0.75f) : x < wide * 0.35f ? Mix(b, a, 0.35f + 0.5f * y / tall) : Mix(Dim(b, 0.7f), b, y / tall), d);
            }
            float frost = CodeCosmetics.Fbm(s.p * 11f), vein = Mathf.Abs(CodeCosmetics.Noise(s.p * 15f + new Vector2(3f, 17f)) - 0.5f);
            Tube(ref c, s, Mix(b, a, 0.25f + 0.7f * frost), -1f, 1f, 1f);
            Shine(ref c, Color.white, Mathf.Clamp01(1f - vein * 20f) * 0.6f * Mathf.Clamp01((1f - Mathf.Abs(s.v)) * 4f));
            Shine(ref c, Color.white, Mathf.Exp(-(s.v + 0.45f) * (s.v + 0.45f) * 22f) * 0.55f);
            Put(ref c, new Color(1f, 1f, 1f, 0.8f), Mathf.Abs(Band(s, -0.95f, 0.95f)) - 0.55f * Px);
        }

        // A circuit board bent into a ring: glowing tracks hopping between lanes, chips and contacts.
        private static void Circuit(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, Mix(b, Ink, 0.45f), -1f, 1f, 0.25f);
            const int n = 28;
            float seg = s.turn * n, x = seg - Mathf.Floor(seg);
            int i = Mathf.FloorToInt(seg);
            float glow = 0f, solid = 9f;
            for (int k = 0; k < 2; k++)
            {
                float l0 = (Mathf.Floor(Rnd(i, 70 + k) * 3f) * 0.3f - 0.3f) * 0.8f + (k * 2 - 1) * 0.36f, l1 = (Mathf.Floor(Rnd((i + 1) % n, 70 + k) * 3f) * 0.3f - 0.3f) * 0.8f + (k * 2 - 1) * 0.36f;
                float d = Mathf.Abs(s.v - Mathf.Lerp(l0, l1, Mathf.Clamp01((x - 0.35f) / 0.3f)));
                glow = Mathf.Max(glow, Mathf.Exp(-d * 6f));
                solid = Mathf.Min(solid, d - 0.07f);
            }
            Shine(ref c, a, glow * 0.6f);
            Put(ref c, Pale(a, 0.45f), solid * W);
            Rims(ref c, s, Mix(a, b, 0.35f), 0.2f);
            Vector2 q = Place(s, 36, 0f, out _); // contacts round the outside
            Put(ref c, new Color(0.95f, 0.8f, 0.42f), EmojiArt.Box(q - new Vector2(0f, W * 1.3f), new Vector2(W * 0.17f, W * 0.34f), 0.001f));
            q = Place(s, 6, 0f, out _);
            float chip = EmojiArt.Box(q, new Vector2(W * 1.35f, W * 1.2f), W * 0.25f);
            Shine(ref c, a, Mathf.Exp(-Mathf.Max(0f, chip) / W * 3f) * 0.7f);
            Put(ref c, new Color(0.03f, 0.08f, 0.12f), chip);
            Put(ref c, a, Mathf.Abs(chip + 1.2f * Px) - 0.8f * Px);
            Put(ref c, Pale(a, 0.6f), EmojiArt.Box(EmojiArt.Rotate(q, 45f), Vector2.one * W * 0.42f, 0.002f));
        }

        // Woven carbon with polished steel edges and red bars set into it.
        private static void Weave(ref Color c, Spot s, Color a, Color b)
        {
            const int n = 92;
            float x = s.turn * n, y = (s.v + 1f) * 2.6f;
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float fx = x - i, fy = y - j;
            bool over = ((i + j) % 4 + 4) % 4 < 2;
            float lit = over ? Mathf.Sin(fx * Mathf.PI) : Mathf.Sin(fy * Mathf.PI) * 0.45f;
            float gloss = Mathf.Pow(0.5f + 0.5f * Mathf.Cos((s.turn - 0.88f) * Mathf.PI * 4f), 3f);
            Put(ref c, Dim(new Color(0.23f, 0.24f, 0.28f), 0.3f + 0.8f * lit + gloss * (0.5f + lit)), Band(s, -1f, 1f));
            Rims(ref c, s, b, 0.26f);
            Put(ref c, a, (Mathf.Abs(s.v - 0.6f) - 0.09f) * W);
            Vector2 q = Place(s, 6, 0f, out _);
            for (int k = -1; k <= 1; k++) // three slanted bars at each point
            {
                Vector2 w = q - new Vector2(k * W * 0.95f, 0f);
                w.x -= w.y * 0.55f;
                float d = EmojiArt.Box(w, new Vector2(W * 0.28f, W * 1.3f), W * 0.08f);
                Put(ref c, Dim(a, 0.2f), d - 1.2f * Px);
                Put(ref c, Lit(s, a, w.x / W * 1.6f, 0.25f, 0.8f), d);
            }
        }

        // Smoke pouring off a silver ring.
        private static void Smoke(ref Color c, Spot s, Color a, Color b)
        {
            Vector2 drift = new Vector2(CodeCosmetics.Noise(s.p * 4f), CodeCosmetics.Noise(s.p * 4f + new Vector2(9f, 4f))) * 1.6f;
            float n = CodeCosmetics.Fbm(s.p * 5.5f + drift), fine = CodeCosmetics.Fbm(s.p * 13f + new Vector2(7f, 3f));
            float thick = Mathf.Clamp01((n * 0.7f + fine * 0.5f - 0.36f) * 3f), fade = Mathf.Clamp01(1.25f - Mathf.Abs(s.v - 0.7f) * 0.36f);
            Color puff = Mix(Pale(a, 0.12f), b, Mathf.Clamp01(fine * 1.7f - 0.55f));
            puff.a = thick * fade;
            if (s.v > -1.3f) Put(ref c, puff, -1f);
            Tube(ref c, s, Dim(a, 0.8f), -1f, 0.2f, 0.4f);
            Tube(ref c, s, b, -1f, -0.62f, 1f);
            Tube(ref c, s, b, -0.05f, 0.25f, 1f);
            Vector2 q = Place(s, 4, 0.5f, out _); // a crescent at each corner
            float moon = Mathf.Max(q.magnitude - W * 1.45f, W * 1.2f - (q - new Vector2(W * 0.55f, W * 0.35f)).magnitude);
            Put(ref c, Dim(a, 0.4f), moon - 1.4f * Px);
            Put(ref c, Lit(s, Pale(b, 0.25f), q.x / W * 0.4f, q.y / W * 0.4f, 0.9f), moon);
        }

        // Blades of wind sweeping round, each one thin at the tail and broad at the head.
        private static void Wind(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, Dim(a, 0.32f), -1f, 0.1f, 0.5f);
            Tube(ref c, s, a, -1f, -0.68f, 0.9f);
            const int n = 7;
            for (int k = 0; k < 3; k++) // each blade is long enough to lie over the next two
            {
                float x = (Mathf.Repeat(s.turn * n, 1f) + k) / 2.6f;
                if (x > 1f) continue;
                float at = Mathf.Lerp(-0.75f, 2.1f, x * x), thick = 0.62f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(x, 0.62f)), 1.2f);
                float d = (Mathf.Abs(s.v - at) - thick) * W;
                Put(ref c, Dim(a, 0.22f), d - 1.2f * Px);
                Color blade = Mix(a, b, Mathf.Clamp01(0.25f + (s.v - at) / Mathf.Max(0.05f, thick) * 0.75f));
                Put(ref c, blade, d);
            }
        }

        // Two bent neon tubes held on by clips.
        private static void Neon(ref Color c, Spot s, Color a, Color b)
        {
            Put(ref c, Mix(Ink, Mix(a, b, 0.5f), 0.1f), Band(s, -1.1f, 1.1f));
            for (int k = 0; k < 2; k++)
            {
                Color col = k == 0 ? a : b;
                float gap = Place(s, 1, k * 0.5f, out _).magnitude; // each tube stops short, one at the top and one at the bottom
                float d = Mathf.Max(Mathf.Abs(s.v - (k == 0 ? 0.55f : -0.5f)) * W, W * 1.2f - gap);
                Shine(ref c, col, Mathf.Exp(-Mathf.Max(0f, d - 0.2f * W) / W * 2.4f) * 0.8f);
                Put(ref c, Pale(col, 0.25f), d - 0.27f * W);
                Put(ref c, Pale(col, 0.88f), d - 0.13f * W);
            }
            Vector2 q = Place(s, 10, 0.5f, out _);
            float clip = EmojiArt.Box(q, new Vector2(W * 0.16f, W * 1.2f), W * 0.1f);
            Put(ref c, Lit(s, new Color(0.45f, 0.45f, 0.55f), q.x / W * 4f, 0f, 0.6f), clip);
        }

        // Five-petalled flowers set round a lacquered ring.
        private static void Blossom(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, a, -1f, 0.85f, 1f);
            Tube(ref c, s, b, -1f, -0.68f, 0.9f);
            Tube(ref c, s, b, 0.62f, 0.9f, 0.9f);
            Flower(ref c, s, b, a, Place(s, 6, 0.5f, out _) - new Vector2(0f, W * 0.05f), W * 1.15f);
            Flower(ref c, s, b, a, Place(s, 6, 0f, out _) - new Vector2(0f, W * 0.1f), W * 2.15f);
        }

        private static void Flower(ref Color c, Spot s, Color petal, Color heart, Vector2 q, float size)
        {
            float len = q.magnitude;
            if (len > size * 1.2f) return;
            float a = Mathf.Atan2(q.x, q.y) / (Mathf.PI * 2f) * 5f, k = a - Mathf.Round(a);           // 0 along a petal, 0.5 between two
            float edge = size * (0.62f + 0.38f * Mathf.Sqrt(Mathf.Clamp01(1f - 4f * k * k)) - 0.13f * Mathf.Clamp01(1f - Mathf.Abs(k) * 13f)), d = len - edge;
            Put(ref c, Dim(heart, 0.3f), d - 1.4f * Px);
            Put(ref c, Mix(Mix(petal, heart, 0.45f), Pale(petal, 0.4f), len / size), d);
            Put(ref c, Mix(petal, heart, 0.65f), Mathf.Max(Mathf.Abs(Mathf.Abs(k) - 0.5f) * len * 1.25f - 0.45f * Px, d));
            Ball(ref c, s, Mix(heart, petal, 0.25f), q, size * 0.24f);
        }

        // Moons and stars over a dark band written with little signs.
        private static void Arcane(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, Dim(a, 0.62f), -1f, 1f, 0.5f);
            Vector2 q = Place(s, 24, 0f, out int id);
            int sign = (int)(Rnd(id, 80) * 4f);
            float u = q.x / W, w = q.y / W;
            float d = sign == 0 ? Mathf.Abs(new Vector2(u, w).magnitude - 0.34f) : sign == 1 ? Mathf.Min(Mathf.Abs(u) + Mathf.Max(0f, Mathf.Abs(w) - 0.42f), Mathf.Abs(Mathf.Abs(u) + Mathf.Abs(w) - 0.42f))
                : sign == 2 ? Mathf.Min(EmojiArt.Segment(new Vector2(Mathf.Abs(u), w), new Vector2(0f, 0.42f), new Vector2(0.34f, -0.36f)), Mathf.Abs(w + 0.36f) + Mathf.Max(0f, Mathf.Abs(u) - 0.34f))
                : EmojiArt.Segment(new Vector2(Mathf.Abs(u), Mathf.Abs(w)), Vector2.zero, new Vector2(0.3f, 0.4f));
            Shine(ref c, Pale(a, 0.35f), Mathf.Exp(-d * 5f) * 0.55f);
            Put(ref c, Pale(b, 0.35f), (d - 0.085f) * W);
            Rims(ref c, s, b, 0.26f);
            q = Place(s, 8, 0f, out id);
            if (id % 2 == 0) { Star(ref c, s, b, q - new Vector2(0f, W * 0.15f), W * 2.35f); return; }
            Ball(ref c, s, Dim(a, 0.7f), q, W * 1.55f, 0.6f);
            float moon = Mathf.Max(q.magnitude - W * 1.3f, W * 1.05f - (q - new Vector2(W * 0.5f, W * 0.3f)).magnitude);
            Put(ref c, Lit(s, b, q.x / W * 0.45f, q.y / W * 0.45f, 0.9f), moon);
        }

        // A twist of boiled sweet, with round sweets stuck on.
        private static void Candy(ref Color c, Spot s, Color a, Color b)
        {
            float stripe = Mathf.Repeat(s.turn * 26f - s.v * 0.45f, 1f), edge = (0.25f - Mathf.Abs(stripe - 0.5f)) * (Mathf.PI * 2f * Mid / 26f);
            Color col = Mix(a, b, Mathf.Clamp01(edge / Px + 0.5f));
            Tube(ref c, s, col, -1f, 1f, 1f);
            Shine(ref c, Color.white, Mathf.Exp(-(s.v + 0.4f) * (s.v + 0.4f) * 30f) * 0.7f);
            Vector2 q = Place(s, 8, 0f, out int id);
            float size = W * 1.7f, len = q.magnitude;
            Color sweet = id % 4 == 0 ? a : id % 4 == 1 ? new Color(0.25f, 0.8f, 0.95f) : id % 4 == 2 ? new Color(1f, 0.78f, 0.2f) : new Color(0.55f, 0.85f, 0.35f);
            float swirl = Mathf.Repeat(Mathf.Atan2(q.x, q.y) / (Mathf.PI * 2f) * 6f + len / size * 1.1f, 1f);
            if (len < size + 3f * Px) Ball(ref c, s, swirl < 0.5f ? sweet : b, q, size, 1f);
        }

        // A jewelled collar: gold rims, painted bars and a fringe of drops.
        private static void Collar(ref Color c, Spot s, Color a, Color b)
        {
            var teal = new Color(0.1f, 0.68f, 0.62f);
            var red = new Color(0.8f, 0.2f, 0.14f);
            Vector2 q = Place(s, 32, 0f, out int id);
            float drop = Mathf.Max(EmojiArt.Segment(q, new Vector2(0f, W * 0.8f), new Vector2(0f, W * 1.75f)) - W * (0.3f + 0.2f * Mathf.Clamp01(q.y / W - 0.8f)), W * 0.6f - q.y);
            Color gem = id % 4 == 0 ? red : id % 2 == 0 ? a : teal;
            Put(ref c, Dim(b, 0.75f), drop - 1.6f * Px);
            Put(ref c, Lit(s, gem, q.x / W * 1.7f, (q.y / W - 1.5f) * 0.7f, 0.9f), drop);
            Put(ref c, b, Band(s, -1f, 1f));
            float seg = s.turn * 48f, x = seg - Mathf.Floor(seg);
            int bar = Mathf.FloorToInt(seg) % 4;
            float d = Mathf.Max(Mathf.Abs(x - 0.5f) - 0.4f, 0f) * (Mathf.PI * 2f * Mid / 48f) - 0.1f * Px;
            Put(ref c, Lit(s, bar == 0 ? a : bar == 1 ? teal : bar == 2 ? a : red, (x - 0.5f) * 1.2f, s.v * 0.6f, 0.8f), Mathf.Max(d, Band(s, -0.6f, 0.45f)));
            Tube(ref c, s, b, -1f, -0.62f, 1f);
            Tube(ref c, s, b, 0.5f, 0.92f, 1f);
            q = Place(s, 1, 0f, out _); // a sun disc at the top
            float wing = Mathf.Max(EmojiArt.Segment(new Vector2(Mathf.Abs(q.x), q.y), Vector2.zero, new Vector2(W * 4.6f, -W * 0.5f)) - W * 0.95f * Mathf.Clamp01(1.15f - Mathf.Abs(q.x) / (W * 5.2f)), -1f);
            Put(ref c, Dim(b, 0.25f), wing - 1.5f * Px);
            float feather = Mathf.Repeat(Mathf.Abs(q.x) / W * 1.6f + q.y / W * 0.5f, 1f);
            Put(ref c, feather < 0.18f ? Dim(b, 0.4f) : q.y > W * 0.12f ? Pale(b, 0.2f) : a, wing);
            Ball(ref c, s, b, q, W * 1.65f);
            Ball(ref c, s, red, q, W * 1.25f);
        }

        // A brass cog with little cogs riding on it.
        private static void Cog(ref Color c, Spot s, Color a, Color b)
        {
            Teeth(ref c, s, a, b, new Vector2(Mathf.Repeat(s.turn * 24f, 1f) - 0.5f, 0f), (s.v - 1.55f) * W, 0.75f * W);
            float brush = CodeCosmetics.Noise(new Vector2(s.r * 90f, 3f));
            Tube(ref c, s, Mix(a, b, 0.35f + 0.3f * brush), -1f, 1f, 0.7f);
            Tube(ref c, s, b, -1f, -0.68f, 1f);
            Tube(ref c, s, b, 0.7f, 1f, 1f);
            Ball(ref c, s, b, Place(s, 20, 0.5f, out _), W * 0.27f);
            Vector2 q = Place(s, 5, 0f, out int id);
            float size = W * 1.75f, len = q.magnitude;
            if (len > size * 1.5f) return;
            float turn = Mathf.Repeat(Mathf.Atan2(q.x, q.y) / (Mathf.PI * 2f) * 9f, 1f) - 0.5f;
            Color metal = id % 2 == 0 ? b : new Color(0.72f, 0.74f, 0.78f);
            float d = len - size * Mathf.Lerp(0.86f, 1.12f, Mathf.Clamp01((0.29f - Mathf.Abs(turn)) * 9f));
            Put(ref c, new Color(0.1f, 0.05f, 0.02f, 0.9f), d - 1.6f * Px);
            Put(ref c, Lit(s, metal, q.x / size * 0.55f, q.y / size * 0.55f, 0.9f), d);
            Put(ref c, Dim(a, 0.4f), len - size * 0.62f);
            float arm = Mathf.Min(Mathf.Abs(q.x), Mathf.Abs(q.y)) - size * 0.1f;
            Put(ref c, Dim(metal, 0.85f), Mathf.Max(arm, len - size * 0.64f));
            Ball(ref c, s, metal, q, size * 0.27f);
        }

        private static void Teeth(ref Color c, Spot s, Color a, Color b, Vector2 at, float past, float rise)
        {
            float slope = Mathf.Clamp01((0.31f - Mathf.Abs(at.x)) * 9f), d = Mathf.Max(past - Mathf.Lerp(-rise, 0f, slope), (0.6f - s.v) * W);
            Put(ref c, Dim(a, 0.25f), d - 1.2f * Px);
            Put(ref c, Lit(s, Mix(a, b, 0.55f), Mathf.Pow(at.x / 0.31f, 5f) * 0.7f, 0.25f, 0.7f), d);
        }

        // Two tentacles wound round each other, with pale suckers down one side.
        private static void Coils(ref Color c, Spot s, Color a, Color b)
        {
            const int n = 7, cups = 56;
            float turn = s.turn * Mathf.PI * 2f * n;
            bool swap = Mathf.Cos(turn) < 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                int k = (pass == 0) == swap ? 0 : 1;
                float side = k == 0 ? 1f : -1f, at = 0.3f + side * 0.95f * Mathf.Sin(turn), steep = 0.95f * Mathf.Cos(turn) * n * W / Mid, slim = Mathf.Sqrt(1f + steep * steep);
                float y = (s.v - at) / (0.78f * slim), d = (Mathf.Abs(y) - 1f) * 0.78f * W;
                Color skin = k == 0 ? a : Mix(a, new Color(0.45f, 0.1f, 0.42f), 0.5f);
                if (d > 2f * Px) continue;
                Put(ref c, new Color(0.08f, 0.02f, 0.06f, 0.9f), d - 1.6f * Px);
                float spot = Mathf.Clamp01((CodeCosmetics.Noise(s.p * 26f + new Vector2(k * 9f, 4f)) - 0.6f) * 6f);
                Put(ref c, Lit(s, Mix(skin, Dim(skin, 0.55f), spot * 0.8f), 0f, Mathf.Clamp(y, -1f, 1f) * 0.9f, 0.9f), d);
                Vector2 q = Place(s, cups, k * 0.5f, out int id);
                float own = 0.3f + side * 0.95f * Mathf.Sin(((id - k * 0.5f) / cups) * Mathf.PI * 2f * n);
                q.y -= (own + 0.36f) * W;
                float cup = Mathf.Max(q.magnitude - W * 0.27f, d);
                Put(ref c, Dim(skin, 0.45f), cup - 0.8f * Px);
                Put(ref c, b, cup);
                Put(ref c, Dim(skin, 0.7f), Mathf.Max(q.magnitude - W * 0.11f, d));
            }
        }

        // Three rows of overlapping scales, with spines down the back.
        private static void Scales(ref Color c, Spot s, Color a, Color b)
        {
            for (int row = 0; row < 2; row++)
            {
                Vector2 q = Place(s, 26, row * 0.5f, out _);
                float tall = W * (row == 0 ? 1.1f : 1.9f), y = (q.y - W * 0.6f) / tall;
                if (y < 0f || y > 1.1f) continue;
                float x = q.x - W * 0.75f * y * y, d = Mathf.Abs(x) - W * 0.5f * (1f - y);
                Put(ref c, Dim(a, 0.18f), d - 1.2f * Px);
                Put(ref c, x < 0f ? Mix(Dim(a, 0.7f), Pale(b, 0.35f), y) : Mix(Dim(a, 0.4f), a, y), d);
            }
            float edge = ThemeArt.ScaleTile(new Vector2(s.turn * 44f, s.v * 1.5f + 3f), out float id2);
            Color scale = Mix(Dim(a, 0.8f), b, 0.12f + 0.55f * (1f - edge) + 0.25f * id2);
            scale = Mix(scale, Dim(a, 0.2f), Mathf.Clamp01((edge - 0.74f) * 5f));
            Put(ref c, Lit(s, scale, 0f, s.v * 0.8f, 0.6f), Band(s, -1f, 1f));
            Put(ref c, Dim(a, 0.2f), Mathf.Abs(Band(s, -1f, 1f)) - 0.6f * Px);
            Tube(ref c, s, new Color(0.96f, 0.76f, 0.32f), -1.05f, -0.72f, 1f);
            Vector2 g = Place(s, 4, 0f, out _);
            Ball(ref c, s, new Color(0.96f, 0.76f, 0.32f), g, W * 1.35f);
            Cut(ref c, s, new Color(0.9f, 0.16f, 0.12f), g, W * 1.02f);
        }

        // Burning gas streaming round: white-hot on the inside, violet and torn to wisps on the outside.
        private static void Gas(ref Color c, Spot s)
        {
            float a = (s.turn + s.v * 0.035f) * Mathf.PI * 2f; // the streaks wind outwards
            var way = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
            float n = CodeCosmetics.Fbm(way * 4.5f + new Vector2(s.v * 1.6f, -s.v * 1.9f) + new Vector2(20f, 20f)), fine = CodeCosmetics.Noise(way * 7f + new Vector2(-s.v * 5.5f, s.v * 6f) + new Vector2(50f, 50f));
            float bright = 0.78f + 0.3f * Mathf.Cos((s.turn - 0.8f) * Mathf.PI * 2f); // brighter on the side coming towards you
            float heat = (1.08f - (s.v + 1f) * 0.27f) * bright + (n - 0.5f) * 0.9f + (fine - 0.5f) * 0.45f;
            float hold = s.v < -0.8f ? Mathf.Clamp01((s.v + 1.15f) * 4f) : Mathf.Clamp01(heat * 2.6f - Mathf.Max(0f, s.v - 0.8f) * 0.25f);
            Color col = heat > 0.85f ? Mix(new Color(1f, 0.78f, 0.36f), new Color(1f, 0.98f, 0.9f), (heat - 0.85f) * 4f) : heat > 0.55f ? Mix(new Color(0.98f, 0.38f, 0.16f), new Color(1f, 0.78f, 0.36f), (heat - 0.55f) / 0.3f)
                : heat > 0.28f ? Mix(new Color(0.55f, 0.12f, 0.62f), new Color(0.98f, 0.38f, 0.16f), (heat - 0.28f) / 0.27f) : Mix(new Color(0.2f, 0.06f, 0.42f), new Color(0.55f, 0.12f, 0.62f), heat / 0.28f);
            col.a = hold;
            Put(ref c, col, -1f);
            Put(ref c, new Color(1f, 0.97f, 0.88f), (Mathf.Abs(s.v + 0.88f) - 0.1f) * W); // the last ring of light
        }

        // Folded paper points, one ring over another.
        private static void Paper(ref Color c, Spot s, Color a, Color b)
        {
            for (int row = 0; row < 3; row++)
            {
                int n = 20;
                float seg = s.turn * n + (row == 1 ? 0.5f : 0f), x = (seg - Mathf.Floor(seg)) * 2f - 1f;
                float from = row == 2 ? -1f : -0.4f, to = row == 0 ? 2.7f : row == 1 ? 1.75f : 0.75f, y = (s.v - from) / (to - from);
                if (y < 0f || y > 1.1f) continue;
                float d = (Mathf.Abs(x) - (1f - y) * 1.05f) * Mathf.PI * Mid / n * 0.75f;
                Color sheet = row == 0 ? a : row == 1 ? b : Pale(a, 0.72f);
                Put(ref c, new Color(0.25f, 0.06f, 0.04f, 0.5f), d - 1.7f * Px);
                Put(ref c, x < 0f ? Pale(sheet, 0.28f) : Dim(sheet, 0.8f), d);
                Put(ref c, new Color(1f, 1f, 1f, 0.5f), Mathf.Max(d, Mathf.Abs(x) * Mathf.PI * Mid / n - 0.4f * Px));
            }
            Tube(ref c, s, Mix(a, b, 0.6f), -1.05f, -0.72f, 0.5f);
        }

        // A ghostly railway: glowing rails over old sleepers, with a lantern now and then.
        private static void Rails(ref Color c, Spot s, Color a, Color b)
        {
            float stone = CodeCosmetics.Noise(s.p * 55f);
            Put(ref c, Dim(new Color(0.2f, 0.22f, 0.26f), 0.45f + 0.9f * stone), Band(s, -1f, 1f));
            Vector2 q = Place(s, 34, 0f, out int id);
            float d = EmojiArt.Box(EmojiArt.Rotate(q, (Rnd(id, 90) - 0.5f) * 9f), new Vector2(W * 0.36f, W * (1.35f + 0.25f * Rnd(id, 91))), W * 0.1f);
            Put(ref c, Dim(a, 0.18f), d - 1.2f * Px);
            Put(ref c, Lit(s, Dim(a, 0.65f + 0.4f * CodeCosmetics.Noise(new Vector2(q.x * 260f, id * 7f + q.y * 20f))), q.x / W * 1.6f, 0.1f, 0.3f), d);
            for (int k = -1; k <= 1; k += 2)
            {
                float rail = Mathf.Abs(s.v - k * 0.62f);
                Shine(ref c, b, Mathf.Exp(-rail * 4.5f) * 0.75f);
                Put(ref c, Dim(b, 0.3f), (rail - 0.24f) * W);
                Put(ref c, Pale(b, 0.55f), (rail - 0.13f) * W);
            }
            q = Place(s, 5, 0f, out _);
            float lamp = q.magnitude / W;
            Shine(ref c, b, Mathf.Exp(-Mathf.Max(0f, lamp - 1f) * 1.3f) * 0.8f);
            Ball(ref c, s, new Color(0.32f, 0.34f, 0.4f), q, W * 1.35f);
            Ball(ref c, s, Pale(b, 0.35f), q, W * 0.98f);
            Put(ref c, Pale(b, 0.85f), (lamp - 0.45f) * W);
        }
    }
}
