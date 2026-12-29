using System;
using System.Collections.Generic;
using Palace.Core;
using UnityEngine;

namespace Palace
{
    // The moving tiles in Customise: they show the real thing, small and silent. Those on screen take turns,
    // so only a few are ever moving at once and the shop stays smooth.
    public abstract class ShopShow : MonoBehaviour
    {
        public static int TestWaiting => tiles.FindAll(t => !t.Shown).Count; // testing only
        public static bool Held; // the big preview is open: nothing new starts behind it
        private const float Pause = 1.2f; // the least time a tile rests between turns

        private static readonly List<ShopShow> tiles = new List<ShopShow>();
        private static int playing;
        private static float lastStart;

        // How many may move at once: more while the game runs smoothly, fewer as soon as it doesn't.
        private static float room = 7f, average = 1f / 60f;
        private static int measured;

        private static void Measure()
        {
            if (measured == Time.frameCount) return;
            measured = Time.frameCount;
            float aim = 1f / (Application.targetFrameRate > 0 ? Application.targetFrameRate : 60f), dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            average = Mathf.Lerp(average, dt, 0.12f);
            room = Mathf.Clamp(room + (average < aim * 1.2f ? 5f : average > aim * 1.45f ? -14f : 0f) * dt, 3f, 12f);
        }

        protected bool Shown; // there is something to see while it rests
        private bool on;
        private float began, rested, shownAt;

        protected abstract bool Ready { get; }
        protected abstract void Begin();
        protected abstract bool Play(float time); // false once it has finished
        protected abstract void Rest();

        // A table built full size and shrunk, on its own canvas so the shop isn't redrawn with it.
        protected static RectTransform Stage(RectTransform box, Vector2 area, float width)
        {
            var stage = UIBuild.Rect("Show", box, new Vector2(width, width * area.y / area.x), Vector2.zero);
            stage.localScale = Vector3.one * (area.x / width);
            UIBuild.OwnCanvas(stage.gameObject);
            return stage;
        }

        private void OnEnable()
        {
            tiles.Add(this);
            shownAt = Time.unscaledTime;
            rested = shownAt - 0.5f;
        }

        protected virtual void OnDisable()
        {
            tiles.Remove(this);
            if (on) playing--;
            on = false;
        }

        protected bool Playing => on;

        private void Update()
        {
            Measure();
            if (!Ready) return;
            float now = Time.unscaledTime;
            if (on)
            {
                if (Play(now - began)) return;
                Rest();
                on = false;
                Shown = true;
                rested = now;
                playing--;
                return;
            }
            bool still = GameSettings.AnimationScale <= 0f; // animations are off: just the picture
            if (Held || Shown && (still || now - rested < Pause) || now - shownAt < 0.05f || now - lastStart < (Shown ? 0.1f : 0.03f)) return;
            bool high = GameSettings.FrameRateIndex > 0;
            int most = Mathf.FloorToInt(room);
            if (playing >= (Shown ? Mathf.Min(most, high ? 5 : 3) : most) || !MyTurn()) return; // more at once while they first appear
            lastStart = began = now;
            on = true;
            playing++;
            Begin();
        }

        // New ones first, then whoever has rested longest.
        private bool MyTurn()
        {
            foreach (var other in tiles)
                if (other != this && !other.on && other.Ready && (Shown && !other.Shown || Shown == other.Shown && other.rested < rested)) return false;
            return true;
        }
    }

    // A win: the celebration plays, then stops at its best moment.
    public class WinShow : ShopShow
    {
        private CelebrationStyle style;
        private TableFx fx;
        private CanvasGroup fade;
        private bool painted, asked;

        public static void Create(RectTransform box, CelebrationStyle style, Vector2 area)
        {
            UIBuild.Image("Glow", box, FxSprites.Dot, new Color(1f, 0.85f, 0.4f, 0.16f), area * 0.9f, Vector2.zero).raycastTarget = false; // until it's drawn
            var stage = Stage(box, area, 1080f);
            var show = stage.gameObject.AddComponent<WinShow>();
            show.style = style;
            show.fade = stage.gameObject.AddComponent<CanvasGroup>();
            show.fade.alpha = 0f;
            show.fade.blocksRaycasts = false;
            show.fx = TableFx.AttachTo(stage, null);
        }

        protected override bool Ready
        {
            get
            {
                if (asked) return painted;
                asked = true;
                AvatarArt.PaintAll(() => TableFx.WinPictures(style), () => painted = true, true);
                return painted;
            }
        }

