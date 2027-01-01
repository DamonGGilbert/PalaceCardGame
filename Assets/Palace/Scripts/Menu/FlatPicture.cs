using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // How a table looks from a chair. Spots on it run from -1 to 1 across and from 0 (your edge) to 1 (the far edge).
    public readonly struct ChairView
    {
        private readonly float eye, pull, near, zoom;

        // eye: how high the horizon is. nearY, farY: where the two long edges sit on the screen. farHalf: half the far edge's width.
        public ChairView(float eye, float nearY, float farY, float farHalf)
        {
            this.eye = eye;
            float close = eye - nearY, distant = eye - farY;
            near = distant / (close - distant); // the table is twice as wide as it's deep, which settles the rest
            pull = close * near;
            zoom = farHalf * (near + 1f);
        }

        public Vector2 See(Vector2 spot)
        {
            float away = near + spot.y;
            return new Vector2(spot.x * zoom / away, eye - pull / away);
        }
    }

    // A picture lying flat on the table, drawn as it looks from your chair.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FlatPicture : MaskableGraphic
    {
        private const int Across = 28, Down = 20;

        private Texture picture;
        private ChairView view;
        private Vector2 middle, size;
        private float turn;
        private Vector2 lamp = new Vector2(0f, 0.5f);
        private float gloom;

        public override Texture mainTexture => picture != null ? picture : s_WhiteTexture;

        public static FlatPicture Create(Transform parent, ChairView view, Vector2 middle, Vector2 size, float turn = 0f)
        {
            var flat = UIBuild.Rect("Flat", parent, Vector2.zero, Vector2.zero).gameObject.AddComponent<FlatPicture>();
            flat.raycastTarget = false;
            flat.view = view;
            flat.middle = middle;
            flat.size = size;
            flat.turn = turn * Mathf.Deg2Rad;
            return flat;
        }

        public void Show(Sprite sprite)
        {
            picture = sprite != null ? sprite.texture : null;
            enabled = picture != null;
            SetAllDirty();
        }

        // Dimmer away from the lamp. gloom: 0 evenly lit, 1 black at the edges.
        public void Light(Vector2 at, float gloom)
        {
            lamp = at;
            this.gloom = gloom;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
            bool small = size.x < 0.6f;
            int across = small ? 4 : Across, down = small ? 4 : Down;
            for (int j = 0; j <= down; j++)
                for (int i = 0; i <= across; i++)
                {
                    float u = i / (float)across, v = j / (float)down;
                    float x = (u - 0.5f) * size.x, y = (v - 0.5f) * size.y;
                    Vector2 spot = middle + new Vector2(x * cos - y * sin, x * sin + y * cos);
                    float dx = spot.x - lamp.x, dy = (spot.y - lamp.y) * 1.25f;
                    float lit = Mathf.Lerp(1f, Mathf.Exp(-(dx * dx + dy * dy) * 1.6f), gloom);
                    vh.AddVert(view.See(spot), new Color(color.r * lit, color.g * lit, color.b * lit, color.a), new Vector2(u, v));
                }
            for (int j = 0; j < down; j++)
                for (int i = 0; i < across; i++)
                {
                    int a = j * (across + 1) + i, b = a + across + 1;
                    vh.AddTriangle(a, b, b + 1);
                    vh.AddTriangle(a, b + 1, a + 1);
                }
        }
    }
}
