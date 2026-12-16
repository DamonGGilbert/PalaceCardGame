using System;
using Palace.Core;
using UnityEngine;

namespace Palace
{
    /// <summary>The two daily mini-games: Higher or Lower (call a 7, up to 3 in a row) and the Quick Duel (a very short 1v1). Each pays once a day and resets at midnight.</summary>
    public static class DailyGames
    {
        /// <summary>Higher or Lower: the total won for 1, 2 and 3 right in a row.</summary>
        public static readonly int[] CallPrizes = { 20, 50, 100 };
        public const int DuelWin = 100, DuelLose = 10, DuelStreakStep = 10, DuelStreakMax = 50, DuelHand = 2;

        private const string CallDay = "palace.hilo.day", CallRight = "palace.hilo.right", CallOver = "palace.hilo.over",
            DuelDay = "palace.duel.day", DuelStreakKey = "palace.duel.streak", DuelOpen = "palace.duel.open";

        private static readonly System.Random Rng = new System.Random();
        public static event Action Changed;

        // A clock moved backwards counts as "already played", so it can't be used to play again.
        private static bool NewDay(string key) => PlayerPrefs.GetInt(key, -10) < Progress.Today;

        public static int Waiting => (CanCall ? 1 : 0) + (CanDuel ? 1 : 0);

        // ---- Higher or Lower

        public static int RightToday => NewDay(CallDay) ? 0 : PlayerPrefs.GetInt(CallRight, 0);
        public static bool CanCall => NewDay(CallDay) || (PlayerPrefs.GetInt(CallDay, -10) == Progress.Today && PlayerPrefs.GetInt(CallOver, 0) == 0);

        /// <summary>Make a call: a fair 50/50, never another 7. Returns the card, whether it was right and the coins just won (paid straight away).</summary>
        public static (Card card, bool right, int coins) Call(bool higher)
        {
            int had = RightToday;
            bool up = Rng.Next(2) == 0;
            var card = new Card(-1, (Rank)(up ? 8 + Rng.Next(7) : 2 + Rng.Next(5)), (Suit)Rng.Next(4));
            bool right = up == higher;
            int now = right ? had + 1 : had;
            PlayerPrefs.SetInt(CallDay, Progress.Today);
            PlayerPrefs.SetInt(CallRight, now);
            PlayerPrefs.SetInt(CallOver, !right || now >= CallPrizes.Length ? 1 : 0);
            int coins = right ? CallPrizes[now - 1] - (had > 0 ? CallPrizes[had - 1] : 0) : 0;
            if (coins > 0) Cosmetics.AddCoins(coins);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return (card, right, coins);
        }

        // ---- Quick Duel

        /// <summary>This duel pays coins (the first one today); later ones are just for fun.</summary>
        public static bool DuelForCoins { get; private set; }
        public static bool CanDuel => NewDay(DuelDay);
        public static int DuelStreak => PlayerPrefs.GetInt(DuelOpen, 0) == 1 ? 0 : PlayerPrefs.GetInt(DuelStreakKey, 0);
        public static int StreakBonus(int streak) => Mathf.Clamp((streak - 1) * DuelStreakStep, 0, DuelStreakMax);

        /// <summary>Sets up the duel as the next game: you and one easy computer player. Leaving part way uses up today's go.</summary>
        public static void StartDuel()
        {
            DuelForCoins = CanDuel;
            if (DuelForCoins)
            {
                PlayerPrefs.SetInt(DuelStreakKey, DuelStreak);
                PlayerPrefs.SetInt(DuelDay, Progress.Today);
                PlayerPrefs.SetInt(DuelOpen, 1);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
            GameLaunch.PlayerName = GameSettings.PlayerName;
            GameLaunch.BotCount = 1;
            GameLaunch.BotLevel = 0;
            GameLaunch.SwapMode = GameLaunch.Tutorial = GameLaunch.SpectateOnly = false;
            GameLaunch.Seed = 0;
            GameLaunch.Rules = new HouseRules { Duel = true, DuelHand = DuelHand };
            GameLaunch.Duel = true;
        }

        /// <summary>The duel ended: pays today's prize. Returns the coins won (0 when it was just for fun) and the win streak.</summary>
        public static (int coins, int bonus, int streak) FinishDuel(bool won)
        {
            if (!DuelForCoins) return (0, 0, DuelStreak);
            DuelForCoins = false;
            int streak = won ? PlayerPrefs.GetInt(DuelStreakKey, 0) + 1 : 0;
            int bonus = won ? StreakBonus(streak) : 0, coins = (won ? DuelWin : DuelLose) + bonus;
            PlayerPrefs.SetInt(DuelStreakKey, streak);
            PlayerPrefs.SetInt(DuelOpen, 0);
            Cosmetics.AddCoins(coins);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return (coins, bonus, streak);
        }

        /// <summary>Testing only: both games ready to play again.</summary>
        public static void ResetForTesting()
        {
            foreach (string k in new[] { CallDay, CallRight, CallOver, DuelDay, DuelStreakKey, DuelOpen }) PlayerPrefs.DeleteKey(k);
            Changed?.Invoke();
        }
    }
}
