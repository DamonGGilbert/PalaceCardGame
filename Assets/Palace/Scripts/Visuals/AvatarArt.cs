using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using static Palace.EmojiArt;

namespace Palace
{
    // Profile pictures: simple round logos painted in code (no downloaded art).
    public static class AvatarArt
    {
        public static readonly (string name, int level, Color background)[] Pictures =
        {
            ("Spade", 1, new Color(0.16f, 0.20f, 0.38f)),
            ("Heart", 1, new Color(0.62f, 0.12f, 0.16f)),
            ("Diamond", 1, new Color(0.80f, 0.42f, 0.10f)),
            ("Club", 1, new Color(0.14f, 0.42f, 0.24f)),
            ("Star", 1, new Color(0.38f, 0.20f, 0.52f)),
            ("Smile", 1, new Color(0.10f, 0.45f, 0.55f)),
            ("Flame", 2, new Color(0.30f, 0.10f, 0.08f)),
            ("Lightning", 3, new Color(0.18f, 0.18f, 0.24f)),
            ("Moon", 4, new Color(0.10f, 0.14f, 0.32f)),
            ("Sun", 5, new Color(0.30f, 0.62f, 0.86f)),
            ("Cat", 6, new Color(0.55f, 0.36f, 0.62f)),
            ("Ghost", 7, new Color(0.22f, 0.22f, 0.34f)),
            ("Clover", 8, new Color(0.20f, 0.52f, 0.26f)),
            ("Cards", 10, new Color(0.12f, 0.34f, 0.22f)),
            ("Crown", 12, new Color(0.45f, 0.10f, 0.20f)),
            ("Rainbow", 15, new Color(0.32f, 0.62f, 0.90f)),
            // Level rewards: cute animals, sweets, hobbies and some cool ones for the higher levels.
            ("Paw", 9, new Color(0.55f, 0.36f, 0.24f)),
            ("Bunny", 11, new Color(0.93f, 0.55f, 0.70f)),
            ("Panda", 13, new Color(0.30f, 0.62f, 0.38f)),
            ("Teddy", 14, new Color(0.45f, 0.70f, 0.86f)),
            ("Flower", 16, new Color(0.40f, 0.70f, 0.92f)),
            ("Butterfly", 17, new Color(0.52f, 0.36f, 0.78f)),
            ("Cupcake", 18, new Color(0.40f, 0.78f, 0.68f)),
            ("Strawberry", 19, new Color(0.98f, 0.82f, 0.86f)),
            ("Music", 20, new Color(0.16f, 0.20f, 0.42f)),
            ("Football", 22, new Color(0.22f, 0.55f, 0.28f)),
            ("Gamepad", 24, new Color(0.22f, 0.24f, 0.30f)),
            ("Rocket", 26, new Color(0.12f, 0.22f, 0.50f)),
            ("Planet", 28, new Color(0.20f, 0.10f, 0.34f)),
            ("Gem", 30, new Color(0.10f, 0.50f, 0.55f)),
            ("Heart Eyes", 32, new Color(0.95f, 0.50f, 0.65f)),
            ("Cool Shades", 35, new Color(0.95f, 0.55f, 0.20f)),
            ("Trophy", 40, new Color(0.60f, 0.12f, 0.18f)),
            // More level rewards, filling the gaps up to level 50.
            ("Snowflake", 21, new Color(0.20f, 0.42f, 0.70f)),
            ("Leaf", 23, new Color(0.88f, 0.72f, 0.40f)),
            ("Fish", 25, new Color(0.18f, 0.50f, 0.72f)),
            ("Ice Cream", 27, new Color(0.55f, 0.85f, 0.88f)),
            ("Mushroom", 29, new Color(0.40f, 0.62f, 0.36f)),
            ("Dice", 31, new Color(0.14f, 0.46f, 0.30f)),
            ("Anchor", 33, new Color(0.12f, 0.24f, 0.46f)),
            ("Owl", 34, new Color(0.16f, 0.18f, 0.36f)),
            ("Pizza", 36, new Color(0.62f, 0.20f, 0.16f)),
            ("Bee", 38, new Color(0.50f, 0.78f, 0.95f)),
            ("Duck", 45, new Color(0.35f, 0.68f, 0.90f)),
            ("Wizard Hat", 50, new Color(0.12f, 0.10f, 0.26f)),
            // The cowboy pictures, to go with the Wild West set (the hat is free for everyone).
            ("Cowboy Hat", 1, new Color(0.78f, 0.40f, 0.18f)),
            ("Horseshoe", 7, new Color(0.42f, 0.16f, 0.10f)),
            ("Cactus", 15, new Color(0.93f, 0.62f, 0.30f)),
            ("Sheriff Star", 26, new Color(0.20f, 0.26f, 0.40f)),
            // The music pictures, to go with the Encore set (the headphones are free for everyone).
            ("Headphones", 1, new Color(0.44f, 0.18f, 0.62f)),
            ("Vinyl Record", 9, new Color(0.88f, 0.34f, 0.52f)),
            ("Guitar", 18, new Color(0.12f, 0.42f, 0.50f)),
            ("Treble Clef", 30, new Color(0.14f, 0.09f, 0.32f)),
            // Between the big level rewards (LevelRewards).
            ("Comet", 55, new Color(0.05f, 0.08f, 0.28f)),
            ("Winged Star", 65, new Color(0.13f, 0.08f, 0.38f)),
            ("Winged Ace", 85, new Color(0.08f, 0.16f, 0.36f)),
            ("Crown of Stars", 100, new Color(0.30f, 0.08f, 0.44f))
        };

        public static int Count => Pictures.Length;

        // A picture that exists: one unlocked by level, or a character's (Secrets), numbered from Secrets.FirstPicture.
        public static bool Exists(int index) => index >= 0 && index < Count || IsSecret(index);
        public static bool IsSecret(int index) => index >= Secrets.FirstPicture && index < Secrets.FirstPicture + Secrets.Count;
        public static bool Unlocked(int index) => IsSecret(index) ? Secrets.Found(index - Secrets.FirstPicture) : Exists(index) && Progress.Level >= Pictures[index].level;
        public static string NameOf(int index) => IsSecret(index) ? Secrets.NameOf(index - Secrets.FirstPicture) : Pictures[index].name;

        private const int N = 128;
        private static readonly Sprite[] cache = new Sprite[Pictures.Length];

        public static Sprite Get(int index)
        {
            if (index >= Secrets.FirstPicture) return CharacterArt.Get(index - Secrets.FirstPicture);
            if (index < 0 || index >= Count) return null;
            if (cache[index] != null) return cache[index];
            return cache[index] = Make("avatar_" + index, (u, v) => Paint(index, u, v));
        }

        private static List<(string name, System.Func<float, float, Color> paint, int size)> wanted; // set while PaintAhead asks what's needed
        private static readonly Dictionary<string, Color[]> painted = new Dictionary<string, Color[]>();     // painted ahead, waiting to be made into pictures
        private static Task painting;

        // Paints every picture that `ask` asks for on the spare processor cores. Ask again once it's finished to get them straight away.
        public static Task PaintAhead(System.Action ask)
        {
            painted.Clear();
            var jobs = wanted = new List<(string name, System.Func<float, float, Color> paint, int size)>();
            try { ask(); }
            finally { wanted = null; }
            if (jobs.Count == 0) return Task.CompletedTask;
            var strips = new List<(int job, int from)>(); // 16 rows at a time, so a big picture is shared out too
            var pixels = new Color[jobs.Count][];
            for (int j = 0; j < jobs.Count; j++)
            {
                pixels[j] = new Color[jobs[j].size * jobs[j].size];
                painted[jobs[j].name] = pixels[j];
                for (int y = 0; y < jobs[j].size; y += 16) strips.Add((j, y));
            }
            // Leave a core for the game, so the loading screen keeps moving.
            var cores = new ParallelOptions { MaxDegreeOfParallelism = Mathf.Clamp(SystemInfo.processorCount - 1, 1, 8) };
            return painting = Task.Run(() => Parallel.ForEach(strips, cores, s =>
                PaintRows(jobs[s.job].paint, jobs[s.job].size, pixels[s.job], s.from, Mathf.Min(s.from + 16, jobs[s.job].size))));
        }

