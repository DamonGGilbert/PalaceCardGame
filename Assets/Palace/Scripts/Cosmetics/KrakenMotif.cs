using UnityEngine;

namespace Palace
{
    // The picture on the Kraken card back, banner and table: the beast in deep water, its arms curling and uncurling.
    public static partial class CodeCosmetics
    {
        [System.ThreadStatic] private static ThemeArt.Arm[] beast; // this frame's arms, one set per painter thread
        [System.ThreadStatic] private static float beastTime, beastReach;

        private static ThemeArt.Arm[] BeastArms(float T, float reach)
        {
            if (beast != null && beastTime == T && beastReach == reach) return beast;
            beastTime = T;
            beastReach = reach;
            beast = new ThemeArt.Arm[8];
            // from the back ones to the front ones: root, heading, length, thickness, curl
            var plan = new[]
            {
                (new Vector2(-0.24f, 0.12f), 158f, 1.45f, 0.085f, -0.85f), (new Vector2(-0.2f, 0f), 196f, 1.35f, 0.095f, -0.95f),
                (new Vector2(-0.14f, -0.06f), 226f, 1.45f, 0.1f, -0.9f), (new Vector2(-0.06f, -0.1f), 256f, 1.35f, 0.105f, -0.95f)
            };
            for (int i = 0; i < 4; i++)
            {
                var (root, heading, length, thick, curl) = plan[i];
                float bend = 1f + 0.14f * Mathf.Sin((T + i * 0.27f) * Mathf.PI * 2f), other = 1f + 0.14f * Mathf.Sin((T + i * 0.27f + 0.4f) * Mathf.PI * 2f);
                beast[i * 2] = ThemeArt.Tentacle(root, heading, length * reach, thick, curl * bend, 0.35f, T + i * 0.21f);
                beast[i * 2 + 1] = ThemeArt.Tentacle(new Vector2(-root.x, root.y), 180f - heading, length * reach, thick, -curl * other, 0.35f, T + i * 0.21f + 0.35f);
            }
            return beast;
        }

        private static Color Kraken(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = Now, w = T * Mathf.PI * 2f;

            // deep water, with light slanting down from the top
            float down = Mathf.Clamp01((1.3f - l.y) / 2.6f);
            Color sea = Color.Lerp(a, ThemeArt.C(0x1C8C98), 0.55f);
            Color col = Color.Lerp(sea, a * 0.55f, Mathf.Pow(down, 0.7f));
            float shaft = Mathf.Sin((l.x + l.y * 0.35f) * 4.2f + 0.5f * Mathf.Sin(w)) + 0.6f * Mathf.Sin((l.x + l.y * 0.35f) * 9.1f - Mathf.Sin(w + 1f));
            col += ThemeArt.C(0x7FF0E4) * (Mathf.Clamp01(shaft * 0.5f) * 0.16f * (1f - down));
            float net = Mathf.Abs(Fbm(l * 2.4f + LoopCircle(0.12f)) - 0.5f);
            col += ThemeArt.C(0x3FD0C8) * (Mathf.Exp(-net * 38f) * 0.13f * (1f - down * 0.6f));

            for (int k = 0; k < 2; k++) // bubbles going up
            {
                float across = k == 0 ? 3.4f : 5.6f, x = l.x * across + k * 0.43f;
                int column = Mathf.FloorToInt(x);
                float y = l.y * across * 0.5f - T + Hash(column, 31 + k);
                int row = Mathf.FloorToInt(y);
                float size = 0.07f + 0.1f * Hash(column + 5, k + 9);
                var d = new Vector2(Frac(x) - 0.5f + 0.12f * Mathf.Sin(w + column), (Frac(y) - 0.5f) * 2f);
                float ring = Mathf.Abs(d.magnitude - size) / across * cell - 0.5f;
                if (Hash(column * 7 + 3, k) < 0.55f) col = Color.Lerp(col, ThemeArt.C(0xC4FFF6), Cover(ring) * 0.6f);
            }

            // the beast: one in the middle, or on a banner one at each end so the name is clear
            bool banner = cell < 60f, table = cell > 200f;
            Vector2 m = banner ? new Vector2(Mathf.Abs(l.x) - 2.45f, l.y + 0.12f) : l + new Vector2(0f, table ? 0f : 0.05f);
            m.y -= 0.03f * Mathf.Sin(w);
            float zoom = banner ? 0.9f : 1f;
            m /= zoom;
            float px = 1f / (cell * zoom), glow = 0.5f + 0.5f * Mathf.Sin(w);
            Color art = Color.clear;
            var arms = BeastArms(T, table ? 1.75f : 1f);
            for (int i = 0; i < arms.Length; i++) ThemeArt.LayArm(ref art, arms[i], m, px, b * (i < 2 ? 0.7f : i < 4 ? 0.85f : 1f), c);
            const float head = 0.5f;
            Color face = ThemeArt.KrakenHead((m - new Vector2(0f, 0.28f)) / head, px / head, b, glow);
            ThemeArt.Lay(ref art, face, -px, px);
            float halo = Mathf.Exp(-m.sqrMagnitude * 1.6f);
            col += ThemeArt.C(0x2FB8B4) * (halo * 0.22f);
            return ThemeArt.Over(col, art);
        }
    }
}
