using UnityEngine;

namespace Palace
{
    // Aurora Wings (the level 60 card back and the level 75 banner): great wings beating round a star, under curtains of northern light. It loops exactly.
    public static partial class CodeCosmetics
    {
        private static Color AuroraWings(ArtStyle s, Vector2 l, float cell)
        {
            float T = Now, w = T * Mathf.PI * 2f;
            bool banner = cell < 60f;
            Color col = Color.Lerp(s.a, s.b * 0.45f, Mathf.Clamp01(0.5f + l.y * (banner ? 0.5f : 0.33f)));
            for (int k = 0; k < 3; k++) // the lights: folds that sway from side to side
            {
                float foot = (banner ? -0.5f : -0.75f) + 0.45f * k + 0.16f * Mathf.Sin(l.x * (1.7f + 0.5f * k) + w + k * 2f), h = l.y - foot;
                if (h < -0.06f) continue;
                float fold = 0.4f + 0.6f * Fbm(new Vector2(l.x * (4f + k) + 0.3f * Mathf.Sin(w + k), k * 9f) + LoopCircle(0.25f));
                Color light = Color.Lerp(k == 1 ? ThemeArt.C(0xFF6AC0) : ThemeArt.C(0x3CF0CC), ThemeArt.C(0x8A5AFF), Mathf.Clamp01(h * 1.5f));
                col += light * (Mathf.Exp(-h * 2f) * Mathf.Clamp01((h + 0.06f) * 12f) * fold * 0.42f);
            }
            col += Sparkles(l * 2.1f + new Vector2(0.3f, 0.6f), Color.white, 0.42f, 0.05f, T) * 0.85f;

            Vector2 m = BothEnds(l, cell, 2.5f) - new Vector2(0f, banner ? -0.28f : -0.10f);
            float r = m.magnitude, a = Mathf.Atan2(m.y, m.x), beat = Mathf.Sin(w);
            float rays = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(a * 8f), 10f);
            col += s.c * (Mathf.Exp(-r * 2.6f) * 0.55f + rays * Mathf.Exp(-r * 1.5f) * (0.24f + 0.08f * Mathf.Sin(w + 1f)));

            float size = banner ? 1.0f : 0.80f, lift = (banner ? 6f : 28f) + 5f * beat; // on a tall card the wings sweep up
            Vector2 q = EmojiArt.Rotate(new Vector2(Mathf.Abs(m.x) - 0.05f, m.y), lift) / size;
            if (!banner)
            {
                Vector2 low = EmojiArt.Rotate(new Vector2(Mathf.Abs(m.x) - 0.04f, -m.y - 0.04f), 34f + 4f * beat) / (size * 0.66f); // and a smaller pair below
                col = ThemeArt.Over(col, ThemeArt.Wing(low, 1f / (cell * size * 0.66f), 0.92f - 0.06f * beat, T + 0.5f));
            }
            col = ThemeArt.Over(col, ThemeArt.Wing(q, 1f / (cell * size), 0.95f + 0.07f * beat, T + 0.001f));

            float glow = 1f + 0.12f * Mathf.Sin(w * 2f), star = ThemeArt.SharpStar(m / (0.34f * glow));
            col += s.c * (Mathf.Exp(-r * 7f) * 0.7f);
            col = Color.Lerp(col, Color.Lerp(Color.white, s.c, Mathf.Clamp01(r * 3f)), Cover(star * 0.34f * cell));
            if (!banner)
            {
                Vector2 crown = (m - new Vector2(0f, 0.80f + 0.02f * beat)) / 0.27f;
                if (Mathf.Abs(crown.x) < 1f && Mathf.Abs(crown.y) < 1f) col = ThemeArt.Over(col, ThemeArt.StarCrown(crown, 1f / (cell * 0.27f)));
            }
            return col;
        }
    }
}
