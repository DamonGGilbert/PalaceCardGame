using UnityEngine;

namespace Palace
{
    // Free coins once a day: a gift to claim in the Shop where there are no ads, or added quietly for anyone who bought Remove Ads.
    public static class DailyGift
    {
        public const int Coins = RewardedAds.Reward * RewardedAds.DailyLimit; // always what a day of watching ads pays
        private const string DayKey = "palace.gift.day";

        public static bool Ready => PlayerPrefs.GetInt(DayKey, -1) < Progress.Today;

        // The last day it was given, saved to the cloud so two phones on one account can't both have it.
        public static int LastDay
        {
            get => PlayerPrefs.GetInt(DayKey, -1);
            set { if (value > LastDay && value <= Progress.Today) PlayerPrefs.SetInt(DayKey, value); }
        }

        // Remove Ads: today's coins go straight in, with no message and no flying coins.
        public static void PayAdFree()
        {
            if (!Shop.HasAdFree || CloudProgress.Busy || !Claim()) return;
            if (MenuFx.CoinsSeen >= 0) MenuFx.CoinsSeen += Coins;
        }

        public static bool Claim()
        {
            if (!Ready) return false;
            PlayerPrefs.SetInt(DayKey, Progress.Today);
            Cosmetics.AddCoins(Coins); // also saves
            return true;
        }
    }
}
