using UnityEngine;

namespace Palace
{
    // Original drawings for the Sunset Drive, Vapour Dream and Crimson Clan sets, shared by their sprites and their card backs.
    // p runs -1 to 1 across the picture; px is one pixel in those units. Each returns a colour with its own alpha.
    public static partial class ThemeArt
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

        // A real katana pointing up and right: a long curved blade, dark along its back and polished along the edge with a wavy temper line,
        // a gold collar, a thin iron guard, and a long grip of ray skin under crossed silk wrap.
        public static Color Katana(Vector2 p, float px)
        {
            Color c = Color.clear;
            Vector2 q = Turn(p, -45f); // along the sword is +y, the cutting edge is on +x
            const float guardY = -0.56f, tipY = 1.3f, half = 0.042f;
            float along = Mathf.Clamp01((q.y - guardY) / (tipY - guardY));
            float bend = -0.10f * along * along;                                  // the curve, away from the edge
            float x = q.x - bend, w = half * (1f - 0.22f * along);                 // a touch slimmer towards the tip
            float point = (q.y - (tipY - 0.13f)) / 0.13f;                         // the angled point: the edge sweeps up to meet the back
            float right = point > 0f ? Mathf.Lerp(w, -w, point * point * 0.55f + point * 0.45f) : w;
            float blade = Mathf.Max(Mathf.Max(x - right, -w - x), Mathf.Max(guardY - q.y, q.y - tipY));
            Lay(ref c, new Color(0.05f, 0.06f, 0.09f, 0.9f), blade - px * 0.9f, px);
            float ridge = -w * 0.15f, temper = w * 0.42f + 0.0055f * Mathf.Sin(q.y * 46f) + 0.003f * Mathf.Sin(q.y * 101f + 1f);
            float sheen = 0.5f + 0.5f * Mathf.Sin(q.y * 5.2f + 0.6f);               // light lying unevenly along the steel
            Color back = Color.Lerp(C(0x3E4652), C(0x8C98A8), sheen * 0.7f), flat = Color.Lerp(C(0x8E9AAA), C(0xD4DDE8), sheen), edge = Color.Lerp(C(0xE4EBF2), Color.white, sheen);
            Color steel = x < ridge ? back : Color.Lerp(flat, edge, Mathf.Clamp01((x - temper) / 0.008f + 0.5f));
            Lay(ref c, steel, blade, px);
            Lay(ref c, new Color(1f, 1f, 1f, 0.75f), Mathf.Max(Mathf.Abs(x - ridge) - px * 0.35f, blade), px); // the ridge catches the light
            if (point > -0.1f) Lay(ref c, new Color(1f, 1f, 1f, 0.6f), Mathf.Max(Mathf.Abs(q.y - (tipY - 0.13f) - x * 0.4f) - px * 0.35f, blade), px);

            float collar = Mathf.Max(Mathf.Abs(q.x) - 0.05f, Mathf.Abs(q.y - (guardY + 0.035f)) - 0.04f);
            Lay(ref c, Color.Lerp(C(0x9A6A1E), C(0xFFE39A), Mathf.Clamp01(q.x * 9f + 0.5f)), collar, px);
            float guard = Oval(q, 0f, guardY - 0.02f, 0.155f, 0.022f);
            Lay(ref c, Color.Lerp(C(0x15151B), C(0x5A5A68), Mathf.Clamp01(q.x * 4f + 0.5f)), guard, px);
            Lay(ref c, C(0xC8973A), Mathf.Abs(guard) - px * 0.5f, px);

            const float gripTop = guardY - 0.045f, gripEnd = -1.3f;
            float gx = q.x + 0.025f * Mathf.Clamp01((gripTop - q.y) / 0.8f), g = 0.047f;
            float grip = Mathf.Max(Mathf.Abs(gx) - g, Mathf.Max(q.y - gripTop, gripEnd - q.y));
            Lay(ref c, new Color(0.04f, 0.03f, 0.05f, 0.9f), grip - px * 0.8f, px);
            float dy = Mathf.Repeat(q.y, 0.1f) - 0.05f, diamond = Mathf.Abs(gx) / 0.03f + Mathf.Abs(dy) / 0.034f - 1f;
            Color silk = Color.Lerp(C(0x3A0810), C(0x9A1426), Mathf.Clamp01(0.6f - Mathf.Abs(gx) * 12f + 0.3f * Mathf.Sin((q.y + Mathf.Abs(gx)) * 190f)));
            Lay(ref c, silk, grip, px);
            Lay(ref c, C(0xEFE6D2), Mathf.Max(grip, diamond * 0.022f), px);        // ray skin in the gaps
            float cap = Mathf.Max(Mathf.Abs(gx) - g - 0.006f, Mathf.Abs(q.y - (gripEnd + 0.02f)) - 0.03f);
            Lay(ref c, C(0xC8973A), cap, px);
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
    }
}
