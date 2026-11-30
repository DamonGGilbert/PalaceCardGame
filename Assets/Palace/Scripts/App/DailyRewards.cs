using System;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Daily login rewards: a 7-day calendar that builds up to a big Day 7 prize, then starts the week again.
    /// The day comes from the day streak (Progress.DayStreak): play on consecutive days to move along it,
    /// miss a day and it starts again from Day 1. The first visit each day checks in (Progress.CheckIn);
    /// the reward is then waiting until the player presses CLAIM.
    ///
    /// Moving the phone's clock about doesn't farm rewards: a clock that goes backwards counts as "already
    /// checked in" (see Progress.CheckIn), and each calendar day can only be claimed once.
    /// </summary>
    public static class DailyRewards
    {
        public enum Kind { Coins, Xp, Spin, CoinsAndSpin }

        public struct Reward
        {
            public Kind Type;
            public int Amount;   // coins or XP (CoinsAndSpin: the coins)
        }

        /// <summary>The week, Day 1 to Day 7.</summary>
        public static readonly Reward[] Week =
        {
            new Reward { Type = Kind.Coins, Amount = 50 },
            new Reward { Type = Kind.Coins, Amount = 75 },
            new Reward { Type = Kind.Xp, Amount = 100 },
            new Reward { Type = Kind.Coins, Amount = 125 },
            new Reward { Type = Kind.Spin, Amount = 1 },
            new Reward { Type = Kind.Coins, Amount = 200 },
            new Reward { Type = Kind.CoinsAndSpin, Amount = 400 }   // the big one
        };

        /// <summary>A free spin when the bonus spins are already full is paid as coins instead.</summary>
        public const int SpinFallbackCoins = 100;

        private const string ClaimedKey = "palace.daily.claimed"; // Progress.Today of the last claim

        public static event Action Changed;

        /// <summary>Which day of the week (1-7) a day streak lands on.</summary>
        public static int DayFor(int streak) => ((Math.Max(1, streak) - 1) % 7) + 1;

        /// <summary>Today's day of the week (1-7).</summary>
        public static int Today => DayFor(Progress.DayStreak);

        /// <summary>Which week of an unbroken streak a day streak is in (days 1-7 = week 1, 8-14 = week 2...).</summary>
        public static int WeekFor(int streak) => (Math.Max(1, streak) - 1) / 7 + 1;

        /// <summary>The current week of the streak.</summary>
        public static int CurrentWeek => WeekFor(Progress.DayStreak);

        /// <summary>The weekly prize grows every week you keep the streak going: 400, 600, 800, then 1,000 coins (+ a free spin).</summary>
        public const int BigPrizeStart = 400, BigPrizeStep = 200, BigPrizeMax = 1000;
        public static int BigPrize(int week) => Mathf.Min(BigPrizeMax, BigPrizeStart + BigPrizeStep * Mathf.Max(0, week - 1));

        /// <summary>A day's reward in this week of the streak (Day 7's prize depends on the week).</summary>
        public static Reward For(int day) => For(day, CurrentWeek);

        public static Reward For(int day, int week)
        {
            Reward r = Week[Mathf.Clamp(day, 1, 7) - 1];
            if (day == 7) r.Amount = BigPrize(week);
            return r;
        }

        /// <summary>Today's reward is waiting to be claimed.</summary>
        public static bool CanClaim
        {
            get
            {
                int today = Progress.Today;
                return Progress.CheckedInToday && PlayerPrefs.GetInt(ClaimedKey, -10) < today;
            }
        }

        /// <summary>Has this day of the week (1-7) been claimed already in the current run of days?</summary>
        public static bool Claimed(int day) => day < Today || (day == Today && !CanClaim);

        /// <summary>Pays today's reward. Returns the line to show, or null if there's nothing to claim.</summary>
        public static string Claim()
        {
            if (!CanClaim) return null;
            PlayerPrefs.SetInt(ClaimedKey, Progress.Today);
            Reward r = For(Today);
            string line;
            switch (r.Type)
            {
                case Kind.Xp:
                    Progress.AwardXp(r.Amount);
                    line = Loc.F("+{0} XP", r.Amount);
                    break;
                case Kind.Spin:
                    line = GiveSpin();
                    break;
                case Kind.CoinsAndSpin:
                    Cosmetics.AddCoins(r.Amount);
                    line = Loc.F("+{0} coins", r.Amount.ToString("N0")) + "  " + GiveSpin();
                    break;
                default:
                    Cosmetics.AddCoins(r.Amount);
                    line = Loc.F("+{0} coins", r.Amount.ToString("N0"));
                    break;
            }
            PlayerPrefs.Save();
            Changed?.Invoke();
            return line;
        }

        private static string GiveSpin()
        {
            if (PrizeWheel.AddBonusSpin()) return Loc.T("+1 free spin!");
            Cosmetics.AddCoins(SpinFallbackCoins); // spins already full
            return Loc.F("+{0} coins", SpinFallbackCoins);
        }

        /// <summary>What a reward is, for its tile and for "tomorrow" lines: "75 coins", "100 XP", "Free spin".</summary>
        public static string Describe(Reward r)
        {
            switch (r.Type)
            {
                case Kind.Xp: return Loc.F("{0} XP", r.Amount);
                case Kind.Spin: return Loc.T("Free spin");
                case Kind.CoinsAndSpin: return Loc.F("{0} coins + a free spin", r.Amount.ToString("N0"));
                default: return Loc.F("{0} coins", r.Amount.ToString("N0"));
            }
        }

        /// <summary>Tomorrow's reward if the streak carries on.</summary>
        public static Reward Tomorrow => For(DayFor(Progress.DayStreak + 1), WeekFor(Progress.DayStreak + 1));
    }
}
