using UnityEngine;

namespace Palace
{
    // The reaction faces, in the order they sit on their sheet, and the shapes other pictures are painted with.
    public static class EmojiArt
    {
        public static readonly string[] Names =
            { "Smile", "Laughing", "Wink", "Wow", "Aww", "Cool", "Heart eyes", "Heart", "Fire", "Crown", "Star", "Cards" };

        public static int Count => Names.Length;
        private const float Px = 2f / 128f;

        public static Sprite Get(int index) => index < 0 || index >= Count ? null : PictureSheet.Cut("Emoji", index, 4);

        // shapes (distance: negative inside)

        internal static readonly Vector2[] Star = MakeStar();
        internal static readonly Vector2[] Crown =
        {
            new Vector2(-0.72f, -0.55f), new Vector2(0.72f, -0.55f), new Vector2(0.8f, 0.45f), new Vector2(0.38f, 0.02f),
            new Vector2(0f, 0.6f), new Vector2(-0.38f, 0.02f), new Vector2(-0.8f, 0.45f)
        };
        internal static readonly Vector2[] Flame =
        {
            new Vector2(0.02f, 0.92f), new Vector2(0.28f, 0.52f), new Vector2(0.56f, 0.18f), new Vector2(0.62f, -0.22f),
            new Vector2(0.48f, -0.6f), new Vector2(0.16f, -0.84f), new Vector2(-0.16f, -0.84f), new Vector2(-0.48f, -0.6f),
            new Vector2(-0.62f, -0.24f), new Vector2(-0.55f, 0.12f), new Vector2(-0.34f, 0.3f), new Vector2(-0.3f, 0.58f)
        };

        private static Vector2[] MakeStar()
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float r = i % 2 == 0 ? 0.9f : 0.4f;
                pts[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 0.05f);
            }
            return pts;
        }

        internal static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

        internal static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        internal static float Box(Vector2 p, Vector2 half, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half + new Vector2(radius, radius);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        // A heart with its point at (0, 0) and about 1.1 tall.
        internal static float Heart(Vector2 p)
        {
            p.x = Mathf.Abs(p.x);
            if (p.y + p.x > 1f) return (p - new Vector2(0.25f, 0.75f)).magnitude - Mathf.Sqrt(2f) / 4f;
            float a = (p - new Vector2(0f, 1f)).sqrMagnitude;
            float b = (p - 0.5f * Mathf.Max(p.x + p.y, 0f) * Vector2.one).sqrMagnitude;
            return Mathf.Sqrt(Mathf.Min(a, b)) * Mathf.Sign(p.x - p.y);
        }

        internal static float Drop(Vector2 p, Vector2 c, float r)
        {
            Vector2 q = p - c;
            float round = q.magnitude - r;
            float tip = Segment(q, new Vector2(0f, r * 1.9f), new Vector2(0f, 0f)) - r * (0.9f - Mathf.Clamp01(q.y / (r * 1.9f)) * 0.9f);
            return Mathf.Min(round, tip);
        }

        internal static float Polygon(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i], w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        internal static Vector2 Rotate(Vector2 p, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            return new Vector2(p.x * cs + p.y * sn, -p.x * sn + p.y * cs);
        }

        // Paints a shape over what's there, anti-aliased by its distance field.
        internal static void Layer(ref Color dst, Color src, float distance)
        {
            float a = Mathf.Clamp01(0.5f - distance / Px) * src.a;
            if (a <= 0f) return;
            float outA = a + dst.a * (1f - a);
            Color rgb = (src * a + dst * dst.a * (1f - a)) / Mathf.Max(outA, 0.0001f);
            dst = new Color(rgb.r, rgb.g, rgb.b, outA);
        }
    }
}
