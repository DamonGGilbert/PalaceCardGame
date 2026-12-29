using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Palace
{
    // Today's deals: four things you don't own yet, at a discount, changing at midnight (local time).
    public static class DailyShop
    {
        public const int Slots = 4;
        public const int SuperOff = 70; // from here up it's called a super deal

        private const string DayKey = "palace.dailyshop.day", IdsKey = "palace.dailyshop.ids", SeenKey = "palace.dailyshop.seen";

        public struct Deal
        {
            public CosmeticItem Item;
            public CosmeticCategory Category;
            public int PercentOff;
            public bool Best;      // the deal of the day
            public int Price;      // after the discount
            public int WasPrice;
        }

        public static event Action Changed;

        private static readonly CosmeticCategory[] Categories =
        {
            CosmeticCategory.Table, CosmeticCategory.Deck, CosmeticCategory.CardBack, CosmeticCategory.Banner, CosmeticCategory.Effects,
            CosmeticCategory.Frame, CosmeticCategory.Font, CosmeticCategory.NameStyle, CosmeticCategory.Celebration
        };

        // Today's deals (bought ones stay in the list, shown as owned).
        public static List<Deal> Today()
        {
            var deals = new List<Deal>();
            var lib = CosmeticLibrary.Instance;
            if (lib == null) return deals;
            int today = Progress.Today;
            if (PlayerPrefs.GetInt(DayKey, -1) != today) Pick(lib, today);

            string[] ids = PlayerPrefs.GetString(IdsKey, "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < ids.Length; i++)
            {
                if (!Find(lib, ids[i], out var item, out var category)) continue;
                bool best = deals.Count == 0;
                int off = OffFor(today, ids[i], best);
                int was = Cosmetics.PriceOf(item);
                deals.Add(new Deal { Item = item, Category = category, Best = best, PercentOff = off, WasPrice = was, Price = Discounted(was, off) });
            }
            return deals;
        }

        // How much is off, in percent. The deal of the day is usually half price, sometimes more, and now and then 80 off.
        // It comes from the date and the item, so it can't change during the day.
        public static int OffFor(int day, string id, bool best)
        {
            int test = TestArgs.Int("-palace-dealoff", 0); // testing only
            if (best && test > 0) return test;
            int roll = new System.Random(unchecked(day * 104729 + StableHash(id))).Next(100);
            if (best) return roll < 5 ? 80 : roll < 18 ? 70 : roll < 40 ? 60 : 50;
            return roll < 10 ? 50 : roll < 25 ? 40 : roll < 50 ? 30 : 25;
        }

        // The biggest discount you can still use today, or 0.
        public static int BiggestOff => Today().Where(d => !Cosmetics.Owns(d.Item)).Select(d => d.PercentOff).DefaultIfEmpty(0).Max();

        // Rounded to the nearest 50 coins, so the prices look tidy.
        public static int Discounted(int price, int percentOff) => Mathf.Max(50, Mathf.RoundToInt(price * (100 - percentOff) / 100f / 50f) * 50);

        private static void Pick(CosmeticLibrary lib, int today)
        {
            var candidates = new List<(CosmeticItem item, CosmeticCategory category)>();
            foreach (var c in Categories)
                foreach (var item in lib.Items(c))
                    if (Sellable(item)) candidates.Add((item, c));

            var rng = new System.Random(today * 7919 + StableHash(Friends.MyId));
            candidates = candidates.OrderBy(_ => rng.Next()).ToList();

            // Different kinds of thing where possible (not four tables), then fill up.
            var picks = new List<(CosmeticItem item, CosmeticCategory category)>();
            foreach (var x in candidates)
                if (picks.Count < Slots && !picks.Any(p => p.category == x.category)) picks.Add(x);
            foreach (var x in candidates)
                if (picks.Count < Slots && !picks.Contains(x)) picks.Add(x);
            // The dearest one is the deal of the day (half price is worth most there).
            picks = picks.OrderByDescending(p => Cosmetics.PriceOf(p.item)).ToList();

            PlayerPrefs.SetInt(DayKey, today);
            PlayerPrefs.SetString(IdsKey, string.Join("|", picks.Select(p => p.item.id)));
            PlayerPrefs.Save();
        }

        private static bool Sellable(CosmeticItem item) =>
            item != null && item.price > 0 && !item.storeOnly && !Cosmetics.Owns(item)
            && !SeasonalEvents.IsEventItem(item.id) && !item.id.Contains("_flag_") && !LiveTables.IsLive(item);

        private static bool Find(CosmeticLibrary lib, string id, out CosmeticItem item, out CosmeticCategory category)
        {
            foreach (var c in Categories)
                foreach (var i in lib.Items(c))
                    if (i.id == id) { item = i; category = c; return true; }
            item = null; category = CosmeticCategory.Table;
            return false;
        }

        private static int StableHash(string s)
        {
            unchecked
            {
                int h = 23;
                foreach (char ch in s ?? "") h = h * 31 + ch;
                return h & 0x7fffffff;
            }
        }

        // Buy a deal at its discounted price. False if there aren't enough coins.
        public static bool Buy(Deal deal)
        {
            if (!Cosmetics.TryBuyFor(deal.Item, deal.Price)) return false;
            Changed?.Invoke();
            return true;
        }

        // Time until the next set of deals (midnight).
        public static TimeSpan UntilNew => Progress.UntilTomorrow;

        // New deals you haven't looked at yet today (a dot on the main menu's Daily deals button).
        public static bool IsNew => PlayerPrefs.GetInt(SeenKey, -1) != Progress.Today && Today().Any(d => !Cosmetics.Owns(d.Item));

        public static void MarkSeen()
        {
            if (PlayerPrefs.GetInt(SeenKey, -1) == Progress.Today) return;
            PlayerPrefs.SetInt(SeenKey, Progress.Today);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
