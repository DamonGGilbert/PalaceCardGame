using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // What moves in the three worlds of power, from the back to the front.
    public sealed partial class WorldView
    {
        private void BuildPower()
        {
            switch (World)
            {
                case TableWorld.Fates: BuildFates(); break;
                case TableWorld.Mirrors: BuildMirrors(); break;
                case TableWorld.Starfall: BuildStarfall(); break;
            }
        }

        // Lights run out along every path from the hourglass in the middle, choosing a way at each fork; great rings turn round it.
        private void BuildFates()
        {
            var centre = new Vector2(0f, ThemeArt.FateY * 1000f);
            var glow = Glow(Hex(0xFFE0A0, 0.4f), 1150f, centre);
            var rays = Soft(FxSprites.Rays, Hex(0xFFEFC8, 0.14f), Vector2.one * 1500f, centre);
            Turning(rays.rectTransform, -3f);
            for (int i = 0; i < (still ? 20 : 70); i++)
            {
                int root = rng.Next(ThemeArt.FateRoots), turns = rng.Next(16);
                float phase = R(0f, 1f), pace = R(0.05f, 0.12f), size = R(9f, 20f);
                Color c = Color.Lerp(Hex(0xFFFFFF), i % 4 == 0 ? Hex(0x7AFFE4) : Hex(0xFFC85A), 0.6f);
                var light = Glow(Color.clear, size, centre);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * pace + phase, 1f), deep = k * 3.25f, r = ThemeArt.FateStart * Mathf.Pow(2f, deep);
                    int level = (int)deep, cell = root;
                    for (int n = 0; n < level; n++) cell = cell * 2 + (turns >> n & 1); // the way it went at each fork
                    float open = 0.25f * Mathf.SmoothStep(0f, 1f, deep - level) * ((turns >> level & 1) == 1 ? 1f : -1f);
                    float a = ((cell + 0.5f + open) / (ThemeArt.FateRoots * (1 << level)) + ThemeArt.FateBend(r)) * Mathf.PI * 2f;
                    light.rectTransform.anchoredPosition = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 1000f;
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
                var ring = Pic("fate_ring" + kind, 768, (p, px) => ThemeArt.FateRing(p, px, kind), size, Vector2.zero, new Color(1f, 1f, 1f, 0.72f), disc);
                Turning(ring.rectTransform, new[] { 7f, -10f, 14f }[i]);
                moves.Add(t =>
                {
                    tip.localEulerAngles = new Vector3(0f, 0f, lean + 5f * Mathf.Sin(t * 0.21f + kind * 2f));
                    disc.localScale = new Vector3(1f, flat + 0.07f * Mathf.Sin(t * 0.27f + kind), 1f) * (1f + 0.1f * stir);
                    ring.color = new Color(1f, 1f, 1f, 0.6f + 0.1f * Mathf.Sin(t * 0.8f + kind) + 0.35f * stir);
                });
            }
            var hourglass = Pic("fate_glass", 448, ThemeArt.FateGlass, 460f, centre).rectTransform;
            moves.Add(t =>
            {
                hourglass.anchoredPosition = centre + new Vector2(0f, 14f * Mathf.Sin(t * 0.7f)) + look * 0.02f;
                hourglass.localScale = Vector3.one * (1f + 0.02f * Mathf.Sin(t * 1.3f) + 0.22f * stir);
                glow.color = Hex(0xFFE0A0, 0.24f + 0.06f * Mathf.Sin(t * 0.9f) + 0.5f * stir);
                rays.color = Hex(0xFFEFC8, 0.1f + 0.5f * stir);
            });
            Twinkles(24, Hex(0xFFF6DC, 0.95f), 16f, 40f, Spot);
        }

        // Mirrors drift round the hall, each showing somewhere else, and none of them quite where it seems.
        private void BuildMirrors()
        {
            var centre = new Vector2(0f, 20f);
            var gleam = Glow(Hex(0xB070FF, 0.2f), 1300f, centre);
            Mist(4, Hex(0xC8A0FF, 0.12f), -330f, 90f, 560f);
            float gone = 0f, last = 0f; // they whirl when the pile burns
            moves.Add(t =>
            {
                gone += Mathf.Clamp(t - last, 0f, still ? 9f : 0.05f) * (1f + 9f * stir);
                last = t;
                gleam.color = Color.Lerp(Hex(0xA860FF), Hex(0xFF8AD8), 0.5f + 0.5f * Mathf.Sin(t * 0.4f)) * new Color(1f, 1f, 1f, 0.17f + 0.4f * stir);
            });
            var rays = Soft(FxSprites.Rays, Hex(0xD0A8FF, 0.2f), Vector2.one * 1700f, centre);
            Turning(rays.rectTransform, 5f);
            // The great mirror. Its glass cracks and shatters, and there's another place behind it; every burn breaks it too.
            const float cracks = 1.9f, bursts = 3.7f, settled = bursts + GlassPane.Over + 0.7f;
            var frame = Holder(centre + new Vector2(0f, 30f), Vector2.one);
            var greats = new Image[still ? 2 : 3];
            for (int i = 0; i < greats.Length; i++)
            {
                int kind = ThemeArt.MirrorKinds + i;
                greats[i] = Pic("great_mirror" + kind, 448, (p, px) => ThemeArt.Mirror(p, px, kind), 940f, Vector2.zero, i == 0 ? Color.white : Color.clear, frame);
            }
            var blow = new Vector2(-46f, 84f);
            float Reach(float a)
            {
                float r = 0f;
                while (r < 940f && ThemeArt.InMirror((blow + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r) / 470f)) r += 2f;
                return r;
            }
            var pane = GlassPane.Create(frame, blow, Reach, null, 34, 7, 5f);
            var burst = Glow(Color.clear, 1500f, Vector2.zero, frame);
            float clock = still ? bursts + 0.3f : 0f, before = 0f;
            int place = 0;
            bool struck = false;
            moves.Add(t =>
            {
                if (!still) clock += Mathf.Clamp(t - before, 0f, 0.05f);
                before = t;
                if (stir > 0.8f && !struck && clock < bursts) clock = Mathf.Max(clock, bursts - 0.2f); // a burn breaks it at once
                struck = stir > 0.4f;
                if (clock >= settled)
                {
                    clock = 0f;
                    place = (place + 1) % greats.Length;
                }
                int next = (place + 1) % greats.Length;
                bool breaking = clock >= cracks && greats[place].sprite != null && greats[next].sprite != null;
                for (int i = 0; i < greats.Length; i++) greats[i].color = i == (breaking ? next : place) ? Color.white : Color.clear;
                if (breaking)
                {
                    pane.SetPicture(greats[place].sprite.texture, Vector2.one * 940f);
                    float run = Mathf.Max(Mathf.Clamp01((clock - cracks) / (bursts - cracks - 0.15f)), clock > bursts - 0.2f ? 1f : 0f);
                    pane.Pose(Mathf.Floor(run * 5f + 0.999f) / 5f * 0.75f + run * 0.25f, clock - bursts, 0f); // it goes in jumps, like real glass
                }
                else pane.Hide();
                float since = clock - bursts;
                burst.color = Hex(0xE0B0FF, since < 0f ? 0f : 0.75f * Mathf.Clamp01(1f - since / 0.45f));
                float jolt = since < 0f ? 0f : 0.05f * Mathf.Clamp01(1f - since / 0.3f);
                frame.localScale = new Vector3(1.05f + 0.03f * Mathf.Sin(t * 0.7f), 1f + 0.015f * Mathf.Sin(t * 0.9f), 1f) * (1f + jolt);
                rays.color = Hex(0xD0A8FF, 0.17f + 0.04f * Mathf.Sin(t) + 0.4f * stir);
            });
            const int count = 9;
            for (int i = 0; i < count; i++)
            {
                int kind = i % ThemeArt.MirrorKinds;
                float start = i * Mathf.PI * 2f / count, wide = i % 2 == 0 ? 980f : 820f;
                var echoes = new Image[still ? 1 : 3]; // the mirror, and two images of it that come apart
                for (int e = echoes.Length - 1; e >= 0; e--) echoes[e] = Pic("mirror" + kind, 320, (p, px) => ThemeArt.Mirror(p, px, kind), 470f, centre);
                moves.Add(t =>
                {
                    float a = start + gone * 0.07f, near = -Mathf.Sin(a), face = Mathf.Cos(t * 0.45f + start * 3f);
                    float size = 0.72f + 0.36f * near, split = 26f + 18f * Mathf.Sin(t * 0.6f + start) + 260f * stir;
                    var at = centre + new Vector2(Mathf.Cos(a) * wide, 90f + Mathf.Sin(a) * 260f + 18f * Mathf.Sin(t * 0.8f + start * 2f));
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
            if (still) return;
            // When the pile burns, the hall itself turns out to be glass: all of it cracks and falls away.
            var hall = GlassPane.Oblong(transform, SceneSize, new Vector2(0f, 40f), 30, 11, 7f);
            moves.Add(t =>
            {
                float since = stir <= 0f || backdrop.sprite == null ? -1f : (1f - stir) * StirLength;
                if (since < 0f) { hall.Hide(); return; }
                hall.SetPicture(backdrop.sprite.texture, SceneSize);
                hall.Pose(Mathf.Clamp01(since / 0.16f), since - 0.24f, 0f, since > 0.24f);
            });
        }

        // The star comes down in a column of fire; the ground breaks and the stones go up.
        private void BuildStarfall()
        {
            var foot = new Vector2(0f, -390f);
            var centre = new Vector2(0f, 50f);
            var sky = Glow(Hex(0xFFB040, 0.35f), 2000f, new Vector2(0f, 220f));
            var pillars = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var pillar = pillars[i] = Pic("light_pillar", 384, (p, px) => ThemeArt.LightPillar(p), 100f, new Vector2(0f, 200f), new Color(1f, 1f, 1f, 0.85f));
                float way = i == 0 ? 1f : -1f, speed = i == 0 ? 9f : 13f;
                moves.Add(t =>
                {
                    float wide = (i == 0 ? 6.2f : 6.2f) + 0.35f * Mathf.Sin(t * speed) + 0.2f * Mathf.Sin(t * speed * 1.7f) + 7f * stir;
                    pillar.rectTransform.localScale = new Vector3(way * wide, 13f, 1f);
                });
            }
            moves.Add(t =>
            {
                pillars[1].rectTransform.localScale = Vector3.Scale(pillars[1].rectTransform.localScale, new Vector3(0.62f, 1f, 1f));
                pillars[0].color = new Color(1f, 1f, 1f, 0.42f + 0.07f * Mathf.Sin(t * 11f) + 0.4f * stir);
                pillars[1].color = new Color(1f, 1f, 1f, 0.6f + 0.1f * Mathf.Sin(t * 17f) + 0.3f * stir);
                sky.color = Hex(0xFFB040, 0.24f + 0.04f * Mathf.Sin(t * 3f) + 0.45f * stir);
            });
            for (int i = 0; i < 5; i++) // shockwaves over the ground, and hoops climbing the column
            {
                float phase = i / 5f;
                bool climbs = i >= 3;
                var ring = Pic("ripple", 384, (p, px) => ThemeArt.Ripple(p), 1000f, foot, Color.clear);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * 0.32f + phase * (climbs ? 2.5f : 1.67f), 1f), size = climbs ? 0.30f + 0.16f * k + 0.4f * stir : Mathf.Lerp(0.15f, 2.7f, k);
                    ring.rectTransform.anchoredPosition = climbs ? foot + new Vector2(0f, k * 1150f) : foot;
                    ring.rectTransform.localScale = new Vector3(size, size * 0.22f, 1f);
                    ring.color = Hex(0xFFE2A0, Mathf.Clamp01(k * 6f) * (1f - k) * (0.6f + 0.4f * stir));
                });
            }
            var rays = Soft(FxSprites.Rays, Hex(0xFFE4A0, 0.3f), Vector2.one * 1500f, centre);
            Turning(rays.rectTransform, 9f);
            var star = Pic("breaker_star", 640, ThemeArt.BreakerStar, 1000f, centre).rectTransform;
            var heart = Glow(Hex(0xFFFFFF, 0.6f), 420f, centre);
            moves.Add(t =>
            {
                star.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(t * 5f) + 0.02f * Mathf.Sin(t * 13f) + 0.45f * stir);
                star.localEulerAngles = new Vector3(0f, 0f, 4f * Mathf.Sin(t * 0.5f) + 45f * stir * stir);
                rays.color = Hex(0xFFE4A0, 0.2f + 0.05f * Mathf.Sin(t * 2f) + 0.5f * stir);
                heart.color = Hex(0xFFFFFF, 0.4f + 0.1f * Mathf.Sin(t * 7f) + 0.4f * stir);
            });
            for (int i = 0; i < (still ? 9 : 26); i++) // stones torn up into the air
            {
                int kind = i % 4;
                float x = R(170f, 1150f) * (i % 2 == 0 ? -1f : 1f), phase = R(0f, 1f), pace = R(0.03f, 0.075f), size = R(34f, 150f) * (0.6f + Mathf.Abs(x) / 1600f), spin = R(-40f, 40f);
                var rock = Pic("rock" + kind, 224, (p, px) => ThemeArt.SpaceRock(p, px, kind), size, foot);
                float lift = 0f, last = 0f;
                moves.Add(t =>
                {
                    lift += stir * Mathf.Clamp(t - last, 0f, 0.05f) * 0.5f;
                    last = t;
                    float k = Mathf.Repeat(t * pace + phase + lift, 1f);
                    rock.rectTransform.anchoredPosition = new Vector2(x * (1f + 0.16f * k), -640f + 1380f * k * (0.5f + 0.5f * k));
                    rock.rectTransform.localEulerAngles = new Vector3(0f, 0f, t * spin);
                    rock.color = Color.Lerp(Color.white, Hex(0xFFD8A0), 0.5f) * new Color(1f, 1f, 1f, Mathf.Clamp01(k * 8f) * Mathf.Clamp01((1f - k) * 6f));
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
    }
}
