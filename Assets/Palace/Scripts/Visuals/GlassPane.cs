using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // A sheet of violet glass that cracks from one point and then bursts into shards. It can carry a picture, which breaks up with it.
    public sealed class GlassPane : MonoBehaviour
    {
        private sealed class Shard
        {
            public Vector2[] Points;
            public float[] Far;      // how far out each corner is: 0 at the blow, 1 at the edge
            public Vector2 Middle, Way;
            public float MiddleFar, Speed, Spin, Flip, Axis, Shade, Life;
        }

        private const float Spread = 0.16f, LongestLife = 1.05f; // seconds: the burst runs outwards, then every shard is gone
        public const float Over = Spread + LongestLife;

        private readonly List<Shard> shards = new List<Shard>();
        private Sheet picture, glass;
        private float reachMost, edge, crack, fly = -1f, haze, faded = 1f;

        // reach: how far the glass goes in each direction from the blow. corners: directions that must be exact.
        public static GlassPane Create(Transform parent, Vector2 blow, Func<float, float> reach, float[] corners, int spokes, int seed, float edge)
        {
            var root = UIBuild.Rect("Glass", parent, Vector2.zero, Vector2.zero);
            var pane = root.gameObject.AddComponent<GlassPane>();
            pane.edge = edge;
            pane.picture = Sheet.Create(pane, root, true);
            pane.glass = Sheet.Create(pane, root, false);
            pane.Cut(blow, reach, corners, spokes, new System.Random(seed));
            pane.Hide();
            return pane;
        }

        // A plain oblong of glass.
        public static GlassPane Oblong(Transform parent, Vector2 size, Vector2 blow, int spokes, int seed, float edge)
        {
            Vector2 half = size * 0.5f;
            float Reach(float a)
            {
                float x = Mathf.Cos(a), y = Mathf.Sin(a);
                float across = Mathf.Abs(x) < 0.0001f ? float.MaxValue : ((x > 0f ? half.x : -half.x) - blow.x) / x;
                float up = Mathf.Abs(y) < 0.0001f ? float.MaxValue : ((y > 0f ? half.y : -half.y) - blow.y) / y;
                return Mathf.Min(across, up);
            }
            float Corner(float x, float y) => Mathf.Atan2(y * half.y - blow.y, x * half.x - blow.x);
            return Create(parent, blow, Reach, new[] { Corner(1f, 1f), Corner(-1f, 1f), Corner(-1f, -1f), Corner(1f, -1f) }, spokes, seed, edge);
        }

        private void Cut(Vector2 blow, Func<float, float> reach, float[] corners, int spokes, System.Random rng)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            const float turn = Mathf.PI * 2f;
            var angles = new List<float>();
            for (int i = 0; i < spokes; i++) angles.Add((i + R(-0.34f, 0.34f)) / spokes * turn);
            foreach (float corner in corners ?? Array.Empty<float>())
            {
                int near = 0;
                for (int i = 1; i < spokes; i++)
                    if (Mathf.Abs(Mathf.DeltaAngle(angles[i] * Mathf.Rad2Deg, corner * Mathf.Rad2Deg)) < Mathf.Abs(Mathf.DeltaAngle(angles[near] * Mathf.Rad2Deg, corner * Mathf.Rad2Deg))) near = i;
                angles[near] = Mathf.Repeat(corner, turn);
            }
            for (int i = 0; i < spokes; i++) angles[i] = Mathf.Repeat(angles[i], turn);
            angles.Sort();

            float[] rings = { 0f, 0.13f, 0.33f, 0.62f, 1f };
            int last = rings.Length - 1;
            var points = new Vector2[spokes, rings.Length];
            var far = new float[spokes, rings.Length];
            for (int i = 0; i < spokes; i++)
            {
                float length = reach(angles[i]);
                reachMost = Mathf.Max(reachMost, length);
                for (int j = 0; j <= last; j++)
                {
                    far[i, j] = j == 0 || j == last ? rings[j] : rings[j] * R(0.72f, 1.3f);
                    float a = angles[i] + (j == 0 || j == last ? 0f : R(-0.06f, 0.06f));
                    points[i, j] = blow + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * length * far[i, j];
                }
            }
            for (int i = 0; i < spokes; i++)
            {
                int n = (i + 1) % spokes;
                for (int j = 0; j < last; j++)
                {
                    Vector2 a = points[i, j], b = points[n, j], c = points[n, j + 1], d = points[i, j + 1];
                    float fa = far[i, j], fb = far[n, j], fc = far[n, j + 1], fd = far[i, j + 1];
                    if (j == 0) Add(new[] { a, d, c }, new[] { fa, fd, fc });
                    else if (R(0f, 1f) < 0.3f) Add(new[] { a, b, c, d }, new[] { fa, fb, fc, fd });
                    else if (R(0f, 1f) < 0.5f) { Add(new[] { a, b, c }, new[] { fa, fb, fc }); Add(new[] { a, c, d }, new[] { fa, fc, fd }); }
                    else { Add(new[] { a, b, d }, new[] { fa, fb, fd }); Add(new[] { b, c, d }, new[] { fb, fc, fd }); }
                }
            }

            void Add(Vector2[] corner, float[] outward)
            {
                var s = new Shard { Points = corner, Far = outward };
                for (int k = 0; k < corner.Length; k++) { s.Middle += corner[k] / corner.Length; s.MiddleFar += outward[k] / corner.Length; }
                s.Way = (s.Middle - blow).normalized + new Vector2(R(-0.3f, 0.3f), R(-0.3f, 0.3f));
                s.Speed = R(0.25f, 0.95f);
                s.Spin = R(-4.5f, 4.5f);
                s.Flip = R(2.5f, 9f) * (R(0f, 1f) < 0.5f ? -1f : 1f);
                s.Axis = R(0f, Mathf.PI);
                s.Shade = R(0f, 1f);
                s.Life = R(0.62f, 1f) * LongestLife;
                shards.Add(s);
            }
        }

        public float PictureFade = 1f, Growth = 0.7f; // how solid the picture is before it bursts, and how far the pieces come towards you

        // The picture in the glass (or null for clear glass), and the size it is shown at.
        public void SetPicture(Texture texture, Vector2 size)
        {
            if (picture.Shown == texture) return;
            picture.Shown = texture;
            picture.Size = size;
            picture.SetMaterialDirty();
        }

        public void Hide()
        {
            crack = haze = 0f;
            fly = -1f;
            picture.enabled = glass.enabled = false;
        }

        // cracks: 0 to 1, how far the cracks have run. flying: seconds since it burst (below 0: not yet). sheen: how strongly the whole sheet shows, 0 to 1.
        public void Pose(float cracks, float flying, float sheen)
        {
            if (flying > Over || cracks <= 0f && sheen <= 0f && flying < 0f)
            {
                if (glass.enabled) Hide();
                return;
            }
            if (glass.enabled && flying < 0f && fly < 0f && Mathf.Approximately(cracks, crack) && Mathf.Approximately(sheen, haze) && Mathf.Approximately(faded, PictureFade)) return;
            crack = cracks;
            fly = flying;
            haze = sheen;
            faded = PictureFade;
            glass.enabled = true;
            picture.enabled = picture.Shown != null;
            glass.SetVerticesDirty();
            if (picture.enabled) picture.SetVerticesDirty();
        }

        private static readonly Vector2[] at = new Vector2[4];
        private Color Violet = new Color(0.50f, 0.20f, 1f), Lilac = new Color(0.93f, 0.84f, 1f), Rose = new Color(1f, 0.45f, 0.92f);

        // Another colour of glass (or ice): its body, its bright edges, and the colour some pieces lean to.
        public void Tint(Color body, Color edges, Color lean) { Violet = body; Lilac = edges; Rose = lean; }

        private void Fill(VertexHelper vh, bool pictured, Vector2 size)
        {
            vh.Clear();
            foreach (Shard s in shards)
            {
                float age = fly - s.MiddleFar * Spread, alpha = 1f, facing = 1f, glint = 0f;
                int n = s.Points.Length;
                if (age <= 0f)
                {
                    Vector2 slip = s.Way * (reachMost * 0.006f * s.Shade * Mathf.Clamp01((crack - s.MiddleFar) * 4f)); // cracked pieces sit a touch out of line
                    for (int k = 0; k < n; k++) at[k] = s.Points[k] + slip;
                }
                else
                {
                    if (age >= s.Life) continue;
                    float gone = age / s.Life, turn = s.Spin * age;
                    alpha = 1f - gone * gone * gone;
                    facing = Mathf.Cos(s.Flip * age);
                    glint = Mathf.Pow(Mathf.Abs(Mathf.Sin(s.Flip * age + s.Shade * 3f)), 10f);
                    Vector2 middle = s.Middle + s.Way * (reachMost * s.Speed * (1f - Mathf.Exp(-2.6f * age))) - new Vector2(0f, reachMost * 0.55f * age * age);
                    float grow = 1f + Growth * s.Shade * age, ax = Mathf.Cos(s.Axis), ay = Mathf.Sin(s.Axis), cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
                    for (int k = 0; k < n; k++)
                    {
                        Vector2 p = s.Points[k] - s.Middle;
                        float along = p.x * ax + p.y * ay, over = (p.y * ax - p.x * ay) * facing; // tumbling about its own axis
                        p = new Vector2(along * ax - over * ay, along * ay + over * ax) * grow;
                        at[k] = middle + new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos);
                    }
                }

                int first = vh.currentVertCount;
                for (int k = 0; k < n; k++)
                {
                    float seen = age > 0f ? 1f : Mathf.Clamp01((crack * 1.3f - s.Far[k]) * 5f), lit = (k + s.Shade * 2f) % n / n; // a slant of light over each piece
                    Color c;
                    if (pictured)
                    {
                        float dark = age > 0f ? 0.72f + 0.28f * Mathf.Abs(facing) : 1f - 0.22f * s.Shade * seen;
                        c = Color.Lerp(Color.white, new Color(0.80f, 0.62f, 1f), age > 0f ? 0.7f : 0.35f * seen) * dark;
                        c.a = age > 0f ? alpha : alpha * PictureFade;
                    }
                    else
                    {
                        c = Color.Lerp(Color.Lerp(Violet, Rose, s.Shade * 0.5f), Lilac, Mathf.Clamp01(lit * 0.45f + glint));
                        c.a = alpha * Mathf.Clamp01(age > 0f ? 0.26f + 0.24f * lit + 0.6f * glint : Mathf.Max(haze * (0.22f + 0.2f * s.Shade * seen), seen * (0.08f + 0.22f * lit * s.Shade)));
                    }
                    vh.AddVert(at[k], c, new Vector2(s.Points[k].x / size.x + 0.5f, s.Points[k].y / size.y + 0.5f));
                }
                for (int k = 2; k < n; k++) vh.AddTriangle(first, first + k - 1, first + k);
                if (pictured) continue;

                Vector2 heart = Vector2.zero;
                for (int k = 0; k < n; k++) heart += at[k] / n;
                for (int k = 0; k < n; k++) // the bright cut edges, sharp outside and fading in
                {
                    int m = (k + 1) % n;
                    float a = age > 0f ? alpha : Mathf.Clamp01((crack * 1.3f - s.Far[k]) * 5f), b = age > 0f ? alpha : Mathf.Clamp01((crack * 1.3f - s.Far[m]) * 5f);
                    if (a <= 0f && b <= 0f) continue;
                    int start = vh.currentVertCount;
                    float wide = edge * (0.6f + 0.9f * s.Shade);
                    Color ca = Lilac, cb = Lilac, inner = Violet, outer = Lilac;
                    ca.a = a * 0.95f;
                    cb.a = b * 0.95f;
                    inner.a = outer.a = 0f;
                    vh.AddVert(at[k], ca, Vector2.zero);
                    vh.AddVert(at[m], cb, Vector2.zero);
                    vh.AddVert(Vector2.MoveTowards(at[m], heart, wide * 1.6f), inner, Vector2.zero);
                    vh.AddVert(Vector2.MoveTowards(at[k], heart, wide * 1.6f), inner, Vector2.zero);
                    vh.AddTriangle(start, start + 1, start + 2);
                    vh.AddTriangle(start, start + 2, start + 3);
                    vh.AddVert(at[k] + (at[k] - heart).normalized * (edge * 0.3f), outer, Vector2.zero); // softens the outside, so it never looks jagged
                    vh.AddVert(at[m] + (at[m] - heart).normalized * (edge * 0.3f), outer, Vector2.zero);
                    vh.AddTriangle(start + 4, start + 5, start + 1);
                    vh.AddTriangle(start + 4, start + 1, start);
                }
            }
        }

        // One layer of it: the picture, or the glass over the top.
        [RequireComponent(typeof(CanvasRenderer))] // the Editor complains without it; a built game adds it by itself
        private sealed class Sheet : MaskableGraphic
        {
            private GlassPane pane;
            private bool pictured;
            public Texture Shown;
            public Vector2 Size = Vector2.one;

            public static Sheet Create(GlassPane pane, RectTransform parent, bool pictured)
            {
                var sheet = UIBuild.Rect(pictured ? "Picture" : "Shards", parent, Vector2.zero, Vector2.zero).gameObject.AddComponent<Sheet>();
                sheet.pane = pane;
                sheet.pictured = pictured;
                sheet.raycastTarget = false;
                return sheet;
            }

            public override Texture mainTexture => pictured && Shown != null ? Shown : s_WhiteTexture;

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                if (pane != null) pane.Fill(vh, pictured, Size);
                else vh.Clear();
            }
        }
    }
}
