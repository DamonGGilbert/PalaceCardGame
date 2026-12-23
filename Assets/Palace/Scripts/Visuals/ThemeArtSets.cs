using UnityEngine;

namespace Palace
{
    // Original drawings for the Grand Illusion, Clockwork, Downpour and Azure Veins sets, shared by their sprites and their card backs.
    public static partial class ThemeArt
    {
        // Grand Illusion

        // A magician's top hat, brim up. front = the side facing you; otherwise the opening behind whatever comes out of it.
        public static Color Hat(Vector2 p, float px, bool front)
        {
            Color c = Color.clear; float edge = px * 2f;
            float opening = Oval(p, 0f, 0.42f, 0.62f, 0.15f), brim = Oval(p, 0f, 0.42f, 0.88f, 0.24f);
            if (!front)
            {
                Lay(ref c, Ink, brim - edge, px);
                Lay(ref c, C(0x3A2C5C), brim, px);
                Lay(ref c, C(0x0A0414), opening, px);
                Lay(ref c, new Color(0.75f, 0.45f, 1f, 0.35f), Oval(p, 0f, 0.36f, 0.4f, 0.07f), px * 12f); // a glow from inside
                return c;
            }
            float sides = Mathf.Abs(p.x) - Mathf.Lerp(0.46f, 0.6f, Mathf.Clamp01((p.y + 0.85f) / 1.25f));
            float body = Mathf.Max(Mathf.Max(sides, p.y - 0.42f), -p.y - 0.8f + 0.1f * (p.x * p.x) / 0.25f);
            body = Mathf.Max(body, -opening);
            Lay(ref c, Ink, body - edge, px);
            Color silk = Color.Lerp(C(0x140C24), C(0x4A3878), Mathf.Exp(-Mathf.Pow((p.x + 0.24f) / 0.13f, 2f)) + 0.5f * Mathf.Exp(-Mathf.Pow((p.x - 0.36f) / 0.07f, 2f)));
            Lay(ref c, silk, body, px);
            float bandY = p.y - 0.12f * p.x * p.x, band = Mathf.Max(body, Mathf.Abs(bandY - 0.05f) - 0.1f);
            Lay(ref c, Color.Lerp(C(0xB07818), C(0xFFE08A), Mathf.Exp(-Mathf.Pow((p.x + 0.24f) / 0.2f, 2f))), band, px);
            float lip = Mathf.Max(Mathf.Max(brim, -opening), p.y - 0.44f);
            Lay(ref c, Ink, lip - edge * 0.5f, px);
            Lay(ref c, Color.Lerp(C(0x2A1E44), C(0x6A54A0), Mathf.Clamp01(0.5f - p.x * 0.8f)), lip, px);
            return c;
        }

        // A white rabbit from the chest up, ears tall.
        public static Color Rabbit(Vector2 p, float px)
        {
            Color c = Color.clear, fur = C(0xFFFDF8), shade = C(0xD9D2E4); float edge = px * 2.2f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 e = Turn(p - V(side * 0.2f, 0.5f), side * -11f);
                float ear = Oval(e, 0f, 0.08f, 0.13f, 0.42f);
                Lay(ref c, Ink, ear - edge, px);
                Lay(ref c, fur, ear, px);
                Lay(ref c, C(0xFFB3C6), Oval(e, 0f, 0.06f, 0.065f, 0.31f), px);
            }
            float chest = Oval(p, 0f, -0.78f, 0.42f, 0.45f), head = Oval(p, 0f, -0.08f, 0.42f, 0.36f);
            Lay(ref c, Ink, chest - edge, px);
            Lay(ref c, Color.Lerp(fur, shade, Mathf.Clamp01(-p.y - 0.35f)), chest, px);
            Lay(ref c, Ink, head - edge, px);
            Lay(ref c, Color.Lerp(shade, fur, Mathf.Clamp01(p.y * 1.6f + 0.9f)), head, px);
            for (int side = -1; side <= 1; side += 2)
            {
                Lay(ref c, new Color(1f, 0.65f, 0.75f, 0.7f), Oval(p, side * 0.27f, -0.18f, 0.09f, 0.055f), px * 3f);
                Lay(ref c, Ink, Oval(p, side * 0.17f, 0f, 0.055f, 0.08f), px);
                Lay(ref c, Color.white, Circle(p, side * 0.17f + 0.018f, 0.03f, 0.02f), px);
                float paw = Oval(p, side * 0.33f, -0.6f, 0.12f, 0.1f);
                Lay(ref c, Ink, paw - edge, px);
                Lay(ref c, fur, paw, px);
            }
            Lay(ref c, C(0xFF8AA6), Oval(p, 0f, -0.14f, 0.05f, 0.034f), px);
            Lay(ref c, Ink, Min(Line(p, 0f, -0.17f, 0f, -0.22f, 0.009f), Min(Line(p, 0f, -0.22f, -0.07f, -0.25f, 0.009f), Line(p, 0f, -0.22f, 0.07f, -0.25f, 0.009f))), px);
            float bow = Min(Oval(p, -0.13f, -0.47f, 0.13f, 0.08f), Oval(p, 0.13f, -0.47f, 0.13f, 0.08f));
            Lay(ref c, Ink, bow - edge, px);
            Lay(ref c, C(0x8A3AD8), bow, px);
            Lay(ref c, C(0xF2C84B), Circle(p, 0f, -0.47f, 0.05f), px);
            return c;
        }

