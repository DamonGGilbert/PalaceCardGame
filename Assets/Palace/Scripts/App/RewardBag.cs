using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Pays out rewards from the monthly calendar and mystery cards: coins, XP, wheel spins (stored in the wheel's
    /// bank; any that don't fit are paid as coins) and free cosmetics. Free cosmetics are always standard ones
    /// (never premium) that the player doesn't own yet, up to a price limit; if they own them all, it pays coins.
    /// </summary>
    public static class RewardBag
    {
        private static readonly System.Random Rng = new System.Random();

        private static readonly CosmeticCategory[] ItemCategories =
        {
            CosmeticCategory.CardBack, CosmeticCategory.Banner, CosmeticCategory.Frame, CosmeticCategory.NameStyle,
            CosmeticCategory.Font, CosmeticCategory.Effects, CosmeticCategory.Celebration
        };

        public static string Coins(int amount)
        {
            Cosmetics.AddCoins(amount);
            return Loc.F("+{0} coins", amount.ToString("N0"));
        }

        public static string Xp(int amount)
        {
            Progress.AwardXp(amount);
            return Loc.F("+{0} XP", amount.ToString("N0"));
        }

        /// <summary>Wheel spins into the bank; any over the limit become coins.</summary>
        public static string Spins(int count)
        {
            int added = PrizeWheel.AddBonusSpins(count);
            int extra = count - added;
            if (extra > 0) Cosmetics.AddCoins(extra * DailyRewards.SpinFallbackCoins);
            string line = added == 1 ? Loc.T("+1 free spin!") : added > 1 ? Loc.F("+{0} free spins!", added) : "";
            if (extra > 0) line += (line.Length > 0 ? "  " : "") + Loc.F("+{0} coins", (extra * DailyRewards.SpinFallbackCoins).ToString("N0"));
            return line;
        }

        /// <summary>A random standard (not premium) cosmetic you don't own, priced up to maxPrice (before the x10).</summary>
        public static string Item(int maxPrice, int fallbackCoins)
        {
            var lib = CosmeticLibrary.Instance;
            var choices = new List<(CosmeticItem item, CosmeticCategory cat)>();
            if (lib != null)
                foreach (var cat in ItemCategories)
                    foreach (var item in lib.Items(cat))
                        if (item != null && item.price > 0 && item.price <= maxPrice && !item.premium && !item.storeOnly && !SeasonalEvents.IsEventItem(item.id) && !Cosmetics.Owns(item))
                            choices.Add((item, cat));
            if (choices.Count == 0)
            {
                Cosmetics.AddCoins(fallbackCoins);
                return Loc.F("You own them all already, so +{0} coins!", fallbackCoins.ToString("N0"));
            }
            var pick = choices[Rng.Next(choices.Count)];
            Cosmetics.Grant(pick.item.id);
            ItemReveal.Won(pick.item);
            return Loc.F("New {0}: {1}!", Loc.T(CategoryName(pick.cat)), Loc.T(pick.item.displayName));
        }

        public static string CategoryName(CosmeticCategory c)
        {
            switch (c)
            {
                case CosmeticCategory.Banner: return "banner";
                case CosmeticCategory.Font: return "font";
                case CosmeticCategory.CardBack: return "card back";
                case CosmeticCategory.Table: return "table";
                case CosmeticCategory.NameStyle: return "name style";
                case CosmeticCategory.Effects: return "burn effect";
                case CosmeticCategory.Celebration: return "win celebration";
                case CosmeticCategory.Frame: return "frame";
                default: return "deck";
            }
        }
    }
}
