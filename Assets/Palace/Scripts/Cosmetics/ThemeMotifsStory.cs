using UnityEngine;

namespace Palace
{
    // The pictures on the Origami Garden and Ghost Train card backs, banners and tables. Everything loops exactly.
    public static partial class CodeCosmetics
    {
        private static readonly Color[] CranePapers = { ThemeArt.C(0xFFFFFF), ThemeArt.C(0xFF6A5A), ThemeArt.C(0xFFC24A), ThemeArt.C(0x4AC0B4), ThemeArt.C(0xFF9CC0) };

        // Origami Garden: hills cut from layers of coloured paper, a folded sun, and paper cranes flapping by.
        private static Color Origami(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = Now, w = T * Mathf.PI * 2f;
            bool banner = cell < 60f, table = cell > 200f;
            Vector2 m = BothEnds(l, cell, 2.75f);
            float grain = (Noise(l * 46f) - 0.5f) * 0.05f;
            float up = Mathf.Clamp01((l.y + 0.9f) / 2f);
            Color col = Color.Lerp(c, b, up);

            Vector2 sun = m - new Vector2(0f, banner ? 0.2f : table ? 0.35f : 0.42f);
            float sr = sun.magnitude, sa = Mathf.Repeat(Mathf.Atan2(sun.y, sun.x) / (Mathf.PI * 2f) * 16f + T, 1f), edge = 0.52f + 0.05f * Mathf.Abs(sa - 0.5f) * 2f;
            float shadow = Mathf.Clamp01(1f - ((sun + new Vector2(-0.04f, 0.06f)).magnitude - edge) / 0.12f);
            col = Color.Lerp(col, col * 0.78f, shadow * 0.8f);
            Color disc = Color.Lerp(ThemeArt.C(0xFFF0C8), ThemeArt.C(0xFFCE6A), sa < 0.5f ? 0.25f : 0.8f); // pleated like a paper fan
            col = Color.Lerp(col, disc, Cover((sr - edge) * cell));

            for (int k = 0; k < 4; k++) // hills, far to near, each casting a soft shadow on the one behind
            {
                float level = (banner ? -0.28f : table ? -0.3f : -0.28f) - k * (banner ? 0.24f : 0.27f), y = level + ThemeArt.Ridge(l.x + 0.03f * Mathf.Sin(w + k), k), d = l.y - y;
                col = Color.Lerp(col, col * 0.7f, Mathf.Clamp01(1f - d / 0.13f) * 0.75f);
                Color hill = Color.Lerp(Color.Lerp(b, a, 0.35f), a, k / 3f);
                float fold = Mathf.Repeat(l.x * 1.6f + d * 0.8f + k * 0.37f, 1f);
                hill = Color.Lerp(hill, Color.Lerp(hill, Color.white, 0.12f), fold < 0.5f ? 1f : 0f);
                hill = Color.Lerp(hill, Color.Lerp(hill, Color.white, 0.55f), Cover((Mathf.Abs(d) - 0.009f) * cell));
                col = Color.Lerp(col, hill, Cover(d * cell));
            }

            // the cranes: the near one hangs in the middle, small ones cross behind
            int small = table ? 5 : 3;
            for (int k = 0; k < small; k++)
            {
                float span = banner ? 10f : table ? 7f : 3.2f, size = 0.2f + 0.05f * (k % 2);
                float x = Mathf.Repeat(T + k * 0.37f + 0.12f, 1f) * span - span * 0.5f, y = (banner ? 0.32f : table ? 0.55f : 0.86f) - 0.19f * (k % 3) * (banner ? 1.2f : 1f) + 0.05f * Mathf.Sin(w * 2f + k * 2f);
                Vector2 q = (l - new Vector2(x, y)) / size;
                if (Mathf.Abs(q.x) < 1f && Mathf.Abs(q.y) < 1f) col = ThemeArt.Over(col, ThemeArt.Crane(q, 1f / (cell * size), 0.5f + 0.5f * Mathf.Sin(w * 3f + k * 1.7f), CranePapers[(k + 2) % CranePapers.Length]));
            }
            float big = banner ? 0.78f : table ? 0.7f : 0.74f, beat = 0.8f + 0.2f * Mathf.Sin(w * 2f); // the wings stay mostly up, where they look their best
            Vector2 g = EmojiArt.Rotate(m - new Vector2(-0.02f, (banner ? 0f : 0.12f) - 0.07f * (beat - 0.5f)), -6f) / big;
            Vector2 sh = g + new Vector2(-0.09f, 0.13f);
            if (Mathf.Abs(sh.x) < 1f && Mathf.Abs(sh.y) < 1f) col = Color.Lerp(col, col * 0.66f, ThemeArt.Crane(sh, 0.12f, beat, Color.white).a * 0.8f);
            if (Mathf.Abs(g.x) < 1f && Mathf.Abs(g.y) < 1f) col = ThemeArt.Over(col, ThemeArt.Crane(g, 1f / (cell * big), beat, CranePapers[1]));
            col += new Color(grain, grain, grain, 0f);
            return col;
        }

