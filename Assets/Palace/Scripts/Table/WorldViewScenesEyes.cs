using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The All-Seeing: one enormous eye and a crowd of others, all watching whose turn it is.
    public sealed partial class WorldView
    {
        private void BuildEyes()
        {
            Backdrop(0.05f, new Vector4(0.26f, 0.9f, 5f, 3f));
            var centre = new Vector2(0f, 30f);
            GreatEye(centre);
            for (int i = 0; i < 2; i++) // a ring of marks each way round the great eye
            {
                float size = i == 0 ? 2050f : 1780f, way = i == 0 ? 2.4f : -3.6f;
                var tip = Holder(centre, new Vector2(1f, 0.56f));
                var ring = LivingPiece("watch_ring", size, Vector2.zero, 0f, default, true, tip);
                Turning(ring.rectTransform, way);
                moves.Add(t =>
                {
                    tip.anchoredPosition = Seen(centre, 0.18f);
                    ring.color = Hex(0xFFC070, 0.34f + 0.08f * Mathf.Sin(t * 0.9f + way) + 0.5f * stir);
                });
            }
            Mist(5, Hex(0x3A0C52, 0.20f), -480f, 90f, 460f);
            // the crowd: where each is and how wide, the small far ones first
            var spots = new[]
            {
                new Vector3(-170f, 505f, 120f), new Vector3(150f, 520f, 105f), new Vector3(-330f, -500f, 130f), new Vector3(330f, -510f, 140f), new Vector3(430f, 470f, 160f), new Vector3(-480f, 460f, 180f),
                new Vector3(-1230f, -110f, 200f), new Vector3(1240f, -130f, 210f), new Vector3(-640f, -440f, 200f), new Vector3(660f, -440f, 220f), new Vector3(-1130f, 160f, 190f), new Vector3(1130f, 130f, 200f),
                new Vector3(-1270f, 440f, 240f), new Vector3(1270f, 430f, 240f), new Vector3(-820f, 400f, 290f), new Vector3(830f, 385f, 310f), new Vector3(-960f, -330f, 310f), new Vector3(960f, -310f, 280f)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                float far = Mathf.InverseLerp(100f, 300f, spots[i].z);
                WatchingEye(new Vector2(spots[i].x, spots[i].y), spots[i].z * 1.5f, Color.Lerp(Hex(0xA890D0), Color.white, far), R(-9f, 9f), i % 3 == 1 ? 1 : 0, R(8f, 20f), 0.35f + 0.35f * far);
            }
            Motes(46, FxSprites.Dot, () => Color.Lerp(Hex(0xFF5A32, 0.9f), Hex(0xFFD890, 0.9f), R(0f, 1f)), 4f, 12f, new Vector2(6f, 26f), 34f, 0.8f);
        }

        // One of the crowd: it drifts, blinks when it likes and follows the turn.
        private void WatchingEye(Vector2 home, float size, Color tint, float lean, int kind, float drift, float near)
        {
            float phase = R(0f, 6.3f), pace = R(0.18f, 0.5f), every = R(4.5f, 9f);
            var root = Holder(home, Vector2.one);
            root.localEulerAngles = new Vector3(0f, 0f, lean);
            Glow(kind == 0 ? Hex(0xFF3A22, 0.20f) : Hex(0xB04AFF, 0.20f), size * 1.2f, Vector2.zero, root);
            Piece("watcher_" + kind, size, Vector2.zero, tint, root);
            var iris = Piece("watch_iris_" + kind, size * 0.19f, Vector2.zero, tint, root).rectTransform;
            var lid = Piece("watch_lid_" + kind, size, Vector2.zero, tint, root);
            lid.type = Image.Type.Filled;
            lid.fillMethod = Image.FillMethod.Vertical;
            lid.fillOrigin = (int)Image.OriginVertical.Top;
            moves.Add(t =>
            {
                Vector2 at = home + new Vector2(Mathf.Sin(t * pace + phase), Mathf.Cos(t * pace * 1.3f + phase)) * drift;
                root.anchoredPosition = Seen(at, near);
                root.localScale = Vector3.one * (1f + 0.12f * stir);
                Vector2 to = Vector2.ClampMagnitude((look - at) / 480f, 1f);
                iris.anchoredPosition = new Vector2(to.x * size * 0.09f, to.y * size * 0.008f); // as far as it can look and stay inside the lids
                iris.localScale = Vector3.one * (1f - 0.12f * stir);
                float shut = stir > 0f ? 0f : Mathf.SmoothStep(0f, 1f, 1.25f - Mathf.Abs(Mathf.Repeat(t + phase, every) / 0.12f - 1.25f)); // wide open when the pile burns
                lid.enabled = shut > 0f;
                lid.fillAmount = Mathf.Lerp(0.25f, 0.75f, shut);
            });
        }

        // The pupil breathes, and it goes wide when the pile burns.
        private void GreatEye(Vector2 centre)
        {
            var ball = Holder(centre, Vector2.one);
            var burn = Glow(Color.clear, 860f, Vector2.zero, ball);
            Piece("great_iris", 540f, Vector2.zero, null, ball);
            var fire = Glow(Color.clear, 520f, Vector2.zero, ball);
            var pupil = Piece("star_pupil", 330f, Vector2.zero, null, ball).rectTransform;
            moves.Add(t =>
            {
                ball.anchoredPosition = Seen(centre + new Vector2(Mathf.Clamp(look.x * 0.2f, -140f, 140f) + 4f * Mathf.Sin(t * 0.37f), Mathf.Clamp(look.y * 0.03f, -8f, 8f)), 0.10f);
                pupil.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t * 1.1f) - 0.45f * stir);
                pupil.localEulerAngles = new Vector3(0f, 0f, 6f * Mathf.Sin(t * 0.4f) + 90f * stir * stir);
                burn.color = Hex(0xFF7A2A, 0.10f + 0.05f * Mathf.Sin(t * 1.6f) + 0.3f * stir);
                fire.color = Hex(0xFFC060, 0.06f + 0.05f * Mathf.Sin(t * 1.3f) + 0.4f * stir);
            });
            Eyelid("great_lid", LidAt, LidWide, 0.10f, 23f, 0.4f);
        }
        private static readonly Vector2 LidAt = new Vector2(-1f, 42f); // printed when worlds_power.py cuts it out
        private const float LidWide = 2667f;
    }
}