        private static readonly Dictionary<string, List<System.Action>> soon = new Dictionary<string, List<System.Action>>(); // being painted, and who else wants it

        // Paints one picture in the background, then hands it over (straight away if it's already drawn).
        public static void PaintSoon(System.Func<Sprite> ask, System.Action<Sprite> done)
        {
            var jobs = wanted = new List<(string name, System.Func<float, float, Color> paint, int size)>();
            Sprite ready;
            try { ready = ask(); }
            finally { wanted = null; }
            if (jobs.Count == 0) { done(ready); return; }
            var (name, paint, size) = jobs[0];
            if (soon.TryGetValue(name, out var others)) { others.Add(() => done(ask())); ArtPainter.Hurry(name); return; }
            soon[name] = new List<System.Action> { () => done(ask()) };
            PaintSoon(name, paint, size, true);
        }

        private static bool onlyPainted; // Make only hands over what has been painted already
        private static readonly HashSet<string> browsed = new HashSet<string>(); // painted for the shop: they can go when its tab closes
        public static bool Browsed(string name) => browsed.Remove(name);

        // Paints everything `ask` asks for in the background, for the shop, and says when it is all there. hurry: someone is waiting for it.
        public static void PaintAll(System.Action ask, System.Action done, bool hurry)
        {
            var jobs = wanted = new List<(string name, System.Func<float, float, Color> paint, int size)>();
            try { ask(); }
            finally { wanted = null; }
            int left = jobs.Count;
            if (left == 0) { done?.Invoke(); return; }
            void Made()
            {
                onlyPainted = true;
                try { ask(); }
                finally { onlyPainted = false; }
                if (--left == 0) done?.Invoke();
            }
            foreach (var (name, paint, size) in jobs)
            {
                browsed.Add(name);
                if (soon.TryGetValue(name, out var others))
                {
                    others.Add(Made);
                    if (hurry) ArtPainter.Hurry(name);
                    continue;
                }
                soon[name] = new List<System.Action> { Made };
                PaintSoon(name, paint, size, hurry);
            }
        }

        private static void PaintSoon(string name, System.Func<float, float, Color> paint, int size, bool hurry)
        {
            var pixels = new Color[size * size];
            int strips = size >= 320 ? 4 : 1, left = strips; // a big picture is shared out between the painters
            bool whole = true;
            for (int i = 0; i < strips; i++) Strip(size * i / strips, size * (i + 1) / strips);

            void Strip(int from, int to) => ArtPainter.Queue(() => { PaintRows(paint, size, pixels, from, to); return System.Array.Empty<Color32>(); }, ok =>
            {
                whole &= ok != null;
                if (--left > 0) return;
                if (whole) painted[name] = pixels;
                var waiting = soon[name];
                soon.Remove(name);
                foreach (var show in waiting) show();
            }, hurry, () => Strip(from, to), name); // someone may still want it after its screen has closed
        }

        // Finished with what PaintAhead painted (or it went wrong: anything missing is painted when it's needed).
        public static void PaintedAheadDone() => painted.Clear();

