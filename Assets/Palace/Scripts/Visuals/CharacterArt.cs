using System;
using UnityEngine;
using static Palace.EmojiArt;

namespace Palace
{
    // The computer characters' portraits (Characters), drawn in code like the players' own pictures. Players can't unlock these.
    public static class CharacterArt
    {
        // In the same order as the drawings in Paint.
        public static readonly string[] Names =
        {
            "Monster Van", "Granny Apple", "Goose", "Knight", "Vampire", "Potion", "Pirate Cookie", "Disco Ball", "Zen Panda", "Grumpy Cloud", "Robot", "Pickle",
            "Golden Goose", "Golden Van", "The Shed" // secrets (Secrets): the goose and the van in gold, and the boss, who can't be worn and must stay last (Secrets.Count)
        };

        private static readonly Color[] Backgrounds =
        {
            new Color(0.95f, 0.55f, 0.18f), new Color(0.62f, 0.78f, 0.90f), new Color(0.36f, 0.66f, 0.78f), new Color(0.36f, 0.22f, 0.52f),
            new Color(0.20f, 0.12f, 0.30f), new Color(0.16f, 0.42f, 0.46f), new Color(0.22f, 0.50f, 0.72f), new Color(0.34f, 0.12f, 0.44f),
            new Color(0.52f, 0.78f, 0.56f), new Color(0.34f, 0.40f, 0.54f), new Color(0.16f, 0.26f, 0.40f), new Color(0.94f, 0.80f, 0.42f),
            new Color(0.40f, 0.16f, 0.44f), new Color(0.16f, 0.20f, 0.42f), new Color(0.16f, 0.02f, 0.08f)
        };

        private static readonly Sprite[] cache = new Sprite[Names.Length];

        public static Sprite Get(string name)
        {
            int i = Array.IndexOf(Names, name);
            if (i < 0) return null;
            return cache[i] != null ? cache[i] : cache[i] = AvatarArt.Make("character_" + i, (u, v) => Paint(i, new Vector2(u, v)));
        }

        public static Sprite Get(int index) => index >= 0 && index < Names.Length ? Get(Names[index]) : null;

        // Just the goose or the van, with no badge around it, for the bits where they get loose.
        private static readonly Sprite[] loose = new Sprite[Names.Length];
        public static Sprite Loose(string name)
        {
            int i = Array.IndexOf(Names, name);
            if (i < 0) return null;
            return loose[i] != null ? loose[i] : loose[i] = AvatarArt.Make("loose_" + i, (u, v) => Paint(i, new Vector2(u, v), true), 256);
        }

        private static readonly Color White = new Color(0.98f, 0.96f, 0.92f);
        private static readonly Color Ink = new Color(0.14f, 0.11f, 0.15f);
        private static readonly Color Gold = new Color(0.98f, 0.78f, 0.25f);

        private static Vector2 V(float x, float y) => new Vector2(x, y);
        private static Color C(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);
        private static float Oval(Vector2 p, float x, float y, float rx, float ry) => (V((p.x - x) / rx, (p.y - y) / ry).magnitude - 1f) * Mathf.Min(rx, ry);
        private static float Line(Vector2 p, float ax, float ay, float bx, float by, float half) => Segment(p, V(ax, ay), V(bx, by)) - half;

        // Part of a ring: the upper half (a frown or a brow) or the lower half (a smile).
        private static float Arc(Vector2 p, float x, float y, float r, float half, bool upper)
        {
            float ring = Mathf.Abs(Circle(p, V(x, y), r)) - half;
            return Mathf.Max(ring, upper ? y + r * 0.35f - p.y : p.y - y + r * 0.35f);
        }