        // Ghost Train: a spectral engine steaming out of a moonlit wood, straight at you.
        private static Color GhostTrain(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = Now, w = T * Mathf.PI * 2f;
            bool banner = cell < 60f, table = cell > 200f;
            Vector2 m = BothEnds(l, cell, 2.5f);
            float ground = banner ? -0.5f : -0.62f;
            Color col = Color.Lerp(Color.Lerp(a, b, 0.7f), a, Mathf.Clamp01((l.y - ground) / 1.8f));
            col += Sparkles(l * 1.9f + new Vector2(0.4f, 0.3f), c, 0.35f, 0.05f, T) * 0.6f;

            Vector2 moon = m - new Vector2(banner ? -0.75f : table ? 1.15f : 0.42f, banner ? 0.35f : table ? 0.62f : 0.88f);
            float mr = moon.magnitude, size = banner ? 0.3f : 0.34f;
            col += c * (Mathf.Exp(-Mathf.Max(0f, mr - size) * 3.4f) * 0.35f);
            Color face = Color.Lerp(c, Color.Lerp(c, b, 0.22f), Smooth(0.4f, 0.75f, Fbm(moon * 5f + new Vector2(9f, 9f))));
            col = Color.Lerp(col, face, Cover((mr - size) * cell));

            for (int k = 0; k < 2; k++) // two rows of pines
            {
                float step = k == 0 ? 3.4f : 2.3f, x = l.x * step + k * 0.4f, f = Mathf.Abs(Frac(x) - 0.5f);
                int tree = Mathf.FloorToInt(x);
                float tall = (k == 0 ? 0.75f : 1.05f) * (0.65f + 0.5f * Hash(tree + 9, k + 3)) * (banner ? 0.72f : 1f), y = (l.y - ground) / tall;
                float jag = 0.42f * (1f - y) * (0.72f + 0.45f * Frac(y * 5f + 0.02f) * -1f + 0.25f);
                float d = Mathf.Max((f - Mathf.Max(0.02f, jag)) / step, (y - 1f) * tall);
                col = Color.Lerp(col, k == 0 ? Color.Lerp(a, b, 0.42f) : Color.Lerp(a, Color.black, 0.45f), Cover(d * cell));
            }

            if (l.y < ground) // the track, running off to a point behind the engine
            {
                float deep = ground - l.y + 0.05f, x = m.x / (0.36f + deep * 1.25f);
                Color floor = Color.Lerp(Color.Lerp(a, b, 0.35f), a * 0.6f, Mathf.Clamp01(deep * 1.5f)) * (0.85f + 0.3f * Noise(l * 22f));
                float row = Frac(0.55f / deep + T * 3f);
                if (Mathf.Abs(x) < 1.25f && row < 0.42f) floor = Color.Lerp(floor, ThemeArt.C(0x4A2A26), 0.8f);
                floor = Color.Lerp(floor, c, Mathf.Clamp01((0.06f - Mathf.Abs(Mathf.Abs(x) - 0.85f)) * 22f) * 0.9f);
                floor += b * (0.35f * Mathf.Exp(-Mathf.Abs(x) * 1.4f) * Mathf.Exp(-deep * 2.4f));
                floor.a = 1f;
                col = floor;
            }
            float fog = Fbm(new Vector2(l.x * 1.4f, l.y * 2.6f) + LoopCircle(0.4f) + new Vector2(5f, 3f));
            col = Color.Lerp(col, Color.Lerp(b, c, 0.45f), Smooth(0.42f, 0.8f, fog) * Mathf.Exp(-Mathf.Abs(l.y - ground - 0.1f) * 2.2f) * 0.75f);

            float big = banner ? 0.9f : table ? 0.85f : 0.88f;
            Vector2 q = (m - new Vector2(0.008f * Mathf.Sin(w * 8f), (banner ? -0.1f : -0.06f) + 0.012f * Mathf.Sin(w * 6f))) / big;
            // steam from the chimney, rolling back over the top
            Vector2 st = q - new Vector2(0f, 1f);
            float plume = Fbm(new Vector2(st.x * 1.7f, st.y * 1.5f) + LoopCircle(0.55f) + new Vector2(11f, 4f)), wide = 0.2f + Mathf.Max(0f, st.y) * 0.9f;
            if (st.y > -0.1f) col = Color.Lerp(col, Color.Lerp(c, Color.white, 0.2f), Smooth(0.32f, 0.72f, plume) * Mathf.Clamp01(1.4f - Mathf.Abs(st.x) / wide) * Mathf.Clamp01(1f - st.y * 0.9f) * 0.85f);
            if (Mathf.Abs(q.x) < 1f && Mathf.Abs(q.y) < 1f) col = ThemeArt.Over(col, ThemeArt.TrainFront(q, 1f / (cell * big), 0.72f + 0.28f * Mathf.Sin(w * 2f)));
            // steam hissing out low on both sides
            float hiss = Fbm(new Vector2(m.x * 2.2f, m.y * 2.6f) + LoopCircle(0.6f) + new Vector2(2f, 17f));
            col = Color.Lerp(col, Color.Lerp(b, Color.white, 0.55f), Smooth(0.45f, 0.75f, hiss) * Mathf.Exp(-Mathf.Pow((Mathf.Abs(m.x) - 0.85f) / 0.35f, 2f) - Mathf.Pow((m.y - ground - 0.02f) / 0.26f, 2f)) * 0.85f);
            return col;
        }
    }
}
