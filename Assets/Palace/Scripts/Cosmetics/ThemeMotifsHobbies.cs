using UnityEngine;

namespace Palace
{
    // The pictures on the Country Barn, Power Trio, Cottage Garden, Warsaw Folk and Head Chef card backs, banners and tables. They don't move.
    public static partial class CodeCosmetics
    {
        // The banner's middle is kept clear for the name and the table's for the cards: there, pictures go at both ends.
        private static Vector2 Ends(Vector2 l, float cell) => cell < 60f ? new Vector2(Mathf.Abs(l.x) - 3.1f, l.y) : cell > 200f ? new Vector2(Mathf.Abs(l.x) - 1.75f, l.y) : l;

        // Lays a drawing over the picture; at is its middle, size half its width.
        private delegate Color Drawing(Vector2 p, float px);
        private static Color Stamp(Color col, Vector2 l, float cell, Vector2 at, float size, float turn, Drawing art, float shadow = 0.35f)
        {
            Vector2 q = EmojiArt.Rotate(l - at, turn) / size;
            if (Mathf.Abs(q.x) > 1.12f || Mathf.Abs(q.y) > 1.12f) return col;
            if (shadow > 0f)
            {
                Vector2 s = EmojiArt.Rotate(l - at + new Vector2(-0.035f, 0.05f), turn) / size;
                col = Color.Lerp(col, col * 0.35f, art(s, 0.07f).a * shadow);
            }
            col = ThemeArt.Over(col, art(q, 1f / (cell * size)));
            col.a = 1f;
            return col;
        }

        // Country Barn: a guitar and boots against the barn wall, under strings of warm bulbs.
        private static Color Barn(ArtStyle s, Vector2 l, float cell)
        {
            bool banner = cell < 60f, table = cell > 200f;
            Vector2 m = Ends(l, cell);
            const float board = 0.34f;
            int plank = Mathf.FloorToInt(l.x / board);
            float across = Frac(l.x / board), grain = Fbm(new Vector2(l.x * 17f + plank * 5.3f, l.y * 1.7f + plank * 3.1f));
            Color col = Color.Lerp(s.a, s.b, 0.25f + 0.5f * grain + 0.35f * (Hash(plank + 40, 6) - 0.5f));
            col = Color.Lerp(col, s.a * 0.3f, Mathf.Clamp01(1.2f - Mathf.Min(across, 1f - across) * board * cell / 1.6f) * 0.85f);
            float nail = Mathf.Min((new Vector2((across - 0.5f) * board, l.y - 0.98f)).magnitude, (new Vector2((across - 0.5f) * board, l.y + 0.98f)).magnitude);
            col = Color.Lerp(col, s.a * 0.25f, Cover((nail - 0.018f) * cell));
            Vector2 lamp = new Vector2(m.x * 0.75f, m.y - 0.25f);
            col += s.c * (0.34f * Mathf.Exp(-lamp.sqrMagnitude * 1.5f));

            if (table) // a painted barn star in a ring of rope
            {
                float r = l.magnitude, twist = Frac(Mathf.Atan2(l.y, l.x) / (Mathf.PI * 2f) * 60f + r * 5f);
                float a = Mathf.Repeat(Mathf.Atan2(l.x, l.y) / (Mathf.PI * 2f) * 5f, 1f) - 0.5f;
                Color paint = Color.Lerp(s.c, s.b, a < 0f ? 0.2f : 0.55f);
                col = Color.Lerp(col, paint, Cover(EmojiArt.Polygon(l / 0.62f, EmojiArt.Star) * 0.62f * cell) * (0.55f + 0.3f * grain));
                col = Color.Lerp(col, Color.Lerp(s.c, ThemeArt.C(0x7A4418), Mathf.Abs(twist - 0.5f) * 1.7f), Cover((Mathf.Abs(r - 0.74f) - 0.035f) * cell));
            }

            // bulbs hanging on a wire
            float span = 1.3f, f = Frac(l.x / span + 0.5f) - 0.5f, wire = (banner ? 0.78f : table ? 1.02f : 1.12f) - 0.2f * (1f - 4f * f * f);
            col = Color.Lerp(col, s.a * 0.2f, Cover((Mathf.Abs(l.y - wire) - 0.008f) * cell));
            for (int k = -1; k <= 1; k++)
            {
                float step = span / 6f, bx = (Mathf.Round(l.x / step) + k) * step, bf = Frac(bx / span + 0.5f) - 0.5f;
                Vector2 b = l - new Vector2(bx, (banner ? 0.78f : table ? 1.02f : 1.12f) - 0.2f * (1f - 4f * bf * bf) - 0.055f);
                col += s.c * (0.5f * Mathf.Exp(-b.magnitude * 11f));
                col = Color.Lerp(col, Color.Lerp(s.c, Color.white, 0.65f), Cover((b.magnitude - 0.034f) * cell));
            }

            if (banner)
            {
                col = Stamp(col, m, cell, new Vector2(-0.05f, 0f), 0.98f, 62f, ThemeArt.Guitar);
                col = Stamp(col, m, cell, new Vector2(0.75f, -0.2f), 0.66f, 0f, ThemeArt.Boot);
            }
            else
            {
                Vector2 at = table ? new Vector2(0f, 0.02f) : new Vector2(-0.08f, -0.02f);
                col = Stamp(col, m, cell, at, table ? 0.92f : 1.02f, 13f, ThemeArt.Guitar);
                col = Stamp(col, m, cell, at + EmojiArt.Rotate(new Vector2(0f, table ? 0.8f : 0.88f), -13f), table ? 0.34f : 0.4f, 20f, ThemeArt.CowboyHat);
                if (!table) col = Stamp(col, m, cell, new Vector2(0.48f, -0.88f), 0.46f, 0f, ThemeArt.Boot);
                else col = Stamp(col, new Vector2(l.x < 0f ? m.x : m.x, m.y), cell, new Vector2(0.58f, -0.45f), 0.38f, 0f, ThemeArt.Boot);
            }
            return col;
        }