        // The rabbit out of the hat, up = 0 to 1.
        public static Color RabbitInHat(Vector2 p, float px, float up)
        {
            Color c = Hat((p - V(0f, -0.38f)) / 0.62f, px / 0.62f, false);
            Vector2 r = (p - V(0f, Mathf.Lerp(-0.62f, 0.27f, up))) / 0.6f;
            if (p.y > -0.2f) c = Stack(c, Rabbit(r, px / 0.6f));
            return Stack(c, Hat((p - V(0f, -0.38f)) / 0.62f, px / 0.62f, true));
        }

        // One see-through drawing on top of another.
        private static Color Stack(Color under, Color over)
        {
            float a = over.a + under.a * (1f - over.a);
            if (a <= 0f) return Color.clear;
            Color rgb = (over * over.a + under * under.a * (1f - over.a)) / a;
            return new Color(rgb.r, rgb.g, rgb.b, a);
        }

        // A magic wand pointing up and right: black with white tips.
        public static Color Wand(Vector2 p, float px)
        {
            Color c = Color.clear;
            Vector2 q = Turn(p, -45f);
            float stick = EmojiArt.Box(q, V(0.075f, 1.15f), 0.03f);
            Lay(ref c, new Color(0.9f, 0.8f, 1f, 0.55f), stick - px * 3f, px * 2f);
            Lay(ref c, Color.Lerp(C(0x120A20), C(0x6A58A0), Mathf.Clamp01(1f - Mathf.Abs(q.x + 0.025f) * 22f)), stick, px);
            Lay(ref c, Color.Lerp(C(0xC8C0D8), Color.white, Mathf.Clamp01(1f - Mathf.Abs(q.x + 0.025f) * 18f)), Mathf.Max(stick, 0.86f - Mathf.Abs(q.y)), px);
            return c;
        }

        // A floating trick card: cream, gold-edged, with a purple star.
        public static Color TrickCard(Vector2 p, float px)
        {
            Color c = Color.clear;
            float card = EmojiArt.Box(p, V(0.66f, 0.94f), 0.1f);
            Lay(ref c, C(0xF2C84B), card, px);
            Lay(ref c, C(0xFFF8EA), card + 0.07f, px);
            Lay(ref c, C(0x7A2AC8), EmojiArt.Polygon(p / 0.42f, EmojiArt.Star) * 0.42f, px);
            return c;
        }

        // Clockwork

