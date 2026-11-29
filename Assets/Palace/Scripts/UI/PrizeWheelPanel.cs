using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    /// <summary>
    /// The prize wheel screen: the wheel (drawn in code), a pointer at the top, SPIN, the spins left or the
    /// time until the next free one, and an info button with the exact odds. Free spins only.
    /// </summary>
    public sealed class PrizeWheelPanel : MonoBehaviour
    {
        private const float Radius = 270f;

        private RectTransform wheel;
        private TextMeshProUGUI status, result;
        private Button spinButton, closeButton;
        private float spun;          // clockwise degrees turned so far
        private bool spinning;

        public static PrizeWheelPanel Open(Transform parent)
        {
            var canvas = parent.GetComponentInParent<Canvas>();
            var root = canvas != null ? canvas.rootCanvas.transform : parent;
            var layer = UIKit.Layer(root, "PrizeWheel", UIKit.Scrim);
            layer.SetAsLastSibling();
            var panel = layer.gameObject.AddComponent<PrizeWheelPanel>();
            panel.Build(layer);
            return panel;
        }

        private void Build(RectTransform layer)
        {
            var box = UIKit.Panel(layer, new Vector2(900f, 1000f), Vector2.zero).transform;
            UIKit.Label(box, "Prize wheel", 50f, new Vector2(800f, 70f), new Vector2(0f, 440f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.InfoButton(box, new Vector2(390f, 440f), "Prize wheel", OddsText());

            // The wheel and its labels turn together.
            wheel = UIBuild.Rect("Wheel", box, new Vector2(Radius * 2f, Radius * 2f), new Vector2(0f, 90f));
            var face = wheel.gameObject.AddComponent<RawImage>();
            face.texture = WheelTexture();
            face.raycastTarget = false;
            var prizes = PrizeWheel.Prizes;
            float step = 360f / prizes.Length;
            for (int i = 0; i < prizes.Length; i++)
            {
                float a = (i + 0.5f) * step * Mathf.Deg2Rad;
                var label = UIBuild.Text("Prize", wheel, prizes[i].Label, prizes[i].Coins >= 500 ? 40f : 34f, Color.white, new Vector2(170f, 50f),
                    new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * Radius * 0.66f, TextAlignmentOptions.Center, UIKit.Font, true, false);
                label.outlineWidth = 0.25f;
                label.outlineColor = new Color32(0, 0, 0, 200);
                label.rectTransform.localEulerAngles = new Vector3(0f, 0f, -(i + 0.5f) * step);
            }

            // The pointer: a gold arrow at the top pointing down at the winning segment.
            var pointer = UIBuild.Image("Pointer", box, FxSprites.Chevron, UIKit.Gold, new Vector2(84f, 84f), new Vector2(0f, 90f + Radius + 18f));
            pointer.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
            var hub = UIBuild.Image("Hub", box, UIKit.CircleSprite, new Color(0.16f, 0.09f, 0.04f), new Vector2(86f, 86f), new Vector2(0f, 90f));
            UIBuild.Image("HubGold", hub.transform, UIKit.CircleSprite, UIKit.Gold, new Vector2(60f, 60f), Vector2.zero);

            result = UIKit.Label(box, "", 40f, new Vector2(820f, 56f), new Vector2(0f, -232f), TextAlignmentOptions.Center, UIKit.Gold, true);
            status = UIKit.Label(box, "", 24f, new Vector2(820f, 70f), new Vector2(0f, -296f), TextAlignmentOptions.Center, UIKit.Muted);
            status.textWrappingMode = TextWrappingModes.Normal;

            spinButton = UIKit.Button(box, "SPIN", new Vector2(300f, 84f), new Vector2(-170f, -405f), OnSpin, true, 36f);
            closeButton = UIKit.Button(box, "Close", new Vector2(240f, 84f), new Vector2(170f, -405f), () => Destroy(gameObject), false, 30f);

            PrizeWheel.Changed += Refresh;
            Refresh();
            StartCoroutine(Countdown());
            StartCoroutine(UIMotion.Appear(box));
        }

        private void OnDestroy() => PrizeWheel.Changed -= Refresh;

        private void Refresh()
        {
            if (this == null || status == null) return;
            int spins = PrizeWheel.SpinsAvailable;
            string earn = Loc.F("Free spin every {0} hours. Bonus spins: finish {1} games ({2}/{1}) or all 3 daily challenges.",
                PrizeWheel.FreeSpinHours, PrizeWheel.GamesPerBonusSpin, PrizeWheel.GamesTowardBonus);
            string now = spins > 0
                ? (spins == 1 ? Loc.T("You have 1 spin.") : Loc.F("You have {0} spins.", spins))
                : Loc.F("Next free spin in {0}.", PrizeWheel.Describe(PrizeWheel.UntilFreeSpin));
            status.text = now + "\n" + earn;
            spinButton.interactable = !spinning && spins > 0;
            closeButton.interactable = !spinning;
        }

        private IEnumerator Countdown()
        {
            while (true)
            {
                yield return new WaitForSecondsRealtime(1f);
                if (!spinning) Refresh();
            }
        }

        /// <summary>Testing only: press SPIN.</summary>
        public void TestSpin() => OnSpin();

        private void OnSpin()
        {
            if (spinning) return;
            int index = PrizeWheel.Spin(); // the prize is decided (and paid) now; the wheel just shows it
            if (index < 0) { Refresh(); return; }
            StartCoroutine(SpinTo(index));
        }

        private IEnumerator SpinTo(int index)
        {
            spinning = true;
            result.text = "";
            Refresh();

            var prizes = PrizeWheel.Prizes;
            float step = 360f / prizes.Length;
            // Land with the winning segment under the pointer, a little off centre so it looks natural.
            float centre = (index + 0.5f) * step;
            float jitter = UnityEngine.Random.Range(-step * 0.35f, step * 0.35f);
            float start = spun;
            float extra = Mathf.Repeat(360f - centre - jitter - start, 360f);
            float target = start + 360f * 5f + extra;
            float duration = GameSettings.AnimationScale > 0f ? 4.5f : 0.6f;

            int lastTick = Mathf.FloorToInt(start / step);
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                float eased = 1f - Mathf.Pow(1f - k, 4f); // fast, then a long slow finish
                spun = Mathf.Lerp(start, target, eased);
                wheel.localEulerAngles = new Vector3(0f, 0f, -spun);
                int tick = Mathf.FloorToInt(spun / step);
                if (tick != lastTick) { lastTick = tick; AudioManager.Play(Sfx.Select, 0.35f); }
                yield return null;
            }
            spun = target;
            wheel.localEulerAngles = new Vector3(0f, 0f, -spun);

            Prize(prizes[index]);
            spinning = false;
            Refresh();
        }

        private void Prize(PrizeWheel.Prize prize)
        {
            AudioManager.Play(Sfx.Win, 0.8f);
            Haptics.Buzz();
            result.text = prize.Coins >= 500 ? Loc.F("JACKPOT! +{0} coins!", prize.Coins)
                : prize.Coins > 0 ? Loc.F("You won {0} coins!", prize.Coins)
                : Loc.F("You won {0} XP!", prize.Xp);
            StartCoroutine(UIMotion.PopIn(new[] { result.transform }));
        }

        /// <summary>How to earn spins and the exact chance of each prize.</summary>
        private static string OddsText()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(Loc.F("A free spin every {0} hours, plus a bonus spin for every {1} games you finish and for finishing all 3 daily challenges (keep up to {2}). Spins are always free.",
                PrizeWheel.FreeSpinHours, PrizeWheel.GamesPerBonusSpin, PrizeWheel.MaxBonusSpins));
            sb.Append("\n\n").Append(Loc.T("Chances:")).Append('\n');
            var sorted = (PrizeWheel.Prize[])PrizeWheel.Prizes.Clone();
            Array.Sort(sorted, (a, b) => b.Weight.CompareTo(a.Weight));
            foreach (var p in sorted)
                sb.Append(p.Coins > 0 ? Loc.F("{0} coins", p.Coins) : Loc.F("{0} XP", p.Xp)).Append(":  ").Append(p.Weight).Append("%\n");
            return sb.ToString().TrimEnd();
        }

        // ------------------------------------------------------------------ drawing the wheel

        private static Texture2D wheelTexture;

        /// <summary>Coloured segments with white dividers, a gold rim and a dark outer ring (drawn once).</summary>
        private static Texture2D WheelTexture()
        {
            if (wheelTexture != null) return wheelTexture;
            const int size = 512;
            var prizes = PrizeWheel.Prizes;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "prize_wheel", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float c = size * 0.5f, outer = c - 2f, rim = outer - 14f;
            float step = 360f / prizes.Length;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = Mathf.Clamp01(outer - r);                   // soft outside edge
                    if (edge <= 0f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    Color col;
                    if (r > rim) col = r > outer - 4f ? new Color(0.25f, 0.14f, 0.05f) : UIKit.Gold;   // dark line, then the gold rim
                    else
                    {
                        float angle = Mathf.Repeat(Mathf.Atan2(dx, dy) * Mathf.Rad2Deg, 360f); // clockwise from the top
                        int seg = Mathf.Clamp((int)(angle / step), 0, prizes.Length - 1);
                        col = prizes[seg].Colour;
                        float shade = 0.82f + 0.18f * (r / rim);                // a touch lighter towards the rim
                        col = new Color(col.r * shade, col.g * shade, col.b * shade);
                        float fromLine = Mathf.Abs(Mathf.Repeat(angle + step * 0.5f, step) - step * 0.5f) * Mathf.Deg2Rad * r;
                        if (fromLine < 2.2f) col = Color.Lerp(new Color(1f, 0.97f, 0.88f), col, fromLine / 2.2f); // dividers
                    }
                    col.a = edge;
                    px[y * size + x] = col;
                }
            tex.SetPixels32(px);
            tex.Apply();
            return wheelTexture = tex;
        }
    }
}