        private static void PaintRows(System.Func<float, float, Color> paint, int size, Color[] pixels, int from, int to)
        {
            for (int y = from; y < to; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = paint((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
        }

        // A round picture painted pixel by pixel; u and v run from -1 to 1. Also used for the computer characters (CharacterArt).
        public static Sprite Make(string name, System.Func<float, float, Color> paint, int size = N)
        {
            if (wanted != null)
            {
                if (!wanted.Exists(w => w.name == name)) wanted.Add((name, paint, size));
                return null;
            }
            if (onlyPainted && !painted.ContainsKey(name)) return null;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = name };
            if ((painting == null || painting.IsCompleted) && painted.TryGetValue(name, out Color[] pixels)) painted.Remove(name);
            else
            {
                var px = pixels = new Color[size * size];
                ArtPainter.Rows(size, y => PaintRows(paint, size, px, y, y + 1));
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false); // keep a copy in memory: Android can wipe graphics memory when the game is paused (an ad, switching apps) and restores from it
            DrawnTextures.Track(tex); // restored if the phone wipes graphics memory
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static readonly Color White = new Color(0.98f, 0.96f, 0.90f);
        private static readonly Color Gold = new Color(0.98f, 0.78f, 0.25f);
        private static readonly Vector2[] DiamondShape = { new Vector2(0f, 0.62f), new Vector2(0.42f, 0f), new Vector2(0f, -0.62f), new Vector2(-0.42f, 0f) };
        private static readonly Vector2[] Bolt =
        {
            new Vector2(0.12f, 0.66f), new Vector2(-0.34f, -0.04f), new Vector2(-0.02f, -0.04f),
            new Vector2(-0.14f, -0.66f), new Vector2(0.34f, 0.08f), new Vector2(0.02f, 0.08f)
        };

        private static Color Paint(int index, float u, float v)
        {
            var p = new Vector2(u, v);
            Color c = Color.clear;
            Color bg = Pictures[index].background;

            // Round badge: a light rim and a softly lit background.
            Layer(ref c, new Color(0.96f, 0.86f, 0.60f), Circle(p, Vector2.zero, 0.98f));
            Layer(ref c, Color.Lerp(bg * 0.8f, bg * 1.25f, Mathf.Clamp01(v * 0.5f + 0.5f)), Circle(p, Vector2.zero, 0.9f));

            switch (index)
            {
                case 0: // spade: an upside-down heart and a little stem
                    Layer(ref c, White, Mathf.Min(Heart(new Vector2(p.x, -(p.y - 0.62f)) / 0.95f) * 0.95f,
                        Polygon(p, new[] { new Vector2(0f, -0.05f), new Vector2(0.2f, -0.6f), new Vector2(-0.2f, -0.6f) })));
                    break;
                case 1: Layer(ref c, White, Heart((p + new Vector2(0f, 0.55f)) / 1.0f)); break;
                case 2: Layer(ref c, White, Polygon(p, DiamondShape) - 0.02f); break;
                case 3: // club: three balls and a stem
                {
                    float d = Mathf.Min(Circle(p, new Vector2(0f, 0.3f), 0.25f), Mathf.Min(Circle(p, new Vector2(-0.26f, -0.06f), 0.25f), Circle(p, new Vector2(0.26f, -0.06f), 0.25f)));
                    d = Mathf.Min(d, Polygon(p, new[] { new Vector2(0f, 0.05f), new Vector2(0.18f, -0.6f), new Vector2(-0.18f, -0.6f) }));
                    Layer(ref c, White, d);
                    break;
                }
                case 4: Layer(ref c, Gold, Polygon(p / 0.78f, Star) * 0.78f); break;
                case 5: // smile
                    Layer(ref c, Gold, Circle(p, Vector2.zero, 0.62f));
                    Layer(ref c, new Color(0.36f, 0.2f, 0.06f), Circle(p, new Vector2(-0.22f, 0.16f), 0.08f));
                    Layer(ref c, new Color(0.36f, 0.2f, 0.06f), Circle(p, new Vector2(0.22f, 0.16f), 0.08f));
                    Layer(ref c, new Color(0.36f, 0.2f, 0.06f), Arc(p, new Vector2(0f, 0.02f), 0.34f, 205f, 335f) - 0.05f);
                    break;
                case 6: // flame
                {
                    Vector2 q = p / 0.72f;
                    Layer(ref c, new Color(1f, 0.5f, 0.12f), (Polygon(q, Flame) - 0.04f) * 0.72f);
                    Vector2 r = new Vector2(q.x / 0.55f, (q.y + 0.42f) / 0.55f - 0.25f);
                    Layer(ref c, new Color(1f, 0.88f, 0.35f), (Polygon(r, Flame) - 0.04f) * 0.72f * 0.55f);
                    break;
                }
                case 7: Layer(ref c, Gold, Polygon(p, Bolt) - 0.02f); break;
                case 8: // crescent moon and a star
                    Layer(ref c, new Color(1f, 0.92f, 0.62f), Mathf.Max(Circle(p, new Vector2(-0.06f, 0f), 0.55f), -Circle(p, new Vector2(0.18f, 0.12f), 0.48f)));
                    Layer(ref c, White, Polygon((p - new Vector2(0.38f, -0.32f)) / 0.18f, Star) * 0.18f);
                    break;
                case 9: // sun
                {
                    float rays = float.MaxValue;
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        rays = Mathf.Min(rays, Segment(p, dir * 0.48f, dir * 0.72f) - 0.06f);
                    }
                    Layer(ref c, Gold, rays);
                    Layer(ref c, new Color(1f, 0.86f, 0.3f), Circle(p, Vector2.zero, 0.36f));
                    break;
                }
                case 10: // cat
                {
                    float head = Circle(p, new Vector2(0f, -0.08f), 0.5f);
                    float ears = Mathf.Min(Polygon(p, new[] { new Vector2(-0.46f, 0.12f), new Vector2(-0.42f, 0.62f), new Vector2(-0.08f, 0.36f) }),
                        Polygon(p, new[] { new Vector2(0.46f, 0.12f), new Vector2(0.08f, 0.36f), new Vector2(0.42f, 0.62f) }));
                    Layer(ref c, White, Mathf.Min(head, ears));
                    Color ink = new Color(0.3f, 0.2f, 0.3f);
                    Layer(ref c, ink, Circle(p, new Vector2(-0.18f, -0.02f), 0.07f));
                    Layer(ref c, ink, Circle(p, new Vector2(0.18f, -0.02f), 0.07f));
                    Layer(ref c, new Color(0.95f, 0.5f, 0.6f), Polygon(p, new[] { new Vector2(-0.07f, -0.16f), new Vector2(0.07f, -0.16f), new Vector2(0f, -0.24f) }));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Layer(ref c, ink, Segment(p, new Vector2(s * 0.14f, -0.24f), new Vector2(s * 0.42f, -0.18f)) - 0.012f);
                        Layer(ref c, ink, Segment(p, new Vector2(s * 0.14f, -0.28f), new Vector2(s * 0.42f, -0.32f)) - 0.012f);
                    }
                    break;
                }
                case 11: // friendly ghost
                {
                    float body = Mathf.Min(Circle(p, new Vector2(0f, 0.12f), 0.42f), Box(p - new Vector2(0f, -0.2f), new Vector2(0.42f, 0.32f), 0f));
                    for (int i = 0; i < 3; i++) body = Mathf.Max(body, -Circle(p, new Vector2(-0.28f + i * 0.28f, -0.56f), 0.11f));
                    Layer(ref c, White, body);
                    Layer(ref c, new Color(0.2f, 0.2f, 0.3f), Circle(p, new Vector2(-0.15f, 0.14f), 0.07f));
                    Layer(ref c, new Color(0.2f, 0.2f, 0.3f), Circle(p, new Vector2(0.15f, 0.14f), 0.07f));
                    Layer(ref c, new Color(0.95f, 0.55f, 0.6f, 0.8f), Circle(p, new Vector2(0f, -0.04f), 0.06f));
                    break;
                }
                case 12: // four-leaf clover
                {
                    float d = float.MaxValue;
                    for (int i = 0; i < 4; i++)
                    {
                        float a = Mathf.PI / 4f + i * Mathf.PI / 2f;
                        d = Mathf.Min(d, Circle(p, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.24f + new Vector2(0f, 0.08f), 0.22f));
                    }
                    d = Mathf.Min(d, Segment(p, new Vector2(0f, 0.08f), new Vector2(0.16f, -0.6f)) - 0.05f);
                    Layer(ref c, new Color(0.62f, 0.92f, 0.55f), d);
                    break;
                }
                case 13: // a card with a spade
                {
                    Vector2 q = Rotate(p, -8f);
                    Layer(ref c, new Color(0.3f, 0.24f, 0.18f), Box(q, new Vector2(0.4f, 0.58f), 0.08f));
                    Layer(ref c, White, Box(q, new Vector2(0.37f, 0.55f), 0.07f));
                    Layer(ref c, new Color(0.12f, 0.12f, 0.16f), Mathf.Min(Heart(new Vector2(q.x, -(q.y - 0.3f)) / 0.5f) * 0.5f,
                        Polygon(q, new[] { new Vector2(0f, 0.02f), new Vector2(0.1f, -0.3f), new Vector2(-0.1f, -0.3f) })));
                    break;
                }
                case 14: // crown
                {
                    Vector2 q = p / 0.72f;
                    Layer(ref c, Gold, Polygon(q, Crown) * 0.72f);
                    Layer(ref c, new Color(0.9f, 0.2f, 0.25f), Circle(q, new Vector2(0f, 0.66f), 0.1f) * 0.72f);
                    break;
                }
                case 15: // rainbow
                {
                    Color[] bands = { new Color(0.92f, 0.25f, 0.25f), new Color(1f, 0.6f, 0.15f), new Color(1f, 0.88f, 0.3f), new Color(0.35f, 0.8f, 0.4f), new Color(0.3f, 0.55f, 0.95f) };
                    for (int i = 0; i < bands.Length; i++)
                        Layer(ref c, bands[i], Mathf.Max(Mathf.Abs(Circle(p, new Vector2(0f, -0.3f), 0.68f - i * 0.1f)) - 0.05f, -(p.y + 0.3f)));
                    Layer(ref c, White, Mathf.Min(Circle(p, new Vector2(-0.48f, -0.32f), 0.14f), Circle(p, new Vector2(-0.32f, -0.34f), 0.12f)));
                    Layer(ref c, White, Mathf.Min(Circle(p, new Vector2(0.48f, -0.32f), 0.14f), Circle(p, new Vector2(0.32f, -0.34f), 0.12f)));
                    break;
                }
                case 16: // paw print
                {
                    float d = Ellipse(p, new Vector2(0f, -0.2f), 0.3f, 0.24f);
                    d = Mathf.Min(d, Circle(p, new Vector2(-0.37f, 0.12f), 0.12f));
                    d = Mathf.Min(d, Circle(p, new Vector2(-0.13f, 0.33f), 0.13f));
                    d = Mathf.Min(d, Circle(p, new Vector2(0.13f, 0.33f), 0.13f));
                    d = Mathf.Min(d, Circle(p, new Vector2(0.37f, 0.12f), 0.12f));
                    Layer(ref c, White, d);
                    break;
                }
                case 17: // bunny
                {
                    var pink = new Color(0.98f, 0.62f, 0.74f);
                    Layer(ref c, White, Mathf.Min(Mathf.Min(Ellipse(p, new Vector2(-0.19f, 0.42f), 0.11f, 0.32f), Ellipse(p, new Vector2(0.19f, 0.42f), 0.11f, 0.32f)),
                        Circle(p, new Vector2(0f, -0.14f), 0.4f)));
                    Layer(ref c, pink, Ellipse(p, new Vector2(-0.19f, 0.44f), 0.05f, 0.22f));
                    Layer(ref c, pink, Ellipse(p, new Vector2(0.19f, 0.44f), 0.05f, 0.22f));
                    Layer(ref c, Dark, Circle(p, new Vector2(-0.14f, -0.06f), 0.055f));
                    Layer(ref c, Dark, Circle(p, new Vector2(0.14f, -0.06f), 0.055f));
                    Layer(ref c, pink, Ellipse(p, new Vector2(0f, -0.18f), 0.06f, 0.045f));
                    Layer(ref c, new Color(1f, 0.6f, 0.7f, 0.45f), Circle(p, new Vector2(-0.24f, -0.22f), 0.07f));
                    Layer(ref c, new Color(1f, 0.6f, 0.7f, 0.45f), Circle(p, new Vector2(0.24f, -0.22f), 0.07f));
                    break;
                }
                case 18: // panda
                {
                    Layer(ref c, Dark, Circle(p, new Vector2(-0.32f, 0.3f), 0.15f));
                    Layer(ref c, Dark, Circle(p, new Vector2(0.32f, 0.3f), 0.15f));
                    Layer(ref c, White, Circle(p, new Vector2(0f, -0.06f), 0.46f));
                    Layer(ref c, Dark, Ellipse(Rotate(p - new Vector2(-0.17f, -0.02f), 25f), Vector2.zero, 0.11f, 0.15f));
                    Layer(ref c, Dark, Ellipse(Rotate(p - new Vector2(0.17f, -0.02f), -25f), Vector2.zero, 0.11f, 0.15f));
                    Layer(ref c, White, Circle(p, new Vector2(-0.16f, 0.0f), 0.04f));
                    Layer(ref c, White, Circle(p, new Vector2(0.16f, 0.0f), 0.04f));
                    Layer(ref c, Dark, Ellipse(p, new Vector2(0f, -0.2f), 0.07f, 0.05f));
                    Layer(ref c, Dark, Arc(p, new Vector2(0f, -0.22f), 0.09f, 210f, 330f) - 0.015f);
                    break;
                }
                case 19: // teddy bear
                {
                    var brown = new Color(0.58f, 0.36f, 0.19f);
                    var tan = new Color(0.90f, 0.74f, 0.54f);
                    Layer(ref c, brown, Circle(p, new Vector2(-0.32f, 0.3f), 0.15f));
                    Layer(ref c, brown, Circle(p, new Vector2(0.32f, 0.3f), 0.15f));
                    Layer(ref c, tan, Circle(p, new Vector2(-0.32f, 0.3f), 0.08f));
                    Layer(ref c, tan, Circle(p, new Vector2(0.32f, 0.3f), 0.08f));
                    Layer(ref c, brown, Circle(p, new Vector2(0f, -0.06f), 0.46f));
                    Layer(ref c, tan, Ellipse(p, new Vector2(0f, -0.22f), 0.2f, 0.15f));
                    Layer(ref c, Dark, Ellipse(p, new Vector2(0f, -0.15f), 0.07f, 0.05f));
                    Layer(ref c, Dark, Circle(p, new Vector2(-0.17f, 0.03f), 0.05f));
                    Layer(ref c, Dark, Circle(p, new Vector2(0.17f, 0.03f), 0.05f));
                    break;
                }
                case 20: // flower
                {
                    float petals = float.MaxValue;
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f + Mathf.PI / 6f;
                        petals = Mathf.Min(petals, Circle(p, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.32f, 0.2f));
                    }
                    Layer(ref c, new Color(1f, 0.82f, 0.9f), petals);
                    Layer(ref c, Gold, Circle(p, Vector2.zero, 0.18f));
                    break;
                }
                case 21: // butterfly
                {
                    Vector2 m = new Vector2(Mathf.Abs(p.x), p.y);
                    float wings = Mathf.Min(Ellipse(Rotate(m - new Vector2(0.3f, 0.16f), -20f), Vector2.zero, 0.26f, 0.3f),
                        Ellipse(Rotate(m - new Vector2(0.22f, -0.26f), 20f), Vector2.zero, 0.17f, 0.2f));
                    Layer(ref c, new Color(1f, 0.7f, 0.85f), wings);
                    Layer(ref c, Gold, Circle(m, new Vector2(0.32f, 0.18f), 0.09f));
                    Layer(ref c, White, Circle(m, new Vector2(0.22f, -0.26f), 0.06f));
                    Layer(ref c, Dark, Segment(p, new Vector2(0f, -0.42f), new Vector2(0f, 0.34f)) - 0.055f);
                    Layer(ref c, Dark, Segment(m, new Vector2(0.02f, 0.36f), new Vector2(0.16f, 0.56f)) - 0.02f);
                    break;
                }
                case 22: // cupcake
                {
                    var wrap = new Color(0.98f, 0.58f, 0.68f);
                    float cup = Polygon(p, new[] { new Vector2(-0.38f, -0.06f), new Vector2(0.38f, -0.06f), new Vector2(0.26f, -0.6f), new Vector2(-0.26f, -0.6f) });
                    Layer(ref c, wrap, cup);
                    for (int i = -2; i <= 2; i++) Layer(ref c, new Color(0.88f, 0.42f, 0.55f), Mathf.Max(cup, Segment(p, new Vector2(i * 0.13f, -0.06f), new Vector2(i * 0.09f, -0.6f)) - 0.02f));
                    float icing = Mathf.Min(Mathf.Min(Circle(p, new Vector2(-0.24f, 0.04f), 0.2f), Circle(p, new Vector2(0.24f, 0.04f), 0.2f)), Circle(p, new Vector2(0f, 0.2f), 0.26f));
                    Layer(ref c, new Color(1f, 0.96f, 0.9f), icing);
                    Layer(ref c, new Color(0.88f, 0.12f, 0.2f), Circle(p, new Vector2(0f, 0.5f), 0.1f));
                    break;
                }
                case 23: // strawberry
                {
                    float berry = Heart(new Vector2(p.x, -(p.y - 0.36f)) / 0.95f) * 0.95f;
                    Layer(ref c, new Color(0.9f, 0.14f, 0.2f), berry);
                    for (int iy = 0; iy < 4; iy++)
                        for (int ix = -2; ix <= 2; ix++)
                        {
                            var s = new Vector2(ix * 0.15f + (iy % 2) * 0.075f, 0.18f - iy * 0.17f);
                            Layer(ref c, new Color(1f, 0.86f, 0.4f), Mathf.Max(berry + 0.04f, Ellipse(p, s, 0.025f, 0.04f)));
                        }
                    Layer(ref c, new Color(0.3f, 0.7f, 0.3f), Polygon((p - new Vector2(0f, 0.38f)) / 0.24f, Star) * 0.24f);
                    break;
                }
                case 24: // music notes
                {
                    float d = Mathf.Min(Ellipse(Rotate(p - new Vector2(-0.26f, -0.36f), 20f), Vector2.zero, 0.16f, 0.11f),
                        Ellipse(Rotate(p - new Vector2(0.3f, -0.24f), 20f), Vector2.zero, 0.16f, 0.11f));
                    d = Mathf.Min(d, Segment(p, new Vector2(-0.13f, -0.34f), new Vector2(-0.13f, 0.38f)) - 0.035f);
                    d = Mathf.Min(d, Segment(p, new Vector2(0.43f, -0.22f), new Vector2(0.43f, 0.5f)) - 0.035f);
                    d = Mathf.Min(d, Polygon(p, new[] { new Vector2(-0.16f, 0.32f), new Vector2(0.46f, 0.44f), new Vector2(0.46f, 0.56f), new Vector2(-0.16f, 0.44f) }));
                    Layer(ref c, White, d);
                    break;
                }
                case 25: // football
                {
                    Layer(ref c, White, Circle(p, Vector2.zero, 0.6f));
                    var pent = new Vector2[5];
                    for (int i = 0; i < 5; i++) { float a = Mathf.PI / 2f + i * Mathf.PI * 0.4f; pent[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.2f; }
                    Layer(ref c, Dark, Polygon(p, pent));
                    for (int i = 0; i < 5; i++) Layer(ref c, Dark, Mathf.Max(Segment(p, pent[i], pent[i] * 3f) - 0.025f, Circle(p, Vector2.zero, 0.6f)));
                    Layer(ref c, Dark, Mathf.Abs(Circle(p, Vector2.zero, 0.6f)) - 0.02f);
                    break;
                }
                case 26: // gamepad
                {
                    float body = Mathf.Min(Box(p - new Vector2(0f, 0.04f), new Vector2(0.48f, 0.22f), 0.2f),
                        Mathf.Min(Circle(p, new Vector2(-0.38f, -0.14f), 0.22f), Circle(p, new Vector2(0.38f, -0.14f), 0.22f)));
                    Layer(ref c, new Color(0.9f, 0.9f, 0.94f), body);
                    Layer(ref c, Dark, Mathf.Min(Box(p - new Vector2(-0.3f, 0.02f), new Vector2(0.12f, 0.04f), 0.01f), Box(p - new Vector2(-0.3f, 0.02f), new Vector2(0.04f, 0.12f), 0.01f)));
                    Layer(ref c, new Color(0.9f, 0.25f, 0.3f), Circle(p, new Vector2(0.38f, 0.02f), 0.05f));
                    Layer(ref c, new Color(0.3f, 0.6f, 0.95f), Circle(p, new Vector2(0.28f, 0.1f), 0.05f));
                    Layer(ref c, new Color(0.3f, 0.8f, 0.4f), Circle(p, new Vector2(0.28f, -0.06f), 0.05f));
                    Layer(ref c, new Color(1f, 0.8f, 0.2f), Circle(p, new Vector2(0.18f, 0.02f), 0.05f));
                    break;
                }
                case 27: // rocket
                {
                    Vector2 q = Rotate(p, -35f);
                    Layer(ref c, new Color(1f, 0.6f, 0.15f), Polygon(q, new[] { new Vector2(-0.1f, -0.38f), new Vector2(0.1f, -0.38f), new Vector2(0f, -0.66f) }));
                    Layer(ref c, new Color(0.9f, 0.25f, 0.3f), Polygon(q, new[] { new Vector2(-0.15f, -0.1f), new Vector2(-0.32f, -0.4f), new Vector2(-0.15f, -0.34f) }));
                    Layer(ref c, new Color(0.9f, 0.25f, 0.3f), Polygon(q, new[] { new Vector2(0.15f, -0.1f), new Vector2(0.15f, -0.34f), new Vector2(0.32f, -0.4f) }));
                    Layer(ref c, White, Mathf.Min(Box(q - new Vector2(0f, -0.04f), new Vector2(0.16f, 0.32f), 0.1f),
                        Polygon(q, new[] { new Vector2(-0.16f, 0.22f), new Vector2(0.16f, 0.22f), new Vector2(0f, 0.6f) })));
                    Layer(ref c, new Color(0.3f, 0.6f, 0.95f), Circle(q, new Vector2(0f, 0.12f), 0.08f));
                    break;
                }
                case 28: // planet with a ring
                {
                    Vector2 r = Rotate(p, 20f);
                    float ring = Mathf.Abs(Ellipse(r, Vector2.zero, 0.72f, 0.2f)) - 0.035f;
                    var ringCol = new Color(0.98f, 0.86f, 0.55f);
                    Layer(ref c, ringCol, Mathf.Max(ring, -r.y));                     // the back half of the ring
                    float planet = Circle(p, Vector2.zero, 0.36f);
                    Layer(ref c, new Color(0.98f, 0.6f, 0.4f), planet);
                    Layer(ref c, new Color(0.9f, 0.42f, 0.3f), Mathf.Max(planet, Mathf.Abs(r.y - 0.12f) - 0.05f));
                    Layer(ref c, ringCol, Mathf.Max(ring, r.y));                      // the front half
                    Layer(ref c, White, Circle(p, new Vector2(-0.55f, 0.45f), 0.035f));
                    Layer(ref c, White, Circle(p, new Vector2(0.5f, -0.5f), 0.03f));
                    break;
                }
                case 29: // gem
                {
                    var top = new[] { new Vector2(-0.5f, 0.18f), new Vector2(-0.26f, 0.44f), new Vector2(0.26f, 0.44f), new Vector2(0.5f, 0.18f), new Vector2(0f, -0.56f) };
                    Layer(ref c, new Color(0.7f, 0.95f, 1f), Polygon(p, top));
                    Layer(ref c, new Color(0.45f, 0.8f, 0.95f), Polygon(p, new[] { new Vector2(-0.5f, 0.18f), new Vector2(0.5f, 0.18f), new Vector2(0f, -0.56f) }));
                    var line = new Color(0.25f, 0.55f, 0.75f);
                    Layer(ref c, line, Segment(p, new Vector2(-0.5f, 0.18f), new Vector2(0.5f, 0.18f)) - 0.015f);
                    Layer(ref c, line, Segment(p, new Vector2(-0.12f, 0.18f), new Vector2(0f, -0.56f)) - 0.015f);
                    Layer(ref c, line, Segment(p, new Vector2(0.12f, 0.18f), new Vector2(0f, -0.56f)) - 0.015f);
                    Layer(ref c, White, Polygon((p - new Vector2(-0.22f, 0.3f)) / 0.08f, Star) * 0.08f);
                    break;
                }
                case 30: // heart eyes
                {
                    Layer(ref c, Gold, Circle(p, Vector2.zero, 0.64f));
                    var red = new Color(0.9f, 0.15f, 0.25f);
                    Layer(ref c, red, Heart((p - new Vector2(-0.24f, -0.02f)) / 0.24f) * 0.24f);
                    Layer(ref c, red, Heart((p - new Vector2(0.24f, -0.02f)) / 0.24f) * 0.24f);
                    Layer(ref c, new Color(0.36f, 0.2f, 0.06f), Arc(p, new Vector2(0f, -0.12f), 0.28f, 205f, 335f) - 0.045f);
                    break;
                }
                case 31: // cool shades
                {
                    Layer(ref c, Gold, Circle(p, Vector2.zero, 0.64f));
                    Layer(ref c, Dark, Box(p - new Vector2(-0.22f, 0.1f), new Vector2(0.17f, 0.11f), 0.07f));
                    Layer(ref c, Dark, Box(p - new Vector2(0.22f, 0.1f), new Vector2(0.17f, 0.11f), 0.07f));
                    Layer(ref c, Dark, Segment(p, new Vector2(-0.56f, 0.16f), new Vector2(0.56f, 0.16f)) - 0.03f);
                    Layer(ref c, new Color(1f, 1f, 1f, 0.5f), Segment(p, new Vector2(-0.32f, 0.16f), new Vector2(-0.24f, 0.08f)) - 0.02f);
                    Layer(ref c, new Color(0.36f, 0.2f, 0.06f), Arc(p, new Vector2(0.04f, -0.18f), 0.22f, 210f, 320f) - 0.04f);
                    break;
                }
                case 33: // snowflake
                {
                    float d = Circle(p, Vector2.zero, 0.09f);
                    for (int i = 0; i < 6; i++)
                    {
                        Vector2 dir = Rotate(Vector2.up, i * 60f);
                        d = Mathf.Min(d, Segment(p, Vector2.zero, dir * 0.64f) - 0.045f);
                        foreach (float side in new[] { 40f, -40f })
                        {
                            d = Mathf.Min(d, Segment(p, dir * 0.36f, dir * 0.36f + Rotate(dir, side) * 0.18f) - 0.035f);
                            d = Mathf.Min(d, Segment(p, dir * 0.52f, dir * 0.52f + Rotate(dir, side) * 0.12f) - 0.03f);
                        }
                    }
                    Layer(ref c, White, d);
                    break;
                }
                case 34: // leaf
                {
                    Vector2 r = Rotate(p, -35f);
                    Layer(ref c, new Color(0.45f, 0.28f, 0.1f), Segment(r, new Vector2(0f, -0.5f), new Vector2(0f, -0.78f)) - 0.035f);
                    float leaf = Mathf.Max(Circle(r, new Vector2(0.42f, 0f), 0.72f), Circle(r, new Vector2(-0.42f, 0f), 0.72f));
                    Layer(ref c, new Color(0.88f, 0.42f, 0.12f), leaf);
                    Layer(ref c, new Color(0.62f, 0.24f, 0.06f), Segment(r, new Vector2(0f, -0.56f), new Vector2(0f, 0.5f)) - 0.02f);
                    for (int i = 0; i < 3; i++)
                    {
                        float y = -0.3f + i * 0.24f;
                        Layer(ref c, new Color(0.62f, 0.24f, 0.06f), Mathf.Max(leaf + 0.06f, Mathf.Min(
                            Segment(r, new Vector2(0f, y), new Vector2(0.2f, y + 0.16f)), Segment(r, new Vector2(0f, y), new Vector2(-0.2f, y + 0.16f))) - 0.015f));
                    }
                    break;
                }
                case 35: // fish
                {
                    var orange = new Color(1f, 0.55f, 0.15f);
                    Layer(ref c, orange, Polygon(p, new[] { new Vector2(0.28f, 0f), new Vector2(0.64f, 0.28f), new Vector2(0.58f, 0f), new Vector2(0.64f, -0.28f) }));
                    Layer(ref c, orange, Ellipse(p, new Vector2(-0.08f, 0f), 0.44f, 0.3f));
                    Layer(ref c, new Color(1f, 0.75f, 0.35f), Polygon(p, new[] { new Vector2(-0.1f, 0.26f), new Vector2(0.14f, 0.42f), new Vector2(0.18f, 0.2f) }));
                    Layer(ref c, White, Mathf.Max(Ellipse(p, new Vector2(-0.08f, 0f), 0.44f, 0.3f), Mathf.Abs(p.x - 0.02f) - 0.05f));
                    Layer(ref c, White, Circle(p, new Vector2(-0.3f, 0.07f), 0.08f));
                    Layer(ref c, Dark, Circle(p, new Vector2(-0.32f, 0.07f), 0.045f));
                    Layer(ref c, White, Circle(p, new Vector2(-0.6f, 0.36f), 0.05f));
                    Layer(ref c, White, Circle(p, new Vector2(-0.52f, 0.52f), 0.035f));
                    break;
                }
                case 36: // ice cream cone
                {
                    float cone = Polygon(p, new[] { new Vector2(-0.27f, 0.02f), new Vector2(0.27f, 0.02f), new Vector2(0f, -0.72f) });
                    Layer(ref c, new Color(0.88f, 0.62f, 0.32f), cone);
                    var line = new Color(0.7f, 0.45f, 0.2f);
                    Layer(ref c, line, Mathf.Max(cone, Segment(p, new Vector2(-0.2f, -0.02f), new Vector2(0.12f, -0.4f)) - 0.015f));
                    Layer(ref c, line, Mathf.Max(cone, Segment(p, new Vector2(0.2f, -0.02f), new Vector2(-0.12f, -0.4f)) - 0.015f));
                    Layer(ref c, new Color(1f, 0.72f, 0.8f), Mathf.Min(Circle(p, new Vector2(0f, 0.24f), 0.3f), Box(p - new Vector2(0f, 0.04f), new Vector2(0.32f, 0.06f), 0.05f)));
                    Layer(ref c, new Color(1f, 0.85f, 0.9f), Circle(p, new Vector2(-0.1f, 0.34f), 0.08f));
                    Layer(ref c, new Color(0.88f, 0.12f, 0.2f), Circle(p, new Vector2(0.04f, 0.6f), 0.09f));
                    break;
                }
                case 37: // mushroom
                {
                    Layer(ref c, new Color(0.98f, 0.92f, 0.8f), Box(p - new Vector2(0f, -0.3f), new Vector2(0.17f, 0.3f), 0.1f));
                    float cap = Mathf.Max(Ellipse(p, new Vector2(0f, 0f), 0.62f, 0.56f), -p.y);
                    Layer(ref c, new Color(0.88f, 0.16f, 0.16f), cap);
                    foreach (var spot in new[] { new Vector3(-0.3f, 0.18f, 0.1f), new Vector3(0.08f, 0.38f, 0.12f), new Vector3(0.36f, 0.14f, 0.08f), new Vector3(-0.08f, 0.1f, 0.06f) })
                        Layer(ref c, White, Mathf.Max(cap, Circle(p, new Vector2(spot.x, spot.y), spot.z)));
                    break;
                }
                case 38: // dice
                {
                    Vector2 r = Rotate(p, 12f);
                    Layer(ref c, White, Box(r, new Vector2(0.44f, 0.44f), 0.12f));
                    foreach (var pip in new[] { Vector2.zero, new Vector2(-0.22f, 0.22f), new Vector2(0.22f, 0.22f), new Vector2(-0.22f, -0.22f), new Vector2(0.22f, -0.22f) })
                        Layer(ref c, Dark, Circle(r, pip, 0.075f));
                    break;
                }
                case 39: // anchor
                {
                    float d = Mathf.Abs(Circle(p, new Vector2(0f, 0.5f), 0.11f)) - 0.035f;
                    d = Mathf.Min(d, Segment(p, new Vector2(0f, 0.38f), new Vector2(0f, -0.56f)) - 0.05f);
                    d = Mathf.Min(d, Segment(p, new Vector2(-0.24f, 0.24f), new Vector2(0.24f, 0.24f)) - 0.045f);
                    d = Mathf.Min(d, Arc(p, new Vector2(0f, -0.1f), 0.44f, 200f, 340f) - 0.05f);
                    d = Mathf.Min(d, Polygon(p, new[] { new Vector2(-0.5f, -0.1f), new Vector2(-0.3f, -0.18f), new Vector2(-0.5f, -0.34f) }));
                    d = Mathf.Min(d, Polygon(p, new[] { new Vector2(0.5f, -0.1f), new Vector2(0.3f, -0.18f), new Vector2(0.5f, -0.34f) }));
                    Layer(ref c, Gold, d);
                    break;
                }
                case 40: // owl
                {
                    var brown = new Color(0.58f, 0.4f, 0.24f);
                    Layer(ref c, brown, Polygon(p, new[] { new Vector2(-0.4f, 0.28f), new Vector2(-0.34f, 0.62f), new Vector2(-0.14f, 0.38f) }));
                    Layer(ref c, brown, Polygon(p, new[] { new Vector2(0.4f, 0.28f), new Vector2(0.34f, 0.62f), new Vector2(0.14f, 0.38f) }));
                    Layer(ref c, brown, Ellipse(p, new Vector2(0f, -0.06f), 0.46f, 0.56f));
                    Layer(ref c, new Color(0.86f, 0.74f, 0.55f), Ellipse(p, new Vector2(0f, -0.28f), 0.28f, 0.28f));
                    foreach (float x in new[] { -0.19f, 0.19f })
                    {
                        Layer(ref c, White, Circle(p, new Vector2(x, 0.16f), 0.17f));
                        Layer(ref c, Dark, Circle(p, new Vector2(x, 0.16f), 0.08f));
                        Layer(ref c, White, Circle(p, new Vector2(x + 0.03f, 0.19f), 0.025f));
                    }
                    Layer(ref c, new Color(1f, 0.65f, 0.15f), Polygon(p, new[] { new Vector2(-0.07f, 0.02f), new Vector2(0.07f, 0.02f), new Vector2(0f, -0.12f) }));
                    break;
                }
                case 41: // pizza slice
                {
                    float slice = Polygon(p, new[] { new Vector2(0f, -0.64f), new Vector2(-0.5f, 0.36f), new Vector2(0.5f, 0.36f) });
                    Layer(ref c, new Color(1f, 0.85f, 0.35f), slice);
                    Layer(ref c, new Color(0.82f, 0.5f, 0.2f), Box(p - new Vector2(0f, 0.42f), new Vector2(0.56f, 0.09f), 0.09f));
                    foreach (var dot in new[] { new Vector3(0f, 0.08f, 0.1f), new Vector3(-0.2f, 0.24f, 0.08f), new Vector3(0.2f, 0.22f, 0.08f), new Vector3(0f, -0.3f, 0.07f) })
                        Layer(ref c, new Color(0.82f, 0.18f, 0.16f), Mathf.Max(slice, Circle(p, new Vector2(dot.x, dot.y), dot.z)));
                    break;
                }
                case 42: // bee
                {
                    var wing = new Color(1f, 1f, 1f, 0.85f);
                    Layer(ref c, wing, Ellipse(Rotate(p - new Vector2(-0.08f, 0.3f), 25f), Vector2.zero, 0.15f, 0.24f));
                    Layer(ref c, wing, Ellipse(Rotate(p - new Vector2(0.14f, 0.3f), -25f), Vector2.zero, 0.15f, 0.24f));
                    float body = Ellipse(p, new Vector2(0.04f, -0.08f), 0.44f, 0.3f);
                    Layer(ref c, new Color(1f, 0.82f, 0.15f), body);
                    Layer(ref c, Dark, Mathf.Max(body, Mathf.Abs(p.x - 0.1f) - 0.07f));
                    Layer(ref c, Dark, Mathf.Max(body, Mathf.Abs(p.x + 0.14f) - 0.06f));
                    Layer(ref c, Dark, Polygon(p, new[] { new Vector2(0.44f, -0.02f), new Vector2(0.6f, -0.1f), new Vector2(0.44f, -0.16f) }));
                    Layer(ref c, Dark, Circle(p, new Vector2(-0.46f, -0.04f), 0.17f));
                    Layer(ref c, White, Circle(p, new Vector2(-0.51f, 0f), 0.04f));
                    break;
                }
                case 43: // rubber duck
                {
                    var yellow = new Color(1f, 0.84f, 0.2f);
                    Layer(ref c, yellow, Ellipse(p, new Vector2(0.06f, -0.26f), 0.52f, 0.3f));
                    Layer(ref c, yellow, Circle(p, new Vector2(-0.16f, 0.2f), 0.27f));
                    Layer(ref c, new Color(0.95f, 0.7f, 0.1f), Ellipse(p, new Vector2(0.16f, -0.2f), 0.22f, 0.12f));
                    Layer(ref c, new Color(1f, 0.5f, 0.12f), Ellipse(p, new Vector2(-0.48f, 0.14f), 0.16f, 0.07f));
                    Layer(ref c, Dark, Circle(p, new Vector2(-0.22f, 0.27f), 0.05f));
                    Layer(ref c, White, Circle(p, new Vector2(-0.21f, 0.29f), 0.015f));
                    break;
                }
                case 44: // wizard hat
                {
                    var purple = new Color(0.45f, 0.28f, 0.82f);
                    float cone = Polygon(p, new[] { new Vector2(-0.34f, -0.3f), new Vector2(0.34f, -0.3f), new Vector2(0.12f, 0.66f) });
                    Layer(ref c, purple, cone);
                    Layer(ref c, Gold, Mathf.Max(cone, Mathf.Abs(p.y + 0.18f) - 0.06f));
                    Layer(ref c, new Color(0.32f, 0.18f, 0.62f), Ellipse(p, new Vector2(0f, -0.34f), 0.62f, 0.12f));
                    Layer(ref c, Gold, Polygon((p - new Vector2(0.04f, 0.18f)) / 0.11f, Star) * 0.11f);
                    Layer(ref c, White, Polygon((p - new Vector2(-0.48f, 0.42f)) / 0.07f, Star) * 0.07f);
                    Layer(ref c, White, Circle(p, new Vector2(0.5f, 0.3f), 0.035f));
                    break;
                }
                case 45: // cowboy hat
                {
                    var brown = new Color(0.45f, 0.25f, 0.12f);
                    float brim = Ellipse(new Vector2(p.x, p.y - 0.42f * p.x * p.x), new Vector2(0f, -0.24f), 0.76f, 0.13f);
                    float crown = Polygon(p, new[] { new Vector2(-0.38f, -0.2f), new Vector2(0.38f, -0.2f), new Vector2(0.28f, 0.42f), new Vector2(0.14f, 0.5f), new Vector2(0f, 0.4f), new Vector2(-0.14f, 0.5f), new Vector2(-0.28f, 0.42f) }) - 0.03f;
                    Layer(ref c, brown, crown);
                    Layer(ref c, brown * 0.78f, Mathf.Max(crown, Segment(p, new Vector2(0f, 0.42f), new Vector2(0f, 0.16f)) - 0.05f));
                    Layer(ref c, new Color(0.72f, 0.12f, 0.10f), Mathf.Max(crown, Mathf.Abs(p.y + 0.04f) - 0.07f));
                    Layer(ref c, new Color(0.56f, 0.32f, 0.16f), brim);
                    Layer(ref c, Gold, Polygon((p - new Vector2(0f, -0.03f)) / 0.12f, Star) * 0.12f);
                    break;
                }
                case 46: // horseshoe, open at the top for luck
                {
                    float shoe = Arc(p, new Vector2(0f, 0.02f), 0.42f, 122f, 418f) - 0.14f;
                    Layer(ref c, new Color(0.46f, 0.49f, 0.56f), Arc(p, new Vector2(0f, -0.02f), 0.42f, 122f, 418f) - 0.14f);
                    Layer(ref c, new Color(0.84f, 0.87f, 0.93f), shoe);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = (160f + i * 44f) * Mathf.Deg2Rad;
                        Layer(ref c, new Color(0.25f, 0.27f, 0.33f), Circle(p, new Vector2(Mathf.Cos(a) * 0.42f, 0.02f + Mathf.Sin(a) * 0.42f), 0.042f));
                    }
                    break;
                }
                case 47: // cactus in the desert sun
                {
                    var green = new Color(0.22f, 0.52f, 0.28f);
                    float inside = Circle(p, Vector2.zero, 0.9f);
                    Layer(ref c, new Color(1f, 0.88f, 0.52f), Circle(p, new Vector2(0.36f, 0.36f), 0.22f));
                    Layer(ref c, new Color(0.80f, 0.42f, 0.18f), Mathf.Max(inside, p.y + 0.46f + 0.05f * Mathf.Sin(p.x * 4f)));
                    float cactus = Segment(p, new Vector2(0f, -0.56f), new Vector2(0f, 0.44f)) - 0.16f;
                    cactus = Mathf.Min(cactus, Mathf.Min(Segment(p, new Vector2(0f, -0.12f), new Vector2(0.4f, -0.06f)), Segment(p, new Vector2(0.4f, -0.06f), new Vector2(0.4f, 0.16f))) - 0.1f);
                    cactus = Mathf.Min(cactus, Mathf.Min(Segment(p, new Vector2(0f, 0.04f), new Vector2(-0.38f, 0.08f)), Segment(p, new Vector2(-0.38f, 0.08f), new Vector2(-0.38f, 0.32f))) - 0.1f);
                    Layer(ref c, green, cactus);
                    Layer(ref c, green * 0.72f, Mathf.Max(cactus + 0.02f, Mathf.Abs(Mathf.Repeat(p.x + 0.04f, 0.08f) - 0.04f) - 0.009f));
                    Layer(ref c, new Color(0.95f, 0.45f, 0.60f), Circle(p, new Vector2(0f, 0.6f), 0.08f));
                    break;
                }
                case 48: // sheriff star
                {
                    float star = Polygon(p / 0.62f, Star) * 0.62f;
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (90f + i * 72f) * Mathf.Deg2Rad;
                        star = Mathf.Min(star, Circle(p, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.62f, 0.09f));
                    }
                    Layer(ref c, new Color(0.55f, 0.36f, 0.08f), star - 0.035f);
                    Layer(ref c, Color.Lerp(Gold, White, Mathf.Clamp01(p.y * 0.6f + 0.2f)), star);
                    Layer(ref c, new Color(0.62f, 0.42f, 0.10f), Mathf.Abs(Circle(p, Vector2.zero, 0.25f)) - 0.025f);
                    Layer(ref c, new Color(0.62f, 0.42f, 0.10f), Mathf.Min(Heart(new Vector2(p.x, -(p.y - 0.15f)) / 0.24f) * 0.24f, Polygon(p, new[] { new Vector2(0f, 0f), new Vector2(0.06f, -0.15f), new Vector2(-0.06f, -0.15f) })));
                    break;
                }
                case 49: // headphones
                {
                    var pink = new Color(1f, 0.45f, 0.70f);
                    Layer(ref c, White, Arc(p, new Vector2(0f, -0.02f), 0.5f, 0f, 180f) - 0.07f);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Layer(ref c, White, Segment(p, new Vector2(side * 0.5f, 0f), new Vector2(side * 0.5f, -0.2f)) - 0.06f);
                        Layer(ref c, pink * 0.72f, Box(p - new Vector2(side * 0.4f, -0.24f), new Vector2(0.08f, 0.25f), 0.07f));
                        Layer(ref c, pink, Box(p - new Vector2(side * 0.54f, -0.24f), new Vector2(0.11f, 0.22f), 0.09f));
                    }
                    Layer(ref c, Gold, MusicArt.Note((p - new Vector2(0f, -0.2f)) / 0.27f, 2) * 0.27f);
                    break;
                }
                case 50: // a record with a gold label
                {
                    float r = p.magnitude, turn = Mathf.Atan2(p.y, p.x);
                    float shine = Mathf.Pow(Mathf.Abs(Mathf.Cos(turn - 0.8f)), 12f);
                    Color disc = Color.Lerp(Dark, Dark * 2.1f, 0.5f + 0.5f * Mathf.Sin(r * 95f));
                    Layer(ref c, Color.Lerp(disc, White, shine * 0.4f), r - 0.7f);
                    Layer(ref c, Gold, r - 0.26f);
                    Layer(ref c, new Color(0.88f, 0.34f, 0.52f), Mathf.Abs(r - 0.18f) - 0.02f);
                    Layer(ref c, Dark, r - 0.05f);
                    break;
                }
                case 51: // guitar
                {
                    Vector2 q = Rotate(p, -38f);
                    var wood = new Color(0.90f, 0.52f, 0.18f);
                    float body = Mathf.Min(Circle(q, new Vector2(0f, -0.36f), 0.29f), Circle(q, new Vector2(0f, -0.02f), 0.21f));
                    body = Mathf.Min(body, Box(q - new Vector2(0f, -0.18f), new Vector2(0.17f, 0.14f), 0.04f));
                    Layer(ref c, new Color(0.45f, 0.22f, 0.08f), body - 0.04f);
                    Layer(ref c, Color.Lerp(wood, Gold, Mathf.Clamp01(q.y + 0.4f)), body);
                    Layer(ref c, new Color(0.32f, 0.17f, 0.08f), Box(q - new Vector2(0f, 0.32f), new Vector2(0.055f, 0.36f), 0.01f));
                    Layer(ref c, new Color(0.45f, 0.22f, 0.08f), Box(q - new Vector2(0f, 0.73f), new Vector2(0.1f, 0.1f), 0.03f));
                    Layer(ref c, new Color(0.20f, 0.10f, 0.05f), Circle(q, new Vector2(0f, -0.1f), 0.1f));
                    Layer(ref c, new Color(0.45f, 0.22f, 0.08f), Box(q - new Vector2(0f, -0.45f), new Vector2(0.13f, 0.03f), 0.01f));
                    for (int i = -1; i <= 1; i++) Layer(ref c, White, Segment(q, new Vector2(i * 0.028f, -0.45f), new Vector2(i * 0.028f, 0.7f)) - 0.004f);
                    break;
                }
                case 52: // treble clef on its stave
                {
                    for (int i = -1; i <= 3; i++) Layer(ref c, new Color(0.62f, 0.50f, 0.88f), Mathf.Max(Mathf.Abs(p.y + 0.18f - i * 0.17f) - 0.012f, Circle(p, Vector2.zero, 0.88f)));
                    float clef = MusicArt.Clef((p - new Vector2(0.02f, -0.18f)) / 0.17f) * 0.17f;
                    Layer(ref c, new Color(0.14f, 0.09f, 0.32f), clef - 0.035f);
                    Layer(ref c, Color.Lerp(Gold, White, Mathf.Clamp01(p.y * 0.7f + 0.2f)), clef);
                    break;
                }
                case 53: // a comet with a long tail of light
                {
                    Vector2 q = Rotate(p - new Vector2(0.28f, 0.28f), -45f); // the tail runs back along x
                    float back = Mathf.Max(0f, -q.x), wide = 0.20f + back * 0.16f, tail = Mathf.Exp(-back * 1.9f) * Mathf.Exp(-q.y * q.y / (wide * wide) * 1.6f) * (q.x < 0f ? 1f : 0f);
                    float strands = 0.65f + 0.35f * Mathf.Sin(q.y / wide * 11f);
                    Badge(ref c, Color.Lerp(new Color(0.45f, 0.35f, 1f), new Color(0.6f, 1f, 1f), Mathf.Exp(-back * 1.6f)), tail * strands, p);
                    Badge(ref c, new Color(0.6f, 0.95f, 1f), Mathf.Exp(-Mathf.Max(0f, q.magnitude - 0.18f) * 9f) * 0.8f, p);
                    Layer(ref c, White, Circle(q, Vector2.zero, 0.17f));
                    foreach (var at in new[] { new Vector2(-0.55f, 0.42f), new Vector2(0.46f, -0.44f), new Vector2(-0.12f, 0.66f), new Vector2(0.10f, -0.66f) }) Layer(ref c, White, ThemeArt.SharpStar((p - at) / 0.12f) * 0.12f);
                    break;
                }
                case 54: // a star with wings
                {
                    Vector2 w = new Vector2(Mathf.Abs(p.x) - 0.04f, p.y + 0.16f) / 0.72f;
                    Picture(ref c, ThemeArt.Wing(w, 2f / N / 0.72f, 1f), p);
                    Badge(ref c, new Color(1f, 0.9f, 0.65f), Mathf.Exp(-(p - new Vector2(0f, -0.08f)).magnitude * 5f), p);
                    Layer(ref c, new Color(0.35f, 0.16f, 0.4f), Polygon((p - new Vector2(0f, -0.08f)) / 0.36f, Star) * 0.36f - 0.02f);
                    Layer(ref c, Color.Lerp(Gold, White, Mathf.Clamp01(0.4f + p.y)), Polygon((p - new Vector2(0f, -0.08f)) / 0.36f, Star) * 0.36f);
                    break;
                }
                case 55: Picture(ref c, ThemeArt.WingedAce(p / 0.92f, 2f / N / 0.92f), p); break; // an ace with wings
                case 56: // the crown of stars
                    Badge(ref c, new Color(0.95f, 0.6f, 1f), Mathf.Exp(-p.magnitude * 2.2f) * (0.45f + 0.45f * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(Mathf.Atan2(p.y, p.x) * 12f), 3f)), p);
                    Picture(ref c, ThemeArt.StarCrown((p - new Vector2(0f, -0.06f)) / 0.74f, 2f / N / 0.74f), p);
                    break;
                default: // trophy
                {
                    float cup = Polygon(p, new[] { new Vector2(-0.34f, 0.46f), new Vector2(0.34f, 0.46f), new Vector2(0.2f, -0.04f), new Vector2(-0.2f, -0.04f) });
                    float handles = Mathf.Min(Arc(p, new Vector2(-0.34f, 0.24f), 0.16f, 90f, 270f), Arc(p, new Vector2(0.34f, 0.24f), 0.16f, -90f, 90f)) - 0.04f;
                    Layer(ref c, Gold, Mathf.Min(Mathf.Min(cup, handles), Mathf.Min(Box(p - new Vector2(0f, -0.2f), new Vector2(0.06f, 0.16f), 0.01f),
                        Box(p - new Vector2(0f, -0.44f), new Vector2(0.28f, 0.08f), 0.03f))));
                    Layer(ref c, White, Polygon((p - new Vector2(0f, 0.22f)) / 0.15f, Star) * 0.15f);
                    break;
                }
            }
            return c;
        }

        // A drawing with its own see-through parts, or light, kept inside the badge.
        private static void Picture(ref Color c, Color art, Vector2 p)
        {
            float a = art.a * Mathf.Clamp01((0.9f - p.magnitude) * 40f);
            c = new Color(Mathf.Lerp(c.r, art.r, a), Mathf.Lerp(c.g, art.g, a), Mathf.Lerp(c.b, art.b, a), c.a);
        }

        private static void Badge(ref Color c, Color light, float k, Vector2 p)
        {
            light.a = Mathf.Clamp01(k);
            Picture(ref c, light, p);
        }

        private static readonly Color Dark = new Color(0.14f, 0.12f, 0.16f);

        // Distance to an ellipse (good enough for small, rounded shapes).
        private static float Ellipse(Vector2 p, Vector2 centre, float rx, float ry)
        {
            Vector2 d = p - centre;
            return (new Vector2(d.x / rx, d.y / ry).magnitude - 1f) * Mathf.Min(rx, ry);
        }
    }
}
