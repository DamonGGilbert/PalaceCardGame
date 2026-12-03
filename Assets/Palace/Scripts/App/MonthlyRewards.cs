using System;
using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// The monthly calendar: 28 rewards, one for each day you visit this month. The days don't have to be in a row
    /// (missing a day just means you're a day behind, nothing is lost), so it's fair to people who can't play daily.
    /// Rewards start small and build up: bigger prizes on days 7, 14, 21 and a big finale on day 28 (coins, XP,
    /// stored wheel spins and free standard cosmetics). It starts again on the 1st of each month.
    /// Claimed from the Daily rewards screen ("This month").
    /// </summary>
    public static class MonthlyRewards
    {
        public struct Reward
        {
            public int Coins, Xp, Spins;
            public bool Item;      // a free standard cosmetic you don't own yet
            public bool Big;       // a milestone day (7, 14, 21, 28)
        }

        /// <summary>The calendar has as many rewards as this real month has days (28 to 31); the finale is always the last.</summary>
        public static int Days => DateTime.DaysInMonth(DateTime.Now.Year, DateTime.Now.Month);
        private const int ItemMaxPrice = 400, ItemFallbackCoins = 400; // items up to 4,000 coins (before x10: 400)

        private static Reward R(int coins = 0, int xp = 0, int spins = 0, bool item = false, bool big = false) =>
            new Reward { Coins = coins, Xp = xp, Spins = spins, Item = item, Big = big };

        /// <summary>Days 1-30 (a shorter month uses the first ones), then the finale for the month's last day.</summary>
        private static readonly Reward[] Month =
        {
            // Week 1
            R(coins: 50), R(xp: 50), R(coins: 75), R(spins: 1), R(coins: 100), R(xp: 100), R(coins: 250, spins: 1, big: true),
            // Week 2
            R(coins: 100), R(xp: 150), R(coins: 125), R(spins: 1), R(coins: 150), R(xp: 200), R(coins: 400, spins: 2, item: true, big: true),
            // Week 3
            R(coins: 150), R(xp: 200), R(coins: 175), R(spins: 2), R(coins: 200), R(xp: 300), R(coins: 600, spins: 2, big: true),
            // Week 4 and the last few days
            R(coins: 250), R(xp: 300), R(coins: 300), R(spins: 3), R(coins: 350), R(xp: 500), R(coins: 400, spins: 1), R(xp: 400), R(coins: 450)
        };
        private static readonly Reward Finale = R(coins: 1000, xp: 500, spins: 3, item: true, big: true);

        private const string MonthKey = "palace.month.id", DaysKey = "palace.month.days", LastKey = "palace.month.last";

        public static event Action Changed;

        private static int ThisMonth => DateTime.Now.Year * 12 + DateTime.Now.Month;

        /// <summary>Rewards collected so far this month (0 to the month's length). Counts days played, not the date.</summary>
        public static int DaysClaimed => PlayerPrefs.GetInt(MonthKey, -1) == ThisMonth ? Mathf.Clamp(PlayerPrefs.GetInt(DaysKey, 0), 0, Days) : 0;

        /// <summary>Which reward is next (1 to the month's length), or 0 when the month's calendar is finished.</summary>
        public static int NextDay => DaysClaimed < Days ? DaysClaimed + 1 : 0;

        private static bool ClaimedToday => PlayerPrefs.GetInt(MonthKey, -1) == ThisMonth && PlayerPrefs.GetInt(LastKey, -10) >= Progress.Today;

        /// <summary>One reward a day, on days you visit, until the calendar is finished.</summary>
        public static bool CanClaim => Progress.CheckedInToday && NextDay > 0 && !ClaimedToday;

        public static bool Claimed(int day) => day <= DaysClaimed;

        public static Reward For(int day)
        {
            int days = Days;
            day = Mathf.Clamp(day, 1, days);
            return day == days ? Finale : Month[Mathf.Min(day, Month.Length) - 1];
        }

        /// <summary>This month's name in the chosen language ("December", "grudzień", "diciembre").</summary>
        public static string MonthName
        {
            get
            {
                string culture = Loc.Current == Loc.Polish ? "pl-PL" : Loc.Current == Loc.Spanish ? "es-ES" : "en-GB";
                try { return DateTime.Now.ToString("MMMM", new System.Globalization.CultureInfo(culture)); }
                catch (Exception) { return DateTime.Now.ToString("MMMM"); }
            }
        }

        /// <summary>Pays the next reward. Returns the line to show, or null if there's nothing to claim.</summary>
        public static string Claim()
        {
            if (!CanClaim) return null;
            int day = NextDay;
            Reward r = For(day);
            PlayerPrefs.SetInt(MonthKey, ThisMonth);
            PlayerPrefs.SetInt(DaysKey, day);
            PlayerPrefs.SetInt(LastKey, Progress.Today);
            PlayerPrefs.Save();

            var lines = new List<string>();
            if (r.Coins > 0) lines.Add(RewardBag.Coins(r.Coins));
            if (r.Xp > 0) lines.Add(RewardBag.Xp(r.Xp));
            if (r.Spins > 0) lines.Add(RewardBag.Spins(r.Spins));
            if (r.Item) lines.Add(RewardBag.Item(ItemMaxPrice, ItemFallbackCoins));
            Changed?.Invoke();
            return string.Join("  ", lines);
        }

        /// <summary>A reward in words: "250 coins + a free spin".</summary>
        public static string Describe(Reward r)
        {
            var parts = new List<string>();
            if (r.Coins > 0) parts.Add(Loc.F("{0} coins", r.Coins.ToString("N0")));
            if (r.Xp > 0) parts.Add(Loc.F("{0} XP", r.Xp.ToString("N0")));
            if (r.Spins > 0) parts.Add(r.Spins == 1 ? Loc.T("a free spin") : Loc.F("{0} free spins", r.Spins));
            if (r.Item) parts.Add(Loc.T("a free item"));
            return string.Join(" + ", parts);
        }

        /// <summary>Short text for a calendar tile: "250", "150 XP", "2 spins", "400 + 2 spins + item".</summary>
        public static string Short(Reward r)
        {
            var parts = new List<string>();
            if (r.Coins > 0) parts.Add(r.Coins.ToString("N0"));
            bool crowded = (r.Coins > 0 ? 1 : 0) + (r.Xp > 0 ? 1 : 0) + (r.Spins > 0 ? 1 : 0) + (r.Item ? 1 : 0) > 3;
            if (r.Xp > 0 && !crowded) parts.Add(r.Xp + " XP"); // the finale has too much to fit: the XP is in the full description
            if (r.Spins > 0) parts.Add(r.Spins == 1 ? Loc.T("spin") : Loc.F("{0} spins", r.Spins));
            if (r.Item) parts.Add(Loc.T("item"));
            return string.Join(" + ", parts);
        }

        /// <summary>Time until the calendar starts again (midnight on the 1st).</summary>
        public static TimeSpan UntilNewMonth
        {
            get
            {
                DateTime now = DateTime.Now;
                return new DateTime(now.Year, now.Month, 1).AddMonths(1) - now;
            }
        }
    }
}
