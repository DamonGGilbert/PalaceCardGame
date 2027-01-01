using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Palace
{
    // Profile pictures, in the order they sit on their sheet, and the painting of other pictures made in code.
    public static class AvatarArt
    {
        public static readonly (string name, int level)[] Pictures =
        {
            ("Spade", 1),
            ("Heart", 1),
            ("Diamond", 1),
            ("Club", 1),
            ("Star", 1),
            ("Smile", 1),
            ("Flame", 2),
            ("Lightning", 3),
            ("Moon", 4),
            ("Sun", 5),
            ("Cat", 6),
            ("Ghost", 7),
            ("Clover", 8),
            ("Cards", 10),
            ("Crown", 12),
            ("Rainbow", 15),
            // Level rewards: cute animals, sweets, hobbies and some cool ones for the higher levels.
            ("Paw", 9),
            ("Bunny", 11),
            ("Panda", 13),
            ("Teddy", 14),
            ("Flower", 16),
            ("Butterfly", 17),
            ("Cupcake", 18),
            ("Strawberry", 19),
            ("Music", 20),
            ("Football", 22),
            ("Gamepad", 24),
            ("Rocket", 26),
            ("Planet", 28),
            ("Gem", 30),
            ("Heart Eyes", 32),
            ("Cool Shades", 35),
            ("Trophy", 40),
            // More level rewards, filling the gaps up to level 50.
            ("Snowflake", 21),
            ("Leaf", 23),
            ("Fish", 25),
            ("Ice Cream", 27),
            ("Mushroom", 29),
            ("Dice", 31),
            ("Anchor", 33),
            ("Owl", 34),
            ("Pizza", 36),
            ("Bee", 38),
            ("Duck", 45),
            ("Wizard Hat", 50),
            // The cowboy pictures, to go with the Wild West set (the hat is free for everyone).
            ("Cowboy Hat", 1),
            ("Horseshoe", 7),
            ("Cactus", 15),
            ("Sheriff Star", 26),
            // The music pictures, to go with the Encore set (the headphones are free for everyone).
            ("Headphones", 1),
            ("Vinyl Record", 9),
            ("Guitar", 18),
            ("Treble Clef", 30),
            // Between the big level rewards (LevelRewards).
            ("Comet", 55),
            ("Winged Star", 65),
            ("Winged Ace", 85),
            ("Crown of Stars", 100)
        };

        public static int Count => Pictures.Length;

        // One unlocked by level, or a character's (Secrets), numbered from Secrets.FirstPicture.
        public static bool Exists(int index) => index >= 0 && index < Count || IsSecret(index);
        public static bool IsSecret(int index) => Characters.On && index >= Secrets.FirstPicture && index < Secrets.FirstPicture + Secrets.Count;
        public static bool Unlocked(int index) => IsSecret(index) ? Secrets.Found(index - Secrets.FirstPicture) : Exists(index) && Progress.Level >= Pictures[index].level;
        public static string NameOf(int index) => IsSecret(index) ? Secrets.NameOf(index - Secrets.FirstPicture) : Pictures[index].name;

        private const int N = 128;

        public static Sprite Get(int index)
        {
            if (IsSecret(index)) return CharacterArt.Badge(index - Secrets.FirstPicture);
            return index < 0 || index >= Count ? null : PictureSheet.Cut("Pictures", index);
        }

        private static List<(string name, System.Func<float, float, Color> paint, int size)> wanted; // set while PaintAhead asks what's needed
        private static readonly Dictionary<string, Color[]> painted = new Dictionary<string, Color[]>();     // painted ahead, waiting to be made into pictures
        private static Task painting;

        // Paints what `ask` asks for on the spare cores. Ask again afterwards to get them straight away.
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

        // The same in the background, for the shop. hurry: someone is waiting for it.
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

        // A square picture; u and v run from -1 to 1.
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
    }
}
