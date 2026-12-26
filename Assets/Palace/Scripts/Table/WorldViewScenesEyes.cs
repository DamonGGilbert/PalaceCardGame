using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The All-Seeing: one enormous eye behind the pile and a crowd of others in the dark, all watching whoever's turn it is.
    public sealed partial class WorldView
    {
        private void BuildEyes()
        {
            var centre = new Vector2(0f, ThemeArt.GreatEyeY * 1000f);
            var glow = Glow(Hex(0xFF3A2A, 0.3f), 2100f, centre);
            var rays = Soft(FxSprites.Rays, Hex(0xFFB060, 0.12f), Vector2.one * 1900f, centre);
            Turning(rays.rectTransform, 2.5f);
            Mist(9, Hex(0x3A0C52, 0.42f), 60f, 520f, 460f);
            for (int i = 0; i < 2; i++) // a ring of marks each way round the great eye
            {
                float size = i == 0 ? 1560f : 1330f, way = i == 0 ? 2.4f : -3.6f;
                var tip = Holder(centre, new Vector2(1f, 0.62f));
                var ring = Pic("eye_ring", 768, ThemeArt.WatchRing, size, Vector2.zero, Hex(0xFFC070, 0.4f), tip);
                Turning(ring.rectTransform, way);
                moves.Add(t => ring.color = Hex(0xFFC070, 0.26f + 0.08f * Mathf.Sin(t * 0.9f + way) + 0.5f * stir));
            }

            var spots = new[]
            {
                new Vector3(-820f, 440f, 280f), new Vector3(830f, 420f, 300f), new Vector3(-480f, 500f, 170f), new Vector3(430f, 510f, 150f), new Vector3(-900f, -340f, 300f),
                new Vector3(900f, -310f, 270f), new Vector3(-640f, -470f, 190f), new Vector3(660f, -470f, 210f), new Vector3(-960f, 110f, 170f), new Vector3(960f, 80f, 180f),
                new Vector3(-690f, 215f, 130f), new Vector3(700f, 200f, 120f), new Vector3(-720f, -130f, 120f), new Vector3(725f, -120f, 135f), new Vector3(-170f, 520f, 110f), new Vector3(150f, 535f, 95f),
                new Vector3(-1240f, 300f, 260f), new Vector3(1250f, 260f, 250f), new Vector3(-1230f, -160f, 190f), new Vector3(1240f, -190f, 200f), new Vector3(-330f, -500f, 120f), new Vector3(330f, -510f, 130f)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                float far = Mathf.InverseLerp(90f, 300f, spots[i].z);
                WatchingEye(new Vector2(spots[i].x, spots[i].y), spots[i].z, Color.Lerp(Hex(0xA878C8), Color.white, far), R(-9f, 9f), i % 3 == 1 ? 1 : 0, R(8f, 24f));
            }

            GreatEye(centre);
            moves.Add(t =>
            {
                glow.color = Hex(0xFF3A2A, 0.22f + 0.05f * Mathf.Sin(t * 0.8f) + 0.35f * stir);
                rays.color = Hex(0xFFB060, 0.08f + 0.4f * stir);
            });
            Mist(5, Hex(0x14041E, 0.55f), -520f, 90f, 420f);
            Motes(46, FxSprites.Dot, () => Color.Lerp(Hex(0xFF5A32, 0.9f), Hex(0xFFD890, 0.9f), R(0f, 1f)), 4f, 12f, new Vector2(6f, 26f), 34f, 0.8f);
        }

        // One of the crowd: it drifts, blinks when it likes and follows the turn.
        private void WatchingEye(Vector2 home, float size, Color tint, float lean, int kind, float drift)
        {
            float phase = R(0f, 6.3f), blink = R(0f, 1f), pace = R(0.18f, 0.5f);
            var root = Holder(home, Vector2.one);
            root.localEulerAngles = new Vector3(0f, 0f, lean);
            Glow(kind == 0 ? Hex(0xFF3A22, 0.26f) : Hex(0xB04AFF, 0.26f), size * 1.7f, Vector2.zero, root);
            Pic("eye_ball", 384, ThemeArt.EyeBall, size, Vector2.zero, tint, root);
            var iris = Pic("eye_iris" + kind, 384, (p, px) => ThemeArt.WatchIris(p, px, kind), size * 0.35f, Vector2.zero, tint, root).rectTransform;
            moves.Add(t =>
            {
                Vector2 at = home + new Vector2(Mathf.Sin(t * pace + phase), Mathf.Cos(t * pace * 1.3f + phase)) * drift;
                root.anchoredPosition = at;
                root.localScale = new Vector3(1f, Lids(t, blink) * (1f + 0.22f * stir), 1f);
                Vector2 to = Vector2.ClampMagnitude((look - at) / 480f, 1f);
                iris.anchoredPosition = new Vector2(to.x * size * 0.125f, to.y * size * 0.02f); // as far as it can look and stay inside the lids
                iris.localScale = Vector3.one * (1f - 0.2f * stir);
            });
        }

        // The great eye: its fibres turn slowly, its star-shaped pupil breathes, and it goes wide when the pile burns.
        private void GreatEye(Vector2 centre)
        {
            const float size = 1500f;
            var root = Holder(centre, Vector2.one);
            Pic("great_ball", 1024, ThemeArt.EyeBall, size, Vector2.zero, null, root);
            var ball = UIBuild.Rect("Ball", root, Vector2.zero, Vector2.zero);
            var burn = Glow(Hex(0xFF7A2A, 0.5f), 860f, Vector2.zero, ball);
            Pic("great_iris", 768, ThemeArt.GreatIris, 540f, Vector2.zero, null, ball);
            var fibres = Pic("great_fibres", 768, ThemeArt.IrisFibres, 530f, Vector2.zero, Hex(0xFFE0A0, 0.6f), ball);
            Turning(fibres.rectTransform, 5f);
            var pupil = Pic("great_pupil", 384, ThemeArt.StarPupil, 330f, Vector2.zero, null, ball).rectTransform;
            var shine = Glow(Hex(0xFFFFFF, 0.5f), 90f, new Vector2(-120f, 130f), ball);
            moves.Add(t =>
            {
                float wide = Mathf.Repeat(t, 23f) < 0.34f ? Mathf.Max(0.04f, Mathf.Abs(Mathf.Repeat(t, 23f) / 0.17f - 1f)) : 1f; // a slow blink now and then
                root.localScale = new Vector3(1f + 0.03f * stir, wide * (1f + 0.012f * Mathf.Sin(t * 0.8f) + 0.13f * stir), 1f);
                ball.anchoredPosition = new Vector2(Mathf.Clamp(look.x * 0.2f, -140f, 140f), Mathf.Clamp(look.y * 0.05f, -20f, 20f));
                pupil.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t * 1.1f) - 0.45f * stir);
                pupil.localEulerAngles = new Vector3(0f, 0f, 6f * Mathf.Sin(t * 0.4f) + 90f * stir * stir);
                burn.color = Hex(0xFF7A2A, 0.34f + 0.07f * Mathf.Sin(t * 1.6f) + 0.5f * stir);
                fibres.color = Hex(0xFFE0A0, 0.45f + 0.1f * Mathf.Sin(t * 1.3f) + 0.5f * stir);
                shine.color = Hex(0xFFFFFF, 0.4f + 0.4f * stir);
            });
        }
    }
}
