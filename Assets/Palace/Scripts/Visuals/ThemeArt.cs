using UnityEngine;

namespace Palace
{
    // Original drawings for the Sunset Drive, Vapor Dream, Momo Pop and Crimson Clan sets, shared by their sprites and their card backs.
    // p runs -1 to 1 across the picture; px is one pixel in those units. Each returns a colour with its own alpha.
    public static class ThemeArt
    {
        private static Vector2 V(float x, float y) => new Vector2(x, y);
        public static Color C(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);
        private static float Circle(Vector2 p, float x, float y, float r) => (p - V(x, y)).magnitude - r;
        private static float Oval(Vector2 p, float x, float y, float rx, float ry) => (V((p.x - x) / rx, (p.y - y) / ry).magnitude - 1f) * Mathf.Min(rx, ry);
        private static float Line(Vector2 p, float ax, float ay, float bx, float by, float half) => EmojiArt.Segment(p, V(ax, ay), V(bx, by)) - half;
        private static float Min(float a, float b) => Mathf.Min(a, b);
        private static Vector2 Turn(Vector2 p, float degrees) => EmojiArt.Rotate(p, degrees);

        // Paints a shape over what's there, smoothed over one pixel.
        public static void Lay(ref Color dst, Color src, float d, float px)
        {
            float a = Mathf.Clamp01(0.5f - d / px) * src.a;
            if (a <= 0f) return;
            float outA = a + dst.a * (1f - a);
            Color rgb = (src * a + dst * dst.a * (1f - a)) / Mathf.Max(outA, 0.0001f);
            dst = new Color(rgb.r, rgb.g, rgb.b, outA);
        }

        // Puts a drawing (with its own alpha) over a solid background.
        public static Color Over(Color under, Color art) => new Color(
            Mathf.Lerp(under.r, art.r, art.a), Mathf.Lerp(under.g, art.g, art.a), Mathf.Lerp(under.b, art.b, art.a), under.a);

        private static readonly Color Ink = new Color(0.16f, 0.08f, 0.16f);

