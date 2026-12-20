using System.Collections;
using System.Collections.Generic;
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
                case CelebrationStyle.SmokeBomb: return Win(0xD9D6FF, 0x6A5FC0, BurnArt.Moon, Enter.Pop, FxSprites.Puff, FxSprites.Sparkle, FxSprites.Star);
                case CelebrationStyle.GaleForce: w = Win(0xE4FFFB, 0x4FE0D2, BurnArt.Vortex, Enter.Side, FxSprites.Leaf, FxSprites.Streak); w.Tint = Rgb(0xBDF5EE); return w;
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
            _ = WinOf(style);
            _ = BurnArt.GoldCrown;
            _ = FxSprites.Rays;
            if (style == CelebrationStyle.PaintBomb) _ = BurnArt.BigSplat;
            if (style == CelebrationStyle.Confetti) _ = BurnArt.Balloon;
            if (style == CelebrationStyle.Thunderclap) _ = BurnArt.Bolt;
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

        private IEnumerator CelebrateRoutine(Vector2 at, CelebrationStyle style)
        {
            Rect area = Layer.rect;
            bool full = area.height > 800f; // a real table, rather than the small preview
            float k = full ? 1f : 0.58f, hw = area.width * 0.5f, hh = area.height * 0.5f;
            Vector2 middle = new Vector2(0f, full ? 70f : 0f); // the WINS banner's height
            WinLook w = WinOf(style);
            bool ownShow = style == CelebrationStyle.Melody || style == CelebrationStyle.RedGoal || style == CelebrationStyle.BlueGoal;

            RectTransform root = UIBuild.Stretch("Win", Layer);
            StartCoroutine(Lights(root, w, area, middle, LengthOf(style)));

            // 1. A comet leaps from the winner's seat to the middle.
            AudioManager.Play(Sfx.Whoosh, 0.6f);
            Ripple(at, new Color(w.A.r, w.A.g, w.A.b, 0.9f));
            float life = 0f;
            while (life < 0.6f && root != null)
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
            AudioManager.Play(Sfx.Boom, 0.5f);
            AudioManager.Play(Sfx.Crowd, 0.8f);
            if (full) Haptics.Buzz();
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
                heroes.Add(Layered(root, w.Hero, Clear(w.Tint), Vector2.one * size, homes[homes.Count - 1]));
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
                    AudioManager.Play(Sfx.Pop, 0.45f);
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
            AudioManager.Play(Sfx.Boom, 0.35f);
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
                back.color = new Color(w.B.r, w.B.g, w.B.b, on * (0.42f + 0.35f * boom));
                front.color = new Color(w.A.r, w.A.g, w.A.b, on * (0.34f + 0.45f * boom));
                glow.color = new Color(w.A.r, w.A.g, w.A.b, on * 0.8f);
                back.rectTransform.localEulerAngles = new Vector3(0f, 0f, time * 16f);
                front.rectTransform.localEulerAngles = new Vector3(0f, 0f, 15f - time * 24f);
                back.rectTransform.localScale = Vector3.one * (1f + 0.25f * boom);
                yield return null;
            }
        }

        // One flying bit in the win's own shapes and colours.
        private void Bit(WinLook w, Vector2 at, Vector2 velocity, float life, float size, float gravity)
        {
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
                        if (Random.value < 0.15f) AudioManager.PlayNote(12 + Random.Range(0, 3) * 4, 0.2f);
                        yield return tick;
                    }
                    break;

                case CelebrationStyle.Firestorm: // the dragons breathe fire, and the floor is alight
                    AudioManager.Play(Sfx.Roar, 0.6f);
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
                        float tall = hh * 1.5f, x = homes.Count > 1 && i % 3 < 2 ? homes[i % 3].x + Random.Range(-60f, 60f) : Random.Range(-0.8f, 0.8f) * hw;
                        var bolt = Layered(root, BurnArt.Bolt, Color.white, new Vector2(tall * 0.42f, tall), new Vector2(x, hh - tall * 0.5f - size * 0.35f));
                        Vector2 foot = new Vector2(x, hh - tall - size * 0.3f);
                        AudioManager.Play(Sfx.Thunder, 0.4f);
                        Spray(foot, FxSprites.Shard, w.B, 14, 620f * k, 44f * k, 0.5f);
                        Emit(foot, FxSprites.Dot, Vector2.zero, 0.3f, 380f * k, new Color(0.85f, 0.95f, 1f, 0.8f), Clear(w.B), 0f, 0f, 0f);
                        StartCoroutine(Tween.Run(0.32f, t =>
                        {
                            if (bolt == null) return;
                            bolt.color = new Color(1f, 1f, 1f - 0.3f * t, 1f - t * t);
                            if (t >= 1f) Destroy(bolt.gameObject);
                        }, e => e));
                        yield return new WaitForSecondsRealtime(0.34f);
                    }
                    break;

                case CelebrationStyle.PaintBomb: // great splats hit the glass and slide down it
                    for (int i = 0; i < 9 && root != null; i++)
                    {
                        Color c = Bright[i % Bright.Length];
                        Vector2 hit = new Vector2(Random.Range(-0.85f, 0.85f) * hw, Random.Range(-0.7f, 0.85f) * hh);
                        var splat = Layered(root, BurnArt.BigSplat, c, Vector2.one * Random.Range(280f, 460f) * k, hit);
                        splat.rectTransform.localEulerAngles = new Vector3(0f, 0f, Random.Range(-25f, 25f));
                        AudioManager.Play(Sfx.Pop, 0.6f);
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
                    AudioManager.Play(Sfx.Laser, 0.5f);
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
                    AudioManager.Play(Sfx.Splash, 0.7f);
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

                case CelebrationStyle.SmokeBomb: // smoke rolls in from both sides, glinting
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
                    AudioManager.Play(Sfx.Whoosh, 0.6f);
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
                    AudioManager.Play(Sfx.Boing, 0.6f);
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
            AudioManager.Play(Sfx.Boom, 0.22f);
            Ripple(to, new Color(c.r, c.g, c.b, 0.8f));
            Emit(to, FxSprites.Dot, Vector2.zero, 0.3f, 420f * k, new Color(1f, 1f, 1f, 0.8f), Clear(c), 0f, 0f, 0f);
            for (int i = 0; i < 40; i++)
            {
                bool outer = i % 2 == 0;
                float a = i / 40f * Mathf.PI * 2f, speed = (outer ? 520f : 290f) * k * Random.Range(0.9f, 1.1f);
                Emit(to, outer ? FxSprites.Dot : FxSprites.Sparkle, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed, Random.Range(0.9f, 1.3f), (outer ? 26f : 40f) * k, Color.Lerp(c, Color.white, outer ? 0.2f : 0.6f), Clear(c), -200f, 0f, 0f);
            }
        }
    }
}
