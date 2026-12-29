using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Everything that changes daily in one list: rewards, daily games, mystery cards, the event and a tip.
    public sealed class TodayPanel : MonoBehaviour
    {
        private const float RowWide = 1060f, RowHigh = 112f, RowStep = 124f;

        private CardTheme cards;
        private Action openRewards;
        private Transform box;
        private RectTransform rows;
        private string shown;

        private static int MysteryWaiting => MysteryCards.ReadyCount + MysteryCards.Picks;
        private static bool RewardWaiting => DailyRewards.CanClaim || MonthlyRewards.CanClaim;

        // How many things there are to do, for the main menu's button.
        public static int Ready => (RewardWaiting ? 1 : 0) + DailyGames.Waiting + MysteryWaiting;

        public static TodayPanel Open(Transform parent, CardTheme cards, Action openRewards)
        {
            var canvas = parent.GetComponentInParent<Canvas>();
            var layer = UIKit.Layer(canvas != null ? canvas.rootCanvas.transform : parent, "Today", UIKit.Scrim);
            UIKit.Bleed(layer);
            layer.SetAsLastSibling();
            var panel = layer.gameObject.AddComponent<TodayPanel>();
            panel.cards = cards;
            panel.openRewards = openRewards;
            panel.Build(layer);
            return panel;
        }

        private void Build(RectTransform layer)
        {
            float extra = SeasonalEvents.Active != null ? RowStep : 0f, high = 700f + extra, top = high * 0.5f;
            box = UIKit.PopupPanel(layer, new Vector2(1180f, high));
            UIKit.Label(box, "Today", 52f, new Vector2(900f, 70f), new Vector2(0f, top - 62f), TextAlignmentOptions.Center, UIKit.Gold, true);
            rows = UIBuild.Rect("Rows", box, Vector2.zero, new Vector2(0f, top - 168f));

            // A tip for today: tap it for another.
            var card = ShopLook.Box("Tip", box, ShopLook.StripColour, new Vector2(RowWide, 84f), new Vector2(0f, -top + 176f), 22f);
            card.raycastTarget = true;
            card.gameObject.AddComponent<ButtonBounce>();
            UIKit.Label(card.transform, "Tip", 26f, new Vector2(100f, 50f), new Vector2(-466f, 0f), TextAlignmentOptions.Center, UIKit.Gold, true);
            var tip = UIKit.Label(card.transform, DailyTip.Text, 25f, new Vector2(900f, 76f), new Vector2(52f, 0f), TextAlignmentOptions.Left, UIKit.Text);
            tip.textWrappingMode = TextWrappingModes.Normal;
            card.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                AudioManager.Play(Sfx.Button, 0.7f);
                DailyTip.Next();
                tip.text = DailyTip.Text;
            });

            UIKit.Button(box, "Close", new Vector2(280f, 76f), new Vector2(0f, -top + 78f), () => Destroy(gameObject), false, 30f);
            Fill();
            StartCoroutine(KeepUp());
            StartCoroutine(UIMotion.Appear(box));
        }

        // The screens opened from here sit on top, so the list catches up behind them.
        private IEnumerator KeepUp()
        {
            var wait = new WaitForSecondsRealtime(0.5f);
            while (true)
            {
                yield return wait;
                if (State() != shown) Fill();
            }
        }

        private static string State() => RewardWaiting + "|" + DailyGames.Waiting + "|" + MysteryCards.ReadyCount + "|" + MysteryCards.Picks;

        private void Fill()
        {
            shown = State();
            for (int i = rows.childCount - 1; i >= 0; i--) Destroy(rows.GetChild(i).gameObject);

            float y = 0f;
            Row(ref y, BurnArt.BigCoin, Color.white, "Daily rewards", RewardWaiting ? Loc.T("Today's reward is ready") : Loc.T("Collected. Come back tomorrow"),
                RewardWaiting, "Collect", openRewards);

            int games = DailyGames.Waiting;
            Row(ref y, ShopIcons.Get(1), UIKit.Text, "Daily games", games == 0 ? Loc.T("All played. New ones tomorrow") : Loc.F(games == 1 ? "{0} game left to play" : "{0} games left to play", games),
                games > 0, "Play", () => DailyGamesPanel.Open(transform, cards));

            int turn = MysteryCards.ReadyCount, picks = MysteryCards.Picks;
            Sprite back = Cosmetics.Back != null ? Cosmetics.Back.Back : null;
            Row(ref y, back != null ? back : ShopIcons.Get(2), Color.white, "Mystery cards",
                turn > 0 ? Loc.F(turn == 1 ? "{0} card ready to turn over" : "{0} cards ready to turn over", turn)
                : picks > 0 ? Loc.F(picks == 1 ? "{0} card to place" : "{0} cards to place", picks) : Loc.T("Finish games to earn cards"),
                turn + picks > 0, turn > 0 ? "Turn over" : "Place", () => MysteryCardsPanel.Open(transform, cards));

            if (SeasonalEvents.Active is SeasonalEvents.SeasonEvent e)
                Row(ref y, FxSprites.Star, Color.Lerp(e.Accent, Color.white, 0.2f), e.Name, DaysLeft(e), false, "", () => SeasonalEventPanel.Open(transform));
        }

        public static string DaysLeft(SeasonalEvents.SeasonEvent e)
        {
            int days = Math.Max(1, (int)Math.Ceiling(SeasonalEvents.TimeLeft(e).TotalDays));
            return days == 1 ? Loc.T("Last day!") : Loc.F("{0} days left", days);
        }

        // One line of the list. Gold only when there's something to do.
        private void Row(ref float y, Sprite art, Color tint, string title, string line, bool ready, string doIt, Action open)
        {
            var row = ShopLook.Box("Row " + title, rows, ShopLook.TileColour, new Vector2(RowWide, RowHigh), new Vector2(0f, y), 26f);
            y -= RowStep;
            row.raycastTarget = true;
            ShopLook.Tap(row.transform, () => { AudioManager.Play(Sfx.Button, 0.7f); open?.Invoke(); });
            var icon = UIBuild.Image("Icon", row.transform, art, tint, new Vector2(70f, 70f), new Vector2(-462f, 0f));
            icon.preserveAspect = true;
            UIKit.Label(row.transform, title, 33f, new Vector2(560f, 46f), new Vector2(-120f, 20f), TextAlignmentOptions.Left, UIKit.Text, true);
            UIKit.Label(row.transform, line, 24f, new Vector2(560f, 36f), new Vector2(-120f, -22f), TextAlignmentOptions.Left, ready ? UIKit.Gold : UIKit.Muted);
            UIKit.Button(row.transform, ready ? doIt : "View", new Vector2(220f, 72f), new Vector2(396f, 0f), () => open?.Invoke(), ready, 28f);
        }
    }
}