        // Momo: a chibi girl with pink twin tails, big violet eyes and a star clip. wink closes her left eye; blink closes both.
        public static Color Chibi(Vector2 p, float px, bool wink, bool blink)
        {
            Color c = Color.clear, hair = C(0xFF86C2), hairDark = C(0xD9579C), skin = C(0xFFE8DC); float edge = px * 2.2f;
            // twin tails, tied with red bows
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 t = Turn(p - V(side * 0.62f, -0.12f), side * -14f);
                float tail = Oval(t, 0f, 0f, 0.2f, 0.44f);
                Lay(ref c, Ink, tail - edge, px);
                Lay(ref c, Color.Lerp(hair, hairDark, Mathf.Clamp01(-t.y * 1.2f + 0.3f)), tail, px);
                float bow = Min(Oval(p, side * 0.52f, 0.3f, 0.1f, 0.07f), Oval(p, side * 0.66f, 0.36f, 0.08f, 0.06f));
                Lay(ref c, Ink, bow - edge, px);
                Lay(ref c, C(0xE8364A), bow, px);
            }
            // a little hoodie
            float body = Oval(p, 0f, -0.86f, 0.36f, 0.28f);
            Lay(ref c, Ink, body - edge, px);
            Lay(ref c, Color.Lerp(C(0xBFA8FF), C(0x9A80F0), Mathf.Clamp01(-0.9f - p.y + 0.2f)), body, px);
            float neckBow = Min(Oval(p, -0.08f, -0.66f, 0.08f, 0.05f), Oval(p, 0.08f, -0.66f, 0.08f, 0.05f));
            Lay(ref c, Ink, neckBow - edge, px);
            Lay(ref c, C(0xE8364A), neckBow, px);
            Lay(ref c, C(0xB8202E), Circle(p, 0f, -0.66f, 0.035f), px);
            // hair behind the face, then the face
            float back = Circle(p, 0f, 0.12f, 0.6f);
            Lay(ref c, Ink, back - edge, px);
            Lay(ref c, hairDark, back, px);
            float face = Oval(p, 0f, -0.02f, 0.47f, 0.44f);
            Lay(ref c, Ink, face - edge, px);
            Lay(ref c, skin, face, px);
            // side locks and bangs
            for (int side = -1; side <= 1; side += 2)
            {
                float lockD = Oval(p, side * 0.43f, -0.08f, 0.09f, 0.3f);
                Lay(ref c, Ink, lockD - edge, px);
                Lay(ref c, hair, lockD, px);
            }
            float fringe = Mathf.Max(back + 0.02f, (0.2f - 0.09f * Mathf.Abs(Mathf.Sin(p.x * 7.5f + 0.4f))) - p.y);
            Lay(ref c, Ink, fringe - edge, px);
            Lay(ref c, Color.Lerp(hair, Color.white, Mathf.Clamp01((p.y - 0.45f) * 1.5f) * 0.35f), fringe, px);
            Lay(ref c, new Color(1f, 1f, 1f, 0.55f), Line(p, -0.3f, 0.5f, -0.12f, 0.6f, 0.025f), px); // shine on the hair
            // the star clip
            {
                Vector2 s = p - V(0.33f, 0.42f);
                float a = Mathf.Atan2(s.y, s.x), r = s.magnitude, k = Mathf.Cos(5f * (a - Mathf.PI * 0.5f));
                float star = r - (0.075f + 0.035f * k);
                Lay(ref c, Ink, star - edge, px);
                Lay(ref c, C(0xFFD84A), star, px);
            }
            // eyes
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.19f, y = -0.06f;
                bool shut = blink || (wink && side < 0);
                if (shut)
                {
                    // a happy closed eye: ^
                    Lay(ref c, Ink, Min(Line(p, x - 0.09f, y - 0.02f, x, y + 0.05f, 0.022f), Line(p, x, y + 0.05f, x + 0.09f, y - 0.02f, 0.022f)), px);
                    continue;
                }
                float eye = Oval(p, x, y, 0.105f, 0.135f);
                Lay(ref c, Ink, eye - edge * 1.4f, px);
                Lay(ref c, Color.Lerp(C(0xD9C2FF), C(0x6A3CD8), Mathf.Clamp01((y + 0.1f - p.y) * 4f)), eye, px);
                Lay(ref c, C(0x2A1250), Oval(p, x, y - 0.01f, 0.055f, 0.075f), px);
                Lay(ref c, Color.white, Circle(p, x - 0.035f, y + 0.05f, 0.035f), px);
                Lay(ref c, Color.white, Circle(p, x + 0.04f, y - 0.06f, 0.018f), px);
                Lay(ref c, Ink, Line(p, x - 0.1f, y + 0.12f, x + 0.08f, y + 0.15f, 0.016f), px); // lash line
            }
            // blush and a small open smile
            for (int side = -1; side <= 1; side += 2) Lay(ref c, new Color(1f, 0.45f, 0.6f, 0.55f), Oval(p, side * 0.31f, -0.2f, 0.08f, 0.04f), px);
            float mouth = Mathf.Max(Oval(p, 0f, -0.25f, 0.06f, 0.05f), p.y + 0.25f);
            Lay(ref c, Ink, mouth - px * 1.2f, px);
            Lay(ref c, C(0xE4566E), mouth, px);
            return c;
        }

        // A koi swimming right: white with red patches, fins and a forked tail. sway bends it.
        public static Color Koi(Vector2 p, float px, float sway, Color patch, Color body)
        {
            Color c = Color.clear; float edge = px * 2f;
            p.y -= Mathf.Sin(p.x * 3f - sway * Mathf.PI * 2f) * 0.07f * Mathf.Clamp01(0.6f - p.x);
            float width = 0.2f * Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(p.x - 0.1f) / 0.72f, 2f)) + 0.01f;
            float fish = Mathf.Max((Mathf.Abs(p.y) - width) * 0.9f, Mathf.Abs(p.x - 0.1f) - 0.72f);
            float tail = Mathf.Max(Mathf.Max(-p.x - 0.95f, p.x + 0.52f), Mathf.Abs(p.y) - (-p.x - 0.5f) * 0.9f);
            float fins = Min(Oval(Turn(p - V(0.18f, -0.2f), 35f), 0f, 0f, 0.13f, 0.06f), Oval(Turn(p - V(0.18f, 0.2f), -35f), 0f, 0f, 0.13f, 0.06f));
            float all = Min(Min(fish, tail), fins);
            Lay(ref c, Ink, all - edge, px);
            Lay(ref c, new Color(body.r, body.g, body.b, 0.85f), Min(tail, fins), px);
            Lay(ref c, body, fish, px);
            float spots = Min(Min(Circle(p, 0.42f, 0.05f, 0.12f), Circle(p, 0.05f, -0.06f, 0.13f)), Circle(p, -0.3f, 0.04f, 0.09f));
            Lay(ref c, patch, Mathf.Max(spots, fish), px);
            Lay(ref c, Ink, Circle(p, 0.6f, 0.07f, 0.03f), px);
            Lay(ref c, new Color(1f, 1f, 1f, 0.5f), Line(p, -0.1f, 0.1f, 0.35f, 0.13f, 0.015f), px);
            return c;
        }

        // An oni mask: red face, ivory horns, gold eyes, a fanged grin. Our own drawing of the folk mask.
        public static Color Oni(Vector2 p, float px)
        {
            Color c = Color.clear, red = C(0xC8162C), dark = C(0x6A0614); float edge = px * 2.4f;
            for (int side = -1; side <= 1; side += 2)
            {
                float horn = Line(p, side * 0.32f, 0.45f, side * 0.6f, 0.95f, 0.02f) - 0.09f * Mathf.Clamp01((0.95f - p.y) / 0.5f);
                Lay(ref c, Ink, horn - edge, px);
                Lay(ref c, Color.Lerp(C(0xFFF4D8), C(0xD8B47A), Mathf.Clamp01((0.9f - p.y) * 1.6f)), horn, px);
            }
            float face = Mathf.Max(Oval(p, 0f, -0.02f, 0.66f, 0.72f), -p.y - 0.78f);
            Lay(ref c, Ink, face - edge, px);
            Lay(ref c, Color.Lerp(red, dark, Mathf.Clamp01(p.magnitude - 0.25f)), face, px);
            Lay(ref c, new Color(1f, 0.55f, 0.5f, 0.35f), Oval(p, -0.22f, 0.36f, 0.22f, 0.12f), px); // shine on the brow
            for (int side = -1; side <= 1; side += 2)
            {
                Lay(ref c, Ink, Line(p, side * 0.08f, 0.2f, side * 0.48f, 0.34f, 0.055f), px); // angry brows
                float eye = Mathf.Max(Oval(p, side * 0.27f, 0.08f, 0.16f, 0.09f), (p.y - 0.08f) - side * (p.x - side * 0.27f) * 0.6f - 0.03f);
                Lay(ref c, Ink, eye - edge, px);
                Lay(ref c, C(0xFFD23A), eye, px);
                Lay(ref c, Ink, Circle(p, side * 0.25f, 0.06f, 0.035f), px);
                Lay(ref c, new Color(0.3f, 0.02f, 0.05f, 0.6f), Line(p, side * 0.5f, -0.05f, side * 0.4f, -0.3f, 0.02f), px); // cheek lines
            }
            Lay(ref c, Ink, Line(p, -0.06f, -0.12f, 0.06f, -0.12f, 0.04f), px); // nostrils
            float mouth = Oval(p, 0f, -0.42f, 0.4f, 0.16f);
            Lay(ref c, Ink, mouth - edge, px);
            Lay(ref c, C(0x2A0208), mouth, px);
            float teeth = Mathf.Max(mouth, Mathf.Abs(p.y + 0.42f) - 0.045f);
            Lay(ref c, C(0xFFF6E6), teeth, px);
            for (int side = -1; side <= 1; side += 2)
            {
                float fang = Mathf.Max(Mathf.Max(Mathf.Abs(p.x - side * 0.22f) - (p.y + 0.56f) * 0.45f, -(p.y + 0.56f)), p.y + 0.3f);
                Lay(ref c, Ink, fang - px * 1.5f, px);
                Lay(ref c, Color.white, fang, px);
            }
            return c;
        }

        // A red paper lantern with black caps and a gold crest.
        public static Color Lantern(Vector2 p, float px)
        {
            Color c = Color.clear; float edge = px * 2f;
            Lay(ref c, new Color(1f, 0.4f, 0.2f, 0.35f), Oval(p, 0f, 0f, 0.8f, 0.9f) + 0.1f, px * 30f); // its glow
            float paper = Oval(p, 0f, 0f, 0.5f, 0.66f);
            Lay(ref c, Ink, paper - edge, px);
            Lay(ref c, Color.Lerp(C(0xFF5A3A), C(0xA80E20), Mathf.Clamp01(Mathf.Abs(p.x) * 1.8f)), paper, px);
            for (int i = -3; i <= 3; i++) Lay(ref c, new Color(0.4f, 0.03f, 0.06f, 0.55f), Mathf.Max(Mathf.Abs(p.y - i * 0.17f) - 0.008f, paper), px);
            Lay(ref c, C(0xF0C060), Mathf.Abs(Circle(p, 0f, 0f, 0.17f)) - 0.03f, px);
            for (int side = -1; side <= 1; side += 2)
            {
                float cap = Oval(p, 0f, side * 0.66f, 0.28f, 0.08f);
                Lay(ref c, Ink, cap, px);
            }
            Lay(ref c, Ink, Line(p, 0f, 0.7f, 0f, 0.95f, 0.02f), px);
            Lay(ref c, C(0xF0C060), Line(p, 0f, -0.72f, 0f, -0.95f, 0.035f), px); // tassel
            return c;
        }

        // A katana pointing up and right: steel blade with a bright edge, a gold guard and a wrapped black grip.
        public static Color Katana(Vector2 p, float px)
        {
            Color c = Color.clear;
            Vector2 q = Turn(p, -45f); // along the blade is +y
            float bend = q.y * q.y * 0.03f;
            float blade = Mathf.Max(Mathf.Abs(q.x - bend) - 0.045f, Mathf.Max(-q.y - 0.42f, q.y - 1.25f + Mathf.Abs(q.x - bend) * 2f));
            Lay(ref c, Ink, blade - px * 1.6f, px);
            Lay(ref c, Color.Lerp(C(0xC9D2DC), Color.white, Mathf.Clamp01((q.x - bend) * 12f + 0.5f)), blade, px);
            Lay(ref c, new Color(1f, 1f, 1f, 0.9f), Mathf.Max(Mathf.Abs(q.x - bend - 0.03f) - 0.008f, blade), px);
            float guard = Oval(q, 0f, -0.44f, 0.12f, 0.04f);
            Lay(ref c, Ink, guard - px * 1.6f, px);
            Lay(ref c, C(0xE2B24A), guard, px);
            float grip = Mathf.Max(Mathf.Abs(q.x) - 0.05f, Mathf.Max(q.y + 0.47f, -q.y - 0.95f));
            Lay(ref c, Ink, grip - px * 1.6f, px);
            Lay(ref c, C(0x2A2030), grip, px);
            float wrap = Mathf.Abs(Mathf.Repeat(q.y * 14f + q.x * 10f, 1f) - 0.5f) - 0.25f;
            Lay(ref c, C(0x8A1020), Mathf.Max(grip + 0.012f, wrap * 0.05f), px);
            return c;
        }

        // A synthwave sun: yellow at the top to hot pink below, with bands cut out of its lower half, and a pink haze.
        public static Color RetroSun(Vector2 p, float px, float slide)
        {
            Color c = Color.clear;
            float r = p.magnitude;
            Lay(ref c, new Color(1f, 0.25f, 0.6f, 0.45f * Mathf.Clamp01(1f - (r - 0.7f) * 3.5f)), r - 1f, px);
            float sun = r - 0.7f;
            float band = Mathf.Repeat(p.y * 9f + slide, 1f), cut = Mathf.Clamp01((-p.y + 0.05f) * 1.4f) * 0.55f;
            if (p.y < 0.05f && band < cut) sun = Mathf.Max(sun, Mathf.Min(band, cut - band) / 9f);
            Lay(ref c, Color.Lerp(C(0xFF2E8A), C(0xFFE45A), Mathf.Clamp01(p.y * 0.8f + 0.6f)), sun, px);
            return c;
        }

        // A palm tree silhouette (white, to tint), trunk from the bottom, fronds drooping from the crown. sway 0-1 moves the fronds.
        public static float PalmDistance(Vector2 p, float sway)
        {
            float s = Mathf.Sin(sway * Mathf.PI * 2f) * 0.04f;
            // a gently curved trunk, thinner at the top
            float trunk = 9f;
            Vector2 a = V(0.15f, -1f);
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 6f;
                Vector2 b = V(0.15f - 0.22f * t * t + s * t, -1f + 1.3f * t);
                trunk = Min(trunk, EmojiArt.Segment(p, a, b) - (0.055f - 0.025f * t));
                a = b;
            }
            Vector2 crown = a;
            float fronds = 9f;
            for (int f = 0; f < 7; f++)
            {
                float ang = (-160f + f * 47f) * Mathf.Deg2Rad;
                Vector2 dir = V(Mathf.Cos(ang), Mathf.Sin(ang) * 0.5f + 0.35f);
                Vector2 prev = crown;
                for (int k = 1; k <= 5; k++)
                {
                    float t = k / 5f;
                    Vector2 next = crown + dir * (0.62f * t) + V(s * t * 2f, -0.32f * t * t);
                    fronds = Min(fronds, EmojiArt.Segment(p, prev, next) - 0.05f * Mathf.Sin(t * Mathf.PI) - 0.008f);
                    prev = next;
                }
            }
            return Min(trunk, Min(fronds, Circle(p, crown.x, crown.y, 0.06f)));
        }

        // A sakura petal (pointing up, notched at the top), as a distance.
        public static float PetalDistance(Vector2 p)
        {
            float body = Oval(p, 0f, -0.05f, 0.5f, 0.78f);
            float notch = Circle(p, 0f, 0.86f, 0.22f);
            return Mathf.Max(body, -notch);
        }

        // A heart, as a distance (about the size of a unit circle).
        public static float HeartDistance(Vector2 p)
        {
            p.y -= 0.1f;
            p.x = Mathf.Abs(p.x);
            float lobe = Circle(p, 0.38f, 0.22f, 0.42f);
            float point = Vector2.Dot(p - V(0f, -0.9f), V(0.78f, -0.62f).normalized);
            float wedge = Mathf.Max(point, -p.y - 0.95f);
            return Min(lobe, Mathf.Max(wedge, p.y - 0.4f));
        }
    }
}
