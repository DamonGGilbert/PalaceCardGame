using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Things that turn up in more than one world: swimmers, smoke, lightning, rain and falling stars.
    public sealed partial class WorldView
    {
        // The same number every time for the nth go, 0 to 1.
        private static float Chance(int n, int salt) => Mathf.Repeat(Mathf.Sin(n * 12.9898f + salt * 78.233f) * 43758.547f, 1f);

        private static Image Tinted(Image image, int hex, float alpha = 1f)
        {
            image.color = Hex(hex, alpha);
            return image;
        }

        // Crosses the screen again and again: a fish, a bird, a ship. Drawn facing right; a minus speed turns it round.
        private RectTransform Passer(Image image, float y, float speed, float start, float near, float bob = 20f, float gap = 400f)
        {
            var rt = image.rectTransform;
            float path = Wide + rt.sizeDelta.x + gap, phase = R(0f, 6.3f);
            rt.localScale = new Vector3(speed < 0f ? -1f : 1f, 1f, 1f);
            moves.Add(t => rt.anchoredPosition = Seen(new Vector2(Mathf.Repeat(start * path + rush * speed, path) - path / 2f, y + Mathf.Sin(t * 0.5f + phase) * bob), near));
            return rt;
        }

        // Hangs about where it is, bobbing and turning a little.
        private RectTransform Floating(Image image, float near, float sway = 24f, float spin = 0f, float lean = 3f)
        {
            var rt = image.rectTransform;
            Vector2 at = rt.anchoredPosition;
            float phase = R(0f, 6.3f), pace = R(0.12f, 0.22f), start = R(0f, 360f);
            moves.Add(t =>
            {
                rt.anchoredPosition = Seen(at + new Vector2(Mathf.Sin(t * pace + phase), Mathf.Cos(t * pace * 1.3f + phase) * 0.7f) * sway, near);
                rt.localEulerAngles = new Vector3(0f, 0f, spin != 0f ? start + rush * spin : lean * Mathf.Sin(t * pace * 1.7f + phase));
            });
            return rt;
        }

        // A body between two wings that beat: a bat or a butterfly. root: where the wing joins, 0 to 1 over its picture. closed: how narrow a wing gets.
        private RectTransform Winged(string wing, string body, float span, float bodySize, Vector2 root, float beats, float closed)
        {
            var whole = Holder(Vector2.zero, Vector2.one);
            var wings = new RectTransform[2];
            for (int i = 0; i < 2; i++)
            {
                wings[i] = Piece(wing, span / 2f, Vector2.zero, null, whole).rectTransform;
                wings[i].pivot = root;
                wings[i].anchoredPosition = Vector2.zero;
            }
            Piece(body, span * bodySize, Vector2.zero, null, whole);
            float phase = R(0f, 6.3f);
            moves.Add(t =>
            {
                float beat = 0.5f + 0.5f * Mathf.Sin(rush * beats * 6.2832f + phase), open = Mathf.Lerp(closed, 1f, beat);
                wings[0].localScale = new Vector3(open, 1f, 1f);
                wings[1].localScale = new Vector3(-open, 1f, 1f);
            });
            return whole;
        }

        // An eyelid that drops from the top now and then: open nearly all the time, then a quick blink.
        private void Eyelid(string name, Vector2 at, float width, float near, float every, float phase)
        {
            var lid = Piece(name, width, at);
            lid.type = Image.Type.Filled;
            lid.fillMethod = Image.FillMethod.Vertical;
            lid.fillOrigin = (int)Image.OriginVertical.Top;
            moves.Add(t =>
            {
                float shut = Mathf.SmoothStep(0f, 1f, 1.25f - Mathf.Abs(Mathf.Repeat(t + phase * every, every) / 0.17f - 1.25f));
                lid.enabled = shut > 0f;
                lid.fillAmount = shut;
                lid.rectTransform.anchoredPosition = Seen(at, near);
            });
        }

        // Puffs that climb, spread and thin out.
        private void Smoke(Vector2 from, Vector2 rise, float small, float big, int count, Color color, float seconds, float near = 0.25f)
        {
            if (still) count = (count + 1) / 2;
            for (int i = 0; i < count; i++)
            {
                float start = (i + R(0f, 0.6f)) / count, lean = R(-0.12f, 0.12f), turn = R(-50f, 50f);
                var puff = Soft(FxSprites.Puff, Color.clear, Vector2.one * big, from);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t / seconds + start, 1f);
                    puff.rectTransform.anchoredPosition = Seen(from + rise * k + new Vector2(lean * rise.y * k, 0f), near);
                    puff.rectTransform.localScale = Vector3.one * Mathf.Lerp(small / big, 1f, Mathf.Sqrt(k));
                    puff.rectTransform.localEulerAngles = new Vector3(0f, 0f, turn * k);
                    puff.color = Fade(color, color.a * Mathf.Min(k * 7f, 1f) * (1f - k));
                });
            }
        }

        // Water pouring off an edge and thinning out on the way down.
        private void Falls(RectTransform from, Vector2 at, float width, float drop)
        {
            Soft(FxSprites.Dot, Hex(0xC8F0FF, 0.22f), new Vector2(width * 2f, drop * 1.7f), at + new Vector2(0f, -drop * 0.42f), from);
            for (int i = 0; i < (still ? 4 : 11); i++)
            {
                float start = i / 11f, x = R(-0.35f, 0.35f) * width, thick = R(0.3f, 0.7f) * width;
                var streak = Soft(FxSprites.Dot, Color.clear, new Vector2(thick, drop * 0.5f), Vector2.zero, from);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * 0.62f + start, 1f);
                    streak.rectTransform.anchoredPosition = at + new Vector2(x * (1f + k), -drop * k * (0.35f + 0.65f * k));
                    streak.rectTransform.localScale = new Vector3(0.7f + k * 1.2f, 0.35f + 0.9f * k, 1f);
                    streak.color = Hex(0xE8FAFF, 0.62f * (1f - k) * Mathf.Clamp01(k * 9f));
                });
            }
        }

        private void ShootingStars(int count, Color color, float lowest = 120f)
        {
            for (int i = 0; i < count; i++)
            {
                int salt = i;
                float every = R(7f, 12f), start = R(0f, every);
                var streak = Soft(FxSprites.Dot, Color.clear, new Vector2(260f, 5f), Vector2.zero);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t + start, every) / 0.8f;
                    if (k > 1f) { streak.color = Color.clear; return; }
                    int n = Mathf.FloorToInt((t + start) / every);
                    float angle = Mathf.Lerp(200f, 235f, Chance(n, salt)), a = angle * Mathf.Deg2Rad;
                    var from = new Vector2(Mathf.Lerp(-600f, 1300f, Chance(n, salt + 9)), Mathf.Lerp(lowest + 250f, 720f, Chance(n, salt + 5)));
                    streak.rectTransform.anchoredPosition = from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * k * 620f;
                    streak.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
                    streak.color = Fade(color, color.a * Mathf.Sin(k * Mathf.PI));
                });
            }
        }

        // Bolts strike somewhere between two points every so often, and all of them when the pile burns.
        private void Lightning(int count, Color color, Vector2 from, Vector2 to, float height, float every)
        {
            for (int i = 0; i < count; i++)
            {
                int salt = i;
                float gap = every * R(0.8f, 1.3f), start = R(0f, gap);
                var glow = Glow(Color.clear, height * 1.6f, from);
                var bolt = LivingPiece("bolt_" + i % 3, height * 0.5f, from, 0.1f, default, true);
                moves.Add(t =>
                {
                    float s = Mathf.Repeat(t + start, gap);
                    int n = Mathf.FloorToInt((t + start) / gap);
                    if (stir > 0f) { s = Mathf.Repeat((1f - stir) * 3f + salt * 0.37f, 1f) * 0.8f; n = salt + Mathf.FloorToInt((1f - stir) * 3f) * 7; }
                    float a = s < 0.05f ? 1f : s < 0.11f ? 0.25f : s < 0.18f ? 0.9f : Mathf.Clamp01(1f - (s - 0.18f) / 0.35f) * 0.9f;
                    bolt.enabled = glow.enabled = a > 0f;
                    if (a <= 0f) return;
                    var at = new Vector2(Mathf.Lerp(from.x, to.x, Chance(n, salt)), Mathf.Lerp(from.y, to.y, Chance(n, salt + 3)));
                    bolt.rectTransform.anchoredPosition = at;
                    bolt.rectTransform.localScale = new Vector3(Chance(n, salt + 6) > 0.5f ? 1f : -1f, 1f, 1f);
                    glow.rectTransform.anchoredPosition = at + new Vector2(0f, height * 0.25f);
                    bolt.color = Fade(color, a);
                    glow.color = Fade(color, a * 0.16f);
                });
            }
        }

        // Slanting rain. lean: how far it blows sideways for each unit it falls.
        private void Rain(int count, Color color, float lean, float speed)
        {
            if (still) count /= 3;
            for (int i = 0; i < count; i++)
            {
                float x = R(-1450f, 1450f), y = R(0f, 1700f), close = R(0.5f, 1f);
                var drop = Soft(FxSprites.Dot, Fade(color, color.a * close), new Vector2(2.5f + 2f * close, 90f + 80f * close), Vector2.zero).rectTransform;
                drop.localEulerAngles = new Vector3(0f, 0f, -Mathf.Atan(lean) * Mathf.Rad2Deg);
                moves.Add(t =>
                {
                    float fallen = Mathf.Repeat(y + rush * speed * close, 1700f);
                    drop.anchoredPosition = new Vector2(Mathf.Repeat(x - lean * fallen + 1450f, 2900f) - 1450f, 850f - fallen);
                });
            }
        }
    }
}
