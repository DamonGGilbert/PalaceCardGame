using UnityEngine;

namespace Palace
{
    // The frames of Country Barn, Power Trio, Cottage Garden, Warsaw Folk and Head Chef.
    internal static partial class FrameArt
    {
        // A stitched leather belt with silver studs and gold stars.
        private static void Leather(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, Mix(a, Dim(a, 0.7f), CodeCosmetics.Noise(s.p * 26f)), -1f, 1f, 0.35f);
            foreach (float v in new[] { -0.7f, 0.7f })
            {
                Vector2 stitch = Place(s, 44, 0f, out _) - new Vector2(0f, v * W);
                Put(ref c, Pale(b, 0.4f), EmojiArt.Box(stitch, new Vector2(0.024f, 0.008f), 0.008f));
            }
            Vector2 q = Place(s, 8, 0f, out int id);
            Ball(ref c, s, id % 2 == 0 ? new Color(0.8f, 0.83f, 0.9f) : Dim(b, 0.9f), q, W * (id % 2 == 0 ? 1.45f : 0.7f));
            if (id % 2 == 0) Star(ref c, s, b, q, W * 1.15f);
        }

        // A brass cymbal's edge, clamped with chrome lugs.
        private static void Brass(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, Dim(a, 0.9f + 0.12f * Mathf.Sin(s.v * 26f)), -1f, 1f, 0.8f);
            Shine(ref c, Pale(a, 0.75f), Mathf.Pow(Mathf.Abs(Mathf.Cos(s.turn * Mathf.PI * 2f - 0.8f)), 12f) * 0.75f * Mathf.Clamp01(1.05f - Mathf.Abs(s.v)));
            Vector2 q = Place(s, 6, 0f, out _);
            float lug = EmojiArt.Box(q, new Vector2(W * 0.42f, W * 1.6f), W * 0.25f);
            Put(ref c, new Color(0f, 0f, 0f, 0.5f), lug - 1.5f * Px);
            Put(ref c, Lit(s, new Color(0.82f, 0.86f, 0.94f), Mathf.Clamp(q.x / (W * 0.42f), -1f, 1f) * 0.8f, 0f, 1f), lug);
            Ball(ref c, s, b, q, W * 0.42f);
        }

        // Garden flowers wound round with leaves.
        private static void Garland(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, Dim(b, 0.7f), -0.3f, 0.3f);
            Vector2 leaf = Place(s, 26, 0.5f, out int n);
            leaf = EmojiArt.Rotate(leaf, n % 2 == 0 ? 38f : -38f);
            float d = (new Vector2(leaf.x / (W * 0.55f), leaf.y / (W * 1.5f)).magnitude - 1f) * W * 0.55f;
            Put(ref c, Dim(b, 0.35f), d - 1.3f * Px);
            Put(ref c, Mix(b, Pale(b, 0.4f), Rnd(n, 5)), d);
            Color sun = new Color(1f, 0.76f, 0.16f), daisy = new Color(1f, 0.99f, 0.95f), blue = new Color(0.45f, 0.55f, 1f);
            Vector2 small = Place(s, 6, 0.5f, out int k), big = Place(s, 6, 0f, out int g);
            Flower(ref c, s, k % 2 == 0 ? daisy : blue, sun, small, W * 1.4f);
            Flower(ref c, s, g % 2 == 0 ? a : sun, g % 2 == 0 ? sun : new Color(0.42f, 0.22f, 0.08f), big, W * 1.95f);
        }

        // Red enamel with a white zigzag, folk flowers and amber beads.
        private static void Enamel(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, a, -1f, 1f, 0.7f);
            float zig = Mathf.Abs(Mathf.Repeat(s.turn * 36f, 1f) - 0.5f) * 2f;
            Put(ref c, b, (Mathf.Abs(s.v - (zig - 0.5f) * 1.1f) - 0.17f) * W);
            Rims(ref c, s, new Color(0.96f, 0.76f, 0.28f), 0.2f);
            Vector2 q = Place(s, 8, 0f, out int id);
            if (id % 2 != 0) { Ball(ref c, s, new Color(0.95f, 0.55f, 0.1f), q, W * 0.95f, 1f); return; }
            Flower(ref c, s, b, new Color(0.12f, 0.5f, 0.28f), q, W * 2.05f);
            Flower(ref c, s, a, new Color(0.97f, 0.74f, 0.2f), q, W * 1.25f);
        }

        // A china plate's rim set with cherry tomatoes and basil.
        private static void China(ref Color c, Spot s, Color a, Color b)
        {
            Tube(ref c, s, a, -1f, 1f, 1f);
            Put(ref c, b, (Mathf.Abs(s.v - 0.62f) - 0.14f) * W);
            Put(ref c, b, (Mathf.Abs(s.v + 0.7f) - 0.07f) * W);
            Vector2 q = Place(s, 6, 0f, out _);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 l = EmojiArt.Rotate(q - new Vector2(side * W * 1.55f, 0f), side * -74f);
                float d = (new Vector2(l.x / (W * 0.5f), l.y / (W * 1.05f)).magnitude - 1f) * W * 0.5f;
                Put(ref c, new Color(0.08f, 0.26f, 0.08f), d - 1.3f * Px);
                Put(ref c, Mix(new Color(0.22f, 0.6f, 0.2f), new Color(0.5f, 0.8f, 0.3f), Mathf.Clamp01(0.5f + l.x / W)), d);
            }
            Ball(ref c, s, new Color(0.92f, 0.16f, 0.12f), q, W * 1.25f, 1f);
            float a5 = Mathf.Repeat(Mathf.Atan2(q.x, q.y) / (Mathf.PI * 2f) * 5f, 1f) - 0.5f;
            Put(ref c, new Color(0.3f, 0.62f, 0.2f), q.magnitude - W * Mathf.Lerp(0.62f, 0.12f, Mathf.Abs(a5) * 2f));
        }
    }
}
