using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // A world to play in instead of a table (Worlds): a painted scene with things living in it. They look at whoever's turn it is and stir when the pile burns.
    public sealed partial class WorldView : MonoBehaviour
    {
        private static readonly Vector2 SceneSize = new Vector2(3000f, 1500f); // covers the widest phone and a square tablet

        public TableWorld World { get; private set; }
        public bool Ready => waiting == 0; // every picture is painted

        private readonly List<Action<float>> moves = new List<Action<float>>(); // called every frame with the time
        private System.Random rng;
        private bool still, building;
        private int waiting;
        private const float StirLength = 1.8f; // seconds
        private float stirredAt = -10f, stir;
        private Vector2 look, lookAt;

        public void LookAt(Vector2 point) => lookAt = point;
        public void Stir() => stirredAt = Time.unscaledTime;

        // Fills the area behind everything else in parent. still: its tile in Customise, with fewer pieces, that only moves while Moving is on.
        public static WorldView Create(Transform parent, int siblingIndex, TableWorld world, bool still = false)
        {
            var root = UIBuild.Stretch("World", parent);
            UIBuild.OwnCanvas(root.gameObject); // it moves every frame
            root.SetSiblingIndex(siblingIndex);
            var view = root.gameObject.AddComponent<WorldView>();
            view.World = world;
            view.still = still;
            view.rng = new System.Random(900 + (int)world);
            view.building = true;
            view.Build();
            view.building = false;
            view.Pose(8f);
            return view;
        }

        public bool Moving;       // a still world stirs while this is on
        private float clock = 8f; // its own time, so it carries on from where it stopped

        private void Pose(float time) { foreach (var move in moves) move(time); }

        private void Update()
        {
            if (!UIMotion.Enabled || still && !Moving) return;
            if (still) { clock += Time.unscaledDeltaTime; Pose(clock); return; }
            stir = Mathf.Clamp01(1f - (Time.unscaledTime - stirredAt) / StirLength);
            look = Vector2.Lerp(look, lookAt, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4f));
            Pose(Time.unscaledTime);
        }

        private void OnDestroy()
        {
            if (scene != null) scene.Leave();
            if (small != null) small.Leave();
        }

        // the painted scene

        private const int Full = 1280, Small = 384; // pixels across

        // Lets go of a painting that's no longer worn or showing.
        public static void Tidy() => Scene.Tidy();

        private sealed class Scene
        {
            private static readonly Dictionary<(TableWorld, int), Scene> all = new Dictionary<(TableWorld, int), Scene>();
            private (TableWorld, int) key;
            private Color32[] pixels;
            private int users, strips;
            private volatile bool gone; // closed before it was finished: stop painting it
            private Sprite sprite;
            private event Action<Sprite> Painted;

            // Worth having: it's up somewhere, or it's the one you play in (so going from the menu to a game doesn't paint it again).
            private bool Wanted => users > 0 || key.Item2 == Full && (Cosmetics.Table != null && Cosmetics.Table.world == key.Item1 || Cosmetics.BossTable != null && Cosmetics.BossTable.world == key.Item1);

            public static void Tidy()
            {
                foreach (var s in new List<Scene>(all.Values))
                {
                    if (s.Wanted) continue;
                    all.Remove(s.key);
                    s.gone = true;
                    DrawnArt.Destroy(s.sprite);
                    s.sprite = null;
                }
            }

            public static bool Has(TableWorld world, int width) => all.ContainsKey((world, width));

            // Paints a world (or shares it, if it's already up somewhere) and hands it over when it's done.
            public static Scene Enter(TableWorld world, int width, Action<Sprite> show)
            {
                if (!all.TryGetValue((world, width), out Scene s))
                {
                    s = all[(world, width)] = new Scene { key = (world, width), pixels = new Color32[width * width / 2], strips = 8 };
                    for (int i = 0; i < 8; i++) s.PaintStrip(i);
                }
                s.users++;
                if (s.sprite != null) show(s.sprite);
                else s.Painted += show;
                return s;
            }

            private void PaintStrip(int strip)
            {
                var (world, w) = key;
                int h = w / 2, from = h * strip / 8, to = h * (strip + 1) / 8;
                Color32[] into = pixels;
                ArtPainter.Queue(() =>
                {
                    for (int y = from; y < to && !gone; y++)
                        for (int x = 0; x < w; x++)
                            into[y * w + x] = ThemeArt.WorldScene(world, new Vector2(((x + 0.5f) / w - 0.5f) * 3f, ((y + 0.5f) / h - 0.5f) * 1.5f));
                    return Array.Empty<Color32>();
                }, _ => { if (--strips == 0 && all.ContainsValue(this)) Finish(); }, true, () => { if (all.ContainsValue(this)) PaintStrip(strip); });
            }

            private void Finish()
            {
                var (world, w) = key;
                var tex = new Texture2D(w, w / 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "world_" + world };
                tex.SetPixels32(pixels);
                tex.Apply(false, false); // keep a copy: Android can wipe graphics memory while the game is paused
                DrawnTextures.Track(tex);
                pixels = null;
                sprite = Sprite.Create(tex, new Rect(0, 0, w, w / 2), new Vector2(0.5f, 0.5f), 100f);
                Painted?.Invoke(sprite);
                Painted = null;
            }

            // The last one out throws the picture away, unless it's wanted again soon.
            public void Leave()
            {
                users--;
                Tidy();
            }
        }

        private Scene scene, small;
        private Image standIn;
        private Image backdrop; // the painting itself

        // pieces

        private float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        private Vector2 Spot() => new Vector2(R(-1250f, 1250f), R(-700f, 700f));
        private static Color Hex(int hex, float alpha = 1f) { Color c = ThemeArt.C(hex); c.a = alpha; return c; }
        private static Color Fade(Color c, float alpha) { c.a = alpha; return c; }

        private void Show(Image image, Sprite sprite)
        {
            waiting--;
            if (this == null || image == null || sprite == null) return;
            image.sprite = sprite;
            image.enabled = true;
            if (still || building || !UIMotion.Enabled) return; // ready straight away: nothing to fade in from
            image.canvasRenderer.SetAlpha(0f);
            image.CrossFadeAlpha(1f, 0.6f, true);
        }

        private void Paint()
        {
            var image = backdrop = UIBuild.Image("Scene", transform, null, Color.white, SceneSize, Vector2.zero);
            image.enabled = false;
            waiting++;
            scene = Scene.Enter(World, still ? Small : Full, s =>
            {
                Show(image, s);
                if (image != null && standIn != null) Destroy(standIn.gameObject, 0.7f);
            });
            if (still || image.enabled || !Scene.Has(World, Small)) return;
            // The small one from its tile in Customise stands in until the big one is painted.
            var soft = standIn = UIBuild.Image("SoftScene", transform, null, Color.white, SceneSize, Vector2.zero);
            soft.enabled = false;
            soft.transform.SetSiblingIndex(image.transform.GetSiblingIndex());
            small = Scene.Enter(World, Small, s =>
            {
                if (soft == null) return;
                soft.sprite = s;
                soft.enabled = true;
            });
        }

        // A drawn picture: painted in the background, then faded in.
        private Image Pic(string name, int size, Func<Vector2, float, Color> paint, float width, Vector2 at, Color? tint = null, Transform parent = null)
        {
            var image = UIBuild.Image(name, parent != null ? parent : transform, null, tint ?? Color.white, Vector2.one * width, at);
            image.enabled = false;
            waiting++;
            AvatarArt.PaintSoon(() => Art(name, size, paint), s => Show(image, s));
            return image;
        }

        private static readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();

        private static Sprite Art(string name, int size, Func<Vector2, float, Color> paint)
        {
            if (art.TryGetValue(name, out Sprite s) && s != null) return s;
            s = AvatarArt.Make("world_" + name, (u, v) => paint(new Vector2(u, v), 2f / size), size);
            if (s != null) art[name] = s;
            return s;
        }

        // Another picture for the same thing (a wing beat, an open mouth), or null until it's painted.
        private static Sprite[] Frames(string name, int size, int count, Func<int, Vector2, float, Color> paint)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                int at = i;
                AvatarArt.PaintSoon(() => Art(name + at, size, (p, px) => paint(at, p, px)), s => frames[at] = s);
            }
            return frames;
        }

        private Image Soft(Sprite sprite, Color color, Vector2 size, Vector2 at, Transform parent = null) => UIBuild.Image("Soft", parent != null ? parent : transform, sprite, color, size, at);
        private Image Glow(Color color, float size, Vector2 at, Transform parent = null) => Soft(FxSprites.Dot, color, Vector2.one * size, at, parent);

        private RectTransform Holder(Vector2 at, Vector2 scale)
        {
            var rt = UIBuild.Rect("Holder", transform, Vector2.zero, at);
            rt.localScale = new Vector3(scale.x, scale.y, 1f);
            return rt;
        }

        // Little things drifting the same way for ever: bubbles, embers, petals, dust. v is their speed; they come back in on the other side.
        private void Motes(int count, Sprite sprite, Func<Color> color, float small, float big, Vector2 v, float sway, float twinkle, bool tumble = false, Func<Vector2, float, Color> paint = null, string name = null)
        {
            if (still) count /= 3;
            const float w = 1300f, h = 760f;
            for (int i = 0; i < count; i++)
            {
                Vector2 home = Spot();
                float size = R(small, big), phase = R(0f, 6.3f), pace = R(0.6f, 1.4f), spin = R(-70f, 70f);
                Color c = color();
                var image = paint != null ? Pic(name, 96, paint, size, home, c) : Soft(sprite, c, Vector2.one * size, home);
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