        // Power Trio: a huge drum kit, a guitar and a bass under sweeping stage lights.
        private static Color Stage(ArtStyle s, Vector2 l, float cell)
        {
            bool banner = cell < 60f, table = cell > 200f;
            Vector2 m = Ends(l, cell);
            float floor = banner ? -0.72f : -0.85f, top = table || banner ? 1.35f : 1.55f;
            Color col = Color.Lerp(s.a, Color.Lerp(s.a, s.b, 0.45f), Mathf.Clamp01(0.55f - (l.y - floor) * 0.3f));
            col += Sparkles(l * 1.6f + new Vector2(0.4f, 0.2f), Color.white, 0.4f, 0.05f, 0f) * 0.7f;
            Color hot = ThemeArt.C(0xFF4FA8);
            for (int k = -3; k <= 3; k++) // beams from the lighting rig
            {
                float gap = table || banner ? 1.25f : 0.42f, from = k * gap, lean = (k & 1) == 0 ? 0.42f : -0.34f, down = top - l.y;
                if (Mathf.Abs(l.x - from) > down * 0.8f + 0.2f || down < 0f) continue;
                float off = Mathf.Abs(l.x - from - down * lean) / (0.05f + down * 0.13f);
                Color beam = (k % 3 + 3) % 3 == 0 ? s.c : (k % 3 + 3) % 3 == 1 ? s.b : hot;
                col += beam * (0.55f * Mathf.Exp(-off * off * 1.6f) * Mathf.Exp(-down * 0.42f));
            }
            if (l.y < floor)
            {
                float deep = floor - l.y, line = Mathf.Abs(Frac(l.x / (0.35f + deep * 1.4f) * 1.6f) - 0.5f);
                Color wood = Color.Lerp(Color.Lerp(s.b, s.a, 0.35f), s.a * 0.7f, Mathf.Clamp01(deep * 2f));
                wood += s.c * (0.3f * Mathf.Exp(-deep * 5f)) + hot * (0.12f * Mathf.Exp(-m.x * m.x * 2f));
                col = Color.Lerp(wood, s.a * 0.5f, Mathf.Clamp01((line - 0.46f) * 25f));
            }
            Drawing kit = (p, px) => ThemeArt.DrumKit(p, px, ThemeArt.C(0xE02A5A)), lead = (p, px) => ThemeArt.Electric(p, px, ThemeArt.C(0xFFB41E)), bass = (p, px) => ThemeArt.Electric(p, px, ThemeArt.C(0x2AB8F0));
            if (table)
            {
                float r = l.magnitude, ring = Mathf.Min(Mathf.Abs(r - 0.8f), Mathf.Abs(r - 0.7f)); // rings of light on the floor
                col += Color.Lerp(s.c, hot, 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(l.y, l.x) * 3f)) * (Mathf.Exp(-ring * 26f) * 0.8f);
                col = Stamp(col, m, cell, new Vector2(0f, 0.02f), 0.84f, 0f, kit);
                col = Stamp(col, l, cell, new Vector2(-0.3f, 0f), 0.62f, 24f, lead);
                col = Stamp(col, l, cell, new Vector2(0.3f, 0f), 0.62f, -24f, bass);
            }
            else if (banner)
            {
                col = Stamp(col, m, cell, new Vector2(0.45f, -0.08f), 0.92f, 0f, kit);
                col = Stamp(col, m, cell, new Vector2(-0.75f, 0f), 0.86f, 58f, l.x < 0f ? lead : bass);
            }
            else
            {
                col = Stamp(col, m, cell, new Vector2(-0.3f, 0.5f), 0.84f, 24f, lead);
                col = Stamp(col, m, cell, new Vector2(0.3f, 0.5f), 0.84f, -24f, bass);
                col = Stamp(col, m, cell, new Vector2(0f, -0.4f), 0.92f, 0f, kit);
            }
            col.a = 1f;
            return col;
        }

