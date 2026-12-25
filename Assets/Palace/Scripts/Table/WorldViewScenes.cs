using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // What lives in each world, from the back to the front.
    public sealed partial class WorldView
    {
        private void Build()
        {
            Paint();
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

        // The beast looms behind the cards, its arms swaying in from the edges; jellyfish and bubbles drift by.
        private void BuildKraken()
        {
            Color skin = ThemeArt.C(0xE8503A), pale = ThemeArt.C(0xFFD9B8);
            var head = Pic("kraken_head", 512, (p, px) => ThemeArt.KrakenHead(p, px, skin, 0.9f), 1020f, new Vector2(0f, 60f), new Color(0.42f, 0.62f, 0.68f, 0.62f)).rectTransform;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var eye = Glow(Hex(0xFFC54A, 0.5f), 300f, new Vector2(side * 148f, -122f), head);
                moves.Add(t => eye.color = Hex(0xFFC54A, 0.3f + 0.12f * Mathf.Sin(t * 1.3f) + 0.5f * stir));
            }
            moves.Add(t =>
            {
                head.anchoredPosition = new Vector2(Mathf.Sin(t * 0.23f) * 22f, 60f + Mathf.Sin(t * 0.4f) * 14f) + look * 0.05f;
                head.localScale = Vector3.one * (1f + 0.012f * Mathf.Sin(t * 0.8f) + 0.07f * stir);
            });
            Mist(4, Hex(0x04222C, 0.5f), -120f, 260f, 620f);
            for (int i = 0; i < 3; i++) // jellyfish
            {
                var home = new[] { new Vector2(-560f, 330f), new Vector2(640f, 170f), new Vector2(-380f, -330f) }[i];
                Color tint = new[] { Hex(0xFF8AD8, 0.8f), Hex(0x7AE8FF, 0.8f), Hex(0xC79AFF, 0.8f) }[i];
                float phase = i * 2.1f, size = 170f - i * 22f;
                var jelly = Pic("jelly", 192, (p, px) => ThemeArt.Jelly(p, px), size, home, tint).rectTransform;
                Glow(Fade(tint, 0.2f), size * 2.1f, Vector2.zero, jelly);
                moves.Add(t =>
                {
                    float beat = Mathf.Sin(t * 1.7f + phase);
                    jelly.anchoredPosition = home + new Vector2(Mathf.Sin(t * 0.17f + phase) * 130f, Mathf.Sin(t * 0.29f + phase) * 90f + beat * 9f);
                    jelly.localScale = new Vector3(1f + 0.08f * beat, 1f - 0.08f * beat, 1f);
                    jelly.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.3f + phase) * 14f);
                });
            }
            // arms: where they come in from, which way they lean, how big
            var arms = new[]
            {
                new Vector4(-1060f, -640f, -24f, 900f), new Vector4(1060f, -640f, 24f, -900f), new Vector4(-620f, -690f, 8f, 620f), new Vector4(620f, -690f, -8f, -620f),
                new Vector4(-1330f, 210f, -84f, 760f), new Vector4(1330f, 250f, 84f, -760f)
            };
            for (int i = 0; i < arms.Length; i++)
            {
                Vector4 a = arms[i];
                int curl = i % 2 == 0 ? 3 : 4;
                float size = Mathf.Abs(a.w), flip = Mathf.Sign(a.w), phase = i * 1.3f;
                var arm = Pic("arm" + curl, 448, (p, px) => ThemeArt.ArmFrame(curl, p, px), size, new Vector2(a.x, a.y), Hex(0x9AC0C4)).rectTransform;
                arm.pivot = new Vector2(0.56f, 0.02f);
                arm.anchoredPosition = new Vector2(a.x, a.y);
                moves.Add(t =>
                {
                    float sway = Mathf.Sin(t * 0.55f + phase) * 7f + Mathf.Sin(t * 0.9f + phase * 2f) * 3f + 9f * stir * Mathf.Sin(stir * 9f);
                    arm.localEulerAngles = new Vector3(0f, 0f, a.z + sway);
                    arm.localScale = new Vector3(flip * (1f + 0.03f * Mathf.Sin(t * 0.7f + phase)), 1f + 0.04f * Mathf.Sin(t * 0.6f + phase) + 0.08f * stir, 1f);
                });
            }
            Motes(38, null, () => Hex(0xC4FFF6, R(0.4f, 0.85f)), 14f, 44f, new Vector2(0f, 46f), 24f, 0f, false, ThemeArt.Bubble, "bubble");
        }

        // One vast eye in the dark, two dragons at the edges, and green embers over a heap of gold.
        private void BuildDragon()
        {
            var lid = Pic("dragon_lid", 512, ThemeArt.DragonLid, 1240f, new Vector2(0f, 60f), new Color(1f, 1f, 1f, 0.6f));
            var opening = lid.rectTransform;
            var iris = Pic("dragon_iris", 256, ThemeArt.DragonIris, 420f, Vector2.zero, new Color(1f, 1f, 1f, 0.72f), opening).rectTransform;
            moves.Add(t =>
            {
                opening.localScale = new Vector3(1f, Lids(t, 0.3f) * (0.92f + 0.03f * Mathf.Sin(t * 0.6f) + 0.2f * stir), 1f);
                iris.anchoredPosition = new Vector2(Mathf.Clamp(look.x * 0.34f, -230f, 230f), Mathf.Clamp(look.y * 0.09f, -34f, 34f));
                iris.localScale = new Vector3(1f - 0.12f * stir, 1f, 1f);
            });
            Mist(4, Hex(0x04140D, 0.55f), 80f, 300f, 640f);
            Glow(Hex(0x26E884, 0.13f), 1500f, new Vector2(0f, -560f));
            var jaws = Frames("dragon_head", 512, 2, (i, p, px) => ThemeArt.Dragon(p, px, i == 0 ? 0.12f : 1f, ThemeArt.C(0x18A868), ThemeArt.C(0xE8B840)));
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f, phase = i * 2.4f;
                var home = new Vector2(side * 850f, -250f);
                var head = Pic("dragon_head0", 512, (p, px) => ThemeArt.Dragon(p, px, 0.12f, ThemeArt.C(0x18A868), ThemeArt.C(0xE8B840)), 660f, home, Hex(0xB8D8C4));
                var rt = head.rectTransform;
                var fire = new Image[still ? 0 : 9];
                for (int f = 0; f < fire.Length; f++) fire[f] = Glow(Color.clear, 200f, Vector2.zero, rt);
                moves.Add(t =>
                {
                    rt.anchoredPosition = home + new Vector2(side * -18f * Mathf.Sin(t * 0.4f + phase), 14f * Mathf.Sin(t * 0.7f + phase));
                    rt.localScale = new Vector3(-side, 1f, 1f) * (1f + 0.012f * Mathf.Sin(t * 1.1f + phase));
                    rt.localEulerAngles = new Vector3(0f, 0f, 3f * Mathf.Sin(t * 0.5f + phase) + side * -6f * stir);
                    Sprite want = jaws[stir > 0.15f ? 1 : 0];
                    if (want != null && head.enabled && head.sprite != want) head.sprite = want;
                    for (int f = 0; f < fire.Length; f++) // a roar of green fire when the pile burns
                    {
                        float k = Mathf.Repeat(t * 1.9f + f / (float)fire.Length, 1f);
                        fire[f].rectTransform.anchoredPosition = new Vector2(190f + k * 420f, -70f + k * 60f + Mathf.Sin(t * 9f + f * 2f) * 34f * k);
                        fire[f].rectTransform.localScale = Vector3.one * (0.25f + k * 1.1f);
                        fire[f].color = Fade(Color.Lerp(Hex(0xEFFFC0), Hex(0x18C860), k * 1.6f), Mathf.Min(1f, stir * 2.2f) * (1f - k) * 0.75f);
                    }
                });
            }
            for (int i = 0; i < 4; i++) // smaller eyes watching from the cave walls
            {
                var at = new[] { new Vector2(-520f, 380f), new Vector2(560f, 350f), new Vector2(-1020f, 190f), new Vector2(1040f, 160f) }[i];
                float phase = i * 0.27f;
                var eyes = Pic("green_eyes", 128, (p, px) => ThemeArt.OwlEyes(new Vector2(p.x, p.y + (0.3f - Mathf.Abs(p.x)) * 0.4f), px, ThemeArt.C(0x5CFF9A)), 92f - i * 8f, at, new Color(1f, 1f, 1f, 0.8f)).rectTransform;
                moves.Add(t => eyes.localScale = new Vector3(1f, Lids(t, phase) * 0.62f, 1f));
            }
            Twinkles(20, Hex(0xFFF2B0, 0.95f), 18f, 44f, () => new Vector2(R(-1200f, 1200f), R(-680f, -470f)));
            Motes(40, FxSprites.Dot, () => Color.Lerp(Hex(0x2AF08A, 0.9f), Hex(0xE8FF9A, 0.9f), R(0f, 1f)), 6f, 15f, new Vector2(8f, 52f), 26f, 0.8f);
        }

        // The hole is right behind the pile, with its gas racing round it and stars falling in.
        private void BuildHole()
        {
            var centre = new Vector2(0f, 40f);
            for (int i = 0; i < 3; i++)
            {
                var home = new[] { new Vector2(-880f, 330f), new Vector2(930f, -330f), new Vector2(760f, 400f) }[i];
                float phase = i * 2f;
                var planet = i == 0 ? Pic("planet_ringed", 320, (p, px) => ThemeArt.Planet(p, px, ThemeArt.C(0xFFC890), ThemeArt.C(0x7A3A5A), true), 420f, home)
                    : i == 1 ? Pic("planet_blue", 256, (p, px) => ThemeArt.Planet(p, px, ThemeArt.C(0x7AD8FF), ThemeArt.C(0x1C2A8A), false), 210f, home)
                    : Pic("planet_red", 128, (p, px) => ThemeArt.Planet(p, px, ThemeArt.C(0xFF8A6A), ThemeArt.C(0x5A1420), false), 74f, home);
                var rt = planet.rectTransform;
                moves.Add(t => rt.anchoredPosition = home + new Vector2(Mathf.Sin(t * 0.09f + phase) * 34f, Mathf.Cos(t * 0.12f + phase) * 20f));
            }
            RectTransform Gas(Transform parent, Vector2 at)
            {
                var flat = UIBuild.Rect("Gas", parent, Vector2.zero, at);
                flat.localScale = new Vector3(1f, 0.27f, 1f);
                var disc = Pic("gas", 640, (p, px) => ThemeArt.GasDisc(p, 0f), 1900f, Vector2.zero, new Color(1f, 1f, 1f, 0.85f), flat);
                moves.Add(t =>
                {
                    disc.rectTransform.localEulerAngles = new Vector3(0f, 0f, -t * 14f);
                    disc.color = new Color(1f, 1f, 1f, 0.72f + 0.28f * stir);
                });
                return flat;
            }
            // the far half of the gas, then the dark, then the near half in front of it
            RectTransform Half(float side)
            {
                var half = UIBuild.Rect("Half", transform, new Vector2(2000f, 400f), centre + new Vector2(0f, side * 200f));
                half.gameObject.AddComponent<RectMask2D>();
                return half;
            }
            Gas(Half(1f), new Vector2(0f, -200f));
            var core = Pic("hole_core", 512, ThemeArt.HoleCore, 1500f, centre).rectTransform;
            moves.Add(t => core.localScale = Vector3.one * (1f + 0.01f * Mathf.Sin(t * 0.9f) + 0.05f * stir));
            Gas(Half(-1f), new Vector2(0f, 200f));
            int stars = still ? 16 : 54;
            for (int i = 0; i < stars; i++)
            {
                float angle = R(0f, 6.3f), phase = R(0f, 1f), pace = R(0.05f, 0.1f), size = R(5f, 13f);
                Color c = Color.Lerp(Hex(0xFFE8C0), Hex(0xB08AFF), R(0f, 1f));
                var star = Glow(c, size, centre);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * pace + phase, 1f), r = Mathf.Lerp(1300f, 235f, Mathf.Pow(k, 1.6f)), a = angle + 900f / r; // faster and faster round
                    star.rectTransform.anchoredPosition = centre + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.55f);
                    star.rectTransform.localScale = Vector3.one * (1.2f - k * 0.7f + stir * 0.6f);
                    star.color = Fade(c, Mathf.Clamp01(k * 6f) * Mathf.Clamp01((1f - k) * 7f) * 0.9f);
                });
            }
        }

        // A clearing ringed with glowing mushrooms, fireflies wandering through it.
        private void BuildForest()
        {
            Mist(4, Hex(0x58C8C0, 0.13f), -160f, 160f, 620f);
            for (int i = 0; i < 4; i++) // owls
            {
                var at = new[] { new Vector2(-830f, 300f), new Vector2(980f, 250f), new Vector2(-420f, 420f), new Vector2(330f, 440f) }[i];
                float phase = i * 0.31f, size = 96f - i * 9f;
                var eyes = Pic("owl_eyes", 128, (p, px) => ThemeArt.OwlEyes(p, px, ThemeArt.C(0xFFC23A)), size, at).rectTransform;
                moves.Add(t =>
                {
                    eyes.localScale = new Vector3(1f, Lids(t, phase) * (1f + 0.25f * stir), 1f);
                    eyes.anchoredPosition = at + Vector2.ClampMagnitude(look - at, 1f) * 7f; // peering at whoever's turn it is
                });
            }
            Image Shroom(int kind, float size, Vector2 at, float phase, float lean)
            {
                Color cap = ThemeArt.C(new[] { 0x2FD8E8, 0xB45CFF, 0xFF6AB4 }[kind]);
                var glow = Glow(Fade(cap, 0.3f), size * 2.6f, at + new Vector2(0f, size * 0.2f));
                var body = Pic("shroom" + kind, 256, (p, px) => ThemeArt.Mushroom(p, px, cap), size, at);
                body.rectTransform.localEulerAngles = new Vector3(0f, 0f, lean);
                moves.Add(t => glow.color = Fade(cap, 0.2f + 0.16f * Mathf.Sin(t * 1.5f - phase) + 0.45f * stir));
                return body;
            }
            for (int i = 0; i < 16; i++) // the ring: the light runs round it
            {
                float a = Mathf.PI * 0.5f + (i + 0.5f) * Mathf.PI * 2f / 16f, near = 0.5f - 0.5f * Mathf.Sin(a);
                Shroom(i % 3, 62f + 46f * near, new Vector2(Mathf.Cos(a) * 560f, 20f + Mathf.Sin(a) * 236f), a * 2f, R(-9f, 9f));
            }
            Shroom(1, 330f, new Vector2(-1030f, -420f), 0.4f, 7f);
            Shroom(0, 420f, new Vector2(-840f, -520f), 1.2f, -5f);
            Shroom(2, 250f, new Vector2(-640f, -560f), 2.2f, 4f);
            Shroom(0, 300f, new Vector2(1060f, -400f), 0.9f, -8f);
            Shroom(2, 400f, new Vector2(880f, -520f), 1.9f, 5f);
            Shroom(1, 240f, new Vector2(670f, -570f), 2.8f, -4f);
            int flies = still ? 12 : 34;
            for (int i = 0; i < flies; i++)
            {
                Vector2 home = new Vector2(R(-1150f, 1150f), R(-480f, 420f));
                float phase = R(0f, 6.3f), pace = R(0.15f, 0.4f), size = R(12f, 22f), wide = R(60f, 190f);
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

        // The ghost train crosses the viaduct, trailing steam, above a valley full of fog.
        private void BuildTrain()
        {
            const float rail = ThemeArt.RailY * 1000f, period = 19f;
            var train = Holder(new Vector2(0f, rail), Vector2.one);
            var steam = new Image[still ? 6 : 16];
            for (int i = 0; i < steam.Length; i++) steam[i] = Soft(FxSprites.Puff, Color.clear, Vector2.one * 130f, Vector2.zero);
            float At(float t) => Mathf.Repeat(t / period + 0.12f, 1f) * 4200f - 2100f;
            const float big = 270f, small = 190f;
            void Wheel(float x, float size)
            {
                var wheel = Pic("wheel", 128, ThemeArt.TrainWheel, size, new Vector2(x, size * 0.46f), null, train).rectTransform;
                moves.Add(t => wheel.localEulerAngles = new Vector3(0f, 0f, -At(t) / (size * 0.43f) * Mathf.Rad2Deg));
            }
            for (int i = 0; i < 4; i++)
            {
                float x = -240f - i * small;
                Pic("wagon", 256, ThemeArt.Wagon, small, new Vector2(x, small * 0.27f), null, train);
                var lantern = Glow(Hex(0x6AFFE0, 0.6f), 70f, new Vector2(x, 84f), train);
                float phase = i * 1.4f;
                moves.Add(t => lantern.color = Hex(0x6AFFE0, 0.45f + 0.25f * Mathf.Sin(t * 3f + phase) + 0.4f * stir));
                Wheel(x - 52f, 40f);
                Wheel(x + 52f, 40f);
            }
            Pic("engine", 384, ThemeArt.TrainSide, big, new Vector2(0f, big * 0.31f), null, train);
            Wheel(-78f, 68f); Wheel(-6f, 68f); Wheel(58f, 52f);
            var lamp = Glow(Hex(0xFFE7A0, 0.8f), 190f, new Vector2(big * 0.42f, big * 0.4f), train);
            var beam = Pic("train_beam", 128, ThemeArt.LampBeam, 100f, new Vector2(big * 0.42f + 300f, big * 0.4f), null, train);
            beam.rectTransform.sizeDelta = new Vector2(600f, 240f);
            moves.Add(t =>
            {
                float x = At(t);
                train.anchoredPosition = new Vector2(x, rail + Mathf.Abs(Mathf.Sin(t * 9f)) * 1.6f);
                lamp.color = Hex(0xFFE7A0, 0.75f + 0.25f * stir);
                beam.color = Hex(0xFFE7A0, 0.32f + 0.35f * stir);
                for (int i = 0; i < steam.Length; i++) // each puff stays where the chimney was
                {
                    float k = Mathf.Repeat(t * 0.32f + i / (float)steam.Length, 1f), age = k / 0.32f;
                    steam[i].rectTransform.anchoredPosition = new Vector2(x + big * 0.26f - 4200f / period * age, rail + big * 0.62f + k * 170f + Mathf.Sin(i * 2.3f) * 16f);
                    steam[i].rectTransform.localScale = Vector3.one * (0.35f + k * 1.9f);
                    steam[i].color = Hex(0xA8F5E8, 0.42f * (1f - k) * Mathf.Clamp01(k * 12f) * (1f + stir));
                }
            });
            for (int i = 0; i < 7; i++) // bats across the moon
            {
                float phase = i * 0.9f, size = R(26f, 48f), pace = R(26f, 48f);
                var bat = Soft(FxSprites.Bat, Hex(0x02060C, 0.95f), Vector2.one * size, Vector2.zero).rectTransform;
                moves.Add(t =>
                {
                    bat.anchoredPosition = new Vector2(1300f - Mathf.Repeat(t * pace + i * 370f, 2600f), 400f + Mathf.Sin(t * 0.8f + phase) * 70f - i * 14f);
                    bat.localScale = new Vector3(1f, 0.55f + 0.45f * Mathf.Sin(t * 11f + phase), 1f);
                });
            }
            Mist(6, Hex(0x3FA8A4, 0.2f), -360f, 170f, 700f);
            Motes(18, FxSprites.Dot, () => Hex(0x7AFFE4, R(0.4f, 0.9f)), 8f, 20f, new Vector2(6f, 22f), 40f, 0.9f); // wandering spirits
        }

        // Koi swim through the air round the pile, lanterns rise, and petals fall across a red moon.
        private void BuildMoon()
        {
            for (int i = 0; i < (still ? 6 : 11); i++)
            {
                float x = R(-1150f, 1150f) - 60f, phase = R(0f, 1f), size = R(70f, 150f), pace = size / 150f * 0.026f, sway = R(0f, 6.3f);
                var lantern = Pic("lantern", 192, ThemeArt.Lantern, size, Vector2.zero).rectTransform;
                var glow = Glow(Hex(0xFF7A3A, 0.3f), size * 2.2f, Vector2.zero, lantern);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * pace + phase, 1f);
                    lantern.anchoredPosition = new Vector2(x + Mathf.Sin(t * 0.3f + sway) * 40f, -820f + k * 1640f);
                    lantern.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.8f + sway) * 5f);
                    glow.color = Hex(0xFF7A3A, 0.24f + 0.08f * Mathf.Sin(t * 5f + sway) + 0.4f * stir);
                });
            }
            Mist(3, Hex(0x3A0610, 0.4f), -210f, 60f, 520f);
            Color white = ThemeArt.C(0xFFF6EC);
            for (int i = 0; i < 4; i++)
            {
                Color patch = ThemeArt.C(new[] { 0xC8162C, 0xF08A1E, 0x1C1420, 0xC8162C }[i]), body = i == 3 ? ThemeArt.C(0xF6C860) : white;
                int kind = i;
                var frames = Frames("koi" + kind + "_", 224, 6, (f, p, px) => ThemeArt.Koi(p, px, f / 6f, patch, body));
                var fish = Pic("koi" + kind + "_0", 224, (p, px) => ThemeArt.Koi(p, px, 0f, patch, body), 236f - i * 14f, Vector2.zero, new Color(1f, 1f, 1f, 0.82f));
                var rt = fish.rectTransform;
                float start = i * Mathf.PI * 0.5f, wide = i % 2 == 0 ? 620f : 500f, tall = i % 2 == 0 ? 300f : 230f;
                moves.Add(t =>
                {
                    float a = start - t * 0.21f;
                    var at = new Vector2(Mathf.Cos(a) * wide, 20f + Mathf.Sin(a) * tall);
                    var way = new Vector2(Mathf.Sin(a) * wide, -Mathf.Cos(a) * tall);
                    rt.anchoredPosition = at;
                    rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                    Sprite want = frames[Mathf.FloorToInt(Mathf.Repeat(t * (7f + 8f * stir) + kind * 2, 6f))];
                    if (want != null && fish.enabled) fish.sprite = want;
                });
            }
            Motes(32, FxSprites.Petal, () => Color.Lerp(Hex(0xFF8A9A, 0.9f), Hex(0xC81E38, 0.9f), R(0f, 1f)), 16f, 34f, new Vector2(-34f, -52f), 46f, 0f, true);
        }

        // A great winged scarab over the pile, carved signs turning round it, and gold dust on the wind.
        private void BuildGold()
        {
            var ring = Holder(new Vector2(0f, -20f), new Vector2(1f, 0.46f));
            var signs = Pic("sign_ring", 768, (p, px) => ThemeArt.RuneRing(p, px, true), 1500f, Vector2.zero, Hex(0xFFD36A, 0.6f), ring);
            moves.Add(t =>
            {
                signs.rectTransform.localEulerAngles = new Vector3(0f, 0f, t * 5f);
                signs.color = Hex(0xFFD36A, 0.48f + 0.12f * Mathf.Sin(t * 0.9f) + 0.4f * stir);
            });
            var home = new Vector2(0f, 90f);
            var halo = Glow(Hex(0xFFB030, 0.16f), 1300f, home);
            var scarab = Pic("great_scarab", 512, (p, px) => ThemeArt.Scarab(p, px, 1f), 860f, home, new Color(0.72f, 0.66f, 0.62f, 0.62f)).rectTransform;
            moves.Add(t =>
            {
                scarab.anchoredPosition = home + new Vector2(0f, Mathf.Sin(t * 0.7f) * 16f);
                scarab.localScale = new Vector3(1f - 0.05f * (1f + Mathf.Sin(t * 1.4f)) + 0.08f * stir, 1f, 1f);
                halo.color = Hex(0xFFB030, 0.14f + 0.05f * Mathf.Sin(t * 1.1f) + 0.3f * stir);
            });
            for (int i = 0; i < (still ? 3 : 6); i++) // its children
            {
                float phase = i * 1.05f, size = R(56f, 92f), wide = R(700f, 1050f), tall = R(260f, 420f), pace = R(0.1f, 0.17f);
                var bug = Pic("small_scarab", 128, (p, px) => ThemeArt.Scarab(p, px, 1f), size, Vector2.zero).rectTransform;
                moves.Add(t =>
                {
                    float a = t * pace + phase;
                    bug.anchoredPosition = new Vector2(Mathf.Sin(a) * wide, 40f + Mathf.Sin(a * 2f + phase) * tall);
                    bug.localEulerAngles = new Vector3(0f, 0f, -Mathf.Cos(a) * 34f);
                    bug.localScale = new Vector3(0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 8f + phase)), 1f, 1f);
                });
            }
            Mist(4, Hex(0xC88A4A, 0.13f), -420f, 130f, 620f);
            Motes(44, FxSprites.Dot, () => Hex(0xFFD88A, R(0.3f, 0.9f)), 4f, 11f, new Vector2(64f, 10f), 24f, 0.7f);
            Twinkles(10, Hex(0xFFF6D0, 0.9f), 24f, 54f, () => new Vector2(R(-1100f, 1100f), R(-300f, 420f)));
        }

        // Paper cranes over cut-paper hills, paper clouds, and stars hanging on strings.
        private void BuildPaper()
        {
            for (int i = 0; i < 5; i++)
            {
                float y = new[] { 330f, 210f, 400f, 90f, 260f }[i], size = R(220f, 380f), pace = R(7f, 15f), from = i * 560f;
                Color tint = i % 2 == 0 ? Hex(0xC88AB0) : Hex(0xA878B8);
                var cloud = Pic("paper_cloud", 256, ThemeArt.PaperCloud, size, Vector2.zero, tint).rectTransform;
                moves.Add(t => cloud.anchoredPosition = new Vector2(Mathf.Repeat(t * pace + from, 2900f) - 1450f, y));
            }
            Color[] papers = { Hex(0xFFE0B0), Hex(0xFF9A8A), Hex(0x8AD8D0), Hex(0xF6B8D8), Hex(0xB8A8FF) };
            for (int i = 0; i < 9; i++)
            {
                float x = -1120f + i * 280f, drop = 130f + 110f * Mathf.Abs(Mathf.Sin(i * 2.3f)), phase = i * 1.1f, size = 54f + 20f * (i % 3);
                var string_ = Holder(new Vector2(x, 760f), Vector2.one);
                Soft(null, Hex(0xE8D0E0, 0.35f), new Vector2(2f, drop + 220f), new Vector2(0f, -(drop + 220f) * 0.5f), string_);
                var star = Pic("paper_star", 128, ThemeArt.PaperStar, size, new Vector2(0f, -drop - 220f - size * 0.4f), papers[i % 5], string_).rectTransform;
                moves.Add(t =>
                {
                    string_.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.6f + phase) * (3f + 4f * stir));
                    star.localScale = new Vector3(Mathf.Cos(t * 0.5f + phase), 1f, 1f); // turning on its string
                });
            }
            var wings = Frames("crane", 256, BurnArt.CraneFrames, (f, p, px) => ThemeArt.Crane(p, px, f / (BurnArt.CraneFrames - 1f), Color.white));
            for (int i = 0; i < 9; i++)
            {
                float y = R(-260f, 400f), size = R(100f, 215f), pace = size * 0.42f, from = i * 317f, phase = R(0f, 6.3f);
                var crane = Pic("crane2", 256, (p, px) => ThemeArt.Crane(p, px, 0.5f, Color.white), size, Vector2.zero, papers[i % 5]);
                var rt = crane.rectTransform;
                moves.Add(t =>
                {
                    rt.anchoredPosition = new Vector2(Mathf.Repeat(t * pace + from, 2800f) - 1400f, y + Mathf.Sin(t * 0.7f + phase) * 46f + 60f * stir);
                    rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Cos(t * 0.7f + phase) * 7f);
                    Sprite want = wings[Mathf.RoundToInt((0.5f + 0.5f * Mathf.Sin(t * (3.4f + 3f * stir) + phase)) * (BurnArt.CraneFrames - 1))];
                    if (want != null && crane.enabled) crane.sprite = want;
                });
            }
            Motes(22, FxSprites.Petal, () => Hex(0xFFC8D8, 0.85f), 14f, 28f, new Vector2(26f, -34f), 40f, 0f, true);
        }

        // Islands hanging in the dusk, water falling off them into the clouds.
        private void BuildIsles()
        {
            Mist(5, Hex(0xFFC0D0, 0.13f), -150f, 260f, 560f);
            var spots = new[]
            {
                new Vector4(-840f, 250f, 400f, 0f), new Vector4(850f, 270f, 380f, 1f), new Vector4(-960f, -250f, 330f, 1f), new Vector4(960f, -260f, 360f, 0f),
                new Vector4(330f, 440f, 170f, 2f), new Vector4(-300f, 420f, 150f, 2f)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                Vector4 s = spots[i];
                int kind = (int)s.w;
                float phase = i * 1.7f;
                var isle = Holder(new Vector2(s.x, s.y), Vector2.one);
                if (i < 4 && !still)
                    for (int d = 0; d < 7; d++) // the waterfall
                    {
                        float offset = d / 7f, x = s.z * (i % 2 == 0 ? 0.3f : -0.3f);
                        var drop = Soft(FxSprites.Dot, Color.clear, new Vector2(26f, 130f), Vector2.zero, isle);
                        moves.Add(t =>
                        {
                            float k = Mathf.Repeat(t * 0.55f + offset, 1f);
                            drop.rectTransform.anchoredPosition = new Vector2(x, -10f - k * k * 330f);
                            drop.rectTransform.localScale = new Vector3(0.7f + k * 1.4f, 1f, 1f);
                            drop.color = Hex(0xD8F6FF, 0.55f * (1f - k) * Mathf.Clamp01(k * 9f));
                        });
                    }
                Pic("isle" + kind, 384, (p, px) => ThemeArt.Island(p, px, kind), s.z, Vector2.zero, null, isle);
                moves.Add(t => isle.anchoredPosition = new Vector2(s.x + Mathf.Sin(t * 0.21f + phase) * 12f, s.y + Mathf.Sin(t * 0.5f + phase) * 17f + 22f * stir));
            }
            // broken pieces circling the pile
            for (int i = 0; i < 12; i++)
            {
                float start = i * Mathf.PI * 2f / 12f, size = R(46f, 96f), spin = R(-14f, 14f);
                bool gem = i % 3 == 0;
                var rock = gem ? Pic("sky_gem", 128, ThemeArt.Gem, size * 0.7f, Vector2.zero, Hex(0x6AE8FF, 0.9f)) : Pic("isle2", 384, (p, px) => ThemeArt.Island(p, px, 2), size, Vector2.zero, Hex(0xD8D0F0, 0.9f));
                Image glow = gem ? Glow(Hex(0x5AE0FF, 0.3f), size * 2.6f, Vector2.zero, rock.transform) : null;
                moves.Add(t =>
                {
                    float a = start + t * 0.09f, near = 0.5f - 0.5f * Mathf.Sin(a);
                    rock.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a) * 590f, 30f + Mathf.Sin(a) * 250f + Mathf.Sin(t * 0.9f + start * 3f) * 12f);
                    rock.rectTransform.localScale = Vector3.one * (0.7f + 0.5f * near);
                    if (gem) rock.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.5f + start) * spin);
                    if (glow != null) glow.color = Hex(0x5AE0FF, 0.26f + 0.1f * Mathf.Sin(t * 2f + start) + 0.5f * stir);
                });
            }
            Motes(30, FxSprites.Dot, () => Color.Lerp(Hex(0xFFF0C8, 0.9f), Hex(0x9AF0FF, 0.9f), R(0f, 1f)), 5f, 13f, new Vector2(12f, 20f), 30f, 0.8f);
        }

        // Rings of runes turning on the floor, candles hanging in the air.
        private void BuildCircle()
        {
            var floor = Holder(new Vector2(0f, 10f), new Vector2(1f, 0.52f));
            var pool = Glow(Hex(0x8A4CFF, 0.3f), 1700f, Vector2.zero, floor);
            var outer = Pic("rune_ring", 768, (p, px) => ThemeArt.RuneRing(p, px, false), 1560f, Vector2.zero, null, floor);
            var star = Pic("star_ring", 640, ThemeArt.StarRing, 1080f, Vector2.zero, null, floor);
            var inner = Pic("rune_ring", 768, (p, px) => ThemeArt.RuneRing(p, px, false), 760f, Vector2.zero, null, floor);
            moves.Add(t =>
            {
                outer.rectTransform.localEulerAngles = new Vector3(0f, 0f, t * 4f);
                star.rectTransform.localEulerAngles = new Vector3(0f, 0f, -t * 6f);
                inner.rectTransform.localEulerAngles = new Vector3(0f, 0f, t * 9f);
                float beat = 0.08f * Mathf.Sin(t * 1.2f) + 0.35f * stir;
                outer.color = Hex(0xC79AFF, 0.62f + beat);
                star.color = Hex(0xFFD98A, 0.5f + beat);
                inner.color = Hex(0x8AE0FF, 0.5f + beat);
                pool.color = Hex(0x8A4CFF, 0.26f + beat);
            });
            for (int i = 0; i < 8; i++) // crystals riding the outer ring
            {
                float start = i * Mathf.PI / 4f;
                Color tint = i % 2 == 0 ? Hex(0xB07AFF) : Hex(0x6AD8FF);
                var gem = Pic("sky_gem", 128, ThemeArt.Gem, 58f, Vector2.zero, tint).rectTransform;
                Glow(Fade(tint, 0.34f), 170f, Vector2.zero, gem);
                moves.Add(t =>
                {
                    float a = start + t * 0.07f;
                    gem.anchoredPosition = new Vector2(Mathf.Cos(a) * 790f, 40f + Mathf.Sin(a) * 410f + Mathf.Sin(t * 1.1f + start) * 16f + 40f * stir);
                });
            }
            for (int i = 0; i < 6 * (still ? 1 : 3); i++) // runes floating up out of the floor
            {
                int which = i % 6 + 50;
                float x = R(-820f, 820f), phase = R(0f, 1f), pace = R(0.05f, 0.09f), size = R(34f, 60f);
                Color tint = i % 3 == 0 ? Hex(0xFFD98A) : i % 3 == 1 ? Hex(0xC79AFF) : Hex(0x8AE0FF);
                var rune = Pic("rune" + which, 96, (p, px) => ThemeArt.OneRune(p, px, which), size, Vector2.zero, tint);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * pace + phase, 1f);
                    rune.rectTransform.anchoredPosition = new Vector2(x + Mathf.Sin(t * 0.5f + phase * 6f) * 22f, -330f + k * 760f);
                    rune.color = Fade(tint, Mathf.Sin(k * Mathf.PI) * (0.55f + 0.45f * stir));
                });
            }
            float[] round = { 0f, 25f, 47f, 66f }; // degrees up or down from the side
            for (int i = 0; i < 14; i++) // candles just outside the ring, the same on the left and right, and above and below
            {
                int row = (i / 2 + 1) / 2;
                float side = i % 2 == 0 ? -1f : 1f, up = i / 2 % 2 == 0 ? -1f : 1f, a = round[row] * Mathf.Deg2Rad, phase = i * 1.3f, size = 112f - row * 9f;
                var home = new Vector2(side * Mathf.Cos(a) * 900f, 10f + up * Mathf.Sin(a) * 490f);
                var candle = Pic("candle", 128, ThemeArt.Candle, size, home).rectTransform;
                var flame = Pic("flame", 96, ThemeArt.CandleFlame, size * 1.5f, new Vector2(0f, size * 0.24f), null, candle).rectTransform;
                moves.Add(t =>
                {
                    candle.anchoredPosition = home + new Vector2(0f, Mathf.Sin(t * 0.6f + row * 1.1f) * 10f); // matching candles bob together
                    float lick = Mathf.Sin(t * 11f + phase) * 0.05f + Mathf.Sin(t * 17f + phase * 2f) * 0.04f;
                    flame.localScale = new Vector3(1f - lick, 1f + lick * 1.6f + 0.5f * stir, 1f);
                });
            }
        }
    }
}
