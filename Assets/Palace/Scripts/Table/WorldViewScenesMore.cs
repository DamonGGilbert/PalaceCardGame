using System;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // What lives in the second ten worlds, from the back to the front.
    public sealed partial class WorldView
    {
        private void BuildMore()
        {
            switch (World)
            {
                case TableWorld.Candy: BuildCandy(); break;
                case TableWorld.Clock: BuildClock(); break;
                case TableWorld.Drive: BuildDrive(); break;
                case TableWorld.Frost: BuildFrost(); break;
                case TableWorld.Fire: BuildFire(); break;
                case TableWorld.Carnival: BuildCarnival(); break;
                case TableWorld.Storm: BuildStorm(); break;
                case TableWorld.Lotus: BuildLotus(); break;
                case TableWorld.Pirate: BuildPirate(); break;
                case TableWorld.Haunt: BuildHaunt(); break;
                default: BuildSky(); break;
            }
        }

        // Turns a piece for ever (degrees a second), a little faster when the pile burns.
        private void Turning(RectTransform rt, float speed, float start = 0f)
        {
            float extra = 0f, last = 0f;
            moves.Add(t =>
            {
                extra += stir * speed * 3f * Mathf.Clamp(t - last, 0f, 0.05f);
                last = t;
                rt.localEulerAngles = new Vector3(0f, 0f, start + t * speed + extra);
            });
        }

        // Lollipops sway at the corners, gobstoppers float round the pile, and sprinkles fall.
        private void BuildCandy()
        {
            Color[] sweets = { Hex(0xFF4C98), Hex(0x3CC8B4), Hex(0xFFB52E), Hex(0x8A6AF0) };
            Mist(3, Hex(0xFFB8DC, 0.16f), 60f, 160f, 560f);
            for (int i = 0; i < 12; i++) // the ring of sweets
            {
                int kind = i % 4;
                float start = i * Mathf.PI * 2f / 12f, size = i % 2 == 0 ? 78f : 64f;
                Color one = sweets[kind];
                var ball = i % 2 == 0 ? Pic("gob" + kind, 160, (p, px) => ThemeArt.Gobstopper(p, px, one, ThemeArt.C(0xFFF6FA)), size, Vector2.zero)
                    : Pic("wrapped" + kind, 160, (p, px) => ThemeArt.Sweet(p, px, one), size * 1.35f, Vector2.zero);
                var rt = ball.rectTransform;
                moves.Add(t =>
                {
                    float a = start + t * 0.1f, near = 0.5f - 0.5f * Mathf.Sin(a);
                    rt.anchoredPosition = new Vector2(Mathf.Cos(a) * 590f, 25f + Mathf.Sin(a) * 250f + Mathf.Sin(t * 1.3f + start * 3f) * 12f + 34f * stir);
                    rt.localScale = Vector3.one * (0.75f + 0.45f * near);
                    rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.7f + start) * 30f);
                });
            }
            for (int i = 0; i < 8; i++)
            {
                if (i == 7) continue; // the turn text sits here
                float side = i % 2 == 0 ? -1f : 1f, size = new[] { 520f, 430f, 350f, 280f }[i / 2], phase = i * 1.1f;
                int kind = (i * 3 + i / 2) % 4;
                Color one = sweets[kind];
                var at = new Vector2(side * new[] { 1050f, 840f, 1210f, 660f }[i / 2], new[] { -640f, -700f, -420f, -690f }[i / 2]);
                if (i == 1) at.x = 1150f;
                if (i == 3) { at = new Vector2(1000f, -400f); size = 300f; }
                var pop = Pic("lolly" + kind, 320, (p, px) => ThemeArt.Lollipop(p, px, 0f, one, ThemeArt.C(0xFFF4F8)), size, at).rectTransform;
                pop.pivot = new Vector2(0.5f, 0.03f);
                pop.anchoredPosition = at;
                moves.Add(t => pop.localEulerAngles = new Vector3(0f, 0f, side * -4f + Mathf.Sin(t * 0.8f + phase) * 4f + stir * 9f * Mathf.Sin(stir * 14f)));
            }
            Motes(42, FxSprites.Streak, () => Color.Lerp(sweets[rng.Next(4)], Color.white, 0.25f), 26f, 40f, new Vector2(-6f, -58f), 20f, 0f, true); // sprinkles
            Twinkles(14, Hex(0xFFFFFF, 0.9f), 18f, 40f, Spot);
        }

        // Wheels turn at the edges round a great clock that keeps the real time.
        private void BuildClock()
        {
            // where, how big, how many teeth, how fast
            var wheels = new[]
            {
                new Vector4(-1010f, 330f, 620f, 24f), new Vector4(-690f, 520f, 330f, -45f), new Vector4(1030f, -330f, 660f, -22f), new Vector4(700f, -530f, 340f, 42f),
                new Vector4(-1040f, -360f, 480f, -31f), new Vector4(-720f, -590f, 300f, 50f), new Vector4(1050f, 380f, 440f, 34f), new Vector4(790f, 560f, 280f, -53f)
            };
            int[] metals = { 0xD8963A, 0xB8703A, 0xC8A06A, 0x9A6A4A };
            for (int i = 0; i < wheels.Length; i++)
            {
                Vector4 w = wheels[i];
                int metal = i % 4, teeth = i % 2 == 0 ? 22 : 14;
                var cog = Pic("cog" + metal + "_" + teeth, 512, (p, px) => ThemeArt.Cog(p, px, 0.86f, teeth, 0f, ThemeArt.C(metals[metal])), w.z, new Vector2(w.x, w.y), Hex(0xD8CCC0)).rectTransform;
                Turning(cog, w.w * 0.5f, i * 7f);
            }
            var centre = new Vector2(0f, 40f);
            var heart = Glow(Hex(0xFF9A3A, 0.2f), 1500f, centre);
            var behind = Pic("cog0_22", 512, (p, px) => ThemeArt.Cog(p, px, 0.86f, 22, 0f, ThemeArt.C(metals[0])), 1180f, centre, new Color(0.5f, 0.4f, 0.34f, 0.8f)).rectTransform;
            Turning(behind, -6f);
            Pic("clock_face", 768, ThemeArt.ClockFace, 940f, centre, new Color(1f, 1f, 1f, 0.82f));
            var hour = Pic("clock_hand", 384, ThemeArt.ClockHand, 560f, centre, new Color(1f, 1f, 1f, 0.9f)).rectTransform;
            var minute = Pic("clock_hand", 384, ThemeArt.ClockHand, 840f, centre, new Color(1f, 1f, 1f, 0.9f)).rectTransform;
            DateTime now = DateTime.Now;
            float opened = Time.unscaledTime, minutes = now.Hour * 60f + now.Minute + now.Second / 60f;
            moves.Add(t =>
            {
                float m = still ? 610f : minutes + (t - opened) / 60f, spin = stir * stir * 360f; // the hands whirl when the pile burns
                minute.localEulerAngles = new Vector3(0f, 0f, -m * 6f - spin);
                hour.localEulerAngles = new Vector3(0f, 0f, -m * 0.5f - spin);
                heart.color = Hex(0xFF9A3A, 0.17f + 0.05f * Mathf.Sin(t * 2.4f) + 0.35f * stir);
            });
            Mist(4, Hex(0xE8C8A8, 0.12f), -330f, 200f, 480f); // steam
            Motes(26, FxSprites.Dot, () => Color.Lerp(Hex(0xFFB040, 0.9f), Hex(0xFFF0B0, 0.9f), R(0f, 1f)), 4f, 10f, new Vector2(10f, 44f), 24f, 0.9f);
            Motes(9, FxSprites.SmallCog, () => Hex(0xE8B060, 0.45f), 26f, 54f, new Vector2(8f, 16f), 30f, 0f, true);
        }

        // The road runs towards you under a striped sun, palms and lamps rushing by.
        private void BuildDrive()
        {
            const float horizon = ThemeArt.RoadY * 1000f;
            for (int i = 0; i < 12; i++) // lines across the road, coming nearer
            {
                var line = Soft(null, Color.clear, new Vector2(3000f, 3f), Vector2.zero);
                var halo = Soft(FxSprites.Dot, Color.clear, new Vector2(3600f, 34f), Vector2.zero);
                float offset = i / 12f;
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * 0.085f + offset, 1f), y = horizon - 6f * Mathf.Pow(125f, k);
                    line.rectTransform.anchoredPosition = halo.rectTransform.anchoredPosition = new Vector2(0f, y);
                    line.rectTransform.localScale = new Vector3(1f, 0.4f + k * 1.4f, 1f);
                    line.color = Hex(0xFF5AE0, Mathf.Clamp01(k * 4f) * (0.75f + 0.25f * stir));
                    halo.color = Hex(0xFF5AE0, Mathf.Clamp01(k * 4f) * (0.2f + 0.3f * stir));
                });
            }
            var glow = Glow(Hex(0xFF5AA0, 0.2f), 1200f, new Vector2(0f, 160f));
            moves.Add(t => glow.color = Hex(0xFF5AA0, 0.14f + 0.04f * Mathf.Sin(t * 1.6f) + 0.35f * stir));
            int trees = still ? 6 : 12;
            var palms = new RectTransform[trees];
            for (int i = 0; i < trees; i++) // the farthest is drawn first, so each keeps its place in line as they go by
            {
                float side = i % 2 == 0 ? -1f : 1f, offset = (i / 2) / (trees / 2f) + (i % 2) * 0.5f / (trees / 2f);
                var palm = Pic("palm", 384, (p, px) => new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - ThemeArt.PalmDistance(p, 0f) / px)), 1000f, Vector2.zero, Hex(0x14042E));
                var rt = palms[i] = palm.rectTransform;
                rt.pivot = new Vector2(0.5f, 0f);
                var edge = Glow(Hex(0xFF4AB8, 0.3f), 500f, new Vector2(0f, 140f), rt);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * 0.05f + offset, 1f), near = Mathf.Pow(40f, k) / 40f;
                    rt.anchoredPosition = new Vector2(side * (90f + near * 1750f), horizon - near * 480f);
                    rt.localScale = new Vector3(side * near * 0.95f, near * 0.95f, 1f);
                    palm.color = Fade(Color.Lerp(Hex(0x7A2A8A), Hex(0x14042E), near * 3f), Mathf.Clamp01(k * 5f));
                    edge.color = Hex(0xFF4AB8, 0.16f * Mathf.Clamp01(k * 3f) + 0.2f * stir);
                });
            }
            for (int i = 0; i < (still ? 1 : 3); i++) // shooting stars
            {
                float phase = i * 0.37f;
                var star = Soft(FxSprites.Streak, Color.clear, new Vector2(240f, 12f), Vector2.zero);
                star.rectTransform.localEulerAngles = new Vector3(0f, 0f, 24f);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * 0.11f + phase, 1f), n = Mathf.Floor(t * 0.11f + phase), go = k * 7f;
                    star.rectTransform.anchoredPosition = new Vector2(1000f * Mathf.Sin(n * 5f + i * 2f) - go * 420f + 300f, 520f - go * 187f + 60f * Mathf.Sin(n * 3f));
                    star.color = Hex(0xFFF0FF, go < 1f ? Mathf.Sin(go * Mathf.PI) : 0f);
                });
            }
            Motes(22, FxSprites.Dot, () => R(0f, 1f) < 0.5f ? Hex(0xFF8AE8, 0.8f) : Hex(0x7AF0FF, 0.8f), 5f, 12f, new Vector2(0f, 14f), 26f, 0.9f);
        }

        // An ice dragon peers into the cave, a giant snow crystal turns behind the cards.
        private void BuildFrost()
        {
            var flake = Pic("snow_crystal", 768, ThemeArt.SnowCrystal, 1060f, new Vector2(0f, 40f), Hex(0xBFF0FF, 0.5f));
            Turning(flake.rectTransform, 5f);
            moves.Add(t => flake.color = Hex(0xBFF0FF, 0.36f + 0.1f * Mathf.Sin(t * 0.9f) + 0.45f * stir));
            Beast("ice_dragon", ThemeArt.C(0x5AA8E8), ThemeArt.C(0xDDF2FF), 1f, new Vector2(900f, 60f), 640f, Hex(0xC8E4FF), Hex(0xF4FFFF), Hex(0x5AC0FF));
            for (int i = 0; i < 7; i++)
            {
                var at = new[] { new Vector2(-1010f, -330f), new Vector2(-770f, -470f), new Vector2(-1190f, -210f), new Vector2(1040f, -380f), new Vector2(800f, -500f), new Vector2(-560f, -580f), new Vector2(570f, -590f) }[i];
                float size = new[] { 520f, 400f, 380f, 480f, 380f, 240f, 230f }[i], phase = i * 1.2f;
                Color tint = i % 3 == 2 ? Hex(0xD8C8FF) : Color.white;
                var glow = Glow(Hex(0x6AD8FF, 0.2f), size * 1.5f, at);
                Pic("ice_cluster", 384, ThemeArt.IceCluster, size, at, tint).rectTransform.localScale = new Vector3(i % 2 == 0 ? 1f : -1f, 1f, 1f);
                moves.Add(t => glow.color = Hex(0x6AD8FF, 0.16f + 0.08f * Mathf.Sin(t * 1.1f + phase) + 0.4f * stir));
            }
            Motes(16, FxSprites.Snowflake, () => Hex(0xE8FAFF, R(0.5f, 0.95f)), 20f, 44f, new Vector2(-14f, -40f), 40f, 0f, true);
            Motes(44, FxSprites.Dot, () => Hex(0xFFFFFF, R(0.35f, 0.85f)), 5f, 12f, new Vector2(-22f, -52f), 34f, 0f);
            Twinkles(16, Hex(0xE8FFFF, 0.95f), 18f, 46f, () => new Vector2(R(0f, 1f) < 0.5f ? R(-1250f, -650f) : R(650f, 1250f), R(-650f, 500f)));
        }

        // A dragon's head at one side of the screen (1 right, -1 left) that breathes when the pile burns.
        private void Beast(string name, Color skin, Color gold, float side, Vector2 home, float size, Color tint, Color hot, Color cold)
        {
            var jaws = Frames(name, 512, 2, (i, p, px) => ThemeArt.Dragon(p, px, i == 0 ? 0.12f : 1f, skin, gold));
            var head = Pic(name + "0", 512, (p, px) => ThemeArt.Dragon(p, px, 0.12f, skin, gold), size, home, tint);
            var rt = head.rectTransform;
            var breath = new Image[still ? 0 : 10];
            for (int f = 0; f < breath.Length; f++) breath[f] = Glow(Color.clear, 210f, Vector2.zero, rt);
            moves.Add(t =>
            {
                rt.anchoredPosition = home + new Vector2(side * -20f * Mathf.Sin(t * 0.4f), 16f * Mathf.Sin(t * 0.7f)) + new Vector2(0f, look.y * 0.05f);
                rt.localScale = new Vector3(-side, 1f, 1f) * (1f + 0.012f * Mathf.Sin(t * 1.1f));
                rt.localEulerAngles = new Vector3(0f, 0f, 3f * Mathf.Sin(t * 0.5f) + side * -6f * stir);
                Sprite want = jaws[stir > 0.15f ? 1 : 0];
                if (want != null && head.enabled && head.sprite != want) head.sprite = want;
                for (int f = 0; f < breath.Length; f++)
                {
                    float k = Mathf.Repeat(t * 1.9f + f / (float)breath.Length, 1f);
                    breath[f].rectTransform.anchoredPosition = new Vector2(190f + k * 460f, -70f + Mathf.Sin(t * 9f + f * 2f) * 40f * k);
                    breath[f].rectTransform.localScale = Vector3.one * (0.25f + k * 1.2f);
                    breath[f].color = Fade(Color.Lerp(hot, cold, k * 1.6f), Mathf.Min(1f, stir * 2.2f) * (1f - k) * 0.75f);
                }
            });
        }

        // Birds of fire circle the mountain, which throws out sparks and roars when the pile burns.
        private void BuildFire()
        {
            var mouth = new Vector2(0f, 300f);
            var glow = Glow(Hex(0xFF7A1E, 0.4f), 760f, mouth);
            moves.Add(t => glow.color = Hex(0xFF7A1E, 0.32f + 0.1f * Mathf.Sin(t * 2.1f) * Mathf.Sin(t * 3.7f) + 0.5f * stir));
            for (int i = 0; i < (still ? 10 : 30); i++) // thrown up out of the crater, falling back in an arc
            {
                float phase = R(0f, 1f), out_ = R(-380f, 380f), high = R(120f, 330f), pace = R(0.35f, 0.6f), size = R(9f, 26f);
                var spark = Glow(Color.clear, size, mouth);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * pace + phase, 1f), power = 1f + 0.8f * stir;
                    spark.rectTransform.anchoredPosition = mouth + new Vector2(out_ * k * power, (high * 4f * k * (1f - k) - 260f * k * k) * power);
                    spark.color = Fade(Color.Lerp(Hex(0xFFF2A8), Hex(0xFF3A0A), k * 1.4f), Mathf.Clamp01((1f - k) * 3f));
                });
            }
            Mist(5, Hex(0x1A0A0A, 0.5f), 420f, 130f, 620f);
            var wings = Frames("firebird", 320, 5, (f, p, px) => ThemeArt.FireBird(p, px, f / 4f));
            for (int i = 0; i < 4; i++)
            {
                float start = i * Mathf.PI * 0.5f, wide = new[] { 700f, 900f, 620f, 980f }[i], tall = new[] { 270f, 360f, 230f, 300f }[i], size = new[] { 420f, 270f, 340f, 230f }[i], way = i % 2 == 0 ? 1f : -1f;
                var bird = Pic("firebird2", 320, (p, px) => ThemeArt.FireBird(p, px, 0.5f), size, Vector2.zero);
                var rt = bird.rectTransform;
                moves.Add(t =>
                {
                    float a = start + t * 0.23f * way, over = -Mathf.Sin(a) * way * wide, up = Mathf.Cos(a) * way * tall, facing = over < 0f ? -1f : 1f; // which way it's flying
                    rt.anchoredPosition = new Vector2(Mathf.Cos(a) * wide, 40f + Mathf.Sin(a) * tall);
                    rt.localScale = new Vector3(facing, 1f, 1f);
                    rt.localEulerAngles = new Vector3(0f, 0f, facing * Mathf.Atan2(up, Mathf.Abs(over)) * 26f);
                    Sprite want = wings[Mathf.RoundToInt((0.5f + 0.5f * Mathf.Sin(t * (5f + 4f * stir) + start * 2f)) * 4f)];
                    if (want != null && bird.enabled) bird.sprite = want;
                });
            }
            Glow(Hex(0xFF5A14, 0.14f), 2200f, new Vector2(0f, -620f));
            Motes(54, FxSprites.Dot, () => Color.Lerp(Hex(0xFF5A14, 0.95f), Hex(0xFFE08A, 0.95f), R(0f, 1f)), 5f, 14f, new Vector2(14f, 74f), 30f, 0.7f);
        }

        // The big wheel turns behind the cards, balloons float over the tents, and fireworks go up.
        private void BuildCarnival()
        {
            Color[] paints = { Hex(0xFF5A7A), Hex(0x3CC8E0), Hex(0xFFC23A), Hex(0x9A6AF0) };
            var centre = new Vector2(0f, 60f);
            var wheel = Holder(centre, Vector2.one);
            Pic("big_wheel", 768, ThemeArt.BigWheel, 1040f, Vector2.zero, new Color(1f, 1f, 1f, 0.72f), wheel);
            for (int i = 0; i < 12; i++)
            {
                int kind = i % 4;
                float a = i * Mathf.PI / 6f;
                Color paint = paints[kind];
                var hook = UIBuild.Rect("Hook", wheel, Vector2.zero, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 468f);
                Pic("cabin" + kind, 128, (p, px) => ThemeArt.Cabin(p, px, paint), 96f, new Vector2(0f, -34f), new Color(1f, 1f, 1f, 0.92f), hook);
                moves.Add(t => hook.localEulerAngles = new Vector3(0f, 0f, -wheel.localEulerAngles.z + Mathf.Sin(t * 1.4f + i) * 4f)); // they always hang upright
            }
            Turning(wheel, 4f);
            for (int i = 0; i < 4; i++) // balloons
            {
                int kind = i;
                Color one = paints[kind], two = i % 2 == 0 ? ThemeArt.C(0xFFF2DC) : paints[(kind + 2) % 4];
                var home = new[] { new Vector2(-860f, 230f), new Vector2(880f, 270f), new Vector2(-560f, 420f), new Vector2(600f, 440f) }[i];
                float size = new[] { 330f, 290f, 170f, 190f }[i], phase = i * 1.8f;
                var balloon = Pic("balloon" + kind, 320, (p, px) => ThemeArt.HotAirBalloon(p, px, one, two), size, home).rectTransform;
                var flame = Glow(Hex(0xFFC04A, 0.3f), size * 0.7f, new Vector2(0f, -size * 0.1f), balloon);
                moves.Add(t =>
                {
                    balloon.anchoredPosition = home + new Vector2(Mathf.Sin(t * 0.13f + phase) * 70f, Mathf.Sin(t * 0.31f + phase) * 26f);
                    balloon.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.4f + phase) * 2.5f);
                    flame.color = Hex(0xFFC04A, 0.14f + 0.22f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 0.9f + phase), 4f) + 0.4f * stir);
                });
            }
            int shells = still ? 2 : 4, rays = still ? 14 : 18;
            for (int s = 0; s < shells; s++) // fireworks
            {
                float phase = s / (float)shells, pace = 0.24f;
                Color c = Color.Lerp(paints[s % 4], Color.white, 0.25f);
                for (int i = 0; i < rays; i++)
                {
                    float a = i * Mathf.PI * 2f / rays, reach = i % 2 == 0 ? 170f : 110f;
                    int shell = s;
                    var dot = Glow(Color.clear, 17f, Vector2.zero);
                    moves.Add(t =>
                    {
                        float at = t * pace + phase, k = Mathf.Repeat(at, 1f), n = Mathf.Floor(at), grow = 1f - Mathf.Pow(1f - k, 3f);
                        var middle = new Vector2(Mathf.Sin(n * 7.3f + shell * 2.1f) * 1000f, 330f + 110f * Mathf.Sin(n * 4.7f + shell));
                        dot.rectTransform.anchoredPosition = middle + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * reach * grow * (1f + 0.5f * stir) + new Vector2(0f, -90f * k * k);
                        dot.color = Fade(c, Mathf.Clamp01(k * 14f) * Mathf.Pow(1f - k, 1.4f));
                    });
                }
            }
            Motes(20, FxSprites.Dot, () => Color.Lerp(paints[rng.Next(4)], Color.white, 0.3f), 6f, 13f, new Vector2(8f, 18f), 30f, 0.8f);
        }

        // Rain drives across a heaving sea; the lighthouse sweeps its beam and lightning splits the sky.
        private void BuildStorm()
        {
            var bolts = Frames("sky_bolt", 384, 3, (i, p, px) => ThemeArt.SkyBolt(p, px, i + 4));
            var flash = Glow(Color.clear, 2600f, new Vector2(0f, 420f));
            for (int i = 0; i < 3; i++)
            {
                float phase = i * 0.31f, x = new[] { -760f, 260f, 610f }[i], size = new[] { 900f, 620f, 760f }[i];
                int which = i;
                var bolt = Pic("sky_bolt" + i, 384, (p, px) => ThemeArt.SkyBolt(p, px, which + 4), size, new Vector2(x, 330f));
                moves.Add(t =>
                {
                    float at = t * 0.13f + phase, k = Mathf.Repeat(at, 1f) * 12f, n = Mathf.Floor(at);
                    float light = k < 1f ? Mathf.Clamp01(1f - k) * (0.6f + 0.4f * Mathf.Sin(k * 40f)) : 0f;
                    if (stir > 0f) light = Mathf.Max(light, stir * (0.55f + 0.45f * Mathf.Sin(t * 31f + which * 2f)));
                    if (still) light = which == 0 ? 1f : 0f;
                    if (stir <= 0f) bolt.rectTransform.anchoredPosition = new Vector2(x + 130f * Mathf.Sin(n * 5f), 330f);
                    Sprite want = bolts[(int)Mathf.Repeat(n + which, 3f)];
                    if (want != null && bolt.enabled && light <= 0f) bolt.sprite = want;
                    bolt.color = new Color(1f, 1f, 1f, light);
                    if (which == 0) flash.color = Hex(0xA8B8FF, light * 0.3f);
                });
            }
            // the lighthouse and its beam
            var tower = Pic("lighthouse", 384, ThemeArt.Lighthouse, 470f, new Vector2(1000f, 40f));
            for (int i = 0; i < 2; i++)
            {
                float half = i * Mathf.PI;
                var beam = Pic("lamp_sweep", 128, ThemeArt.LampBeam, 100f, Vector2.zero, Hex(0xFFF2B0, 0.3f));
                beam.rectTransform.sizeDelta = new Vector2(1500f, 330f);
                beam.rectTransform.pivot = new Vector2(0f, 0.5f);
                beam.rectTransform.anchoredPosition = new Vector2(1000f, 176f);
                moves.Add(t =>
                {
                    float a = t * 0.8f + half + 2.6f, out_ = Mathf.Cos(a);
                    beam.rectTransform.localScale = new Vector3(out_, 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(a)), 1f);
                    beam.color = Hex(0xFFF2B0, (0.2f + 0.3f * Mathf.Max(0f, -Mathf.Sin(a)) + 0.2f * stir));
                });
            }
            Glow(Hex(0xFFF2B0, 0.7f), 170f, new Vector2(1000f, 176f));
            Waves(-430f, 3, new[] { 0x12304A, 0x0C2238, 0x071626 }, new[] { 0x4A8AA8, 0x35708E, 0x24546E }, 26f);
            int drops = still ? 24 : 64;
            for (int i = 0; i < drops; i++)
            {
                Vector2 home = Spot();
                float pace = R(1.1f, 1.7f), size = R(60f, 130f);
                var drop = Soft(FxSprites.RainLine, Hex(0xC8E4FF, R(0.2f, 0.5f)), new Vector2(size * 0.8f, size), home).rectTransform;
                drop.localEulerAngles = new Vector3(0f, 0f, -14f);
                moves.Add(t => drop.anchoredPosition = new Vector2(Mathf.Repeat(home.x - t * 330f * pace + 1300f, 2600f) - 1300f, Mathf.Repeat(home.y - t * 980f * pace + 760f, 1520f) - 760f));
            }
        }

        // Bands of waves rolling along the bottom, the nearest last.
        private void Waves(float y, int bands, int[] deep, int[] crest, float swell)
        {
            for (int b = 0; b < bands; b++)
            {
                int band = b;
                float speed = (26f + 20f * b) * (b % 2 == 0 ? 1f : -1f), phase = b * 1.7f, top = y - b * 95f;
                for (int copy = 0; copy < 2; copy++) // two side by side, so there's never a gap
                {
                    float offset = copy * 3000f;
                    var wave = Pic("wave_" + World + band, 512, (p, px) => ThemeArt.SeaWave(p, px, ThemeArt.C(deep[band]), ThemeArt.C(crest[band])), 100f, Vector2.zero).rectTransform;
                    wave.sizeDelta = new Vector2(3004f, 330f);
                    moves.Add(t => wave.anchoredPosition = new Vector2(Mathf.Repeat(t * speed + offset, 6000f) - 3000f, top + Mathf.Sin(t * 0.8f + phase) * swell * (1f + stir)));
                }
            }
        }

        // A great lotus glows behind the cards while little ones drift past, with butterflies over the water.
        private void BuildLotus()
        {
            var centre = new Vector2(0f, 60f);
            var halo = Glow(Hex(0xFF9AD8, 0.2f), 1500f, centre);
            var great = Pic("lotus_great", 640, (p, px) => ThemeArt.Lotus(p, px, ThemeArt.C(0xF070B8)), 1040f, centre + new Vector2(0f, 40f), new Color(0.86f, 0.82f, 0.95f, 0.72f)).rectTransform;
            moves.Add(t =>
            {
                great.localScale = Vector3.one * (1f + 0.018f * Mathf.Sin(t * 0.7f) + 0.09f * stir);
                great.anchoredPosition = centre + new Vector2(0f, 40f + Mathf.Sin(t * 0.5f) * 10f);
                halo.color = Hex(0xFF9AD8, 0.16f + 0.05f * Mathf.Sin(t * 0.9f) + 0.4f * stir);
            });
            Color[] petals = { Hex(0xF070B8), Hex(0x9A8AFF), Hex(0xFFE0A0) };
            for (int i = 0; i < 9; i++)
            {
                int kind = i % 3;
                Color petal = ThemeArt.C(new[] { 0xF070B8, 0x8A7AF8, 0xFFC87A }[kind]);
                float y = new[] { -330f, -430f, -180f, -560f, -260f, -480f, -100f, -380f, -590f }[i], size = 70f + (120f - y) * 0.26f, x = -1200f + i * 300f + 60f * Mathf.Sin(i * 3f), phase = i * 1.4f;
                var bloom = Pic("lotus" + kind, 256, (p, px) => ThemeArt.Lotus(p, px, petal), size, new Vector2(x, y)).rectTransform;
                var mirror = Pic("lotus" + kind, 256, (p, px) => ThemeArt.Lotus(p, px, petal), size, new Vector2(x, y), new Color(0.6f, 0.7f, 1f, 0.2f)).rectTransform;
                moves.Add(t =>
                {
                    float bob = Mathf.Sin(t * 0.8f + phase) * 5f;
                    var at = new Vector2(x + Mathf.Sin(t * 0.16f + phase) * 60f, y + bob);
                    bloom.anchoredPosition = at;
                    bloom.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.6f + phase) * 4f);
                    mirror.anchoredPosition = at + new Vector2(0f, -size * 0.52f - bob * 2f);
                    mirror.localScale = new Vector3(1f, -0.5f, 1f);
                });
            }
            for (int i = 0; i < (still ? 6 : 12); i++) // butterflies
            {
                int kind = i % 3;
                Color wing = ThemeArt.C(new[] { 0x4AC8FF, 0xFF8AD0, 0xB48AFF }[kind]);
                Vector2 home = new Vector2(R(-1050f, 1050f), R(-200f, 420f));
                float phase = R(0f, 6.3f), wide = R(90f, 260f), pace = R(0.2f, 0.42f), size = R(80f, 140f);
                var fly = Pic("butterfly" + kind, 192, (p, px) => ThemeArt.Butterfly(p, px, wing), size, home).rectTransform;
                moves.Add(t =>
                {
                    fly.anchoredPosition = home + new Vector2(Mathf.Sin(t * pace + phase) * wide, Mathf.Sin(t * pace * 2.1f + phase) * wide * 0.5f + 80f * stir);
                    fly.localScale = new Vector3(0.25f + 0.75f * Mathf.Abs(Mathf.Sin(t * (5f + 5f * stir) + phase)), 1f, 1f);
                    fly.localEulerAngles = new Vector3(0f, 0f, -Mathf.Cos(t * pace + phase) * 28f);
                });
            }
            Motes(18, FxSprites.Petal, () => Color.Lerp(petals[rng.Next(3)], Color.white, 0.4f), 14f, 28f, new Vector2(18f, -26f), 44f, 0f, true);
            Motes(26, FxSprites.Dot, () => Hex(0xE0F4FF, 0.85f), 5f, 12f, new Vector2(4f, 20f), 30f, 0.9f);
        }

        // A ghost ship rides at anchor beyond the sand, and its lost crew's lights wander the bay.
        private void BuildPirate()
        {
            var home = new Vector2(-60f, 170f);
            var aura = Glow(Hex(0x5AFFD0, 0.2f), 1300f, home);
            var ship = Pic("ghost_ship", 768, ThemeArt.GhostShip, 860f, home, new Color(0.86f, 0.95f, 0.95f, 0.85f)).rectTransform;
            var mirror = Pic("ghost_ship", 768, ThemeArt.GhostShip, 860f, home, new Color(0.4f, 0.8f, 0.8f, 0.16f)).rectTransform;
            for (int i = 0; i < 2; i++)
            {
                var lamp = Glow(Hex(0xFFC25A, 0.6f), 110f, i == 0 ? new Vector2(-301f, -129f) : new Vector2(284f, -129f), ship);
                float phase = i * 2f;
                moves.Add(t => lamp.color = Hex(0xFFC25A, 0.5f + 0.15f * Mathf.Sin(t * 5f + phase) + 0.4f * stir));
            }
            moves.Add(t =>
            {
                float roll = Mathf.Sin(t * 0.55f) * 2.2f + 3f * stir * Mathf.Sin(stir * 10f);
                ship.anchoredPosition = home + new Vector2(Mathf.Sin(t * 0.11f) * 90f, Mathf.Sin(t * 0.75f) * 10f);
                ship.localEulerAngles = new Vector3(0f, 0f, roll);
                mirror.anchoredPosition = ship.anchoredPosition + new Vector2(0f, -560f);
                mirror.localScale = new Vector3(1f, -0.62f, 1f);
                aura.rectTransform.anchoredPosition = ship.anchoredPosition;
                aura.color = Hex(0x5AFFD0, 0.15f + 0.05f * Mathf.Sin(t * 1.2f) + 0.4f * stir);
            });
            Mist(5, Hex(0x8AF0DC, 0.13f), -110f, 70f, 520f);
            for (int i = 0; i < 6; i++) // treasure half-buried in the sand
            {
                float x = new[] { -980f, -760f, -600f, 640f, 830f, 1030f }[i], phase = i * 1.3f;
                var at = new Vector2(x, new[] { -430f, -500f, -560f, -560f, -490f, -420f }[i]);
                if (i == 0 || i == 4) Known(() => BurnArt.ChestOpen, 260f, at + new Vector2(0f, 40f), Hex(0xC8D8CC));
                else for (int c = 0; c < 4; c++) Soft(FxSprites.Coin, Hex(0xF0C860), Vector2.one * R(34f, 52f), at + new Vector2(R(-70f, 70f), R(-34f, 14f))).rectTransform.localScale = new Vector3(1f, R(0.45f, 0.9f), 1f);
            }
            Twinkles(16, Hex(0xFFF2B8, 0.95f), 20f, 46f, () => new Vector2((R(0f, 1f) < 0.5f ? -1f : 1f) * R(560f, 1080f), R(-590f, -380f)));
            for (int i = 0; i < (still ? 6 : 13); i++) // wandering lights
            {
                Vector2 spot = new Vector2(R(-1100f, 1100f), R(-300f, 380f));
                float phase = R(0f, 6.3f), wide = R(60f, 200f), pace = R(0.12f, 0.3f), size = R(20f, 40f);
                var soul = Glow(Hex(0xC8FFF0, 0.9f), size, spot);
                var haze = Glow(Hex(0x5AFFD0, 0.25f), size * 4f, Vector2.zero, soul.transform);
                moves.Add(t =>
                {
                    soul.rectTransform.anchoredPosition = spot + new Vector2(Mathf.Sin(t * pace + phase) * wide, Mathf.Sin(t * pace * 1.7f + phase) * wide * 0.5f);
                    float light = 0.45f + 0.35f * Mathf.Sin(t * 1.1f + phase) + 0.5f * stir;
                    soul.color = Hex(0xC8FFF0, light);
                    haze.color = Hex(0x5AFFD0, light * 0.3f);
                });
            }
        }

        // A picture the game already has somewhere else.
        private Image Known(Func<Sprite> picture, float width, Vector2 at, Color tint, Transform parent = null)
        {
            var image = UIBuild.Image("Known", parent != null ? parent : transform, null, tint, Vector2.one * width, at);
            image.enabled = false;
            waiting++;
            AvatarArt.PaintSoon(picture, s => Show(image, s));
            return image;
        }

        // Ghosts drift round the cards, pumpkins flicker, and bats stream past the moon.
        private void BuildHaunt()
        {
            for (int i = 0; i < 12; i++)
            {
                float phase = i * 0.8f, size = R(34f, 84f), pace = R(36f, 74f), y = R(140f, 460f);
                var bat = Soft(FxSprites.Bat, Hex(0x08040F, 0.96f), Vector2.one * size, Vector2.zero).rectTransform;
                moves.Add(t =>
                {
                    bat.anchoredPosition = new Vector2(Mathf.Repeat(t * pace * (1f + (i % 3) * 0.2f) + i * 260f, 2700f) - 1350f, y + Mathf.Sin(t * 0.9f + phase) * 60f + 90f * stir);
                    bat.localScale = new Vector3(1f, 0.55f + 0.45f * Mathf.Sin(t * (11f + 6f * stir) + phase), 1f);
                });
            }
            Mist(5, Hex(0x9A8AD0, 0.15f), -280f, 150f, 640f);
            for (int i = 0; i < 6; i++) // ghosts, going round
            {
                float start = i * Mathf.PI / 3f, size = i % 2 == 0 ? 170f : 130f;
                var ghost = Pic("spook", 256, ThemeArt.Spook, size, Vector2.zero, new Color(1f, 1f, 1f, 0.7f));
                var rt = ghost.rectTransform;
                moves.Add(t =>
                {
                    float a = start + t * 0.12f, near = 0.5f - 0.5f * Mathf.Sin(a);
                    rt.anchoredPosition = new Vector2(Mathf.Cos(a) * 640f, 30f + Mathf.Sin(a) * 260f + Mathf.Sin(t * 1.2f + start * 2f) * 18f);
                    rt.localScale = new Vector3(Mathf.Sin(a) > 0f ? 1f : -1f, 1f, 1f) * (0.75f + 0.4f * near + 0.2f * stir);
                    rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.9f + start) * 9f);
                    ghost.color = new Color(1f, 1f, 1f, 0.52f + 0.16f * Mathf.Sin(t * 0.8f + start) + 0.3f * stir);
                });
            }
            for (int i = 0; i < 8; i++) // pumpkins
            {
                float side = i % 2 == 0 ? -1f : 1f, size = new[] { 320f, 230f, 170f, 200f }[i / 2], phase = i * 1.9f;
                var at = new Vector2(side * new[] { 990f, 760f, 610f, 1190f }[i / 2], new[] { -470f, -540f, -590f, -330f }[i / 2]);
                Pic("pumpkin", 320, (p, px) => ThemeArt.Pumpkin(p, px, false), size, at);
                var face = Pic("pumpkin_face", 320, (p, px) => ThemeArt.Pumpkin(p, px, true), size, at);
                moves.Add(t => face.color = Fade(Hex(0xFFF0C0), 0.55f + 0.2f * Mathf.Sin(t * 7f + phase) * Mathf.Sin(t * 4.3f + phase) + 0.45f * stir));
            }
            Motes(16, FxSprites.Leaf, () => Color.Lerp(Hex(0xE8842A, 0.9f), Hex(0x8A3A1A, 0.9f), R(0f, 1f)), 20f, 38f, new Vector2(52f, -30f), 40f, 0f, true);
            Motes(22, FxSprites.Dot, () => Hex(0xFFC06A, 0.8f), 5f, 12f, new Vector2(6f, 24f), 30f, 0.9f);
        }
    }
}
