using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // A living scene to play in instead of a table. Things in it watch whoever's turn it is.
    public sealed partial class WorldView : MonoBehaviour
    {
        public TableWorld World { get; private set; }
        public bool Ready => waiting == 0; // the sharp picture is up

        private readonly List<Action<float>> moves = new List<Action<float>>(); // called every frame with the time
        private System.Random rng;
        private bool still;
        private int waiting;
        private const float StirLength = 1.8f; // seconds
        private float stirredAt = -10f, stir;
        private Vector2 look, lookAt;

        public void LookAt(Vector2 point) => lookAt = point;
        public void Stir() => stirredAt = Time.unscaledTime;

        // Fills the area behind parent. still: a Customise tile, which only moves while Moving is on.
        public static WorldView Create(Transform parent, int siblingIndex, TableWorld world, bool still = false)
        {
            var root = UIBuild.Stretch("World", parent);
            UIBuild.OwnCanvas(root.gameObject); // it moves every frame
            root.SetSiblingIndex(siblingIndex);
            var view = root.gameObject.AddComponent<WorldView>();
            view.World = world;
            view.still = still;
            view.rng = new System.Random(900 + (int)world);
            view.stage = UIBuild.Rect("Stage", root, Vector2.zero, Vector2.zero);
            view.Fit();
            view.Build();
            view.Pose(8f);
            return view;
        }

        public bool Moving;       // a still world stirs while this is on
        private float clock = 8f; // its own time, so it carries on from where it stopped

        private void Pose(float time)
        {
            PosePictures(time);
            foreach (var move in moves) move(time);
        }

        private void Update()
        {
            if (!UIMotion.Enabled || still && !Moving) return;
            if (still) { clock += Time.unscaledDeltaTime; Pose(clock); return; }
            stir = Mathf.Clamp01(1f - (Time.unscaledTime - stirredAt) / StirLength);
            look = Vector2.Lerp(look, lookAt, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4f));
            Pose(Time.unscaledTime);
        }

        private void OnDestroy() => HandBack();

        // pieces

        private float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        private Vector2 Spot() => new Vector2(R(-1250f, 1250f), R(-700f, 700f));
        private static Color Hex(int hex, float alpha = 1f) { Color c = ThemeArt.C(hex); c.a = alpha; return c; }
        private static Color Fade(Color c, float alpha) { c.a = alpha; return c; }

        private Image Soft(Sprite sprite, Color color, Vector2 size, Vector2 at, Transform parent = null) => UIBuild.Image("Soft", parent != null ? parent : stage, sprite, color, size, at);
        private Image Glow(Color color, float size, Vector2 at, Transform parent = null) => Soft(FxSprites.Dot, color, Vector2.one * size, at, parent);

        private RectTransform Holder(Vector2 at, Vector2 scale)
        {
            var rt = UIBuild.Rect("Holder", stage, Vector2.zero, at);
            rt.localScale = new Vector3(scale.x, scale.y, 1f);
            return rt;
        }

        // Bubbles, embers, petals or dust drifting for ever. v is their speed; they wrap round the edges.
        private void Motes(int count, Sprite sprite, Func<Color> color, float small, float big, Vector2 v, float sway, float twinkle, bool tumble = false)
        {
            if (still) count /= 3;
            const float w = 1300f, h = 760f;
            for (int i = 0; i < count; i++)
            {
                Vector2 home = Spot();
                float size = R(small, big), phase = R(0f, 6.3f), pace = R(0.6f, 1.4f), spin = R(-70f, 70f);
                Color c = color();
                var image = Soft(sprite, c, Vector2.one * size, home);
                var rt = image.rectTransform;
                moves.Add(t =>
                {
                    float x = home.x + v.x * pace * t + Mathf.Sin(t * pace * 0.9f + phase) * sway, y = home.y + v.y * pace * t + Mathf.Cos(t * pace * 0.7f + phase) * sway * 0.4f;
                    rt.anchoredPosition = new Vector2(Mathf.Repeat(x + w, w * 2f) - w, Mathf.Repeat(y + h, h * 2f) - h);
                    if (tumble) rt.localEulerAngles = new Vector3(0f, 0f, spin * t + phase * 57f);
                    if (twinkle > 0f) image.color = Fade(c, c.a * (1f - twinkle * (0.5f + 0.5f * Mathf.Sin(t * 2.2f * pace + phase))) * (1f + stir * 0.6f));
                });
            }
        }

        // Slow banks of mist.
        private void Mist(int count, Color color, float y, float spread, float size)
        {
            if (still) count /= 2;
            for (int i = 0; i < count; i++)
            {
                var home = new Vector2(R(-1200f, 1200f), y + R(-spread, spread));
                float phase = R(0f, 6.3f), pace = R(0.05f, 0.12f);
                var rt = Soft(FxSprites.Puff, color, new Vector2(size * R(1.4f, 2.2f), size * R(0.5f, 0.8f)), home).rectTransform;
                moves.Add(t => rt.anchoredPosition = home + new Vector2(Mathf.Sin(t * pace + phase) * 190f, Mathf.Cos(t * pace * 1.3f + phase) * 26f));
            }
        }

        // Points of light that come and go where they are.
        private void Twinkles(int count, Color color, float small, float big, Func<Vector2> where)
        {
            if (still) count /= 2;
            for (int i = 0; i < count; i++)
            {
                float phase = R(0f, 6.3f), pace = R(0.7f, 2f);
                var image = Soft(FxSprites.Sparkle, color, Vector2.one * R(small, big), where());
                moves.Add(t => image.color = Fade(color, color.a * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * pace + phase), 3f)));
            }
        }

        // How far open a pair of eyes is: mostly 1, with a quick blink now and then.
        private static float Lids(float t, float phase)
        {
            float k = Mathf.Repeat(t * 0.19f + phase, 1f);
            return k > 0.045f ? 1f : Mathf.Max(0.05f, Mathf.Abs(k / 0.0225f - 1f));
        }
    }
}

namespace Palace
{
    // Shows off a world in its big preview: now and then it looks round and stirs, as it does in a game.
    public sealed class WorldTour : MonoBehaviour
    {
        public WorldView World;
        private float next = 1.6f, clock;
        private int step;

        private void Update()
        {
            clock += Time.unscaledDeltaTime;
            if (World == null || clock < next) return;
            next = clock + 1.5f;
            if (++step % 3 == 0) World.Stir();
            else World.LookAt(new Vector2(Mathf.Sin(step * 2.1f) * 700f, Mathf.Cos(step * 1.3f) * 300f));
        }
    }
}
