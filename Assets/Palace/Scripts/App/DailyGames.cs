using System;
using Palace.Core;
using UnityEngine;

namespace Palace
{
    // The daily mini-games: Higher or Lower (call a 7, up to 3 in a row), the Quick Duel (a very short 1v1), Don't Get Burnt (find the burn cards) and Card Sudoku.
    public static class DailyGames
    {
        // Higher or Lower: the total won for 1, 2 and 3 right in a row.
        public static readonly int[] CallPrizes = { 100, 200, 300 };
        public const int DuelWin = 250, DuelLose = 10, DuelStreakStep = 10, DuelStreakMax = 50, DuelHand = 2;

        private const string CallDay = "palace.hilo.day", CallRight = "palace.hilo.right", CallOver = "palace.hilo.over",
            DuelDay = "palace.duel.day", DuelStreakKey = "palace.duel.streak", DuelOpen = "palace.duel.open", FieldDay = "palace.field.day",
            SudokuDay = "palace.sudoku.day", SudokuSaveDay = "palace.sudoku.saveday", SudokuSave = "palace.sudoku.save", SudokuLeft = "palace.sudoku.hints";

        // Don't Get Burnt and Card Sudoku are switched off: players weren't keen. true brings both back.
        public static readonly bool Puzzles = false;

        private static readonly System.Random Rng = new System.Random();
        public static event Action Changed;

        // A clock moved backwards counts as "already played", so it can't be used to play again.
        private static bool NewDay(string key) => PlayerPrefs.GetInt(key, -10) < Progress.Today;

        public static int Waiting => (CanCall ? 1 : 0) + (CanDuel ? 1 : 0) + (Puzzles && CanFieldPay ? 1 : 0) + (Puzzles && CanSudokuPay ? 1 : 0) + (WaveRun.CanPlay ? 1 : 0);

        // Higher or Lower

        public static int RightToday => NewDay(CallDay) ? 0 : PlayerPrefs.GetInt(CallRight, 0);
        public static bool CanCall => NewDay(CallDay) || (PlayerPrefs.GetInt(CallDay, -10) == Progress.Today && PlayerPrefs.GetInt(CallOver, 0) == 0);

        // Make a call: a fair 50/50, never another 7. Returns the card, whether it was right and the coins just won (paid straight away).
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

        // Quick Duel

        // This duel pays coins (the first one today); later ones are just for fun.
        public static bool DuelForCoins { get; private set; }
        public static bool CanDuel => NewDay(DuelDay);
        public static int DuelStreak => PlayerPrefs.GetInt(DuelOpen, 0) == 1 ? 0 : PlayerPrefs.GetInt(DuelStreakKey, 0);
        public static int StreakBonus(int streak) => Mathf.Clamp((streak - 1) * DuelStreakStep, 0, DuelStreakMax);

        // Sets up the duel as the next game: you and one easy computer player. Leaving part way uses up today's go.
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

        // The duel ended: pays today's prize. Returns the coins won (0 when it was just for fun) and the win streak.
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

        // Don't Get Burnt: the first table cleared each day pays; there's no cost for getting burned and no limit on tries.
        public const int FieldPrize = 500;
        public static bool CanFieldPay => NewDay(FieldDay);

        // A table was cleared: pays today's prize if it hasn't been won yet. Returns the coins won.
        public static int ClearedField() => PayOnce(FieldDay, Progress.Today, FieldPrize);

        private static int PayOnce(string key, int day, int prize)
        {
            if (PlayerPrefs.GetInt(key, -10) >= day) return 0;
            PlayerPrefs.SetInt(key, day);
            Cosmetics.AddCoins(prize);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return prize;
        }

        // Card Sudoku: one puzzle a day pays when it's finished; more can be played for fun.
        public const int SudokuPrize = 100, SudokuHints = 3;
        public static bool CanSudokuPay => NewDay(SudokuDay);

        // day = the day the puzzle belongs to: one finished just after midnight pays for its own day and leaves the new day's prize.
        public static int FinishSudoku(int day) => PayOnce(SudokuDay, day, SudokuPrize);

        // Today's puzzle as it was left: its numbers (null if not started) and the hints left.
        public static (string numbers, int hints) SavedSudoku => PlayerPrefs.GetInt(SudokuSaveDay, -10) == Progress.Today
            ? (PlayerPrefs.GetString(SudokuSave, null), PlayerPrefs.GetInt(SudokuLeft, SudokuHints)) : (null, SudokuHints);

        public static void SaveSudoku(int day, string numbers, int hints)
        {
            PlayerPrefs.SetInt(SudokuSaveDay, day);
            PlayerPrefs.SetString(SudokuSave, numbers);
            PlayerPrefs.SetInt(SudokuLeft, hints);
            PlayerPrefs.Save();
        }

        // Testing only: all the games ready to play again.
        public static void ResetForTesting()
        {
            foreach (string k in new[] { CallDay, CallRight, CallOver, DuelDay, DuelStreakKey, DuelOpen, FieldDay, SudokuDay, SudokuSaveDay, SudokuSave, SudokuLeft }) PlayerPrefs.DeleteKey(k);
            Changed?.Invoke();
        }
    }
}
