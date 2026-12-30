using UnityEngine;

namespace Palace
{
    // A free bag of coins in the Shop, once a day.
    public static class DailyGift
    {
        public const int Coins = 200;
        private const string DayKey = "palace.gift.day";

        public static bool Ready => PlayerPrefs.GetInt(DayKey, -1) != Progress.Today;

        public static bool Claim()
        {
            if (!Ready) return false;
            PlayerPrefs.SetInt(DayKey, Progress.Today);
            Cosmetics.AddCoins(Coins); // also saves
            return true;
        }
    }
}