        // The distance to a cog of this many teeth; phase is in teeth.
        public static float CogDistance(Vector2 p, float radius, int teeth, float phase)
        {
            float tooth = 2f * radius / teeth, turn = Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f);
            float f = 1f - Mathf.Abs(Mathf.Repeat(turn * teeth + phase, 1f) - 0.5f) * 2f; // 1 in the middle of a tooth
            float rise = Mathf.Clamp01((f - 0.34f) / 0.26f);
            return (p.magnitude - radius - Mathf.Lerp(-tooth * 0.62f, tooth * 0.5f, rise)) * 0.8f;
        }

        // A whole cog: bevelled teeth, a sunken web with holes, and a hub with a bolt.
        public static Color Cog(Vector2 p, float px, float radius, int teeth, float phase, Color metal)
        {
            Color c = Color.clear;
            float d = CogDistance(p, radius, teeth, phase), r = p.magnitude;
            if (d > px * 3f) return c;
            float turn = Mathf.Atan2(p.y, p.x), spun = turn + phase / teeth * Mathf.PI * 2f;
            int holes = teeth >= 14 ? 6 : teeth >= 11 ? 5 : 4;
            float seg = Mathf.Repeat(spun / (Mathf.PI * 2f) * holes, 1f) - 0.5f;
            float across = seg * Mathf.PI * 2f / holes * r, hole = new Vector2(r - radius * 0.52f, across).magnitude - radius * 0.155f;
            float shape = Mathf.Max(d, -hole);
            float light = 0.5f + 0.5f * Mathf.Cos(turn - 2.2f);                                       // lit from the top left
            float sheen = Mathf.Pow(Mathf.Abs(Mathf.Cos(turn * 1f + 0.8f)), 12f) * 0.35f;                // brushed metal
            Color dark = metal * 0.28f; dark.a = 1f;
            Color face = metal * (0.62f + 0.3f * light + sheen); face.a = 1f;
            Lay(ref c, dark, shape - px * 1.2f, px);
            Lay(ref c, face, shape, px);
            float rim = Mathf.Abs(r - radius * 0.76f) - radius * 0.02f;
            Lay(ref c, new Color(dark.r, dark.g, dark.b, 0.75f), Mathf.Max(rim, shape), px);
            Color shine = Color.Lerp(metal, Color.white, 0.6f); shine.a = 0.75f * light;
            Lay(ref c, shine, Mathf.Max(Mathf.Abs(shape + px * 1.6f) - px * 0.8f, shape), px);               // the bevel
            Lay(ref c, dark, r - radius * 0.25f, px);
            Color hub = metal * (0.8f + 0.4f * light); hub.a = 1f;
            Lay(ref c, hub, r - radius * 0.215f, px);
            Lay(ref c, dark, Mathf.Max(Mathf.Abs(Turn(p, -spun * 0f + phase / teeth * 360f).x) - radius * 0.02f, r - radius * 0.14f), px); // the bolt's slot turns with it
            return c;
        }

        // Downpour

        // An open umbrella, ribs and a crook handle.
        public static Color Umbrella(Vector2 p, float px, Color cloth)
        {
            Color c = Color.clear; float edge = px * 2f;
            float pole = Min(Line(p, 0f, 0.7f, 0f, -0.62f, 0.022f), Mathf.Max(Mathf.Abs((p - V(0.12f, -0.62f)).magnitude - 0.12f) - 0.028f, p.y + 0.62f));
            Lay(ref c, Ink, pole - edge * 0.7f, px);
            Lay(ref c, C(0xC98F4A), pole, px);
            float dome = Mathf.Max(Oval(p, 0f, 0.02f, 0.94f, 0.7f), -p.y + 0.02f);
            float f = Mathf.Repeat((p.x / 0.94f + 1f) * 2.5f, 1f) - 0.5f;                                 // five scallops along the hem
            dome = Mathf.Max(dome, 0.12f - f * f * 0.42f - p.y);
            Lay(ref c, Ink, dome - edge, px);
            float bow = p.x / Mathf.Max(0.05f, Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((p.y - 0.02f) / 0.7f, 2f))) * 0.94f);
            int panel = Mathf.FloorToInt((Mathf.Clamp(bow, -0.999f, 0.999f) + 1f) * 2.5f);
            Color side = panel % 2 == 0 ? cloth : Color.Lerp(cloth, Color.white, 0.22f);
            Lay(ref c, side * new Color(0.82f + 0.25f * Mathf.Clamp01(p.y), 0.82f + 0.25f * Mathf.Clamp01(p.y), 0.82f + 0.25f * Mathf.Clamp01(p.y), 1f), dome, px);
            Lay(ref c, new Color(1f, 1f, 1f, 0.35f), Mathf.Max(Oval(p, -0.35f, 0.42f, 0.2f, 0.09f), dome), px * 3f);
            Lay(ref c, Ink, Line(p, 0f, 0.7f, 0f, 0.84f, 0.028f), px);
            return c;
        }

        // Azure Veins

        // Veins branching out from the middle, forking as they go. Gives the distance to the nearest one, and how thick it is there.
        public static float VeinDistance(Vector2 p, out float half)
        {
            float r = p.magnitude;
            float ang = Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f);
            // sideways wobble, gentler in angle further out so a vein never curls back on itself
            float wob = ((CodeCosmetics.Noise(p * 2.1f + V(17.3f, 5.1f)) - 0.5f) * 0.036f + (CodeCosmetics.Noise(p * 5.3f + V(3.7f, 29.9f)) - 0.5f) * 0.009f) / Mathf.Max(0.25f, r);
            const int trunks = 7;
            float u = Mathf.Repeat((ang + wob * Mathf.Clamp01(r * 2f)) * trunks, 1f) - 0.5f;
            half = 0.034f;
            float gap = 0.25f;
            float from = 0.16f;
            for (int k = 0; k < 4; k++)
            {
                float split = Mathf.Clamp01((r - from) / (from * 1.3f));
                if (split <= 0f) break;
                u = Mathf.Abs(u) - gap * (0.35f + 0.65f * split) * Mathf.Clamp01(split * 5f);
                half *= Mathf.Lerp(1f, 0.74f, Mathf.Clamp01(split * 3f));
                gap *= 0.5f;
                from *= 2.1f;
            }
            return Mathf.Abs(u) / trunks * Mathf.PI * 2f * r - half;
        }

        // The veins on their own: a white-hot middle in a blue glow, see-through between them.
        public static Color VeinWeb(Vector2 p, float px)
        {
            float d = VeinDistance(p * 1.6f, out float half) / 1.6f;
            float fade = Mathf.Clamp01((1f - p.magnitude) * 4f);
            float core = Mathf.Clamp01(0.5f - (d + half * 0.25f) / px), glow = Mathf.Exp(-Mathf.Max(0f, d) * 34f) * 0.45f;
            Color c = Color.Lerp(C(0x1E7BFF), C(0xE4FAFF), core);
            c.a = Mathf.Max(core, glow) * fade;
            return c;
        }
    }
}
