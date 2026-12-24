using UnityEngine;

namespace Palace
{
    // The pictures on the Sugar Rush, Pharaoh's Gold, Emerald Dragon and Event Horizon card backs, banners and tables. Everything loops exactly.
    public static partial class CodeCosmetics
    {
        private static readonly Color[] SweetColours = { ThemeArt.C(0xFF5AA0), ThemeArt.C(0x3CC8B4), ThemeArt.C(0xFFB52E), ThemeArt.C(0x8A6AF0), ThemeArt.C(0xFF6A4A) };

        // On a banner the picture is at each end, so the name in the middle is clear.
        private static Vector2 BothEnds(Vector2 l, float cell, float out_) => cell < 60f ? new Vector2(Mathf.Abs(l.x) - out_, l.y) : l;

        // Sugar Rush: a big spiral lollipop on a pink sunburst, with sweets tumbling past.
        private static Color Candy(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = Now, w = T * Mathf.PI * 2f;
            Vector2 m = BothEnds(l, cell, 2.55f);
            float ray = Mathf.Sin(Mathf.Atan2(m.y - 0.2f, m.x) * 10f + m.magnitude * 1.4f + w);
            Color col = Color.Lerp(a, b, Mathf.Clamp01(0.5f + ray * 6f) * 0.55f);
            col = Color.Lerp(col, c, 0.35f * Mathf.Exp(-(m - new Vector2(0f, 0.2f)).sqrMagnitude * 1.2f));

            for (int k = 0; k < 2; k++) // sweets falling, the far ones smaller and paler
            {
                float across = k == 0 ? 3.3f : 2.1f, size = k == 0 ? 0.3f : 0.34f;
                float x = l.x * across + k * 0.5f, y = l.y * across * 0.62f + T + 0.37f * Mathf.FloorToInt(x) * 1.7f;
                int column = Mathf.FloorToInt(x);
                if (Hash(column * 5 + 1, k + 4) > 0.8f) continue;
                var d = new Vector2(Frac(x) - 0.5f, (Frac(y) - 0.5f) / 0.62f);
                Vector2 q = EmojiArt.Rotate(d, 360f * (Hash(column, k + 60) + (column % 2 == 0 ? T : -T))) / size;
                if (Mathf.Abs(q.x) > 1f || Mathf.Abs(q.y) > 1f) continue;
                Color skin = SweetColours[Mathf.Abs(column * 2 + k) % SweetColours.Length], art = ThemeArt.Sweet(q, 1f / (cell / across * size), skin);
                if (k == 0) { float al = art.a; art = Color.Lerp(art, b, 0.35f); art.a = al; }
                col = ThemeArt.Over(col, art);
            }
            float big = cell < 60f ? 0.86f : 0.92f;
            Vector2 lolly = EmojiArt.Rotate(m - new Vector2(0f, -0.06f), 7f * Mathf.Sin(w)) / big;
            if (Mathf.Abs(lolly.x) < 1f && Mathf.Abs(lolly.y) < 1.05f) col = ThemeArt.Over(col, ThemeArt.Lollipop(lolly, 1f / (cell * big), T, ThemeArt.C(0xFF4C98), ThemeArt.C(0xFFF4F8)));
            return col;
        }

        // Pharaoh's Gold: pyramids with shining tips under a great golden sun, sand blowing off the dunes.
        private static Color Pyramids(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = Now, w = T * Mathf.PI * 2f;
            const float ground = -0.62f;
            Vector2 m = BothEnds(l, cell, 2.5f);
            float up = Mathf.Clamp01((l.y - ground) / 1.9f);
            Color col = Color.Lerp(Color.Lerp(a, b, 0.55f), a, Mathf.Pow(up, 0.6f));
            col += Sparkles(l * 1.8f + new Vector2(0.7f, 0.1f), c, 0.4f * up, 0.06f, T) * 0.8f;

            Vector2 sun = m - new Vector2(0f, 0.38f);
            float sr = sun.magnitude, beams = 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(sun.y, sun.x) * 14f + w);
            col += b * (Mathf.Exp(-Mathf.Max(0f, sr - 0.4f) * 2.2f) * (0.3f + 0.3f * beams));
            col = Color.Lerp(col, Color.Lerp(c, b, Mathf.Clamp01(sr * 2.1f)), Cover((sr - 0.44f) * cell));
            col = Color.Lerp(col, Color.Lerp(c, Color.white, 0.4f), Cover((Mathf.Abs(sr - 0.5f) - 0.012f) * cell));

