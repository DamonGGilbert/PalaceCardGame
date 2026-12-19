using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    // A football drawn in code (the Matchday sets): a real 32-panel ball, 12 dark patches and 20 white panels, that can spin.
    public static class FootballArt
    {
        private const float PatchAt = 2.32744f, PanelAt = 2.26728f;   // how far each kind of panel sits from the middle of the ball
        private static readonly Vector3 Axis = new Vector3(0.82f, 0.42f, 0.39f).normalized;
        private static readonly Vector3 Light = new Vector3(-0.45f, 0.62f, 0.64f).normalized;
        private static readonly Vector3[] rolling = Panels(Axis), facing = Panels(Vector3.forward); // the 12 patches first, then the 20 panels

        // The colour of a ball at p (the ball fills a circle of radius 1). turn 0 to 1 is one seamless step of its spin.
        public static Color Ball(Vector2 p, float turn, Color patch, float radiusPx) => Shade(p, turn, patch, radiusPx, rolling, Axis);

        // The same ball with one dark patch facing you: easiest to recognise when it's tiny.
        public static Color SmallBall(Vector2 p, Color patch, float radiusPx) => Shade(p, 0f, patch, radiusPx, facing, Vector3.forward);

        private static Color Shade(Vector2 p, float turn, Color patch, float radiusPx, Vector3[] panels, Vector3 axis)
        {
            float rr = p.sqrMagnitude;
            if (rr > 0.998f) { p *= Mathf.Sqrt(0.998f / rr); rr = 0.998f; }
            var n = new Vector3(p.x, p.y, Mathf.Sqrt(1f - rr));

            // Spin the point back round the axis (a fifth of a turn looks the same again, so it loops).
            float angle = -turn * Mathf.PI * 0.4f, cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            Vector3 q = turn == 0f ? n : n * cos + Vector3.Cross(axis, n) * sin + axis * (Vector3.Dot(axis, n) * (1f - cos));

            float best = -9f, second = -9f;
            int panel = 0;
            for (int i = 0; i < panels.Length; i++)
            {
                float k = (panels[i].x * q.x + panels[i].y * q.y + panels[i].z * q.z) / (i < 12 ? PatchAt : PanelAt);
                if (k > best) { second = best; best = k; panel = i; }
                else if (k > second) second = k;
            }
            float seam = (best - second) / 0.29f;                       // distance to the nearest seam, in ball widths
            float ink = Mathf.Clamp01((0.03f - seam) * radiusPx + 0.5f);

            float lit = Mathf.Clamp01(Vector3.Dot(n, Light));
            Color white = Color.Lerp(new Color(0.5f, 0.52f, 0.6f), new Color(1f, 1f, 0.99f), 0.25f + 0.75f * Mathf.Sqrt(lit));
            Color dark = Color.Lerp(patch * 0.55f, Color.Lerp(patch, Color.white, 0.14f), lit);
            Color c = Color.Lerp(panel < 12 ? dark : white, patch * 0.6f, panel < 12 ? 0f : ink * 0.85f);
            c = Color.Lerp(c, Color.white, Mathf.Pow(lit, 26f) * 0.55f);
            c *= 1f - 0.45f * Mathf.Pow(rr, 5f);                        // darker round the rim
            c.a = 1f;
            return c;
        }

        // The middles of every panel, turned so the first patch points along "first".
        private static Vector3[] Panels(Vector3 first)
        {
            float phi = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var all = new List<Vector3>();
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                {
                    all.Add(new Vector3(0f, a, b * phi).normalized);
                    all.Add(new Vector3(a, b * phi, 0f).normalized);
                    all.Add(new Vector3(b * phi, 0f, a).normalized);
                }
            for (int i = 0; i < 12; i++)
                for (int j = i + 1; j < 12; j++)
                    for (int k = j + 1; k < 12; k++)
                        if (Vector3.Dot(all[i], all[j]) > 0.4f && Vector3.Dot(all[j], all[k]) > 0.4f && Vector3.Dot(all[i], all[k]) > 0.4f)
                            all.Add((all[i] + all[j] + all[k]).normalized);

            Vector3 from = all[0], axis = Vector3.Cross(from, first);
            float sin = axis.magnitude, cos = Vector3.Dot(from, first);
            if (sin < 0.0001f) return all.ToArray();
            axis /= sin;
            return all.ConvertAll(v => v * cos + Vector3.Cross(axis, v) * sin + axis * (Vector3.Dot(axis, v) * (1f - cos))).ToArray();
        }
    }
}
