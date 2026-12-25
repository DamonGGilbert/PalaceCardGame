using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // A crackling fork of lightning between two points: a white-hot core in a coloured glow, with branches. Strike again for a new shape.
    [RequireComponent(typeof(CanvasRenderer))] // the Editor complains without it; a built game adds it by itself
    public sealed class BoltLine : MaskableGraphic
    {
        private readonly List<(Vector2[] points, float width)> forks = new List<(Vector2[], float)>();
        private Color glow = Color.white;

        public static BoltLine Create(Transform parent, Color glow)
        {
            var bolt = UIBuild.Rect("Bolt", parent, Vector2.zero, Vector2.zero).gameObject.AddComponent<BoltLine>();
            bolt.raycastTarget = false;
            bolt.glow = glow;
            return bolt;
        }

        // rough: how far it strays from a straight line, as a share of its length.
        public void Strike(Vector2 from, Vector2 to, float width, float rough = 0.12f, int branches = 3)
        {
            forks.Clear();
            Vector2[] main = Path(from, to, rough, 16);
            forks.Add((main, width));
            Vector2 way = to - from;
            for (int i = 0; i < branches; i++)
            {
                int at = Random.Range(2, 12);
                float turn = Random.Range(18f, 52f) * (Random.value < 0.5f ? -1f : 1f);
                Vector2 off = Quaternion.Euler(0f, 0f, turn) * way * Random.Range(0.14f, 0.34f);
                forks.Add((Path(main[at], main[at] + off, rough * 1.2f, 8), width * 0.45f));
            }
            SetVerticesDirty();
        }

        private static Vector2[] Path(Vector2 from, Vector2 to, float rough, int steps)
        {
            var p = new Vector2[steps + 1];
            p[0] = from;
            p[steps] = to;
            Vector2 side = new Vector2(from.y - to.y, to.x - from.x) * rough;
            for (int gap = steps; gap > 1; gap /= 2, side *= 0.52f)
                for (int i = gap / 2; i < steps; i += gap) p[i] = (p[i - gap / 2] + p[i + gap / 2]) * 0.5f + side * Random.Range(-1f, 1f);
            return p;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Color halo = glow, soft = glow, core = Color.Lerp(glow, Color.white, 0.85f);
            halo.a = 0.50f * color.a;
            soft.a = 0f;
            core.a = color.a;
            foreach (var (points, width) in forks)
            {
                Strip(vh, points, width * 4.2f, halo, soft);
                Strip(vh, points, width, core, new Color(core.r, core.g, core.b, core.a * 0.25f));
            }
        }

        // A ribbon along the points, thinner towards its end; inner in the middle, outer at both edges.
        private static void Strip(VertexHelper vh, Vector2[] points, float width, Color inner, Color outer)
        {
            int first = vh.currentVertCount, n = points.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 way = (points[Mathf.Min(n - 1, i + 1)] - points[Mathf.Max(0, i - 1)]).normalized, side = new Vector2(-way.y, way.x) * (width * 0.5f * (1f - 0.6f * i / (n - 1f)));
                vh.AddVert(points[i] + side, outer, Vector2.zero);
                vh.AddVert(points[i], inner, Vector2.zero);
                vh.AddVert(points[i] - side, outer, Vector2.zero);
                if (i == 0) continue;
                int a = first + (i - 1) * 3;
                vh.AddTriangle(a, a + 1, a + 4);
                vh.AddTriangle(a, a + 4, a + 3);
                vh.AddTriangle(a + 1, a + 2, a + 5);
                vh.AddTriangle(a + 1, a + 5, a + 4);
            }
        }
    }
}