        // Cottage Garden: a picket fence and borders spilling over with flowers.
        private static Color Garden(ArtStyle s, Vector2 l, float cell)
        {
            bool banner = cell < 60f, table = cell > 200f;
            Color col;
            if (table) // a mown lawn with flower beds all the way round
            {
                float stripe = Mathf.Clamp01((Mathf.Abs(Frac((l.x + l.y * 0.35f) * 1.5f) - 0.5f) - 0.25f) * 24f + 0.5f);
                col = Color.Lerp(s.b, s.b * 1.22f, stripe) * (0.88f + 0.24f * Noise(l * 60f));
                float bed = Lawn(l) + 0.012f * Mathf.Sin(l.x * 9f) * Mathf.Cos(l.y * 11f);
                col = Color.Lerp(col, ThemeArt.C(0x4A2E1C) * (0.8f + 0.4f * Noise(l * 30f)), Smooth(1f, 1.025f, bed));
                const float step = 0.25f;
                Vector2Int g = new Vector2Int(Mathf.FloorToInt(l.x / step), Mathf.FloorToInt(l.y / step));
                for (int dy = 1; dy >= -1; dy--)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = g.x + dx, y = g.y + dy;
                        Vector2 at = new Vector2((x + 0.3f + 0.4f * Hash(x, y + 50)) * step, (y + 0.3f + 0.4f * Hash(x + 50, y)) * step);
                        if (Lawn(at) < 1.06f) continue;
                        float leaf = Ellipse(EmojiArt.Rotate(l - at, Hash(x, y) * 180f), new Vector2(0.17f, 0.06f));
                        col = Color.Lerp(col, Color.Lerp(s.b, ThemeArt.C(0x1E5A24), Hash(y, x)), Cover(leaf * cell));
                        int kind = Mathf.FloorToInt(Hash(x + 7, y + 3) * 5f);
                        col = Stamp(col, l, cell, at, 0.12f + 0.05f * Hash(x + 1, y + 1), 40f * Hash(x, y), (p, px) => ThemeArt.Bloom(p, px, kind), 0.4f);
                    }
                col.a = 1f;
                return col;
            }

            float ground = banner ? -0.45f : -0.3f;
            col = Color.Lerp(s.c, s.a, Mathf.Clamp01((l.y - ground) / 1.5f));
            float cloud = Fbm(new Vector2(l.x * 1.3f + 4f, l.y * 2.6f + 2f));
            col = Color.Lerp(col, Color.white, Smooth(0.5f, 0.72f, cloud) * 0.75f * Mathf.Clamp01((l.y - ground - 0.2f) * 2f));
            float hill = ground + 0.32f + 0.14f * Mathf.Sin(l.x * 1.5f + 0.7f);
            col = Color.Lerp(col, Color.Lerp(s.b, s.c, 0.35f), Cover((l.y - hill) * cell));
            float slat = Frac(l.x / 0.24f) - 0.5f, picket = Mathf.Max(Mathf.Abs(slat) * 0.24f - 0.082f, l.y - (ground + 0.38f - Mathf.Abs(slat) * 0.35f)), rail = Mathf.Abs(l.y - ground - 0.16f) - 0.035f; // the fence
            col = Color.Lerp(col, ThemeArt.C(0xB8C4D0), Cover(rail * cell));
            col = Color.Lerp(col, ThemeArt.C(0x7E8E9C), Cover((picket - 0.014f) * cell));
            col = Color.Lerp(col, Color.Lerp(Color.white, ThemeArt.C(0xD8E0E8), slat + 0.5f), Cover(picket * cell));
            col = Color.Lerp(col, Color.Lerp(s.b, s.b * 0.55f, Mathf.Clamp01((ground - l.y) * 1.1f)) * (0.8f + 0.4f * Noise(new Vector2(l.x * 26f, l.y * 9f))), Cover((l.y - ground - 0.05f * Noise(new Vector2(l.x * 22f, 3f))) * cell));

