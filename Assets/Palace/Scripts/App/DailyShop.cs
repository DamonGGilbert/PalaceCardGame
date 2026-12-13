using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Today's deals: four things you don't own yet, at a discount, changing at midnight (local time). The first is the
    /// deal of the day at half price, the others are a quarter off. The picks are made once a day and kept, so buying one
    /// doesn't reshuffle the rest; each phone gets its own picks (from its player id), always from what it doesn't own.
    /// Event rewards, country flags and anything not sold for coins are never picked.
    /// </summary>
    public static class DailyShop
    {
        public const int Slots = 4;
        public const int DealOfTheDayOff = 50, OtherOff = 25; // percent

        private const string DayKey = "palace.dailyshop.day", IdsKey = "palace.dailyshop.ids", SeenKey = "palace.dailyshop.seen";

        public struct Deal
        {
            public CosmeticItem Item;
            public CosmeticCategory Category;
            public int PercentOff;
            public int Price;      // after the discount
            public int WasPrice;
        }

        public static event Action Changed;

        private static readonly CosmeticCategory[] Categories =
        {
            CosmeticCategory.Table, CosmeticCategory.Deck, CosmeticCategory.CardBack, CosmeticCategory.Banner, CosmeticCategory.Effects,
            CosmeticCategory.Frame, CosmeticCategory.Font, CosmeticCategory.NameStyle, CosmeticCategory.Celebration
        };

        /// <summary>Today's deals (bought ones stay in the list, shown as owned).</summary>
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
                int off = deals.Count == 0 ? DealOfTheDayOff : OtherOff;
                int was = Cosmetics.PriceOf(item);
                deals.Add(new Deal { Item = item, Category = category, PercentOff = off, WasPrice = was, Price = Discounted(was, off) });
            }
            return deals;
        }

        /// <summary>Rounded to the nearest 50 coins, so the prices look tidy.</summary>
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

        /// <summary>Buy a deal at its discounted price. False if there aren't enough coins.</summary>
        public static bool Buy(Deal deal)
        {
            if (!Cosmetics.TryBuyFor(deal.Item, deal.Price)) return false;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Time until the next set of deals (midnight).</summary>
        public static TimeSpan UntilNew => Progress.UntilTomorrow;

        /// <summary>New deals you haven't looked at yet today (a dot on the main menu's Daily deals button).</summary>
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
