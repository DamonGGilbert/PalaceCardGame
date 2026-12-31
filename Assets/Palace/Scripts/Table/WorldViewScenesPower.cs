using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // What moves in the worlds of power, from the back to the front.
    public sealed partial class WorldView
    {
        private void BuildPower()
        {
            switch (World)
            {
                case TableWorld.Fates: BuildFates(); break;
                case TableWorld.Mirrors: BuildMirrors(); break;
                case TableWorld.Starfall: BuildStarfall(); break;
                case TableWorld.Heaven: BuildHeaven(); break;
                case TableWorld.Eyes: BuildEyes(); break;
                default: BuildWild(); break;
            }
        }

        // The threads, as they're drawn in worlds_power.py: they fork each time they get twice as far from the middle.
        private const int FateRoots = 7;
        private const float FateStart = 0.17f;
        private static float FateBend(float r) => 0.022f * Mathf.Sin(r * 7f) + 0.05f * r;

        // Lights run out from the hourglass, choosing a way at each fork.
        private void BuildFates()
        {
            Backdrop(0.10f, new Vector4(0.30f, 1.2f, 0f, 0f));
            var centre = new Vector2(0f, 40f);
            var glow = Glow(Color.clear, 1150f, centre);
            var rays = Soft(FxSprites.Rays, Color.clear, Vector2.one * 1500f, centre);
            Turning(rays.rectTransform, -3f);
            for (int i = 0; i < (still ? 20 : 70); i++)
            {
                int root = rng.Next(FateRoots), turns = rng.Next(16);
                float phase = R(0f, 1f), pace = R(0.05f, 0.12f), size = R(11f, 24f);
                Color c = Color.Lerp(Hex(0xFFFFFF), i % 4 == 0 ? Hex(0x7AFFE4) : Hex(0xFFC85A), 0.6f);
                var light = Glow(Color.clear, size, centre);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * pace + phase, 1f), deep = k * 3.25f, r = FateStart * Mathf.Pow(2f, deep);
                    int level = (int)deep, cell = root;
                    for (int n = 0; n < level; n++) cell = cell * 2 + (turns >> n & 1); // the way it went at each fork
                    float open = 0.25f * Mathf.SmoothStep(0f, 1f, deep - level) * ((turns >> level & 1) == 1 ? 1f : -1f);
                    float a = ((cell + 0.5f + open) / (FateRoots * (1 << level)) + FateBend(r)) * Mathf.PI * 2f;
                    light.rectTransform.anchoredPosition = Seen(centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 1000f, 0.10f);
                    light.rectTransform.localScale = Vector3.one * (1f + k * 0.8f + 1.6f * stir);
                    light.color = Fade(c, Mathf.Clamp01(k * 8f) * Mathf.Clamp01((1f - k) * 5f));
                });
            }
            for (int i = 0; i < 3; i++) // the rings, each tipped its own way
            {
                int kind = i;
                float size = new[] { 1240f, 960f, 700f }[i], flat = new[] { 0.36f, 0.5f, 0.8f }[i], lean = new[] { -14f, 18f, 0f }[i];
                var tip = Holder(centre, Vector2.one);
                var disc = UIBuild.Rect("Flat", tip, Vector2.zero, Vector2.zero);
                var ring = Piece("fate_ring_" + i, size, Vector2.zero, null, disc);
                Turning(ring.rectTransform, new[] { 7f, -10f, 14f }[i]);
                moves.Add(t =>
                {
                    tip.anchoredPosition = Seen(centre, 0.35f);
                    tip.localEulerAngles = new Vector3(0f, 0f, lean + 5f * Mathf.Sin(t * 0.21f + kind * 2f));
                    disc.localScale = new Vector3(1f, flat + 0.07f * Mathf.Sin(t * 0.27f + kind), 1f) * (1f + 0.1f * stir);
                });
            }
            var hourglass = LivingPiece("fate_glass", 330f, centre, 0.8f, new Vector4(0.2f, 1.6f, 0f, 0f)).rectTransform;
            moves.Add(t =>
            {
                hourglass.anchoredPosition = Seen(centre + new Vector2(0f, 14f * Mathf.Sin(t * 0.7f)), 0.6f);
                hourglass.localEulerAngles = new Vector3(0f, 0f, 2.5f * Mathf.Sin(t * 0.43f));
                hourglass.localScale = Vector3.one * (1f + 0.02f * Mathf.Sin(t * 1.3f) + 0.22f * stir);
                glow.color = Hex(0xFFD080, 0.14f + 0.05f * Mathf.Sin(t * 0.9f) + 0.5f * stir);
                rays.color = Hex(0xFFEFC8, 0.07f + 0.5f * stir);
            });
            Twinkles(24, Hex(0xFFF6DC, 0.95f), 16f, 40f, Spot);
        }

        // Mirrors drift round the hall, each looking into one of the other worlds.
        private void BuildMirrors()
        {
            Backdrop(0.05f, new Vector4(0.20f, 0.9f, 0f, 0f), new Vector4(0.367f, 0.008f, 7f, 0.8f));
            var centre = new Vector2(0f, 20f);
            var gleam = Glow(Color.clear, 1300f, centre);
            var rays = Soft(FxSprites.Rays, Color.clear, Vector2.one * 1700f, centre);
            Turning(rays.rectTransform, 5f);
            Mist(4, Hex(0xC8A0FF, 0.10f), -350f, 80f, 560f);
            // The great mirror. Now and then what it shows melts into another place.
            const float rest = 16f, melt = 3.5f;
            var frame = Holder(centre + new Vector2(0f, 30f), Vector2.one);
            var greats = new Image[still ? 1 : 3];
            for (int i = 0; i < greats.Length; i++) greats[i] = Fainter(Piece("great_mirror_" + i, 470f, Vector2.zero, null, frame), i == 0 ? 1f : 0f);
            var shine = Glow(Color.clear, 1100f, Vector2.zero, frame);
            float begun = -1f;
            moves.Add(t =>
            {
                if (begun < 0f) begun = t;
                float clock = (t - begun) / rest;
                int place = Mathf.FloorToInt(clock) % greats.Length, next = (place + 1) % greats.Length;
                float turn = greats.Length > 1 ? Mathf.Clamp01(((clock - Mathf.Floor(clock)) * rest - rest + melt) / melt) : 0f;
                for (int i = 0; i < greats.Length; i++)
                    greats[i].color = new Color(1f, 1f, 1f, i == place ? 1f - Mathf.SmoothStep(0f, 1f, turn * 2f - 1f) : i == next ? Mathf.SmoothStep(0f, 1f, turn * 2f) : 0f);
                float waver = Mathf.Sin(turn * Mathf.PI) + 0.8f * stir; // it wavers like water as it changes, and when the pile burns
                shine.color = Hex(0xE0B0FF, 0.3f * waver);
                frame.anchoredPosition = Seen(centre + new Vector2(0f, 30f + 6f * Mathf.Sin(t * 0.5f)), 0.4f);
                frame.localScale = new Vector3(1.03f + 0.02f * Mathf.Sin(t * 0.7f) + 0.02f * waver * Mathf.Sin(t * 7f), 1f + 0.015f * Mathf.Sin(t * 0.9f), 1f);
                rays.color = Hex(0xD0A8FF, 0.12f + 0.04f * Mathf.Sin(t) + 0.4f * stir);
                gleam.color = Color.Lerp(Hex(0xA860FF), Hex(0xFF8AD8), 0.5f + 0.5f * Mathf.Sin(t * 0.4f)) * new Color(1f, 1f, 1f, 0.12f + 0.4f * stir);
            });
            const int count = 9;
            for (int i = 0; i < count; i++)
            {
                float start = i * Mathf.PI * 2f / count, wide = i % 2 == 0 ? 980f : 820f;
                var echoes = new Image[still ? 1 : 3]; // the mirror, and two images of it that come apart
                for (int e = echoes.Length - 1; e >= 0; e--) echoes[e] = Piece("mirror_" + i, 235f, centre);
                moves.Add(t =>
                {
                    float a = start + rush * 0.07f, near = -Mathf.Sin(a), face = Mathf.Cos(t * 0.45f + start * 3f);
                    float size = 0.72f + 0.36f * near, split = 26f + 18f * Mathf.Sin(t * 0.6f + start) + 260f * stir;
                    var at = Seen(centre + new Vector2(Mathf.Cos(a) * wide, 90f + Mathf.Sin(a) * 260f + 18f * Mathf.Sin(t * 0.8f + start * 2f)), 0.4f + 0.3f * near);
                    for (int e = 0; e < echoes.Length; e++)
                    {
                        float side = e == 0 ? 0f : e == 1 ? -1f : 1f, shade = 0.72f + 0.28f * near;
                        echoes[e].rectTransform.anchoredPosition = at + new Vector2(side * split, 0f);
                        echoes[e].rectTransform.localScale = new Vector3((face < 0f ? -1f : 1f) * Mathf.Max(0.16f, Mathf.Abs(face)) * size, size, 1f);
                        echoes[e].color = e == 0 ? new Color(shade, shade, shade, 1f) : e == 1 ? Hex(0xFF86D0, 0.2f + 0.3f * stir) : Hex(0x9A7AFF, 0.2f + 0.3f * stir);
                    }
                });
            }
            for (int i = 0; i < (still ? 8 : 26); i++) // splinters of light that are only there from one side
            {
                Vector2 home = Spot();
                float phase = R(0f, 6.3f), size = R(20f, 62f);
                var bit = Soft(FxSprites.Shard, Color.clear, Vector2.one * size, home);
                moves.Add(t =>
                {
                    float turn = Mathf.Sin(t * 0.9f + phase);
                    bit.rectTransform.anchoredPosition = home + new Vector2(Mathf.Sin(t * 0.13f + phase) * 60f, Mathf.Sin(t * 0.21f + phase) * 40f);
                    bit.rectTransform.localScale = new Vector3(turn, 1f, 1f);
                    bit.rectTransform.localEulerAngles = new Vector3(0f, 0f, phase * 57f + t * 9f);
                    bit.color = Fade(Color.Lerp(Hex(0xFFD0E0), Hex(0xC8FFF2), 0.5f + 0.5f * turn), (0.15f + 0.65f * Mathf.Pow(Mathf.Abs(turn), 6f)) * (1f + stir));
                });
            }
            Motes(26, FxSprites.Sparkle, () => Color.Lerp(Hex(0xFFC4D8, 0.9f), Hex(0xB4FFF0, 0.9f), R(0f, 1f)), 10f, 26f, new Vector2(6f, 14f), 30f, 0.9f);
        }

        // The star comes down in a column of fire; the ground breaks and the stones go up.
        private void BuildStarfall()
        {
            Backdrop(0.07f, new Vector4(0.34f, 3.1f, 9f, 6f));
            var foot = new Vector2(0f, -381f);
            var centre = new Vector2(0f, 50f);
            var sky = Glow(Color.clear, 1800f, new Vector2(0f, 330f));
            var pillars = new Image[2];
            for (int i = 0; i < 2; i++) pillars[i] = Soft(FxSprites.Dot, Color.clear, new Vector2(i == 0 ? 520f : 230f, 2700f), new Vector2(0f, 520f));
            var splash = Soft(FxSprites.Dot, Color.clear, new Vector2(900f, 240f), foot);
            moves.Add(t =>
            {
                for (int i = 0; i < 2; i++)
                {
                    float speed = i == 0 ? 9f : 13f;
                    pillars[i].rectTransform.localScale = new Vector3(1f + 0.07f * Mathf.Sin(t * speed) + 0.04f * Mathf.Sin(t * speed * 1.7f) + 1.2f * stir, 1f, 1f);
                }
                pillars[0].color = Hex(0xFFB040, 0.24f + 0.05f * Mathf.Sin(t * 11f) + 0.4f * stir);
                pillars[1].color = Hex(0xFFF2D0, 0.30f + 0.08f * Mathf.Sin(t * 17f) + 0.5f * stir);
                splash.color = Hex(0xFFD890, 0.36f + 0.07f * Mathf.Sin(t * 13f) + 0.5f * stir);
                sky.color = Hex(0xFFB040, 0.08f + 0.03f * Mathf.Sin(t * 3f) + 0.4f * stir);
            });
            for (int i = 0; i < 5; i++) // shockwaves over the ground, and hoops climbing the column
            {
                float phase = i / 5f;
                bool climbs = i >= 3;
                var ring = Ripple(foot);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * 0.32f + phase * (climbs ? 2.5f : 1.67f), 1f), wide = climbs ? 0.30f + 0.4f * stir : 0.15f;
                    ring.rectTransform.anchoredPosition = climbs ? foot + new Vector2(0f, k * 1150f) : foot;
                    Spread(ring, k, wide, climbs ? wide + 0.16f : 2.7f, 0.22f, Hex(0xFFE2A0), 0.75f + 0.4f * stir);
                });
            }
            var rays = Soft(FxSprites.Rays, Color.clear, Vector2.one * 1500f, centre);
            Turning(rays.rectTransform, 9f);
            var star = Piece("breaker_star", 1000f, centre).rectTransform;
            var heart = Glow(Color.clear, 420f, centre);
            moves.Add(t =>
            {
                star.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(t * 5f) + 0.02f * Mathf.Sin(t * 13f) + 0.45f * stir);
                star.localEulerAngles = new Vector3(0f, 0f, 4f * Mathf.Sin(t * 0.5f) + 45f * stir * stir);
                rays.color = Hex(0xFFE4A0, 0.14f + 0.05f * Mathf.Sin(t * 2f) + 0.5f * stir);
                heart.color = Hex(0xFFFFFF, 0.30f + 0.1f * Mathf.Sin(t * 7f) + 0.4f * stir);
            });
            for (int i = 0; i < (still ? 9 : 26); i++) // stones torn up into the air
            {
                float x = R(170f, 1150f) * (i % 2 == 0 ? -1f : 1f), phase = R(0f, 1f), pace = R(0.03f, 0.075f), size = R(34f, 150f) * (0.6f + Mathf.Abs(x) / 1600f), spin = R(-40f, 40f);
                var rock = Piece("cinder_" + "abc"[i % 3], size, foot);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * pace + phase, 1f);
                    rock.rectTransform.anchoredPosition = new Vector2(x * (1f + 0.16f * k), -640f + 1380f * k * (0.5f + 0.5f * k));
                    rock.rectTransform.localEulerAngles = new Vector3(0f, 0f, t * spin);
                    rock.color = Hex(0xFFFFFF, Mathf.Clamp01(k * 8f) * Mathf.Clamp01((1f - k) * 6f));
                });
            }
            for (int i = 0; i < (still ? 5 : 14); i++) // smaller stars falling with it
            {
                float x = R(-1500f, 1000f), phase = R(0f, 1f), pace = R(0.12f, 0.3f), size = R(5f, 11f);
                var fall = Glow(Color.clear, size, Vector2.zero);
                fall.rectTransform.localEulerAngles = new Vector3(0f, 0f, -52f);
                fall.rectTransform.localScale = new Vector3(22f, 0.8f, 1f);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * pace + phase, 1f) * 2.2f;
                    fall.rectTransform.anchoredPosition = new Vector2(x + 720f * k, 760f - 920f * k);
                    fall.color = Hex(0xFFE8B4, Mathf.Clamp01(k * 5f) * Mathf.Clamp01((1f - k) * 3f) * 0.9f);
                });
            }
            Motes(60, FxSprites.Dot, () => Color.Lerp(Hex(0xFF8A2E, 0.95f), Hex(0xFFF0B0, 0.95f), R(0f, 1f)), 5f, 15f, new Vector2(0f, 190f), 30f, 0.6f);
        }

        // Above the Stars, the level 100 world: vast wings under a crown, over a sea of cloud.
        private void BuildHeaven()
        {
            Backdrop(0.05f, new Vector4(0.20f, 0.7f, 5f, 2f));
            var centre = new Vector2(0f, -70f);
            Twinkles(34, Hex(0xFFFFFF, 0.95f), 14f, 40f, () => new Vector2(R(-1250f, 1250f), R(40f, 700f)));
            ShootingStars(3, Hex(0xFFF4FF), 200f);
            var halo = Glow(Color.clear, 1700f, centre);
            var rays = Soft(FxSprites.Rays, Color.clear, Vector2.one * 1800f, centre);
            Turning(rays.rectTransform, 4f);
            for (int i = 0; i < 2; i++) // two great rings turning round the star
            {
                int kind = i;
                float size = i == 0 ? 1320f : 900f, lean = i == 0 ? -12f : 16f, flat = i == 0 ? 0.30f : 0.46f;
                var tip = Holder(centre, Vector2.one);
                var disc = UIBuild.Rect("Flat", tip, Vector2.zero, Vector2.zero);
                Turning(Piece("heaven_ring", size, Vector2.zero, null, disc).rectTransform, i == 0 ? 6f : -9f);
                moves.Add(t =>
                {
                    tip.anchoredPosition = Seen(centre, 0.35f);
                    tip.localEulerAngles = new Vector3(0f, 0f, lean + 4f * Mathf.Sin(t * 0.23f + kind * 2f));
                    disc.localScale = new Vector3(1f, flat + 0.05f * Mathf.Sin(t * 0.3f + kind), 1f) * (1f + 0.12f * stir);
                });
            }
            var wings = new FeatherWings(stage, 690f, centre);
            moves.Add(t =>
            {
                float beat = Mathf.Sin(rush * 1.1f);
                wings.Root.anchoredPosition = Seen(centre + new Vector2(0f, 14f * beat + 70f * stir), 0.45f);
                wings.Root.localScale = Vector3.one * (1f + 0.10f * stir);
                wings.Pose(0.98f + 0.07f * beat, 5f * beat + 9f * stir, rush, 1f);
                halo.color = Color.Lerp(Hex(0xB47AFF), Hex(0xFF9AD8), 0.5f + 0.5f * Mathf.Sin(t * 0.5f)) * new Color(1f, 1f, 1f, 0.26f + 0.4f * stir);
                rays.color = Hex(0xE8C8FF, 0.12f + 0.04f * Mathf.Sin(t * 1.1f) + 0.5f * stir);
            });
            var heart = Glow(Color.clear, 520f, centre);
            var star = Piece("heaven_star", 520f, centre).rectTransform;
            var crown = Piece("heaven_crown", 350f, Vector2.zero).rectTransform;
            moves.Add(t =>
            {
                star.anchoredPosition = heart.rectTransform.anchoredPosition = Seen(centre, 0.5f);
                star.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t * 2.1f) + 0.5f * stir);
                star.localEulerAngles = new Vector3(0f, 0f, 5f * Mathf.Sin(t * 0.4f) + 90f * stir * stir);
                heart.color = Hex(0xFFF4E0, 0.40f + 0.1f * Mathf.Sin(t * 1.7f) + 0.45f * stir);
                crown.anchoredPosition = Seen(centre + new Vector2(0f, 330f + 12f * Mathf.Sin(t * 0.9f) + 40f * stir), 0.55f);
                crown.localEulerAngles = new Vector3(0f, 0f, 3f * Mathf.Sin(t * 0.7f));
            });
            for (int i = 0; i < (still ? 5 : 15); i++) // loose feathers, rocking as they fall
            {
                float size = R(60f, 140f), x = R(-1300f, 1300f), start = R(0f, 1700f), fall = R(34f, 66f), pace = R(0.7f, 1.2f), phase = R(0f, 6.3f), lean = R(-60f, 60f);
                var feather = Piece("feather_" + i % 3, size, Vector2.zero).rectTransform;
                feather.sizeDelta = new Vector2(size, size * 0.4f);
                moves.Add(t =>
                {
                    float swing = Mathf.Sin(t * pace + phase);
                    feather.anchoredPosition = new Vector2(x + swing * 110f, 850f - Mathf.Repeat(start + rush * fall, 1700f) - Mathf.Abs(swing) * 24f);
                    feather.localEulerAngles = new Vector3(0f, 0f, lean + swing * 34f);
                });
            }
            for (int i = 0; i < (still ? 4 : 7); i++) // cloud drifting across the front
                Passer(Piece("cloud_" + i % 2, R(700f, 1150f), Vector2.zero), R(-690f, -560f) - 16f * (i % 3), R(9f, 24f) * (i % 2 == 0 ? 1f : -1f), i / 7f, 0.8f, 14f);
            Motes(34, FxSprites.Dot, () => Color.Lerp(Hex(0xFFE2A8, 0.95f), Hex(0xC8F8FF, 0.95f), R(0f, 1f)), 5f, 13f, new Vector2(4f, 26f), 30f, 0.8f);
        }
    }
}