            float far = cell > 200f ? 1.75f : 0.86f;
            for (int k = 0; k < 3; k++) // the far pair, then the great one
            {
                float x = k == 2 ? m.x : m.x - (k == 0 ? -far : far), tall = k == 2 ? 1.02f : 0.6f, half = tall * 0.86f, y = m.y - ground;
                float d = Mathf.Max(y - tall * (1f - Mathf.Abs(x) / half), -y) * 0.65f;
                if (d * cell > 1f) continue;
                float ridge = x - (tall - y) * 0.16f; // the corner facing us
                Color stone = ridge > 0f ? Color.Lerp(b, c, 0.45f) : Color.Lerp(b, a, 0.55f);
                float course = Frac(y * 11f), block = Frac(x * 5.5f + (Mathf.FloorToInt(y * 11f) & 1) * 0.5f);
                stone = Color.Lerp(stone, stone * 0.72f, Cover((Mathf.Min(course / 11f, block / 5.5f) - 0.006f) * cell) * 0.8f);
                if (k < 2) stone = Color.Lerp(stone, a, 0.35f);
                if (y > tall * 0.8f) stone = Color.Lerp(ridge > 0f ? c : b, Color.white, 0.35f + 0.3f * Mathf.Sin(w + k * 2f)); // the gold tip
                stone.a = 1f;
                col = Color.Lerp(col, stone, Cover(d * cell));
            }
            Vector2 tip = m - new Vector2(0f, ground + 1.02f);
            col += c * (Mathf.Exp(-Mathf.Abs(tip.x) * 26f - Mathf.Abs(tip.y) * 7f) + Mathf.Exp(-Mathf.Abs(tip.y) * 26f - Mathf.Abs(tip.x) * 7f)) * (0.35f + 0.3f * Mathf.Sin(w));

            float dune = l.y - (ground + 0.07f * Mathf.Sin(l.x * 2.3f + 1f) + 0.03f * Mathf.Sin(l.x * 5.1f));
            if (dune * cell < 1f)
            {
                float ripple = 0.5f + 0.5f * Mathf.Sin(dune * 44f + 3f * Mathf.Sin(l.x * 3f) + l.x * 4f);
                Color sand = Color.Lerp(Color.Lerp(b, c, 0.35f), Color.Lerp(b, a, 0.5f), Mathf.Clamp01(-dune * 1.3f + 0.35f * ripple));
                col = Color.Lerp(col, sand, Cover(dune * cell));
            }
            float drift = Fbm(new Vector2(l.x * 1.1f, l.y * 7f) + LoopCircle(0.35f));
            col = Color.Lerp(col, c, Smooth(0.52f, 0.78f, drift) * Mathf.Exp(-Mathf.Abs(l.y - ground) * 4f) * 0.55f); // blown sand
            return col;
        }

        // Emerald Dragon: a wall of glittering scales with a great golden eye that narrows and blinks, and green fire below.
        private static Color DragonEye(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = Now, w = T * Mathf.PI * 2f;
            bool banner = cell < 60f, table = cell > 200f;
            Vector2 m = l;
            float slant = 10f;
            if (banner || table) { m.x = Mathf.Abs(l.x) - (banner ? 2.5f : 1.45f); slant = -16f; } // a pair of eyes, one each side
            if (table) m.y -= 0.1f;
            float size = banner ? 0.95f : table ? 0.95f : 0.78f;
            Vector2 e = EmojiArt.Rotate(m, slant) / size;

            float edge = ThemeArt.ScaleTile(l * (banner ? 4.2f : 5.4f), out float id);
            float gleam = Mathf.Repeat(T * 7f - 3.5f - (l.x * 0.8f + l.y * 0.5f) + 3.5f, 7f) - 3.5f;
            Color scale = Color.Lerp(a, b, 0.25f + 0.5f * id + 0.35f * (1f - edge));
            scale += c * (Mathf.Exp(-gleam * gleam * 5f) * (0.1f + 0.25f * id));
            scale = Color.Lerp(scale, a * 0.35f, Mathf.Clamp01((edge - 0.78f) * 4.5f));
            Color col = scale * Mathf.Lerp(1f, 0.55f, Mathf.Exp(-e.sqrMagnitude * 1.7f)); // sunk in round the eye

            float blink = loopT < 0f ? 0f : Mathf.Exp(-Mathf.Pow((T - 0.5f) / 0.055f, 2f)), open = 1f - blink;
            float ax = Mathf.Abs(e.x), lens = 0.36f * Mathf.Max(0f, 1f - Mathf.Pow(ax / 0.74f, 2f));
            float lid = Mathf.Max(Mathf.Abs(e.y + 0.02f) - lens * open, ax - 0.74f);
            float rim = Mathf.Abs(e.y + 0.02f) - lens - 0.07f * Mathf.Clamp01(1.25f - ax);
            float px = 1f / (cell * size);
            col = Color.Lerp(col, Color.Lerp(b, c, 0.25f) * (e.y > 0f ? 1f : 0.65f), Cover(Mathf.Max(rim, ax - 0.86f) / px) * 0.9f);
            if (lid / px < 1f)
            {
                var iris = new Vector2(e.x - 0.05f * Mathf.Sin(w), e.y + 0.02f);
                float r = iris.magnitude, fibre = 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(iris.y, iris.x) * 34f + 4f * Noise(iris * 9f));
                Color ball = Color.Lerp(ThemeArt.C(0xFFF3A0), ThemeArt.C(0xF59A1C), Mathf.Clamp01(r * 3.4f));
                ball = Color.Lerp(ball, ThemeArt.C(0x9A3A08), Mathf.Clamp01((r - 0.28f) * 4f));
                ball = Color.Lerp(ball, ball * 0.7f, fibre * 0.5f);
                float slit = 0.055f + 0.03f * Mathf.Sin(w + 1f);
                ball = Color.Lerp(ball, new Color(0.03f, 0.02f, 0.01f), Cover((new Vector2(iris.x / slit, iris.y / 0.34f).magnitude - 1f) * slit / px));
                ball = Color.Lerp(ball, Color.white, Cover(((iris - new Vector2(-0.12f, 0.13f)).magnitude - 0.045f) / px) * 0.9f);
                ball *= 0.72f + 0.28f * Mathf.Clamp01((0.25f - e.y) * 4f);
                ball.a = 1f;
                col = Color.Lerp(col, ball, Cover(lid / px));
            }