            if (!banner) col = Stamp(col, l, cell, new Vector2(0f, 0.12f), 1.02f, 0f, (p, px) => ThemeArt.Stem(p, px, 0), 0.25f); // one great sunflower
            for (int row = 0; row < (banner ? 2 : 3); row++)
            {
                float step = 0.36f + 0.05f * row, y = ground - 0.16f - (banner ? 0.3f : 0.34f) * row;
                int near = Mathf.FloorToInt(l.x / step);
                for (int i = near - 1; i <= near + 1; i++)
                {
                    float size = 0.36f + 0.06f * row + 0.06f * Hash(i, row);
                    var at = new Vector2((i + 0.5f + 0.25f * (Hash(i + 3, row + 9) - 0.5f)) * step, y + 0.06f * Hash(row, i));
                    if (banner && Mathf.Abs(at.x) < 2.35f) { size *= 0.6f; at.y -= 0.22f; } // low in the middle, under the name
                    int kind = 1 + Mathf.FloorToInt(Hash(i + 11, row + 4) * 4f);
                    col = Stamp(col, l, cell, at, size, 14f * (Hash(i, row + 30) - 0.5f), (p, px) => ThemeArt.Stem(p, px, kind), 0.3f);
                }
            }
            if (banner) col = Stamp(col, Ends(l, cell), cell, new Vector2(0.25f, 0.1f), 0.85f, 0f, (p, px) => ThemeArt.Bloom(p, px, 0));
            col.a = 1f;
            return col;
        }

        // How far out a spot on the garden table is: under 1 is lawn.
        private static float Lawn(Vector2 l) => Mathf.Pow(Mathf.Pow(Mathf.Abs(l.x) / 2.15f, 3f) + Mathf.Pow(Mathf.Abs(l.y) / 0.78f, 3f), 1f / 3f);

        // A band of folk embroidery about y = 0, half its height either way.
        private static Color Embroidery(Color col, ArtStyle s, float x, float y, float half, float cell)
        {
            if (Mathf.Abs(y) > half * 1.3f) return col;
            col = Color.Lerp(col, s.b, Cover((Mathf.Abs(y) - half) * cell));
            float zig = Mathf.Abs(Frac(x / (half * 1.7f)) - 0.5f) * 2f;
            col = Color.Lerp(col, s.a, Cover((Mathf.Abs(y) - half * 0.72f * zig) * cell));
            col = Color.Lerp(col, s.c, Cover((new Vector2((Frac(x / (half * 1.7f) + 0.5f) - 0.5f) * half * 1.7f, y).magnitude - half * 0.24f) * cell));
            return Color.Lerp(col, s.c, Cover((Mathf.Abs(Mathf.Abs(y) - half * 1.08f) - half * 0.1f) * cell));
        }

        // Warsaw Folk: the city's mermaid on a doily of cut paper, with cockerels, folk flowers and embroidery in red and white.
        private static Color Folk(ArtStyle s, Vector2 l, float cell)
        {
            bool banner = cell < 60f, table = cell > 200f;
            Vector2 m = Ends(l, cell);
            Color col = Color.Lerp(s.a, s.a * 0.62f, Mathf.Clamp01((l / (table ? 2.6f : banner ? 4.4f : 1.6f)).sqrMagnitude));
            Vector2 weave = Local(l * 3.4f, true); // a small woven pattern in the cloth
            col = Color.Lerp(col, Color.Lerp(col, s.b, 0.16f), Cover((Mathf.Abs(Mathf.Abs(weave.x) + Mathf.Abs(weave.y) - 0.26f) - 0.05f) * cell / 3.4f));

            // the doily
            Vector2 mid = banner ? m - new Vector2(0.35f, 0f) : l - new Vector2(0f, table ? 0f : 0.04f);
            float r = mid.magnitude, a = Mathf.Atan2(mid.x, mid.y) / (Mathf.PI * 2f), size = banner ? 0.86f : table ? 0.94f : 0.9f;
            if (!banner)
            {
                float lobe = Frac(a * 24f) - 0.5f, edge = size * (0.94f + 0.06f * Mathf.Sqrt(Mathf.Clamp01(1f - 4f * lobe * lobe)));
                col = Color.Lerp(col, col * 0.5f, Mathf.Clamp01(1f - ((mid + new Vector2(-0.02f, 0.04f)).magnitude - edge) / 0.07f) * 0.7f);
                col = Color.Lerp(col, s.b, Cover((r - edge) * cell));
                float hole = Mathf.Min(new Vector2(lobe / 24f * Mathf.PI * 2f * r, r - size * 0.9f).magnitude - 0.024f, new Vector2((Frac(a * 24f + 0.5f) - 0.5f) / 24f * Mathf.PI * 2f * r, r - size * 0.845f).magnitude - 0.015f);
                col = Color.Lerp(col, s.a, Cover(hole * cell));
                float leaf = Frac(a * 36f) - 0.5f;
                col = Color.Lerp(col, ThemeArt.C(0x1E7A46), Cover(Mathf.Max(Mathf.Abs(r - size * 0.785f + leaf * 0.05f) - 0.022f, Mathf.Abs(leaf) * 0.12f - 0.05f) * cell)); // a garland inside it
                Color pool = Color.Lerp(ThemeArt.C(0x2A86C0), ThemeArt.C(0xD8F2FF), Mathf.Clamp01(0.55f + mid.y * 0.7f));
                float ripple = Frac(mid.y * 9f + 0.12f * Mathf.Sin(mid.x * 14f));
                if (mid.y < -0.18f) pool = Color.Lerp(pool, Color.white, Mathf.Clamp01((0.16f - ripple) * 8f) * 0.7f);
                col = Color.Lerp(col, pool, Cover((r - size * 0.73f) * cell));
                col = Color.Lerp(col, s.c, Cover((Mathf.Abs(r - size * 0.73f) - 0.014f) * cell));
                col = Stamp(col, mid, cell, new Vector2(0f, -0.02f), size * 0.86f, 0f, ThemeArt.Syrenka, 0.25f);
            }

            Drawing flower = (p, px) => ThemeArt.Bloom(p, px, 5), poppy = (p, px) => ThemeArt.Bloom(p, px, 3), corn = (p, px) => ThemeArt.Bloom(p, px, 4);
            if (banner)
            {
                col = Embroidery(col, s, l.x, l.y - 0.88f, 0.1f, cell);
                col = Embroidery(col, s, l.x, l.y + 0.88f, 0.1f, cell);
                var inwards = new Vector2(-m.x, m.y); // the cockerels look in at the name
                col = Stamp(col, inwards, cell, new Vector2(-0.1f, 0f), 0.74f, 0f, ThemeArt.Cockerel);
                col = Stamp(col, m, cell, new Vector2(0.98f, 0f), 0.3f, 0f, poppy);
                col = Stamp(col, m, cell, new Vector2(-0.95f, 0f), 0.26f, 0f, corn);
            }
            else if (table)
            {
                col = Embroidery(col, s, l.x, l.y - 1.06f, 0.08f, cell);
                col = Embroidery(col, s, l.x, l.y + 1.06f, 0.08f, cell);
                var inwards = new Vector2(-m.x, m.y);
                col = Stamp(col, inwards, cell, new Vector2(0.05f, 0.02f), 0.58f, 0f, ThemeArt.Cockerel);
                foreach (int up in new[] { -1, 1 })
                {
                    col = Stamp(col, m, cell, new Vector2(-0.62f, 0.7f * up), 0.22f, 0f, flower);
                    col = Stamp(col, m, cell, new Vector2(0.52f, 0.66f * up), 0.2f, 0f, poppy);
                }
                col = Stamp(col, m, cell, new Vector2(0.78f, 0f), 0.17f, 0f, corn);
            }
            else
            {
                col = Embroidery(col, s, l.x, l.y - 1.2f, 0.075f, cell);
                col = Embroidery(col, s, l.x, l.y + 1.2f, 0.075f, cell);
                var q = new Vector2(Mathf.Abs(l.x), Mathf.Abs(l.y - 0.02f));
                col = Stamp(col, q, cell, new Vector2(0.68f, 0.93f), 0.21f, 0f, flower);
                col = Stamp(col, q, cell, new Vector2(0.27f, 1f), 0.12f, 0f, poppy);
            }
            col.a = 1f;
            return col;
        }

        // Head Chef: breakfast in the pan on a checked tablecloth.
        private static Color Kitchen(ArtStyle s, Vector2 l, float cell)
        {
            bool banner = cell < 60f, table = cell > 200f;
            Vector2 m = Ends(l, cell);
            float size = banner ? 0.27f : 0.22f;
            Vector2 g = EmojiArt.Rotate(l, table ? 0f : 45f) / size;
            float px = size * cell, cx = Mathf.Clamp01((0.25f - Mathf.Abs(Frac(g.x * 0.5f) - 0.5f)) * 2f * px + 0.5f), cy = Mathf.Clamp01((0.25f - Mathf.Abs(Frac(g.y * 0.5f) - 0.5f)) * 2f * px + 0.5f);
            Color col = Color.Lerp(s.b, s.a, (cx + cy) * 0.5f); // gingham
            if (banner) col = Color.Lerp(col, Color.Lerp(s.a, s.b, 0.12f), 0.62f * Smooth(2.6f, 1.6f, Mathf.Abs(l.x))); // quieter under the name
            col *= 0.95f + 0.05f * Mathf.Sin((g.x + g.y) * 40f) + 0.04f * (Noise(l * 5f) - 0.5f);
            col = Color.Lerp(col, col * 0.6f, Mathf.Clamp01((l / (table ? 3f : banner ? 5f : 1.9f)).sqrMagnitude) * 0.8f);

            Drawing Eat(int kind) => (p, q) => ThemeArt.Food(p, q, kind);
            if (banner)
            {
                col = Stamp(col, m, cell, new Vector2(0.2f, 0.02f), 0.98f, 0f, ThemeArt.PanTop);
                col = Stamp(col, m, cell, new Vector2(-0.98f, 0.42f), 0.3f, 20f, Eat(0));
                col = Stamp(col, m, cell, new Vector2(-1.05f, -0.4f), 0.34f, -10f, Eat(5));
                return col;
            }
            if (table)
            {
                float r = l.magnitude; // a big china plate in the middle, a pan and food at each end
                col = Color.Lerp(col, col * 0.45f, Mathf.Clamp01(1f - ((l + new Vector2(-0.03f, 0.05f)).magnitude - 0.86f) / 0.09f) * 0.6f);
                Color china = Color.Lerp(ThemeArt.C(0xFFFFFF), ThemeArt.C(0xC8D2DE), Mathf.Clamp01(0.35f + (l.x - l.y) * 0.45f));
                col = Color.Lerp(col, china, Cover((r - 0.86f) * cell));
                col = Color.Lerp(col, s.a, Cover((Mathf.Abs(r - 0.8f) - 0.018f) * cell));
                col = Color.Lerp(col, Color.Lerp(s.a, s.a * 0.8f, Mathf.Clamp01(0.5f + l.x - l.y)), Cover((r - 0.6f) * cell));
                col = Stamp(col, l, cell, new Vector2(0f, 0f), 0.42f, 0f, ThemeArt.ChefHat, 0.2f);
                col = Stamp(col, m, cell, new Vector2(0.02f, 0f), 0.78f, 0f, ThemeArt.PanTop);
                col = Stamp(col, m, cell, new Vector2(-0.68f, 0.78f), 0.2f, 15f, Eat(0));
                col = Stamp(col, m, cell, new Vector2(-0.62f, -0.78f), 0.22f, -14f, Eat(5));
                col = Stamp(col, m, cell, new Vector2(0.6f, -0.62f), 0.2f, 25f, Eat(4));
                col = Stamp(col, m, cell, new Vector2(-0.2f, 0.88f), 0.17f, -20f, Eat(3));
                return col;
            }
            col = Stamp(col, l, cell, new Vector2(0.02f, 0.08f), 0.98f, 0f, ThemeArt.PanTop);
            col = Stamp(col, l, cell, new Vector2(-0.52f, 0.95f), 0.33f, 12f, Eat(0));
            col = Stamp(col, l, cell, new Vector2(0.1f, 1.08f), 0.2f, -15f, Eat(2));
            col = Stamp(col, l, cell, new Vector2(0.52f, -0.92f), 0.36f, 14f, Eat(5));
            col = Stamp(col, l, cell, new Vector2(-0.5f, -0.98f), 0.29f, 0f, Eat(4));
            col = Stamp(col, l, cell, new Vector2(0.02f, -1.1f), 0.22f, 20f, Eat(3));
            return col;
        }
    }
}
