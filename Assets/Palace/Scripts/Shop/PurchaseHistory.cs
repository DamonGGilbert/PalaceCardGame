using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Palace
{
    // What the player has bought, saved with the rest of the game on their phone. The game never sends it anywhere.
    public static class PurchaseHistory
    {
        [Serializable]
        public sealed class Entry
        {
            public string name;
            public string kind;     // "Card back" for an item, "+2,500 coins" for a coin bag
            public string price;    // real money: as the store wrote it on the day ("" if it didn't say)
            public string order;    // the store's order number, for asking about a refund
            public int coins;       // coins spent
            public long when;       // seconds since 1970
            public bool restored;   // brought back on a new phone, not paid for again

            public string Date => DateTimeOffset.FromUnixTimeSeconds(when).LocalDateTime.ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);
        }

        [Serializable]
        private sealed class Saved
        {
            public List<Entry> money = new List<Entry>();
            public List<Entry> coins = new List<Entry>();
        }

        private const string Key = "palace.history";
        private const int MostCoinEntries = 300; // real-money purchases are never dropped

        // Newest first.
        public static List<Entry> Money => Load().money;
        public static List<Entry> CoinsSpent => Load().coins;

        public static void AddMoney(ShopProduct product, string price, string order, bool restored)
        {
            var all = Load();
            all.money.Insert(0, new Entry
            {
                name = product.Title, kind = product.Coins > 0 ? "+" + Cosmetics.Amount(product.Coins) + " coins" : "Yours to keep",
                price = price ?? "", order = order ?? "", when = Now, restored = restored
            });
            Save(all);
        }

        public static void AddCoins(CosmeticItem item, int coins)
        {
            var all = Load();
            string kind = RewardBag.CategoryName(ItemReveal.CategoryOf(item));
            all.coins.Insert(0, new Entry { name = item.displayName, kind = char.ToUpperInvariant(kind[0]) + kind.Substring(1), coins = coins, when = Now });
            if (all.coins.Count > MostCoinEntries) all.coins.RemoveRange(MostCoinEntries, all.coins.Count - MostCoinEntries);
            Save(all);
        }

        private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        private static Saved Load()
        {
            try { return JsonUtility.FromJson<Saved>(PlayerPrefs.GetString(Key, "")) ?? new Saved(); }
            catch (ArgumentException) { return new Saved(); } // a damaged list starts again rather than breaking the shop
        }

        private static void Save(Saved all)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(all));
            PlayerPrefs.Save();
        }
    }
}