            // green fire licking up from the bottom
            float h = (l.y + (banner ? 1.12f : table ? 1.2f : 1.4f)) / (banner ? 0.75f : 0.95f);
            float lick = Fbm(new Vector2(l.x * 2.6f, l.y * 1.3f) + LoopCircle(0.45f) + new Vector2(7f, 2f)) * 1.25f - h;
            col += ThemeArt.C(0x35FF9A) * (Smooth(-0.15f, 0.35f, lick) * 0.6f);
            col = Color.Lerp(col, ThemeArt.C(0xE8FFC0), Smooth(0.25f, 0.6f, lick) * 0.8f);
            return col;
        }

        // Event Horizon: a black hole with burning gas racing round it, and stars being pulled in.
        private static Color Hole(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = Now, w = T * Mathf.PI * 2f;
            Vector2 m = BothEnds(l, cell, 2.45f) - new Vector2(0f, cell > 90f && cell < 200f ? 0.05f : 0f);
            float mist = Fbm(l * 1.3f + new Vector2(3f, 12f) + LoopCircle(0.08f)), mist2 = Fbm(l * 2.1f + new Vector2(30f, 2f));
            Color col = Color.Lerp(a * 0.7f, b * 0.55f, Smooth(0.42f, 0.8f, mist) * 0.75f);
            col += c * (Smooth(0.55f, 0.85f, mist2) * 0.12f);

            float r = m.magnitude, ang = Mathf.Atan2(m.y, m.x);
            for (int k = 0; k < 2; k++) // stars streaking inwards round a spiral
            {
                float lanes = k == 0 ? 17f : 11f, turn = (ang / (Mathf.PI * 2f) + 0.22f * Mathf.Log(r + 0.05f)) * lanes;
                int lane = Mathf.FloorToInt(Mathf.Repeat(turn, lanes));
                float along = Mathf.Log(r + 0.05f) * 1.1f + T + Hash(lane, 70 + k), f = Frac(along);
                float across = Mathf.Abs(Frac(turn) - 0.5f) / lanes * Mathf.PI * 2f * r;
                float streak = Cover((across - 0.007f) * cell) * Mathf.Clamp01((f - 0.55f) * 6f) * Mathf.Clamp01((0.8f - f) * 9f);
                if (Hash(lane * 3, k + 8) < 0.7f) col += Color.Lerp(Color.white, c, 0.35f) * (streak * Mathf.Clamp01(r * 1.4f - 0.4f) * 0.8f);
            }
            col += Sparkles(l * 2.2f + new Vector2(0.2f, 0.9f), Color.white, 0.3f, 0.05f, T) * 0.7f;

            float size = cell < 60f ? 1.35f : cell > 200f ? 1.75f : 1.12f;
            Vector2 q = EmojiArt.Rotate(m, 16f + 2f * Mathf.Sin(w)) / size;
            if (q.sqrMagnitude < 1f) col = ThemeArt.Over(col, ThemeArt.BlackHole(q, 1f / (cell * size), T, true));
            return col;
        }
    }
}
