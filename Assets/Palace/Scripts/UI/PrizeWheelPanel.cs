using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    /// <summary>
    /// The prize wheel screen: the wheel (drawn in code), a pointer at the top, SPIN, the spins left or the
    /// time until the next free one, and an info button with the exact odds for the wheel on show. Free spins
    /// only. After each win a fresh random wheel turns in (see <see cref="PrizeWheel"/>).
    /// </summary>
    public sealed class PrizeWheelPanel : MonoBehaviour
    {
        private const float Radius = 290f, WheelY = 95f;

        private Transform box;
        private RectTransform wheel;
        private RawImage face;
        private Texture2D faceTexture;
        private Button infoButton;
        private PrizeWheel.Prize[] shown;   // the wheel on screen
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
            box = UIKit.Panel(layer, new Vector2(900f, 1040f), Vector2.zero).transform;
            UIKit.Label(box, "Prize wheel", 50f, new Vector2(800f, 70f), new Vector2(0f, 470f), TextAlignmentOptions.Center, UIKit.Gold, true);

            // The wheel and its labels turn together.
            wheel = UIBuild.Rect("Wheel", box, new Vector2(Radius * 2f, Radius * 2f), new Vector2(0f, WheelY));
            face = wheel.gameObject.AddComponent<RawImage>();
            face.raycastTarget = false;
            ShowWheel(PrizeWheel.Prizes);

            // The pointer: a gold arrow at the top pointing down at the winning segment.
            var pointer = UIBuild.Image("Pointer", box, FxSprites.Chevron, UIKit.Gold, new Vector2(70f, 70f), new Vector2(0f, WheelY + Radius + 14f));
            pointer.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
            var hub = UIBuild.Image("Hub", box, UIKit.CircleSprite, new Color(0.16f, 0.09f, 0.04f), new Vector2(86f, 86f), new Vector2(0f, WheelY));
            UIBuild.Image("HubGold", hub.transform, UIKit.CircleSprite, UIKit.Gold, new Vector2(60f, 60f), Vector2.zero);

            result = UIKit.Label(box, "", 38f, new Vector2(840f, 56f), new Vector2(0f, -242f), TextAlignmentOptions.Center, UIKit.Gold, true);
            status = UIKit.Label(box, "", 24f, new Vector2(820f, 70f), new Vector2(0f, -308f), TextAlignmentOptions.Center, UIKit.Muted);
            status.textWrappingMode = TextWrappingModes.Normal;

            spinButton = UIKit.Button(box, "SPIN", new Vector2(300f, 84f), new Vector2(-170f, -430f), OnSpin, true, 36f);
            closeButton = UIKit.Button(box, "Close", new Vector2(240f, 84f), new Vector2(170f, -430f), () => Destroy(gameObject), false, 30f);

            PrizeWheel.Changed += Refresh;
            Refresh();
            StartCoroutine(Countdown());
            StartCoroutine(UIMotion.Appear(box));
        }

        /// <summary>Puts this wheel on screen: its colours, its labels and its odds on the info button.</summary>
        private void ShowWheel(PrizeWheel.Prize[] prizes)
        {
            shown = prizes;
            for (int i = wheel.childCount - 1; i >= 0; i--) Destroy(wheel.GetChild(i).gameObject);
            if (faceTexture != null) Destroy(faceTexture);
            face.texture = faceTexture = DrawWheel(prizes, 512);
            spun = 0f;
            wheel.localEulerAngles = Vector3.zero;

            float step = 360f / prizes.Length;
            for (int i = 0; i < prizes.Length; i++)
            {
                // Labels run along the spokes (outwards), turned so none is upside down before the spin.
                float deg = (i + 0.5f) * step, a = deg * Mathf.Deg2Rad;
                var label = UIBuild.Text("Prize", wheel, prizes[i].Label, prizes[i].Jackpot ? 36f : 30f, prizes[i].Jackpot ? new Color(1f, 0.97f, 0.8f) : Color.white,
                    new Vector2(Radius * 0.62f, 44f), new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * Radius * 0.6f, TextAlignmentOptions.Center, UIKit.Font, true, false);
                label.enableAutoSizing = true;
                label.fontSizeMin = 14f;
                label.fontSizeMax = label.fontSize;
                label.outlineWidth = 0.25f;
                label.outlineColor = new Color32(0, 0, 0, 210);
                label.rectTransform.localEulerAngles = new Vector3(0f, 0f, deg <= 180f ? 90f - deg : 270f - deg);
            }

            if (infoButton != null) Destroy(infoButton.gameObject);
            infoButton = UIKit.InfoButton(box, new Vector2(390f, 470f), "Prize wheel", PrizeWheel.OddsText(prizes));
        }

        private void OnDestroy()
        {
            PrizeWheel.Changed -= Refresh;
            if (faceTexture != null) Destroy(faceTexture);
        }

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
            var won = PrizeWheel.Spin(); // the prize is decided (and given) now; the wheel just shows it
            if (won.Index < 0) { Refresh(); return; }
            StartCoroutine(SpinTo(won));
        }

        private IEnumerator SpinTo(PrizeWheel.Result won)
        {
            int index = won.Index;
            spinning = true;
            result.text = "";
            Refresh();

            float step = 360f / won.Wheel.Length;
            // Land with the winning segment under the pointer, a little off centre so it looks natural.
            float centre = (index + 0.5f) * step;
            float jitter = UnityEngine.Random.Range(-step * 0.35f, step * 0.35f);
            float start = spun;
            float extra = Mathf.Repeat(360f - centre - jitter - start, 360f);
            float target = start + 360f * 5f + extra;
            bool motion = GameSettings.AnimationScale > 0f;
            float duration = motion ? 4.5f : 0.6f;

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
            Prize(won.Wheel[index], won.Message);

            // Let the win sink in, then turn in the next (new, random) wheel.
            yield return new WaitForSecondsRealtime(motion ? 1.8f : 0.4f);
            yield return SwapWheel();
            spinning = false;
            Refresh();
        }

        /// <summary>The old wheel shrinks away and the next one pops in.</summary>
        private IEnumerator SwapWheel()
        {
            bool motion = GameSettings.AnimationScale > 0f;
            const float half = 0.22f;
            for (float t = 0f; motion && t < half; t += Time.unscaledDeltaTime)
            {
                wheel.localScale = Vector3.one * Mathf.Lerp(1f, 0.05f, t / half);
                yield return null;
            }
            ShowWheel(PrizeWheel.Prizes);
            AudioManager.Play(Sfx.Select, 0.6f);
            for (float t = 0f; motion && t < half * 1.6f; t += Time.unscaledDeltaTime)
            {
                wheel.localScale = Vector3.one * UIMotion.BackOut(Mathf.Clamp01(t / (half * 1.6f)));
                yield return null;
            }
            wheel.localScale = Vector3.one;
        }

        private void Prize(PrizeWheel.Prize prize, string message)
        {
            AudioManager.Play(Sfx.Win, prize.Jackpot ? 1f : 0.8f);
            Haptics.Buzz();
            result.text = message;
            result.color = prize.Jackpot ? new Color(1f, 0.85f, 0.3f) : UIKit.Gold;
            StartCoroutine(UIMotion.PopIn(new[] { result.transform }));
            if (prize.Jackpot) StartCoroutine(JackpotFlash());
        }

        /// <summary>The jackpot: the wheel flashes gold a few times.</summary>
        private IEnumerator JackpotFlash()
        {
            for (int i = 0; i < 6; i++)
            {
                face.color = i % 2 == 0 ? new Color(1f, 0.9f, 0.5f) : Color.white;
                yield return new WaitForSecondsRealtime(0.18f);
            }
            face.color = Color.white;
        }

        // ------------------------------------------------------------------ drawing the wheel

        private static Texture2D iconTexture;
        private static string iconLayout;

        /// <summary>The wheel on show, small, for the main menu's wheel button (redrawn when a new wheel is drawn).</summary>
        public static Texture2D IconTexture()
        {
            string layout = PrizeWheel.LayoutId;
            if (iconTexture != null && iconLayout == layout) return iconTexture;
            if (iconTexture != null) Destroy(iconTexture);
            iconLayout = layout;
            return iconTexture = DrawWheel(PrizeWheel.Prizes, 256);
        }

        /// <summary>Coloured segments with light dividers, a gold rim and a dark outer ring.</summary>
        public static Texture2D DrawWheel(PrizeWheel.Prize[] prizes, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "prize_wheel", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float scale = size / 512f;
            float c = size * 0.5f, outer = c - 2f * scale, rim = outer - 14f * scale;
            float step = 360f / prizes.Length;
            var colours = new Color[prizes.Length];
            for (int i = 0; i < prizes.Length; i++) colours[i] = PrizeWheel.SegmentColour(prizes, i);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = Mathf.Clamp01(outer - r);                   // soft outside edge
                    if (edge <= 0f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    Color col;
                    if (r > rim) col = r > outer - 4f * scale ? new Color(0.25f, 0.14f, 0.05f) : UIKit.Gold;   // dark line, then the gold rim
                    else
                    {
                        float angle = Mathf.Repeat(Mathf.Atan2(dx, dy) * Mathf.Rad2Deg, 360f); // clockwise from the top
                        int seg = Mathf.Clamp((int)(angle / step), 0, prizes.Length - 1);
                        col = colours[seg];
                        float shade = 0.82f + 0.18f * (r / rim);                // a touch lighter towards the rim
                        col = new Color(col.r * shade, col.g * shade, col.b * shade);
                        float fromLine = Mathf.Abs(Mathf.Repeat(angle + step * 0.5f, step) - step * 0.5f) * Mathf.Deg2Rad * r;
                        float line = 2.2f * scale + 0.4f;
                        if (fromLine < line) col = Color.Lerp(new Color(1f, 0.97f, 0.88f), col, fromLine / line); // dividers
                    }
                    col.a = edge;
                    px[y * size + x] = col;
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
