using UnityEngine;

namespace Palace
{
    /// <summary>
    /// A gift for coming back after a few days away: 300 coins and a free spin after 3 days, 600 coins and a free spin
    /// after a week or more. It's noticed when the day is checked in (Progress.CheckIn) and handed over on the main menu.
    /// At most one every two weeks, so moving the phone's clock forward doesn't farm it.
    /// </summary>
    public static class WelcomeBack
    {
        public const int MinDaysAway = 3, LongAway = 7, CooldownDays = 14;
        public const int Coins = 300, LongAwayCoins = 600;

        private const string PendingKey = "palace.comeback.pending", LastKey = "palace.comeback.last";

        /// <summary>Days away for a gift waiting to be claimed (0 = none).</summary>
        public static int Pending => PlayerPrefs.GetInt(PendingKey, 0);

        /// <summary>Called on the first visit of a day: lastVisit is the previous day played (negative = never).</summary>
        public static void Check(int lastVisit, int today)
        {
            if (lastVisit < 0) return; // a brand-new player, not someone coming back
            int away = today - lastVisit;
            if (away < MinDaysAway || today - PlayerPrefs.GetInt(LastKey, -1000) < CooldownDays) return;
            PlayerPrefs.SetInt(PendingKey, away);
            PlayerPrefs.SetInt(LastKey, today);
        }

        public static int CoinsFor(int daysAway) => daysAway >= LongAway ? LongAwayCoins : Coins;

        /// <summary>What's in the gift, e.g. "300 coins + a free spin".</summary>
        public static string Describe(int daysAway) => Loc.F("{0} coins + a free spin", CoinsFor(daysAway).ToString("N0"));

        /// <summary>Hands the gift over. Returns the line to show, or null if there's nothing waiting.</summary>
        public static string Claim()
        {
            int away = Pending;
            if (away <= 0) return null;
            PlayerPrefs.SetInt(PendingKey, 0);
            int coins = CoinsFor(away);
            Cosmetics.AddCoins(coins);
            string line = Loc.F("+{0} coins", coins.ToString("N0"));
            if (PrizeWheel.AddBonusSpin()) line += "  " + Loc.T("+1 free spin!");
            else
            {
                Cosmetics.AddCoins(DailyRewards.SpinFallbackCoins); // spins already full
                line = Loc.F("+{0} coins", (coins + DailyRewards.SpinFallbackCoins).ToString("N0"));
            }
            PlayerPrefs.Save();
            return line;
        }
    }
}