        private static void Eyes(ref Color c, Vector2 p, float x, float y, float apart, float size)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                Layer(ref c, Ink, Circle(p, V(x + s * apart, y), size));
                Layer(ref c, Color.white, Circle(p, V(x + s * apart + size * 0.3f, y + size * 0.35f), size * 0.32f));
            }
        }

        private static Color Paint(int index, Vector2 p, bool noBadge = false)
        {
            Color c = Color.clear;
            Color bg = Backgrounds[index];
            float badge = Circle(p, Vector2.zero, 0.9f);
            if (!noBadge)
            {
                Layer(ref c, new Color(0.96f, 0.86f, 0.60f), Circle(p, Vector2.zero, 0.98f));
                Layer(ref c, Color.Lerp(bg * 0.78f, bg * 1.2f, Mathf.Clamp01(p.y * 0.5f + 0.5f)), badge);
            }
            bool golden = index == 12 || index == 13;
            var bodyWhite = golden ? C(0xFFD23A) : White;

            switch (index == 12 ? 2 : index == 13 ? 0 : index)
            {
                case 0: // a van on enormous wheels
                {
                    if (!noBadge) Layer(ref c, C(0x6B4A2E), Mathf.Max(badge, p.y + 0.56f));
                    var body = golden ? C(0xF7C62E) : C(0xD8303A);
                    float shell = Mathf.Min(Box(p - V(-0.1f, 0.20f), V(0.52f, 0.28f), 0.08f), Polygon(p, new[] { V(0.36f, 0.46f), V(0.50f, 0.42f), V(0.66f, 0.16f), V(0.66f, -0.08f), V(0.36f, -0.08f) }));
                    Layer(ref c, Ink, shell - 0.04f);
                    Layer(ref c, body, shell);
                    Layer(ref c, White, Mathf.Max(shell, Mathf.Abs(p.y - 0.06f) - 0.035f));
                    Layer(ref c, C(0xBFE6F5), Polygon(p, new[] { V(0.36f, 0.38f), V(0.47f, 0.36f), V(0.58f, 0.14f), V(0.36f, 0.14f) }));
                    Layer(ref c, C(0xBFE6F5), Box(p - V(-0.40f, 0.27f), V(0.13f, 0.10f), 0.03f));
                    Layer(ref c, C(0xBFE6F5), Box(p - V(-0.06f, 0.27f), V(0.13f, 0.10f), 0.03f));
                    Layer(ref c, C(0xFFF2A0), Circle(p, V(0.61f, 0.03f), 0.06f));
                    foreach (float x in new[] { -0.40f, 0.38f })
                    {
                        float a = Mathf.Atan2(p.y + 0.36f, p.x - x);
                        Layer(ref c, Ink, Circle(p, V(x, -0.36f), 0.31f + 0.025f * Mathf.Sign(Mathf.Sin(a * 12f))));
                        Layer(ref c, C(0x4A4650), Circle(p, V(x, -0.36f), 0.22f));
                        Layer(ref c, Gold, Circle(p, V(x, -0.36f), 0.13f));
                        Layer(ref c, Ink, Circle(p, V(x, -0.36f), 0.05f));
                    }
                    break;
                }
                case 1: // a green apple with a grey bun and round glasses
                {
                    var hair = C(0xD9DCE6);
                    Layer(ref c, hair, Circle(p, V(0f, 0.60f), 0.17f));
                    float apple = Mathf.Min(Circle(p, V(-0.19f, -0.10f), 0.42f), Circle(p, V(0.19f, -0.10f), 0.42f));
                    Layer(ref c, C(0x8CC63E), apple);
                    Layer(ref c, C(0xB6DF6E), Oval(p, -0.36f, 0.08f, 0.10f, 0.16f));
                    float curls = float.MaxValue;
                    for (int i = -3; i <= 3; i++) curls = Mathf.Min(curls, Circle(p, V(i * 0.14f, 0.36f - Mathf.Abs(i) * 0.045f), 0.13f));
                    Layer(ref c, hair, curls);
                    Eyes(ref c, p, 0f, -0.04f, 0.19f, 0.055f);
                    foreach (float x in new[] { -0.19f, 0.19f }) Layer(ref c, C(0x6A3FA0), Mathf.Abs(Circle(p, V(x, -0.04f), 0.145f)) - 0.02f);
                    Layer(ref c, C(0x6A3FA0), Line(p, -0.05f, -0.02f, 0.05f, -0.02f, 0.02f));
                    Layer(ref c, C(0xF29AA8, 0.8f), Mathf.Min(Circle(p, V(-0.38f, -0.22f), 0.07f), Circle(p, V(0.38f, -0.22f), 0.07f)));
                    Layer(ref c, Ink, Arc(p, 0f, -0.22f, 0.12f, 0.02f, false));
                    break;
                }
                case 2: // a goose with a look in its eye
                {
                    if (!noBadge) Layer(ref c, golden ? C(0x2A0E32) : C(0x2F6FA0), Mathf.Max(badge, p.y + 0.52f));
                    Layer(ref c, bodyWhite, Mathf.Max(badge, Oval(p, -0.16f, -0.60f, 0.56f, 0.34f)));
                    Layer(ref c, bodyWhite, Line(p, 0.02f, -0.45f, 0.02f, 0.24f, 0.17f));
                    Layer(ref c, bodyWhite, Circle(p, V(0.04f, 0.30f), 0.28f));
                    Layer(ref c, C(0xF28C28), Polygon(p, new[] { V(0.24f, 0.44f), V(0.74f, 0.36f), V(0.24f, 0.28f) }));
                    Layer(ref c, C(0xD9701A), Polygon(p, new[] { V(0.22f, 0.24f), V(0.64f, 0.10f), V(0.22f, 0.10f) }));
                    Layer(ref c, Ink, Circle(p, V(0.12f, 0.36f), 0.06f));
                    Layer(ref c, Color.white, Circle(p, V(0.14f, 0.38f), 0.02f));
                    Layer(ref c, Ink, Line(p, -0.02f, 0.52f, 0.22f, 0.44f, 0.026f));
                    Layer(ref c, C(0xD8303A), Box(p - V(0.02f, -0.10f), V(0.20f, 0.055f), 0.05f));
                    Layer(ref c, C(0xD8303A), Polygon(p, new[] { V(-0.10f, -0.10f), V(-0.30f, -0.34f), V(-0.12f, -0.36f), V(0.02f, -0.14f) }));
                    break;
                }
                case 3: // a knight's helmet with a wonky feather
                {
                    Layer(ref c, C(0xE0486A), Mathf.Min(Oval(p, 0.18f, 0.60f, 0.26f, 0.11f), Oval(p, 0.40f, 0.48f, 0.12f, 0.17f)));
                    float helm = Mathf.Min(Circle(p, V(0f, 0.12f), 0.44f), Box(p - V(0f, -0.20f), V(0.44f, 0.36f), 0.10f));
                    Layer(ref c, C(0x59616E), helm - 0.035f);
                    Layer(ref c, Color.Lerp(C(0x98A2B2), C(0xDDE3EC), Mathf.Clamp01(0.5f - p.x * 0.9f)), helm);
                    Layer(ref c, C(0x59616E), Line(p, 0f, 0.52f, 0f, 0.24f, 0.025f));
                    Layer(ref c, Ink, Box(p - V(0f, 0.06f), V(0.34f, 0.13f), 0.06f));
                    foreach (float x in new[] { -0.15f, 0.15f })
                    {
                        Layer(ref c, Color.white, Circle(p, V(x, 0.06f), 0.10f));
                        Layer(ref c, Ink, Circle(p, V(x * 0.75f, 0.04f), 0.045f)); // a bit cross-eyed
                    }
                    for (int i = -2; i <= 2; i++) Layer(ref c, C(0x59616E), Line(p, i * 0.13f, -0.22f, i * 0.13f, -0.40f, 0.024f));
                    Layer(ref c, Gold, Box(p - V(0f, -0.56f), V(0.48f, 0.055f), 0.04f));
                    break;
                }
                case 4: // a vampire count
                {
                    Layer(ref c, C(0xF4E6A0), Circle(p, V(0.46f, 0.50f), 0.20f));
                    Layer(ref c, Ink, Mathf.Max(badge, Mathf.Min(Polygon(p, new[] { V(-0.12f, -0.60f), V(-0.66f, 0.10f), V(-0.74f, -0.80f) }), Polygon(p, new[] { V(0.12f, -0.60f), V(0.66f, 0.10f), V(0.74f, -0.80f) }))));
                    Layer(ref c, C(0xB01E36), Mathf.Max(badge, Mathf.Min(Polygon(p, new[] { V(-0.12f, -0.60f), V(-0.56f, -0.04f), V(-0.60f, -0.80f) }), Polygon(p, new[] { V(0.12f, -0.60f), V(0.56f, -0.04f), V(0.60f, -0.80f) }))));
                    float face = Oval(p, 0f, -0.04f, 0.38f, 0.46f);
                    Layer(ref c, C(0xD8D2E8), Mathf.Min(face, Mathf.Min(Polygon(p, new[] { V(-0.32f, 0.10f), V(-0.52f, 0.20f), V(-0.34f, -0.14f) }), Polygon(p, new[] { V(0.32f, 0.10f), V(0.52f, 0.20f), V(0.34f, -0.14f) }))));
                    Layer(ref c, Ink, Mathf.Max(Oval(p, 0f, 0.10f, 0.40f, 0.42f), -Mathf.Min(Circle(p, V(-0.18f, 0.02f), 0.22f), Circle(p, V(0.18f, 0.02f), 0.22f)) - 0f, 0.12f - p.y));
                    Eyes(ref c, p, 0f, 0.02f, 0.15f, 0.06f);
                    Layer(ref c, Ink, Mathf.Min(Line(p, -0.25f, 0.15f, -0.08f, 0.11f, 0.02f), Line(p, 0.25f, 0.15f, 0.08f, 0.11f, 0.02f)));
                    Layer(ref c, C(0x7A1426), Line(p, -0.15f, -0.24f, 0.15f, -0.24f, 0.026f));
                    Layer(ref c, Color.white, Mathf.Min(Polygon(p, new[] { V(-0.13f, -0.24f), V(-0.05f, -0.24f), V(-0.09f, -0.37f) }), Polygon(p, new[] { V(0.05f, -0.24f), V(0.13f, -0.24f), V(0.09f, -0.37f) })));
                    break;
                }
                case 5: // a bubbling flask in goggles
                {
                    float flask = Mathf.Min(Circle(p, V(0f, -0.18f), 0.46f), Box(p - V(0f, 0.36f), V(0.15f, 0.22f), 0.02f));
                    Layer(ref c, C(0xE8F6F8), flask - 0.045f);
                    Layer(ref c, C(0x9CCFD6), flask);
                    Layer(ref c, C(0x6EE04A), Mathf.Max(Circle(p, V(0f, -0.18f), 0.42f), p.y - 0.02f - 0.03f * Mathf.Sin(p.x * 14f)));
                    Layer(ref c, C(0xB98A56), Box(p - V(0f, 0.60f), V(0.17f, 0.06f), 0.03f));
                    foreach (var b in new[] { new Vector3(-0.26f, -0.42f, 0.05f), new Vector3(0.24f, -0.46f, 0.06f), new Vector3(0.05f, 0.24f, 0.05f), new Vector3(-0.04f, 0.40f, 0.035f) })
                        Layer(ref c, C(0xC9FF9E), Circle(p, V(b.x, b.y), b.z));
                    Layer(ref c, C(0x5A3A22), Box(p - V(0f, -0.12f), V(0.45f, 0.045f), 0.02f));
                    foreach (float x in new[] { -0.18f, 0.18f })
                    {
                        Layer(ref c, C(0xB8793A), Circle(p, V(x, -0.12f), 0.18f));
                        Layer(ref c, Color.white, Circle(p, V(x, -0.12f), 0.135f));
                        Layer(ref c, Ink, Circle(p, V(x + (x < 0f ? 0.03f : -0.02f), x < 0f ? -0.09f : -0.15f), 0.05f)); // a bit dazed
                    }
                    Layer(ref c, Ink, Oval(p, 0f, -0.42f, 0.07f, 0.06f));
                    break;
                }
                case 6: // a biscuit with a pirate hat and a bite taken out
                {
                    float biscuit = Mathf.Max(Circle(p, V(0f, -0.12f), 0.50f), -Mathf.Min(Circle(p, V(0.48f, -0.42f), 0.16f), Circle(p, V(0.36f, -0.58f), 0.14f)));
                    Layer(ref c, C(0xA8662E), biscuit);
                    Layer(ref c, C(0xDDA35C), biscuit + 0.045f);
                    foreach (var b in new[] { new Vector3(-0.34f, -0.24f, 0.06f), new Vector3(-0.16f, -0.48f, 0.055f), new Vector3(0.36f, -0.18f, 0.055f), new Vector3(0.10f, -0.50f, 0.05f) })
                        Layer(ref c, C(0x5A2F18), Circle(p, V(b.x, b.y), b.z));
                    Layer(ref c, Ink, Line(p, -0.46f, 0.16f, 0.40f, -0.16f, 0.018f));
                    Layer(ref c, Ink, Oval(p, 0.17f, -0.06f, 0.13f, 0.11f));
                    Layer(ref c, Ink, Circle(p, V(-0.17f, -0.06f), 0.065f));
                    Layer(ref c, Color.white, Circle(p, V(-0.15f, -0.035f), 0.022f));
                    Layer(ref c, Ink, Arc(p, -0.02f, -0.22f, 0.15f, 0.022f, false));
                    float hat = Mathf.Max(Oval(p, 0f, 0.20f, 0.62f, 0.44f), 0.16f + 0.12f * p.x * p.x - p.y);
                    Layer(ref c, Gold, hat - 0.03f);
                    Layer(ref c, C(0x241C2C), hat);
                    Layer(ref c, White, Mathf.Min(Circle(p, V(0f, 0.42f), 0.09f), Box(p - V(0f, 0.33f), V(0.05f, 0.04f), 0.01f)));
                    Layer(ref c, Ink, Mathf.Min(Circle(p, V(-0.035f, 0.42f), 0.024f), Circle(p, V(0.035f, 0.42f), 0.024f)));
                    break;
                }
                case 7: // a mirror ball in star shades
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f + 0.3f;
                        var ray = Polygon(p, new[] { Vector2.zero, V(Mathf.Cos(a - 0.12f), Mathf.Sin(a - 0.12f)), V(Mathf.Cos(a + 0.12f), Mathf.Sin(a + 0.12f)) });
                        Layer(ref c, Color.HSVToRGB(i / 6f, 0.55f, 1f) * new Color(1f, 1f, 1f, 0.45f), Mathf.Max(badge, ray));
                    }
                    Layer(ref c, C(0xE8E8F0), Line(p, 0f, 0.46f, 0f, 0.88f, 0.018f));
                    float ball = Circle(p, V(0f, -0.06f), 0.52f);
                    Layer(ref c, C(0x3B3650), ball - 0.025f);
                    float x = p.x / 0.52f, y = (p.y + 0.06f) / 0.52f;
                    float lat = Mathf.Asin(Mathf.Clamp(y, -1f, 1f)) * 4.2f, lon = Mathf.Asin(Mathf.Clamp(x / Mathf.Max(0.05f, Mathf.Sqrt(Mathf.Max(0f, 1f - y * y))), -1f, 1f)) * 4.2f;
                    float tile = Mathf.PerlinNoise(Mathf.Floor(lat) * 1.7f + 20f, Mathf.Floor(lon) * 1.7f + 20f);
                    bool gap = Mathf.Min(lat - Mathf.Floor(lat), lon - Mathf.Floor(lon)) < 0.09f;
                    Layer(ref c, gap ? C(0x5A5478) : Color.Lerp(C(0x8E8AB8), C(0xFFFFFF), Mathf.Clamp01(tile * 1.5f - 0.25f + (y - x) * 0.15f)), ball);
                    foreach (float s in new[] { -0.21f, 0.21f }) Layer(ref c, C(0xFF4FA8), Polygon((p - V(s, 0.02f)) / 0.25f, Star) * 0.25f);
                    Layer(ref c, C(0xFF4FA8), Line(p, -0.1f, 0.06f, 0.1f, 0.06f, 0.025f));
                    Layer(ref c, Ink, Arc(p, 0f, -0.24f, 0.15f, 0.026f, false));
                    break;
                }
                case 8: // a panda, eyes closed, under a little gold sun
                {
                    Layer(ref c, C(0xFFF0B0, 0.7f), Mathf.Abs(Circle(p, V(0f, -0.02f), 0.72f)) - 0.02f);
                    Layer(ref c, Ink, Mathf.Min(Circle(p, V(-0.38f, 0.34f), 0.17f), Circle(p, V(0.38f, 0.34f), 0.17f)));
                    Layer(ref c, White, Oval(p, 0f, -0.04f, 0.52f, 0.47f));
                    Layer(ref c, Ink, Mathf.Min(Oval(p, -0.21f, 0.02f, 0.14f, 0.13f), Oval(p, 0.21f, 0.02f, 0.14f, 0.13f)));
                    foreach (float x in new[] { -0.21f, 0.21f }) Layer(ref c, White, Arc(p, x, 0.05f, 0.08f, 0.018f, false));
                    Layer(ref c, Ink, Oval(p, 0f, -0.18f, 0.07f, 0.05f));
                    Layer(ref c, Ink, Arc(p, 0f, -0.25f, 0.11f, 0.02f, false));
                    Layer(ref c, C(0xE0486A), Circle(p, V(0f, 0.26f), 0.045f));
                    Layer(ref c, C(0x4E9A4A), Mathf.Max(badge, Mathf.Min(Oval(p, -0.16f, -0.66f, 0.24f, 0.08f), Oval(p, 0.16f, -0.66f, 0.24f, 0.08f))));
                    break;
                }
                case 9: // a very grumpy rain cloud
                {
                    foreach (var d in new[] { V(-0.32f, -0.50f), V(0f, -0.62f), V(0.32f, -0.50f) })
                        Layer(ref c, C(0x7EC8F2), Mathf.Min(Circle(p, d, 0.06f), Polygon(p, new[] { d + V(-0.056f, 0.02f), d + V(0.056f, 0.02f), d + V(0f, 0.16f) })));
                    float cloud = Mathf.Min(Mathf.Min(Circle(p, V(-0.34f, -0.06f), 0.26f), Circle(p, V(0.36f, -0.06f), 0.25f)), Mathf.Min(Circle(p, V(-0.10f, 0.20f), 0.32f), Circle(p, V(0.20f, 0.14f), 0.27f)));
                    cloud = Mathf.Min(cloud, Box(p - V(0f, -0.14f), V(0.40f, 0.18f), 0.10f));
                    Layer(ref c, C(0x4C5468), cloud - 0.03f);
                    Layer(ref c, Color.Lerp(C(0x8D97AC), C(0xD3DAE6), Mathf.Clamp01(p.y + 0.5f)), cloud);
                    Eyes(ref c, p, 0f, 0.02f, 0.17f, 0.06f);
                    Layer(ref c, Ink, Mathf.Min(Line(p, -0.30f, 0.20f, -0.08f, 0.10f, 0.03f), Line(p, 0.30f, 0.20f, 0.08f, 0.10f, 0.03f)));
                    Layer(ref c, Ink, Arc(p, 0f, -0.25f, 0.13f, 0.026f, true));
                    Layer(ref c, Gold, Polygon(p, new[] { V(0.50f, 0.62f), V(0.36f, 0.42f), V(0.45f, 0.42f), V(0.40f, 0.26f), V(0.58f, 0.48f), V(0.49f, 0.48f) }));
                    break;
                }
                case 10: // a friendly robot
                {
                    Layer(ref c, C(0xAEBBCB), Line(p, 0f, 0.36f, 0f, 0.62f, 0.025f));
                    Layer(ref c, C(0xFF5A4A), Circle(p, V(0f, 0.64f), 0.08f));
                    Layer(ref c, C(0x6E7F94), Mathf.Min(Box(p - V(-0.54f, -0.02f), V(0.07f, 0.15f), 0.04f), Box(p - V(0.54f, -0.02f), V(0.07f, 0.15f), 0.04f)));
                    float head = Box(p - V(0f, -0.04f), V(0.48f, 0.42f), 0.12f);
                    Layer(ref c, C(0x55657A), head - 0.03f);
                    Layer(ref c, Color.Lerp(C(0xA5B4C6), C(0xE4ECF4), Mathf.Clamp01(p.y + 0.5f)), head);
                    Layer(ref c, C(0x14202E), Box(p - V(0f, 0.04f), V(0.38f, 0.19f), 0.08f));
                    Layer(ref c, C(0x58F0E0), Circle(p, V(-0.17f, 0.04f), 0.09f));
                    Layer(ref c, C(0x58F0E0), Line(p, 0.09f, 0.04f, 0.25f, 0.04f, 0.028f)); // winking
                    for (int i = -2; i <= 2; i++) Layer(ref c, i % 2 == 0 ? C(0x55657A) : C(0xF2B63C), Box(p - V(i * 0.11f, -0.30f), V(0.042f, 0.055f), 0.01f));
                    break;
                }
                case 14: // someone with a garden shed for a head, and far too many eyes
                {
                    for (int i = 0; i < 9; i++) // dark flames
                    {
                        float x = -0.72f + i * 0.18f, h = 0.62f + 0.22f * Mathf.Sin(i * 2.3f);
                        Layer(ref c, C(0x5A0A1E), Mathf.Max(badge, Polygon(p, new[] { V(x - 0.17f, -0.5f), V(x + 0.17f, -0.5f), V(x + 0.05f, h) })));
                    }
                    Layer(ref c, C(0x0B0710), Mathf.Max(badge, Polygon(p, new[] { V(-0.30f, -0.30f), V(0.30f, -0.30f), V(0.80f, -0.95f), V(-0.80f, -0.95f) }))); // cloak
                    Layer(ref c, C(0xB01E2E), Mathf.Max(badge, Mathf.Min(Line(p, -0.30f, -0.34f, -0.10f, -0.90f, 0.03f), Line(p, 0.30f, -0.34f, 0.10f, -0.90f, 0.03f))));
                    Layer(ref c, C(0x2A170C), Box(p - V(0f, -0.08f), V(0.45f, 0.36f), 0.02f)); // the shed
                    for (int i = 0; i < 6; i++) Layer(ref c, Color.Lerp(C(0x8A5A30), C(0x6E4422), i % 2), Box(p - V(-0.355f + i * 0.142f, -0.08f), V(0.063f, 0.335f), 0.01f));
                    Layer(ref c, C(0x1C0D14), Polygon(p, new[] { V(-0.60f, 0.24f), V(0.60f, 0.24f), V(0f, 0.72f) })); // roof
                    Layer(ref c, C(0x7A1E2A), Polygon(p, new[] { V(-0.50f, 0.28f), V(0.50f, 0.28f), V(0f, 0.66f) }));
                    Layer(ref c, C(0x0A0306), Box(p - V(0f, -0.02f), V(0.36f, 0.17f), 0.03f)); // the dark inside
                    foreach (var e in new[] { new Vector3(-0.18f, 0f, 0.125f), new Vector3(0.18f, 0f, 0.125f), new Vector3(0f, 0.43f, 0.11f) })
                    {
                        var q = p - V(e.x, e.y);
                        Layer(ref c, C(0xFF3A22), Oval(q, 0f, 0f, e.z * 1.15f, e.z * 0.82f));
                        Layer(ref c, C(0xFFC04A), Oval(q, 0f, 0f, e.z * 0.78f, e.z * 0.62f));
                        for (int k = 0; k < 3; k++)
                        {
                            float t = Mathf.PI * 0.5f + k * Mathf.PI * 2f / 3f;
                            Layer(ref c, C(0x12020A), Circle(q, V(Mathf.Cos(t), Mathf.Sin(t)) * e.z * 0.32f, e.z * 0.2f));
                        }
                    }
                    Layer(ref c, C(0x0A0306), Line(p, -0.16f, -0.30f, 0.16f, -0.30f, 0.026f)); // a letterbox of a mouth
                    Layer(ref c, Gold, Circle(p, V(0.33f, -0.28f), 0.035f)); // the door knob
                    break;
                }
                case 11: // a small pickle with a big attitude
                {
                    float body = Line(p, -0.04f, -0.42f, 0.04f, 0.36f, 0.30f);
                    Layer(ref c, C(0x3C6B22), body - 0.035f);
                    Layer(ref c, Color.Lerp(C(0x5C9A32), C(0x8CCB4C), Mathf.Clamp01(0.5f - p.x * 1.4f)), body);
                    foreach (var b in new[] { new Vector3(-0.20f, 0.42f, 0.03f), new Vector3(0.22f, 0.36f, 0.03f), new Vector3(-0.22f, -0.40f, 0.03f), new Vector3(0.12f, -0.52f, 0.03f), new Vector3(0.20f, -0.28f, 0.026f), new Vector3(0.02f, 0.54f, 0.026f) })
                        Layer(ref c, C(0xB4E070), Circle(p, V(b.x, b.y), b.z));
                    foreach (float x in new[] { -0.13f, 0.15f })
                    {
                        Layer(ref c, Ink, Box(p - V(x, 0.10f), V(0.135f, 0.085f), 0.04f));
                        Layer(ref c, C(0x7FA6C8), Line(p, x - 0.07f, 0.07f, x - 0.01f, 0.14f, 0.013f));
                    }
                    Layer(ref c, Ink, Line(p, -0.30f, 0.16f, 0.34f, 0.16f, 0.022f));
                    Layer(ref c, Ink, Line(p, -0.10f, -0.15f, 0.12f, -0.11f, 0.024f)); // a smirk
                    Layer(ref c, Gold, Mathf.Max(Mathf.Abs(Oval(p, 0f, -0.24f, 0.25f, 0.13f)) - 0.022f, p.y + 0.22f)); // a gold chain
                    Layer(ref c, Gold, Circle(p, V(0f, -0.41f), 0.065f));
                    break;
                }
            }
            return c;
        }

        private static Color C(int hex, float alpha) { var c = C(hex); c.a = alpha; return c; }
    }
}
