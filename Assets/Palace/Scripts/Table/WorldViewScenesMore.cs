using System;
using System.Collections.Generic;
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
            Backdrop(0.05f, new Vector4(0.25f, 1.3f, 6f, 0f));
            Color[] sweets = { Hex(0xFF4C98), Hex(0x3CC8B4), Hex(0xFFB52E), Hex(0x8A6AF0) };
            for (int i = 0; i < 12; i++) // the ring of sweets
            {
                float start = i * Mathf.PI * 2f / 12f;
                bool round = i % 2 == 0;
                var rt = Piece((round ? "gob_" : "wrapped_") + i % 4, round ? 74f : 124f, Vector2.zero).rectTransform;
                moves.Add(t =>
                {
                    float a = start + rush * 0.1f, near = 0.5f - 0.5f * Mathf.Sin(a);
                    rt.anchoredPosition = new Vector2(Mathf.Cos(a) * 600f, 15f + Mathf.Sin(a) * 255f + Mathf.Sin(t * 1.3f + start * 3f) * 12f + 34f * stir);
                    rt.localScale = Vector3.one * (0.75f + 0.45f * near);
                    rt.localEulerAngles = new Vector3(0f, 0f, round ? rush * 26f + start * 57f : Mathf.Sin(t * 0.7f + start) * 30f);
                });
            }
            var spots = new (float x, float y, float size, int kind)[]
            {
                (-1210f, -520f, 620f, 3), (1215f, -500f, 600f, 1), (-960f, -640f, 560f, 0), (980f, -640f, 540f, 2), (-700f, -720f, 430f, 1)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var (x, y, size, kind) = spots[i];
                float phase = i * 1.1f, lean = x < 0f ? 4f : -4f;
                var pop = Piece("lolly_" + kind, size, Vector2.zero).rectTransform;
                pop.pivot = new Vector2(0.5f, 0.02f);
                moves.Add(t =>
                {
                    pop.anchoredPosition = Seen(new Vector2(x, y), 0.8f);
                    pop.localEulerAngles = new Vector3(0f, 0f, lean + Mathf.Sin(t * 0.8f + phase) * 3.5f + stir * 9f * Mathf.Sin(stir * 14f));
                });
            }
            Motes(42, FxSprites.Streak, () => Color.Lerp(sweets[rng.Next(4)], Color.white, 0.25f), 26f, 40f, new Vector2(-6f, -58f), 20f, 0f, true); // sprinkles
            Twinkles(14, Hex(0xFFFFFF, 0.9f), 18f, 40f, Spot);
        }

        // Wheels whose teeth really meet, round a great dial that keeps the real time. Its heart beats once a second.
        private void BuildClock()
        {
            Backdrop(0f, new Vector4(0.12f, 2.4f, 0f, 0f));
            var centre = new Vector2(0f, 40f);
            // each side is one train: the first wheel drives the ones that touch it. The degrees say where on it they touch.
            Train(new Vector2(-1020f, 300f), 36, 5f, (18, 35f, 0), (26, 265f, 0), (18, -40f, 2));
            Train(new Vector2(1070f, -260f), 44, -4f, (26, 95f, 0), (18, 215f, 0), (18, 150f, 1));

            var glow = Glow(Color.clear, 620f, centre);
            var balance = Piece("clock_balance", 470f, centre).rectTransform;
            var heart = LivingPiece("clock_heart", 150f, centre, 0f).rectTransform;
            var hour = Hand("hand_hour", 290f, centre);
            var minute = Hand("hand_minute", 260f, centre);
            DateTime now = DateTime.Now;
            float opened = Time.unscaledTime, minutes = now.Hour * 60f + now.Minute + now.Second / 60f;
            moves.Add(t =>
            {
                float m = still ? 610f : minutes + (t - opened) / 60f, spin = stir * stir * 360f; // the hands whirl when the pile burns
                minute.localEulerAngles = new Vector3(0f, 0f, -m * 6f - spin);
                hour.localEulerAngles = new Vector3(0f, 0f, -m * 0.5f - spin);
                balance.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * Mathf.PI) * (110f + 60f * stir));
                float k = Mathf.Repeat(t, 1f), beat = Mathf.Exp(-k * 9f) + 0.6f * Mathf.Exp(-Mathf.Abs(k - 0.22f) * 16f);
                heart.localScale = Vector3.one * (1f + 0.09f * beat + 0.12f * stir);
                glow.color = Hex(0xFF2A40, 0.10f + 0.22f * beat + 0.35f * stir);
            });
            Smoke(new Vector2(-560f, -470f), new Vector2(120f, 460f), 90f, 420f, 7, Hex(0xE8C8A8, 0.10f), 9f);
            Smoke(new Vector2(760f, -520f), new Vector2(-90f, 480f), 90f, 420f, 7, Hex(0xE8C8A8, 0.10f), 10f);
            Motes(26, FxSprites.Dot, () => Color.Lerp(Hex(0xFFB040, 0.9f), Hex(0xFFF0B0, 0.9f), R(0f, 1f)), 4f, 10f, new Vector2(10f, 44f), 24f, 0.9f);
        }

        private RectTransform Hand(string name, float width, Vector2 at)
        {
            var hand = Piece(name, width, at).rectTransform;
            hand.pivot = new Vector2(0.5f, 0.16f / (0.5f * hand.sizeDelta.y / hand.sizeDelta.x));
            return hand;
        }

        // Clock wheels that mesh. All teeth are the same size, so a wheel is as big as its number of teeth.
        private void Train(Vector2 at, int teeth, float speed, params (int teeth, float where, int from)[] more)
        {
            var wheels = new List<(RectTransform rt, int teeth, Vector2 at, int from, float where)> { (Cog(teeth, at), teeth, at, -1, 0f) };
            foreach (var (n, where, from) in more)
            {
                float a = where * Mathf.Deg2Rad;
                var spot = wheels[from].at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 10f * (n + wheels[from].teeth);
                wheels.Add((Cog(n, spot), n, spot, from, where));
            }
            var angles = new float[wheels.Count];
            moves.Add(t =>
            {
                angles[0] = rush * speed;
                for (int i = 0; i < wheels.Count; i++)
                {
                    var w = wheels[i];
                    if (i > 0) angles[i] = w.where + 180f - 180f / w.teeth + (w.where - angles[w.from]) * wheels[w.from].teeth / w.teeth; // a tooth here meets a gap there
                    w.rt.localEulerAngles = new Vector3(0f, 0f, angles[i]);
                }
            });
        }

        private RectTransform Cog(int teeth, Vector2 at)
        {
            float width = 21.2f * (teeth + 2f); // the picture is a touch wider than the wheel
            Soft(FxSprites.Dot, new Color(0.04f, 0.01f, 0f, 0.55f), Vector2.one * width * 1.22f, at + new Vector2(14f, -20f));
            return Piece("cog_" + teeth, width, at).rectTransform;
        }

        // The road runs towards you under a striped sun, palms and gates of light rushing by.
        private void BuildDrive()
        {
            Backdrop(0.06f, new Vector4(0.22f, 2.2f, 0f, 14f));
            const float horizon = -30f;
            for (int i = 0; i < 12; i++) // lines across the road, coming nearer
            {
                var line = Soft(null, Color.clear, new Vector2(3000f, 3f), Vector2.zero);
                var halo = Soft(FxSprites.Dot, Color.clear, new Vector2(3600f, 34f), Vector2.zero);
                float offset = i / 12f;
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * 0.085f + offset, 1f), y = horizon - 6f * Mathf.Pow(125f, k);
                    line.rectTransform.anchoredPosition = halo.rectTransform.anchoredPosition = new Vector2(0f, y);
                    line.rectTransform.localScale = new Vector3(1f, 0.4f + k * 1.4f, 1f);
                    line.color = Hex(0xFF8AF0, Mathf.Clamp01(k * 4f) * (0.75f + 0.25f * stir));
                    halo.color = Hex(0xFF3AD0, Mathf.Clamp01(k * 4f) * (0.24f + 0.3f * stir));
                });
            }
            int trees = still ? 6 : 12;
            for (int i = 0; i < trees; i++) // the farthest is drawn first, so each keeps its place in line as they go by
            {
                float side = i % 2 == 0 ? -1f : 1f, offset = (i / 2) / (trees / 2f) + (i % 2) * 0.5f / (trees / 2f);
                var mirror = Piece("drive_palm", 1250f, Vector2.zero);
                var palm = Piece("drive_palm", 1250f, Vector2.zero);
                palm.rectTransform.pivot = mirror.rectTransform.pivot = new Vector2(0.45f, 0.055f);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * 0.05f + offset, 1f), near = Mathf.Pow(40f, k) / 40f, sway = Mathf.Sin(t * 0.9f + offset * 9f) * 0.8f;
                    var at = new Vector2(side * (90f + near * 1750f), horizon - near * 480f);
                    palm.rectTransform.anchoredPosition = mirror.rectTransform.anchoredPosition = at;
                    palm.rectTransform.localScale = new Vector3(side * near, near, 1f);
                    mirror.rectTransform.localScale = new Vector3(side * near, -near, 1f);
                    palm.rectTransform.localEulerAngles = new Vector3(0f, 0f, sway);
                    float shown = Mathf.Clamp01(k * 5f);
                    palm.color = Fade(Color.Lerp(Hex(0xC060C8), Color.white, near * 4f), shown);
                    mirror.color = new Color(0.6f, 0.5f, 0.9f, 0.20f * shown);
                });
            }
            Color[] lights = { Hex(0x38E0FF), Hex(0xFF4AC8), Hex(0xFFB040) };
            for (int i = 0; i < 3; i++) // gates over the road
            {
                float offset = i / 3f;
                Color tint = lights[i];
                var gate = LivingPiece("drive_gate", 3000f, Vector2.zero, 0f, default, true);
                gate.rectTransform.pivot = new Vector2(0.5f, 0f);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * 0.05f + offset + 0.04f, 1f), near = Mathf.Pow(40f, k) / 40f;
                    gate.rectTransform.anchoredPosition = new Vector2(0f, horizon - near * 480f);
                    gate.rectTransform.localScale = Vector3.one * near;
                    gate.color = Fade(tint, Mathf.Clamp01(k * 5f) * (0.55f + 0.45f * stir) * Mathf.Clamp01((1f - near) * 5f));
                });
            }
            // somebody ahead, weaving from lane to lane
            var trail = Soft(FxSprites.Dot, Color.clear, new Vector2(270f, 150f), Vector2.zero);
            var car = Piece("drive_car", 230f, Vector2.zero).rectTransform;
            moves.Add(t =>
            {
                float lane = Mathf.Sin(t * 0.23f) + 0.35f * Mathf.Sin(t * 0.61f), far = 0.8f + 0.2f * Mathf.Sin(t * 0.17f) - 0.3f * stir;
                car.anchoredPosition = new Vector2(lane * 330f, horizon - 150f * far + Mathf.Sin(t * 17f) * 0.8f);
                car.localScale = Vector3.one * far;
                car.localEulerAngles = new Vector3(0f, 0f, -Mathf.Cos(t * 0.23f) * 1.6f);
                trail.rectTransform.anchoredPosition = car.anchoredPosition + new Vector2(0f, -86f * far);
                trail.color = Hex(0xFF1C48, 0.42f + 0.3f * stir);
            });
            ShootingStars(still ? 1 : 3, Hex(0xFFF0FF), 260f);
            Motes(22, FxSprites.Dot, () => R(0f, 1f) < 0.5f ? Hex(0xFF8AE8, 0.8f) : Hex(0x7AF0FF, 0.8f), 5f, 12f, new Vector2(0f, 14f), 26f, 0.9f);
        }

        // The cave looks out on the northern lights; a giant snow crystal turns behind the cards and snow blows in.
        private void BuildFrost()
        {
            Backdrop(0.06f, new Vector4(0.30f, 0.8f, 7f, 0f));
            var flake = LivingPiece("frost_flake", 780f, new Vector2(0f, 40f), 0f, default, true);
            Turning(flake.rectTransform, 5f);
            moves.Add(t => flake.color = Hex(0xBFE8FF, 0.36f + 0.08f * Mathf.Sin(t * 0.9f) + 0.55f * stir));
            Twinkles(18, Hex(0xE8FFFF, 0.95f), 18f, 46f, () => new Vector2((R(0f, 1f) < 0.5f ? -1f : 1f) * R(640f, 1220f), R(-560f, 480f)));
            Motes(14, FxSprites.Snowflake, () => Hex(0xE8FAFF, R(0.5f, 0.95f)), 20f, 42f, new Vector2(-14f, -40f), 40f, 0f, true);
            Motes(60, FxSprites.Dot, () => Hex(0xFFFFFF, R(0.35f, 0.85f)), 5f, 12f, new Vector2(-22f, -52f), 34f, 0f);
        }

        // Lava pours off the cliffs and birds of fire wheel round the mountain, which roars when the pile burns.
        private void BuildFire()
        {
            Backdrop(0.5f, new Vector4(0.16f, 2.3f, 5f, 8f), default, new Vector4(0.0015f, 15f, 2.6f, 0.62f));
            var mouth = new Vector2(0f, 440f);
            Smoke(mouth, new Vector2(130f, 430f), 100f, 480f, 8, Hex(0x2A0C10, 0.5f), 12f, 0.12f);
            var glow = Glow(Color.clear, 700f, mouth);
            moves.Add(t => glow.color = Hex(0xFF7A1E, 0.22f + 0.08f * Mathf.Sin(t * 2.1f) * Mathf.Sin(t * 3.7f) + 0.5f * stir));
            for (int i = 0; i < (still ? 14 : 44); i++) // thrown up out of the crater, falling back in an arc
            {
                float phase = R(0f, 1f), side = R(-330f, 330f), high = R(90f, 280f), pace = R(0.35f, 0.6f), size = R(6f, 18f);
                var spark = Glow(Color.clear, size, mouth);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * pace + phase, 1f), power = 1f + 0.8f * stir;
                    spark.rectTransform.anchoredPosition = Seen(mouth + new Vector2(side * k * power, (high * 4f * k * (1f - k) - 260f * k * k) * power), 0.12f);
                    spark.color = Fade(Color.Lerp(Hex(0xFFF2A8), Hex(0xFF3A0A), k * 1.4f), Mathf.Clamp01((1f - k) * 3f));
                });
            }
            for (int i = 0; i < (still ? 3 : 5); i++)
            {
                float unit = new[] { 104f, 62f, 82f, 50f, 70f }[i], wide = new[] { 760f, 520f, 960f, 420f, 640f }[i], tall = new[] { 150f, 90f, 190f, 60f, 130f }[i];
                float y = new[] { 210f, 380f, 300f, 470f, 90f }[i], start = i * 2.1f, way = i % 2 == 0 ? 1f : -1f, beat = R(4.4f, 5.6f);
                var bird = Holder(Vector2.zero, Vector2.one);
                Glow(Hex(0xFF7A1E, 0.20f), unit * 5f, Vector2.zero, bird);
                RectTransform Wing(Color tint)
                {
                    var wing = Piece("firebird_wing", 2.3f * unit, Vector2.zero, tint, bird).rectTransform;
                    wing.pivot = new Vector2(0.639f, 0.126f); // the shoulder
                    wing.anchoredPosition = new Vector2(0.70f, -0.02f) * unit;
                    return wing;
                }
                var far = Wing(Hex(0xC05030));
                Piece("firebird_body", 3.4f * unit, Vector2.zero, null, bird);
                var near = Wing(Color.white);
                moves.Add(t =>
                {
                    float a = start + rush * 0.2f * way, over = -Mathf.Sin(a) * way, up = Mathf.Cos(a) * way * tall / wide, flap = Mathf.Sin(rush * beat + start);
                    float size = 0.86f - 0.18f * Mathf.Sin(a), turned = Mathf.Clamp(over * 3f, -1f, 1f); // swings round at each end of the loop
                    bird.anchoredPosition = Seen(new Vector2(Mathf.Cos(a) * wide, y + Mathf.Sin(a) * tall - flap * unit * 0.12f), 0.3f);
                    bird.localScale = new Vector3(turned * size, size, 1f);
                    bird.localEulerAngles = new Vector3(0f, 0f, turned * Mathf.Atan(up) * Mathf.Rad2Deg);
                    near.localScale = new Vector3(1f, 0.30f + 0.70f * flap, 1f);
                    far.localScale = new Vector3(0.94f, 0.40f + 0.60f * flap, 1f);
                    near.localEulerAngles = new Vector3(0f, 0f, 10f * flap);
                    far.localEulerAngles = new Vector3(0f, 0f, -14f + 10f * flap);
                });
            }
            Motes(56, FxSprites.Dot, () => Color.Lerp(Hex(0xFF5A14, 0.95f), Hex(0xFFE08A, 0.95f), R(0f, 1f)), 4f, 12f, new Vector2(14f, 74f), 30f, 0.7f);
        }

        // The big wheel turns behind the cards, balloons float over the tents, and fireworks go up.
        private void BuildCarnival()
        {
            Backdrop(0.05f, new Vector4(0.32f, 2.6f, 26f, 11f));
            Fireworks(still ? 1 : 3, new[] { Hex(0xFF6A8A), Hex(0x5AD8F0), Hex(0xFFD05A), Hex(0xB48AFF) });
            var centre = new Vector2(0f, 60f);
            var wheel = Holder(centre, Vector2.one);
            LivingPiece("big_wheel", 990f, Vector2.zero, 0f, new Vector4(0.75f, 5f, 40f, 40f), false, wheel);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                var hook = UIBuild.Rect("Hook", wheel, Vector2.zero, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 455f);
                Piece("cabin_" + i % 4, 104f, new Vector2(0f, -38f), null, hook);
                moves.Add(t => hook.localEulerAngles = new Vector3(0f, 0f, -wheel.localEulerAngles.z + Mathf.Sin(t * 1.4f + i) * 4f)); // they always hang upright
            }
            Turning(wheel, 4f);
            for (int i = 0; i < 4; i++) // balloons
            {
                var home = new[] { new Vector2(-790f, 250f), new Vector2(800f, 290f), new Vector2(-500f, 430f), new Vector2(590f, 450f) }[i];
                float size = new[] { 340f, 300f, 160f, 180f }[i], phase = i * 1.8f, near = i < 2 ? 0.5f : 0.35f;
                var balloon = Holder(home, Vector2.one);
                var warm = Glow(Color.clear, size * 1.5f, new Vector2(0f, size * 0.05f), balloon);
                var silk = Piece("balloon_" + i, size, Vector2.zero, null, balloon);
                var flame = Glow(Color.clear, size * 0.34f, new Vector2(0f, -size * 0.29f), balloon);
                moves.Add(t =>
                {
                    balloon.anchoredPosition = Seen(home + new Vector2(Mathf.Sin(t * 0.13f + phase) * 70f, Mathf.Sin(t * 0.31f + phase) * 26f), near);
                    balloon.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.4f + phase) * 2.5f);
                    float burn = Mathf.Clamp01(Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 0.9f + phase), 6f) + stir); // the burner roars now and then and lights the silk
                    flame.color = Hex(0xFFC04A, 0.35f + 0.65f * burn);
                    warm.color = Hex(0xFFA04A, 0.05f + 0.16f * burn);
                    silk.color = Color.Lerp(new Color(0.80f, 0.78f, 0.88f), Color.white, burn);
                });
            }
            Color[] paints = { Hex(0xFF5A7A), Hex(0x3CC8E0), Hex(0xFFC23A), Hex(0x9A6AF0) };
            Motes(20, FxSprites.Dot, () => Color.Lerp(paints[rng.Next(4)], Color.white, 0.3f), 6f, 13f, new Vector2(8f, 18f), 30f, 0.8f);
        }

        // Rockets climb, burst into streaks that droop, and crackle out.
        private void Fireworks(int shells, Color[] colours)
        {
            int rays = still ? 14 : 22;
            for (int s = 0; s < shells; s++)
            {
                float phase = s / (float)shells;
                int shell = s;
                const float pace = 0.21f;
                Vector2 Middle(float n) => new Vector2(Mathf.Sin(n * 7.3f + shell * 2.1f) * 980f, 340f + 100f * Mathf.Sin(n * 4.7f + shell));
                var flash = Glow(Color.clear, 700f, Vector2.zero);
                var rocket = Soft(FxSprites.Dot, Color.clear, new Vector2(7f, 90f), Vector2.zero);
                moves.Add(t =>
                {
                    float at = t * pace + phase, k = Mathf.Repeat(at, 1f), n = Mathf.Floor(at), up = k / 0.2f;
                    var middle = Middle(n);
                    rocket.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(middle.x * 0.92f, -200f), middle, 1f - (1f - up) * (1f - up));
                    rocket.color = Hex(0xFFE8B0, up < 1f ? 0.8f * Mathf.Clamp01(up * 6f) : 0f);
                    flash.rectTransform.anchoredPosition = middle;
                    flash.color = Fade(colours[(shell + (int)n) % colours.Length], k > 0.2f ? 0.34f * Mathf.Exp(-(k - 0.2f) * 9f) : 0f);
                });
                for (int i = 0; i < rays; i++)
                {
                    float a = (i + 0.3f * Mathf.Sin(i * 5f)) * Mathf.PI * 2f / rays, reach = i % 2 == 0 ? 215f : 135f;
                    int kind = i;
                    var streak = Soft(FxSprites.Dot, Color.clear, new Vector2(62f, 9f), Vector2.zero);
                    var spark = Glow(Color.clear, 26f, Vector2.zero);
                    moves.Add(t =>
                    {
                        float at = t * pace + phase, k = (Mathf.Repeat(at, 1f) - 0.2f) / 0.8f, n = Mathf.Floor(at);
                        if (k <= 0f) { streak.color = spark.color = Color.clear; return; }
                        float grow = 1f - Mathf.Pow(1f - k, 4f), size = reach * (1f + 0.4f * stir);
                        var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        var where = Middle(n) + way * size * grow + new Vector2(0f, -120f * k * k);
                        var going = way * size * 4f * Mathf.Pow(1f - k, 3f) + new Vector2(0f, -240f * k);
                        streak.rectTransform.anchoredPosition = where - going.normalized * 26f;
                        streak.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(going.y, going.x) * Mathf.Rad2Deg);
                        streak.rectTransform.localScale = new Vector3(0.4f + 1.5f * (1f - k), 1f, 1f);
                        spark.rectTransform.anchoredPosition = where;
                        Color c = colours[(shell + (int)n + (kind % 2)) % colours.Length];
                        float fade = Mathf.Pow(1f - k, 1.2f) * (k > 0.55f ? 0.55f + 0.45f * Mathf.Sin(t * 47f + kind * 9f) : 1f);
                        streak.color = Fade(c, fade * 0.75f);
                        spark.color = Fade(Color.Lerp(c, Color.white, 0.55f), fade);
                    });
                }
            }
        }

        // The whole sky wheels round its eye; the lighthouse sweeps its beam over a heaving sea.
        private void BuildStorm()
        {
            Backdrop(0.09f, new Vector4(0.22f, 1.1f, 5f, 9f), default, new Vector4(0.0042f, 6.5f, 1.15f, 0.32f)); // the sea heaves
            Lightning(3, Hex(0xC8D4FF), new Vector2(-1000f, 110f), new Vector2(640f, 130f), 760f, 6.5f);
            var lamp = new Vector2(1022f, 221f);
            for (int i = 0; i < 2; i++) // one beam each way
            {
                float half = i * Mathf.PI;
                var beam = LivingPiece("beam", 1500f, lamp, 0f, default, true);
                beam.rectTransform.pivot = new Vector2(0f, 0.5f);
                moves.Add(t =>
                {
                    float a = t * 0.8f + half, side = Mathf.Cos(a), near = Mathf.Max(0f, -Mathf.Sin(a)); // near: how much it points at us
                    beam.rectTransform.anchoredPosition = Seen(lamp, 0.24f);
                    beam.rectTransform.localScale = new Vector3(side, 0.55f + 1.3f * near, 1f);
                    beam.rectTransform.localEulerAngles = new Vector3(0f, 0f, -4f * side);
                    beam.color = Hex(0xFFF0C0, 0.26f + 0.34f * near + 0.3f * stir);
                });
            }
            var flare = Glow(Color.clear, 900f, lamp);
            moves.Add(t => flare.color = Hex(0xFFF0C8, 0.10f + 0.55f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 0.8f)), 24f)));
            foreach (var rock in new[] { new Vector2(860f, -330f), new Vector2(1240f, -330f), new Vector2(-1190f, -330f) }) // spray where the sea hits the rocks
            {
                float every = R(4.2f, 5.6f), start = R(0f, 5f);
                for (int i = 0; i < (still ? 3 : 9); i++)
                {
                    float late = R(0f, 0.35f), side = R(-90f, 90f), high = R(90f, 230f), size = R(110f, 230f);
                    var puff = Soft(FxSprites.Puff, Color.clear, Vector2.one * size, rock);
                    moves.Add(t =>
                    {
                        float k = (Mathf.Repeat(t + start, every) - late) / 1.7f;
                        puff.enabled = k > 0f && k < 1f;
                        if (!puff.enabled) return;
                        puff.rectTransform.anchoredPosition = Seen(rock + new Vector2(side * (0.4f + k), high * (3f * k - 2.6f * k * k)), 0.24f);
                        puff.rectTransform.localScale = Vector3.one * (0.35f + 0.75f * k);
                        puff.color = Hex(0xD8ECFF, 0.34f * Mathf.Min(1f, k * 6f) * (1f - k));
                    });
                }
            }
            var wave = Piece("storm_wave", 3400f, Vector2.zero).rectTransform; // the nearest one, about to break over us
            moves.Add(t =>
            {
                wave.anchoredPosition = Seen(new Vector2(Mathf.Sin(t * 0.33f) * 230f, -660f + Mathf.Sin(t * 0.9f) * (60f + 40f * stir)), 0.9f);
                wave.localEulerAngles = new Vector3(0f, 0f, Mathf.Cos(t * 0.9f) * 1.2f);
            });
            Rain(110, Hex(0xC8DCFF, 0.34f), 0.30f, 2000f);
        }

        // A great lotus lights the lake under the moon. Butterflies visit and willows stir at the edges.
        private void BuildLotus()
        {
            Backdrop(0.05f, new Vector4(0.24f, 0.8f, 4f, 0f), new Vector4(0.577f, 0.010f, 7f, 0.8f));
            var heart = new Vector2(0f, 40f);
            var halo = Glow(Color.clear, 1300f, heart);
            moves.Add(t => halo.color = Hex(0xFF9AD8, 0.07f + 0.04f * Mathf.Sin(t * 0.8f) + 0.4f * stir));
            for (int i = 0; i < (still ? 8 : 26); i++) // motes of light rising out of the flower
            {
                float start = R(0f, 1f), side = R(-1f, 1f), pace = R(0.05f, 0.1f), size = R(7f, 16f), phase = R(0f, 6.3f);
                Color c = Color.Lerp(Hex(0xFFE0A0), Hex(0xFFA8DC), R(0f, 1f));
                var mote = Glow(Color.clear, size, heart);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * pace + start, 1f);
                    mote.rectTransform.anchoredPosition = heart + new Vector2(side * (190f + 260f * k) + Mathf.Sin(t * 0.7f + phase) * 40f, 40f + k * 560f);
                    mote.color = Fade(c, Mathf.Sin(k * Mathf.PI) * (0.6f + 0.35f * Mathf.Sin(t * 2.2f + phase)));
                });
            }
            for (int i = 0; i < (still ? 5 : 11); i++)
            {
                Vector2 home = new Vector2(R(-1000f, 1000f), R(-260f, 380f));
                float phase = R(0f, 6.3f), wide = R(90f, 260f), pace = R(0.2f, 0.42f);
                var fly = Winged("flutter_" + i % 3, "flutter_body", R(96f, 170f), 0.5f, new Vector2(0.024f, 0.5f), R(1.3f, 2.1f), 0.14f);
                moves.Add(t =>
                {
                    fly.anchoredPosition = home + new Vector2(Mathf.Sin(t * pace + phase) * wide, Mathf.Sin(t * pace * 2.1f + phase) * wide * 0.5f + 90f * stir);
                    fly.localEulerAngles = new Vector3(0f, 0f, -Mathf.Cos(t * pace + phase) * 38f);
                });
            }
            foreach (float side in new[] { -1f, 1f })
            {
                var at = new Vector2(side * 1130f, 330f);
                var willow = Swimmer(side < 0f ? "willow_0" : "willow_1", 340f, at, 0.13f, -0.55f, 0.8f, 1f).rectTransform;
                moves.Add(t => willow.anchoredPosition = Seen(at, 0.9f));
            }
            Motes(18, FxSprites.Petal, () => Color.Lerp(Hex(0xF070B8), Hex(0xFFE8F4), R(0.2f, 1f)), 14f, 28f, new Vector2(18f, -26f), 44f, 0f, true);
        }

        // A ghost ship rides at anchor in the bay while its lost crew's lights wander over the water.
        private void BuildPirate()
        {
            Backdrop(0.05f, new Vector4(0.24f, 3.1f, 17f, 6f), new Vector4(0.437f, 0.010f, 6f, 0.9f));
            var berth = new Vector2(-190f, -138f); // where the hull meets the water
            const float width = 720f;
            var aura = Glow(Color.clear, 1250f, berth + new Vector2(0f, 210f));
            var mirror = Swimmer("ghost_ship", width, berth, 0.05f, -7f, 2.2f, 0.206f);
            var ship = LivingPiece("ghost_ship", width, berth, 0f, new Vector4(0.35f, 4.1f, 23f, 0f)).rectTransform;
            ship.pivot = mirror.rectTransform.pivot = new Vector2(0.5f, 0.21f);
            mirror.color = Hex(0x7AD8C8, 0.26f);
            for (int i = 0; i < 2; i++) // her lanterns, stern and bow
            {
                float phase = i * 2f;
                var lantern = Glow(Color.clear, 130f, (i == 0 ? new Vector2(-0.364f, -0.013f) : new Vector2(0.29f, -0.058f)) * width, ship);
                moves.Add(t => lantern.color = Hex(0xFFC25A, 0.42f + 0.12f * Mathf.Sin(t * 5f + phase) + 0.4f * stir));
            }
            moves.Add(t =>
            {
                float roll = Mathf.Sin(t * 0.55f) * 2f + 3f * stir * Mathf.Sin(stir * 10f);
                var at = Seen(berth + new Vector2(Mathf.Sin(t * 0.11f) * 70f, 0f), 0.2f);
                ship.anchoredPosition = at + new Vector2(0f, Mathf.Sin(t * 0.75f) * 5f - 4f);
                ship.localEulerAngles = new Vector3(0f, 0f, roll);
                mirror.rectTransform.anchoredPosition = at;
                mirror.rectTransform.localScale = new Vector3(1f, -0.8f, 1f);
                mirror.rectTransform.localEulerAngles = new Vector3(0f, 0f, -roll);
                aura.rectTransform.anchoredPosition = at + new Vector2(0f, 210f);
                aura.color = Hex(0x5AFFD0, 0.10f + 0.04f * Mathf.Sin(t * 1.2f) + 0.4f * stir);
            });
            Mist(6, Hex(0x9AF4E0, 0.12f), -150f, 40f, 420f);
            Twinkles(18, Hex(0xFFF2B8, 0.95f), 18f, 42f, () => new Vector2(R(0f, 1f) < 0.5f ? R(-1130f, -850f) : R(850f, 1130f), R(-330f, -250f)));
            for (int i = 0; i < (still ? 6 : 14); i++) // wandering lights
            {
                Vector2 home = new Vector2(R(-1100f, 1100f), R(-300f, 380f));
                float phase = R(0f, 6.3f), wide = R(60f, 200f), pace = R(0.12f, 0.3f), size = R(16f, 34f);
                var soul = Glow(Color.clear, size, home);
                var haze = Glow(Color.clear, size * 4.5f, Vector2.zero, soul.transform);
                moves.Add(t =>
                {
                    soul.rectTransform.anchoredPosition = home + new Vector2(Mathf.Sin(t * pace + phase) * wide, Mathf.Sin(t * pace * 1.7f + phase) * wide * 0.5f);
                    float light = 0.45f + 0.35f * Mathf.Sin(t * 1.1f + phase) + 0.5f * stir;
                    soul.color = Hex(0xC8FFF0, light);
                    haze.color = Hex(0x5AFFD0, light * 0.3f);
                });
            }
        }

        // Somebody's home. Spooks drift about the garden and bats stream past the moon.
        private void BuildHaunt()
        {
            Backdrop(0.06f, new Vector4(0.20f, 4.7f, 21f, 15f));
            for (int i = 0; i < (still ? 6 : 14); i++)
            {
                float pace = R(70f, 130f), y = R(120f, 500f), phase = R(0f, 6.3f), start = R(0f, 3000f), way = i % 4 == 3 ? -1f : 1f;
                var bat = Winged("bat_wing", "bat_body", R(70f, 170f), 0.333f, new Vector2(0.02f, 0.5f), R(2.6f, 3.8f), 0.35f);
                moves.Add(t =>
                {
                    bat.anchoredPosition = Seen(new Vector2((Mathf.Repeat(rush * pace + start, 3000f) - 1500f) * way, y + Mathf.Sin(rush * 0.9f + phase) * 60f + 70f * stir), 0.3f);
                    bat.localEulerAngles = new Vector3(0f, 0f, Mathf.Cos(rush * 0.9f + phase) * 14f * way);
                });
            }
            Mist(6, Hex(0x9A7AF0, 0.11f), -330f, 110f, 620f);
            for (int i = 0; i < (still ? 4 : 6); i++)
            {
                float start = i * Mathf.PI / 3f, size = new[] { 230f, 180f, 200f }[i % 3];
                var spook = Swimmer("spook_" + i % 3, size, Vector2.zero, 0.10f, -0.7f, 2.4f, 1f);
                var rt = spook.rectTransform;
                moves.Add(t =>
                {
                    float a = start + t * 0.11f, near = 0.5f - 0.5f * Mathf.Sin(a);
                    rt.anchoredPosition = Seen(new Vector2(Mathf.Cos(a) * 860f, 10f + Mathf.Sin(a) * 250f + Mathf.Sin(t * 1.2f + start * 2f) * 22f), 0.2f + 0.4f * near);
                    rt.localScale = Vector3.one * (0.55f + 0.5f * near + 0.2f * stir);
                    rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 0.9f + start) * 9f);
                    spook.color = new Color(1f, 1f, 1f, 0.62f + 0.16f * Mathf.Sin(t * 0.8f + start) + 0.2f * stir);
                });
            }
            Motes(16, FxSprites.Leaf, () => Color.Lerp(Hex(0xE8842A, 0.9f), Hex(0x8A3A1A, 0.9f), R(0f, 1f)), 20f, 38f, new Vector2(52f, -30f), 40f, 0f, true);
            Motes(22, FxSprites.Dot, () => Hex(0xFFC06A, 0.8f), 5f, 12f, new Vector2(6f, 24f), 30f, 0.9f);
        }
    }
}
