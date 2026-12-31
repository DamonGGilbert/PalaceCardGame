using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // What moves in the deep-sky worlds, from the back to the front.
    public sealed partial class WorldView
    {
        private void BuildSky()
        {
            switch (World)
            {
                case TableWorld.Eclipse: BuildEclipse(); break;
                case TableWorld.Twins: BuildTwins(); break;
                case TableWorld.Pulsar: BuildPulsar(); break;
                case TableWorld.Wormhole: BuildWormhole(); break;
                case TableWorld.Shatter: BuildShatter(); break;
                default: BuildPower(); break;
            }
        }

        // A ring of light, 1000 across, for Spread to send outwards.
        private Image Ripple(Vector2 at) => Fainter(LivingPiece("ripple", 1000f, at, 0f, default, true), 0f);

        private static Image Fainter(Image image, float alpha)
        {
            image.color = Fade(image.color, alpha);
            return image;
        }

        // k: how far it has got, 0 to 1. flat: 1 facing us, less when it runs over the ground.
        private static void Spread(Image ring, float k, float from, float to, float flat, Color color, float strength)
        {
            float size = Mathf.Lerp(from, to, k);
            ring.rectTransform.localScale = new Vector3(size, size * flat, 1f);
            ring.color = Fade(color, Mathf.Min(1f, strength) * Mathf.Clamp01(k * 6f) * Mathf.Pow(1f - k, 1.4f));
        }

        // The sun's crown streams out behind the dark disc; its last bead of light flares when the pile burns.
        private void BuildEclipse()
        {
            Backdrop(0.07f, new Vector4(0.26f, 0.9f, 7f, 4f), new Vector4(0.343f, 0.010f, 7f, 0.8f));
            var centre = new Vector2(0f, 125f);
            const float radius = 255f;
            var shock = Ripple(centre);
            moves.Add(t => Spread(shock, 1f - stir, 0.62f, 2.9f, 1f, Hex(0xCFE0FF), stir > 0f ? 0.9f : 0f));
            float[] loops = { 24f, 104f, 168f, 229f, 318f };
            for (int i = 0; i < loops.Length; i++) // loops of fire on the rim
            {
                float a = loops[i] * Mathf.Deg2Rad, phase = i * 1.9f;
                var foot = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius * 0.985f;
                var loop = LivingPiece("fire_loop", 90f + 18f * (i % 3), foot, 0f, default, true).rectTransform;
                loop.pivot = new Vector2(0.5f, 0f);
                loop.localEulerAngles = new Vector3(0f, 0f, loops[i] - 90f);
                moves.Add(t =>
                {
                    loop.anchoredPosition = Seen(foot, 0f);
                    loop.localScale = new Vector3(1f + 0.1f * Mathf.Sin(t * 0.9f + phase), 0.8f + 0.3f * Mathf.Sin(t * 0.5f + phase) + 0.9f * stir, 1f);
                });
            }
            var bead = centre + new Vector2(Mathf.Cos(0.86f), Mathf.Sin(0.86f)) * radius;
            var jewel = Holder(bead, Vector2.one);
            var flare = Glow(Color.clear, 420f, Vector2.zero, jewel);
            var core = Glow(Color.clear, 120f, Vector2.zero, jewel);
            var spark = Soft(FxSprites.Sparkle, Color.clear, Vector2.one * 330f, Vector2.zero, jewel);
            moves.Add(t =>
            {
                float light = 0.35f + 0.1f * Mathf.Sin(t * 1.7f) + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 0.45f), 6f);
                light = Mathf.Min(1.25f, light + stir);
                jewel.anchoredPosition = Seen(bead, 0f);
                flare.color = Hex(0xFFF4E0, light * 0.45f);
                core.color = Hex(0xFFFFFF, Mathf.Min(1f, light * 1.3f));
                spark.color = Hex(0xFFFFFF, Mathf.Min(1f, light));
                spark.rectTransform.localScale = Vector3.one * (0.6f + light * 0.7f);
            });
            Mist(4, Hex(0xE8703A, 0.07f), -430f, 60f, 520f);
            Motes(40, FxSprites.Dot, () => Color.Lerp(Hex(0xFFB46A, 0.85f), Hex(0xCFE2FF, 0.85f), R(0f, 1f)), 4f, 11f, new Vector2(10f, 20f), 30f, 0.8f);
        }

        // Two black holes, one gold and one blue, circle each other and pull the light between them.
        private void BuildTwins()
        {
            Backdrop(0.06f, new Vector4(0.16f, 0.8f, 3f, 2f));
            var centre = new Vector2(0f, 40f);
            for (int i = 0; i < (still ? 2 : 4); i++) // ripples in space itself
            {
                float phase = i * 0.25f;
                var ring = Ripple(centre);
                moves.Add(t => Spread(ring, Mathf.Repeat(t * 0.075f + phase, 1f), 0.5f, 3.3f, 0.52f, Hex(0xAFBCFF), 0.10f + 0.5f * stir));
            }
            Twinkles(26, Hex(0xFFFFFF, 0.9f), 14f, 34f, Spot); // before the holes, so their middles stay black
            Color[] hot = { Hex(0xFFC46A), Hex(0x6AE8FF) };
            var holes = new RectTransform[2];
            var at = new Vector2[2];
            for (int i = 0; i < 2; i++) holes[i] = LivingPiece(i == 0 ? "hole_gold" : "hole_blue", 1180f, centre, 0.22f, new Vector4(0.15f, 1.3f + 0.4f * i, 0f, 0f)).rectTransform;
            int front = -1;
            moves.Add(t =>
            {
                float a = t * 0.16f + 0.5f, reach = 1f - 0.28f * stir;
                for (int i = 0; i < 2; i++)
                {
                    float b = a + i * Mathf.PI, near = -Mathf.Sin(b);
                    at[i] = centre + new Vector2(Mathf.Cos(b) * 560f, Mathf.Sin(b) * 190f) * reach;
                    holes[i].anchoredPosition = Seen(at[i], 0.4f + 0.15f * near);
                    holes[i].localScale = Vector3.one * ((i == 0 ? 1f : 0.86f) * (1f + 0.2f * near) * (1f + 0.07f * stir));
                }
                int nearer = Mathf.Sin(a) < 0f ? 0 : 1;
                if (nearer == front) return;
                front = nearer;
                int low = Mathf.Min(holes[0].GetSiblingIndex(), holes[1].GetSiblingIndex()), high = Mathf.Max(holes[0].GetSiblingIndex(), holes[1].GetSiblingIndex());
                holes[1 - front].SetSiblingIndex(low);
                holes[front].SetSiblingIndex(high);
            });
            for (int i = 0; i < (still ? 14 : 44); i++) // light torn from one to the other
            {
                int from = i % 2;
                float phase = R(0f, 1f), pace = R(0.09f, 0.17f), bow = R(110f, 330f), size = R(7f, 19f);
                Color start = hot[from], end = hot[1 - from];
                var dot = Glow(Color.clear, size, centre);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * pace + phase, 1f), s = Mathf.SmoothStep(0f, 1f, k);
                    Vector2 way = at[1 - from] - at[from], side = new Vector2(-way.y, way.x).normalized;
                    dot.rectTransform.anchoredPosition = Vector2.Lerp(at[from], at[1 - from], 0.16f + 0.68f * s) + side * (Mathf.Sin(s * Mathf.PI) * bow);
                    dot.rectTransform.localScale = Vector3.one * (1f + stir);
                    dot.color = Fade(Color.Lerp(start, end, s), Mathf.Clamp01(k * 5f - 0.7f) * Mathf.Clamp01((1f - k) * 5f - 0.7f) * 0.95f);
                });
            }
        }

        // A tiny star with a heartbeat, sweeping two beams through the shell it threw off.
        private void BuildPulsar()
        {
            Backdrop(0.09f, new Vector4(0.20f, 1.2f, 4f, 3f));
            var centre = new Vector2(0f, 40f);
            for (int i = 0; i < 2; i++) // each beat runs outwards
            {
                float late = i * 0.16f;
                var ring = Ripple(centre);
                moves.Add(t => Spread(ring, Mathf.Repeat(t * 0.42f - late, 1f), 0.25f, 2.9f, 1f, Hex(0x9ADCFF), 0.42f + 0.4f * stir));
            }
            var axis = Holder(centre, Vector2.one);
            Turning(axis, 13f, 38f);
            var beams = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var beam = beams[i] = LivingPiece("pulsar_beam", 1700f, Vector2.zero, 0.55f, default, true, axis);
                beam.rectTransform.pivot = new Vector2(0f, 0.5f);
                beam.rectTransform.anchoredPosition = Vector2.zero;
                beam.rectTransform.localEulerAngles = new Vector3(0f, 0f, i * 180f);
            }
            var field = LivingPiece("pulsar_field", 940f, Vector2.zero, 0f, default, true, axis);
            var glow = Glow(Color.clear, 900f, centre);
            var rays = Soft(FxSprites.Rays, Color.clear, Vector2.one * 900f, centre);
            Turning(rays.rectTransform, -7f);
            var star = Piece("pulsar_star", 330f, centre).rectTransform;
            moves.Add(t =>
            {
                float k = Mathf.Repeat(t * 0.42f, 1f), beat = Mathf.Exp(-k * 9f) + 0.7f * Mathf.Exp(-Mathf.Repeat(k - 0.16f, 1f) * 9f); // lub-dub
                beat += stir;
                star.localScale = Vector3.one * (1f + 0.13f * beat);
                glow.color = Hex(0x7AC4FF, 0.14f + 0.20f * beat);
                rays.color = Hex(0xCFEFFF, 0.08f + 0.16f * beat);
                field.color = new Color(1f, 1f, 1f, Mathf.Min(1f, 0.45f + 0.30f * beat));
                foreach (var beam in beams)
                {
                    beam.color = new Color(1f, 1f, 1f, Mathf.Min(1f, 0.62f + 0.25f * beat));
                    beam.rectTransform.localScale = new Vector3(1f, 1f + 0.12f * beat + 0.8f * stir, 1f);
                }
            });
            for (int i = 0; i < (still ? 14 : 46); i++) // sparks riding the wind from the star
            {
                float a = R(0f, 6.3f), phase = R(0f, 1f), pace = R(0.05f, 0.13f), size = R(5f, 13f);
                Color c = Color.Lerp(Hex(0x9AFFF0), Hex(0xFF9A6A), R(0f, 1f));
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f);
                var dot = Glow(Color.clear, size, centre);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * pace + phase, 1f);
                    dot.rectTransform.anchoredPosition = centre + way * Mathf.Lerp(120f, 1350f, k);
                    dot.color = Fade(c, Mathf.Clamp01(k * 6f) * (1f - k) * 0.95f);
                });
            }
        }

        // Down the throat of a tunnel of light, with another sky waiting at the far end. It all rushes when the pile burns.
        private void BuildWormhole()
        {
            Backdrop(0.17f, new Vector4(0.22f, 1.7f, 0f, 0f));
            var centre = new Vector2(0f, 40f);
            int rings = still ? 3 : 6;
            for (int i = 0; i < rings; i++)
            {
                float phase = i / (float)rings;
                var ring = Ripple(centre);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * 0.07f + phase, 1f);
                    ring.rectTransform.localScale = Vector3.one * (0.66f * Mathf.Pow(5.4f, k));
                    ring.color = Hex(0x7AB0FF, Mathf.Clamp01(k * 4f) * Mathf.Clamp01((1f - k) * 2.2f) * (0.12f + 0.36f * stir));
                });
            }
            var glow = Glow(Color.clear, 1150f, centre);
            var far = Piece("other_sky", 605f, centre).rectTransform;
            moves.Add(t =>
            {
                far.localEulerAngles = new Vector3(0f, 0f, -t * 2.2f);
                far.localScale = Vector3.one * (1f + 0.02f * Mathf.Sin(t * 0.8f) + 0.14f * stir);
                far.anchoredPosition = Seen(centre, 0.02f);
                glow.color = Hex(0x6AA0FF, 0.09f + 0.03f * Mathf.Sin(t * 0.9f) + 0.36f * stir);
            });
            for (int i = 0; i < (still ? 18 : 60); i++) // streaks of starlight
            {
                float a = R(0f, 6.3f), phase = R(0f, 1f), pace = R(0.10f, 0.24f), thick = R(3f, 7f);
                Color c = Color.Lerp(Hex(0xFFFFFF), i % 3 == 0 ? Hex(0xFFC47A) : Hex(0x8AE8FF), 0.6f);
                var image = Glow(Color.clear, thick, centre);
                var streak = image.rectTransform;
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * pace + phase, 1f), r = 290f * Mathf.Pow(5.2f, k), b = a + k * 0.5f;
                    streak.anchoredPosition = centre + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * r;
                    streak.localEulerAngles = new Vector3(0f, 0f, b * Mathf.Rad2Deg);
                    streak.localScale = new Vector3(3f + 14f * k * (1f + 0.8f * stir), 0.8f + k, 1f);
                    image.color = Fade(c, Mathf.Clamp01(k * 5f) * Mathf.Clamp01((1f - k) * 4f) * 0.9f);
                });
            }
            string[] names = { "rock_a", "planet_ringed", "rock_c", "planet_blue" };
            for (int i = 0; i < names.Length; i++) // lost worlds tumbling along the walls
            {
                float a = i * 1.62f + 0.5f, phase = i * 0.25f, spin = i % 2 == 0 ? 16f - 19f * i : 0f;
                var lost = Piece(names[i], new[] { 190f, 340f, 170f, 150f }[i], centre);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * 0.028f + phase, 1f), r = 310f * Mathf.Pow(5f, k), b = a + k * 1.1f;
                    lost.rectTransform.anchoredPosition = centre + new Vector2(Mathf.Cos(b) * r, Mathf.Sin(b) * r * 0.8f);
                    lost.rectTransform.localScale = Vector3.one * (0.12f + 1.15f * k * k);
                    if (spin != 0f) lost.rectTransform.localEulerAngles = new Vector3(0f, 0f, t * spin);
                    lost.color = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 6f) * Mathf.Clamp01((1f - k) * 6f));
                });
            }
        }

        // A planet caught in the moment it burst: its pieces hang round the burning heart, breathing in and out.
        private void BuildShatter()
        {
            Backdrop(0.08f, new Vector4(0.24f, 1.1f, 0f, 0f));
            var centre = new Vector2(0f, 40f);
            var rays = Soft(FxSprites.Rays, Color.clear, Vector2.one * 1700f, centre);
            Turning(rays.rectTransform, 4f);
            var ring = Ripple(centre);
            var fire = Glow(Color.clear, 760f, centre);
            moves.Add(t =>
            {
                float beat = 0.5f + 0.5f * Mathf.Sin(t * 1.1f);
                fire.color = Hex(0xFF9A3A, 0.10f + 0.12f * beat + 0.45f * stir);
                rays.color = Hex(0xFFC46A, 0.05f + 0.04f * beat + 0.35f * stir);
                Spread(ring, 1f - stir, 0.6f, 3.2f, 0.6f, Hex(0xFFD08A), stir > 0f ? 1f : 0f);
            });
            var back = Holder(Vector2.zero, Vector2.one);
            // the loose pieces, farthest first: where each hangs and how wide it is
            var plates = new[]
            {
                new Vector3(-332f, 134f, 333f), new Vector3(60f, 366f, 333f), new Vector3(35f, -271f, 667f), new Vector3(305f, 194f, 333f),
                new Vector3(-130f, 329f, 667f), new Vector3(185f, -195f, 333f), new Vector3(-243f, -56f, 333f), new Vector3(95f, 17f, 667f)
            };
            for (int i = 0; i < plates.Length; i++)
            {
                var home = new Vector2(plates[i].x, plates[i].y);
                Vector2 way = (home - centre).normalized;
                float phase = i * 1.3f, near = 0.32f + 0.05f * i, tilt = R(-6f, 6f);
                var rt = Piece("plate_" + i, plates[i].z, home).rectTransform;
                moves.Add(t =>
                {
                    rt.anchoredPosition = Seen(home + way * (6f + 12f * Mathf.Sin(t * 0.6f + phase) + 150f * stir) + new Vector2(0f, 6f * Mathf.Sin(t * 0.9f + phase)), near);
                    rt.localEulerAngles = new Vector3(0f, 0f, 2.2f * Mathf.Sin(t * 0.33f + phase) + tilt * 2f * stir);
                    rt.localScale = Vector3.one * (1f + 0.4f * near * stir);
                });
            }
            Rubble(centre, back);
            Motes(46, FxSprites.Dot, () => Color.Lerp(Hex(0xFF6A1E, 0.95f), Hex(0xFFE49A, 0.95f), R(0f, 1f)), 5f, 13f, new Vector2(22f, 26f), 34f, 0.75f);
        }

        // A tipped belt of rocks going round the planet. On the far side they go into `back`, and fade out where the planet would hide them.
        private void Rubble(Vector2 centre, RectTransform back)
        {
            int count = still ? 12 : 30;
            for (int i = 0; i < count; i++)
            {
                float start = i * Mathf.PI * 2f / count + R(-0.1f, 0.1f), wide = R(760f, 1120f), size = R(26f, 96f), spin = R(-30f, 30f), rise = R(-26f, 26f);
                var rock = Piece("rock_" + "abc"[i % 3], size, centre);
                var rt = rock.rectTransform;
                bool behind = false;
                moves.Add(t =>
                {
                    float a = start + rush * 0.075f, near = -Mathf.Sin(a), x = Mathf.Cos(a) * wide, y = Mathf.Sin(a) * wide * 0.24f + rise;
                    var at = new Vector2(x * 0.96f + y * 0.26f, y - x * 0.17f) * (1f + 0.1f * stir);
                    rt.anchoredPosition = Seen(centre + at, 0.3f + 0.1f * near);
                    rt.localScale = Vector3.one * (0.85f + 0.4f * near);
                    rt.localEulerAngles = new Vector3(0f, 0f, start * 90f + t * spin);
                    float shade = 0.72f + 0.28f * near;
                    rock.color = new Color(shade, shade, shade, near < 0f ? Mathf.Clamp01((at.magnitude - 420f) / 90f) : 1f);
                    if (behind == near < 0f) return;
                    behind = near < 0f;
                    rt.SetParent(behind ? back : stage, false);
                });
            }
        }
    }
}
