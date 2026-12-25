using UnityEngine;

namespace Palace
{
    // Whole pictures for the older card backs and banners, in place of small repeating patterns. Everything that moves loops exactly.
    public static partial class CodeCosmetics
    {
        private static Vector2 P(float x, float y) => new Vector2(x, y);
        private static float Wrap(float x) => x - Mathf.Round(x); // -0.5 to 0.5
        private static float Mix(float a, float b, float k) => Mathf.Lerp(a, b, k);

        // Noise that streams upwards and still loops: two copies, one fading into the other.
        private static float Rising(Vector2 q, float rise) => Mix(Fbm(q - P(0f, Now * rise)), Fbm(q - P(0f, (Now - 1f) * rise)), Now);

        // Specks drifting up (or down) in columns: 0 to 1 how bright, at this point.
        private static float Drifting(Vector2 l, float columns, float size, float cell, int seed, float way, float amount)
        {
            float x = l.x * columns;
            int column = Mathf.FloorToInt(x);
            float h = Hash(column, seed);
            if (h > amount) return 0f;
            float y = l.y * columns * 0.45f - way * Now + Hash(column, seed + 9) * 5f;
            float sway = 0.22f * Mathf.Sin((Frac(y) + h) * Mathf.PI * 2f);
            var d = new Vector2((Frac(x) - 0.5f - sway) / columns, (Frac(y) - 0.5f) / (columns * 0.45f));
            float r = size * (0.5f + Hash(column, seed + 3));
            return Mathf.Clamp01(Cover((d.magnitude - r) * cell) + 0.5f * Mathf.Exp(-d.magnitude / r * 1.3f));
        }

        // Golden Shimmer: an engraved gold seal with light sliding round it.
        private static Color GoldSeal(ArtStyle s, Vector2 l, float cell)
        {
            float w = Now * Mathf.PI * 2f;
            bool banner = cell < 60f;
            Vector2 m = BothEnds(l, cell, 2.6f);
            float r = m.magnitude, a = Mathf.Atan2(m.y, m.x);
            Color dark = Color.Lerp(s.a, s.b, 0.5f + 0.5f * Mathf.Sin(l.y * 2f)), light = Color.Lerp(s.c, Color.white, 0.45f);
            float shine = 0.28f + 0.72f * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(a * 2f - w + r * 1.5f), 3f); // two bright arcs going round
            Color gold = Color.Lerp(s.c * 0.62f, light, shine);
            Color col = dark;
            float weave = Mathf.Abs(Mathf.Sin(l.x * 17f + 1.6f * Mathf.Sin(l.y * 9f)) * Mathf.Sin(l.y * 17f + 1.6f * Mathf.Sin(l.x * 9f))); // the woven ground
            col = Color.Lerp(col, s.c * 0.55f, Smooth(0.1f, 0f, weave) * 0.55f);
            float far = banner ? 0.86f : 0.78f;
            col = Color.Lerp(col, s.a * 0.55f, Cover((r - far - 0.06f) * cell));
            for (int k = 0; k < 4; k++) // crossing petals of fine lines, like the engraving on a banknote
            {
                float rose = far * (0.62f + 0.09f * k) + far * 0.14f * Mathf.Sin(a * 12f + k * Mathf.PI * 0.5f), rose2 = far * (0.62f + 0.09f * k) - far * 0.14f * Mathf.Sin(a * 12f + k * Mathf.PI * 0.5f);
                col = Color.Lerp(col, gold, Mathf.Max(Cover((Mathf.Abs(r - rose) - 0.004f) * cell), Cover((Mathf.Abs(r - rose2) - 0.004f) * cell)) * 0.85f);
            }
            float scallop = r - far - 0.035f * Mathf.Abs(Mathf.Sin(a * 18f));
            col = Color.Lerp(col, gold, Cover((Mathf.Abs(scallop) - 0.016f) * cell));
            col = Color.Lerp(col, s.a * 0.6f, Cover((r - far * 0.45f) * cell));
            col = Color.Lerp(col, gold, Cover((Mathf.Abs(r - far * 0.45f) - 0.018f) * cell));
            float spade = SpadeShape(m / (far * 0.33f)) * far * 0.33f;
            Color face = Color.Lerp(s.c * 0.75f, light, Mathf.Clamp01(0.45f + m.y / far * 1.4f + 0.4f * Mathf.Sin(w + m.x * 5f)));
            col = Color.Lerp(col, face, Cover(spade * cell));
            if (!banner) // little fans in the corners
            {
                Vector2 q = P(0.9f - Mathf.Abs(l.x), 1.29f - Mathf.Abs(l.y));
                float cr = q.magnitude, ca = Mathf.Atan2(q.y, q.x);
                col = Color.Lerp(col, gold, Cover((cr - 0.44f) * cell) * Mathf.Clamp01(Mathf.Sin(ca * 24f) * 3f) * 0.8f);
                col = Color.Lerp(col, gold, Cover((Mathf.Abs(cr - 0.46f) - 0.014f) * cell));
            }
            return col;
        }

        // Below 0 inside a spade that fits in a circle of 1.
        private static float SpadeShape(Vector2 p)
        {
            float body = WholeHeart(P(p.x, 0.12f - p.y) / 0.82f) * 0.82f;
            float stem = Mathf.Max(Mathf.Abs(p.x) - 0.07f - 0.22f * Mathf.Pow(Mathf.Clamp01((-p.y - 0.35f) / 0.55f), 2f), Mathf.Max(p.y + 0.1f, -p.y - 0.9f));
            return Mathf.Min(body, stem);
        }

        // Paints one shiny heart; q is -1 to 1 across it.
        private static Color ShinyHeart(Color col, Vector2 q, float px, Color deep, Color bright, float alpha)
        {
            float d = WholeHeart(q);
            if (d > 0.6f) return col;
            col += bright * (0.16f * alpha * Mathf.Exp(-Mathf.Max(0f, d) * 6f));
            Color skin = Color.Lerp(deep, bright, Mathf.Clamp01(0.55f + 0.5f * q.y - 0.25f * q.x));
            skin = Color.Lerp(skin, deep * 0.7f, Mathf.Clamp01(1f + d * 5f) * 0.55f); // rounder at the edge
            skin = Color.Lerp(skin, Color.white, 0.85f * Mathf.Exp(-Mathf.Pow(P((q.x + 0.38f) * 1.1f + (q.y - 0.4f) * 0.7f, (q.y - 0.4f) * 1.4f - (q.x + 0.38f) * 0.6f).magnitude * 4.6f, 2f)));
            return Color.Lerp(col, skin, Cover(d / px) * alpha);
        }

        // Floating Hearts: glossy hearts rising like balloons, the far ones small and hazy.
        private static Color HeartsRise(ArtStyle s, Vector2 l, float cell)
        {
            Color col = Color.Lerp(s.b * 0.85f, s.a, Mathf.Clamp01(0.95f - (l - P(0f, 0.35f)).magnitude * (cell < 60f ? 0.22f : 0.55f)));
            col = Color.Lerp(col, Color.white, 0.25f * Smooth(0.5f, 0.8f, Fbm(l * 1.1f + LoopCircle(0.12f))));
            for (int k = 0; k < 3; k++)
            {
                float across = k == 0 ? 3.4f : k == 1 ? 2.1f : 1.25f, high = across * 0.62f;
                float x = l.x * across + 0.5f + k * 0.37f;
                int column = Mathf.FloorToInt(x);
                float y = l.y * high - Now + Hash(column, k + 21) * 4f;
                int row = 0;
                if (Hash(column * 3 + row, k + 2) > (k == 2 ? 0.75f : 0.9f)) continue;
                float bob = 0.1f * Mathf.Sin(Now * Mathf.PI * 2f + column * 2f);
                var d = P(Frac(x) - 0.5f + bob, (Frac(y) - 0.5f) / 0.62f);
                float size = k == 2 ? 0.36f : 0.32f;
                Vector2 q = EmojiArt.Rotate(d, 12f * Mathf.Sin(Now * Mathf.PI * 2f + column)) / size;
                col = ShinyHeart(col, q, across / (cell * size), Color.Lerp(s.b * 0.8f, s.a, k == 0 ? 0.55f : k == 1 ? 0.25f : 0f), Color.Lerp(s.b, Color.white, k == 0 ? 0.6f : 0.3f), k == 0 ? 0.65f : 1f);
            }
            return col + Sparkles(l * 2.4f, Color.white, 0.22f, 0.07f, Now) * 0.8f;
        }

        // Rainbow Flow: folds of silk with every colour running through them.
        private static Color Silk(ArtStyle s, Vector2 l, float cell)
        {
            float w = Now * Mathf.PI * 2f, spread = cell < 60f ? 0.6f : 1f;
            Vector2 q = P(l.x * spread, l.y);
            float y = q.y + 0.30f * Mathf.Sin(q.x * 2.3f + w) + 0.10f * Mathf.Sin(q.x * 5.3f - w + 1f) + 0.35f * q.x;
            float fold = Mathf.Sin(y * 8.5f + 1.7f * Mathf.Sin(q.x * 2.1f - w)), fine = Mathf.Sin(y * 21f + 2f * Mathf.Sin(q.x * 3f + w));
            float light = Mathf.Clamp01(0.55f + 0.38f * fold + 0.1f * fine);
            Color col = Color.HSVToRGB(Frac(y * 0.42f + Now), Mix(0.88f, 0.55f, light), Mix(0.45f, 1f, light));
            return Color.Lerp(col, Color.white, 0.75f * Mathf.Pow(Mathf.Clamp01(0.5f + 0.5f * fold), 14f) + 0.12f * Mathf.Pow(light, 3f));
        }

