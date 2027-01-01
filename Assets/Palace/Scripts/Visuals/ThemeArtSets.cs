using UnityEngine;

namespace Palace
{
    // Drawings for Grand Illusion, Clockwork, Downpour and Azure Veins.
    public static partial class ThemeArt
    {
        // Grand Illusion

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

        // Azure Veins

        // Veins forking out from the middle. Gives the distance to the nearest and how thick it is.
        public static float VeinDistance(Vector2 p, out float half)
        {
            float r = p.magnitude;
            float ang = Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f);
            // sideways wobble, gentler in angle further out so a vein never curls back on itself
            float wob = ((ArtNoise.Noise(p * 2.1f + V(17.3f, 5.1f)) - 0.5f) * 0.036f + (ArtNoise.Noise(p * 5.3f + V(3.7f, 29.9f)) - 0.5f) * 0.009f) / Mathf.Max(0.25f, r);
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
