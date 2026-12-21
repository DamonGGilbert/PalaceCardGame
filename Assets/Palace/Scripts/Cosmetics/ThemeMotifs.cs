using UnityEngine;

namespace Palace
{
    // The pictures on the Sunset Drive, Vapor Dream, Momo Pop and Crimson Clan card backs, banners and tables.
    public static partial class CodeCosmetics
    {
        private static float Now => loopT < 0f ? 0f : loopT;

        // The floor of a synthwave scene: how far away a point below the horizon is, and how many grid squares one pixel covers.
        private static void Floor(Vector2 l, float horizon, float cell, out float z, out float x, out float perPixel)
        {
            float depth = horizon - l.y + 0.02f;
            z = 0.35f / depth;
            x = l.x * z;
            perPixel = 0.35f / (depth * depth) / cell;
        }

        // Sunset Drive: a striped sun sinking behind neon wire mountains, a grid road rushing towards you.
        private static Color Outrun(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = Now;
            const float H = -0.12f;
            Color col;
            if (l.y >= H)
            {
                float up = Mathf.Clamp01((l.y - H) / 1.3f);
                col = Color.Lerp(Color.Lerp(b, ThemeArt.C(0xFF9A4A), 0.35f), a, Smooth(0f, 0.9f, up));
                col += Sparkles(l * 2.5f + new Vector2(0.3f, 0.1f), Color.white, 0.18f, 0.07f, T) * Smooth(0.35f, 0.9f, up);
                col = ThemeArt.Over(col, ThemeArt.RetroSun((l - new Vector2(0f, H + 0.26f)) / 0.78f, 1f / (cell * 0.78f), T));

                // two ranges of wire mountains, low in the middle so the sun shows
                float side = Smooth(0.25f, 0.95f, Mathf.Abs(l.x));
                float k1 = l.x * 1.7f + 0.37f, k2 = l.x * 2.6f + 0.81f;
                float h1 = (1f - Mathf.Abs(Frac(k1) - 0.5f) * 2f) * (0.2f + 0.34f * Hash(Mathf.FloorToInt(k1), 3)) * side;
                float h2 = (1f - Mathf.Abs(Frac(k2) - 0.5f) * 2f) * (0.12f + 0.2f * Hash(Mathf.FloorToInt(k2), 8)) * side;
                float ridge1 = H + h1, ridge2 = H + h2;
                if (l.y < Mathf.Max(ridge1, ridge2))
                {
                    bool front = l.y < ridge2;
                    float ridge = front ? ridge2 : ridge1, kk = front ? k2 : k1, per = front ? 2.6f : 1.7f;
                    col = Color.Lerp(a * 0.35f, Color.Lerp(a, b, 0.3f) * 0.6f, Mathf.Clamp01((l.y - H) * 3f));
                    float edgePx = (ridge - l.y) * cell, facetPx = Mathf.Abs(Frac(kk) - 0.5f) / per * cell;
                    col = Color.Lerp(col, c, Cover(edgePx - 1f) + Mathf.Exp(-edgePx * 0.12f) * 0.35f);
                    col = Color.Lerp(col, c, Cover(facetPx - 0.6f) * 0.55f);
                }
            }
            else
            {
                Floor(l, H, cell, out float z, out float x, out float perPixel);
                float depth = H - l.y;
                col = Color.Lerp(a * 0.3f, Color.Lerp(a, b, 0.45f), Mathf.Exp(-depth * 5f));
                col += b * (Mathf.Exp(-Mathf.Abs(l.x) * 2.2f) * Mathf.Exp(-depth * 7f) * 0.45f); // the sun's glow on the road
                float fz = Frac(z * 3f + T), fx = Frac(x * 1.5f + 0.5f);
                float across = Mathf.Min(fz, 1f - fz) / Mathf.Max(0.0001f, perPixel * 3f);
                float along = Mathf.Min(fx, 1f - fx) / Mathf.Max(0.0001f, z * 1.5f / cell);
                float fade = Mathf.Clamp01(1.2f - perPixel * 3f * 5f);
                float line = Mathf.Max(Cover(across - 0.9f), Cover(along - 0.9f));
                col = Color.Lerp(col, Color.Lerp(c, Color.white, 0.25f), line * fade);
                col += c * (Mathf.Exp(-Mathf.Min(across, along) * 0.22f) * 0.3f * fade);
                col = Color.Lerp(col, Color.Lerp(b, ThemeArt.C(0xFF9A4A), 0.3f), Mathf.Exp(-depth * 18f) * 0.7f); // haze on the horizon
            }
            return col;
        }

