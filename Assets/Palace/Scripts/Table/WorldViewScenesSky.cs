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

        // The sun's crown streams out behind the dark disc; its last bead of light flares when the pile burns.
        private void BuildEclipse()
        {
            var centre = new Vector2(0f, ThemeArt.EclipseY * 1000f);
            const float across = ThemeArt.EclipseR * 2000f;
            var halo = Glow(Hex(0x9ABEFF, 0.16f), 1500f, centre);
            var sky = UIBuild.Rect("Sky", transform, new Vector2(3000f, 1500f), new Vector2(0f, 420f)); // the crown stops at the hills
            var cut = sky.gameObject.AddComponent<RectMask2D>();
            cut.softness = new Vector2Int(0, 110);
            for (int i = 0; i < 2; i++)
            {
                float seed = 3f + i * 6f, way = i == 0 ? 1f : -1f;
                var crown = Pic("sun_crown" + i, 768, (p, px) => ThemeArt.SunCrown(p, seed), across / 0.42f, centre - new Vector2(0f, 420f), new Color(1f, 1f, 1f, 0.7f), sky);
                Turning(crown.rectTransform, way * 1.6f);
                moves.Add(t =>
                {
                    crown.color = new Color(1f, 1f, 1f, 0.58f + 0.16f * Mathf.Sin(t * 0.5f + seed) + 0.3f * stir);
                    crown.rectTransform.localScale = Vector3.one * (1f + 0.018f * Mathf.Sin(t * 0.7f + seed) + 0.12f * stir);
                });
            }
            moves.Add(t => halo.color = Hex(0x9ABEFF, 0.14f + 0.04f * Mathf.Sin(t * 0.6f) + 0.2f * stir));
            float[] loops = { 22f, 105f, 171f, 236f, 318f };
            for (int i = 0; i < loops.Length; i++) // loops of fire on the rim
            {
                float a = loops[i] * Mathf.Deg2Rad, phase = i * 1.9f, size = 84f + 22f * (i % 3);
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var loop = Pic("fire_loop", 128, ThemeArt.FireLoop, size, centre + way * across * 0.5f).rectTransform;
                loop.pivot = new Vector2(0.5f, 0.06f);
                loop.anchoredPosition = centre + way * across * 0.492f;
                loop.localEulerAngles = new Vector3(0f, 0f, loops[i] - 90f);
                moves.Add(t => loop.localScale = new Vector3(1f + 0.1f * Mathf.Sin(t * 0.9f + phase), 0.8f + 0.3f * Mathf.Sin(t * 0.5f + phase) + 0.9f * stir, 1f));
            }
            var bead = centre + new Vector2(Mathf.Cos(0.86f), Mathf.Sin(0.86f)) * across * 0.5f;
            var rays = Soft(FxSprites.Rays, Hex(0xFFF0D0, 0.2f), Vector2.one * 900f, bead);
            Pic("dark_disc", 640, ThemeArt.DarkDisc, across / 0.86f, centre);
            var core = Glow(Color.white, 120f, bead);
            var flare = Glow(Hex(0xFFF4E0, 0.4f), 420f, bead);
            var spark = Soft(FxSprites.Sparkle, Color.white, Vector2.one * 330f, bead);
            Turning(rays.rectTransform, 5f);
            moves.Add(t =>
            {
                float light = 0.35f + 0.1f * Mathf.Sin(t * 1.7f) + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 0.45f), 6f);
                light = Mathf.Min(1.25f, light + stir);
                flare.color = Hex(0xFFF4E0, light * 0.5f);
                rays.color = Hex(0xFFF0D0, light * 0.4f);
                core.color = Hex(0xFFFFFF, Mathf.Min(1f, light * 1.4f));
                spark.color = Hex(0xFFFFFF, Mathf.Min(1f, light));
                spark.rectTransform.localScale = Vector3.one * (0.6f + light * 0.7f);
            });
            Mist(4, Hex(0xE8703A, 0.09f), -400f, 60f, 520f);
            for (int i = 0; i < 6; i++) // the stones answer
            {
                float x = new[] { -830f, 830f, -1080f, 1080f, -1290f, 1290f }[i], phase = i * 0.8f;
                var glow = Glow(Color.clear, 330f, new Vector2(x, -240f + i / 2 * 30f));
                moves.Add(t => glow.color = Hex(0x7AB8FF, 0.05f + 0.04f * Mathf.Sin(t * 1.1f + phase) + 0.3f * stir));
            }
            Motes(40, FxSprites.Dot, () => Color.Lerp(Hex(0xFFB46A, 0.85f), Hex(0xCFE2FF, 0.85f), R(0f, 1f)), 4f, 11f, new Vector2(10f, 20f), 30f, 0.8f);
        }

        // Two black holes, one gold and one blue, circle each other and pull the light between them.
        private void BuildTwins()
        {
            var centre = new Vector2(0f, 40f);
            for (int i = 0; i < (still ? 2 : 4); i++) // ripples in space itself
            {
                float phase = i * 0.25f;
                var ring = Pic("ripple", 384, (p, px) => ThemeArt.Ripple(p), 1000f, centre, Color.clear);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * 0.075f + phase, 1f), size = Mathf.Lerp(0.5f, 3.3f, k);
                    ring.rectTransform.localScale = new Vector3(size, size * 0.52f, 1f);
                    ring.color = Hex(0xBFC8FF, (0.13f + 0.4f * stir) * Mathf.Clamp01(k * 5f) * (1f - k));
                });
            }
            Color[] hot = { Hex(0xFFC46A), Hex(0x6AE8FF) }, cool = { Hex(0xC82A2E), Hex(0x3A34E0) }, rim = { Hex(0xFFF2D2), Hex(0xE4FBFF) };
            var holes = new RectTransform[2];
            var at = new Vector2[2];
            for (int i = 0; i < 2; i++) holes[i] = DarkTwin(i, hot[i], cool[i], rim[i]);
            int front = -1, count = still ? 14 : 44;
            moves.Add(t =>
            {
                float a = t * 0.16f + 0.5f, reach = 1f - 0.28f * stir;
                for (int i = 0; i < 2; i++)
                {
                    float b = a + i * Mathf.PI, near = -Mathf.Sin(b);
                    at[i] = centre + new Vector2(Mathf.Cos(b) * 560f, Mathf.Sin(b) * 190f) * reach;
                    holes[i].anchoredPosition = at[i];
                    holes[i].localScale = Vector3.one * ((i == 0 ? 1f : 0.86f) * (1f + 0.2f * near) * (1f + 0.07f * stir));
                }
                int nearer = Mathf.Sin(a) < 0f ? 0 : 1;
                if (nearer == front) return;
                front = nearer;
                int low = Mathf.Min(holes[0].GetSiblingIndex(), holes[1].GetSiblingIndex()), high = Mathf.Max(holes[0].GetSiblingIndex(), holes[1].GetSiblingIndex());
                holes[1 - front].SetSiblingIndex(low);
                holes[front].SetSiblingIndex(high);
            });
            for (int i = 0; i < count; i++) // light torn from one to the other
            {
                int from = i % 2;
                float phase = R(0f, 1f), pace = R(0.09f, 0.17f), bow = R(110f, 330f), size = R(7f, 19f);
                Color start = hot[from], end = hot[1 - from];
                var dot = Glow(Color.clear, size, centre);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * pace + phase, 1f), s = Mathf.SmoothStep(0f, 1f, k);
                    Vector2 way = at[1 - from] - at[from], side = new Vector2(-way.y, way.x).normalized;
                    dot.rectTransform.anchoredPosition = Vector2.Lerp(at[from], at[1 - from], s) + side * (Mathf.Sin(s * Mathf.PI) * bow);
                    dot.rectTransform.localScale = Vector3.one * (1f + stir);
                    dot.color = Fade(Color.Lerp(start, end, s), Mathf.Clamp01(k * 5f - 0.7f) * Mathf.Clamp01((1f - k) * 5f - 0.7f) * 0.95f);
                });
            }
            Twinkles(26, Hex(0xFFFFFF, 0.9f), 14f, 34f, Spot);
        }

        private RectTransform DarkTwin(int which, Color hot, Color cool, Color rim)
        {
            var hole = Holder(Vector2.zero, Vector2.one);
            const float wide = 1050f;
            void Half(float side) // the far half of the gas goes behind the dark, the near half in front
            {
                var half = UIBuild.Rect("Half", hole, new Vector2(wide + 40f, 220f), new Vector2(0f, side * 110f));
                half.gameObject.AddComponent<RectMask2D>();
                var flat = UIBuild.Rect("Gas", half, Vector2.zero, new Vector2(0f, side * -110f));
                flat.localScale = new Vector3(1f, 0.28f, 1f);
                var disc = Pic("gas_wheel" + which, 640, (p, px) => ThemeArt.GasWheel(p, hot, cool), wide, Vector2.zero, new Color(1f, 1f, 1f, 0.95f), flat);
                Turning(disc.rectTransform, which == 0 ? -24f : 28f);
            }
            Half(1f);
            Pic("dark_heart" + which, 384, (p, px) => ThemeArt.DarkHeart(p, px, hot, rim), 760f, Vector2.zero, null, hole);
            Half(-1f);
            return hole;
        }

        // A tiny star with a heartbeat, sweeping two beams through the shell it threw off.
        private void BuildPulsar()
        {
            var centre = new Vector2(0f, 40f);
            for (int i = 0; i < 2; i++) // each beat runs outwards
            {
                float late = i * 0.16f;
                var ring = Pic("ripple", 384, (p, px) => ThemeArt.Ripple(p), 1000f, centre, Color.clear);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * 0.42f - late, 1f);
                    ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.25f, 2.9f, k);
                    ring.color = Hex(0x9ADCFF, (0.3f + 0.4f * stir) * Mathf.Pow(1f - k, 1.6f));
                });
            }
            var axis = Holder(centre, Vector2.one);
            Turning(axis, 13f, 38f);
            var beams = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var beam = beams[i] = Pic("star_beam", 512, (p, px) => ThemeArt.StarBeam(p), 1750f, Vector2.zero, new Color(1f, 1f, 1f, 0.7f), axis);
                beam.rectTransform.pivot = new Vector2(0.5f, 0f);
                beam.rectTransform.anchoredPosition = Vector2.zero;
                beam.rectTransform.localEulerAngles = new Vector3(0f, 0f, i * 180f);
            }
            var field = Pic("field_lines", 640, ThemeArt.FieldLines, 980f, Vector2.zero, new Color(1f, 1f, 1f, 0.6f), axis);
            var glow = Glow(Hex(0x7AC4FF, 0.4f), 900f, centre);
            var rays = Soft(FxSprites.Rays, Hex(0xCFEFFF, 0.2f), Vector2.one * 900f, centre);
            Turning(rays.rectTransform, -7f);
            var star = Pic("fierce_star", 256, ThemeArt.FierceStar, 380f, centre).rectTransform;
            moves.Add(t =>
            {
                float k = Mathf.Repeat(t * 0.42f, 1f), beat = Mathf.Exp(-k * 9f) + 0.7f * Mathf.Exp(-Mathf.Repeat(k - 0.16f, 1f) * 9f); // lub-dub
                beat += stir;
                star.localScale = Vector3.one * (1f + 0.13f * beat);
                glow.color = Hex(0x7AC4FF, 0.26f + 0.22f * beat);
                rays.color = Hex(0xCFEFFF, 0.10f + 0.16f * beat);
                field.color = new Color(1f, 1f, 1f, 0.42f + 0.25f * beat);
                foreach (var beam in beams)
                {
                    beam.color = new Color(1f, 1f, 1f, Mathf.Min(1f, 0.55f + 0.2f * beat));
                    beam.rectTransform.localScale = new Vector3(1f + 0.9f * stir, 1f, 1f);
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
                    float k = Mathf.Repeat(t * pace + phase, 1f);
                    dot.rectTransform.anchoredPosition = centre + way * Mathf.Lerp(120f, 1350f, k);
                    dot.color = Fade(c, Mathf.Clamp01(k * 6f) * (1f - k) * 0.95f);
                });
            }
        }

        // Down the throat of a tunnel of light, with another sky waiting at the far end.
        private void BuildWormhole()
        {
            var centre = new Vector2(0f, 40f);
            float gone = 0f, last = 0f, rush = 0f; // it all goes faster when the pile burns
            moves.Add(t =>
            {
                gone += Mathf.Clamp(t - last, 0f, still ? 9f : 0.05f) * (1f + 5f * stir);
                last = t;
                rush = gone;
            });
            int rings = still ? 3 : 6;
            for (int i = 0; i < rings; i++)
            {
                float phase = i / (float)rings, spin = i % 2 == 0 ? 9f : 13f;
                var ring = Pic("throat_ring", 768, (p, px) => ThemeArt.ThroatRing(p), 1000f, centre, Color.clear);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * 0.07f + phase, 1f);
                    ring.rectTransform.localScale = Vector3.one * (0.42f * Mathf.Pow(9.5f, k));
                    ring.rectTransform.localEulerAngles = new Vector3(0f, 0f, phase * 360f + rush * spin);
                    ring.color = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 4f) * Mathf.Clamp01((1f - k) * 2.2f) * (0.5f + 0.4f * stir));
                });
            }
            var glow = Glow(Hex(0x8AF0FF, 0.4f), 1150f, centre);
            var far = Pic("far_side", 512, ThemeArt.FarSide, 680f, centre).rectTransform;
            moves.Add(t =>
            {
                far.localEulerAngles = new Vector3(0f, 0f, -t * 2.2f);
                far.localScale = Vector3.one * (1f + 0.02f * Mathf.Sin(t * 0.8f) + 0.14f * stir);
                far.anchoredPosition = centre + look * 0.03f;
                glow.color = Hex(0x8AF0FF, 0.28f + 0.06f * Mathf.Sin(t * 0.9f) + 0.4f * stir);
            });
            for (int i = 0; i < (still ? 18 : 60); i++) // streaks of starlight
            {
                float a = R(0f, 6.3f), phase = R(0f, 1f), pace = R(0.10f, 0.24f), thick = R(3f, 7f);
                Color c = Color.Lerp(Hex(0xFFFFFF), i % 3 == 0 ? Hex(0xFFC47A) : Hex(0x8AE8FF), 0.6f);
                var streak = Glow(Color.clear, thick, centre).rectTransform;
                var image = streak.GetComponent<Image>();
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * pace + phase, 1f), r = 270f * Mathf.Pow(5.6f, k), b = a + k * 0.5f;
                    var way = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                    streak.anchoredPosition = centre + way * r;
                    streak.localEulerAngles = new Vector3(0f, 0f, b * Mathf.Rad2Deg);
                    streak.localScale = new Vector3(3f + 14f * k * (1f + 0.8f * stir), 0.8f + k, 1f);
                    image.color = Fade(c, Mathf.Clamp01(k * 5f) * Mathf.Clamp01((1f - k) * 4f) * 0.9f);
                });
            }
            for (int i = 0; i < 4; i++) // lost worlds tumbling along the walls
            {
                float a = i * 1.62f + 0.5f, phase = i * 0.25f, spin = i % 2 == 0 ? 16f : -22f;
                int kind = i;
                var lost = i == 1 ? Pic("planet_ringed", 320, (p, px) => ThemeArt.Planet(p, px, ThemeArt.C(0xFFC890), ThemeArt.C(0x7A3A5A), true), 300f, centre)
                    : i == 3 ? Pic("planet_blue", 256, (p, px) => ThemeArt.Planet(p, px, ThemeArt.C(0x7AD8FF), ThemeArt.C(0x1C2A8A), false), 130f, centre)
                    : Pic("rock" + kind, 224, (p, px) => ThemeArt.SpaceRock(p, px, kind), 170f, centre);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(rush * 0.028f + phase, 1f), r = 300f * Mathf.Pow(5.2f, k), b = a + k * 1.1f;
                    lost.rectTransform.anchoredPosition = centre + new Vector2(Mathf.Cos(b) * r, Mathf.Sin(b) * r * 0.8f);
                    lost.rectTransform.localScale = Vector3.one * (0.12f + 1.15f * k * k);
                    if (kind % 2 == 0) lost.rectTransform.localEulerAngles = new Vector3(0f, 0f, t * spin);
                    lost.color = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 6f) * Mathf.Clamp01((1f - k) * 6f));
                });
            }
        }

        // A planet caught in the moment it burst: its pieces hang round the burning heart, breathing in and out.
        private void BuildShatter()
        {
            var centre = new Vector2(0f, 40f);
            const float across = 880f;
            var fire = Glow(Hex(0xFF7A2A, 0.4f), 1700f, centre);
            var rays = Soft(FxSprites.Rays, Hex(0xFFC46A, 0.2f), Vector2.one * 1500f, centre);
            Turning(rays.rectTransform, 4f);
            var ring = Pic("ripple", 384, (p, px) => ThemeArt.Ripple(p), 1000f, centre, Color.clear);
            var belt = UIBuild.Stretch("FarBelt", transform);
            var heart = Pic("molten_heart", 320, ThemeArt.MoltenHeart, 560f, centre).rectTransform;
            Turning(heart, 6f);
            moves.Add(t =>
            {
                float beat = 0.5f + 0.5f * Mathf.Sin(t * 1.1f);
                fire.color = Hex(0xFF7A2A, 0.26f + 0.08f * beat + 0.35f * stir);
                rays.color = Hex(0xFFC46A, 0.12f + 0.06f * beat + 0.4f * stir);
                heart.localScale = Vector3.one * (1f + 0.03f * beat + 0.14f * stir);
                ring.rectTransform.localScale = new Vector3(1f, 0.6f, 1f) * Mathf.Lerp(3.2f, 0.6f, stir);
                ring.color = Hex(0xFFD08A, stir > 0f ? 0.75f * Mathf.Clamp01((1f - stir) * 8f) * stir : 0f);
            });
            for (int i = 0; i < ThemeArt.WorldPieces; i++)
            {
                int piece = i;
                Vector2 way = ThemeArt.PieceAt(i).normalized;
                float phase = i * 1.3f, far = (i % 2 == 0 ? 34f : 74f) + R(0f, 26f), tilt = R(-6f, 6f);
                var rt = Pic("planet_piece" + i, 448, (p, px) => ThemeArt.PlanetPiece(p, px, piece), across, centre).rectTransform;
                rt.pivot = ThemeArt.PieceAt(i) * 0.5f + Vector2.one * 0.5f; // each turns about its own middle
                Vector2 home = centre + ThemeArt.PieceAt(i) * across * 0.5f;
                rt.anchoredPosition = home;
                moves.Add(t =>
                {
                    rt.anchoredPosition = home + way * (far + 16f * Mathf.Sin(t * 0.6f + phase) + 130f * stir) + new Vector2(0f, 6f * Mathf.Sin(t * 0.9f + phase));
                    rt.localEulerAngles = new Vector3(0f, 0f, tilt + 3f * Mathf.Sin(t * 0.33f + phase) + tilt * 2f * stir);
                });
            }
            for (int i = 0; i < (still ? 12 : 30); i++) // a belt of rubble going round it
            {
                int kind = i % 4;
                float start = i * Mathf.PI * 2f / (still ? 12 : 30) + R(-0.1f, 0.1f), wide = R(760f, 1120f), size = R(26f, 96f), spin = R(-30f, 30f), rise = R(-26f, 26f);
                var rock = Pic("rock" + kind, 224, (p, px) => ThemeArt.SpaceRock(p, px, kind), size, centre);
                var rt = rock.rectTransform;
                bool behind = false;
                moves.Add(t =>
                {
                    float a = start + t * 0.075f, near = -Mathf.Sin(a), x = Mathf.Cos(a) * wide, y = Mathf.Sin(a) * wide * 0.24f + rise;
                    rt.anchoredPosition = centre + new Vector2(x * 0.96f + y * 0.26f, y - x * 0.17f) * (1f + 0.1f * stir); // tipped over
                    rt.localScale = Vector3.one * (0.85f + 0.4f * near);
                    rt.localEulerAngles = new Vector3(0f, 0f, start * 90f + t * spin);
                    float shade = 0.72f + 0.28f * near;
                    rock.color = new Color(shade, shade, shade, 1f);
                    if (behind == near < 0f) return;
                    behind = near < 0f;
                    rt.SetParent(behind ? belt : transform, false);
                });
            }
            Motes(46, FxSprites.Dot, () => Color.Lerp(Hex(0xFF6A1E, 0.95f), Hex(0xFFE49A, 0.95f), R(0f, 1f)), 5f, 13f, new Vector2(22f, 26f), 34f, 0.75f);
        }
    }
}
