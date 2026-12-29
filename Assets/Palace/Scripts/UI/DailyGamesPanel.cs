using System;
using System.Collections;
using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The Daily games screen. Higher or Lower is played right here; the others open their own.
    public sealed class DailyGamesPanel : MonoBehaviour
    {
        private const float CardW = 128f, CardH = 179f, TextX = 146f, TextW = 590f; // each tile: the picture on the left, the words on the right

        private static float Shift => DailyGames.Puzzles ? 0f : 154f; // one row of tiles instead of two: a shorter screen, so everything moves in by this

        private CardTheme cardTheme;
        private Transform box, callBox;
        private RectTransform cards, steps;
        private TextMeshProUGUI resets, callMessage;
        private Button higher, lower;
        private bool busy;

        public static DailyGamesPanel Open(Transform parent, CardTheme cards)
        {
            var canvas = parent.GetComponentInParent<Canvas>();
            var layer = UIKit.Layer(canvas != null ? canvas.rootCanvas.transform : parent, "DailyGames", UIKit.Scrim);
            layer.SetAsLastSibling();
            var panel = layer.gameObject.AddComponent<DailyGamesPanel>();
            panel.cardTheme = cards;
            panel.Build(layer);
            return panel;
        }

        private void Build(RectTransform layer)
        {
            box = DailyGames.Puzzles ? UIKit.FullPanel(layer, new Vector2(1860f, 1010f)) : UIKit.PopupPanel(layer, new Vector2(1900f, 730f));
            UIKit.Label(box, "Daily games", 50f, new Vector2(900f, 70f), new Vector2(0f, 456f - Shift), TextAlignmentOptions.Center, UIKit.Gold, true);
            resets = UIKit.Label(box, "", 24f, new Vector2(900f, 36f), new Vector2(0f, 410f - Shift), TextAlignmentOptions.Center, UIKit.Muted);
            BuildWaves();
            BuildCalls();
            BuildDuel();
            if (DailyGames.Puzzles) { BuildField(); BuildSudoku(); }
            UIKit.Button(box, "Close", new Vector2(260f, 72f), new Vector2(0f, -456f + Shift), () => Destroy(gameObject), false, 30f);
            StartCoroutine(Clock());
            StartCoroutine(UIMotion.Appear(box));
        }

        private IEnumerator Clock()
        {
            int day = Progress.Today;
            while (true)
            {
                TimeSpan left = Progress.UntilTomorrow;
                resets.text = Loc.F("New games in {0}h {1}m", (int)left.TotalHours, left.Minutes);
                yield return new WaitForSecondsRealtime(5f);
                RefreshWaves();
                if (day != Progress.Today && !busy) { Open(transform.parent, cardTheme); Destroy(gameObject); }
            }
        }

        // One game's tile in the 2 x 2 grid, with its name and how to play.
        private Transform Tile(int place, string title, string about)
        {
            Transform p = UIKit.Panel(box, new Vector2(912f, 296f), new Vector2(place % 2 == 0 ? -464f : 464f, (place < 2 ? 48f : -260f) - Shift), new Color(0f, 0f, 0f, 0.35f)).transform;
            UIKit.Label(p, title, 36f, new Vector2(TextW, 46f), new Vector2(TextX, 122f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Label(p, about, 22f, new Vector2(TextW, 60f), new Vector2(TextX, 67f), TextAlignmentOptions.Center, UIKit.Text).textWrappingMode = TextWrappingModes.Normal;
            return p;
        }

        // A game's own badge, with a soft light behind it.
        private static void Badge(Transform p, Sprite art, Color light, Vector2 at, float size)
        {
            UIBuild.Image("Light", p, FxSprites.Dot, light, Vector2.one * size * 1.45f, at);
            UIBuild.Image("Badge", p, art, Color.white, Vector2.one * size, at).gameObject.AddComponent<Pulse>().Amount = 0.02f;
        }

        // A tile's prize, a small line under it, and its PLAY button (a quieter one once today's prize is gone).
        private void Prize(Transform p, string prizeText, string note, bool forCoins, Action play)
        {
            UIKit.Label(p, prizeText, 27f, new Vector2(TextW, 40f), new Vector2(TextX, 18f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Label(p, note, 21f, new Vector2(TextW, 54f), new Vector2(TextX, -28f), TextAlignmentOptions.Center, UIKit.Muted).textWrappingMode = TextWrappingModes.Normal;
            UIKit.Button(p, forCoins ? "PLAY" : "Play for fun", new Vector2(320f, 76f), new Vector2(TextX, -97f), play, forCoins, 30f);
        }

        // Five Waves: a strip across the top

        private Transform waves;
        private string wavesShown;

        private void BuildWaves()
        {
            waves = UIKit.Panel(box, new Vector2(1840f, 176f), new Vector2(0f, 292f - Shift), new Color(0.30f, 0.10f, 0.02f, 0.6f)).transform;
            RefreshWaves();
        }

        private void RefreshWaves()
        {
            WaveRun.State now = WaveRun.Now;
            string left = WaveRun.TimeText(WaveRun.Left), note = now == WaveRun.State.Ready ? Loc.T("Come last once and you can try that wave again. Come last twice and the run is over.")
                : now == WaveRun.State.Won ? Loc.F("All five beaten! The next run opens in {0}", left) : now == WaveRun.State.Lost ? Loc.F("Out at wave {0}. The next run opens in {1}", WaveRun.Wave, left)
                : Loc.T(WaveRun.ChanceUsed ? "Your extra try is used." : "You still have your extra try.") + " " + Loc.F("{0} left to finish.", left);
            if (note == wavesShown) return;
            wavesShown = note;
            foreach (Transform c in waves) Destroy(c.gameObject);
            for (int i = 0; i < 5; i++)
                Back(waves, new Vector2(-790f + (i - 2) * 38f, -Mathf.Abs(i - 2) * 5f), 84f, 118f).rectTransform.localEulerAngles = new Vector3(0f, 0f, (2 - i) * 8f);
            UIKit.Label(waves, "Five Waves", 42f, new Vector2(330f, 54f), new Vector2(-468f, 48f), TextAlignmentOptions.Left, UIKit.Gold, true);
            int done = now == WaveRun.State.Won ? 5 : now == WaveRun.State.Ready ? 0 : WaveRun.Wave - 1;
            WaveIntro.Pips(waves, new Vector2(-136f, 48f), 46f, done, now == WaveRun.State.Playing ? WaveRun.Wave : 0, false);
            UIKit.Label(waves, "Five games, and the rules change every time. In the last one you face the boss, one against one.", 23f, new Vector2(1130f, 34f), new Vector2(-68f, -4f), TextAlignmentOptions.Left, UIKit.Text);
            UIKit.Label(waves, note, 23f, new Vector2(1130f, 34f), new Vector2(-68f, -44f), TextAlignmentOptions.Left, UIKit.Muted);
            UIKit.Label(waves, Loc.F("Beat all five: {0} coins", WaveRun.Prize), 27f, new Vector2(360f, 40f), new Vector2(716f, 50f), TextAlignmentOptions.Center, UIKit.Gold, true);
            bool can = WaveRun.CanPlay;
            var play = UIKit.Button(waves, now == WaveRun.State.Playing ? Loc.F("Play wave {0}", WaveRun.Wave) : can ? "PLAY" : now == WaveRun.State.Won ? "Done!" : "Come back later", new Vector2(320f, 80f), new Vector2(716f, -22f), () =>
            {
                WaveRun.Launch();
                GameLaunch.LoadGame();
            }, can, 30f);
            play.interactable = can;
        }

        // Higher or Lower

        private void BuildCalls()
        {
            callBox = Tile(0, "Higher or Lower", "Will the next card be higher or lower than 7?");
            steps = UIBuild.Rect("Steps", callBox, new Vector2(TextW, 56f), new Vector2(TextX, 24f));
            cards = UIBuild.Rect("Cards", callBox, new Vector2(270f, CardH), new Vector2(-300f, 0f));
            callMessage = UIKit.Label(callBox, "", 24f, new Vector2(TextW, 36f), new Vector2(TextX, -30f), TextAlignmentOptions.Center, UIKit.Text, true);
            higher = UIKit.Button(callBox, "HIGHER", new Vector2(250f, 76f), new Vector2(TextX - 134f, -97f), () => Call(true), true, 30f);
            lower = UIKit.Button(callBox, "LOWER", new Vector2(250f, 76f), new Vector2(TextX + 134f, -97f), () => Call(false), true, 30f);
            RefreshCalls();
            ShowCards(null);
        }

        private void RefreshCalls()
        {
            foreach (Transform c in steps) Destroy(c.gameObject);
            int right = DailyGames.RightToday;
            for (int i = 0; i < DailyGames.CallPrizes.Length; i++)
            {
                bool done = i < right;
                var pill = UIKit.Panel(steps, new Vector2(180f, 56f), new Vector2((i - 1) * 190f, 0f), done ? new Color(0.16f, 0.42f, 0.22f, 0.95f) : new Color(0f, 0f, 0f, 0.4f));
                UIKit.Label(pill.transform, (i + 1) + ":  " + Loc.F("{0} coins", DailyGames.CallPrizes[i]), 22f, new Vector2(172f, 40f), Vector2.zero, TextAlignmentOptions.Center, done ? Color.white : UIKit.Gold, true);
            }
            bool can = DailyGames.CanCall;
            higher.interactable = lower.interactable = can && !busy;
            if (!can) callMessage.text = DoneText(right);
            else if (right == 0) callMessage.text = Loc.T("It's 50/50. Get 3 in a row for the top prize!");
        }

        private static string DoneText(int right) => right == 0 ? Loc.T("No luck today. Try again tomorrow!")
            : Loc.F("{0} in a row today: {1} coins!", right, DailyGames.CallPrizes[right - 1]);

        private void ShowCards(Card? next)
        {
            foreach (Transform c in cards) Destroy(c.gameObject);
            Face(new Card(-1, Rank.Seven, Suit.Hearts), new Vector2(-68f, 0f));
            if (next.HasValue) { StartCoroutine(UIMotion.PopIn(new[] { Face(next.Value, new Vector2(68f, 0f)) })); return; }
            Back(cards, new Vector2(68f, 0f), CardW, CardH);
        }

        private void Call(bool up)
        {
            if (busy || !DailyGames.CanCall) return;
            StartCoroutine(CallRoutine(up));
        }

        private IEnumerator CallRoutine(bool up)
        {
            busy = true;
            var (card, right, coins) = DailyGames.Call(up);
            higher.interactable = lower.interactable = false;
            AudioManager.Play(Sfx.CardDraw, 0.9f);
            ShowCards(card);
            yield return new WaitForSecondsRealtime(0.35f);
            AudioManager.Play(right ? Sfx.Win : Sfx.Burn, right ? 0.6f : 0.3f);
            if (right) Haptics.Buzz();
            callMessage.text = right ? Loc.T("Correct!") + "  " + Loc.F("+{0} coins", coins) : DoneText(DailyGames.RightToday);
            bool again = DailyGames.CanCall;
            yield return new WaitForSecondsRealtime(again ? 1.3f : 0.2f);
            busy = false;
            RefreshCalls();
            if (!again) yield break;
            callMessage.text = Loc.F("{0} in a row! Call the next one.", DailyGames.RightToday);
            ShowCards(null);
        }

        private Transform Face(Card card, Vector2 at)
        {
            var holder = UIBuild.Rect("Card", cards, new Vector2(CardW, CardH), at);
            RealCard(holder, cardTheme, card, CardH);
            return holder;
        }

        // A real playing card in the equipped deck.
        internal static void RealCard(Transform holder, CardTheme theme, Card card, float height)
        {
            CardView face = CardFactory.Spawn(null, theme, holder);
            face.SetInteractable(false);
            face.ShowCard(card, true);
            var rt = (RectTransform)face.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one * (height / CardView.Height);
            foreach (var g in face.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        internal static Image Back(Transform parent, Vector2 at, float w, float h)
        {
            Sprite back = Cosmetics.Back != null ? Cosmetics.Back.Back : null;
            if (back == null && CosmeticLibrary.Instance != null && CosmeticLibrary.Instance.backs.Count > 0) back = CosmeticLibrary.Instance.backs[0].Back;
            var img = UIBuild.Image("Back", parent, back, back != null ? Color.white : new Color(0.5f, 0.15f, 0.12f), new Vector2(w, h), at);
            img.preserveAspect = true;
            img.raycastTarget = false;
            if (Cosmetics.Back != null) CosmeticAnimator.Apply(img, Cosmetics.Back); // moving backs move here too
            return img;
        }

        // Quick Duel

        private void BuildDuel()
        {
            Transform p = Tile(1, "Quick Duel", Loc.F("You against one computer: 3 face-down cards and {0} in your hand. First to run out of cards wins!", DailyGames.DuelHand));
            Badge(p, DailyArt.QuickDuel, new Color(1f, 0.55f, 0.2f, 0.45f), new Vector2(-300f, 0f), 236f);
            bool forCoins = DailyGames.CanDuel;
            int streak = DailyGames.DuelStreak;
            string line = streak > 0 ? Loc.F("Win streak: {0}. Win the next one for +{1} extra coins.", streak, DailyGames.StreakBonus(streak + 1))
                : Loc.F("Win on more than one day in a row for up to +{0} extra coins.", DailyGames.DuelStreakMax);
            if (!forCoins) line += "\n" + Loc.T("Today's prize is used. You can still play for fun.");
            Prize(p, Loc.F("Win: {0} coins", DailyGames.DuelWin) + "      " + Loc.F("Lose: {0} coins", DailyGames.DuelLose), line, forCoins, () =>
            {
                DailyGames.StartDuel();
                GameLaunch.LoadGame();
            });
        }

        // Don't Get Burnt

        private void BuildField()
        {
            Transform p = Tile(2, "Don't Get Burnt", "Find the four hidden 10s by thinking, not guessing.");
            var glow = UIBuild.Image("Glow", p, FxSprites.Dot, new Color(1f, 0.42f, 0.08f, 0.55f), new Vector2(330f, 250f), new Vector2(-300f, 0f));
            glow.raycastTarget = false;
            for (int i = 0; i < 3; i++) // two backs with a burn card between them
            {
                var at = new Vector2(-300f + (i - 1) * 84f, i == 1 ? 8f : 0f);
                if (i != 1) { Back(p, at, 106f, 148f).rectTransform.localEulerAngles = new Vector3(0f, 0f, (1 - i) * 7f); continue; }
                RealCard(UIBuild.Rect("Burn card", p, new Vector2(106f, 148f), at), cardTheme, new Card(-1, Rank.Ten, Suit.Hearts), 148f);
                UIBuild.Image("Flame", p, EmojiArt.Get(8), Color.white, new Vector2(80f, 80f), at).raycastTarget = false;
            }
            bool forCoins = DailyGames.CanFieldPay;
            Prize(p, Loc.F("Clear the table: {0} coins", DailyGames.FieldPrize), forCoins ? "Once a day. If you get burnt, just try again." : "Today's prize is won. You can still play for fun.", forCoins, () =>
            {
                BurnFieldPanel.Open(transform.parent, cardTheme);
                Destroy(gameObject);
            });
        }

        // Card Sudoku

        private void BuildSudoku()
        {
            Transform p = Tile(3, "Card Sudoku", "Fill the table so every row, column and box has the numbers 1 to 6.");
            for (int i = 0; i < 6; i++) // one box of six, with two cards still to find
            {
                var at = new Vector2(-300f + (i % 3 - 1) * 82f, i < 3 ? 56f : -56f);
                if (i == 1 || i == 5) Back(p, at, 76f, 105f);
                else NumberCard(UIBuild.Rect("Card", p, new Vector2(76f, 105f), at), cardTheme, i + 1, CardSudokuPanel.SuitOf(i + 1), new Vector2(76f, 105f), Color.white);
            }
            bool forCoins = DailyGames.CanSudokuPay;
            Prize(p, Loc.F("Finish the puzzle: {0} coins", DailyGames.SudokuPrize), forCoins ? "A new puzzle every day. It's kept if you leave part way." : "Today's prize is won. You can still play for fun.", forCoins, () =>
            {
                CardSudokuPanel.Open(transform.parent, cardTheme);
                Destroy(gameObject);
            });
        }

        // A card from the player's own deck with one big number on it (the minigames' cards).
        internal static void NumberCard(Transform holder, CardTheme theme, int number, Suit suit, Vector2 size, Color paper, float up = 0f)
        {
            float k = size.y / 170f;
            Color ink = theme.InkFor(suit);
            bool wash = theme.DarkDeck && paper != Color.white; // tinting a dark card doesn't show, so lay the colour over it
            UIBuild.Image("Card", holder, theme.Face, wash ? Color.white : paper, size, Vector2.zero).raycastTarget = false;
            if (wash)
            {
                UIBuild.Image("Tint", holder, null, new Color(paper.r, paper.g, paper.b, paper.a * 0.45f), size - new Vector2(12f, 12f) * k, Vector2.zero).raycastTarget = false;
                ink = Color.Lerp(ink, Color.white, 0.55f);
            }
            foreach (int side in new[] { -1, 1 })
            {
                var pip = UIBuild.Image("Suit", holder, theme.GetSuitSprite(suit), ink, new Vector2(24f, 24f) * k, new Vector2(side * 40f, side * -62f) * k);
                pip.preserveAspect = true;
                pip.raycastTarget = false;
                if (side > 0) pip.rectTransform.localEulerAngles = new Vector3(0f, 0f, 180f);
            }
            var label = UIKit.Label(holder, number.ToString(), 84f * k, new Vector2(size.x, 100f * k), new Vector2(0f, up * k), TextAlignmentOptions.Center, ink, true);
            if (theme.rankFont != null) label.font = theme.rankFont;
            label.raycastTarget = false;
        }

        // Testing only: make a call as if HIGHER was tapped.
        public void TestCall() => Call(true);
    }
}
