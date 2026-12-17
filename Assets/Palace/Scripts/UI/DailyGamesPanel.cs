using System;
using System.Collections;
using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The Daily games screen: Higher or Lower (played right here), the Quick Duel (opens the table) and Burn Rush (its own screen, BurnRushPanel).
    public sealed class DailyGamesPanel : MonoBehaviour
    {
        private const float CardW = 150f, CardH = 210f, ColumnW = 592f, ColumnGap = 608f;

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
            box = UIKit.Panel(layer, new Vector2(1860f, 840f), Vector2.zero).transform;
            UIKit.Label(box, "Daily games", 50f, new Vector2(900f, 70f), new Vector2(0f, 366f), TextAlignmentOptions.Center, UIKit.Gold, true);
            resets = UIKit.Label(box, "", 24f, new Vector2(900f, 36f), new Vector2(0f, 316f), TextAlignmentOptions.Center, UIKit.Muted);
            BuildCalls();
            BuildDuel();
            BuildRush();
            UIKit.Button(box, "Close", new Vector2(260f, 72f), new Vector2(0f, -368f), () => Destroy(gameObject), false, 30f);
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
                if (day != Progress.Today && !busy) { Open(transform.parent, cardTheme); Destroy(gameObject); }
            }
        }

        // Higher or Lower

        private void BuildCalls()
        {
            callBox = UIKit.Panel(box, new Vector2(ColumnW, 610f), new Vector2(-ColumnGap, -14f), new Color(0f, 0f, 0f, 0.35f)).transform;
            UIKit.Label(callBox, "Higher or Lower", 38f, new Vector2(560f, 50f), new Vector2(0f, 264f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Label(callBox, "Will the next card be higher or lower than 7?", 23f, new Vector2(560f, 34f), new Vector2(0f, 222f), TextAlignmentOptions.Center, UIKit.Text);
            steps = UIBuild.Rect("Steps", callBox, new Vector2(560f, 60f), new Vector2(0f, 168f));
            cards = UIBuild.Rect("Cards", callBox, new Vector2(560f, CardH), new Vector2(0f, 14f));
            callMessage = UIKit.Label(callBox, "", 26f, new Vector2(560f, 70f), new Vector2(0f, -146f), TextAlignmentOptions.Center, UIKit.Text, true);
            callMessage.textWrappingMode = TextWrappingModes.Normal;
            higher = UIKit.Button(callBox, "HIGHER", new Vector2(250f, 84f), new Vector2(-140f, -240f), () => Call(true), true, 32f);
            lower = UIKit.Button(callBox, "LOWER", new Vector2(250f, 84f), new Vector2(140f, -240f), () => Call(false), true, 32f);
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
            Face(new Card(-1, Rank.Seven, Suit.Hearts), new Vector2(-110f, 0f));
            if (next.HasValue) { StartCoroutine(UIMotion.PopIn(new[] { Face(next.Value, new Vector2(110f, 0f)) })); return; }
            Back(cards, new Vector2(110f, 0f), CardW, CardH);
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

        private Transform Face(Card card, Vector2 at, Transform parent = null)
        {
            var holder = UIBuild.Rect("Card", parent != null ? parent : cards, new Vector2(CardW, CardH), at);
            CardView face = CardFactory.Spawn(null, cardTheme, holder);
            face.SetInteractable(false);
            face.ShowCard(card, true);
            var rt = (RectTransform)face.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one * (CardH / CardView.Height);
            foreach (var g in face.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            return holder;
        }

        private static Image Back(Transform parent, Vector2 at, float w, float h)
        {
            Sprite back = Cosmetics.Back != null ? Cosmetics.Back.Back : null;
            if (back == null && CosmeticLibrary.Instance != null && CosmeticLibrary.Instance.backs.Count > 0) back = CosmeticLibrary.Instance.backs[0].Back;
            var img = UIBuild.Image("Back", parent, back, back != null ? Color.white : new Color(0.5f, 0.15f, 0.12f), new Vector2(w, h), at);
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        // Quick Duel

        private void BuildDuel()
        {
            Transform p = UIKit.Panel(box, new Vector2(ColumnW, 610f), new Vector2(0f, -14f), new Color(0f, 0f, 0f, 0.35f)).transform;
            UIKit.Label(p, "Quick Duel", 38f, new Vector2(560f, 50f), new Vector2(0f, 264f), TextAlignmentOptions.Center, UIKit.Gold, true);
            var info = UIKit.Label(p, Loc.F("You against one computer: 3 face-down cards and {0} in your hand. No deck. First to run out of cards wins!", DailyGames.DuelHand), 23f, new Vector2(560f, 68f), new Vector2(0f, 206f), TextAlignmentOptions.Center, UIKit.Text);
            info.textWrappingMode = TextWrappingModes.Normal;
            for (int i = 0; i < 3; i++)
            {
                var b = Back(p, new Vector2((i - 1) * 118f, 60f + (i == 1 ? 8f : 0f)), 106f, 148f);
                b.rectTransform.localEulerAngles = new Vector3(0f, 0f, (1 - i) * 7f);
            }
            bool forCoins = DailyGames.CanDuel;
            UIKit.Label(p, Loc.F("Win: {0} coins", DailyGames.DuelWin) + "      " + Loc.F("Lose: {0} coins", DailyGames.DuelLose), 28f, new Vector2(560f, 42f), new Vector2(0f, -66f), TextAlignmentOptions.Center, UIKit.Gold, true);
            int streak = DailyGames.DuelStreak;
            string line = streak > 0 ? Loc.F("Win streak: {0}. Win the next one for +{1} extra coins.", streak, DailyGames.StreakBonus(streak + 1))
                : Loc.F("Win on more than one day in a row for up to +{0} extra coins.", DailyGames.DuelStreakMax);
            if (!forCoins) line += "\n" + Loc.T("Today's prize is used. You can still play for fun.");
            UIKit.Label(p, line, 21f, new Vector2(560f, 72f), new Vector2(0f, -136f), TextAlignmentOptions.Center, UIKit.Muted).textWrappingMode = TextWrappingModes.Normal;
            UIKit.Button(p, forCoins ? "PLAY" : "Play for fun", new Vector2(340f, 84f), new Vector2(0f, -240f), () =>
            {
                DailyGames.StartDuel();
                GameLaunch.LoadGame();
            }, forCoins, 32f);
        }

        // Burn Rush

        private void BuildRush()
        {
            Transform p = UIKit.Panel(box, new Vector2(ColumnW, 610f), new Vector2(ColumnGap, -14f), new Color(0f, 0f, 0f, 0.35f)).transform;
            UIKit.Label(p, "Burn Rush", 38f, new Vector2(560f, 50f), new Vector2(0f, 264f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Label(p, Loc.F("{0} seconds on your own. Build the pile up, then burn it for points. Quick burns in a row score up to x{1}!", (int)BurnRush.Seconds, BurnRush.MaxCombo), 23f,
                new Vector2(560f, 68f), new Vector2(0f, 206f), TextAlignmentOptions.Center, UIKit.Text).textWrappingMode = TextWrappingModes.Normal;

            // Four 10s on fire.
            var glow = UIBuild.Image("Glow", p, FxSprites.Dot, new Color(1f, 0.42f, 0.08f, 0.6f), new Vector2(520f, 250f), new Vector2(0f, 46f));
            glow.raycastTarget = false;
            glow.gameObject.AddComponent<Pulse>();
            for (int i = 0; i < 4; i++)
            {
                Transform t = Face(new Card(-1, Rank.Ten, (Suit)i), new Vector2((i - 1.5f) * 78f, 60f - Mathf.Abs(i - 1.5f) * 8f), p);
                t.localScale = Vector3.one * 0.7f;
                t.localEulerAngles = new Vector3(0f, 0f, (1.5f - i) * 8f);
            }
            var flame = UIBuild.Image("Flame", p, EmojiArt.Get(8), Color.white, new Vector2(92f, 92f), new Vector2(0f, -8f));
            flame.raycastTarget = false;

            // The three prizes; today's is ticked once it's been won.
            int today = DailyGames.RushScoreToday;
            int won = today < 0 ? 0 : DailyGames.RushPrize(today);
            for (int i = 0; i < DailyGames.RushPrizes.Length; i++)
            {
                bool got = won == DailyGames.RushPrizes[i];
                var pill = UIKit.Panel(p, new Vector2(180f, 66f), new Vector2((i - 1) * 190f, -78f), got ? new Color(0.16f, 0.42f, 0.22f, 0.95f) : new Color(0f, 0f, 0f, 0.4f));
                UIKit.Label(pill.transform, Loc.F("{0} coins", DailyGames.RushPrizes[i]), 23f, new Vector2(172f, 32f), new Vector2(0f, 12f), TextAlignmentOptions.Center, got ? Color.white : UIKit.Gold, true);
                UIKit.Label(pill.transform, i == 0 ? Loc.T("for playing") : Loc.F("{0} points", DailyGames.RushScores[i].ToString("N0")), 18f, new Vector2(172f, 26f), new Vector2(0f, -16f),
                    TextAlignmentOptions.Center, got ? Color.white : UIKit.Muted);
            }
            string line = today >= 0 ? Loc.F("Today: {0}", today.ToString("N0")) + "      " + Loc.F("Best: {0}", DailyGames.RushBest.ToString("N0")) + "\n" + Loc.T("Today's prize is used. You can still play for fun.")
                : DailyGames.RushBest > 0 ? Loc.F("Best: {0}", DailyGames.RushBest.ToString("N0")) + "\n" + Loc.T("Everyone gets the same cards today.") : Loc.T("Everyone gets the same cards today.");
            UIKit.Label(p, line, 21f, new Vector2(560f, 64f), new Vector2(0f, -152f), TextAlignmentOptions.Center, UIKit.Muted).textWrappingMode = TextWrappingModes.Normal;
            UIKit.Button(p, today < 0 ? "PLAY" : "Play for fun", new Vector2(340f, 84f), new Vector2(0f, -240f), () =>
            {
                BurnRushPanel.Open(transform.parent, cardTheme);
                Destroy(gameObject);
            }, today < 0, 32f);
        }

        // Testing only: make a call as if HIGHER was tapped.
        public void TestCall() => Call(true);
    }
}