        // Disco Glitter: a mirror ball throwing coloured light round the room.
        private static Color MirrorBall(ArtStyle s, Vector2 l, float cell)
        {
            float w = Now * Mathf.PI * 2f, big = cell < 60f ? 0.74f : 0.52f;
            Vector2 m = BothEnds(l, cell, 2.6f) - P(0f, cell < 60f ? 0.02f : 0.28f);
            float r = m.magnitude, a = Mathf.Atan2(m.y, m.x);
            Color col = Color.Lerp(s.a * 0.55f, s.b * 0.55f, Mathf.Clamp01(r * 0.7f));
            for (int k = 0; k < 3; k++) // beams
            {
                float turn = a / (Mathf.PI * 2f) * 5f + (k == 1 ? -Now : Now) + k * 0.33f, beam = Mathf.Abs(Wrap(turn));
                Color c = Color.HSVToRGB(Frac(0.83f + 0.27f * k), 0.75f, 1f);
                col += c * (Smooth(0.16f, 0f, beam) * 0.42f * Mathf.Exp(-r * 0.75f));
            }
            Vector2 spot = P(a / (Mathf.PI * 2f) * 14f + Now * 2f, Mathf.Log(r + 0.12f) * 3.4f); // spots of light sweeping the walls
            var g = P(Wrap(spot.x), Wrap(spot.y));
            float which = Frac(Mathf.Round(spot.y) * 0.37f);
            col += Color.HSVToRGB(Frac(0.55f + which), 0.45f, 1f) * (Smooth(0.30f, 0.12f, g.magnitude) * Smooth(big, big + 0.35f, r) * 0.65f);
            if (cell >= 60f) col = Color.Lerp(col, Color.white * 0.75f, Cover((Mathf.Abs(m.x) - 0.008f) * cell) * (m.y > big ? 1f : 0f)); // the string
            col += Color.white * (0.35f * Mathf.Exp(-Mathf.Max(0f, r - big) * 7f));
            if (r < big + 0.02f)
            {
                Vector2 n = m / big;
                float z = Mathf.Sqrt(Mathf.Max(0f, 1f - n.sqrMagnitude)), lat = Mathf.Asin(Mathf.Clamp(n.y, -1f, 1f)), ring = lat / Mathf.PI * 15f;
                float row = Mathf.Round(ring), latAt = row / 15f * Mathf.PI, around = Mathf.Max(4f, Mathf.Round(26f * Mathf.Cos(latAt)));
                float lon = Mathf.Atan2(n.x, z), slot = lon / (Mathf.PI * 2f) * around - Now * 2f, lonAt = (Mathf.Round(slot) + Now * 2f) / around * Mathf.PI * 2f;
                var tile = new Vector3(Mathf.Sin(lonAt) * Mathf.Cos(latAt), Mathf.Sin(latAt), Mathf.Cos(lonAt) * Mathf.Cos(latAt));
                float lit = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(tile, new Vector3(-0.45f, 0.62f, 0.64f))), 5f), glint = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(tile.x * 23f + tile.y * 31f + 2f * w), 6f);
                Color skin = Color.Lerp(s.b * 0.7f, Color.HSVToRGB(Frac(tile.x * 0.55f + tile.y * 0.4f + 0.7f), 0.5f, 0.95f), 0.25f + 0.5f * glint);
                skin = Color.Lerp(skin, Color.white, Mathf.Clamp01(lit * 1.1f + glint * 0.55f)) * (0.45f + 0.55f * z);
                float gap = Mathf.Max(Mathf.Abs(Wrap(ring)) - 0.42f, Mathf.Abs(Wrap(slot)) - 0.43f);
                skin = Color.Lerp(skin, s.b * 0.25f, Smooth(0f, 0.05f, gap) * 0.85f);
                col = Color.Lerp(col, skin, Cover((r - big) * cell));
            }
            Vector2 star = m - P(-0.42f, 0.5f) * big;
            col += Color.white * ((Mathf.Exp(-Mathf.Abs(star.x) * 34f - Mathf.Abs(star.y) * 7f) + Mathf.Exp(-Mathf.Abs(star.y) * 34f - Mathf.Abs(star.x) * 7f)) * (0.7f + 0.3f * Mathf.Sin(w)));
            return col;
        }

        // Twinkling Galaxy: a great spiral of stars, slowly turning.
        private static Color Spiral(ArtStyle s, Vector2 l, float cell)
        {
            float w = Now * Mathf.PI * 2f;
            Vector2 m = BothEnds(l, cell, 2.5f) - P(0f, cell < 60f ? 0f : 0.08f);
            float mist = Fbm(l * 1.4f + P(4f, 9f));
            Color col = Color.Lerp(s.a * 0.8f, s.b * 0.75f, Smooth(0.4f, 0.8f, mist) * 0.8f);
            Vector2 q = EmojiArt.Rotate(m, -28f);
            q.y /= cell < 60f ? 0.62f : 0.55f;
            float r = q.magnitude + 0.0001f, a = Mathf.Atan2(q.y, q.x), size = cell < 60f ? 1.7f : 1.42f;
            Vector2 turned = EmojiArt.Rotate(q, -Now * 180f);
            float dust = 0.5f * (Fbm(turned * 4.2f + P(9f, 9f)) + Fbm(-turned * 4.2f + P(9f, 9f))); // the same each half turn, so it loops
            float phase = 2f * a + 5.2f * Mathf.Log(r + 0.05f) + w, arm = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(phase), 2.2f), edge = Smooth(size, size * 0.25f, r);
            float glow = edge * (0.20f + 1.6f * arm * (0.35f + 1.3f * dust));
            Color warm = C(0xFFE9B8), blue = C(0x6FA8FF), pink = C(0xF07AD8);
            col += Color.Lerp(warm, Color.Lerp(blue, pink, Smooth(0.42f, 0.62f, dust)), Smooth(0.05f, 0.6f, r)) * (glow * 0.85f);
            col = Color.Lerp(col, s.a * 0.6f, edge * Smooth(0.55f, 0.95f, 0.5f + 0.5f * Mathf.Cos(phase + 1.25f)) * 0.45f * Smooth(0.12f, 0.3f, r)); // dark lanes
            col += warm * (Mathf.Exp(-r * 8.5f) * 1.25f);
            if (turned.y < 0f) turned = -turned; // the same each half turn too
            float grain = Hash(Mathf.FloorToInt((turned.x + 9f) * 46f), Mathf.FloorToInt((turned.y + 9f) * 46f));
            col += Color.white * (Smooth(0.965f, 1f, grain) * edge * arm * 0.4f);
            return col + Sparkles(l * 2.3f, s.c, 0.4f, 0.08f, Now) + Sparkles(l * 1.3f + P(3.3f, 0.4f), Color.white, 0.16f, 0.06f, Now);
        }

        // Blazing, Hot Flames and Bonfire: a wall of real fire with embers flying up.
        private static Color FireWall(ArtStyle s, Vector2 l, float cell)
        {
            bool banner = cell < 60f;
            float half = banner ? 1.05f : 1.32f, h = (l.y + half) / (half * 2f);
            var q = P(l.x * (banner ? 2.2f : 3.4f), l.y * (banner ? 1.0f : 1.15f));
            q.x += 0.55f * (Fbm(q * 0.8f + P(3f, 5f) + LoopCircle(0.3f)) - 0.5f);
            float n = Rising(q, 1.9f), fine = Rising(q * 2.4f + P(7f, 1f), 3.4f);
            float heat = 1.12f - h * 1.75f + (n - 0.5f) * 2.3f + (fine - 0.5f) * 0.8f;
            Color col = Color.Lerp(s.a * 0.55f, s.a * 1.5f, 1f - h);
            col = Color.Lerp(col, Color.Lerp(s.b, C(0x8A0A04), 0.62f), Smooth(0.02f, 0.34f, heat));
            col = Color.Lerp(col, s.b, Smooth(0.3f, 0.6f, heat));
            col = Color.Lerp(col, s.c, Smooth(0.55f, 0.88f, heat));
            col = Color.Lerp(col, C(0xFFFBE0), Smooth(0.9f, 1.35f, heat));
            float ember = Mathf.Max(Drifting(l, 5.5f, 0.016f, cell, 5, 1f, 0.7f), Drifting(l, 9f, 0.010f, cell, 17, 2f, 0.6f));
            return Color.Lerp(col, C(0xFFE08A), ember * Smooth(0.15f, 0.5f, h) * 0.95f);
        }

        // Chrysalis: one great glowing butterfly, opening and closing its wings.
        private static Color GreatButterfly(ArtStyle s, Vector2 l, float cell)
        {
            float w = Now * Mathf.PI * 2f, flap = 0.80f + 0.20f * Mathf.Cos(w);
            Color col = Color.Lerp(s.a * 0.7f, s.b * 0.5f, Mathf.Exp(-l.sqrMagnitude * 1.1f) * (0.6f + 0.15f * Mathf.Sin(w)));
            col += s.b * (0.25f * Smooth(0.5f, 0.85f, Fbm(l * 1.7f + LoopCircle(0.15f))));
            Vector2 m = l - P(0f, 0.04f + 0.03f * Mathf.Sin(w));
            var q = P(Mathf.Abs(m.x) / flap, m.y);
            float upper = Ellipse(EmojiArt.Rotate(q - P(0.42f, 0.33f), -40f), P(0.50f, 0.30f)), lower = Ellipse(EmojiArt.Rotate(q - P(0.30f, -0.33f), 48f), P(0.37f, 0.22f));
            float tail = EmojiArt.Segment(q, P(0.40f, -0.44f), P(0.44f, -0.74f)) - 0.045f + 0.05f * Mathf.Clamp01(-0.46f - q.y), d = Mathf.Min(upper, Mathf.Min(lower, tail));
            col += Color.Lerp(s.b, s.c, 0.35f) * (0.55f * Mathf.Exp(-Mathf.Max(0f, d) * 7f));
            if (d < 0.03f)
            {
                Vector2 root = upper < lower ? P(0.03f, 0.10f) : P(0.03f, -0.08f);
                float a = Mathf.Atan2(q.y - root.y, q.x - root.x), out_ = (q - root).magnitude;
                Color wing = Color.Lerp(s.c, s.b, Smooth(0.05f, 0.75f, out_)) * (1.05f + 0.25f * Mathf.Sin(out_ * 9f - w));
                float vein = Mathf.Abs(Wrap(a * 2.6f + 0.35f * out_)) / 2.6f * out_;
                wing = Color.Lerp(wing, s.a * 0.8f, Cover((vein - 0.007f) * cell) * 0.85f);
                wing = Color.Lerp(wing, s.a * 0.7f, Smooth(-0.10f, -0.05f, d)); // a dark border with pale spots
                float spot = P(Wrap(a * 4.6f + 0.25f) / 4.6f * out_, d + 0.036f).magnitude;
                wing = Color.Lerp(wing, Color.Lerp(s.c, Color.white, 0.5f), Cover((spot - 0.017f) * cell));
                float eye = (q - P(0.55f, 0.42f)).magnitude;
                wing = Color.Lerp(wing, s.a, Cover((eye - 0.10f) * cell));
                wing = Color.Lerp(wing, Color.Lerp(s.c, Color.white, 0.6f), Cover((Mathf.Abs(eye - 0.065f) - 0.018f) * cell));
                float sheen = q.x * 0.7f + q.y - 1.6f * Wrap(Now) * 1f;
                wing += Color.white * (0.28f * Mathf.Exp(-sheen * sheen * 26f) * Smooth(0.5f, 0.3f, Mathf.Abs(Wrap(Now))));
                wing.a = 1f;
                col = Color.Lerp(col, wing, Cover(d * cell));
            }
            float body = Mathf.Min(EmojiArt.Segment(m, P(0f, 0.20f), P(0f, -0.30f)) - 0.032f, (m - P(0f, 0.25f)).magnitude - 0.05f);
            var f = P(Mathf.Abs(m.x), m.y);
            float feeler = Mathf.Min(EmojiArt.Segment(f, P(0.01f, 0.28f), P(0.10f, 0.50f)), EmojiArt.Segment(f, P(0.10f, 0.50f), P(0.18f, 0.58f))) - 0.008f;
            col = Color.Lerp(col, Color.Lerp(s.c, Color.white, 0.3f), Cover(feeler * cell));
            col = Color.Lerp(col, Color.Lerp(s.a, s.c, 0.35f + 0.3f * Mathf.Sin(m.y * 60f)), Cover(body * cell));
            return col + s.c * (Mathf.Max(Drifting(l, 4.5f, 0.014f, cell, 3, 1f, 0.75f), Drifting(l, 7f, 0.009f, cell, 31, 1f, 0.6f)) * 0.8f);
        }

        // Deep Space: a banded giant with bright rings, a small moon and a cloud of gas.
        private static Color RingedWorld(ArtStyle s, Vector2 l, float cell)
        {
            float mist = Fbm(l * 1.5f + P(2f, 6f)), mist2 = Fbm(l * 2.3f + P(14f, 3f));
            Color col = Color.Lerp(s.a, s.b, mist);
            col += C(0x3A66C8) * (Smooth(0.5f, 0.85f, mist) * 0.5f) + C(0xB04AA8) * (Smooth(0.52f, 0.85f, mist2) * 0.5f);
            col += Sparkles(l * 2.4f, Color.white, 0.45f, 0.07f, 0f) + Sparkles(l * 1.2f + P(0.3f, 0.7f), s.c, 0.2f, 0.06f, 0f);
            Vector2 m = EmojiArt.Rotate(l - P(0.06f, 0.10f), -22f);
            const float R = 0.46f;
            var ring = P(m.x, m.y / 0.27f);
            float rr = ring.magnitude, bands = 0.55f + 0.45f * Mathf.Sin(rr * 70f) * Mathf.Sin(rr * 23f + 1f);
            float rings = Smooth(0.60f, 0.62f, rr) * Smooth(0.98f, 0.95f, rr) * (1f - 0.85f * Smooth(0.02f, 0.008f, Mathf.Abs(rr - 0.80f)));
            Color ice = Color.Lerp(s.c * 0.75f, C(0xFFF1D8), bands);
            bool front = m.y < 0f;
            if (!front) col = Color.Lerp(col, ice, rings * (0.45f + 0.5f * bands));
            float d = m.magnitude - R;
            col += s.c * (0.35f * Mathf.Exp(-Mathf.Max(0f, d) * 9f));
            if (d < 0.02f)
            {
                Vector2 n = m / R;
                float z = Mathf.Sqrt(Mathf.Max(0f, 1f - n.sqrMagnitude)), lat = n.y + 0.03f * Mathf.Sin(n.x * 6f) + 0.10f * (Fbm(P(n.x * 2.5f, n.y * 9f)) - 0.5f);
                Color skin = Color.Lerp(s.c, C(0xFFF0D0), 0.5f + 0.5f * Mathf.Sin(lat * 13f));
                skin = Color.Lerp(skin, C(0xB4522E), Smooth(0.35f, 0.9f, Mathf.Sin(lat * 21f + 2f)) * 0.7f);
                float storm = Ellipse(n - P(-0.25f, -0.32f), P(0.24f, 0.11f));
                skin = Color.Lerp(skin, C(0xD8402A), Smooth(0.05f, -0.06f, storm));
                float light = Mathf.Clamp01(Vector3.Dot(new Vector3(n.x, n.y, z), new Vector3(-0.62f, 0.45f, 0.64f)));
                float shade = Smooth(0.03f, 0f, Mathf.Abs(rr * 0.27f - 0.225f)) * (front ? 0f : 0.5f); // the rings' shadow
                skin *= 0.10f + 1.05f * light * (1f - shade);
                skin.a = 1f;
                col = Color.Lerp(col, skin, Cover(d * cell));
            }
            if (front) col = Color.Lerp(col, ice, rings * (0.55f + 0.45f * bands));
            foreach (var (at, size, tone) in Moonlets)
            {
                Vector2 n = (l - at) / size;
                if (n.sqrMagnitude > 1.3f) continue;
                float light = Mathf.Clamp01(0.25f - n.x * 0.6f + n.y * 0.45f + 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - n.sqrMagnitude)));
                col = Color.Lerp(col, tone * ((0.12f + light) * (0.8f + 0.4f * Fbm(n * 3f + at * 9f))), Cover((n.magnitude - 1f) * size * cell));
            }
            col.a = 1f;
            return col;
        }

        private static readonly (Vector2, float, Color)[] Moonlets = { (new Vector2(-0.58f, -0.78f), 0.13f, new Color(0.72f, 0.80f, 0.95f)), (new Vector2(0.62f, 0.92f), 0.075f, new Color(0.95f, 0.78f, 0.62f)) };

        // Moonlit Sky: a full moon over hills and a still lake.
        private static Color MoonLake(ArtStyle s, Vector2 l, float cell)
        {
            const float shore = -0.42f;
            bool wet = l.y < shore;
            Vector2 p = wet ? P(l.x + 0.03f * Mathf.Sin(l.y * 60f + 2f * Mathf.Sin(l.x * 7f)) * Mathf.Clamp01((shore - l.y) * 3f + 0.2f), 2f * shore - l.y) : l;
            Color col = Color.Lerp(Color.Lerp(s.a, C(0x5B7FD6), 0.55f), s.b, Mathf.Clamp01((p.y - shore) / 1.7f));
            col += Sparkles(p * 2.3f, Color.white, 0.42f, 0.07f, 0f) * Smooth(-0.1f, 0.5f, p.y);
            Vector2 m = p - P(0.12f, 0.50f);
            float r = m.magnitude;
            col += s.c * (0.55f * Mathf.Exp(-Mathf.Max(0f, r - 0.36f) * 4.2f));
            Color face = Color.Lerp(Color.Lerp(s.c, Color.white, 0.55f), s.c * 0.72f, Smooth(0.45f, 0.75f, Fbm(m * 5f + P(6f, 2f))));
            col = Color.Lerp(col, face * (1.02f - 0.35f * Mathf.Clamp01((m.x - m.y) * 1.1f)), Cover((r - 0.36f) * cell));
            float cloud = Smooth(0.5f, 0.72f, Fbm(P(p.x * 1.5f + 3f, p.y * 5.5f)));
            col = Color.Lerp(col, Color.Lerp(s.a, s.c, 0.35f + 0.35f * Mathf.Exp(-r * 1.6f)), cloud * 0.6f * Smooth(-0.2f, 0.1f, p.y));
            for (int k = 0; k < 3; k++) // hills, nearer and darker
            {
                float top = shore + 0.46f - 0.14f * k + (0.20f - 0.05f * k) * (Fbm(P(p.x * (1.6f + k * 0.8f) + k * 7f, k)) * 2f - 1f) + (k == 2 ? 0.05f * Mathf.Abs(Wrap(p.x * 9f)) + 0.03f * Mathf.Abs(Wrap(p.x * 23f)) : 0f);
                Color hill = Color.Lerp(Color.Lerp(s.a, C(0x7A98DC), 0.42f - 0.2f * k), s.b * 0.5f, k * 0.45f);
                col = Color.Lerp(col, hill, Cover((p.y - top) * cell));
            }
            if (!wet) return col;
            float path = Mathf.Exp(-Mathf.Abs(l.x - 0.12f) * (5.5f - 2f * (shore - l.y))) * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(l.y * 95f + 6f * Fbm(l * 6f)), 2f);
            col = Color.Lerp(col * 0.72f, s.b, 0.25f) + s.c * (path * 0.75f);
            return Color.Lerp(col, s.c, Cover((Mathf.Abs(l.y - shore) - 0.005f) * cell) * 0.35f);
        }

        // Enchanted Night: a crescent moon through old trees, glowing toadstools and fireflies.
        private static Color EnchantedWood(ArtStyle s, Vector2 l, float cell)
        {
            Color mist = Color.Lerp(s.a, C(0x6A4AD0), 0.6f);
            Color col = Color.Lerp(mist, s.b, Smooth(-0.5f, 1.3f, l.y + 0.25f * Mathf.Abs(l.x)));
            col += Sparkles(l * 2.2f, s.c, 0.4f, 0.07f, 0f) * Smooth(0f, 0.5f, l.y);
            Vector2 m = l - P(0f, 0.55f);
            float crescent = Mathf.Max(m.magnitude - 0.34f, 0.31f - (m - P(0.15f, 0.07f)).magnitude);
            col += s.c * (0.5f * Mathf.Exp(-Mathf.Max(0f, crescent) * 5f) + 0.2f * Mathf.Exp(-m.magnitude * 1.8f));
            col = Color.Lerp(col, Color.Lerp(s.c, Color.white, 0.55f), Cover(crescent * cell));
            for (int k = 0; k < 3; k++) // trunks, nearer and darker, leaning in from both sides
            {
                float away = 0.36f + 0.24f * k, x = Mathf.Abs(l.x + 0.05f * k) - away - 0.10f * Mathf.Sin(l.y * 1.6f + k * 2f + (l.x > 0f ? 1f : 0f));
                float thick = 0.035f + 0.035f * k + 0.10f * Mathf.Pow(Mathf.Clamp01(-l.y - 0.35f), 2f);
                float d = Mathf.Abs(x) - thick - 0.012f * Mathf.Sin(l.y * 21f + k);
                for (int b = 0; b < 3; b++)
                {
                    float at = 0.15f + 0.34f * b + 0.1f * k, reach = 0.34f - 0.05f * b;
                    d = Mathf.Min(d, EmojiArt.Segment(P(x, l.y), P(0f, at), P(-reach, at + reach * 0.8f)) - 0.018f * (1f - 0.5f * Mathf.Clamp01(-x / reach)));
                    d = Mathf.Min(d, EmojiArt.Segment(P(x, l.y), P(-reach * 0.5f, at + reach * 0.4f), P(-reach * 0.45f, at + reach * 1.05f)) - 0.009f);
                }
                col = Color.Lerp(col, Color.Lerp(mist, s.b * 0.45f, 0.45f + 0.27f * k), Cover(d * cell));
                col = Color.Lerp(col, mist, 0.12f * Smooth(0f, -1f, l.y));
            }
            float ground = l.y + 0.86f - 0.07f * Mathf.Sin(l.x * 3f + 1f) - 0.03f * Mathf.Abs(Wrap(l.x * 15f));
            col = Color.Lerp(col, s.b * 0.42f, Cover(ground * cell));
            foreach (var (at, size, hue) in Toadstools)
            {
                Vector2 q = (l - at) / size;
                Color glow = Color.Lerp(C(0x5AF0E0), C(0xFF7AE0), hue);
                col += glow * (0.42f * Mathf.Exp(-q.magnitude * 1.3f));
                float stalk = Mathf.Max(Mathf.Abs(q.x) - 0.13f - 0.06f * q.y * q.y, Mathf.Max(q.y - 0.1f, -q.y - 0.85f));
                float cap = Mathf.Max(P(q.x / 0.85f, (q.y - 0.02f) / 0.72f).magnitude - 1f, 0.02f - q.y);
                col = Color.Lerp(col, Color.Lerp(glow, Color.white, 0.55f), Cover(stalk * size * cell));
                Color top = Color.Lerp(glow * 0.75f, Color.Lerp(glow, Color.white, 0.45f), Mathf.Clamp01(q.y * 1.4f));
                float dot = Mathf.Min((q - P(-0.32f, 0.3f)).magnitude - 0.11f, Mathf.Min((q - P(0.18f, 0.45f)).magnitude - 0.10f, (q - P(0.45f, 0.17f)).magnitude - 0.08f));
                col = Color.Lerp(col, Color.Lerp(top, Color.white, Cover(dot * size * cell) * 0.85f), Cover(cap * 0.7f * size * cell));
            }
            foreach (var fly in Fireflies)
            {
                float d = (l - fly).magnitude;
                col += C(0xF6FFB0) * (Mathf.Exp(-d * 26f) * 0.9f + Cover((d - 0.012f) * cell));
            }
            return col;
        }

        private static readonly (Vector2, float, float)[] Toadstools = { (new Vector2(-0.30f, -0.76f), 0.22f, 0f), (new Vector2(0.06f, -0.90f), 0.15f, 1f), (new Vector2(0.40f, -0.80f), 0.19f, 0.35f), (new Vector2(-0.62f, -0.98f), 0.14f, 0.8f) };
        private static readonly Vector2[] Fireflies = { new Vector2(-0.22f, -0.22f), new Vector2(0.28f, -0.05f), new Vector2(0.05f, -0.45f), new Vector2(-0.45f, 0.12f), new Vector2(0.5f, -0.4f), new Vector2(-0.05f, 0.08f), new Vector2(0.18f, -0.62f), new Vector2(-0.6f, -0.5f) };

        // Frost Crystal: one huge ice crystal with branching arms, on frosted glass.
        private static Color IceStar(ArtStyle s, Vector2 l, float cell)
        {
            float frost = Fbm(l * 2.2f), feather = Mathf.Abs(Mathf.Sin(l.x * 9f + 6f * Fbm(l * 1.6f)) * Mathf.Sin(l.y * 8f + 6f * Fbm(l * 1.7f + P(5f, 1f))));
            Color deep = C(0x1F6FB4), col = Color.Lerp(deep * 0.75f, s.a, Mathf.Clamp01(0.05f + 0.55f * l.magnitude * l.magnitude + 0.5f * (frost - 0.5f)));
            col = Color.Lerp(col, s.b, 0.5f * Smooth(0.16f, 0f, feather) * Smooth(0.35f, 1.3f, l.magnitude));
            col += Color.white * (0.30f * Mathf.Exp(-l.sqrMagnitude * 7f));
            float r = l.magnitude, a = Mathf.Atan2(l.y, l.x) + Mathf.PI / 6f, sector = Mathf.PI / 3f;
            a = Mathf.Abs(Mathf.Repeat(a, sector) - sector * 0.5f); // a sixth of it, folded in half
            var q = P(Mathf.Cos(a), Mathf.Sin(a)) * r;
            float d = Mathf.Max(q.y - 0.034f + 0.018f * q.x, q.x - 0.84f);
            for (int k = 0; k < 4; k++)
            {
                float at = 0.26f + 0.15f * k, reach = (k == 1 ? 0.27f : 0.21f) - 0.03f * k;
                d = Mathf.Min(d, EmojiArt.Segment(q, P(at, 0f), P(at + reach * 0.5f, reach * 0.87f)) - 0.017f + 0.004f * k);
            }
            d = Mathf.Min(d, Mathf.Max(Mathf.Abs(q.x * 0.98f + q.y * 0.2f - 0.19f) - 0.022f, 0f - 1f));
            d = Mathf.Min(d, q.x - 0.085f);
            float tip = Mathf.Abs(q.x - 0.84f) + q.y * 1.7f - 0.075f;
            d = Mathf.Min(d, tip * 0.6f);
            col = Color.Lerp(col, C(0x0E4C8C), Cover((d - 0.018f) * cell) * 0.35f);
            col += s.b * (0.42f * Mathf.Exp(-Mathf.Max(0f, d) * 26f));
            Color ice = Color.Lerp(Color.white, Color.Lerp(s.a, C(0x5AA8E8), 0.5f), Smooth(-0.03f, 0.03f, q.y - 0.012f) * 0.45f + 0.15f * (0.5f + 0.5f * Mathf.Sin(r * 24f)));
            col = Color.Lerp(col, ice, Cover(d * cell));
            return col + Sparkles(l * 2.1f, Color.white, 0.35f, 0.09f, 0f);
        }

        // Sunburst: an ornate golden sun with rays in layers.
        private static Color GreatSun(ArtStyle s, Vector2 l, float cell)
        {
            Vector2 m = l;
            float r = m.magnitude, a = Mathf.Atan2(m.y, m.x) / (Mathf.PI * 2f);
            Color night = C(0x7A2408), col = Color.Lerp(s.b, night, Mathf.Clamp01(r * 0.72f));
            col = Color.Lerp(col, s.a, Cover((Mathf.Abs(Wrap(a * 32f)) - 0.25f) / 32f * Mathf.PI * 2f * r * cell) * 0.38f);
            for (int k = 0; k < 3; k++) // long rays behind, short ones in front; every other one wavy
            {
                float count = 12f, turn = Wrap(a * count + k * 0.5f), long_ = k == 0 ? 0.92f : k == 1 ? 0.74f : 0.56f, inner = 0.30f;
                float along = Mathf.Clamp01((r - inner) / (long_ - inner)), wave = k == 1 ? 0.05f * Mathf.Sin(along * 9f) : 0f;
                float d = Mathf.Max((Mathf.Abs(turn + wave) - 0.44f * (1f - along)) / count * Mathf.PI * 2f * r, r - long_);
                Color ray = Color.Lerp(turn > -wave ? s.a : s.b, s.c, 0.25f + 0.25f * k);
                col = Color.Lerp(col, night, Cover((d - 0.014f) * cell) * 0.75f);
                col = Color.Lerp(col, ray, Cover(d * cell));
            }
            col = Color.Lerp(col, night, Cover((r - 0.345f) * cell));
            col = Color.Lerp(col, Color.Lerp(s.c, s.a, r * 2.4f), Cover((r - 0.325f) * cell));
            col = Color.Lerp(col, s.b, Cover((Mathf.Abs(r - 0.255f) - 0.008f) * cell));
            float bead = P((r - 0.29f), Wrap(a * 30f) / 30f * Mathf.PI * 2f * 0.29f).magnitude - 0.013f;
            col = Color.Lerp(col, night, Cover(bead * cell) * 0.8f);
            float swirl = Mathf.Abs(Wrap(a * 6f + r * 5.5f)) / 6f * Mathf.PI * 2f * r - 0.014f;
            col = Color.Lerp(col, s.b, Cover(Mathf.Max(swirl, r - 0.225f) * cell) * 0.85f);
            col = Color.Lerp(col, s.c, Cover((r - 0.055f) * cell));
            var q = P(0.9f - Mathf.Abs(l.x), 1.29f - Mathf.Abs(l.y));
            col = Color.Lerp(col, s.c, Cover((Mathf.Abs(q.magnitude - 0.30f) - 0.014f) * cell) * 0.9f);
            return Color.Lerp(col, s.a, Cover((q.magnitude - 0.2f - 0.035f * Mathf.Sin(Mathf.Atan2(q.y, q.x) * 16f)) * cell));
        }

        // Thunder: a great fork of lightning out of storm clouds.
        private static Color Storm(ArtStyle s, Vector2 l, float cell)
        {
            Vector2 m = BothEnds(l, cell, 2.7f);
            float cloud = Fbm(P(l.x * 1.7f, l.y * 2.3f) + P(1f, 4f)), billow = Fbm(P(l.x * 3.6f, l.y * 4.4f) + P(8f, 2f));
            Color col = Color.Lerp(s.a * 0.55f, Color.Lerp(s.a, C(0x8088C8), 0.55f), Mathf.Clamp01(cloud * 1.5f - 0.35f + 0.25f * l.y));
            col = Color.Lerp(col, s.a * 0.35f, Smooth(0.42f, 0.7f, billow) * 0.55f);
            float near = 9f;
            for (int k = 0; k < Fork.GetLength(0); k++)
            {
                Vector2 a = P(Fork[k, 0], Fork[k, 1]), b = P(Fork[k, 2], Fork[k, 3]), ab = b - a;
                float along = Mathf.Clamp01(Vector2.Dot(m - a, ab) / ab.sqrMagnitude);
                near = Mathf.Min(near, (m - (a + ab * along)).magnitude - 0.62f * Mix(Fork[k, 4], Fork[k, 5], along));
            }
            col += Color.Lerp(s.b, C(0x9AA8FF), 0.45f) * (0.75f * Mathf.Exp(-Mathf.Max(0f, near) * 5.5f) * (0.6f + 0.8f * cloud));
            col = Color.Lerp(col, s.b, Cover((near - 0.012f) * cell));
            col = Color.Lerp(col, Color.Lerp(s.b, Color.white, 0.85f), Cover((near + 0.004f) * cell));
            float rain = Mathf.Abs(Wrap((l.x + l.y * 0.22f) * 13f)), drop = Frac(l.y * 1.3f + Hash(Mathf.RoundToInt((l.x + l.y * 0.22f) * 13f), 5) * 4f);
            return col + Color.white * (Smooth(0.09f, 0.03f, rain) * Smooth(0.7f, 1f, drop) * 0.32f);
        }

        private static readonly float[,] Fork = // from, to, and how thick at each end
        {
            { 0.10f, 1.30f, -0.16f, 0.72f, 0.030f, 0.046f }, { -0.16f, 0.72f, 0.12f, 0.60f, 0.046f, 0.046f }, { 0.12f, 0.60f, -0.14f, 0.08f, 0.046f, 0.042f },
            { -0.14f, 0.08f, 0.16f, -0.04f, 0.042f, 0.040f }, { 0.16f, -0.04f, -0.06f, -0.58f, 0.040f, 0.030f }, { -0.06f, -0.58f, 0.10f, -0.66f, 0.030f, 0.026f }, { 0.10f, -0.66f, 0.00f, -1.20f, 0.026f, 0.004f },
            { -0.16f, 0.72f, -0.44f, 0.48f, 0.020f, 0.014f }, { -0.44f, 0.48f, -0.48f, 0.22f, 0.014f, 0.010f }, { -0.48f, 0.22f, -0.72f, -0.06f, 0.010f, 0.002f },
            { 0.16f, -0.04f, 0.42f, -0.22f, 0.018f, 0.013f }, { 0.42f, -0.22f, 0.44f, -0.48f, 0.013f, 0.009f }, { 0.44f, -0.48f, 0.68f, -0.78f, 0.009f, 0.002f },
            { 0.12f, 0.60f, 0.44f, 0.44f, 0.014f, 0.009f }, { 0.44f, 0.44f, 0.62f, 0.14f, 0.009f, 0.002f }, { -0.06f, -0.58f, -0.34f, -0.82f, 0.012f, 0.002f }
        };

        // Midnight Fireworks: rockets bursting one after another over a sleeping town.
        private static Color Fireworks(ArtStyle s, Vector2 l, float cell)
        {
            Color col = Color.Lerp(Color.Lerp(s.b, C(0x3A2A7A), 0.6f), s.a, Mathf.Clamp01((l.y + 0.9f) / 1.6f));
            col += Sparkles(l * 2.4f, Color.white, 0.3f, 0.06f, Now) * 0.6f;
            for (int k = 0; k < Bursts.Length; k++)
            {
                var (at, size, hue, start) = Bursts[k];
                float f = Frac(Now + start), grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(f / 0.8f), 3f), fade = Mathf.Clamp01((0.92f - f) * 2.6f) * Mathf.Clamp01(f * 20f);
                Vector2 m = l - at + P(0f, 0.10f * f * f);
                float r = m.magnitude / size, a = Mathf.Atan2(m.y, m.x) / (Mathf.PI * 2f);
                Color fire = Color.HSVToRGB(hue, 0.62f, 1f);
                col += fire * (0.35f * fade * Mathf.Exp(-r * 2.6f));
                for (int ring = 0; ring < 2; ring++)
                {
                    float count = ring == 0 ? 22f : 13f, reach = grow * (ring == 0 ? 1f : 0.6f), off = Mathf.Abs(Wrap(a * count + ring * 0.3f)) / count * Mathf.PI * 2f * r * size;
                    float tail = Smooth(reach - 0.42f, reach, r) * (r < reach ? 1f : 0f);
                    float head = P(off, (r - reach) * size).magnitude;
                    Color spark = ring == 0 ? fire : Color.Lerp(s.c, Color.white, 0.4f);
                    col += spark * (fade * (tail * Mathf.Exp(-off * 95f) * 0.95f + 1.3f * Mathf.Exp(-head * 60f)));
                }
                col += Color.white * (Mathf.Clamp01(1f - f * 9f) * Mathf.Exp(-r * 5f));
            }
            for (int k = 0; k < 2; k++) // rooftops with lit windows
            {
                float x = l.x * (k == 0 ? 5.2f : 3.7f) + k * 0.4f + 20f;
                int house = Mathf.FloorToInt(x);
                float u = Frac(x), top = -1.02f + (k == 0 ? 0.24f : 0.06f) + 0.22f * Hash(house, k + 3), roof = Hash(house, k + 40) < 0.5f ? 0.10f * (1f - Mathf.Abs(u - 0.5f) * 2f) : 0f;
                Color wall = Color.Lerp(s.b, s.a, k == 0 ? 0.45f : 0.9f) * (k == 0 ? 0.8f : 0.6f);
                if (l.y < top - 0.05f && k == 1)
                {
                    float wx = Frac(u * 3f), wy = Frac(l.y * 9f);
                    if (Hash(house * 3 + Mathf.FloorToInt(u * 3f), Mathf.FloorToInt(l.y * 9f)) < 0.45f && wx > 0.3f && wx < 0.7f && wy > 0.25f && wy < 0.75f) wall = C(0xFFC860);
                }
                col = Color.Lerp(col, wall, Cover((l.y - top - roof) * cell));
            }
            return col;
        }

        private static readonly (Vector2, float, float, float)[] Bursts = { (new Vector2(-0.22f, 0.55f), 0.66f, 0.12f, 0.70f), (new Vector2(0.36f, 0.12f), 0.52f, 0.90f, 0.37f), (new Vector2(-0.42f, -0.22f), 0.42f, 0.53f, 0.04f), (new Vector2(0.40f, 0.90f), 0.38f, 0.75f, 0.20f) };

        // Heartbeat: one great heart that beats, with rings of light and its trace running behind.
        private static Color Heartbeat(ArtStyle s, Vector2 l, float cell)
        {
            float beat = Mathf.Exp(-Mathf.Pow((Now - 0.18f) / 0.07f, 2f)) + 0.7f * Mathf.Exp(-Mathf.Pow((Now - 0.38f) / 0.08f, 2f));
            Vector2 m = l - P(0f, 0.06f);
            float size = 0.60f * (1f + 0.10f * beat), r = m.magnitude;
            Color col = Color.Lerp(Color.Lerp(s.a, s.b, 0.35f + 0.25f * beat), s.a * 0.7f, Mathf.Clamp01(r * 0.85f));
            float shape = WholeHeart(m / size) * size;
            for (int k = 0; k < 3; k++)
            {
                float f = Frac(Now - 0.18f + k / 3f), at = 0.06f + 0.75f * f;
                col += s.b * (Mathf.Exp(-Mathf.Abs(shape - at) * 34f) * (1f - f) * 0.6f);
            }
            float x = l.x + 0.9f, trace = 0f;
            foreach (float at in BacksList1) // the trace
            {
                float d = (x - at) / 0.05f;
                trace += 0.34f * Mathf.Exp(-d * d) - 0.17f * Mathf.Exp(-(d - 1.7f) * (d - 1.7f)) - 0.09f * Mathf.Exp(-(d + 1.6f) * (d + 1.6f));
            }
            float head = Frac(Now) * 1.8f, behind = Mathf.Repeat(head - x, 1.8f), line = Mathf.Abs(l.y + 0.86f - trace);
            col += s.c * ((Cover((line * 0.45f - 0.008f) * cell) + 0.35f * Mathf.Exp(-line * 16f)) * Mathf.Pow(Mathf.Clamp01(1f - behind / 1.7f), 1.4f));
            col = ShinyHeart(col, m / size, 1f / (cell * size), C(0xA80E3C), C(0xFF4E80), 1f);
            return col + Sparkles(l * 2.2f, s.c, 0.25f, 0.07f, Now) * 0.7f;
        }

        // Pumpkin Patch: a grinning lantern lit from inside, under a big moon with bats.
        private static Color Lantern(ArtStyle s, Vector2 l, float cell)
        {
            float w = Now * Mathf.PI * 2f, lit = 0.86f + 0.10f * Mathf.Sin(w * 2f) + 0.06f * Mathf.Sin(w * 5f + 1f);
            Color col = Color.Lerp(C(0x3E1C5C), s.a, Mathf.Clamp01((l.y + 0.5f) / 1.7f));
            Vector2 moon = l - P(0.18f, 0.62f);
            col += C(0xFFE2A0) * (0.35f * Mathf.Exp(-Mathf.Max(0f, moon.magnitude - 0.36f) * 4f));
            col = Color.Lerp(col, Color.Lerp(C(0xFFF0C0), C(0xE8B870), Smooth(0.45f, 0.75f, Fbm(moon * 5f))), Cover((moon.magnitude - 0.36f) * cell));
            for (int k = 0; k < 3; k++)
            {
                float size = 0.20f - 0.04f * k;
                Vector2 b = (l - P(k == 0 ? -0.34f : k == 1 ? 0.30f : -0.02f, k == 0 ? 0.72f : k == 1 ? 0.50f : 1.00f) - P(0.02f * Mathf.Sin(w + k), 0.03f * Mathf.Cos(w + k * 2f))) / size;
                float bx = Mathf.Abs(b.x), flap = 0.30f * Mathf.Sin(w * 2f + k * 2f), upper = 0.10f + bx * (0.55f + flap) - bx * bx * (0.45f + flap), under = upper - 0.34f * (1f - bx) - 0.06f - 0.09f * Mathf.Abs(Mathf.Sin(bx * 9f));
                float wing = Mathf.Max(Mathf.Max(b.y - upper, under - b.y), bx - 1f), body = P(b.x / 0.16f, (b.y - 0.02f) / 0.26f).magnitude - 1f;
                col = Color.Lerp(col, C(0x0C0512), Cover(Mathf.Min(wing, body * 0.16f) * size * cell));
            }
            float ground = l.y + 0.74f - 0.06f * Mathf.Sin(l.x * 3.4f);
            col = Color.Lerp(col, C(0x120A18), Cover(ground * cell));
            Vector2 m = (l - P(0f, -0.42f)) / 0.62f;
            col += s.b * (0.42f * lit * Mathf.Exp(-m.magnitude * 1.25f));
            float d = 9f, groove = 9f;
            for (int k = 0; k < 5; k++) // five plump segments
            {
                float at = (k - 2) * 0.36f, seg = Ellipse(m - P(at, 0f), P(0.40f, 0.72f - 0.07f * Mathf.Abs(k - 2)));
                groove = Mathf.Min(groove, Mathf.Abs(Mathf.Abs(m.x) - 0.18f - (k % 2) * 0.36f));
                d = Mathf.Min(d, seg);
            }
            float stem = EmojiArt.Segment(m, P(0f, 0.62f), P(0.12f, 0.95f)) - 0.075f;
            col = Color.Lerp(col, Color.Lerp(s.c, C(0x1A3A1A), 0.4f), Cover(stem * 0.62f * cell));
            Color skin = Color.Lerp(s.b, C(0x9A3A06), Mathf.Clamp01(0.45f - m.y * 0.5f + 0.35f * m.magnitude - 0.2f));
            skin = Color.Lerp(skin, C(0x7A2A04), 0.7f * Mathf.Exp(-groove * 16f));
            skin = Color.Lerp(skin, C(0xFFD08A), 0.45f * Mathf.Exp(-Mathf.Pow((m - P(-0.36f, 0.42f)).magnitude * 3.2f, 2f)));
            col = Color.Lerp(col, skin, Cover(d * 0.62f * cell));
            var f = P(Mathf.Abs(m.x), m.y);
            float eye = EmojiArt.Polygon(f - P(0.36f, 0.14f), BacksList2), nose = EmojiArt.Polygon(m - P(0f, -0.06f), BacksList3);
            float grin = Mathf.Max(Mathf.Max(m.y + 0.16f - 0.42f * f.x * f.x - 0.02f, -(m.y + 0.48f - 0.62f * f.x * f.x)), f.x - 0.66f);
            float tooth = Mathf.Min(EmojiArt.Box(f - P(0.17f, -0.17f), P(0.055f, 0.08f), 0.01f), EmojiArt.Box(f - P(0.36f, -0.33f), P(0.055f, 0.08f), 0.01f));
            float face = Mathf.Min(Mathf.Min(eye, nose), Mathf.Max(grin, -tooth));
            col = Color.Lerp(col, C(0x6A2004), Smooth(0.075f, 0.02f, face)); // the cut edge
            Color inside = Color.Lerp(C(0xFFFFC8), C(0xFFC21E), Mathf.Clamp01((m - P(0f, -0.2f)).magnitude * 1.1f)) * (0.12f + lit);
            inside.a = 1f;
            return Color.Lerp(col, inside, Cover(face * 0.62f * cell));
        }

        // Snowfall: pine woods under a winter moon, with snow coming down.
        private static Color SnowyWood(ArtStyle s, Vector2 l, float cell)
        {
            float up = Mathf.Clamp01((l.y + 0.7f) / 1.9f);
            Color col = Color.Lerp(C(0x7FB2E8), s.a, Mathf.Pow(up, 0.7f));
            col += Sparkles(l * 2.3f, Color.white, 0.3f, 0.06f, Now) * Smooth(0.2f, 0.7f, l.y);
            Vector2 moon = l - P(-0.26f, 0.68f);
            col += Color.white * (0.42f * Mathf.Exp(-Mathf.Max(0f, moon.magnitude - 0.24f) * 4.5f));
            col = Color.Lerp(col, Color.Lerp(Color.white, C(0xC4DAF4), Smooth(0.45f, 0.75f, Fbm(moon * 6f))), Cover((moon.magnitude - 0.24f) * cell));
            for (int k = 0; k < 3; k++) // rows of pines, each nearer one bigger and darker
            {
                float wide = 4.4f - 1.25f * k, floor = -0.28f - 0.28f * k + 0.06f * Mathf.Sin(l.x * 2.2f + k * 2f), x = l.x * wide + 0.35f * k + 10f;
                Color snow = Color.Lerp(C(0x9CC4EE), Color.white, 0.25f + 0.3f * k), pine = Color.Lerp(C(0x5E8FC8), C(0x10314E), 0.25f + 0.36f * k);
                col = Color.Lerp(col, snow, Cover((l.y - floor) * cell));
                for (int side = -1; side <= 1; side++)
                {
                    int tree = Mathf.FloorToInt(x) + side;
                    float tall = (0.55f + 0.35f * Hash(tree, k + 7)) * (1.05f + 0.32f * k), tx = (x - tree - 0.5f - 0.25f * (Hash(tree, k + 70) - 0.5f)) / wide, ty = l.y - floor + 0.04f;
                    if (ty < 0f || ty > tall) continue;
                    float climb = ty / tall, tier = Frac(climb * 5f), half = tall * 0.24f * (1f - climb) * (1.22f - 0.5f * tier);
                    float d = Mathf.Abs(tx) - half;
                    Color tone = Color.Lerp(pine, Color.white, 0.8f * Smooth(0.34f, 0.10f, Mathf.Abs(tier - 0.24f - 0.10f * Mathf.Sin(tx * wide * 40f + tree))) * Smooth(0.95f, 0.55f, Mathf.Abs(tx) / Mathf.Max(0.01f, half)));
                    col = Color.Lerp(col, tone, Cover(d * cell));
                }
            }
            float flakes = Mathf.Max(Drifting(l, 4.2f, 0.022f, cell, 5, -1f, 0.85f), Mathf.Max(Drifting(l + P(0.1f, 0f), 7.5f, 0.013f, cell, 19, -1f, 0.8f), Drifting(l, 12f, 0.008f, cell, 41, -1f, 0.8f)));
            return Color.Lerp(col, Color.white, flakes * 0.95f);
        }

        // The one-colour backs: satin, with a crest pressed into it. Still plainly one colour.
        private static Color Satin(ArtStyle s, Vector2 l, float cell)
        {
            float v = Mathf.Clamp01((l.y + 1.3f) / 2.6f), sheen = l.x * 0.55f + l.y * 0.8f - 0.35f;
            Color col = Color.Lerp(s.b, s.a, v);
            col = Color.Lerp(col, s.a, 0.6f * Mathf.Exp(-sheen * sheen * 5f));
            float Crest(Vector2 p)
            {
                float r = p.magnitude, a = Mathf.Atan2(p.y, p.x), d = Mathf.Abs(r - 0.56f) - 0.016f;
                d = Mathf.Min(d, Mathf.Abs(r - 0.49f - 0.020f * Mathf.Sin(a * 24f)) - 0.008f);
                d = Mathf.Min(d, SpadeShape(p / 0.32f) * 0.32f);
                var q = P(0.76f - Mathf.Abs(p.x), 1.13f - Mathf.Abs(p.y)); // a thin border that dips in at the corners
                return Mathf.Min(d, Mathf.Abs(Mathf.Min(Mathf.Min(q.x, q.y), q.magnitude - 0.2f)) - 0.009f);
            }
            float here = Crest(l), light = Crest(l + P(0.014f, -0.014f)), under = Crest(l - P(0.014f, -0.014f));
            float raised = Cover(here * cell), bright = Mathf.Clamp01(Cover(light * cell) - raised), dark = Mathf.Clamp01(Cover(under * cell) - raised);
            col = Color.Lerp(col, Color.Lerp(s.a, Color.white, 0.18f), raised * 0.42f);
            col = Color.Lerp(col, Color.white, dark * 0.30f);
            return Color.Lerp(col, Color.black, bright * 0.28f);
        }

        // A heart that fills -1 to 1 (below 0 inside).
        private static float WholeHeart(Vector2 q) => EmojiArt.Heart(P(q.x, q.y + 0.98f) * 0.56f) / 0.56f;

        // Starry Night: the Milky Way over a mountain ridge, with a shooting star.
        private static Color MilkyWay(ArtStyle s, Vector2 l, float cell)
        {
            bool banner = cell < 60f;
            float low = banner ? -1.1f : -1.3f;
            Color col = Color.Lerp(C(0x2C4E9A), s.a, Mathf.Clamp01((l.y - low) / 1.5f));
            Vector2 q = EmojiArt.Rotate(l, banner ? -12f : -52f);
            float wander = q.y - 0.12f * Mathf.Sin(q.x * 2f), band = Mathf.Exp(-wander * wander * (banner ? 3f : 7f)), dust = Fbm(q * 2.6f + P(4f, 4f)), lane = Fbm(P(q.x * 2.2f, wander * 5f) + P(11f, 3f));
            col += Color.Lerp(C(0x7A5AD8), C(0xFFD8E8), band * dust * 1.2f) * (band * (0.25f + 0.9f * dust) * 0.75f);
            col = Color.Lerp(col, s.a * 0.8f, Smooth(0.5f, 0.68f, lane) * Mathf.Exp(-wander * wander * 22f) * 0.7f);
            float speck = Hash(Mathf.FloorToInt((l.x + 9f) * 55f), Mathf.FloorToInt((l.y + 9f) * 55f));
            col += Color.white * (Smooth(1f - 0.02f - 0.07f * band, 1f, speck) * (0.25f + 0.45f * band));
            col += Sparkles(l * 2.2f, s.c, 0.42f, 0.08f, 0f) + Sparkles(l * 1.2f + P(0.4f, 0.2f), Color.white, 0.22f, 0.07f, 0f);
            Vector2 head = banner ? P(3.1f, 0.05f) : P(0.12f, 0.52f), way = P(0.80f, 0.6f), d = l - head;
            float back = Vector2.Dot(d, way), side = Mathf.Abs(d.x * way.y - d.y * way.x);
            if (back > -0.05f && back < 0.6f) col += Color.white * (Mathf.Exp(-side * (55f + 60f * back)) * Mathf.Clamp01(1f - back / 0.6f) * Mathf.Clamp01(1f + back * 20f));
            for (int k = 0; k < 2; k++)
            {
                float top = low + (banner ? 0.42f : 0.62f) - 0.26f * k + 0.36f * (1f - Mathf.Abs(Wrap(l.x * (0.75f + 0.5f * k) + 0.3f * k)) * 2f) + 0.12f * (Fbm(P(l.x * 4f, k * 9f)) - 0.5f);
                col = Color.Lerp(col, k == 0 ? C(0x1B2A62) : C(0x070B1E), Cover((l.y - top) * cell));
            }
            return col;
        }

        // Wyvern Scales and Ruby Drake: heavy overlapping scales, with a dragon stone set in gold.
        private static Color DrakeHide(ArtStyle s, Vector2 l, float cell)
        {
            const float n = 3.7f;
            float bulge = 1f - 0.16f * Mathf.Exp(-l.sqrMagnitude * 1.2f);
            Vector2 g = l * (n * bulge);
            Color col = s.a * 0.4f;
            int row0 = Mathf.FloorToInt(g.y / 0.62f);
            for (int k = -1; k <= 1; k++) // each row lies over the one below it, like roof tiles
            {
                int row = row0 + k;
                float x = g.x + ((row & 1) == 0 ? 0f : 0.5f);
                int column = Mathf.FloorToInt(x);
                var q = P(x - column - 0.5f, g.y - row * 0.62f); // 0 at the tip's height, the scale hangs from above
                float half = 0.56f * Mathf.Pow(Mathf.Clamp01((q.y + 0.62f) / 0.95f), 0.62f); // comes to a blunt point
                float d = q.y < -0.62f ? (P(q.x, q.y + 0.62f)).magnitude : (Mathf.Abs(q.x) - half) * 0.8f;
                if (d > 0.06f || q.y > 0.95f) continue;
                float id = Hash(column, row), high = Mathf.Clamp01((q.y + 0.62f) / 1.25f);
                Color skin = Color.Lerp(Color.Lerp(s.b, Color.white, 0.10f + 0.12f * id), s.a, Mathf.Clamp01(high * 1.05f + 0.18f * id));
                skin *= 1f - 0.30f * Mathf.Clamp01(q.x * 2.2f + 0.2f); // lit from the left
                skin = Color.Lerp(skin, Color.Lerp(s.c, Color.white, 0.4f), 0.7f * Mathf.Exp(-Mathf.Pow((q.x + 0.13f) * 9f, 2f) - Mathf.Pow((q.y + 0.12f) * 3.2f, 2f)));
                skin = Color.Lerp(skin, s.a * 0.5f, Smooth(0.03f, 0f, Mathf.Abs(q.x)) * 0.35f * high); // the keel
                skin = Color.Lerp(skin, s.c, Smooth(-0.055f, -0.03f, d) * 0.8f);
                col = Color.Lerp(col, s.a * 0.22f, Smooth(0.06f, 0f, d) * 0.7f);
                col = Color.Lerp(col, skin, Cover(d * cell / n));
            }
            col *= 0.62f + 0.55f * Mathf.Exp(-l.sqrMagnitude * 0.9f);
            float gem = Ellipse(l, P(0.27f, 0.36f)), a = Mathf.Atan2(l.y / 0.36f, l.x / 0.27f);
            col = Color.Lerp(col, s.a * 0.15f, Smooth(0.22f, 0.05f, gem) * 0.6f);
            float claws = gem - 0.075f - 0.045f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 4f)), 6f);
            Color gold = Color.Lerp(s.c * 0.55f, Color.Lerp(s.c, Color.white, 0.5f), Mathf.Clamp01(0.5f + (l.y - l.x) * 1.1f + 0.25f * Mathf.Sin(a * 16f)));
            col = Color.Lerp(col, gold, Cover(claws * cell));
            if (gem < 0.02f)
            {
                var n2 = P(l.x / 0.27f, l.y / 0.36f);
                float r = n2.magnitude, fibre = 0.5f + 0.5f * Mathf.Sin(a * 30f + 5f * Noise(n2 * 5f));
                Color stone = Color.Lerp(Color.Lerp(s.b, C(0xFFF2B0), 0.55f), s.b * 0.55f, Smooth(0.1f, 1f, r));
                stone = Color.Lerp(stone, stone * 0.65f, fibre * 0.4f * r);
                stone = Color.Lerp(stone, s.a * 0.12f, Cover((P(n2.x / 0.17f, n2.y / 0.82f).magnitude - 1f) * 0.17f * 0.27f * cell));
                stone = Color.Lerp(stone, Color.white, 0.9f * Mathf.Exp(-Mathf.Pow((n2 - P(-0.36f, 0.46f)).magnitude * 5f, 2f)));
                stone.a = 1f;
                col = Color.Lerp(col, stone, Cover(gem * cell));
            }
            col.a = 1f;
            return col;
        }

        // Circuit Board and Cyber Circuit: glowing tracks running out from one great chip.
        private static Color Chip(ArtStyle s, Vector2 l, float cell)
        {
            var p = P(Mathf.Abs(l.x), Mathf.Abs(l.y));
            Color col = Color.Lerp(Color.Lerp(s.a, s.b, 0.16f), s.a * 0.65f, Mathf.Clamp01(l.magnitude * 0.8f));
            float mesh = Mathf.Min(Mathf.Abs(Wrap(l.x * 12f)), Mathf.Abs(Wrap(l.y * 12f))) / 12f;
            col = Color.Lerp(col, s.b, Cover((mesh - 0.002f) * cell) * 0.12f);
            const float chip = 0.33f, gap = 0.088f;
            float track = 9f, bright = 0f;
            for (int k = 0; k < 2; k++) // up and down, then left and right
            {
                float along = k == 0 ? p.y : p.x, across = k == 0 ? p.x : p.y;
                if (along < chip) continue;
                float bend = 0.10f * k, first = Mathf.Clamp(along - chip - 0.16f - bend, 0f, 0.16f), second = Mathf.Clamp(along - chip - 0.55f, 0f, 0.18f) * (k == 0 ? 1f : 0f);
                float lane = (across - first - second) / gap - 0.5f;
                int n = Mathf.RoundToInt(lane);
                if (n < -1 || n > 3) continue;
                n = Mathf.Max(0, n);
                float end = chip + (k == 0 ? 0.40f + 0.24f * ((n * 2 + 1) % 4) : 0.24f + 0.09f * ((n * 3 + 1) % 4));
                float off = Mathf.Abs(lane - n) * gap * (first > 0f && first < 0.16f || second > 0f && second < 0.18f ? 0.707f : 1f);
                float d = Mathf.Max(off - 0.012f, along - end), pad = P(lane - n, (along - end) / gap).magnitude * gap;
                d = Mathf.Min(d, Mathf.Abs(pad - 0.028f) - 0.010f);
                if (d >= track) continue;
                track = d;
                bright = Mathf.Exp(-Mathf.Abs(Frac((along - chip) * 1.1f - n * 0.31f) - 0.5f) * 9f); // a pulse caught on its way
            }
            col += s.b * (0.5f * Mathf.Exp(-Mathf.Max(0f, track) * 26f) * (0.45f + bright));
            col = Color.Lerp(col, Color.Lerp(s.b, s.c, 0.15f + 0.85f * bright), Cover(track * cell));
            for (int k = 0; k < Spares.Length; k++) // little parts round the edges
            {
                float d = EmojiArt.Box(p - Spares[k], k == 0 ? P(0.10f, 0.05f) : P(0.045f, 0.09f), 0.012f);
                col = Color.Lerp(col, s.a * 0.35f, Cover(d * cell));
                col = Color.Lerp(col, s.b, Cover((Mathf.Abs(d) - 0.006f) * cell) * 0.8f);
            }
            float box = EmojiArt.Box(l, P(chip, chip), 0.035f), pins = Mathf.Max(EmojiArt.Box(l, P(chip + 0.055f, chip + 0.055f), 0.01f), Mathf.Abs(Wrap((p.x > p.y ? p.y : p.x) / gap - 0.5f)) * gap - 0.018f);
            col += s.b * (0.55f * Mathf.Exp(-Mathf.Max(0f, box) * 7f));
            col = Color.Lerp(col, Color.Lerp(s.c, C(0xC8C8D0), 0.6f), Cover(pins * cell));
            col = Color.Lerp(col, Color.Lerp(s.a * 0.3f, C(0x20242C), 0.5f) * (1f + 0.5f * (l.y - l.x)), Cover(box * cell));
            col = Color.Lerp(col, s.b, Cover((Mathf.Abs(box + 0.045f) - 0.007f) * cell));
            float spade = SpadeShape((l - P(0f, 0.01f)) / 0.18f) * 0.18f;
            col += s.b * (0.55f * Mathf.Exp(-Mathf.Max(0f, spade) * 13f) * Cover(box * cell));
            return Color.Lerp(col, Color.Lerp(s.b, s.c, 0.75f), Cover(spade * cell));
        }

        private static readonly Vector2[] Spares = { new Vector2(0.70f, 1.12f), new Vector2(0.78f, 0.80f), new Vector2(0.10f, 1.14f) };

        // Laser Grid: down a long corridor of light.
        private static Color LaserHall(ArtStyle s, Vector2 l, float cell)
        {
            Vector2 m = l - P(0f, 0.06f);
            float wall = Mathf.Abs(m.x) / 0.72f, floor = Mathf.Abs(m.y), d = Mathf.Max(wall, floor) + 0.0001f, z = 1f / d;
            bool side = wall > floor;
            float across = side ? m.y / d : m.x / 0.72f / d;
            float ring = Mathf.Abs(Wrap(z * 2.2f)) / 2.2f * d * d, rail = Mathf.Abs(Wrap(across * 2.5f)) / 2.5f * d;
            float near = Mathf.Clamp01(d * 1.5f), line = Mathf.Min(ring, rail);
            Color col = Color.Lerp(s.a, s.b, 0.10f + 0.12f * near);
            int tz = Mathf.RoundToInt(z * 2.2f - 0.5f), ta = Mathf.RoundToInt(across * 2.5f - 0.5f);
            if (Hash(tz + (side ? 40 : 0) + (m.x > 0f ? 7 : 0), ta + (m.y > 0f ? 9 : 0)) > 0.8f) col = Color.Lerp(col, s.b, 0.30f * near); // a lit panel here and there
            col += s.b * (Mathf.Exp(-line * 30f / Mathf.Max(0.25f, near)) * 0.55f * (0.35f + near));
            col = Color.Lerp(col, Color.Lerp(s.b, s.c, 0.6f), Cover((line - 0.006f * near) * cell) * (0.4f + 0.6f * near));
            col = Color.Lerp(col, Color.Lerp(s.b, Color.white, 0.55f), Mathf.Exp(-d * 7.5f));
            col += s.b * (0.35f * Mathf.Exp(-d * 2.4f));
            Color hot = C(0xFF3AA8);
            foreach (var beam in Beams)
            {
                float b = Seg(l, P(beam.x, beam.y), P(beam.z, beam.w));
                col += hot * (0.5f * Mathf.Exp(-b * 24f));
                col = Color.Lerp(col, Color.Lerp(hot, Color.white, 0.75f), Cover((b - 0.007f) * cell));
            }
            return col;
        }

        private static readonly Vector4[] Beams = { new Vector4(-1f, 0.62f, 1f, -0.30f), new Vector4(-1f, -0.86f, 1f, 0.16f), new Vector4(-0.52f, 1.4f, 0.70f, -1.4f) };

        // Hex Shield: a dome of energy taking a hit.
        private static Color EnergyDome(ArtStyle s, Vector2 l, float cell)
        {
            const float R = 0.84f;
            Vector2 m = l - P(0f, 0.02f);
            float r = m.magnitude;
            Color col = Color.Lerp(s.b, s.a * 0.5f, Mathf.Clamp01(r * 0.75f));
            col += Sparkles(l * 2.4f, s.c, 0.28f, 0.06f, 0f) * 0.7f + s.c * (0.40f * Mathf.Exp(-Mathf.Abs(r - R) * 9f));
            if (r < R)
            {
                Vector2 n = m / R;
                float z = Mathf.Sqrt(Mathf.Max(0f, 1f - n.sqrMagnitude)), spread = Mathf.Acos(z) / Mathf.Max(0.001f, n.magnitude);
                Vector2 q = n * (spread * 4.2f);
                var step = P(1f, 1.732f);
                Vector2 h = step * 0.5f, g1 = Mod(q, step) - h, g2 = Mod(q - h, step) - h, g = g1.sqrMagnitude < g2.sqrMagnitude ? g1 : g2, id = q - g;
                float hex = Mathf.Max(Mathf.Abs(g.x) * 0.5f + Mathf.Abs(g.y) * 0.866f, Mathf.Abs(g.x)), hit = (n - P(-0.28f, 0.34f)).magnitude, hitCell = (id / (4.2f * Mathf.Max(1f, spread)) - P(-0.28f, 0.34f)).magnitude;
                float power = 0.10f + 0.5f * Mathf.Pow(1f - z, 1.6f) + 0.95f * Mathf.Exp(-hitCell * 3.6f) * (0.7f + 0.3f * Hash(Mathf.RoundToInt(id.x * 2f), Mathf.RoundToInt(id.y * 2f)));
                col = Color.Lerp(col, s.c, Mathf.Clamp01(power * 0.62f) * Smooth(0.5f, 0.40f, hex));
                col = Color.Lerp(col, Color.Lerp(s.c, Color.white, Mathf.Clamp01(1.1f - hit * 1.4f)), Cover((0.47f - hex) * cell / 5.2f * z) * (0.45f + 0.55f * Mathf.Clamp01(power)));
                col += Color.white * (0.85f * Mathf.Exp(-hit * hit * 60f) + 0.30f * Mathf.Exp(-Mathf.Abs(hit - 0.34f) * 26f) + 0.18f * Mathf.Exp(-Mathf.Abs(hit - 0.62f) * 26f));
            }
            return Color.Lerp(col, Color.Lerp(s.c, Color.white, 0.5f), Cover((Mathf.Abs(r - R) - 0.013f) * cell));
        }

        // Violet Dominion: a sheet of violet glass struck in the middle, light pouring through the cracks.
        private static Color BrokenPane(ArtStyle s, Vector2 l, float cell)
        {
            float w = Now * Mathf.PI * 2f;
            Vector2 m = BothEnds(l, cell, 2.6f) - (cell < 60f ? P(0f, 0.1f) : P(-0.10f, 0.16f));
            const int spokes = 13;
            float r = m.magnitude + 0.0001f, stretch = 2.1f;
            var q = P((Mathf.Atan2(m.y, m.x) / (Mathf.PI * 2f) + 0.5f) * spokes, Mathf.Log(r + 0.06f) * stretch); // small splinters in the middle, great ones outside
            int gx = Mathf.FloorToInt(q.x), gy = Mathf.FloorToInt(q.y), owner = 0;
            float f1 = 9f, f2 = 9f;
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int cx = gx + ox, cy = gy + oy, hx = ((cx % spokes) + spokes) % spokes;
                    float d = (q - P(cx + 0.15f + Hash(hx, cy) * 0.7f, cy + 0.15f + Hash(cy + 31, hx) * 0.7f)).magnitude;
                    if (d < f1) { f2 = f1; f1 = d; owner = hx * 31 + cy; } else if (d < f2) f2 = d;
                }
            float edge = (f2 - f1) * (r + 0.06f) / stretch, id = Hash(owner, 5), tilt = Hash(owner, 9) * 6.28f;
            Color col = Color.Lerp(s.a, s.b, 0.18f + 0.45f * id);
            float across = m.x * Mathf.Cos(tilt) + m.y * Mathf.Sin(tilt), sheen = 0.5f + 0.5f * Mathf.Sin(across * 5f + tilt * 3f + w); // each piece catches the light its own way
            col = Color.Lerp(col, Color.Lerp(s.b, s.c, 0.55f), Mathf.Pow(sheen, 4f) * 0.62f);
            float streak = Mathf.Abs(Wrap((m.x * 0.8f + m.y) * 0.9f + tilt * 0.12f)) - 0.05f;
            col = Color.Lerp(col, s.c, Cover(streak * cell) * 0.16f);
            float pour = 0.75f + 0.25f * Mathf.Sin(w - r * 4f);
            col += s.b * (Mathf.Exp(-edge * 24f) * 0.85f * pour);
            col = Color.Lerp(col, Color.Lerp(s.c, Color.white, 0.4f), Cover((edge - 0.008f) * cell) * (0.65f + 0.35f * pour));
            col += Color.Lerp(s.b, s.c, 0.6f) * (Mathf.Exp(-r * 4.5f) * (0.75f + 0.25f * Mathf.Sin(w)));
            return col;
        }

        // The All-Seeing: one great eye that looks about, and a crowd of small ones opening and closing in the dark round it.
        private static Color GreatEye(ArtStyle s, Vector2 l, float cell)
        {
            float w = Now * Mathf.PI * 2f;
            bool banner = cell < 60f;
            Vector2 m = BothEnds(l, cell, 2.6f) - (banner ? P(0f, 0.02f) : P(0f, 0.04f));
            float k = banner ? 0.80f : 0.92f, r = m.magnitude;
            Color col = Color.Lerp(s.b * 0.55f, s.a, Mathf.Clamp01(r * 0.75f));
            float cord = Mathf.Abs(Fbm(l * 2.6f + P(7f, 3f)) - 0.5f);                                             // veins in the dark, beating
            col += s.c * (Mathf.Exp(-cord * 42f) * (0.20f + 0.12f * Mathf.Sin(w * 2f - r * 5f)) * Mathf.Clamp01(1.5f - r * 0.7f));

            const float grid = 2.9f;                                                                              // the small eyes
            Vector2 g = l * grid;
            int gx = Mathf.FloorToInt(g.x), gy = Mathf.FloorToInt(g.y);
            var home = P((gx + 0.5f + (Hash(gx, gy + 7) - 0.5f) * 0.18f) / grid, (gy + 0.5f + (Hash(gx + 5, gy) - 0.5f) * 0.40f) / grid);
            Vector2 away = BothEnds(home, cell, 2.6f) - (banner ? P(0f, 0.02f) : P(0f, 0.04f));
            float clear = (P(away.x * 0.62f, away.y) / k).magnitude;
            if (clear > 0.80f)
            {
                float open = Smooth(-0.55f, 0.1f, Mathf.Sin(w + Hash(gx + 3, gy + 11) * 6.28f)) * (banner && Mathf.Abs(home.x) < 1.5f ? 0f : 1f), size = 0.105f + 0.035f * Hash(gx + 9, gy);
                Vector2 e = EmojiArt.Rotate(l - home, (Hash(gx, gy) - 0.5f) * 46f) / size;
                float lid = Mathf.Abs(e.y) - 0.52f * open * Mathf.Max(0f, 1f - e.x * e.x), er = P(e.x - 0.18f * Mathf.Sin(w), e.y).magnitude;
                col += s.c * (0.30f * open * Mathf.Exp(-Mathf.Max(0f, lid) * 3.2f) * Mathf.Clamp01(1.6f - Mathf.Abs(e.x)));
                if (Mathf.Abs(e.x) < 1f)
                {
                    float on = Cover(lid * size * cell) * Mathf.Clamp01(open * 4f);
                    Color ball = Color.Lerp(new Color(0.96f, 0.86f, 0.78f), s.c * 0.55f, Mathf.Clamp01(Mathf.Abs(e.x) * 0.9f));
                    ball = Color.Lerp(ball, Color.Lerp(s.c, new Color(1f, 0.6f, 0.2f), Mathf.Clamp01(0.7f - er * 2f)), Cover((er - 0.40f) * size * cell));
                    ball = Color.Lerp(ball, s.a, Cover((P((e.x - 0.18f * Mathf.Sin(w)) * 2.8f, e.y).magnitude - 0.36f) * size * cell));
                    col = Color.Lerp(col, ball, on);
                }
            }

            Vector2 q = m / k;                                                                                    // the great one
            float wide = 0.50f + 0.035f * Mathf.Sin(w * 2f), across = Mathf.Clamp01(1f - q.x * q.x / 0.86f), upper = wide * Mathf.Pow(across, 0.78f), lower = wide * 0.80f * Mathf.Pow(across, 0.92f);
            float edge = (q.y > 0f ? q.y - upper : -q.y - lower) + Mathf.Max(0f, Mathf.Abs(q.x) - 0.90f) * 1.6f, turn = Mathf.Atan2(q.y, q.x * 0.72f);
            float spike = Mathf.Abs(Frac(turn * 26f / (Mathf.PI * 2f)) - 0.5f) * 2f, tall = 0.17f + 0.10f * Hash(Mathf.FloorToInt(turn * 26f / (Mathf.PI * 2f)) + 40, 3) + 0.03f * Mathf.Sin(w + turn * 5f);
            float past = edge / tall;
            col += s.c * (0.55f * Mathf.Exp(-Mathf.Max(0f, edge) * 4.2f) * (0.8f + 0.2f * Mathf.Sin(w)));
            if (past > -0.4f && past < 1f)                                                                       // black thorns for lashes, their edges burning
            {
                float thorn = (spike - (1f - past) * 0.80f) * 0.12f;
                col = Color.Lerp(col, s.c, Cover((thorn - 0.012f) * cell) * 0.75f);
                col = Color.Lerp(col, s.a * 0.9f, Cover(thorn * cell));
            }
            col = Color.Lerp(col, s.a * 0.6f, Cover((edge - 0.055f) * k * cell));
            col = Color.Lerp(col, s.c, Cover((Mathf.Abs(edge - 0.050f) - 0.008f) * k * cell) * 0.9f);
            float inside = Cover(edge * k * cell);
            if (inside <= 0f) return col;
            float shade = Mathf.Clamp01(1f + edge * 5.5f), thread = Mathf.Abs(Fbm(P(turn * 3.2f, r * 2.2f) + P(20f, 4f)) - 0.5f);
            Color white = Color.Lerp(new Color(0.98f, 0.90f, 0.82f), s.c * 0.42f, Mathf.Clamp01(shade * 0.85f + Mathf.Abs(q.x) * 0.35f));
            white = Color.Lerp(white, s.c * 0.72f, Mathf.Clamp01(1f - thread * 26f) * Mathf.Clamp01(Mathf.Abs(q.x) * 1.7f - 0.45f));
            Vector2 i = q - P(0.15f * Mathf.Sin(w) + 0.03f * Mathf.Sin(w * 3f), 0.02f + 0.025f * Mathf.Cos(w));
            float d = i.magnitude, ray = Mathf.Atan2(i.y, i.x), fibre = Fbm(P(Mathf.Cos(ray), Mathf.Sin(ray)) * 7f + P(d * 1.6f + 30f, 12f));
            Color iris = Color.Lerp(new Color(1f, 0.80f, 0.30f), s.c, Smooth(0.10f, 0.26f, d + (fibre - 0.5f) * 0.12f));
            iris = Color.Lerp(iris, s.b * 0.7f, Smooth(0.27f, 0.41f, d)) * (0.55f + 0.95f * fibre);
            white = Color.Lerp(white, s.a, Cover((d - 0.425f) * k * cell));
            white = Color.Lerp(white, iris, Cover((d - 0.40f) * k * cell));
            float slit = P(i.x * (4.4f - 0.9f * Mathf.Cos(w)), i.y).magnitude - 0.335f;                             // the pupil narrows and widens
            white += new Color(1f, 0.6f, 0.2f) * (0.45f * Mathf.Exp(-Mathf.Max(0f, slit) * 9f) * Cover((d - 0.40f) * k * cell));
            white = Color.Lerp(white, new Color(0.02f, 0f, 0.01f), Cover(slit * k * cell / 3f));
            white *= 1f - 0.55f * Mathf.Clamp01(1f - (upper - q.y) * 5f);                                         // the lid throws a shadow
            white = Color.Lerp(white, Color.white, Cover((P(i.x + 0.15f, (i.y - 0.17f) * 1.3f).magnitude - 0.055f) * k * cell) * 0.95f);
            white = Color.Lerp(white, Color.white, Cover((P(i.x - 0.13f, i.y + 0.17f).magnitude - 0.024f) * k * cell) * 0.7f);
            white.a = 1f;
            return Color.Lerp(col, white, inside);
        }

        // Pot of Gold: the end of the rainbow.
        private static Color GoldPot(ArtStyle s, Vector2 l, float cell)
        {
            float w = Now * Mathf.PI * 2f;
            Color col = Color.Lerp(C(0xBFF0E0), C(0x3C9ACB), Mathf.Clamp01((l.y + 0.5f) / 1.7f));
            col = Color.Lerp(col, Color.white, 0.8f * Smooth(0.5f, 0.72f, Fbm(P(l.x * 1.4f, l.y * 2.6f) + P(4f, 8f) + LoopCircle(0.1f))));
            float bow = ((l - P(0.72f, -0.62f)).magnitude - 0.86f) / 0.46f;
            if (bow > 0f && bow < 1f) col = Color.Lerp(col, Color.HSVToRGB(0.78f * (1f - bow), 0.72f, 1f), 0.85f * Mathf.Clamp01(Mathf.Min(bow, 1f - bow) * 10f));
            float hill = l.y + 0.62f - 0.10f * Mathf.Sin(l.x * 2.4f + 0.6f);
            col = Color.Lerp(col, Color.Lerp(s.b, s.a, Mathf.Clamp01(-hill * 1.3f + 0.3f * Noise(l * 26f))), Cover(hill * cell));
            foreach (var leaf in Leaves)
            {
                Vector2 q = EmojiArt.Rotate(l - P(leaf.x, leaf.y), leaf.z * 90f) / 0.12f;
                if (q.sqrMagnitude > 2f) continue;
                float a = Mathf.Atan2(q.y, q.x), turn = Mathf.Abs(Wrap(a / (Mathf.PI * 0.5f))) * Mathf.PI * 0.5f;
                float d = q.magnitude - (0.95f - 0.12f * Mathf.Exp(-turn * 9f)) * Mathf.Pow(Mathf.Clamp01(Mathf.Sin(Mathf.Clamp(turn * 2f, 0f, Mathf.PI * 0.5f) + 1.15f)), 1f) * (1f - 0.75f * Smooth(0.60f, 0.785f, turn));
                col = Color.Lerp(col, Color.Lerp(s.b, C(0xB8FF9A), 0.35f + 0.3f * q.y), Cover(d * 0.12f * cell));
            }
            Vector2 m = l - P(-0.08f, -0.42f);
            for (int k = 0; k < 14; k++) // a heap of coins
            {
                Vector2 at = P(-0.36f + 0.115f * (k % 7) + (k > 6 ? 0.055f : 0f), 0.30f + (k > 6 ? 0.10f : 0f) + 0.11f * Mathf.Cos((k % 7 - 3) * 0.45f));
                float d = Ellipse(m - at, P(0.105f, 0.075f));
                if (d > 0.03f) continue;
                col = Color.Lerp(col, C(0x9A5A08), Cover((d - 0.012f) * cell));
                Color coin = Color.Lerp(C(0xE89A18), C(0xFFF0A0), Mathf.Clamp01(0.55f + (m - at).y * 6f - (m - at).x * 3f + 0.25f * Mathf.Sin(w + k * 2f)));
                col = Color.Lerp(col, coin, Cover(d * cell));
                col = Color.Lerp(col, C(0xB87410), Cover((Mathf.Abs(d + 0.026f) - 0.005f) * cell) * 0.7f);
            }
            float pot = Mathf.Max(Ellipse(m - P(0f, -0.06f), P(0.50f, 0.42f)), m.y - 0.27f), lip = EmojiArt.Box(m - P(0f, 0.27f), P(0.47f, 0.055f), 0.05f);
            float legs = Mathf.Min((m - P(-0.27f, -0.42f)).magnitude, (m - P(0.27f, -0.42f)).magnitude) - 0.07f;
            Color iron = Color.Lerp(C(0x4A5262), C(0x10131A), Mathf.Clamp01(0.45f + m.x * 0.9f - m.y * 0.5f));
            iron = Color.Lerp(iron, C(0xC8D8F0), 0.75f * Mathf.Exp(-Mathf.Pow((m.x + 0.27f) * 9f, 2f) - Mathf.Pow((m.y - 0.02f) * 4.5f, 2f)));
            col = Color.Lerp(col, C(0x10131A), Cover(legs * cell));
            col = Color.Lerp(col, iron, Cover(pot * cell));
            col = Color.Lerp(col, Color.Lerp(iron, C(0x788498), 0.35f), Cover(lip * cell));
            return col + C(0xFFF6C8) * ((Mathf.Exp(-Mathf.Abs(m.x + 0.12f) * 40f - Mathf.Abs(m.y - 0.47f) * 9f) + Mathf.Exp(-Mathf.Abs(m.y - 0.47f) * 40f - Mathf.Abs(m.x + 0.12f) * 9f)) * (0.6f + 0.4f * Mathf.Sin(w)))
                       + Sparkles(l * 2.6f, C(0xFFF0A0), 0.25f, 0.08f, Now) * Smooth(0.9f, 0.3f, m.magnitude);
        }

        private static readonly Vector3[] Leaves = { new Vector3(-0.66f, -0.86f, 0.1f), new Vector3(0.62f, -0.94f, 0.5f), new Vector3(0.28f, -1.12f, 0.25f), new Vector3(-0.26f, -1.14f, 0.7f), new Vector3(0.74f, -0.66f, 0.8f) };

        // Egg Hunt: one splendid painted egg in the spring grass, with smaller ones hidden round it.
        private static Color PaintedEgg(ArtStyle s, Vector2 l, float cell)
        {
            float w = Now * Mathf.PI * 2f;
            Color col = Color.Lerp(C(0xFFF6D8), s.c, Mathf.Clamp01((l.y + 0.4f) / 1.7f));
            float ray = Mathf.Sin(Mathf.Atan2(l.y + 0.1f, l.x) * 14f + w);
            col = Color.Lerp(col, Color.white, Mathf.Clamp01(0.5f + ray * 5f) * 0.22f * Mathf.Exp(-l.magnitude * 0.5f));
            for (int k = 0; k < 5; k++)
            {
                bool main = k == 2;
                int order = k < 2 ? k : main ? 2 : k;
                var at = order == 0 ? P(-0.58f, -0.54f) : order == 1 ? P(0.60f, -0.50f) : order == 2 ? P(0f, -0.02f) : order == 3 ? P(-0.36f, -0.92f) : P(0.40f, -0.94f);
                float size = main ? 0.62f : 0.27f;
                Vector2 q = EmojiArt.Rotate(l - at, main ? 4f * Mathf.Sin(w) : (order - 2) * 14f) / size;
                float squeeze = 1f - 0.17f * Mathf.Clamp(q.y, -1f, 1f), d = (P(q.x / (0.76f * squeeze), q.y).magnitude - 1f) * 0.76f;
                Color ground = EggColours[order], trim = EggColours[(order + 2) % 5], other = EggColours[(order + 3) % 5];
                float bend = q.y + 0.10f * q.x * q.x, x = q.x / Mathf.Sqrt(Mathf.Max(0.12f, 1f - Mathf.Min(0.95f, q.x * q.x * 1.2f)));
                Color shell = ground;
                float px = 1f / (size * cell);
                shell = Color.Lerp(shell, trim, Cover((Mathf.Abs(bend) - 0.21f) / px));
                shell = Color.Lerp(shell, Color.white, Cover((Mathf.Abs(bend - 0.13f * (Mathf.Abs(Wrap(x * 2.2f)) * 4f - 1f)) - 0.045f) / px));
                shell = Color.Lerp(shell, Color.white, Cover((Mathf.Abs(Mathf.Abs(bend) - 0.25f) - 0.022f) / px));
                shell = Color.Lerp(shell, other, Cover((P(Wrap(x * 2.6f) / 2.6f, Mathf.Abs(bend) - 0.40f).magnitude - 0.072f) / px));
                shell = Color.Lerp(shell, trim, Cover((Mathf.Abs(Mathf.Abs(bend) - 0.58f - 0.035f * Mathf.Sin(x * 15f)) - 0.028f) / px));
                shell = Color.Lerp(shell, other, Cover((0.74f - Mathf.Abs(bend)) / px) * 0.9f);
                shell = Color.Lerp(shell, shell * 0.55f, Mathf.Clamp01(0.75f * (q.x * 0.7f - q.y * 0.55f + 0.1f)));
                shell = Color.Lerp(shell, Color.white, 0.8f * Mathf.Exp(-Mathf.Pow((q.x + 0.28f) * 5.5f, 2f) - Mathf.Pow((q.y - 0.48f) * 3.4f, 2f)));
                col = Color.Lerp(col, C(0x2A6A3A), Smooth(0.16f, 0f, d) * 0.25f);
                col = Color.Lerp(col, shell, Cover(d / px));
                if (main || k == 1) // grass in front of the eggs behind
                {
                    for (int g = 0; g < 2; g++)
                    {
                        float gx = l.x * (9f + 2f * g) + g * 0.4f, tall = 0.30f + 0.16f * Hash(Mathf.FloorToInt(gx), g + (main ? 5 : 2)), y = l.y + (main ? 1.02f : 0.78f) + 0.14f * g;
                        float blade = Mathf.Abs(Frac(gx + 0.25f * y * (Hash(Mathf.FloorToInt(gx), 8) - 0.5f)) - 0.5f) - 0.5f * Mathf.Clamp01(1f - y / tall);
                        if (y < tall) col = Color.Lerp(col, Color.Lerp(C(0x2E8A3E), C(0x9ADF5A), Mathf.Clamp01(y / tall) * 0.8f + 0.2f * g), y < 0f ? 1f : Cover(blade / (9f + 2f * g) * cell));
                    }
                }
            }
            return col + Sparkles(l * 2.2f, Color.white, 0.22f, 0.08f, Now) * 0.8f;
        }

        private static readonly Color[] EggColours = { new Color(1f, 0.82f, 0.42f), new Color(0.62f, 0.90f, 0.78f), new Color(0.98f, 0.56f, 0.72f), new Color(0.56f, 0.80f, 0.98f), new Color(0.78f, 0.66f, 0.96f) };

        // Ice Lolly: a big striped lolly with a bite out of it, melting by the sea.
        private static Color BigLolly(ArtStyle s, Vector2 l, float cell)
        {
            float w = Now * Mathf.PI * 2f;
            const float sea = -0.30f;
            Color col = Color.Lerp(C(0xFFF3C0), C(0x4CC4F0), Mathf.Clamp01((l.y - sea) / 1.1f));
            Vector2 sun = l - P(0.52f, 0.86f);
            float a = Mathf.Atan2(sun.y, sun.x), r = sun.magnitude;
            col = Color.Lerp(col, Color.white, 0.35f * Mathf.Clamp01(0.5f + 4f * Mathf.Sin(a * 12f + w)) * Mathf.Exp(-r * 1.1f));
            col = Color.Lerp(col, Color.Lerp(C(0xFFF8C0), C(0xFFC830), r * 3f), Cover((r - 0.25f) * cell));
            float swell = l.y - sea - 0.02f * Mathf.Sin(l.x * 7f + w);
            Color water = Color.Lerp(s.b, s.a, Mathf.Clamp01(-swell * 1.6f));
            water += Color.white * (0.55f * Smooth(0.82f, 1f, Mathf.Sin(l.x * 9f + 3f * Mathf.Sin(l.y * 13f) + w) * Mathf.Sin(l.y * 34f + 2f * Mathf.Sin(l.x * 5f - w))));
            col = Color.Lerp(col, water, Cover(swell * cell));
            float beach = l.y + 0.92f - 0.05f * Mathf.Sin(l.x * 3f + 0.8f) - 0.03f * Mathf.Sin(w);
            col = Color.Lerp(col, Color.white, Cover((beach - 0.05f) * cell) * 0.85f);
            col = Color.Lerp(col, Color.Lerp(C(0xFFE3A6), C(0xE8B868), Mathf.Clamp01(-beach + 0.3f * Noise(l * 40f))), Cover(beach * cell));
            Vector2 m = EmojiArt.Rotate(l - P(-0.04f, 0.02f), -9f);
            float stick = EmojiArt.Box(m - P(0f, -0.78f), P(0.065f, 0.24f), 0.06f);
            col = Color.Lerp(col, Color.Lerp(C(0xF0CE92), C(0xB88448), Mathf.Clamp01(0.5f + m.x * 7f)), Cover(stick * cell));
            float ice = Mathf.Max(Mathf.Abs(m.x) - 0.36f, m.y > 0.30f ? (m - P(0f, 0.30f)).magnitude - 0.36f : -1f);
            ice = Mathf.Max(ice, -m.y - 0.56f - 0.055f * Mathf.Sin(m.x * 17f + 1f));
            float drop = Frac(Now + 0.3f), dy = -0.62f - 0.34f * drop * drop;
            float bite = Mathf.Min((m - P(0.40f, 0.60f)).magnitude - 0.15f, Mathf.Min((m - P(0.24f, 0.70f)).magnitude - 0.13f, (m - P(0.42f, 0.42f)).magnitude - 0.10f));
            ice = Mathf.Max(ice, -bite);
            float drip = P((m.x + 0.20f) / 1f, (m.y - dy) * 0.75f).magnitude - 0.032f * (1f - 0.5f * drop);
            Color fruit = Color.Lerp(C(0xFF4E7E), C(0xFFA02E), Smooth(-0.20f, -0.12f, m.y + 0.02f * Mathf.Sin(m.x * 20f)));
            fruit = Color.Lerp(fruit, C(0xFFE14A), Smooth(0.16f, 0.24f, m.y + 0.02f * Mathf.Sin(m.x * 20f + 2f)));
            fruit = Color.Lerp(fruit, fruit * 0.72f, Smooth(0.05f, 0.02f, Mathf.Abs(Mathf.Abs(m.x) - 0.13f)) * Smooth(0.45f, 0.36f, Mathf.Abs(m.y - 0.02f)) * 0.7f); // the two grooves
            fruit = Color.Lerp(fruit, Color.white, 0.6f * Smooth(0.03f, 0.015f, Mathf.Abs(m.x + 0.275f)) * Smooth(0.42f, 0.30f, Mathf.Abs(m.y - 0.05f)));
            fruit = Color.Lerp(fruit, fruit * 0.75f, Smooth(-0.07f, 0f, ice) * 0.8f);
            fruit = Color.Lerp(fruit, C(0xFFFBEA), Smooth(0.07f, 0.03f, bite) * 0.7f); // the icy inside of the bite
            col = Color.Lerp(col, C(0x0A4A6A), Smooth(0.08f, 0f, ice) * 0.22f);
            col = Color.Lerp(col, C(0xFF4E7E), Cover(drip * cell) * (1f - 0.5f * drop));
            return Color.Lerp(col, fruit, Cover(ice * cell));
        }

        // Sunset (banner): the sun going down into the sea, with palms at one end.
        private static Color SeaSunset(ArtStyle s, Vector2 l, float cell)
        {
            const float sea = -0.32f;
            Color col = Color.Lerp(Color.Lerp(s.c, s.a, 0.35f), s.b * 0.75f, Mathf.Clamp01((l.y - sea) / 1.5f + 0.05f * Mathf.Abs(l.x)));
            col = Color.Lerp(col, Color.Lerp(s.b, s.c, 0.55f), 0.65f * Smooth(0.52f, 0.7f, Fbm(P(l.x * 0.9f, l.y * 5f) + P(2f, 5f))));
            Vector2 sun = l - P(2.3f, sea + 0.12f);
            float r = sun.magnitude;
            col += s.a * (0.55f * Mathf.Exp(-r * 1.6f));
            col = Color.Lerp(col, Color.Lerp(Color.white, s.c, 0.6f), Cover((r - 0.42f) * cell));
            if (l.y < sea)
            {
                Color water = Color.Lerp(s.b, C(0x3A1450), Mathf.Clamp01((sea - l.y) * 1.3f));
                float glint = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(l.y * 60f + 6f * Fbm(l * 3f)), 2f);
                col = water + Color.Lerp(s.a, s.c, 0.5f) * (glint * (0.75f * Mathf.Exp(-Mathf.Abs(sun.x) * 1.9f) + 0.10f));
            }
            for (int k = 0; k < 2; k++) // palms
            {
                Vector2 q = l - P(-3.35f + 0.75f * k, 0.30f - 0.20f * k);
                float trunk = EmojiArt.Segment(P(q.x + 0.10f * q.y * q.y, q.y), P(0f, 0f), P(0f, -1.6f)) - 0.045f, d = trunk;
                for (int f = 0; f < 7; f++)
                {
                    float a = Mathf.PI * (-0.12f + 1.24f * f / 6f);
                    Vector2 tip = P(Mathf.Cos(a) * 0.62f, Mathf.Sin(a) * 0.42f - 0.12f), mid = P(Mathf.Cos(a) * 0.36f, Mathf.Sin(a) * 0.42f + 0.04f);
                    d = Mathf.Min(d, Mathf.Min(EmojiArt.Segment(q, P(0f, 0f), mid) - 0.045f, EmojiArt.Segment(q, mid, tip) - 0.05f * Mathf.Clamp01((q - tip).magnitude * 3f)));
                }
                col = Color.Lerp(col, C(0x240A26), Cover(d * cell));
            }
            return Color.Lerp(col, C(0x240A26), Cover((l.y + 1.02f + 0.10f * Mathf.Abs(l.x + 3f) - 0.14f) * cell));
        }

        // Ocean (banner): sunlight slanting down through the water, with fish and bubbles.
        private static Color UnderSea(ArtStyle s, Vector2 l, float cell)
        {
            Color col = Color.Lerp(C(0x0C2A66), s.a, Mathf.Clamp01(0.5f + l.y * 0.55f));
            float net = Mathf.Abs(Mathf.Sin(l.x * 3f + 3f * Fbm(l * 1.4f)) * Mathf.Sin(l.y * 4f + l.x + 3f * Fbm(l * 1.5f + P(5f, 5f))));
            col += s.c * (0.30f * Smooth(0.2f, 0f, net) * Mathf.Clamp01(l.y + 0.3f));
            float shaft = l.x + l.y * 0.7f;
            col += s.c * (0.22f * Smooth(0.45f, 0.8f, Fbm(P(shaft * 1.7f, 3f))) * Mathf.Clamp01(0.75f + l.y * 0.6f));
            for (int k = 0; k < Shoal.Length; k++)
            {
                Vector3 f = Shoal[k];
                float size = Mathf.Abs(f.z), way = Mathf.Sign(f.z);
                Vector2 q = P((l.x - f.x) * way, l.y - f.y) / size;
                if (Mathf.Abs(q.x) > 1.4f || Mathf.Abs(q.y) > 0.8f) continue;
                float body = Ellipse(q, P(0.62f, 0.28f)), tail = Mathf.Max(Mathf.Abs(q.y) - (-0.45f - q.x) * 0.75f, -0.95f - q.x);
                float fin = Mathf.Max(Mathf.Abs(q.x + 0.05f) - (0.42f - Mathf.Abs(q.y)) * 0.8f, -0.42f + Mathf.Abs(q.y));
                Color scale = Color.Lerp(k % 2 == 0 ? C(0xFF9A3A) : C(0xFFD84A), Color.white, Cover((Mathf.Abs(q.x - 0.18f) - 0.07f) * size * cell));
                col = Color.Lerp(col, scale * (0.85f + 0.4f * q.y), Cover(Mathf.Min(body, Mathf.Min(tail, fin)) * size * cell));
                col = Color.Lerp(col, C(0x101830), Cover(((q - P(0.40f, 0.06f)).magnitude - 0.055f) * size * cell));
            }
            foreach (var b in Fizz)
            {
                float d = (l - P(b.x, b.y)).magnitude;
                col = Color.Lerp(col, s.c, Cover((Mathf.Abs(d - b.z) - 0.012f) * cell) * 0.8f + Cover(((l - P(b.x - b.z * 0.35f, b.y + b.z * 0.35f)).magnitude - b.z * 0.2f) * cell) * 0.8f);
            }
            float bed = l.y + 0.92f - 0.10f * Mathf.Sin(l.x * 1.7f);
            col = Color.Lerp(col, C(0x0A1E4A), Cover(bed * cell) * 0.85f);
            for (int k = 0; k < 2; k++) // weed at each end
            {
                float x = (Mathf.Abs(l.x) - 3.5f + 0.4f * k) + 0.09f * Mathf.Sin(l.y * 5f + k * 2f), tall = 0.2f - 0.35f * k;
                col = Color.Lerp(col, Color.Lerp(C(0x0E6A5A), C(0x2EC48A), 0.5f + 0.5f * l.y), Cover(Mathf.Max(Mathf.Abs(x) - 0.08f * Mathf.Clamp01((tall - l.y) * 2f), l.y - tall) * cell));
            }
            return col;
        }

        private static readonly Vector3[] Shoal = { new Vector3(-2.6f, 0.30f, 0.42f), new Vector3(-3.15f, -0.18f, 0.30f), new Vector3(2.7f, 0.05f, -0.46f), new Vector3(3.3f, 0.52f, -0.28f), new Vector3(2.1f, -0.55f, -0.25f) };
        private static readonly Vector3[] Fizz = { new Vector3(-1.9f, 0.55f, 0.09f), new Vector3(-1.75f, 0.25f, 0.06f), new Vector3(1.75f, 0.45f, 0.08f), new Vector3(1.6f, 0.15f, 0.05f), new Vector3(-3.7f, 0.55f, 0.07f), new Vector3(3.75f, -0.1f, 0.08f) };

        // Forest (banner): misty pine ridges with the morning sun behind them.
        private static Color PineRidge(ArtStyle s, Vector2 l, float cell)
        {
            Color col = Color.Lerp(s.c, s.a, Mathf.Clamp01(0.35f + l.y * 0.6f));
            Vector2 sun = l - P(-2.4f, 0.35f);
            col += Color.white * (0.55f * Mathf.Exp(-sun.magnitude * 1.7f));
            float ray = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(sun.y, sun.x) * 16f), 3f);
            for (int k = 0; k < 4; k++)
            {
                float wide = 5.2f - 0.95f * k, ground = 0.10f - 0.32f * k + 0.24f * (Fbm(P(l.x * 0.7f + k * 5f, k)) - 0.5f) * 2f, x = l.x * wide + k * 0.4f + 40f, d = l.y - ground;
                for (int side = -1; side <= 1; side++)
                {
                    int tree = Mathf.FloorToInt(x) + side;
                    float tall = 0.32f + 0.10f * k + 0.24f * Hash(tree, k), tx = (x - tree - 0.5f) / wide, climb = Mathf.Clamp01((l.y - ground + 0.05f) / tall);
                    d = Mathf.Min(d, Mathf.Max(Mathf.Abs(tx) - tall * 0.26f * (1f - climb) * (1.25f - 0.55f * Frac(climb * 5f)), l.y - ground - tall));
                }
                Color wood = Color.Lerp(Color.Lerp(s.a, s.c, 0.35f), s.b * 0.55f, 0.25f + 0.25f * k);
                col = Color.Lerp(col, Color.Lerp(wood, s.c, 0.28f * Mathf.Clamp01((ground - l.y) * 2.5f) * (1f - k * 0.3f)), Cover(d * cell));
                col += Color.white * (ray * 0.05f * Mathf.Exp(-sun.magnitude * 0.7f));
            }
            return col;
        }

        // Neon Pulse (banner): glowing glass tubes with light racing along them.
        private static Color NeonTubes(ArtStyle s, Vector2 l, float cell)
        {
            var p = P(Mathf.Abs(l.x), Mathf.Abs(l.y));
            float brick = Mathf.Min(Mathf.Abs(Wrap(l.y * 5f)) / 5f, Mathf.Abs(Wrap(l.x * 2.2f + 0.5f * (Mathf.RoundToInt(l.y * 5f + 0.5f) & 1))) / 2.2f);
            Color col = Color.Lerp(s.a * 0.6f, s.a * 1.5f, Smooth(0f, 0.03f, brick) * (0.7f + 0.3f * Noise(l * 9f)));
            for (int k = 0; k < 3; k++)
            {
                float at = 0.76f - 0.17f * k, turn = 3.15f - 0.34f * k; // each tube runs along the edge, then folds in to a point at the end
                float d = Mathf.Min(p.x < turn ? Mathf.Abs(p.y - at) : 9f, Seg(p, P(turn, at), P(turn + at * 0.9f, 0f))), along = p.x + (1f - p.y);
                Color c = k == 1 ? s.c : s.b;
                float run = Mathf.Pow(0.5f + 0.5f * Mathf.Cos((along * 0.42f - Now + k * 0.33f) * Mathf.PI * 2f), 5f), power = 0.55f + 0.75f * run;
                col += c * (Mathf.Exp(-d * 9f) * 0.42f * power);
                col = Color.Lerp(col, Color.Lerp(c, Color.white, 0.25f + 0.65f * run), Cover((d - 0.026f) * cell));
            }
            return col;
        }

        // Gold Confetti (banner): curls and squares of gold tumbling down.
        private static Color Confetti(ArtStyle s, Vector2 l, float cell)
        {
            float w = Now * Mathf.PI * 2f;
            Color col = Color.Lerp(s.a, s.b, Mathf.Clamp01(0.5f + 0.45f * l.y));
            col += s.c * (0.20f * Mathf.Exp(-Mathf.Pow(Mathf.Abs(l.x) - 2.8f, 2f) * 0.9f));
            for (int k = 0; k < 3; k++)
            {
                float across = 2.6f - 0.55f * k, x = l.x * across + k * 0.37f + 30f;
                int column = Mathf.FloorToInt(x);
                float y = l.y * across * 0.6f + Now + Hash(column, k + 6) * 3f, h = Hash(column, k + 50);
                if (h < 0.15f) continue;
                Vector2 q = EmojiArt.Rotate(P(Frac(x) - 0.5f + 0.12f * Mathf.Sin(w + column), (Frac(y) - 0.5f) / 0.6f), 360f * h + (column % 2 == 0 ? 40f : -40f) * Mathf.Sin(w + column));
                float turn = Mathf.Cos(w * (column % 3 == 0 ? 2f : 1f) + column * 2f), d;
                if (h > 0.6f) d = Mathf.Abs(q.y - 0.10f * Mathf.Sin(q.x * 15f)) - 0.035f + Mathf.Max(0f, Mathf.Abs(q.x) - 0.34f); // a curl
                else d = Mathf.Max(Mathf.Abs(q.x) - 0.15f * Mathf.Max(0.15f, Mathf.Abs(turn)), Mathf.Abs(q.y) - 0.12f);
                Color leaf = Color.Lerp(s.c * 0.6f, Color.Lerp(s.c, Color.white, 0.6f), 0.5f + 0.5f * (h > 0.6f ? Mathf.Sin(q.x * 15f + w) : turn));
                col = Color.Lerp(col, leaf, Cover(d / across * cell) * (0.55f + 0.225f * k));
            }
            return col + Sparkles(l * 2f, s.c, 0.3f, 0.09f, Now);
        }

        // Sparkler (banner): one burning at each end.
        private static Color Sparklers(ArtStyle s, Vector2 l, float cell)
        {
            Vector2 m = P(Mathf.Abs(l.x) - 2.75f, l.y - 0.18f);
            Color col = Color.Lerp(s.b, s.a * 0.7f, Mathf.Clamp01(m.magnitude * 0.6f));
            float wire = EmojiArt.Segment(m, P(0f, 0f), P(0.42f, -1.5f)) - 0.022f;
            col = Color.Lerp(col, C(0x9A8A78), Cover(wire * cell));
            float r = m.magnitude, a = Mathf.Atan2(m.y, m.x) / (Mathf.PI * 2f) + 0.5f;
            col += s.c * (0.6f * Mathf.Exp(-r * 2.4f));
            for (int k = 0; k < 3; k++)
            {
                float count = 19f + 6f * k, turn = a * count + k * 0.4f;
                int n = Mathf.FloorToInt(Mathf.Repeat(turn, count));
                float f = Frac(Now * 2f + Hash(n, k + 11)), reach = 0.45f + 0.75f * Hash(n, k + 23), off = Mathf.Abs(Wrap(turn - 0.5f)) / count * Mathf.PI * 2f * r, head = reach * (1f - (1f - f) * (1f - f));
                float ray = r < head ? Mathf.Exp(-off * 80f) * Mathf.Pow(Mathf.Clamp01(r / Mathf.Max(0.01f, head)), 2f) : 0f;
                float star = Mathf.Exp(-Mathf.Abs(r - head) * 38f - off * 38f);
                col += Color.Lerp(s.c, C(0xFFF6D8), 0.6f) * ((ray + 1.4f * star) * (1f - f) * 1.1f);
            }
            return Color.Lerp(col, C(0xFFFFF0), Mathf.Exp(-r * 9f));
        }

        // Cobweb Night (banner): webs in the corners, a hanging spider and a moon behind bare hills.
        private static Color Cobwebs(ArtStyle s, Vector2 l, float cell)
        {
            Color col = Color.Lerp(C(0x4A2468), s.a, Mathf.Clamp01(0.45f + 0.5f * l.y));
            col = Color.Lerp(col, C(0x6A3A80), 0.4f * Smooth(0.5f, 0.75f, Fbm(P(l.x * 0.8f, l.y * 3f))));
            Vector2 moon = l - P(1.75f, 0.12f);
            col += s.b * (0.35f * Mathf.Exp(-Mathf.Max(0f, moon.magnitude - 0.55f) * 2.6f));
            col = Color.Lerp(col, Color.Lerp(C(0xFFE0A0), s.b, Smooth(0.42f, 0.8f, Fbm(moon * 3f + P(3f, 3f)))), Cover((moon.magnitude - 0.55f) * cell));
            float hill = l.y + 0.72f - 0.16f * Mathf.Sin(l.x * 1.3f) - 0.05f * Mathf.Abs(Wrap(l.x * 2.1f));
            col = Color.Lerp(col, C(0x0E0618), Cover(hill * cell));
            for (int k = 0; k < 2; k++)
            {
                Vector2 q = k == 0 ? P(l.x + 4.25f, 1.02f - l.y) : P(4.25f - l.x, 1.02f - l.y);
                float r = q.magnitude, a = Mathf.Atan2(q.y, q.x) / (Mathf.PI * 0.5f) * 5f;
                if (r > 2.3f) continue;
                float sag = r * (1f + 0.10f * Mathf.Sin(Frac(a) * Mathf.PI)), ring = Mathf.Abs(Wrap(Mathf.Sqrt(sag) * 4.2f)) / 4.2f * 2f * Mathf.Sqrt(r), spoke = Mathf.Abs(Wrap(a)) / 5f * Mathf.PI * 0.5f * r;
                float d = Mathf.Min(spoke, r < 1.9f ? ring : 9f) - 0.004f;
                col = Color.Lerp(col, s.c, Cover(d * cell) * 0.8f * Smooth(2.2f, 1.5f, r));
            }
            Vector2 b = l - P(-1.95f, 0.02f);
            float thread = Mathf.Max(Mathf.Abs(b.x) - 0.008f, -b.y), legs = 9f;
            var f = P(Mathf.Abs(b.x), b.y);
            for (int k = 0; k < 4; k++) legs = Mathf.Min(legs, Mathf.Min(EmojiArt.Segment(f, P(0.05f, 0f), P(0.20f, 0.20f - 0.10f * k)), EmojiArt.Segment(f, P(0.20f, 0.20f - 0.10f * k), P(0.30f, 0.02f - 0.13f * k))) - 0.014f);
            col = Color.Lerp(col, s.c, Cover(thread * cell) * 0.7f);
            col = Color.Lerp(col, C(0x08040E), Cover(Mathf.Min(legs, Mathf.Min(b.magnitude - 0.12f, (b - P(0f, -0.14f)).magnitude - 0.08f)) * cell));
            return Color.Lerp(col, s.b, Cover(((f - P(0.032f, -0.16f)).magnitude - 0.02f) * cell));
        }

        // For the burns: one frame (t 0-1, looping) of a clump of flames, p -1 to 1, clear round the outside.
        internal static Color FlameClump(Vector2 p, float t)
        {
            float h = (p.y + 1f) * 0.5f;
            var q = P(p.x * 2.1f + 5f, p.y * 1.0f + 5f);
            float Rise(Vector2 at, float up) => Mix(Fbm(at - P(0f, t * up)), Fbm(at - P(0f, (t - 1f) * up)), t);
            q.x += 0.5f * (Rise(q * 0.9f + P(9f, 3f), 0.9f) - 0.5f) * (0.4f + h);
            float n = Rise(q, 1.7f), fine = Rise(q * 2.3f + P(4f, 7f), 2.6f), across = Mathf.Abs(p.x) * (0.86f + 0.5f * h);
            float heat = 1.18f - h * 1.25f - across * across * 1.05f + (n - 0.5f) * 1.75f + (fine - 0.5f) * 0.7f;
            Color col = Color.Lerp(C(0xC8200A), C(0xFF6A12), Smooth(0.12f, 0.42f, heat));
            col = Color.Lerp(col, C(0xFFC234), Smooth(0.38f, 0.72f, heat));
            col = Color.Lerp(col, C(0xFFFADC), Smooth(0.75f, 1.15f, heat));
            col.a = Smooth(0.05f, 0.26f, heat) * Smooth(1f, 0.82f, Mathf.Abs(p.x)) * Smooth(1f, 0.88f, h) * Smooth(0f, 0.24f, h - 0.06f * Mathf.Sin(p.x * 7f));
            return col;
        }

        // For the burns: a spiral galaxy seen from above, p -1 to 1, fading to clear.
        internal static Color GalaxyArt(Vector2 p)
        {
            float r = p.magnitude + 0.0001f, a = Mathf.Atan2(p.y, p.x);
            if (r > 1f) return Color.clear;
            float dust = Fbm(p * 5f + P(9f, 9f)), phase = 2f * a - 5.4f * Mathf.Log(r + 0.05f), arm = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(phase), 2f), edge = Smooth(1f, 0.25f, r);
            float light = edge * (0.14f + 1.5f * arm * (0.3f + 1.3f * dust)) + 1.4f * Mathf.Exp(-r * 8f);
            Color col = Color.Lerp(C(0xFFE9B8), Color.Lerp(C(0x7AA8FF), C(0xF07AE0), Smooth(0.42f, 0.62f, dust)), Smooth(0.04f, 0.5f, r));
            float star = Hash(Mathf.FloorToInt((p.x + 2f) * 95f), Mathf.FloorToInt((p.y + 2f) * 95f));
            float twinkle = star > 0.975f ? edge * (0.4f + arm) : 0f;
            col = Color.Lerp(col, Color.white, Mathf.Clamp01(light - 0.7f + twinkle));
            col = Color.Lerp(C(0x2A1470), col, Mathf.Clamp01(light * 1.6f + twinkle));
            col.a = Mathf.Clamp01(light * 1.5f + twinkle + 0.45f * edge * Smooth(0.3f, 0.6f, dust));
            return col;
        }

        // Fixed lists used while painting: making them again for every pixel was slow.
        private static readonly float[] BacksList1 = { 0.28f, 1.52f };
        private static readonly Vector2[] BacksList2 = { P(-0.18f, -0.10f), P(0.20f, -0.06f), P(0.16f, 0.24f) };
        private static readonly Vector2[] BacksList3 = { P(-0.08f, -0.07f), P(0.08f, -0.07f), P(0f, 0.09f) };
    }
}