        // Scrolled away: its best moment is kept for when it comes back, unless it was part way through.
        protected override void OnDisable()
        {
            bool cutShort = Playing;
            base.OnDisable();
            if (!cutShort) return;
            Shown = false;
            fade.alpha = 0f;
        }

        // The first time it hurries, so there's something to see on every tile straight away.
        private float speed;

        protected override void Begin()
        {
            fade.alpha = 0f;
            speed = Shown ? 1f : 2.5f;
            fx.PlaySmall(style, speed);
        }

        protected override bool Play(float time)
        {
            if (GameSettings.AnimationScale > 0f) fade.alpha = Mathf.Clamp01(time / 0.15f);
            return time * speed < TableFx.BestMoment(style);
        }

        protected override void Rest()
        {
            fx.Freeze();
            fade.alpha = 1f;
        }
    }

    // A burn: its picture, which now and then gives way to the real burn.
    public class BurnShow : ShopShow
    {
        private static readonly Card[] Cards = { new Card(9001, Rank.Seven, Suit.Spades), new Card(9002, Rank.Queen, Suit.Hearts), new Card(9003, Rank.Ten, Suit.Hearts) };

        private FxStyle style;
        private TableFx fx;
        private CanvasGroup picture;
        private bool painted, asked, over;
        private float overAt;

        public static void Create(RectTransform box, RectTransform picture, FxStyle style, Vector2 area, CardTheme cards)
        {
            var stage = Stage(box, area, 960f);
            var show = stage.gameObject.AddComponent<BurnShow>();
            show.style = style;
            show.picture = picture.gameObject.AddComponent<CanvasGroup>();
            show.picture.blocksRaycasts = false;
            show.fx = TableFx.AttachTo(stage, cards);
            show.Shown = true;
        }

        protected override bool Ready
        {
            get
            {
                if (asked) return painted;
                asked = true;
                AvatarArt.PaintAll(() => BurnArt.Warm(style), () => painted = true, false);
                return painted;
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            picture.alpha = 1f;
            fx.ClearSmall();
        }

        protected override void Begin()
        {
            over = false;
            fx.PlaySmallBurn(Cards, style, () => over = true);
        }

        protected override bool Play(float time)
        {
            if (!over)
            {
                overAt = time;
                picture.alpha = 1f - Mathf.Clamp01(time / 0.2f);
                over = time > 7f;
                return true;
            }
            picture.alpha = Mathf.Clamp01((time - overAt) / 0.3f);
            return picture.alpha < 1f;
        }

        protected override void Rest() => fx.ClearSmall();
    }

    // A deck: its cards close up and fan out again.
    public class DeckShow : ShopShow
    {
        private const float Length = 1.1f;
        private RectTransform[] cards;

        public static void Create(RectTransform fan, RectTransform[] cards)
        {
            UIBuild.OwnCanvas(fan.gameObject);
            var show = fan.gameObject.AddComponent<DeckShow>();
            show.cards = cards;
            show.Shown = true;
            show.Spread(1f);
        }

        // Opens a touch too far, then settles.
        private static float Open(float t) => 1f + 2.4f * Mathf.Pow(t - 1f, 3f) + 1.4f * Mathf.Pow(t - 1f, 2f);

        private void Spread(float open)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                float side = i - (cards.Length - 1) * 0.5f;
                cards[i].anchoredPosition = new Vector2(side * 62f * open, -Mathf.Abs(side) * 7f * open);
                cards[i].localRotation = Quaternion.Euler(0f, 0f, -side * 9f * open);
            }
        }

        protected override bool Ready => cards != null;
        protected override void Begin() { }

        protected override bool Play(float time)
        {
            float t = Mathf.Clamp01(time / Length);
            Spread(t < 0.35f ? 1f - Mathf.SmoothStep(0f, 1f, t / 0.35f) : Open((t - 0.35f) / 0.65f));
            return t < 1f;
        }

        protected override void Rest() => Spread(1f);

        protected override void OnDisable()
        {
            base.OnDisable();
            if (cards != null) Spread(1f);
        }
    }

    // An animated table or a whole world: it stirs for a few seconds, then holds still.
    public class TableShow : ShopShow
    {
        private Action<bool> move;

        public static void Create(GameObject on, Action<bool> move)
        {
            var show = on.AddComponent<TableShow>();
            show.move = move;
            show.Shown = true;
            move(false);
        }

        protected override bool Ready => true;
        protected override void Begin() => move(true);
        protected override bool Play(float time) => time < 4f;
        protected override void Rest() => move(false);

        protected override void OnDisable()
        {
            base.OnDisable();
            move?.Invoke(false);
        }
    }
}
