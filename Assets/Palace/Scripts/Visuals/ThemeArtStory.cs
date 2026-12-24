using UnityEngine;

namespace Palace
{
    // The drawings of Origami Garden and Ghost Train. Everything sits within about 1 either way.
    public static partial class ThemeArt
    {
        // Distance to a triangle (below 0 inside).
        private static float Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d = Mathf.Min(EmojiArt.Segment(p, a, b), Mathf.Min(EmojiArt.Segment(p, b, c), EmojiArt.Segment(p, c, a)));
            bool s1 = Side(p, a, b), s2 = Side(p, b, c), s3 = Side(p, c, a);
            return s1 == s2 && s2 == s3 ? -d : d;
        }

        private static bool Side(Vector2 p, Vector2 a, Vector2 b) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x) > 0f;

        // Origami Garden

        // One flat face of folded paper: a pale crease round it and a printed pattern of dots.
        private static void Fold(ref Color c, Vector2 p, float px, Color paper, float shade, Vector2 a, Vector2 b, Vector2 t, bool print)
        {
            float d = Tri(p, a, b, t);
            if (d > px) return;
            Color face = Solid(paper * shade);
            if (print)
            {
                Vector2 q = Turn(p, 45f) * 7f;
                float dot = V(Mathf.Repeat(q.x, 1f) - 0.5f, Mathf.Repeat(q.y, 1f) - 0.5f).magnitude;
                face = Color.Lerp(face, Color.white, Mathf.Clamp01((0.2f - dot) * 12f) * 0.55f);
            }
            face = Color.Lerp(face, Color.Lerp(paper, Color.white, 0.75f), Mathf.Clamp01(1.3f + d / 0.014f) * 0.75f);
            face.a = 1f;
            Lay(ref c, face, d, px);
        }

        // A paper crane flying to the right. wing: 1 = wings up, 0 = wings down.
        public static Color Crane(Vector2 p, float px, float wing, Color paper)
        {
            Color c = Color.clear;
            float y = Mathf.Lerp(-0.72f, 0.92f, wing), far = Mathf.Lerp(-0.5f, 0.86f, wing);
            Fold(ref c, p, px, paper, 0.55f, V(-0.12f, -0.04f), V(0.3f, 0f), V(0.2f, far), false);          // the far wing
            Fold(ref c, p, px, paper, 0.72f, V(-0.3f, -0.12f), V(-0.02f, -0.36f), V(-0.95f, 0.34f), false);  // the tail
            Fold(ref c, p, px, paper, 0.9f, V(-0.3f, -0.12f), V(-0.08f, -0.02f), V(-0.95f, 0.34f), false);
            Fold(ref c, p, px, paper, 0.78f, V(0.06f, -0.34f), V(0.3f, -0.08f), V(0.72f, 0.5f), false);      // the neck
            Fold(ref c, p, px, paper, 0.95f, V(0.18f, -0.02f), V(0.3f, -0.08f), V(0.72f, 0.5f), false);
            Fold(ref c, p, px, paper, 0.7f, V(0.72f, 0.5f), V(0.63f, 0.35f), V(0.97f, 0.31f), false);        // the bent head
            Fold(ref c, p, px, paper, 0.66f, V(-0.32f, -0.1f), V(0.32f, -0.08f), V(0.02f, -0.42f), false);   // the body
            Fold(ref c, p, px, paper, 0.86f, V(-0.32f, -0.1f), V(0.32f, -0.08f), V(0f, 0.1f), false);
            Fold(ref c, p, px, paper, wing > 0.45f ? 0.86f : 0.74f, V(-0.3f, -0.06f), V(0.02f, -0.1f), V(-0.2f, y), true); // the near wing, folded down its middle
            Fold(ref c, p, px, paper, 1f, V(0.02f, -0.1f), V(0.27f, -0.05f), V(-0.2f, y), true);
            return c;
        }

        // The card on its way to being a crane: 0 a square of paper, 1 folded corner to corner, 2 folded again into a kite.
        public static Color Folded(Vector2 p, float px, int step, Color paper)
        {
            Color c = Color.clear;
            if (step == 0)
            {
                Fold(ref c, p, px, paper, 1f, V(-0.72f, -0.72f), V(-0.72f, 0.72f), V(0.72f, 0.72f), true);
                Fold(ref c, p, px, paper, 0.9f, V(-0.72f, -0.72f), V(0.72f, -0.72f), V(0.72f, 0.72f), true);
            }
            else if (step == 1)
            {
                Fold(ref c, p, px, paper, 0.8f, V(-0.95f, -0.42f), V(0f, -0.42f), V(0f, 0.56f), true);
                Fold(ref c, p, px, paper, 1f, V(0.95f, -0.42f), V(0f, -0.42f), V(0f, 0.56f), true);
            }
            else
            {
                Fold(ref c, p, px, paper, 0.72f, V(0f, -0.9f), V(-0.42f, 0.2f), V(0f, 0.3f), false);
                Fold(ref c, p, px, paper, 0.92f, V(0f, -0.9f), V(0.42f, 0.2f), V(0f, 0.3f), false);
                Fold(ref c, p, px, paper, 1f, V(0f, 0.88f), V(-0.42f, 0.2f), V(0f, 0.3f), true);
                Fold(ref c, p, px, paper, 0.82f, V(0f, 0.88f), V(0.42f, 0.2f), V(0f, 0.3f), true);
            }
            return c;
        }

        // The top edge of a cut-paper hill, about 0. Different for each layer.
        public static float Ridge(float x, int layer)
        {
            float s = layer * 2.7f;
            return 0.16f * Mathf.Sin(x * (1.7f + layer * 0.35f) + s) + 0.07f * Mathf.Sin(x * (4.1f + layer * 0.5f) + s * 1.9f);
        }

        // Ghost Train

        private static readonly Color Iron = C(0x16222E), Spectre = C(0x39E6C8), Pale = C(0xD8FFF0), LampGlow = C(0xFFC25A);

        // Dark iron with ghostly light along the edge.
        private static void Plate(ref Color c, Color body, float d, float px)
        {
            if (d > 0.05f + px) return;
            Color rim = Spectre;
            rim.a = Mathf.Exp(-Mathf.Max(0f, d) * 60f) * 0.85f;
            c = Over2(c, rim);
            Lay(ref c, body, d, px);
        }

        // The engine from the front, coming straight at you: glowing eyes, bared teeth and a blazing lamp.
        public static Color TrainFront(Vector2 p, float px, float glare)
        {
            float mx = Mathf.Abs(p.x);
            var m = V(mx, p.y);
            Color c = Color.clear, red = C(0x7A1420);
            // the chimney, cab and boiler
            Plate(ref c, Solid(Iron * 0.8f), EmojiArt.Box(p - V(0f, 0.2f), V(0.66f, 0.42f), 0.08f), px);
            Lay(ref c, LampGlow, EmojiArt.Box(m - V(0.575f, 0.38f), V(0.045f, 0.11f), 0.02f), px);
            Plate(ref c, Iron, Mathf.Max(mx - Mathf.Lerp(0.11f, 0.17f, Mathf.Clamp01((p.y - 0.62f) * 3.4f)), Mathf.Max(0.5f - p.y, p.y - 0.96f)), px);
            float r = V(p.x, p.y - 0.14f).magnitude;
            Plate(ref c, Color.Lerp(Iron, C(0x2F4A5C), Mathf.Clamp01(0.5f + p.y)), r - 0.52f, px);
            float bolt = Mathf.Repeat(Mathf.Atan2(p.y - 0.14f, p.x) / (Mathf.PI * 2f) * 16f, 1f) - 0.5f; // rivets round the door
            Lay(ref c, Spectre, V(bolt * 0.18f, r - 0.455f).magnitude - 0.022f, px);
            Lay(ref c, C(0x0A1219), r - 0.4f, px);
            Lay(ref c, Color.Lerp(C(0x101C26), C(0x24394A), Mathf.Clamp01(0.4f + p.y)), r - 0.375f, px);
            // the eyes
            Vector2 e = Turn(m - V(0.17f, 0.2f), 20f);
            float eye = Mathf.Max(Oval(e, 0f, 0f, 0.13f, 0.1f), e.y - 0.05f);
            Color halo = Spectre;
            halo.a = Mathf.Exp(-Mathf.Max(0f, eye) * 13f) * 0.6f * glare * Mathf.Clamp01((0.39f - r) * 20f);
            c = Over2(c, halo);
            Lay(ref c, Color.Lerp(Spectre, Color.white, Mathf.Clamp01(0.9f - e.magnitude * 8f) * glare), eye, px);
            // the grille, like teeth
            float smile = p.y + 0.07f - 0.35f * p.x * p.x, teeth = Mathf.Max(Mathf.Abs(smile) - 0.075f, mx - 0.25f);
            Lay(ref c, C(0x04100F), teeth - 0.025f, px);
            Lay(ref c, Pale, Mathf.Max(teeth, 0.012f - Mathf.Abs(Mathf.Repeat(p.x * 12f + 0.5f, 1f) - 0.5f) / 12f), px);
            Lay(ref c, C(0x04100F), Mathf.Max(teeth, Mathf.Abs(smile) - 0.008f), px);
            // the buffer beam and the cowcatcher
            Plate(ref c, red, EmojiArt.Box(p - V(0f, -0.42f), V(0.68f, 0.085f), 0.02f), px);
            Plate(ref c, C(0x8FA6AE), Circle(m, 0.48f, -0.42f, 0.1f), px);
            Lay(ref c, C(0x3A4C56), Circle(m, 0.48f, -0.42f, 0.055f), px);
            float skirt = Mathf.Max(Mathf.Max(p.y + 0.52f, -0.94f - p.y), mx - 0.36f - (-0.52f - p.y) * 0.55f);
            if (skirt < 0.06f)
            {
                float slat = Mathf.Abs(Mathf.Repeat(p.x / (0.36f + (-0.52f - p.y) * 0.55f) * 4f, 1f) - 0.5f);
                Plate(ref c, slat > 0.32f ? C(0x050B10) : Color.Lerp(C(0x31505E), Iron, slat * 3f), skirt, px);
            }
            // the lamp
            float lamp = Circle(p, 0f, 0.62f, 0.13f);
            Plate(ref c, C(0xB08A3C), lamp, px);
            Lay(ref c, Color.Lerp(LampGlow, Color.white, Mathf.Clamp01(1.2f - V(p.x, p.y - 0.62f).magnitude * 9f)), lamp + 0.035f, px);
            Color shine = C(0xFFE9B0);
            shine.a = Mathf.Exp(-V(p.x, p.y - 0.62f).magnitude * 7f) * 0.8f * glare;
            return Over2(c, shine);
        }

        // The engine from the side, heading right, without its wheels. The rail is at -0.6.
        public static Color TrainSide(Vector2 p, float px)
        {
            Color c = Color.clear;
            // the cowcatcher
            float cow = Tri(p, V(0.66f, -0.2f), V(0.98f, -0.58f), V(0.66f, -0.58f));
            if (cow < 0.06f) Plate(ref c, Mathf.Repeat((p.x - 0.66f) / Mathf.Max(0.02f, -0.2f - p.y) * 3.4f, 1f) > 0.6f ? C(0x050B10) : C(0x31505E), cow, px);
            // the chimney and domes
            Plate(ref c, Iron, Mathf.Max(Mathf.Abs(p.x - 0.52f) - Mathf.Lerp(0.065f, 0.13f, Mathf.Clamp01((p.y - 0.3f) * 3.2f)), Mathf.Max(0.1f - p.y, p.y - 0.62f)), px);
            Plate(ref c, C(0x31505E), EmojiArt.Box(p - V(0.52f, 0.62f), V(0.15f, 0.03f), 0.02f), px);
            Plate(ref c, C(0xB08A3C), Min(Circle(p, 0.18f, 0.24f, 0.1f), Mathf.Max(Mathf.Abs(p.x - 0.18f) - 0.1f, Mathf.Abs(p.y - 0.17f) - 0.08f)), px);
            Plate(ref c, Iron, Min(Circle(p, -0.1f, 0.23f, 0.075f), Mathf.Max(Mathf.Abs(p.x + 0.1f) - 0.075f, Mathf.Abs(p.y - 0.17f) - 0.07f)), px);
            // the boiler
            float boiler = EmojiArt.Box(p - V(0.18f, -0.02f), V(0.56f, 0.215f), 0.05f), round = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((p.y + 0.02f) / 0.215f, 2f)));
            Color shell = Color.Lerp(Iron * 0.55f, C(0x36566A), Mathf.Clamp01(round * 0.45f + (p.y + 0.02f) * 2.2f));
            float hoop = Mathf.Abs(Mathf.Repeat(p.x * 4.6f + 0.3f, 1f) - 0.5f);
            shell = Solid(Color.Lerp(shell, C(0xD0A548), Mathf.Clamp01((0.055f - hoop) * 40f) * (0.5f + 0.5f * round)));
            Plate(ref c, shell, boiler, px);
            Plate(ref c, C(0x0C141B), EmojiArt.Box(p - V(0.735f, -0.02f), V(0.05f, 0.235f), 0.03f), px);
            // the cab, with a lit window
            Plate(ref c, Color.Lerp(Iron, C(0x5A1822), 0.6f), EmojiArt.Box(p - V(-0.6f, 0.13f), V(0.24f, 0.4f), 0.03f), px);
            float window = EmojiArt.Box(p - V(-0.58f, 0.3f), V(0.13f, 0.12f), 0.04f);
            Lay(ref c, C(0xB08A3C), window - 0.025f, px);
            Color inside = Color.Lerp(LampGlow, C(0xFFF2C0), Mathf.Clamp01(1f - V(p.x + 0.58f, p.y - 0.34f).magnitude * 6f));
            float driver = Min(Oval(p, -0.55f, 0.31f, 0.055f, 0.065f), Oval(p, -0.55f, 0.18f, 0.085f, 0.07f)); // someone is at the controls
            Lay(ref c, inside, window, px);
            Lay(ref c, C(0x10363A), Mathf.Max(driver, window), px);
            Lay(ref c, Spectre, Mathf.Max(Min(Circle(p, -0.535f, 0.325f, 0.012f), Circle(p, -0.57f, 0.325f, 0.012f)), window), px);
            Plate(ref c, C(0x0C141B), EmojiArt.Box(p - V(-0.6f, 0.56f), V(0.32f, 0.04f), 0.03f), px);
            // the running board and lamp
            Plate(ref c, C(0x7A1420), EmojiArt.Box(p - V(-0.05f, -0.265f), V(0.86f, 0.045f), 0.01f), px);
            float lamp = Circle(p, 0.8f, 0.17f, 0.085f);
            Plate(ref c, C(0xB08A3C), lamp, px);
            Lay(ref c, C(0xFFF6D0), Circle(p, 0.825f, 0.17f, 0.055f), px);
            return c;
        }

        // An open wagon with a lantern, without its wheels.
        public static Color Wagon(Vector2 p, float px)
        {
            Color c = Color.clear;
            Plate(ref c, C(0x31505E), EmojiArt.Box(p - V(0f, -0.32f), V(1.0f, 0.03f), 0.01f), px); // the coupling
            float side = Mathf.Max(EmojiArt.Box(p - V(0f, -0.15f), V(0.86f, 0.23f), 0.02f), Mathf.Abs(p.x) - 0.82f - (p.y + 0.15f) * 0.12f);
            float plank = Mathf.Repeat((p.y + 0.38f) / 0.115f, 1f), post = Mathf.Abs(Mathf.Repeat(p.x * 2.4f, 1f) - 0.5f);
            Color wood = Color.Lerp(C(0x3A1A20), C(0x6A2830), Mathf.Clamp01(plank * 1.2f)) * (0.85f + 0.3f * CodeCosmetics.Noise(V(p.x * 5f, p.y * 40f)));
            wood = Color.Lerp(wood, C(0x0C0A10), Mathf.Clamp01((0.09f - plank) * 14f) * 0.8f);
            if (post < 0.07f) wood = Color.Lerp(C(0x31505E), Iron, post * 9f);
            Plate(ref c, Solid(wood), side, px);
            Plate(ref c, C(0x31505E), EmojiArt.Box(p - V(0f, 0.08f), V(0.88f, 0.03f), 0.01f), px);
            Plate(ref c, C(0x0C141B), EmojiArt.Box(p - V(0f, -0.4f), V(0.84f, 0.035f), 0.01f), px);
            return c;
        }

        // A spoked wheel.
        public static Color TrainWheel(Vector2 p, float px)
        {
            float r = p.magnitude;
            Color c = Color.clear;
            Plate(ref c, C(0x8FA6AE), Mathf.Abs(r - 0.8f) - 0.13f, px);
            float a = Mathf.Repeat(Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f) * 8f, 1f) - 0.5f;
            Lay(ref c, C(0x8A1C28), Mathf.Max(Mathf.Abs(a) * r * 0.78f - 0.045f, r - 0.72f), px);
            Lay(ref c, C(0x8A1C28), r - 0.24f, px);
            Lay(ref c, C(0xD0A548), r - 0.11f, px);
            return c;
        }
    }
}
