using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The daily rewards calendar: Day 1 to Day 7 in a row, today's tile glowing, days already collected ticked.
    public sealed class DailyRewardsPanel : MonoBehaviour
    {
        private const float TileW = 150f, BigTileW = 190f, TileH = 200f, Gap = 14f, TilesWidth = 6f * TileW + BigTileW + 6f * Gap;

        private Action onClosed;
        private RectTransform tiles;
        private TextMeshProUGUI subtitle, result, foot, weekLine;
        private Button claimButton, closeButton;

        public static DailyRewardsPanel Open(Transform parent, Action onClosed = null)
        {
            var canvas = parent.GetComponentInParent<Canvas>();
            var root = canvas != null ? canvas.rootCanvas.transform : parent;
            var layer = UIKit.Layer(root, "DailyRewards", UIKit.Scrim);
            UIKit.Bleed(layer);
            layer.SetAsLastSibling();
            var panel = layer.gameObject.AddComponent<DailyRewardsPanel>();
            panel.onClosed = onClosed;
            panel.Build(layer);
            return panel;
        }

        private bool monthView;              // "This month" tab
        private Transform box;
        private GameObject tabs;

        private void Build(RectTransform layer)
        {
            box = UIKit.FullPanel(layer, new Vector2(1260f, 780f));
            UIKit.Label(box, "Daily rewards", 50f, new Vector2(1100f, 70f), new Vector2(0f, 335f), TextAlignmentOptions.Center, UIKit.Gold, true);
            subtitle = UIKit.Label(box, "", 28f, new Vector2(1100f, 44f), new Vector2(0f, 215f), TextAlignmentOptions.Center, UIKit.Text);
            weekLine = UIKit.Label(box, "", 24f, new Vector2(1100f, 36f), new Vector2(0f, 178f), TextAlignmentOptions.Center, UIKit.Gold, true);

            tiles = UIBuild.Rect("Tiles", box, new Vector2(1200f, TileH), new Vector2(0f, 40f));
            // As big as the screen has room for: on squarer screens the wood is barely wider than the seven days.
            float room = FitScreen.WidthFor(780f, 1260f) - 70f;
            tiles.localScale = Vector3.one * Mathf.Min(1.15f, room / TilesWidth);
            result = UIKit.Label(box, "", 34f, new Vector2(1180f, 50f), new Vector2(0f, -180f), TextAlignmentOptions.Center, UIKit.Gold, true);
            foot = UIKit.Label(box, "", 23f, new Vector2(Mathf.Min(1320f, room), 76f), new Vector2(0f, -236f), TextAlignmentOptions.Center, UIKit.Muted);
            foot.textWrappingMode = TextWrappingModes.Normal;
            foot.enableAutoSizing = true; // the streak freeze line is long
            foot.fontSizeMin = 14f;
            foot.fontSizeMax = 23f * GameSettings.TextScale;

            // Streak freezes held, top left: a snowflake per freeze (faint when empty).
            UIKit.Label(box, "Streak freezes", 20f, new Vector2(220f, 28f), new Vector2(-490f, 356f), TextAlignmentOptions.Center, UIKit.Muted, true);
            for (int i = 0; i < Progress.MaxStreakFreezes; i++)
            {
                bool have = i < Progress.StreakFreezes;
                var flake = UIBuild.Image("Freeze", box, UIKit.CircleSprite, have ? new Color(0.35f, 0.62f, 0.95f) : new Color(0f, 0f, 0f, 0.35f),
                    new Vector2(54f, 54f), new Vector2(-520f + i * 62f, 312f));
                flake.raycastTarget = false;
                UIBuild.Image("Snow", flake.transform, FxSprites.Snowflake, have ? Color.white : new Color(1f, 1f, 1f, 0.3f), new Vector2(40f, 40f), Vector2.zero).raycastTarget = false;
            }

            claimButton = UIKit.Button(box, "CLAIM", new Vector2(320f, 84f), new Vector2(-180f, -320f), OnClaim, true, 36f);
            closeButton = UIKit.Button(box, "Close", new Vector2(260f, 84f), new Vector2(180f, -320f), Close, false, 30f);

            // Open on whichever calendar has something waiting (the week first).
            monthView = !DailyRewards.CanClaim && MonthlyRewards.CanClaim;
            Refresh();
            StartCoroutine(UIMotion.Appear(box));
        }

        private void BuildTabs()
        {
            if (tabs != null) Destroy(tabs);
            var holder = UIBuild.Rect("Tabs", box, new Vector2(620f, 58f), new Vector2(0f, 272f));
            tabs = holder.gameObject;
            string week = Loc.T("This week") + (DailyRewards.CanClaim ? "  •" : "");
            string month = Loc.T("This month") + (MonthlyRewards.CanClaim ? "  •" : "");
            UIKit.Segmented(holder, new[] { week, month }, monthView ? 1 : 0, new Vector2(620f, 58f), Vector2.zero, i =>
            {
                if ((i == 1) == monthView) return;
                monthView = i == 1;
                result.text = "";
                Refresh();
            });
        }

        private void Refresh()
        {
            BuildTabs();
            if (monthView) { RefreshMonth(); return; }
            tiles.sizeDelta = new Vector2(1200f, TileH);
            tiles.anchoredPosition = new Vector2(0f, 15f);
            int streak = Progress.DayStreak;
            bool canClaim = DailyRewards.CanClaim;
            subtitle.text = canClaim
                ? (streak <= 1 ? Loc.T("Welcome back! Here's today's reward.") : Loc.F("Day {0} in a row! Your games pay +{1}% coins today.", streak, Progress.StreakPercent))
                : streak <= 1 ? Loc.T("Today's reward is collected.") : Loc.F("Today's reward is collected. Your games pay +{0}% coins today.", Progress.StreakPercent);
            int week = DailyRewards.CurrentWeek;
            weekLine.text = Loc.F("Week {0} of your streak: Day 7 prize {1} coins", week, DailyRewards.BigPrize(week).ToString("N0"))
                            + (DailyRewards.BigPrize(week) < DailyRewards.BigPrizeMax
                                ? "  " + Loc.F("(next week: {0})", DailyRewards.BigPrize(week + 1).ToString("N0")) : "");
            foot.text = Loc.F("Come back tomorrow for: {0}", DailyRewards.Describe(DailyRewards.Tomorrow))
                        + "\n" + (Progress.StreakFreezes >= Progress.MaxStreakFreezes
                            ? Loc.F("Streak freezes: {0} of {1} (full). Each one keeps your streak going if you miss a day.", Progress.StreakFreezes, Progress.MaxStreakFreezes)
                            : Loc.F("Streak freezes: {0} of {1}. Each one keeps your streak going if you miss a day.", Progress.StreakFreezes, Progress.MaxStreakFreezes)
                              + " " + Loc.F("Finish all 3 daily challenges on {0} days to earn one ({1} of {0}).", Progress.FreezeDaysNeeded, Progress.FreezeProgress));

            claimButton.gameObject.SetActive(canClaim);
            ((RectTransform)closeButton.transform).anchoredPosition = new Vector2(canClaim ? 180f : 0f, -320f);
            BuildTiles(canClaim);
        }

        // the month

        private const float MonthTileW = 158f, MonthTileH = 64f, MonthGap = 6f;

        private void RefreshMonth()
        {
            bool canClaim = MonthlyRewards.CanClaim;
            int claimed = MonthlyRewards.DaysClaimed;
            subtitle.text = canClaim ? Loc.F("Day {0} of this month's rewards is waiting!", MonthlyRewards.NextDay)
                : claimed >= MonthlyRewards.Days ? Loc.T("You've collected every reward this month. Amazing!")
                : Loc.T("Today's monthly reward is collected.");
            TimeSpan left = MonthlyRewards.UntilNewMonth;
            weekLine.text = MonthlyRewards.MonthName + ":  " + Loc.F("{0} of {1} collected  ·  new calendar in {2}d {3}h", claimed, MonthlyRewards.Days, left.Days, left.Hours);
            int next = MonthlyRewards.NextDay;
            foot.text = (next > 0 && !canClaim ? Loc.F("Next time you play: {0}", MonthlyRewards.Describe(MonthlyRewards.For(next))) + "\n" : "")
                        + Loc.T("One reward for each day you play this month. The days don't have to be in a row, and the best prizes are at the end.");

            claimButton.gameObject.SetActive(canClaim);
            ((RectTransform)closeButton.transform).anchoredPosition = new Vector2(canClaim ? 180f : 0f, -320f);

            for (int i = tiles.childCount - 1; i >= 0; i--) Destroy(tiles.GetChild(i).gameObject);
            // A tile for every day of this real month (28 to 31): four or five rows of seven.
            int days = MonthlyRewards.Days, rows = (days + 6) / 7;
            monthTileH = rows > 4 ? 50f : MonthTileH;
            float gap = rows > 4 ? 5f : MonthGap;
            tiles.sizeDelta = new Vector2(1200f, rows * monthTileH + (rows - 1) * gap);
            tiles.anchoredPosition = new Vector2(0f, -4f);
            for (int day = 1; day <= days; day++)
            {
                int col = (day - 1) % 7, row = (day - 1) / 7;
                var pos = new Vector2((col - 3f) * (MonthTileW + MonthGap), ((rows - 1) * 0.5f - row) * (monthTileH + gap));
                BuildMonthTile(day, pos, canClaim && day == next, MonthlyRewards.Claimed(day));
            }
        }

        private float monthTileH = MonthTileH;

        private void BuildMonthTile(int day, Vector2 pos, bool ready, bool claimed)
        {
            var r = MonthlyRewards.For(day);
            Color bg = ready ? new Color(1f, 0.88f, 0.5f) : claimed ? new Color(0.42f, 0.4f, 0.37f) : r.Big ? new Color(0.98f, 0.78f, 0.45f) : Color.white;
            float h = monthTileH, k = h / MonthTileH; // tiles shrink a little in a five-row month
            var tile = UIBuild.Image("Day" + day, tiles, UIKit.PanelSprite, bg, new Vector2(MonthTileW, h), pos);
            tile.type = Image.Type.Sliced;
            if (ready) tile.gameObject.AddComponent<Pulse>().Amount = 0.06f;
            Color ink = claimed ? new Color(0.85f, 0.85f, 0.85f) : UIKit.Text;
            UIKit.Label(tile.transform, Loc.F("Day {0}", day), 19f * Mathf.Max(0.9f, k), new Vector2(MonthTileW - 10f, 24f), new Vector2(0f, 16f * k), TextAlignmentOptions.Center, ink, false);
            float size = (r.Big ? 20f : 24f) * Mathf.Max(0.88f, k);
            var amount = UIKit.Label(tile.transform, MonthlyRewards.Short(r), size, new Vector2(MonthTileW - 12f, 28f), new Vector2(0f, -10f * k),
                TextAlignmentOptions.Center, ink, true);
            bool longText = amount.GetPreferredValues(amount.text).x > MonthTileW; // its tick goes up beside the day, so it doesn't cover the words
            PlaceAmount(tile.transform, amount, r.Coins > 0, claimed && !longText, k);
            amount.enableAutoSizing = true;
            amount.fontSizeMin = 14f;
            amount.fontSizeMax = size * GameSettings.TextScale;
            if (r.Spins > 0 && !claimed)
                UIBuild.Image("Spin", tile.transform, FxSprites.Sparkle, new Color(1f, 0.85f, 0.35f), new Vector2(24f, 24f), new Vector2(MonthTileW * 0.5f - 14f, h * 0.5f - 13f)).raycastTarget = false;
            if (claimed)
            {
                var badge = UIBuild.Image("Claimed", tile.transform, UIKit.CircleSprite, UIKit.Good, new Vector2(28f, 28f), new Vector2(MonthTileW * 0.5f - 18f, longText ? 11f * k : 0f));
                if (longText) badge.transform.localScale = Vector3.one * 0.75f;
                badge.raycastTarget = false;
                // A tick drawn from two bars (the fonts have no tick symbol).
                var shortArm = UIBuild.Image("Tick1", badge.transform, null, Color.white, new Vector2(4f, 10f), new Vector2(-4f, -2f));
                shortArm.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
                var longArm = UIBuild.Image("Tick2", badge.transform, null, Color.white, new Vector2(4f, 17f), new Vector2(3f, 1.5f));
                longArm.rectTransform.localEulerAngles = new Vector3(0f, 0f, -40f);
                shortArm.raycastTarget = longArm.raycastTarget = false;
            }
        }

        // Puts a coin in front of the amount, the pair in the middle of the tile and clear of the tick. A long amount keeps the full width, with the coin up beside the day.
        private static void PlaceAmount(Transform tile, TextMeshProUGUI amount, bool coins, bool claimed, float k)
        {
            float left = -MonthTileW * 0.5f + 7f, right = claimed ? MonthTileW * 0.5f - 34f : -left;
            float coin = coins ? 23f * k : 0f, gap = coins ? 4f : 0f, y = amount.rectTransform.anchoredPosition.y;
            float wanted = amount.GetPreferredValues(amount.text).x + 2f;
            bool beside = coins && (coin + gap + wanted) * 0.8f <= right - left; // it may shrink a little to fit
            float taken = beside ? coin + gap : 0f, width = Mathf.Min(wanted, right - left - taken);
            float start = Mathf.Clamp(-(taken + width) * 0.5f, left, right - taken - width);
            amount.rectTransform.sizeDelta = new Vector2(width, amount.rectTransform.sizeDelta.y);
            amount.rectTransform.anchoredPosition = new Vector2(start + taken + width * 0.5f, y);
            if (!coins) return;
            var at = beside ? new Vector2(start + coin * 0.5f, y) : new Vector2(left + 14f, 15f * k);
            UIBuild.Image("Coin", tile, BurnArt.BigCoin, claimed ? new Color(0.8f, 0.8f, 0.8f) : Color.white, Vector2.one * coin, at).raycastTarget = false;
        }

        private void BuildTiles(bool canClaim)
        {
            for (int i = tiles.childCount - 1; i >= 0; i--) Destroy(tiles.GetChild(i).gameObject);
            int today = DailyRewards.Today;
            float total = TilesWidth;
            float x = -total * 0.5f;
            for (int day = 1; day <= 7; day++)
            {
                float w = day == 7 ? BigTileW : TileW;
                bool isToday = day == today;
                bool claimed = DailyRewards.Claimed(day);
                BuildTile(day, w, new Vector2(x + w * 0.5f, 0f), isToday && canClaim, claimed);
                x += w + Gap;
            }
        }

        private void BuildTile(int day, float w, Vector2 pos, bool ready, bool claimed)
        {
            Color bg = ready ? new Color(1f, 0.88f, 0.5f) : claimed ? new Color(0.45f, 0.42f, 0.38f) : day == 7 ? new Color(0.95f, 0.8f, 0.55f) : Color.white;
            var tile = UIBuild.Image("Day" + day, tiles, UIKit.PanelSprite, bg, new Vector2(w, TileH), pos);
            tile.type = Image.Type.Sliced;
            var t = tile.transform;
            if (ready)
            {
                var pulse = tile.gameObject.AddComponent<Pulse>();
                pulse.Amount = 0.06f;
                var glow = UIBuild.Image("Glow", t, FxSprites.Sparkle, new Color(1f, 0.95f, 0.7f, 0.9f), new Vector2(46f, 46f), new Vector2(w * 0.5f - 18f, TileH * 0.5f - 18f));
                glow.raycastTarget = false;
            }

            Color ink = claimed ? new Color(0.85f, 0.85f, 0.85f) : UIKit.Text;
            UIKit.Label(t, Loc.F("Day {0}", day), 26f, new Vector2(w - 10f, 34f), new Vector2(0f, 72f), TextAlignmentOptions.Center, ink, true);

            DailyRewards.Reward r = DailyRewards.For(day);
            BuildIcon(t, r, claimed);
            string amount = r.Type == DailyRewards.Kind.Xp ? r.Amount + " XP"
                : r.Type == DailyRewards.Kind.Spin ? Loc.T("Spin")
                : r.Type == DailyRewards.Kind.CoinsAndSpin ? Loc.F("{0} + spin", r.Amount.ToString("N0"))
                : r.Amount.ToString("N0");
            UIKit.Label(t, amount, 26f, new Vector2(w - 10f, 34f), new Vector2(0f, -70f), TextAlignmentOptions.Center, ink, true);

            if (claimed)
            {
                // A green tick over the tile.
                var badge = UIBuild.Image("Claimed", t, UIKit.CircleSprite, UIKit.Good, new Vector2(64f, 64f), new Vector2(0f, 6f));
                badge.raycastTarget = false;
                var shortArm = UIBuild.Image("Tick1", badge.transform, null, Color.white, new Vector2(8f, 20f), new Vector2(-9f, -4f));
                shortArm.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
                var longArm = UIBuild.Image("Tick2", badge.transform, null, Color.white, new Vector2(8f, 36f), new Vector2(7f, 3f));
                longArm.rectTransform.localEulerAngles = new Vector3(0f, 0f, -40f);
                shortArm.raycastTarget = longArm.raycastTarget = false;
            }
        }

        private static void BuildIcon(Transform t, DailyRewards.Reward r, bool claimed)
        {
            Color tint = claimed ? new Color(0.7f, 0.7f, 0.7f) : Color.white;
            Color gold = claimed ? new Color(0.6f, 0.6f, 0.6f) : new Color(1f, 0.8f, 0.28f); // the coin sprite is white: tint it
            switch (r.Type)
            {
                case DailyRewards.Kind.Xp:
                    UIBuild.Image("Xp", t, FxSprites.Sparkle, claimed ? tint : new Color(0.45f, 0.85f, 1f), new Vector2(84f, 84f), new Vector2(0f, 4f)).raycastTarget = false;
                    break;
                case DailyRewards.Kind.Spin:
                    Wheel(t, new Vector2(0f, 4f), 76f, tint);
                    break;
                case DailyRewards.Kind.CoinsAndSpin:
                    Coins(t, new Vector2(-28f, 0f), 3, gold);
                    Wheel(t, new Vector2(34f, 8f), 62f, tint);
                    break;
                default:
                    Coins(t, new Vector2(0f, 0f), r.Amount >= 150 ? 3 : r.Amount >= 75 ? 2 : 1, gold);
                    break;
            }
        }

        // A little stack of coins (more coins for bigger rewards).
        private static void Coins(Transform t, Vector2 at, int count, Color tint)
        {
            for (int i = 0; i < count; i++)
            {
                var c = UIBuild.Image("Coin", t, FxSprites.Coin, tint, new Vector2(56f, 56f), at + new Vector2((i - (count - 1) * 0.5f) * 18f, i * 9f - 6f));
                c.raycastTarget = false;
            }
        }

        // A mini prize wheel (the wheel on show now).
        private static void Wheel(Transform t, Vector2 at, float size, Color tint)
        {
            var rect = UIBuild.Rect("Wheel", t, new Vector2(size, size), at);
            var img = rect.gameObject.AddComponent<RawImage>();
            img.texture = PrizeWheelPanel.IconTexture();
            img.color = tint;
            img.raycastTarget = false;
        }

        // Testing only: press CLAIM.
        public void TestClaim() => OnClaim();
        public bool TestOnMonth => monthView;

        private void OnClaim()
        {
            int coinsBefore = Cosmetics.Coins;
            string line = monthView ? MonthlyRewards.Claim() : DailyRewards.Claim();
            if (line == null) { Refresh(); return; }
            AudioManager.Play(Sfx.Win, 0.8f);
            Haptics.Buzz();
            MenuFx.Prize(tiles, 30);
            MenuFx.Coins(tiles, Cosmetics.Coins - coinsBefore);
            // After the week's reward, go straight to the month's if it's waiting too.
            bool moveToMonth = !monthView && MonthlyRewards.CanClaim;
            if (moveToMonth) monthView = true;
            Refresh();
            result.text = moveToMonth ? Loc.F("Daily reward: {0}", line) : line;
            StartCoroutine(UIMotion.PopIn(new[] { result.transform }));
            if (moveToMonth) StartCoroutine(HoldClaim());
        }

        // CLAIM is in the same place on both calendars: a quick double tap mustn't collect the month's reward unseen.
        private IEnumerator HoldClaim()
        {
            claimButton.interactable = false;
            yield return new WaitForSecondsRealtime(0.5f);
            if (claimButton != null) claimButton.interactable = true;
        }

        // Testing only: show a tab.
        public void TestShowMonth(bool month)
        {
            monthView = month;
            Refresh();
        }

        private void Close()
        {
            Destroy(gameObject);
            onClosed?.Invoke();
        }
    }
}
