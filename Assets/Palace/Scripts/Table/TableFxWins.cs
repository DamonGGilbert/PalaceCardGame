using System.Collections;
using System.Collections.Generic;
using Palace.Core;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Palace
{
    // The win celebrations: the table dims, light fans out behind the winner, and first place goes off with a bang.
    public partial class TableFx
    {
        private enum Enter { Slam, Side, Pop }

        // How one win looks: its colours, the bits that fly about, and the big pictures either side of the banner.
        private struct WinLook
        {
            public Color A, B, Tint;
            public Sprite[] Bits;
            public Sprite Hero;
            public Enter How;
            public bool Rainbow;
            public bool Smoky; // no light rays: the smoke is the show
        }

        private static Color Rgb(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

        private static WinLook Win(int a, int b, Sprite hero, Enter how, params Sprite[] bits) =>
            new WinLook { A = Rgb(a), B = Rgb(b), Hero = hero, Tint = Color.white, How = how, Bits = bits };

        private static WinLook WinOf(CelebrationStyle style)
        {
            WinLook w;
            switch (style)
            {
                case CelebrationStyle.Fireworks: w = Win(0xFFD24A, 0xFF5FA8, BurnArt.Rocket, Enter.Slam, FxSprites.Dot, FxSprites.Sparkle, FxSprites.Star); w.Rainbow = true; return w;
                case CelebrationStyle.CoinShower: return Win(0xFFDC5A, 0xFFA928, BurnArt.ChestOpen, Enter.Slam, FxSprites.Coin, FxSprites.Coin, FxSprites.Sparkle);
                case CelebrationStyle.Starburst: return Win(0xFFF1A0, 0xFFB52E, BurnArt.WinStar, Enter.Pop, FxSprites.Star, FxSprites.Star, FxSprites.Sparkle);
                case CelebrationStyle.Bubbles: return Win(0xBFF2FF, 0x4FB8F0, BurnArt.Shark, Enter.Side, FxSprites.Ring, BurnArt.BubbleBall, FxSprites.Dot);
                case CelebrationStyle.NeonSurge: return Win(0x3DF2FF, 0xFF4FD8, BurnArt.NeonOne, Enter.Pop, null, FxSprites.Dot);
                case CelebrationStyle.Firestorm: return Win(0xFFB03A, 0xF2401A, BurnArt.Dragon, Enter.Side, FxSprites.Dot, FxSprites.Dot, FxSprites.Sparkle);
                case CelebrationStyle.CheckeredFlag: return Win(0xFFFFFF, 0xF03A42, BurnArt.Flag, Enter.Side, null, null, FxSprites.Star);
                case CelebrationStyle.Blizzard: return Win(0xFFFFFF, 0x7CC8FF, BurnArt.Flake, Enter.Pop, FxSprites.Snowflake, FxSprites.Snowflake, FxSprites.Sparkle);
                case CelebrationStyle.ToxicBloom: return Win(0xB8FF4A, 0x4FBF1E, BurnArt.Flask, Enter.Slam, FxSprites.Puff, FxSprites.Ring, FxSprites.Dot);
                case CelebrationStyle.Thunderclap: return Win(0xE8F6FF, 0x4AA4FF, CharacterArt.Loose("Grumpy Cloud"), Enter.Slam, FxSprites.Shard, FxSprites.Sparkle);
                case CelebrationStyle.PaintBomb: w = Win(0xFFC726, 0xFF6A1A, BurnArt.Bomb, Enter.Slam, FxSprites.Splat); w.Rainbow = true; return w;
                case CelebrationStyle.HealingBloom: return Win(0xC6FFD8, 0x4FD98A, BurnArt.Flower, Enter.Pop, FxSprites.Leaf, FxSprites.Leaf, FxSprites.Sparkle);
                case CelebrationStyle.SmokeBomb: w = Win(0xE4E1EE, 0x56506A, null, Enter.Pop, FxSprites.Puff, FxSprites.Puff, FxSprites.Dot); w.Smoky = true; return w; // nothing but smoke
                case CelebrationStyle.AllSeeing: return Win(0xFF3A30, 0x5A0010, null, Enter.Pop, FxSprites.Eye, FxSprites.Dot, FxSprites.Eye);
                case CelebrationStyle.SunsetRush: return Win(0x29F3FF, 0xFF2E9A, null, Enter.Pop, FxSprites.Streak, FxSprites.Dot, FxSprites.Sparkle);
                case CelebrationStyle.VaporDream: w = Win(0x7FF6FF, 0xFF6EC7, BurnArt.Palm, Enter.Side, null, null, FxSprites.Sparkle); w.Tint = Rgb(0x3A1466); return w;
                case CelebrationStyle.OniRising: return Win(0xFFC94A, 0xC8162C, BurnArt.OniMask, Enter.Slam, FxSprites.Petal, FxSprites.Dot, FxSprites.Sparkle);
                case CelebrationStyle.WhiteGoal: return Win(0xFFFFFF, 0xC4CCDA, BurnArt.Trophy, Enter.Slam, null, null, FxSprites.Star);
                case CelebrationStyle.ThousandCranes: return Win(0xFFD9A8, 0xF0705E, BurnArt.BigCrane, Enter.Pop, FxSprites.Petal, FxSprites.Sparkle, FxSprites.Petal);
                case CelebrationStyle.BarnDance: return Win(0xFFD27A, 0xB8542A, BurnArt.Guitar, Enter.Pop, FxSprites.Star, FxSprites.Note(0), FxSprites.Horseshoe);
                case CelebrationStyle.StandingOvation: return Win(0x5AE0FF, 0xB03AE0, BurnArt.DrumKit, Enter.Slam, FxSprites.Sparkle, FxSprites.Note(1), FxSprites.Star);
                case CelebrationStyle.GardenParty: return Win(0xFFC4DA, 0x6AC050, BurnArt.Bloom(0), Enter.Pop, FxSprites.Petal, FxSprites.Leaf, FxSprites.Petal);
                case CelebrationStyle.FolkFestival: return Win(0xFFFFFF, 0xDC143C, BurnArt.Syrenka, Enter.Pop, FxSprites.Petal, null, FxSprites.Sparkle);
                case CelebrationStyle.ChefsSpecial: return Win(0xFFD98A, 0xF0643A, BurnArt.ChefHat, Enter.Slam, FxSprites.Sparkle, FxSprites.Dot, null);
                case CelebrationStyle.MidnightArrival: return Win(0x9CFFE8, 0x0E5A60, null, Enter.Pop, FxSprites.Puff, FxSprites.Sparkle, FxSprites.Dot);
                case CelebrationStyle.TakeFlight: return Win(0xFFD6F4, 0x8A6AFF, null, Enter.Pop, FxSprites.Sparkle, FxSprites.Star, FxSprites.Dot);
                case CelebrationStyle.SweetVictory: return Win(0xFFC2DE, 0xFF5AA0, BurnArt.Gobstopper, Enter.Pop, FxSprites.Dot, null, FxSprites.Dot);
                case CelebrationStyle.PharaohRise: return Win(0xFFD35A, 0x1D49B8, BurnArt.Scarab, Enter.Pop, FxSprites.Sparkle, FxSprites.Dot, FxSprites.Dot);
                case CelebrationStyle.DragonRoar: return Win(0xB8FF8A, 0x0E9A5A, BurnArt.Emerald, Enter.Pop, FxSprites.Dot, FxSprites.Sparkle, FxSprites.Dot);
                case CelebrationStyle.Supernova: return Win(0xFFB45A, 0x6A2AD8, null, Enter.Pop, FxSprites.Sparkle, FxSprites.Star, FxSprites.Dot);
                case CelebrationStyle.FromTheDeep: return Win(0x9FF0E4, 0xE8503A, BurnArt.Kraken, Enter.Pop, FxSprites.Dot, FxSprites.Ring, FxSprites.Dot);
                case CelebrationStyle.GrandFinale: return Win(0xFFD766, 0x8A3AE0, BurnArt.RabbitHat, Enter.Pop, FxSprites.Star, FxSprites.Sparkle, FxSprites.Dot);
                case CelebrationStyle.FullSteam: return Win(0xFFD27A, 0xC2683A, BurnArt.BigCog, Enter.Slam, FxSprites.SmallCog, FxSprites.SmallCog, FxSprites.Sparkle);
                case CelebrationStyle.Cloudburst: return Win(0xBFE6FF, 0x2F6FC0, BurnArt.Umbrella, Enter.Side, FxSprites.Dot, FxSprites.Dot, FxSprites.Sparkle);
                case CelebrationStyle.AzureAwakening: return Win(0x9CE4FF, 0x1E6BFF, null, Enter.Pop, FxSprites.Dot, FxSprites.Sparkle, FxSprites.Shard);
                case CelebrationStyle.GaleForce: w = Win(0xE4FFFB, 0x4FE0D2, null, Enter.Side, FxSprites.Leaf, FxSprites.Streak); w.Tint = Rgb(0xBDF5EE); return w;
                case CelebrationStyle.PearlTide: return Win(0xE9FFFF, 0x38B6E0, BurnArt.Wave, Enter.Side, FxSprites.Dot, FxSprites.Ring, FxSprites.Sparkle);
                case CelebrationStyle.Hoedown: return Win(0xFFD982, 0xD98A3A, BurnArt.BigShoe, Enter.Slam, FxSprites.Horseshoe, FxSprites.Star, FxSprites.Coin);
                case CelebrationStyle.Melody: w = Win(0xFF8AD8, 0x62E8FF, BurnArt.Trophy, Enter.Slam, FxSprites.Note(0), FxSprites.Note(1), FxSprites.Note(2)); w.Rainbow = true; return w;
                case CelebrationStyle.RedGoal: return Win(0xFFFFFF, 0xE6262F, BurnArt.Trophy, Enter.Slam, null, null, FxSprites.Star);
                case CelebrationStyle.BlueGoal: return Win(0xFFFFFF, 0x2A6BF2, BurnArt.Trophy, Enter.Slam, null, null, FxSprites.Star);
                default: w = Win(0xFFD24A, 0xFF8AC0, BurnArt.Trophy, Enter.Slam, null, null, null, FxSprites.Star); w.Rainbow = true; return w;
            }
        }

        // Draws a win's pictures ahead of time, so the big moment doesn't stutter.
        public static void WarmWin(CelebrationStyle style)
        {
            ResultsScreen.Warm();
            WinPictures(style);
        }

        // The pictures of the win itself.
        public static void WinPictures(CelebrationStyle style)
        {
            _ = WinOf(style);
            _ = BurnArt.GoldCrown;
            _ = FxSprites.Rays;
            if (style == CelebrationStyle.Melody) _ = FxSprites.TrebleClef;
            if (style == CelebrationStyle.PaintBomb) _ = BurnArt.BigSplat;
            if (style == CelebrationStyle.Confetti) _ = BurnArt.Balloon;
            if (style == CelebrationStyle.CheckeredFlag) { _ = BurnArt.RaceCar; _ = BurnArt.RaceWheel; }
            if (style == CelebrationStyle.GaleForce) for (int i = 0; i < BurnArt.TornadoFrames; i++) _ = BurnArt.Tornado(i);
            if (style == CelebrationStyle.AllSeeing) { _ = BurnArt.EyeWhite; _ = BurnArt.EyeIris; _ = BurnArt.EyeSocket; }
            if (style == CelebrationStyle.OniRising) _ = BurnArt.Lantern;
            if (style == CelebrationStyle.SunsetRush) _ = BurnArt.RetroSun;
            if (style == CelebrationStyle.GrandFinale) { _ = BurnArt.Curtain; _ = BurnArt.TrickCard; }
            if (style == CelebrationStyle.FullSteam) _ = BurnArt.BigCog;
            if (style == CelebrationStyle.ThousandCranes) { _ = BurnArt.BigCrane; for (int i = 0; i < BurnArt.CraneFrames; i++) _ = BurnArt.Crane(i); for (int i = 0; i < 4; i++) _ = BurnArt.PaperHill(i); }
            if (style == CelebrationStyle.TakeFlight) { _ = BurnArt.StarCrown; for (int i = 0; i < ThemeArt.WingLayers; i++) _ = BurnArt.Feather(i); }
            if (style == CelebrationStyle.MidnightArrival) _ = BurnArt.TrainFront;
            if (style == CelebrationStyle.BarnDance) { _ = BurnArt.Boot; _ = BurnArt.Guitar; _ = BurnArt.CowboyHat; }
            if (style == CelebrationStyle.StandingOvation) { _ = BurnArt.DrumKit; _ = BurnArt.Electric(0); _ = BurnArt.Electric(1); }
            if (style == CelebrationStyle.GardenParty) for (int i = 0; i < 5; i++) { _ = BurnArt.Stem(i); _ = BurnArt.Bloom(i); }
            if (style == CelebrationStyle.FolkFestival) { _ = BurnArt.Cockerel; for (int i = 3; i < 6; i++) _ = BurnArt.Bloom(i); }
            if (style == CelebrationStyle.ChefsSpecial) { _ = BurnArt.PanTop; for (int i = 0; i < ThemeArt.Foods; i++) _ = BurnArt.Food(i); }
            if (style == CelebrationStyle.SweetVictory) { _ = BurnArt.Lollipop; for (int i = 0; i < 5; i++) _ = BurnArt.Sweet(i); }
            if (style == CelebrationStyle.PharaohRise) { _ = BurnArt.Slab; _ = BurnArt.SlabGlow; _ = BurnArt.Scarab; }
            if (style == CelebrationStyle.DragonRoar) _ = BurnArt.Emerald;
            if (style == CelebrationStyle.DragonRoar) for (int i = 0; i < BurnArt.DragonFrames; i++) _ = BurnArt.EmeraldDragon(i);
            if (style == CelebrationStyle.Supernova) { _ = BurnArt.GasDisc; _ = BurnArt.BlackHole; }
            if (style == CelebrationStyle.FromTheDeep) for (int i = 0; i < ThemeArt.ArmFrames; i++) _ = BurnArt.Tentacle(i);
            if (style == CelebrationStyle.Cloudburst) _ = FxSprites.RainLine;
            if (style == CelebrationStyle.AzureAwakening) _ = BurnArt.VeinWeb;
        }

        // The tune needs longer than the rest.
        private static float LengthOf(CelebrationStyle style) => style == CelebrationStyle.Melody ? 5.2f : 4.1f;

        // Plays a win celebration. `at` is the winner's seat.
        public void Celebrate(Vector2 at, CelebrationStyle style)
        {
            if (Enabled) StartCoroutine(CelebrateRoutine(at, style));
        }

        private static Image Layered(RectTransform root, Sprite sprite, Color color, Vector2 size, Vector2 at)
        {
            var img = UIBuild.Image("Win", root, sprite, color, size, at);
            img.raycastTarget = false;
            return img;
        }

        // The same show on a small tile: silent, fewer bits, and straight to the bang.
        public void PlaySmall(CelebrationStyle style)
        {
            ClearSmall();
            StartCoroutine(CelebrateRoutine(Vector2.zero, style));
        }

        // A burn on a small tile, and what to do once the last spark has gone.
        public void PlaySmallBurn(IReadOnlyList<Card> cards, FxStyle style, System.Action done)
        {
            ClearSmall();
            StartCoroutine(Routine());

            IEnumerator Routine()
            {
                yield return Burn(cards, new Vector2(0f, -60f), 1.02f, style);
                for (float waited = 0f; live.Count > 0 && waited < 0.7f; waited += Time.unscaledDeltaTime) yield return null;
                done();
            }
        }

        // Takes away whatever the last small show left.
        public void ClearSmall()
        {
            StopAllCoroutines();
            foreach (Particle p in live) if (p.Image != null) { p.Image.gameObject.SetActive(false); spare.Push(p); }
            live.Clear();
            foreach (Transform child in Layer) if (child.gameObject.activeSelf) Destroy(child.gameObject);
            small = true;
            frozen = false;
        }

        // Everything stops where it is.
        public void Freeze()
        {
            StopAllCoroutines();
            frozen = true;
        }

        // How far in a small show looks its best, in seconds.
        public static float BestMoment(CelebrationStyle style)
        {
            switch (style)
            {
                case CelebrationStyle.Thunderclap: return 1.65f; // between flashes
                case CelebrationStyle.SmokeBomb: return 1f;
                case CelebrationStyle.Fireworks: return 1.6f;
                default: return 1.9f;
            }
        }

        private RectTransform winRoot;
        public bool Celebrating => winRoot != null; // a win is still playing

        private IEnumerator CelebrateRoutine(Vector2 at, CelebrationStyle style)
        {
            Rect area = Layer.rect;
            bool full = area.height > 800f; // a real table, rather than the small preview
            float k = full ? 1f : 0.58f, hw = area.width * 0.5f, hh = area.height * 0.5f;
            Vector2 middle = new Vector2(0f, full ? 70f : 0f); // the WINS banner's height
            WinLook w = WinOf(style);
            bool ownShow = style == CelebrationStyle.Melody || style == CelebrationStyle.RedGoal || style == CelebrationStyle.BlueGoal || style == CelebrationStyle.WhiteGoal;

            RectTransform root = winRoot = UIBuild.Stretch("Win", Layer);
            StartCoroutine(Lights(root, w, area, middle, LengthOf(style)));

            // 1. A comet leaps from the winner's seat to the middle.
            Sound(Sfx.Whoosh, 0.6f);
            if (!small) Ripple(at, new Color(w.A.r, w.A.g, w.A.b, 0.9f));
            float life = 0f;
            while (!small && life < 0.6f && root != null)
            {
                life += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(life / 0.6f);
                Vector2 bend = (at + middle) * 0.5f + new Vector2(hw * 0.35f, 60f * k), now = Vector2.Lerp(Vector2.Lerp(at, bend, t), Vector2.Lerp(bend, middle, t), t);
                Emit(now, FxSprites.Dot, Vector2.zero, 0.4f, 120f * k, Color.Lerp(w.A, Color.white, 0.5f), Clear(w.B), 0f, 0f, 0f);
                Emit(now, FxSprites.Sparkle, Random.insideUnitCircle * 160f * k, 0.6f, 46f * k, Color.white, Clear(w.A), -120f, 200f, 0f);
                yield return null;
            }
            if (root == null) yield break;

            // 2. Bang: a flash, shock rings, a great burst, and the big pictures crash in.
            Sound(Sfx.Boom, 0.5f);
            Sound(Sfx.Crowd, 0.8f);
            if (full) Buzz();
            Blast(w, middle, 46, 1150f * k, 46f * k);
            StartCoroutine(Shock(root, middle, w.A, hw * 2.4f, 0f));
            StartCoroutine(Shock(root, middle, w.B, hw * 2.9f, 0.12f));
            StartCoroutine(Shock(root, middle, Color.white, hw * 2f, 0.24f));
            StartCoroutine(FlashScreen(root, area, Color.Lerp(w.A, Color.white, 0.6f), 0.4f));

            var heroes = new List<Image>();
            var homes = new List<Vector2>();
            float size = full ? Mathf.Min(390f, hw * 0.46f) : ownShow ? 200f : 290f, aside = Mathf.Min(hw - size * 0.46f, 660f);
            foreach (int side in full || ownShow ? new[] { -1, 1 } : new[] { 0 })
            {
                homes.Add(new Vector2(side * aside, full ? 345f : ownShow ? 60f : 10f));
                if (w.Hero != null) heroes.Add(Layered(root, w.Hero, Clear(w.Tint), Vector2.one * size, homes[homes.Count - 1]));
            }
            StartCoroutine(Heroes(root, w, heroes, homes, size, hh, LengthOf(style) - 1f));
            StartCoroutine(Signature(style, w, root, homes, middle, k, hw, hh, size));
            if (ownShow) StartCoroutine(style == CelebrationStyle.Melody ? PlayMelody(at) : ScoreGoal(at, w.B));

            // 3. Cannons from both bottom corners, and a downpour the width of the table.
            float until = LengthOf(style) - 1.65f, shot = 0f, drop = 0f;
            int round = 0;
            life = 0f;
            while (life < until && root != null)
            {
                life += Time.unscaledDeltaTime;
                if (life >= shot)
                {
                    shot += 0.36f;
                    int side = round++ % 2 == 0 ? -1 : 1;
                    Sound(Sfx.Pop, 0.45f);
                    for (int i = 0; i < 24; i++)
                    {
                        float a = Random.Range(52f, 80f) * Mathf.Deg2Rad, v = Random.Range(650f, 1250f) * (full ? 1f : 0.72f);
                        Bit(w, new Vector2(side * (hw + 10f), -hh), new Vector2(-side * Mathf.Cos(a) * v, Mathf.Sin(a) * v), Random.Range(1.2f, 1.9f), Random.Range(26f, 50f) * Mathf.Max(k, 0.7f), -780f);
                    }
                }
                for (; drop < life; drop += 0.022f)
                    Bit(w, new Vector2(Random.Range(-hw, hw), hh + 30f), new Vector2(Random.Range(-50f, 50f), Random.Range(-320f, -90f) * k), Random.Range(1.5f, 2.3f), Random.Range(22f, 46f) * Mathf.Max(k, 0.7f), -220f);
                yield return null;
            }
            if (root == null) yield break;

            // 4. One last burst to finish.
            Sound(Sfx.Boom, 0.35f);
            StartCoroutine(FlashScreen(root, area, Color.Lerp(w.A, Color.white, 0.5f), 0.25f));
            StartCoroutine(Shock(root, middle, w.A, hw * 2.6f, 0f));
            Blast(w, middle, 40, 1000f * k, 44f * k);
            foreach (Vector2 home in homes) Blast(w, home, 16, 560f * k, 36f * k);
            yield return new WaitForSecondsRealtime(1.05f);
            if (root != null) Destroy(root.gameObject);
        }

        // The table dims and two fans of light turn behind everything.
        private static IEnumerator Lights(RectTransform root, WinLook w, Rect area, Vector2 middle, float length)
        {
            var shade = Layered(root, null, Color.clear, new Vector2(area.width + 600f, area.height + 600f), Vector2.zero);
            float fan = area.size.magnitude * 1.25f, time = 0f;
            var back = Layered(root, FxSprites.Rays, Clear(w.B), Vector2.one * fan, middle);
            var front = Layered(root, FxSprites.Rays, Clear(w.A), Vector2.one * (fan * 0.8f), middle);
            var glow = Layered(root, FxSprites.Dot, Clear(w.A), Vector2.one * (fan * 0.3f), middle); // fills the middle of the fans
            while (root != null)
            {
                time += Time.unscaledDeltaTime;
                float on = Mathf.Clamp01(time / 0.5f) * Mathf.Clamp01((length - time) / 0.5f), boom = Mathf.Exp(-Mathf.Abs(time - 0.75f) * 4f);
                shade.color = new Color(0.01f, 0.01f, 0.03f, 0.66f * on);
                float rays = w.Smoky ? 0f : 1f;
                back.color = new Color(w.B.r, w.B.g, w.B.b, rays * on * (0.42f + 0.35f * boom));
                front.color = new Color(w.A.r, w.A.g, w.A.b, rays * on * (0.34f + 0.45f * boom));
                glow.color = new Color(w.A.r, w.A.g, w.A.b, on * (w.Smoky ? 0.3f : 0.8f));
                back.rectTransform.localEulerAngles = new Vector3(0f, 0f, time * 16f);
                front.rectTransform.localEulerAngles = new Vector3(0f, 0f, 15f - time * 24f);
                back.rectTransform.localScale = Vector3.one * (1f + 0.25f * boom);
                yield return null;
            }
        }

        // One flying bit in the win's own shapes and colours.
        private void Bit(WinLook w, Vector2 at, Vector2 velocity, float life, float size, float gravity)
        {
            if (small) { if (Random.value < 0.6f) return; size *= 1.5f; }
            Sprite sprite = w.Bits[Random.Range(0, w.Bits.Length)];
            Color c = w.Rainbow ? Bright[Random.Range(0, Bright.Length)] : Color.Lerp(w.A, w.B, Random.value);
            if (sprite == FxSprites.Puff) { c.a = 0.6f; size *= 2f; }
            // Paper is thin strips and coins are squashed; just under 1 keeps its shape and fades without shrinking.
            float aspect = sprite == null ? 0.55f : sprite == FxSprites.Coin ? 0.6f : 0.99f;
            Emit(at, sprite, velocity, life, sprite == null ? size * 0.6f : size, c, Clear(c), gravity, Random.Range(-420f, 420f), 40f, aspect);
        }

        private void Blast(WinLook w, Vector2 at, int count, float speed, float size)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (i + Random.value) / count * Mathf.PI * 2f;
                Bit(w, at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * Random.Range(0.35f, 1f), Random.Range(0.9f, 1.5f), size * Random.Range(0.7f, 1.3f), -320f);
            }
        }

        // A thick ring racing outwards.
        private static IEnumerator Shock(RectTransform root, Vector2 at, Color c, float to, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            if (root == null) yield break;
            var ring = Layered(root, FxSprites.Ring, c, Vector2.one * to, at);
            yield return Tween.Run(0.75f, t =>
            {
                if (ring == null) return;
                ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.04f, 1f, t);
                ring.color = new Color(c.r, c.g, c.b, 0.85f * (1f - t) * (1f - t));
            });
            if (ring != null) Destroy(ring.gameObject);
        }

        // A single soft flash over everything (never a strobe).
        private static IEnumerator FlashScreen(RectTransform root, Rect area, Color c, float strength)
        {
            var flash = Layered(root, null, Clear(c), new Vector2(area.width + 600f, area.height + 600f), Vector2.zero);
            yield return Tween.Run(0.5f, t => { if (flash != null) flash.color = new Color(c.r, c.g, c.b, strength * (1f - t)); }, e => e);
            if (flash != null) Destroy(flash.gameObject);
        }

        // The big pictures: in with a crash, a proud wobble, then out with the last burst.
        private static IEnumerator Heroes(RectTransform root, WinLook w, List<Image> heroes, List<Vector2> homes, float size, float hh, float length)
        {
            float time = 0f;
            while (time < length && root != null)
            {
                time += Time.unscaledDeltaTime;
                float come = Mathf.Clamp01(time / 0.38f), go = Mathf.Clamp01((time - length + 0.3f) / 0.3f);
                float squash = time > 0.38f ? 0.16f * Mathf.Exp(-(time - 0.38f) * 5f) * Mathf.Sin(time * 34f) : 0f;
                for (int i = 0; i < heroes.Count; i++)
                {
                    float face = homes[i].x > 1f ? -1f : 1f, bob = Mathf.Sin(time * 5f + i * 1.3f), scale = 1f, turn = bob * 5f * face;
                    Vector2 off = new Vector2(0f, Mathf.Abs(bob) * size * 0.05f);
                    if (w.How == Enter.Slam) { off.y += (1f - come * come) * hh * 1.6f; scale = Mathf.Lerp(1.5f, 1f, come); }
                    else if (w.How == Enter.Side) off.x -= face * (1f - UIMotion.BackOut(come)) * size * 2.4f;
                    else { scale = UIMotion.BackOut(come); turn += (1f - come) * 420f; }
                    var rt = heroes[i].rectTransform;
                    rt.anchoredPosition = homes[i] + off;
                    rt.localEulerAngles = new Vector3(0f, 0f, turn);
                    rt.localScale = new Vector3(face * (scale + squash + 0.5f * go), scale - squash + 0.5f * go, 1f);
                    heroes[i].color = new Color(w.Tint.r, w.Tint.g, w.Tint.b, Mathf.Clamp01(come * 3f) * (1f - go));
                }
                yield return null;
            }
            foreach (var hero in heroes) if (hero != null) hero.gameObject.SetActive(false);
        }

        // Eyes slide in from every edge and open, look all about, then every one of them turns and stares straight out at the players.
        private IEnumerator AllSeeing(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            Sound(Sfx.Dread, 0.5f);
            var eyes = new List<(RectTransform group, RectTransform iris, Image glow, Vector2 home, Vector2 from, float delay, float size, Vector2 look, float nextLook)>();
            int cols = k < 1f ? 4 : 7, rows = k < 1f ? 3 : 4;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    Vector2 home = new Vector2((c + 0.5f) / cols * 2f - 1f, (r + 0.5f) / rows * 2f - 1f) * new Vector2(hw * 0.92f, hh * 0.86f)
                                   + Random.insideUnitCircle * new Vector2(hw / cols * 0.6f, hh / rows * 0.5f);
                    if (Mathf.Abs(home.y - middle.y) < 130f * k && Mathf.Abs(home.x) < hw * 0.55f) home.y += (home.y >= middle.y ? 1f : -1f) * 150f * k; // keep clear of the banner
                    Vector2 way = home - middle;
                    if (way.sqrMagnitude < 1f) way = Vector2.up;
                    float size = Random.Range(110f, 210f) * k * (0.8f + 0.4f * way.magnitude / hw);
                    var group = UIBuild.Rect("Eye", root, Vector2.one * size, home);
                    var glow = UIBuild.Image("Glow", group, FxSprites.Dot, Color.clear, Vector2.one * size * 1.2f, Vector2.zero);
                    UIBuild.Image("White", group, BurnArt.EyeWhite, Color.white, Vector2.one * size, Vector2.zero);
                    var iris = UIBuild.Image("Iris", group, BurnArt.EyeIris, Color.white, Vector2.one * size * 0.4f, Vector2.zero).rectTransform;
                    UIBuild.Image("Socket", group, BurnArt.EyeSocket, Color.white, Vector2.one * size, Vector2.zero);
                    foreach (var img in group.GetComponentsInChildren<Image>()) img.raycastTarget = false;
                    group.localScale = new Vector3(1f, 0.02f, 1f);
                    eyes.Add((group, iris, glow, home, home + way.normalized * (hw + size), Random.Range(0f, 0.55f), size, Vector2.zero, 0f));
                }

            float time = 0f;
            bool stared = false;
            const float stare = 1.7f, end = 2.95f;
            while (root != null && time < end)
            {
                time += Time.unscaledDeltaTime;
                if (!stared && time >= stare)
                {
                    stared = true;
                    Sound(Sfx.Boom, 0.3f);
                    Buzz();
                }
                for (int i = 0; i < eyes.Count; i++)
                {
                    var e = eyes[i];
                    float come = Mathf.Clamp01((time - e.delay) / 0.55f), slide = 1f - Mathf.Pow(1f - come, 3f);
                    e.group.anchoredPosition = Vector2.LerpUnclamped(e.from, e.home, slide) + new Vector2(0f, Mathf.Sin(time * 1.6f + i) * 4f * k);
                    float open = Mathf.Clamp01((time - e.delay - 0.35f) / 0.25f), shut = Mathf.Clamp01((time - end + 0.25f) / 0.25f);
                    float blink = time > e.delay + 0.9f && time < stare && Mathf.Repeat(time * 0.7f + i * 0.37f, 1f) < 0.06f ? 0.1f : 1f;
                    e.group.localScale = new Vector3(1f, Mathf.Max(0.02f, UIMotion.BackOut(open) * blink * (1f - shut)), 1f);
                    // Darting about, then every iris snaps to the middle and the pupils swell.
                    if (time < stare)
                    {
                        if (time >= e.nextLook) { e.look = Random.insideUnitCircle * new Vector2(0.24f, 0.07f) * e.size; e.nextLook = time + Random.Range(0.18f, 0.45f); }
                        e.iris.anchoredPosition = Vector2.Lerp(e.iris.anchoredPosition, e.look, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 22f));
                    }
                    else
                    {
                        float s = Mathf.Clamp01((time - stare) / 0.12f);
                        e.iris.anchoredPosition = Vector2.Lerp(e.iris.anchoredPosition, Vector2.zero, s);
                        e.iris.localScale = Vector3.one * (1f + 0.22f * s + 0.05f * Mathf.Sin(time * 9f));
                        e.glow.color = new Color(1f, 0.1f, 0.08f, 0.3f * s * (1f - shut) * (0.75f + 0.25f * Mathf.Sin(time * 7f + i)));
                    }
                    eyes[i] = e;
                }
                yield return null;
            }
            foreach (var e in eyes) if (e.group != null) Destroy(e.group.gameObject);
        }

        // What makes each win its own: dragon fire, rockets, lightning, paint on the glass...
        private IEnumerator Signature(CelebrationStyle style, WinLook w, RectTransform root, List<Vector2> homes, Vector2 middle, float k, float hw, float hh, float size)
        {
            yield return new WaitForSecondsRealtime(0.3f);
            const float last = 2.3f;
            float time = 0f;
            bool Going() { time += Time.unscaledDeltaTime; return root != null && time < last; }
            var tick = new WaitForSecondsRealtime(0.03f);
            float begun = Time.unscaledTime;
            bool Still() { time = Time.unscaledTime - begun; return root != null && time < last; } // for loops that wait between steps
            switch (style)
            {
                case CelebrationStyle.Fireworks:
                    for (int i = 0; i < 10 && root != null; i++)
                    {
                        StartCoroutine(RocketUp(new Vector2(Random.Range(-0.85f, 0.85f) * hw, -hh), new Vector2(Random.Range(-0.85f, 0.85f) * hw, Random.Range(0.15f, 0.85f) * hh), Bright[i % Bright.Length], k));
                        yield return new WaitForSecondsRealtime(i > 5 ? 0.1f : 0.24f);
                    }
                    break;

                case CelebrationStyle.CoinShower: // the chests erupt
                    while (Still())
                    {
                        foreach (Vector2 home in homes)
                            Emit(home + new Vector2(Random.Range(-0.25f, 0.25f), 0.05f) * size, FxSprites.Coin, new Vector2(Random.Range(-260f, 260f) * k, Random.Range(420f, 820f) * k), 1.5f, Random.Range(34f, 58f) * k,
                                w.A, Clear(w.B), -1100f * k, Random.Range(-300f, 300f), 0f, 0.6f);
                        if (Random.value < 0.15f) Note(12 + Random.Range(0, 3) * 4, 0.2f);
                        yield return tick;
                    }
                    break;

                case CelebrationStyle.Firestorm: // the dragons breathe fire, and the floor is alight
                    Sound(Sfx.Roar, 0.6f);
                    while (Still())
                    {
                        foreach (Vector2 home in homes)
                            for (int i = 0; i < 2; i++)
                            {
                                float face = home.x > 1f ? -1f : 1f;
                                Emit(home + new Vector2(face * size * 0.40f, -size * 0.02f), FxSprites.Dot, new Vector2(face * Random.Range(600f, 1000f), Random.Range(-120f, 60f)) * k, 0.65f, Random.Range(90f, 170f) * k,
                                    new Color(1f, 0.85f, 0.35f, 0.95f), new Color(0.9f, 0.15f, 0.02f, 0f), 60f, 0f, 200f);
                            }
                        for (int i = 0; i < 2; i++)
                            Emit(new Vector2(Random.Range(-hw, hw), -hh), FxSprites.Dot, new Vector2(0f, Random.Range(260f, 620f) * k), 0.9f, Random.Range(80f, 170f) * k, new Color(1f, 0.6f, 0.15f, 0.8f), new Color(0.8f, 0.1f, 0f, 0f), 0f, 0f, 120f);
                        yield return tick;
                    }
                    break;

                case CelebrationStyle.Thunderclap:
                    for (int i = 0; i < 7 && root != null; i++)
                    {
                        int count = i == 6 ? 5 : i % 3 == 2 ? 2 : 1; // it finishes with five at once
                        for (int b = 0; b < count; b++)
                        {
                            float x = count == 5 ? Mathf.Lerp(-0.85f, 0.85f, b / 4f) * hw : homes.Count > 1 && i % 3 < 2 ? homes[i % 3].x + Random.Range(-60f, 60f) : Random.Range(-0.8f, 0.8f) * hw;
                            StartCoroutine(StrikeDown(root, new Vector2(x + Random.Range(-0.12f, 0.12f) * hw, hh + 20f), new Vector2(x, -hh * Random.Range(0.62f, 0.92f)), w.B, k));
                        }
                        StartCoroutine(FlashScreen(root, Layer.rect, new Color(0.75f, 0.88f, 1f), count == 5 ? 0.5f : 0.22f));
                        Sound(Sfx.Thunder, count == 5 ? 0.7f : 0.4f);
                        yield return new WaitForSecondsRealtime(i == 5 ? 0.6f : 0.36f);
                    }
                    break;

                case CelebrationStyle.PaintBomb: // great splats hit the glass and slide down it
                    for (int i = 0; i < 9 && root != null; i++)
                    {
                        Color c = Bright[i % Bright.Length];
                        Vector2 hit = new Vector2(Random.Range(-0.85f, 0.85f) * hw, Random.Range(-0.7f, 0.85f) * hh);
                        var splat = Layered(root, BurnArt.BigSplat, c, Vector2.one * Random.Range(280f, 460f) * k, hit);
                        splat.rectTransform.localEulerAngles = new Vector3(0f, 0f, Random.Range(-25f, 25f));
                        Sound(Sfx.Pop, 0.6f);
                        Spray(hit, FxSprites.Splat, c, 10, 520f * k, 40f * k, 0.7f, -600f);
                        StartCoroutine(Tween.Run(1.5f, t =>
                        {
                            if (splat == null) return;
                            splat.rectTransform.localScale = Vector3.one * UIMotion.BackOut(Mathf.Clamp01(t * 9f));
                            splat.rectTransform.anchoredPosition = hit - new Vector2(0f, 130f * k * t * t);
                            splat.color = new Color(c.r, c.g, c.b, Mathf.Clamp01((1f - t) * 3f));
                        }, e => e));
                        yield return new WaitForSecondsRealtime(0.2f);
                    }
                    break;

                case CelebrationStyle.NeonSurge: // laser beams wheel round behind the banner
                {
                    var beams = new List<Image>();
                    for (int i = 0; i < 10; i++)
                    {
                        var beam = Layered(root, null, Color.clear, new Vector2(hw * 2.6f, 9f * k), middle);
                        beam.rectTransform.pivot = new Vector2(0f, 0.5f);
                        beams.Add(beam);
                    }
                    Sound(Sfx.Laser, 0.5f);
                    while (Going())
                    {
                        float on = Mathf.Clamp01(time * 5f) * Mathf.Clamp01((last - time) * 4f);
                        for (int i = 0; i < beams.Count; i++)
                        {
                            Color c = i % 2 == 0 ? w.A : w.B;
                            beams[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, i * 36f + (i % 2 == 0 ? 75f : -75f) * time);
                            beams[i].rectTransform.localScale = new Vector3(on, 0.7f + 0.5f * Mathf.Sin(time * 18f + i), 1f);
                            beams[i].color = new Color(c.r, c.g, c.b, on * 0.75f);
                        }
                        yield return null;
                    }
                    foreach (var beam in beams) if (beam != null) Destroy(beam.gameObject);
                    break;
                }

                case CelebrationStyle.PearlTide: // three rows of waves roll through along the bottom
                {
                    var waves = new List<Image>();
                    float each = 420f * k, step = each * 0.7f;
                    int across = Mathf.CeilToInt(hw * 2f / step) + 3;
                    for (int n = 0; n < across * 3; n++)
                    {
                        float tone = 0.65f + 0.175f * (n / across); // the far rows are darker
                        waves.Add(Layered(root, BurnArt.Wave, new Color(tone, tone, tone), Vector2.one * each, new Vector2(0f, -hh * 3f)));
                    }
                    Sound(Sfx.Splash, 0.7f);
                    while (Going())
                    {
                        float up = Mathf.Sin(time / last * Mathf.PI);
                        for (int n = 0; n < waves.Count; n++)
                        {
                            int row = n / across;
                            float x = Mathf.Repeat(n % across * step + time * (260f + row * 130f) * k, across * step) - hw - each;
                            waves[n].rectTransform.anchoredPosition = new Vector2(x, -hh - each * 0.6f + up * each * (1.15f - row * 0.28f) + Mathf.Sin(time * 5f + n) * 12f);
                        }
                        if (Random.value < 0.6f) Emit(new Vector2(Random.Range(-hw, hw), -hh + up * each * 0.6f), FxSprites.Dot, new Vector2(Random.Range(-60f, 60f), Random.Range(240f, 620f) * k), 0.9f, Random.Range(16f, 34f) * k, Color.white, Clear(w.B), -800f, 0f, 0f);
                        yield return null;
                    }
                    foreach (var wave in waves) if (wave != null) Destroy(wave.gameObject);
                    break;
                }

                case CelebrationStyle.HealingBloom: // ribbons of leaves spiral out
                case CelebrationStyle.Starburst:    // or of stars
                    while (Still())
                    {
                        for (int arm = 0; arm < 4; arm++)
                        {
                            float a = time * 5f + arm * Mathf.PI * 0.5f, r = (0.12f + 0.5f * time / last) * hw;
                            Emit(middle + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.62f), w.Bits[0], new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * 140f * k, 1f, Random.Range(40f, 66f) * k,
                                Color.Lerp(w.A, w.B, Random.value), Clear(w.B), 60f, 200f, 0f, 0.99f);
                        }
                        yield return tick;
                    }
                    break;

                case CelebrationStyle.SmokeBomb: // the bomb goes off: a ring of thick smoke bursts out, then it pours in from every side
                {
                    Sound(Sfx.Boom, 0.4f);
                    Color thick = new Color(0.42f, 0.40f, 0.50f, 0.9f), pale = new Color(0.78f, 0.76f, 0.86f, 0.75f);
                    for (int i = 0; i < 34; i++)
                    {
                        float a = (i + Random.value) / 34f * Mathf.PI * 2f;
                        Emit(middle, FxSprites.Puff, new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.7f) * Random.Range(420f, 1000f) * k, Random.Range(1.6f, 2.4f), Random.Range(260f, 480f) * k,
                            i % 3 == 0 ? pale : thick, new Color(0.3f, 0.28f, 0.36f, 0f), 30f, 25f, 40f);
                    }
                    while (Still())
                    {
                        Emit(new Vector2(Random.Range(-hw, hw), -hh - 80f * k), FxSprites.Puff, new Vector2(Random.Range(-60f, 60f), Random.Range(260f, 520f)) * k, 2f, Random.Range(300f, 520f) * k,
                            Random.value < 0.5f ? thick : pale, new Color(0.3f, 0.28f, 0.36f, 0f), 60f, 20f, 50f);
                        foreach (int side in new[] { -1, 1 })
                            Emit(new Vector2(side * (hw + 60f * k), Random.Range(-hh, hh * 0.6f)), FxSprites.Puff, new Vector2(-side * Random.Range(300f, 700f), Random.Range(-40f, 80f)) * k, 1.6f, Random.Range(280f, 460f) * k,
                                thick, new Color(0.3f, 0.28f, 0.36f, 0f), 20f, 30f, 40f);
                        Emit(middle + Random.insideUnitCircle * hw * 0.5f, FxSprites.Puff, Random.insideUnitCircle * 120f * k, 1.2f, Random.Range(200f, 360f) * k,
                            new Color(0.2f, 0.19f, 0.26f, 0.8f), new Color(0.2f, 0.19f, 0.26f, 0f), 10f, 40f, 30f);
                        yield return new WaitForSecondsRealtime(0.045f);
                    }
                    break;
                }

                case CelebrationStyle.AllSeeing:
                    yield return AllSeeing(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.SunsetRush:
                    yield return SunsetSignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.VaporDream:
                    yield return VaporSignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.OniRising:
                    yield return OniSignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.ThousandCranes:
                    yield return CraneSignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.BarnDance: case CelebrationStyle.StandingOvation: case CelebrationStyle.GardenParty: case CelebrationStyle.FolkFestival: case CelebrationStyle.ChefsSpecial:
                    yield return PopUpSignature(style, root, k, hw, hh);
                    break;

                case CelebrationStyle.MidnightArrival:
                    yield return TrainSignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.TakeFlight:
                    yield return WingSignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.SweetVictory:
                    yield return CandySignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.PharaohRise:
                    yield return PharaohSignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.DragonRoar:
                    yield return DragonSignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.Supernova:
                    yield return HoleSignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.FromTheDeep:
                    yield return KrakenSignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.GrandFinale:
                    yield return MagicSignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.FullSteam:
                    yield return CogSignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.Cloudburst:
                    yield return RainSignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.AzureAwakening:
                    yield return VeinSignature(root, middle, k, hw, hh);
                    break;

                case CelebrationStyle.ToxicBloom:
                    while (Still())
                    {
                        foreach (int side in new[] { -1, 1 })
                            Emit(new Vector2(side * hw, Random.Range(-hh, hh * 0.3f)), FxSprites.Puff, new Vector2(-side * Random.Range(260f, 620f), Random.Range(20f, 120f)) * k, 1.4f, Random.Range(240f, 420f) * k,
                                new Color(w.B.r, w.B.g, w.B.b, 0.5f), Clear(w.B), 20f, 30f, 30f);
                        Emit(new Vector2(Random.Range(-hw, hw), Random.Range(-hh, hh)), FxSprites.Sparkle, Vector2.zero, 0.7f, Random.Range(40f, 90f) * k, Color.white, Clear(w.A), 0f, 140f, 0f);
                        yield return new WaitForSecondsRealtime(0.05f);
                    }
                    break;

                case CelebrationStyle.CheckeredFlag: // it races past
                case CelebrationStyle.GaleForce:
                case CelebrationStyle.Blizzard:
                {
                    bool snow = style == CelebrationStyle.Blizzard;
                    Sound(Sfx.Whoosh, 0.6f);
                    if (style == CelebrationStyle.CheckeredFlag) StartCoroutine(RacePast(root, hw, hh, k, Still));
                    if (style == CelebrationStyle.GaleForce) StartCoroutine(Twisters(root, homes, size, hw, hh, k, Still));
                    while (Still())
                    {
                        for (int i = 0; i < 2; i++)
                            Emit(new Vector2(-hw - 60f, Random.Range(-hh, hh)), snow ? FxSprites.Snowflake : FxSprites.Streak, new Vector2(Random.Range(1500f, 2400f) * k, snow ? Random.Range(-260f, 0f) : 0f), 1f,
                                (snow ? Random.Range(40f, 96f) : Random.Range(160f, 300f)) * k, Random.value < 0.5f ? w.A : w.B, Clear(w.B), 0f, snow ? 300f : 0f, 0f, 0.99f);
                        yield return tick;
                    }
                    break;
                }

                case CelebrationStyle.Hoedown: // dust off the floor
                    Sound(Sfx.Boing, 0.6f);
                    while (Still())
                    {
                        Emit(new Vector2(Random.Range(-hw, hw), -hh), FxSprites.Puff, new Vector2(Random.Range(-120f, 120f), Random.Range(120f, 320f)) * k, 1.3f, Random.Range(200f, 360f) * k, new Color(0.85f, 0.62f, 0.38f, 0.55f), new Color(0.6f, 0.4f, 0.22f, 0f), 0f, 20f, 20f);
                        yield return new WaitForSecondsRealtime(0.05f);
                    }
                    break;

                case CelebrationStyle.Confetti: // balloons go up
                case CelebrationStyle.Bubbles:  // or giant bubbles
                {
                    bool balloon = style == CelebrationStyle.Confetti;
                    for (int i = 0; i < 14 && root != null; i++)
                    {
                        float big = Random.Range(120f, 230f) * k, x = Random.Range(-0.95f, 0.95f) * hw, sway = Random.Range(0f, 6f);
                        var b = Layered(root, balloon ? BurnArt.Balloon : BurnArt.BubbleBall, balloon ? Bright[i % Bright.Length] : Color.white, Vector2.one * big, new Vector2(x, -hh - big));
                        StartCoroutine(Tween.Run(1.7f, t =>
                        {
                            if (b == null) return;
                            b.rectTransform.anchoredPosition = new Vector2(x + Mathf.Sin(t * 7f + sway) * 34f * k, Mathf.Lerp(-hh - big, hh + big, t));
                            if (t >= 1f) Destroy(b.gameObject);
                        }, e => e));
                        yield return new WaitForSecondsRealtime(0.1f);
                    }
                    break;
                }
            }
        }

        // A rocket climbs on a trail of sparks and bursts in two rings.
        private IEnumerator RocketUp(Vector2 from, Vector2 to, Color c, float k)
        {
            float t = 0f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.42f);
                Emit(Vector2.Lerp(from, to, 1f - (1f - t) * (1f - t)), FxSprites.Dot, new Vector2(Random.Range(-30f, 30f), -120f), 0.4f, 30f * k, new Color(1f, 0.9f, 0.6f), new Color(1f, 0.4f, 0.1f, 0f), -100f, 0f, 0f);
                yield return null;
            }
            Sound(Sfx.Boom, 0.22f);
            Ripple(to, new Color(c.r, c.g, c.b, 0.8f));
            Emit(to, FxSprites.Dot, Vector2.zero, 0.3f, 420f * k, new Color(1f, 1f, 1f, 0.8f), Clear(c), 0f, 0f, 0f);
            for (int i = 0; i < 40; i++)
            {
                bool outer = i % 2 == 0;
                float a = i / 40f * Mathf.PI * 2f, speed = (outer ? 520f : 290f) * k * Random.Range(0.9f, 1.1f);
                Emit(to, outer ? FxSprites.Dot : FxSprites.Sparkle, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed, Random.Range(0.9f, 1.3f), (outer ? 26f : 40f) * k, Color.Lerp(c, Color.white, outer ? 0.2f : 0.6f), Clear(c), -200f, 0f, 0f);
            }
        }

        // One fork of lightning: it flickers through three shapes and throws sparks where it lands.
        private IEnumerator StrikeDown(RectTransform root, Vector2 from, Vector2 foot, Color glow, float k)
        {
            var bolt = BoltLine.Create(root, glow);
            Spray(foot, FxSprites.Shard, glow, 14, 620f * k, 44f * k, 0.5f);
            Emit(foot, FxSprites.Dot, Vector2.zero, 0.35f, 420f * k, new Color(0.85f, 0.95f, 1f, 0.9f), Clear(glow), 0f, 0f, 0f);
            for (int shape = 0; shape < 3 && bolt != null; shape++)
            {
                bolt.Strike(from, foot, 17f * k * (1f - 0.2f * shape), 0.13f, 5);
                for (float t = 0f; t < 0.11f && bolt != null; t += Time.unscaledDeltaTime)
                {
                    bolt.color = new Color(1f, 1f, 1f, 1f - t / 0.11f * (shape == 2 ? 1f : 0.55f));
                    yield return null;
                }
            }
            if (bolt != null) Destroy(bolt.gameObject);
        }
    }
}
