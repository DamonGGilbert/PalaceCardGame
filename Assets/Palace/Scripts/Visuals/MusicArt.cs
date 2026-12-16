using UnityEngine;

namespace Palace
{
    // Music notes and the treble clef, drawn in code (the Encore set): distances for the card art, pictures, frame and effects.
    public static class MusicArt
    {
        // Distance to a note in a -1 to 1 box. Kinds: 0 a quarter note, 1 an eighth note with its flag, 2 a beamed pair.
        public static float Note(Vector2 p, int kind)
        {
            if (kind == 2)
            {
                float pair = Mathf.Min(Head(p - new Vector2(-0.56f, -0.62f), 0.27f, 0.2f), Head(p - new Vector2(0.42f, -0.46f), 0.27f, 0.2f));
                pair = Mathf.Min(pair, EmojiArt.Segment(p, new Vector2(-0.34f, -0.58f), new Vector2(-0.34f, 0.6f)) - 0.05f);
                pair = Mathf.Min(pair, EmojiArt.Segment(p, new Vector2(0.64f, -0.42f), new Vector2(0.64f, 0.76f)) - 0.05f);
                return Mathf.Min(pair, EmojiArt.Polygon(p, Beam));
            }
            float d = Head(p - new Vector2(-0.16f, -0.62f), 0.3f, 0.22f);
            d = Mathf.Min(d, EmojiArt.Segment(p, new Vector2(0.09f, -0.58f), new Vector2(0.09f, 0.86f)) - 0.05f);
            return kind == 1 ? Mathf.Min(d, Along(p, FlagLine)) : d;
        }

        private static readonly Vector2[] Beam = { new Vector2(-0.39f, 0.4f), new Vector2(0.69f, 0.58f), new Vector2(0.69f, 0.82f), new Vector2(-0.39f, 0.64f) };

        private static float Head(Vector2 p, float rx, float ry)
        {
            p = EmojiArt.Rotate(p, 22f);
            return (new Vector2(p.x / rx, p.y / ry).magnitude - 1f) * ry;
        }

        // The clef's line, from the inner curl to the tail, in stave spaces from the G line (z = half its thickness).
        private static readonly Vector3[] ClefPoints =
        {
            new Vector3(-0.30f, -0.42f, 0.08f), new Vector3(-0.50f, 0.05f, 0.10f), new Vector3(-0.25f, 0.55f, 0.13f), new Vector3(0.25f, 0.74f, 0.17f),
            new Vector3(0.80f, 0.42f, 0.20f), new Vector3(0.98f, -0.15f, 0.19f), new Vector3(0.65f, -0.72f, 0.14f), new Vector3(0.05f, -0.98f, 0.10f),
            new Vector3(-0.70f, -0.80f, 0.12f), new Vector3(-1.22f, -0.22f, 0.19f), new Vector3(-1.28f, 0.55f, 0.21f), new Vector3(-0.90f, 1.42f, 0.18f),
            new Vector3(-0.22f, 2.22f, 0.15f), new Vector3(0.40f, 3.00f, 0.18f), new Vector3(0.70f, 3.80f, 0.19f), new Vector3(0.64f, 4.55f, 0.13f),
            new Vector3(0.38f, 4.95f, 0.07f), new Vector3(0.06f, 4.55f, 0.09f), new Vector3(-0.10f, 3.80f, 0.10f), new Vector3(-0.02f, 2.80f, 0.10f),
            new Vector3(0.18f, 1.20f, 0.10f), new Vector3(0.38f, -0.60f, 0.10f), new Vector3(0.50f, -1.70f, 0.10f), new Vector3(0.40f, -2.35f, 0.10f),
            new Vector3(0.02f, -2.68f, 0.09f), new Vector3(-0.42f, -2.50f, 0.08f)
        };

        private static readonly Vector3[] ClefLine = SmoothLine(ClefPoints, 4);

        // The eighth note's flag: thick by the stem, curling to a point.
        private static readonly Vector3[] FlagLine = SmoothLine(new[]
        {
            new Vector3(0.10f, 0.80f, 0.06f), new Vector3(0.17f, 0.56f, 0.11f), new Vector3(0.36f, 0.34f, 0.10f), new Vector3(0.50f, 0.10f, 0.065f),
            new Vector3(0.50f, -0.10f, 0.04f), new Vector3(0.40f, -0.28f, 0.012f)
        }, 4);

        // A smooth curve through the points.
        private static Vector3[] SmoothLine(Vector3[] p, int steps)
        {
            var line = new Vector3[(p.Length - 1) * steps + 1];
            for (int i = 0; i < p.Length - 1; i++)
            {
                Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)];
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps;
                    line[i * steps + k] = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
                }
            }
            line[line.Length - 1] = p[p.Length - 1];
            return line;
        }

        // Distance to a treble clef, in stave spaces from where the G line crosses it (about 7.8 tall, -2.8 to 5).
        public static float Clef(Vector2 p) => Mathf.Min((p - new Vector2(-0.42f, -2.2f)).magnitude - 0.32f, Along(p, ClefLine));

        // Distance to a line whose thickness changes along it.
        private static float Along(Vector2 p, Vector3[] line)
        {
            float best = float.MaxValue;
            for (int i = 1; i < line.Length; i++)
            {
                Vector3 a = line[i - 1], b = line[i];
                float abx = b.x - a.x, aby = b.y - a.y, px = p.x - a.x, py = p.y - a.y;
                float k = Mathf.Clamp01((px * abx + py * aby) / Mathf.Max(0.00001f, abx * abx + aby * aby));
                float dx = px - abx * k, dy = py - aby * k;
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy) - Mathf.Lerp(a.z, b.z, k));
            }
            return best;
        }

        // The Encore colours: cyan, pink, gold, violet, green and orange.
        public static readonly Color[] Colours =
        {
            new Color(0.35f, 0.92f, 1f), new Color(1f, 0.45f, 0.78f), new Color(1f, 0.83f, 0.36f),
            new Color(0.72f, 0.58f, 1f), new Color(0.5f, 1f, 0.66f), new Color(1f, 0.62f, 0.36f)
        };

        // The winner's tune (written for the game): semitones from middle-octave C, length in eighth notes, and height on the stave (0 = bottom line).
        public static readonly (int semitone, int length, int step)[] Tune =
        {
            (-5, 1, 2), (0, 1, 5), (2, 1, 6), (4, 2, 7), (2, 1, 6), (4, 1, 7), (7, 2, 9),
            (9, 1, 10), (7, 1, 9), (5, 1, 8), (7, 1, 9), (11, 1, 11), (12, 4, 12)
        };
    }
}
