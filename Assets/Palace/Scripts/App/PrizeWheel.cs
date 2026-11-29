using System;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// The prize wheel: free spins for random rewards, never sold for money (a paid spin would make it
    /// gambling, which isn't allowed in a game for children). A free spin comes back every few hours, and
    /// bonus spins are earned by playing: every few finished games and for finishing all 3 daily
    /// challenges. Bonus spins are kept (up to a limit) until used. The odds are shown on the wheel screen.
    /// </summary>
    public static class PrizeWheel
    {
        public const int FreeSpinHours = 6;
        public const int GamesPerBonusSpin = 5;
        public const int MaxBonusSpins = 3;

        public sealed class Prize
        {
            public readonly int Coins, Xp, Weight;
            public readonly Color Colour;
            public Prize(int coins, int xp, int weight, Color colour) { Coins = coins; Xp = xp; Weight = weight; Colour = colour; }
            public string Label => Coins > 0 ? Coins.ToString() : "+" + Xp + " XP";
        }

        /// <summary>The wheel, clockwise from the top. Weights are out of 100 (so they're the % chances).</summary>
        public static readonly Prize[] Prizes =
        {
            new Prize(50, 0, 22, new Color(0.78f, 0.20f, 0.18f)),
            new Prize(100, 0, 14, new Color(0.13f, 0.45f, 0.30f)),
            new Prize(25, 0, 18, new Color(0.17f, 0.32f, 0.62f)),
            new Prize(200, 0, 7, new Color(0.55f, 0.25f, 0.62f)),
            new Prize(75, 0, 16, new Color(0.78f, 0.20f, 0.18f)),
            new Prize(500, 0, 3, new Color(0.85f, 0.62f, 0.15f)),   // the jackpot
            new Prize(150, 0, 9, new Color(0.17f, 0.32f, 0.62f)),
            new Prize(0, 100, 11, new Color(0.13f, 0.45f, 0.30f))
        };

        public static event Action Changed;

        private const string LastKey = "palace.wheel.last", BonusKey = "palace.wheel.bonus", GamesKey = "palace.wheel.games";
        private static readonly System.Random Rng = new System.Random(Guid.NewGuid().GetHashCode());

        /// <summary>When the free spin was last used (UTC), or MinValue if never.</summary>
        private static DateTime LastFreeSpin
        {
            get
            {
                if (!long.TryParse(PlayerPrefs.GetString(LastKey, ""), out long ticks)) return DateTime.MinValue;
                var last = new DateTime(Math.Max(0, Math.Min(ticks, DateTime.MaxValue.Ticks)), DateTimeKind.Utc);
                // The clock was moved back (or changed time zone tricks): start the wait again from now,
                // so moving the clock about never hands out extra spins.
                if (last > DateTime.UtcNow.AddMinutes(5)) { LastFreeSpin = DateTime.UtcNow; return DateTime.UtcNow; }
                return last;
            }
            set => PlayerPrefs.SetString(LastKey, value.Ticks.ToString());
        }

        public static bool FreeSpinReady => DateTime.UtcNow >= LastFreeSpin.AddHours(FreeSpinHours);

        public static TimeSpan UntilFreeSpin
        {
            get
            {
                var wait = LastFreeSpin.AddHours(FreeSpinHours) - DateTime.UtcNow;
                return wait < TimeSpan.Zero ? TimeSpan.Zero : wait;
            }
        }

        public static int BonusSpins => Mathf.Clamp(PlayerPrefs.GetInt(BonusKey, 0), 0, MaxBonusSpins);

        public static int SpinsAvailable => (FreeSpinReady ? 1 : 0) + BonusSpins;

        /// <summary>Finished games since the last game-earned bonus spin.</summary>
        public static int GamesTowardBonus => Mathf.Clamp(PlayerPrefs.GetInt(GamesKey, 0), 0, GamesPerBonusSpin - 1);

        /// <summary>A bonus spin (banked, up to the limit). Returns false if the bank was already full.</summary>
        public static bool AddBonusSpin()
        {
            if (BonusSpins >= MaxBonusSpins) return false;
            PlayerPrefs.SetInt(BonusKey, BonusSpins + 1);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Call when the local player finishes a game: every few games earn a bonus spin.</summary>
        public static bool GameFinished()
        {
            int games = PlayerPrefs.GetInt(GamesKey, 0) + 1;
            bool earned = false;
            if (games >= GamesPerBonusSpin)
            {
                games = 0;
                earned = AddBonusSpin();
            }
            PlayerPrefs.SetInt(GamesKey, games);
            PlayerPrefs.Save();
            return earned;
        }

        /// <summary>
        /// Uses a spin (the free one first, then a bonus one), picks a prize and pays it.
        /// Returns the prize index, or -1 with no spin available.
        /// </summary>
        public static int Spin()
        {
            if (FreeSpinReady) LastFreeSpin = DateTime.UtcNow;
            else if (BonusSpins > 0) PlayerPrefs.SetInt(BonusKey, BonusSpins - 1);
            else return -1;

            int total = 0;
            foreach (var p in Prizes) total += p.Weight;
            int roll = Rng.Next(total), index = 0;
            for (; index < Prizes.Length - 1; index++)
            {
                roll -= Prizes[index].Weight;
                if (roll < 0) break;
            }

            Prize prize = Prizes[index];
            if (prize.Coins > 0) Cosmetics.AddCoins(prize.Coins); // saves (fingerprinted by WalletGuard)
            if (prize.Xp > 0) Progress.AwardXp(prize.Xp);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return index;
        }

        /// <summary>"4h 12m" / "12m" / "less than a minute".</summary>
        public static string Describe(TimeSpan t)
        {
            if (t.TotalMinutes < 1) return Loc.T("less than a minute");
            return t.TotalHours >= 1 ? Loc.F("{0}h {1}m", (int)t.TotalHours, t.Minutes) : Loc.F("{0} min", Math.Max(1, t.Minutes));
        }
    }
}
