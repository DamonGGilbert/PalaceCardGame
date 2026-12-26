using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The prize wheel screen: the wheel (drawn in code), a pointer at the top, SPIN, the spins left or the time until the next free one.
    public sealed class PrizeWheelPanel : MonoBehaviour
    {
        private const float Radius = 290f, WheelX = -370f, WheelY = -16f, SideX = 350f;
        private const int LightCount = 20;
        private const float LightRadius = Radius * (239f / 256f);   // the middle of the dark rim
        private static readonly Color LightOn = new Color(1f, 0.96f, 0.78f), LightOff = new Color(0.55f, 0.42f, 0.22f);
        private readonly Image[] lights = new Image[LightCount];

        private Transform box;
        private GameObject rays;
        private RectTransform wheel;
        private RawImage face;
        private Texture2D faceTexture;
        private Button infoButton;
        private PrizeWheel.Prize[] shown;   // the wheel on screen
        private TextMeshProUGUI status, result;
        private Button spinButton, spinOne, spinAll, closeButton;
        private Action<CosmeticItem, Transform> draw; // how an item looks on a prize card
        private WheelCards cards;
        private float spun;          // clockwise degrees turned so far
        private bool spinning;

        public static PrizeWheelPanel Open(Transform parent, Action<CosmeticItem, Transform> drawItem = null)
        {
            var canvas = parent.GetComponentInParent<Canvas>();
            var root = canvas != null ? canvas.rootCanvas.transform : parent;
            var layer = UIKit.Layer(root, "PrizeWheel", UIKit.Scrim);
            UIKit.Bleed(layer);
            layer.SetAsLastSibling();
            var panel = layer.gameObject.AddComponent<PrizeWheelPanel>();
            panel.draw = drawItem;
            panel.Build(layer);
            return panel;
        }

        private void Build(RectTransform layer)
        {
            box = UIKit.FullPanel(layer, new Vector2(1480f, 720f));
            UIKit.Label(box, "Prize wheel", 60f, new Vector2(640f, 80f), new Vector2(SideX, 290f), TextAlignmentOptions.Center, UIKit.Gold, true);

            rays = MenuFx.Rays(box, new Vector2(WheelX, WheelY), Radius * 3.1f, new Color(1f, 0.8f, 0.35f, 0.3f));

            // A soft shadow under the wheel lifts it off the panel.
            UIBuild.Image("Shadow", box, FxSprites.Dot, new Color(0f, 0f, 0f, 0.55f), new Vector2(Radius * 2.25f, Radius * 2.25f), new Vector2(WheelX, WheelY - 16f)).raycastTarget = false;

            // The wheel and its labels turn together.
            wheel = UIBuild.Rect("Wheel", box, new Vector2(Radius * 2f, Radius * 2f), new Vector2(WheelX, WheelY));
            face = wheel.gameObject.AddComponent<RawImage>();
            face.raycastTarget = false;
            ShowWheel(PrizeWheel.Prizes);

            // Lights round the rim: they twinkle while waiting and chase round during a spin.
            for (int i = 0; i < LightCount; i++)
            {
                float a = i * Mathf.PI * 2f / LightCount;
                var bulb = UIBuild.Image("Light", box, UIKit.CircleSprite, LightOff, new Vector2(13f, 13f),
                    new Vector2(WheelX, WheelY) + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * LightRadius);
                bulb.raycastTarget = false;
                lights[i] = bulb;
            }

            // The pointer: a gold pin at the top pointing down at the winning segment.
            var pointer = UIBuild.Image("Pointer", box, PointerSprite(), Color.white, new Vector2(66f, 84f), new Vector2(WheelX, WheelY + Radius + 4f));
            pointer.raycastTarget = false;

            // The hub: a dark ring, a gold disc and a bright centre.
            var hub = UIBuild.Image("Hub", box, UIKit.CircleSprite, new Color(0.12f, 0.10f, 0.10f), new Vector2(96f, 96f), new Vector2(WheelX, WheelY));
            UIBuild.Image("HubGold", hub.transform, UIKit.CircleSprite, UIKit.Gold, new Vector2(76f, 76f), Vector2.zero);
            UIBuild.Image("HubShine", hub.transform, UIKit.CircleSprite, new Color(1f, 0.95f, 0.78f), new Vector2(40f, 40f), new Vector2(0f, 3f));
            StartCoroutine(Twinkle());

            result = UIKit.Label(box, "", 38f, new Vector2(690f, 100f), new Vector2(SideX, 175f), TextAlignmentOptions.Center, UIKit.Gold, true);
            result.textWrappingMode = TextWrappingModes.Normal;
            status = UIKit.Label(box, "", 24f, new Vector2(660f, 200f), new Vector2(SideX, 10f), TextAlignmentOptions.Center, UIKit.Muted);
            status.textWrappingMode = TextWrappingModes.Normal;

            spinButton = UIKit.Button(box, "SPIN", new Vector2(460f, 120f), new Vector2(SideX, -165f), OnSpin, true, 48f);
            // With more than one spin waiting: one at a time, or all together.
            spinOne = UIKit.Button(box, "SPIN", new Vector2(270f, 120f), new Vector2(SideX - 205f, -165f), OnSpin, true, 44f);
            spinAll = UIKit.Button(box, "SPIN ALL", new Vector2(390f, 120f), new Vector2(SideX + 140f, -165f), OnSpinAll, true, 44f);
            MenuFx.Shine(spinAll);
            closeButton = UIKit.Button(box, "Close", new Vector2(300f, 80f), new Vector2(SideX, -285f), () => Destroy(gameObject), false, 30f);

            PrizeWheel.Changed += Refresh;
            Refresh();
            StartCoroutine(Countdown());
            StartCoroutine(UIMotion.Appear(box));
        }

        // Puts this wheel on screen: its colours, its labels and its odds on the info button.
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
                // Two lines along each spoke: the prize in big letters, and a small word saying what it is ("10" / "coins").
                float deg = (i + 0.5f) * step, a = deg * Mathf.Deg2Rad;
                var (big, small) = prizes[i].WheelText;
                string text = "<b>" + big + "</b>\n<size=55%>" + small + "</size>";
                var label = UIBuild.Text("Prize", wheel, text, prizes[i].Jackpot ? 40f : 36f, prizes[i].Jackpot ? new Color(0.35f, 0.18f, 0.02f) : Color.white,
                    new Vector2(Radius * 0.5f, 78f), new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * Radius * 0.6f, TextAlignmentOptions.Center, UIKit.Font, true, false);
                label.enableAutoSizing = true;
                label.fontSizeMin = 14f;
                label.fontSizeMax = label.fontSize;
                label.lineSpacing = -18f;
                if (!prizes[i].Jackpot)
                {
                    label.outlineWidth = 0.2f;
                    label.outlineColor = new Color32(0, 0, 0, 150);
                }
                label.rectTransform.localEulerAngles = new Vector3(0f, 0f, deg <= 180f ? 90f - deg : 270f - deg);
            }

            if (infoButton != null) Destroy(infoButton.gameObject);
            infoButton = UIKit.InfoButton(box, new Vector2(690f, 300f), "Prize wheel", PrizeWheel.OddsText(prizes));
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
            // How many spins are waiting, big and gold; the small print underneath.
            string big = spins > 0
                ? "<size=190%><b><color=#F2C24D>" + (spins == 1 ? Loc.T("1 SPIN READY") : Loc.F("{0} SPINS READY", spins)) + "</color></b></size>"
                : "<size=130%><color=#E8DCC4>" + now + "</color></size>";
            status.text = big + "\n" + earn;
            if (rays != null) rays.SetActive(spins > 0 || spinning);
            spinButton.gameObject.SetActive(spins < 2);
            spinOne.gameObject.SetActive(spins > 1);
            spinAll.gameObject.SetActive(spins > 1);
            spinButton.interactable = spinOne.interactable = spinAll.interactable = !spinning && spins > 0;
            UIKit.SetButtonLabel(spinAll, Loc.F("SPIN ALL  x{0}", spins)); // how many are stored, on the button itself
            closeButton.interactable = !spinning;
        }

        // The rim lights: every other one glows, swapping slowly; during a spin they chase round fast.
        private IEnumerator Twinkle()
        {
            while (true)
            {
                bool motion = GameSettings.AnimationScale > 0f;
                int phase = spinning && motion ? Mathf.FloorToInt(Time.unscaledTime * 14f) : motion ? Mathf.FloorToInt(Time.unscaledTime / 0.6f) : 0;
                for (int i = 0; i < LightCount; i++)
                {
                    bool on = spinning ? (i + phase) % 4 == 0 : (i + phase) % 2 == 0;
                    lights[i].color = on ? LightOn : LightOff;
                }
                yield return null;
            }
        }

        private IEnumerator Countdown()
        {
            while (true)
            {
                yield return new WaitForSecondsRealtime(1f);
                if (!spinning) Refresh();
            }
        }

        // Testing only: press SPIN.
        public void TestSpin() => OnSpin();

        // Testing only: press SPIN ALL, what it gave, and tapping the first new item.
        public void TestSpinAll() => OnSpinAll();
        public System.Collections.Generic.List<PrizeWheel.Result> TestLast { get; private set; }
        public bool TestTapItem() => cards != null && cards.TestTapItem();

        private void OnSpinAll()
        {
            if (spinning) return;
            var won = PrizeWheel.SpinAll(); // every prize is given now; the cards just show them
            TestLast = won;
            if (won.Count == 0) { Refresh(); return; }
            StartCoroutine(WhirlThenCards(won));
        }

        // A quick whirl of the wheel, then every prize as a card to turn over.
        private IEnumerator WhirlThenCards(System.Collections.Generic.List<PrizeWheel.Result> won)
        {
            spinning = true;
            result.text = "";
            Refresh();
            float step = 360f / shown.Length;
            int lastTick = 0;
            for (float t = 0f; GameSettings.AnimationScale > 0f && t < 1.1f; t += Time.unscaledDeltaTime)
            {
                spun += Mathf.Lerp(200f, 1500f, t / 1.1f) * Time.unscaledDeltaTime;
                wheel.localEulerAngles = new Vector3(0f, 0f, -spun);
                int tick = Mathf.FloorToInt(spun / step);
                if (tick > lastTick + 1) { lastTick = tick; AudioManager.Play(Sfx.Select, 0.35f); }
                yield return null;
            }
            ShowWheel(PrizeWheel.Prizes);
            cards = WheelCards.Open(transform.parent, won, draw);
            while (cards != null) yield return null;
            spinning = false;
            Refresh();
        }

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

        // The old wheel shrinks away and the next one pops in.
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
            MenuFx.Prize(wheel, prize.Jackpot ? 60 : 26);
            if (prize.Type == PrizeWheel.Kind.Coins) MenuFx.Coins(wheel, prize.Amount);
            if (prize.Jackpot) StartCoroutine(JackpotFlash());
        }

        // The jackpot: the wheel flashes gold a few times.
        private IEnumerator JackpotFlash()
        {
            for (int i = 0; i < 6; i++)
            {
                face.color = i % 2 == 0 ? new Color(1f, 0.9f, 0.5f) : Color.white;
                yield return new WaitForSecondsRealtime(0.18f);
            }
            face.color = Color.white;
        }

        // drawing the wheel

        private static Texture2D iconTexture;
        private static string iconLayout;

        // The wheel on show, small, for the main menu's wheel button (redrawn when a new wheel is drawn).
        public static Texture2D IconTexture()
        {
            string layout = PrizeWheel.LayoutId;
            if (iconTexture != null && iconLayout == layout) return iconTexture;
            if (iconTexture != null) Destroy(iconTexture);
            iconLayout = layout;
            return iconTexture = DrawWheel(PrizeWheel.Prizes, 256);
        }

        // The modern wheel: bright segments that glow lighter towards the rim, a soft shadow just inside the rim (so the segments look set in).
        public static Texture2D DrawWheel(PrizeWheel.Prize[] prizes, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "prize_wheel", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float scale = size / 512f;
            float c = size * 0.5f, outer = c - 2f * scale, rim = outer - 30f * scale;
            float step = 360f / prizes.Length;
            var colours = new Color[prizes.Length];
            for (int i = 0; i < prizes.Length; i++) colours[i] = PrizeWheel.SegmentColour(prizes, i);
            Color rimDark = new Color(0.13f, 0.11f, 0.12f), rimDeep = new Color(0.07f, 0.06f, 0.07f), goldEdge = new Color(0.62f, 0.45f, 0.14f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = Mathf.Clamp01(outer - r);                   // soft outside edge
                    if (edge <= 0f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    Color col;
                    if (r > rim)
                    {
                        // The rim: gold lines at both edges, dark in between (darker at the outside).
                        if (r > outer - 3f * scale) col = goldEdge;
                        else if (r < rim + 4f * scale) col = UIKit.Gold;
                        else col = Color.Lerp(rimDark, rimDeep, (r - rim) / (outer - rim));
                    }
                    else
                    {
                        float angle = Mathf.Repeat(Mathf.Atan2(dx, dy) * Mathf.Rad2Deg, 360f); // clockwise from the top
                        int seg = Mathf.Clamp((int)(angle / step), 0, prizes.Length - 1);
                        Color baseCol = colours[seg];
                        float t = r / rim;
                        col = Color.Lerp(baseCol * 0.78f, Color.Lerp(baseCol, Color.white, 0.14f), t * t); // lighter towards the rim
                        float inset = Mathf.Clamp01((r - (rim - 14f * scale)) / (14f * scale));      // shadow just inside the rim
                        col = Color.Lerp(col, col * 0.62f, inset * inset);
                        float fromLine = Mathf.Abs(Mathf.Repeat(angle + step * 0.5f, step) - step * 0.5f) * Mathf.Deg2Rad * r;
                        float line = 1.6f * scale + 0.5f;
                        if (fromLine < line) col = Color.Lerp(Color.Lerp(col, Color.white, 0.8f), col, fromLine / line); // thin white dividers
                    }
                    col.a = edge;
                    px[y * size + x] = col;
                }
            tex.SetPixels32(px);
            tex.Apply();
            DrawnTextures.Track(tex); // restored if the phone wipes graphics memory
            return tex;
        }

        private static Sprite pointerSprite;

        // A gold map-pin pointer (a round head with a point below), drawn once in code.
        private static Sprite PointerSprite()
        {
            if (pointerSprite != null) return pointerSprite;
            const int W = 132, H = 168;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "wheel_pointer", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * H];
            var head = new Vector2(W * 0.5f, H - W * 0.5f);
            float headR = W * 0.5f - 4f;
            var tip = new Vector2(W * 0.5f, 4f);
            Color outline = new Color(0.35f, 0.22f, 0.05f), top = new Color(1f, 0.9f, 0.55f), bottom = new Color(0.88f, 0.62f, 0.16f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    // Distance to the pin: the head circle joined to the point by two tangent-ish straight sides.
                    float dHead = (p - head).magnitude - headR;
                    float side = Mathf.Abs(p.x - W * 0.5f) - Mathf.Lerp(0f, headR * 0.86f, Mathf.Clamp01((p.y - tip.y) / (head.y - tip.y)));
                    float dBody = p.y > head.y ? 999f : Mathf.Max(side, tip.y - p.y);
                    float d = Mathf.Min(dHead, dBody);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0f) { px[y * W + x] = new Color32(0, 0, 0, 0); continue; }
                    Color col = d > -5f ? outline : Color.Lerp(bottom, top, p.y / H);
                    if ((p - head).magnitude < headR * 0.34f) col = new Color(0.98f, 0.95f, 0.85f);   // a bright dot in the head
                    col.a = alpha;
                    px[y * W + x] = col;
                }
            tex.SetPixels32(px);
            tex.Apply();
            DrawnTextures.Track(tex); // restored if the phone wipes graphics memory
            return pointerSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