        // Vapor Dream: pastel sunset, a neon triangle round a soft sun, palms either side, a checked floor, and a glitch rolling down.
        private static Color Vapor(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c, peach = ThemeArt.C(0xFFD09A), palm = ThemeArt.C(0x2A0F48);
            float T = Now;
            const float H = -0.2f;
            float glitchY = Mathf.Lerp(-1.7f, 1.7f, T);
            bool glitch = loopT >= 0f && Mathf.Abs(l.y - glitchY) < 0.06f;
            if (glitch) l.x += 0.07f;
            Color col;
            if (l.y >= H)
            {
                float up = Mathf.Clamp01((l.y - H) / 1.4f);
                col = up < 0.35f ? Color.Lerp(peach, b, up / 0.35f) : Color.Lerp(b, a, Smooth(0.35f, 1f, up));
                col += Sparkles(l * 2.2f + new Vector2(0.6f, 0.2f), Color.white, 0.12f, 0.06f, T) * Smooth(0.5f, 1f, up);
                // the soft sun, then the floating triangle round it
                Vector2 sunAt = new Vector2(0f, H + 0.5f + Mathf.Sin(T * Mathf.PI * 2f) * 0.03f);
                float sun = (l - sunAt).magnitude - 0.34f;
                col = Color.Lerp(col, Color.Lerp(ThemeArt.C(0xFF5FB0), ThemeArt.C(0xFFF0A0), Mathf.Clamp01((l.y - sunAt.y) * 1.6f + 0.5f)), Cover(sun * cell));
                col += b * (Mathf.Exp(-Mathf.Max(0f, sun) * 6f) * 0.25f);
                Vector2 t = (l - sunAt) / 0.56f;
                float tri = Mathf.Max(Mathf.Max(-t.y - 0.5f, t.y * 0.5f + Mathf.Abs(t.x) * 0.866f - 0.5f), -9f) * 0.56f;
                float ring = Mathf.Abs(tri) - 0.012f;
                col = Color.Lerp(col, Color.Lerp(c, Color.white, 0.4f), Cover(ring * cell));
                col += c * (Mathf.Exp(-Mathf.Abs(tri) * cell * 0.08f) * 0.45f);
            }
            else
            {
                Floor(l, H, cell, out float z, out float x, out float perPixel);
                float depth = H - l.y;
                bool odd = ((Mathf.FloorToInt(z * 4f + T * 2f) + Mathf.FloorToInt(x * 2.5f)) & 1) == 1;
                Color tile = odd ? Color.Lerp(b, Color.white, 0.35f) * 0.85f : a * 0.55f, blur = Color.Lerp(Color.Lerp(b, Color.white, 0.35f) * 0.85f, a * 0.55f, 0.5f);
                col = Color.Lerp(tile, blur, Mathf.Clamp01(perPixel * 40f));
                col = Color.Lerp(col, peach, Mathf.Exp(-depth * 14f) * 0.8f);
            }
            // palms either side
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 g = new Vector2((l.x - side * 0.92f) * -side, l.y - (H + 0.5f)) / 0.72f;
                float d = ThemeArt.PalmDistance(g, T + side * 0.25f) * 0.72f;
                col = Color.Lerp(col, palm, Cover(d * cell));
            }
            if (glitch) col = Color.Lerp(col, l.y > glitchY ? c : b, 0.35f);
            col *= 0.94f + 0.06f * (Frac(l.y * cell / 3f) > 0.5f ? 1f : 0f); // faint scan lines
            return col;
        }

        // Momo Pop's pattern: pink with tumbling sakura petals, little hearts and sparkles.
        private static Color Sakura(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = Now;
            Color col = Color.Lerp(a, Color.Lerp(a, c, 0.45f), Mathf.Clamp01(0.5f + l.y * 0.25f));
            Vector2 dots = Local(l * 2.4f, true);
            col = Color.Lerp(col, Color.Lerp(a, Color.white, 0.5f), Cover((dots.magnitude - 0.09f) * cell / 2.4f) * 0.5f);
            const float k = 1.5f;
            Vector2 pq = l * k + new Vector2(0f, T * 2f);
            int ix = Mathf.FloorToInt(pq.x + ((Mathf.FloorToInt(pq.y) & 1) == 1 ? 0.5f : 0f)), iy = Mathf.FloorToInt(pq.y) & 1;
            Vector2 local = Local(pq, true);
            float h = Hash(ix + 17, iy + 3);
            Vector2 at = local - new Vector2(Hash(ix, iy + 9) - 0.5f, Hash(ix + 4, iy) - 0.5f) * 0.4f;
            float px = cell / k;
            if (h < 0.5f)
            {
                Vector2 r = EmojiArt.Rotate(at, h * 720f + T * 360f) / 0.17f;
                float d = ThemeArt.PetalDistance(r) * 0.17f;
                col = Part(col, d, Color.Lerp(b, Color.white, Hash(ix + 2, iy + 5) * 0.45f), Color.Lerp(b, Color.black, 0.35f), px, 0.4f);
            }
            else if (h < 0.68f)
            {
                float d = ThemeArt.HeartDistance(at / 0.13f) * 0.13f;
                col = Part(col, d, Color.Lerp(b, ThemeArt.C(0xFF3E7E), 0.6f), Color.Lerp(b, Color.black, 0.4f), px, 0.4f);
            }
            return col + Sparkles(l * 1.8f + new Vector2(0.4f, 0.7f), Color.white, 0.14f, 0.09f, T);
        }

