using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // What lives in each world, from the back to the front.
    public sealed partial class WorldView
    {
        private void Build()
        {
            if (Take<Texture2D>("Worlds/" + World + "_small") == null) Paint();
            switch (World)
            {
                case TableWorld.Kraken: BuildKraken(); break;
                case TableWorld.Dragon: BuildDragon(); break;
                case TableWorld.Hole: BuildHole(); break;
                case TableWorld.Forest: BuildForest(); break;
                case TableWorld.Train: BuildTrain(); break;
                case TableWorld.Moon: BuildMoon(); break;
                case TableWorld.Gold: BuildGold(); break;
                case TableWorld.Paper: BuildPaper(); break;
                case TableWorld.Isles: BuildIsles(); break;
                case TableWorld.Circle: BuildCircle(); break;
                default: BuildMore(); break;
            }
        }

        // The beast watches from the deep, arms curling in from every side; jellyfish and bubbles drift by.
        private void BuildKraken()
        {
            Backdrop(0.06f, new Vector4(0.16f, 1.1f, 9f, 5f), default, new Vector4(0.0012f, 9f, 0.8f, 2f));
            foreach (float side in new[] { -1f, 1f })
            {
                var at = new Vector2(side * 344f, 178f);
                var glow = Glow(Color.clear, 620f, at);
                moves.Add(t =>
                {
                    glow.color = Hex(0xFFB43A, 0.10f + 0.03f * Mathf.Sin(t * 1.3f) + 0.30f * stir);
                    glow.rectTransform.anchoredPosition = Seen(at, 0.4f);
                });
            }
            Eyelid("kraken_lid_l", new Vector2(-346f, 178f), 333f, 0.4f, 7.3f, 0.2f);
            Eyelid("kraken_lid_r", new Vector2(345f, 178f), 333f, 0.4f, 7.3f, 0.2f);
            Floating(Swimmer("jelly_pink", 210f, new Vector2(-700f, 330f), 0.06f, -1f, 1.7f, 0.85f), 0.35f, 70f);
            Floating(Swimmer("jelly_blue", 160f, new Vector2(690f, 300f), 0.06f, -1f, 2.0f, 0.85f), 0.3f, 60f);
            // arms: where each comes in from, which way it leans, how wide (minus: a mirror image)
            var arms = new[]
            {
                new Vector4(-1360f, 190f, -82f, 420f), new Vector4(1370f, 230f, 82f, -420f), new Vector4(-700f, -800f, 6f, 330f), new Vector4(690f, -800f, -6f, -330f),
                new Vector4(-1130f, -820f, -22f, 520f), new Vector4(1140f, -820f, 22f, -520f)
            };
            for (int i = 0; i < arms.Length; i++)
            {
                Vector4 a = arms[i];
                float phase = i * 1.3f, near = 0.45f + 0.09f * i;
                var arm = Swimmer(i % 2 == 0 ? "arm_a" : "arm_b", Mathf.Abs(a.w), Vector2.zero, 0.10f, -0.7f, 1.1f, 0f).rectTransform;
                arm.pivot = new Vector2(0.5f, 0.02f);
                arm.localScale = new Vector3(Mathf.Sign(a.w), 1f, 1f);
                moves.Add(t =>
                {
                    arm.anchoredPosition = Seen(new Vector2(a.x, a.y + 60f * stir), near);
                    arm.localEulerAngles = new Vector3(0f, 0f, a.z + Mathf.Sin(t * 0.45f + phase) * 5f + 8f * stir * Mathf.Sin(stir * 9f));
                });
            }
            Motes(40, Take<Sprite>("Worlds/Bits/bubble"), () => Hex(0xFFFFFF, R(0.35f, 0.8f)), 9f, 38f, new Vector2(0f, 52f), 24f, 0f);
        }

        // One vast eye over a heap of gold. It follows the turn round the table.
        private void BuildDragon()
        {
            Backdrop();
            var iris = Piece("dragon_iris", 517f, Vector2.zero).rectTransform;
            var shine = Glow(Color.clear, 1500f, new Vector2(0f, 20f));
            moves.Add(t =>
            {
                iris.anchoredPosition = Seen(new Vector2(Mathf.Clamp(look.x * 0.09f, -62f, 62f) + 5f * Mathf.Sin(t * 0.31f), 14f + Mathf.Clamp(look.y * 0.03f, -12f, 12f)), 0.25f);
                iris.localScale = new Vector3(1f - 0.10f * stir, 1f + 0.03f * Mathf.Sin(t * 0.7f), 1f);
                shine.color = Hex(0x9CFF5A, 0.03f + 0.015f * Mathf.Sin(t * 0.9f) + 0.12f * stir);
            });
            Eyelid("dragon_lid", new Vector2(-1f, -9f), 1333f, 0.25f, 9.1f, 0.35f);
            Smoke(new Vector2(-1080f, -330f), new Vector2(220f, 760f), 90f, 520f, 6, Hex(0x5AE0B0, 0.07f), 13f, 0.7f);
            Twinkles(26, Hex(0xFFF2B0, 0.95f), 20f, 60f, () => { float x = R(-1250f, 1250f); return new Vector2(x, R(-720f, -560f) + 230f * Mathf.InverseLerp(500f, 1250f, Mathf.Abs(x))); });
            Motes(46, FxSprites.Dot, () => Color.Lerp(Hex(0x2AF0A0, 0.9f), Hex(0xFFE08A, 0.9f), R(0f, 1f)), 5f, 14f, new Vector2(8f, 48f), 26f, 0.8f);
        }

        // The hole is right behind the pile, bending the light of its own gas right round itself, while stars fall in.
        private void BuildHole()
        {
            Backdrop(0.13f, new Vector4(0.10f, 1.1f, 0f, 0f));
            var centre = new Vector2(0f, 40f);
            Planets(("planet_ringed", 470f, new Vector2(-900f, 330f), 0.45f), ("planet_blue", 250f, new Vector2(930f, -340f), 0.6f), ("planet_red", 80f, new Vector2(770f, 410f), 0.3f));
            int stars = still ? 16 : 54;
            for (int i = 0; i < stars; i++)
            {
                float angle = R(0f, 6.3f), phase = R(0f, 1f), pace = R(0.05f, 0.1f), size = R(5f, 13f);
                Color c = Color.Lerp(Hex(0xFFE8C0), Hex(0xB08AFF), R(0f, 1f));
                var star = Glow(c, size, centre);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * pace + phase, 1f), r = Mathf.Lerp(1300f, 250f, Mathf.Pow(k, 1.6f)), a = angle + 900f / r; // faster and faster round
                    star.rectTransform.anchoredPosition = centre + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.55f);
                    star.rectTransform.localScale = Vector3.one * (1.2f - k * 0.7f + stir * 0.6f);
                    star.color = Fade(c, Mathf.Clamp01(k * 6f) * Mathf.Clamp01((1f - k) * 7f) * 0.9f);
                });
            }
        }

        // Far worlds hanging in the sky, drifting a little. near: how much they shift as the view turns.
        private void Planets(params (string name, float width, Vector2 at, float near)[] all)
        {
            foreach (var (name, width, at, near) in all)
            {
                float phase = R(0f, 6.3f);
                var rt = Piece(name, width, at).rectTransform;
                moves.Add(t => rt.anchoredPosition = Seen(at + new Vector2(Mathf.Sin(t * 0.09f + phase) * 26f, Mathf.Cos(t * 0.12f + phase) * 16f), near));
            }
        }

        // A clearing ringed with toadstools: light runs round them, fireflies wander and owls keep watch.
        private void BuildForest()
        {
            Backdrop(0f, new Vector4(0.26f, 1.4f, 14f, 6f));
            for (int i = 0; i < 6; i++)
            {
                var at = new[] { new Vector2(-838f, 250f), new Vector2(1010f, 205f), new Vector2(-1130f, 120f), new Vector2(250f, 330f), new Vector2(-520f, 60f), new Vector2(770f, 20f) }[i];
                float phase = i * 0.31f, size = new[] { 84f, 78f, 60f, 58f, 34f, 38f }[i];
                var eyes = Piece(i % 3 == 2 ? "green_eyes" : "owl_eyes", size, at).rectTransform;
                moves.Add(t =>
                {
                    eyes.localScale = new Vector3(1f, Lids(t, phase) * (1f + 0.2f * stir), 1f);
                    eyes.anchoredPosition = Seen(at + Vector2.ClampMagnitude(look - at, 1f) * size * 0.08f, 0.3f); // peering at whoever's turn it is
                });
            }
            Mist(4, Hex(0x58E0D0, 0.07f), -190f, 130f, 620f);
            int flies = still ? 12 : 36;
            for (int i = 0; i < flies; i++)
            {
                var home = new Vector2(R(-1150f, 1150f), R(-480f, 420f));
                float phase = R(0f, 6.3f), pace = R(0.15f, 0.4f), size = R(11f, 22f), wide = R(60f, 190f);
                Color c = Color.Lerp(Hex(0xE8FF7A), Hex(0xFFE08A), R(0f, 1f));
                var fly = Glow(c, size, home);
                var halo = Glow(Fade(c, 0.2f), size * 4.5f, Vector2.zero, fly.transform);
                moves.Add(t =>
                {
                    fly.rectTransform.anchoredPosition = home + new Vector2(Mathf.Sin(t * pace + phase) * wide + Mathf.Sin(t * pace * 2.7f) * 30f, Mathf.Sin(t * pace * 1.6f + phase * 2f) * wide * 0.5f);
                    float light = Mathf.Clamp01(0.25f + Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 1.4f + phase * 3f), 2f) + stir);
                    fly.color = Fade(c, light);
                    halo.color = Fade(c, light * 0.24f);
                });
            }
        }

        // The night train crosses the viaduct, windows lit, steam trailing across the moon.
        private void BuildTrain()
        {
            Backdrop(0.05f);
            const float rail = 171f, unit = 120f, speed = 250f; // the engine was drawn to this scale
            int cars = still ? 2 : 4;
            float path = Wide + 1200f + cars * 446f;
            var train = Holder(Vector2.zero, Vector2.one);
            float x = 0f;
            void Wheel(float at, float radius)
            {
                var wheel = Piece("train_wheel", 2.1f * radius * unit, new Vector2(at, radius * unit), null, train).rectTransform;
                moves.Add(t => wheel.localEulerAngles = new Vector3(0f, 0f, -x / (radius * unit) * Mathf.Rad2Deg));
            }
            for (int i = 0; i < cars; i++)
            {
                float at = -667f - i * 452f;
                Piece("train_carriage", 4.1f * unit, new Vector2(at, 0.92f * unit), null, train);
                foreach (float k in new[] { -1.52f, -0.88f, 0.88f, 1.52f }) Wheel(at + k * unit, 0.24f);
                Glow(Hex(0xFFB850, 0.10f), 620f, new Vector2(at, 150f), train);
            }
            Piece("train_engine", 5.6f * unit, new Vector2(0f, 0.95f * unit), null, train);
            foreach (float k in new[] { -2.42f, -1.95f, -1.48f }) Wheel(k * unit, 0.25f);
            Wheel(1.66f * unit, 0.23f);
            Wheel(-0.01f * unit, 0.42f);
            Wheel(0.85f * unit, 0.42f);
            var rod = Soft(null, Hex(0xC8D4D8), new Vector2(118f, 9f), Vector2.zero, train).rectTransform;
            var fire = Glow(Hex(0xFF8A2A, 0.3f), 330f, new Vector2(-88f, 120f), train);
            Glow(Hex(0xFFE7A0, 0.85f), 150f, new Vector2(2.34f * unit, 1.24f * unit), train);
            var beam = Tinted(Piece("beam", 900f, new Vector2(2.34f * unit + 440f, 1.24f * unit - 12f), null, train), 0xFFE7A0);
            var steam = new Image[still ? 8 : 20];
            for (int i = 0; i < steam.Length; i++) steam[i] = Soft(FxSprites.Puff, Color.clear, Vector2.one * 210f, Vector2.zero);
            moves.Add(t =>
            {
                x = Mathf.Repeat(t * speed + 700f, path) - 400f;
                float at = x - Wide * 0.5f;
                train.anchoredPosition = Seen(new Vector2(at, rail + Mathf.Abs(Mathf.Sin(t * 9f)) * 1.4f), 0.3f);
                float turn = -x / (0.42f * unit);
                rod.anchoredPosition = new Vector2(0.42f * unit + Mathf.Cos(turn) * 21f, 0.42f * unit + Mathf.Sin(turn) * 21f);
                fire.color = Hex(0xFF8A2A, 0.26f + 0.07f * Mathf.Sin(t * 13f) + 0.05f * Mathf.Sin(t * 29f) + 0.4f * stir);
                beam.color = Hex(0xFFE7A0, 0.34f + 0.3f * stir);
                for (int i = 0; i < steam.Length; i++) // each puff stays where the chimney was
                {
                    float k = Mathf.Repeat(t * 0.22f + i / (float)steam.Length, 1f), age = k / 0.22f;
                    steam[i].rectTransform.anchoredPosition = new Vector2(at + 1.90f * unit - speed * age * 0.92f, rail + 1.95f * unit + Mathf.Sqrt(k) * 190f + Mathf.Sin(i * 2.3f) * 16f);
                    steam[i].rectTransform.localScale = Vector3.one * (0.22f + k * 1.6f);
                    steam[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, i * 67f + k * 60f);
                    steam[i].color = Hex(0xC8FFF4, 0.5f * (1f - k) * Mathf.Clamp01(k * 14f) * (1f + stir));
                }
            });
            for (int i = 0; i < 7; i++) // bats across the moon
            {
                float phase = i * 0.9f, size = R(22f, 44f), pace = R(26f, 48f);
                var bat = Soft(FxSprites.Bat, Hex(0x03141A, 0.95f), Vector2.one * size, Vector2.zero).rectTransform;
                moves.Add(t =>
                {
                    bat.anchoredPosition = new Vector2(1400f - Mathf.Repeat(t * pace + i * 370f, 2800f), 480f + Mathf.Sin(t * 0.8f + phase) * 80f - i * 14f);
                    bat.localScale = new Vector3(1f, 0.55f + 0.45f * Mathf.Sin(t * 11f + phase), 1f);
                });
            }
            Mist(5, Hex(0x3FA8A4, 0.10f), -420f, 150f, 700f);
            Motes(20, FxSprites.Dot, () => Hex(0x7AFFE4, R(0.4f, 0.9f)), 7f, 18f, new Vector2(6f, 22f), 40f, 0.9f); // wandering spirits
        }

        // Koi swim through the air round the pile, lanterns rise off the lake, and petals fall across a red moon.
        private void BuildMoon()
        {
            Backdrop(0.05f, new Vector4(0.10f, 0.7f, 0f, 30f), new Vector4(0.397f, 0.012f, 7f, 0.9f));
            for (int i = 0; i < (still ? 6 : 13); i++)
            {
                float x = R(-1150f, 1150f), phase = R(0f, 1f), size = R(46f, 150f), pace = size / 150f * 0.022f + 0.004f, sway = R(0f, 6.3f), near = size / 150f * 0.6f;
                var lantern = Piece("lantern", size, Vector2.zero).rectTransform;
                var glow = Glow(Color.clear, size * 2.6f, Vector2.zero, lantern);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * pace + phase, 1f);
                    lantern.anchoredPosition = Seen(new Vector2(x + Mathf.Sin(t * 0.3f + sway) * 40f, -860f + k * 1720f), near);
                    lantern.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.8f + sway) * 5f);
                    glow.color = Hex(0xFF7A3A, 0.22f + 0.06f * Mathf.Sin(t * 5f + sway) + 0.4f * stir);
                });
            }
            string[] kinds = { "koi_red", "koi_gold", "koi_ink", "koi_red" };
            for (int i = 0; i < 4; i++)
            {
                var fish = Swimmer(kinds[i], 330f - i * 18f, Vector2.zero, 0.22f, 0.55f, 3.4f + 0.3f * i, 1f).rectTransform;
                float start = i * Mathf.PI * 0.5f, wide = i % 2 == 0 ? 640f : 520f, tall = i % 2 == 0 ? 310f : 240f;
                moves.Add(t =>
                {
                    float a = start - rush * 0.19f;
                    fish.anchoredPosition = new Vector2(Mathf.Cos(a) * wide, 20f + Mathf.Sin(a) * tall);
                    fish.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(-Mathf.Cos(a) * tall, Mathf.Sin(a) * wide) * Mathf.Rad2Deg);
                });
            }
            Motes(34, FxSprites.Petal, () => Color.Lerp(Hex(0xFFB0B8, 0.95f), Hex(0xE84A5A, 0.95f), R(0f, 1f)), 14f, 32f, new Vector2(-34f, -52f), 46f, 0f, true);
        }

        // A great winged scarab over the pile, signs of light turning round it, and gold dust on the wind.
        private void BuildGold()
        {
            Backdrop(0.12f, new Vector4(0.22f, 1.5f, 3f, 24f));
            var ring = Holder(new Vector2(0f, -20f), new Vector2(1f, 0.46f));
            var signs = LivingPiece("sign_ring", 1560f, Vector2.zero, 0f, default, true, ring);
            var home = new Vector2(0f, 60f);
            var halo = Glow(Color.clear, 1300f, home);
            var scarab = Holder(home, Vector2.one);
            const float unit = 185f; // the pieces were drawn to this scale
            var wings = new RectTransform[2];
            for (int i = 0; i < 2; i++)
            {
                wings[i] = Tinted(Piece("scarab_wing", 2.3f * unit, Vector2.zero, null, scarab), 0xE0D8D0).rectTransform;
                wings[i].pivot = new Vector2(0.074f, 0.187f);
                wings[i].anchoredPosition = new Vector2((i * 2 - 1) * 0.26f, 0.16f) * unit;
            }
            Tinted(Piece("scarab_body", 2.5f * unit, new Vector2(0f, 0.12f * unit), null, scarab), 0xE0D8D0);
            moves.Add(t =>
            {
                signs.rectTransform.localEulerAngles = new Vector3(0f, 0f, rush * 5f);
                signs.color = Hex(0xFFCB5A, 0.50f + 0.12f * Mathf.Sin(t * 0.9f) + 0.4f * stir);
                scarab.anchoredPosition = home + new Vector2(0f, Mathf.Sin(t * 0.7f) * 16f);
                halo.color = Hex(0xFFB030, 0.12f + 0.05f * Mathf.Sin(t * 1.1f) + 0.3f * stir);
                float beat = Mathf.Sin(t * 1.4f) * (1f + 0.6f * stir);
                for (int i = 0; i < 2; i++)
                {
                    float side = i * 2f - 1f;
                    wings[i].localEulerAngles = new Vector3(0f, 0f, side * (4f + 7f * beat));
                    wings[i].localScale = new Vector3(side * (0.95f + 0.05f * beat), 1f, 1f);
                }
            });
            for (int i = 0; i < (still ? 3 : 6); i++) // its children
            {
                float phase = i * 1.05f, size = R(46f, 84f), wide = R(700f, 1050f), tall = R(260f, 420f), pace = R(0.1f, 0.17f);
                var bug = Piece("scarab_small", size, Vector2.zero).rectTransform;
                moves.Add(t =>
                {
                    float a = t * pace + phase;
                    bug.anchoredPosition = new Vector2(Mathf.Sin(a) * wide, 40f + Mathf.Sin(a * 2f + phase) * tall);
                    bug.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(2f * Mathf.Cos(a * 2f + phase) * tall, Mathf.Cos(a) * wide) * Mathf.Rad2Deg - 90f);
                    bug.localScale = new Vector3(0.93f + 0.07f * Mathf.Sin(t * 34f + phase), 1f, 1f);
                });
            }
            Mist(4, Hex(0xFFA050, 0.08f), -430f, 130f, 620f);
            Motes(56, FxSprites.Dot, () => Hex(0xFFD88A, R(0.3f, 0.9f)), 3f, 10f, new Vector2(84f, 8f), 24f, 0.7f);
            Twinkles(10, Hex(0xFFF6D0, 0.9f), 24f, 54f, () => new Vector2(R(-1100f, 1100f), R(-300f, 420f)));
        }

        // Paper cranes over cut-paper hills, paper clouds, and stars hanging on strings.
        private void BuildPaper()
        {
            Backdrop(0f, new Vector4(0.10f, 0.8f, 0f, 0f));
            for (int i = 0; i < 5; i++)
            {
                float y = new[] { 330f, 170f, 430f, 60f, 260f }[i], size = R(230f, 400f), pace = R(7f, 15f), from = i * 610f;
                var cloud = Tinted(Piece("paper_cloud", size, Vector2.zero), i % 2 == 0 ? 0xFFD0E0 : 0xD8B8F8).rectTransform;
                moves.Add(t => cloud.anchoredPosition = Seen(new Vector2(Mathf.Repeat(rush * pace + from, 3100f) - 1550f, y), 0.35f));
            }
            int[] papers = { 0xFFE0A0, 0xFF9A8A, 0x7AE8DC, 0xFFB0D8, 0xB8A8FF };
            for (int i = 0; i < 9; i++)
            {
                float drop = 150f + 130f * Mathf.Abs(Mathf.Sin(i * 2.3f)), phase = i * 1.1f, size = 46f + 18f * (i % 3);
                var line = Holder(new Vector2(-1120f + i * 280f, 760f), Vector2.one);
                Soft(null, Hex(0xFFE8F0, 0.4f), new Vector2(2f, drop + 220f), new Vector2(0f, -(drop + 220f) * 0.5f), line);
                var star = Tinted(Piece("paper_star", size, new Vector2(0f, -drop - 220f - size * 0.4f), null, line), papers[i % 5]).rectTransform;
                moves.Add(t =>
                {
                    line.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.6f + phase) * (3f + 4f * stir));
                    star.localScale = new Vector3(Mathf.Cos(t * 0.5f + phase), 1f, 1f); // turning on its string
                });
            }
            for (int i = 0; i < 9; i++)
            {
                float y = R(-280f, 400f), size = R(110f, 230f), pace = size * 0.42f, from = i * 317f, phase = R(0f, 6.3f), unit = size / 2.4f;
                var crane = Holder(Vector2.zero, Vector2.one);
                Color paper = Hex(papers[i % 5]);
                RectTransform Wing(float dark)
                {
                    var wing = Piece("crane_wing", size, Vector2.zero, Color.Lerp(paper, Hex(0x3A1A5A), dark), crane).rectTransform;
                    wing.pivot = new Vector2(0.5f, 0.1f);
                    wing.anchoredPosition = new Vector2(-0.05f, -0.04f) * unit;
                    return wing;
                }
                var far = Wing(0.32f);
                Piece("crane_body", size, Vector2.zero, paper, crane);
                var near = Wing(0f);
                moves.Add(t =>
                {
                    float flap = Mathf.Sin(t * 3.2f + phase + stir * 6f);
                    crane.anchoredPosition = new Vector2(Mathf.Repeat(rush * pace + from, 2900f) - 1450f, y + Mathf.Sin(t * 0.7f + phase) * 46f - flap * unit * 0.10f + 60f * stir);
                    crane.localEulerAngles = new Vector3(0f, 0f, Mathf.Cos(t * 0.7f + phase) * 7f);
                    near.localScale = new Vector3(1.5f, 0.32f + 0.68f * flap, 1f);
                    far.localScale = new Vector3(1.4f, 0.42f + 0.58f * flap, 1f);
                    near.localEulerAngles = new Vector3(0f, 0f, 14f);
                    far.localEulerAngles = new Vector3(0f, 0f, -14f);
                });
            }
            Motes(22, FxSprites.Petal, () => Hex(0xFFC8D8, 0.85f), 14f, 28f, new Vector2(26f, -34f), 40f, 0f, true);
        }

        // Islands hanging in the dusk, water falling off them into the clouds.
        private void BuildIsles()
        {
            Backdrop(0.045f, new Vector4(0.30f, 0.8f, 9f, 0f));
            ShootingStars(1, Hex(0xFFF0E0), 250f);
            var spots = new (string name, Vector2 at, float size, float near)[]
            {
                ("isle_stone", new Vector2(-420f, 330f), 190f, 0.32f), ("isle_castle", new Vector2(620f, 400f), 300f, 0.38f), ("isle_tree", new Vector2(-1010f, -230f), 640f, 0.6f), ("isle_falls", new Vector2(1000f, -290f), 700f, 0.66f)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var (name, at, size, near) = spots[i];
                float phase = i * 1.7f;
                var isle = Holder(at, Vector2.one);
                Piece(name, size, Vector2.zero, null, isle);
                if (size > 250f) Falls(isle, new Vector2(size * (i == 3 ? 0.01f : 0.14f), size * -0.08f), size * 0.065f, size * 0.62f);
                moves.Add(t => isle.anchoredPosition = Seen(at + new Vector2(Mathf.Sin(t * 0.21f + phase) * 12f, Mathf.Sin(t * 0.5f + phase) * 15f + 22f * stir), near));
            }
            // broken pieces circling the pile
            for (int i = 0; i < 12; i++)
            {
                float start = i * Mathf.PI * 2f / 12f, size = R(60f, 118f), spin = R(-14f, 14f);
                bool gem = i % 3 == 0;
                var rock = Holder(Vector2.zero, Vector2.one);
                Image glow = gem ? Glow(Color.clear, size * 2.4f, Vector2.zero, rock) : null;
                Piece(gem ? i % 2 == 0 ? "gem_cyan" : "gem_violet" : "isle_stone", gem ? size * 0.8f : size, Vector2.zero, null, rock);
                Color light = i % 2 == 0 ? Hex(0x5AE0FF) : Hex(0xB07AFF);
                moves.Add(t =>
                {
                    float a = start + rush * 0.08f, close = 0.5f - 0.5f * Mathf.Sin(a);
                    rock.anchoredPosition = new Vector2(Mathf.Cos(a) * 610f, 20f + Mathf.Sin(a) * 260f + Mathf.Sin(t * 0.9f + start * 3f) * 12f);
                    rock.localScale = Vector3.one * (0.7f + 0.5f * close);
                    if (gem) rock.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.5f + start) * spin);
                    if (glow != null) glow.color = Fade(light, 0.26f + 0.1f * Mathf.Sin(t * 2f + start) + 0.5f * stir);
                });
            }
            Mist(5, Hex(0xFFC0D0, 0.09f), -330f, 200f, 560f);
            Motes(30, FxSprites.Dot, () => Color.Lerp(Hex(0xFFF0C8, 0.9f), Hex(0x9AF0FF, 0.9f), R(0f, 1f)), 5f, 13f, new Vector2(12f, 20f), 30f, 0.8f);
        }

        // Rings of light turning over the floor, candles hanging in the air.
        private void BuildCircle()
        {
            Backdrop(0f, new Vector4(0.24f, 5.3f, 31f, 17f));
            var floor = Holder(new Vector2(0f, 10f), new Vector2(1f, 0.52f));
            var pool = Glow(Color.clear, 1700f, Vector2.zero, floor);
            var outer = LivingPiece("magic_outer", 1560f, Vector2.zero, 0f, default, true, floor);
            var star = LivingPiece("magic_star", 1130f, Vector2.zero, 0f, default, true, floor);
            var inner = LivingPiece("magic_inner", 640f, Vector2.zero, 0f, default, true, floor);
            moves.Add(t =>
            {
                outer.rectTransform.localEulerAngles = new Vector3(0f, 0f, rush * 4f);
                star.rectTransform.localEulerAngles = new Vector3(0f, 0f, -rush * 6f);
                inner.rectTransform.localEulerAngles = new Vector3(0f, 0f, rush * 9f);
                float beat = 0.08f * Mathf.Sin(t * 1.2f) + 0.35f * stir;
                outer.color = Hex(0xB884FF, 0.62f + beat);
                star.color = Hex(0xFFCF78, 0.50f + beat);
                inner.color = Hex(0x78DCFF, 0.52f + beat);
                pool.color = Hex(0x7A40FF, 0.20f + beat);
            });
            for (int i = 0; i < 8; i++) // crystals riding the outer ring
            {
                float start = i * Mathf.PI / 4f;
                Color tint = i % 2 == 0 ? Hex(0xB07AFF) : Hex(0x6AD8FF);
                var gem = Holder(Vector2.zero, Vector2.one);
                Glow(Fade(tint, 0.34f), 170f, Vector2.zero, gem);
                Piece(i % 2 == 0 ? "gem_violet" : "gem_cyan", 78f, Vector2.zero, null, gem);
                moves.Add(t =>
                {
                    float a = start + rush * 0.07f;
                    gem.anchoredPosition = new Vector2(Mathf.Cos(a) * 790f, 40f + Mathf.Sin(a) * 410f + Mathf.Sin(t * 1.1f + start) * 16f + 40f * stir);
                });
            }
            string[] signs = { "sign_crescent", "sign_star5", "sign_sun", "sign_eye", "sign_bolt", "sign_ringed" };
            for (int i = 0; i < 6 * (still ? 1 : 3); i++) // signs floating up out of the floor
            {
                float x = R(-820f, 820f), phase = R(0f, 1f), pace = R(0.05f, 0.09f);
                Color tint = i % 3 == 0 ? Hex(0xFFD98A) : i % 3 == 1 ? Hex(0xC79AFF) : Hex(0x8AE0FF);
                var sign = LivingPiece(signs[i % 6], R(34f, 62f), Vector2.zero, 0f, default, true);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * pace + phase, 1f);
                    sign.rectTransform.anchoredPosition = new Vector2(x + Mathf.Sin(t * 0.5f + phase * 6f) * 22f, -330f + k * 760f);
                    sign.color = Fade(tint, Mathf.Sin(k * Mathf.PI) * (0.55f + 0.45f * stir));
                });
            }
            float[] round = { 0f, 25f, 47f, 66f }; // degrees up or down from the side
            for (int i = 0; i < 14; i++) // candles just outside the ring, the same on the left and right, and above and below
            {
                int row = (i / 2 + 1) / 2;
                float side = i % 2 == 0 ? -1f : 1f, up = i / 2 % 2 == 0 ? -1f : 1f, a = round[row] * Mathf.Deg2Rad, phase = i * 1.3f, size = 128f - row * 10f;
                var home = new Vector2(side * Mathf.Cos(a) * 900f, 10f + up * Mathf.Sin(a) * 490f);
                var candle = Holder(home, Vector2.one);
                var glow = Glow(Color.clear, size * 3.4f, new Vector2(0f, size * 0.6f), candle);
                Piece("candle", size, Vector2.zero, null, candle);
                var flame = LivingPiece("candle_flame", size * 0.95f, Vector2.zero, 0f, default, true, candle).rectTransform;
                flame.pivot = new Vector2(0.5f, 0.2f);
                flame.anchoredPosition = new Vector2(size * 0.01f, size * 0.44f);
                moves.Add(t =>
                {
                    candle.anchoredPosition = home + new Vector2(0f, Mathf.Sin(t * 0.6f + row * 1.1f) * 10f); // matching candles bob together
                    float lick = Mathf.Sin(t * 11f + phase) * 0.05f + Mathf.Sin(t * 17f + phase * 2f) * 0.04f;
                    flame.localScale = new Vector3(1f - lick, 1f + lick * 1.6f + 0.5f * stir, 1f);
                    glow.color = Hex(0xFF9A40, 0.13f + lick * 0.4f + 0.2f * stir);
                });
            }
            Motes(26, FxSprites.Dot, () => Hex(0xC8C0FF, R(0.2f, 0.6f)), 3f, 8f, new Vector2(4f, -10f), 30f, 0.8f);
        }
    }
}