        // Momo herself in the middle of the petals, blinking now and then.
        private static Color ChibiScene(ArtStyle s, Vector2 l, float cell)
        {
            Color col = Sakura(s, l, cell);
            float T = Now;
            const float size = 0.95f;
            Vector2 g = (l - new Vector2(0f, -0.04f + Mathf.Sin(T * Mathf.PI * 4f) * 0.025f)) / size;
            bool blink = T > 0.46f && T < 0.5f;
            Color glow = new Color(1f, 1f, 1f, 0.5f * Mathf.Clamp01(1.2f - g.magnitude));
            col = ThemeArt.Over(col, glow);
            return ThemeArt.Over(col, ThemeArt.Chibi(g, 1f / (cell * size), false, blink));
        }

        // Crimson Clan: two koi circling under a blood-red moon, over gold-lined waves, with dark red petals falling.
        private static Color Koi(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = Now;
            Color col = Color.Lerp(a, a * 1.6f + new Color(0.02f, 0f, 0.03f), Mathf.Clamp01(0.5f + l.y * 0.3f));

            // the waves (seigaiha): fans of rings, each row in front of the one above
            const float R = 0.5f, rowH = 0.25f, scale = 2.4f;
            Vector2 w = l * scale;
            int top = Mathf.FloorToInt(w.y / rowH);
            for (int j = top - 2; j <= top; j++)
            {
                float cy = j * rowH;
                if (w.y < cy) continue;
                float shift = (j & 1) == 1 ? 0.5f : 0f;
                float cx = Mathf.Round(w.x - shift) + shift;
                float dist = (w - new Vector2(cx, cy)).magnitude;
                if (dist >= R) continue;
                float ring = Mathf.Abs(Frac(dist / R * 3.5f) - 0.5f) * 2f;
                col = Color.Lerp(a * 1.25f, a * 0.85f, dist / R);
                col = Color.Lerp(col, c * 0.55f, Cover((1f - ring) * R / 3.5f * cell / scale - 0.7f) * 0.5f);
                col = Color.Lerp(col, c * 0.7f, Cover((R - dist) / scale * cell - 0.8f) * 0.8f);
                break;
            }

            // the moon, with a red glow
            float moon = (l - new Vector2(0f, 0.18f)).magnitude - 0.58f;
            col += b * (Mathf.Exp(-Mathf.Max(0f, moon) * 4f) * 0.35f);
            col = Color.Lerp(col, Color.Lerp(b, b * 0.6f, Mathf.Clamp01(-l.y * 0.8f + 0.5f)), Cover(moon * cell) * 0.92f);

            // the koi, chasing each other round
            for (int k = 0; k < 2; k++)
            {
                float ang = (T + k * 0.5f) * Mathf.PI * 2f;
                Vector2 at = new Vector2(Mathf.Cos(ang) * 0.5f, Mathf.Sin(ang) * 0.42f - 0.02f);
                Vector2 dir = new Vector2(-Mathf.Sin(ang) * 0.5f, Mathf.Cos(ang) * 0.42f);
                float heading = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                Vector2 g = EmojiArt.Rotate(l - at, heading) / 0.4f;
                Color fish = k == 0 ? ThemeArt.Koi(g, 1f / (cell * 0.4f), T * 3f, b, ThemeArt.C(0xFFF6EC))
                                    : ThemeArt.Koi(g, 1f / (cell * 0.4f), T * 3f + 0.5f, c, ThemeArt.C(0x2A2230));
                col = ThemeArt.Over(col, fish);
            }

            // dark red petals drifting down
            Vector2 pq = l * 1.2f + new Vector2(0f, T * 2f);
            Vector2 local = Local(pq, true);
            int ix = Mathf.FloorToInt(pq.x), iy = Mathf.FloorToInt(pq.y) & 1;
            if (Hash(ix + 31, iy) < 0.3f)
            {
                Vector2 r = EmojiArt.Rotate(local, Hash(ix, iy + 2) * 360f + T * 360f) / 0.11f;
                col = Part(col, ThemeArt.PetalDistance(r) * 0.11f, Color.Lerp(b, ThemeArt.C(0xFF6A7A), 0.4f), a, cell / 1.2f, 0.3f);
            }
            return col;
        }
    }
}
