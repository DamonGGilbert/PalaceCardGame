using System;
using System.Collections.Generic;
using System.Linq;

namespace Palace.Core
{
    // Card Sudoku: a 6 x 6 grid in boxes of 2 rows by 3 columns. Every row, column and box holds each number from 1 to 6 once.
    public sealed class CardSudoku
    {
        public const int Size = 6, Cells = Size * Size, BoxRows = 2, BoxColumns = 3, Clues = 15;

        private readonly int[] solution = new int[Cells], shown = new int[Cells];
        private readonly bool[] given = new bool[Cells];

        // The same seed always makes the same puzzle, so everyone gets the same one each day.
        public CardSudoku(int seed)
        {
            var rng = new Random(seed);
            Fill(0, solution, rng);
            Array.Copy(solution, shown, Cells);
            var order = Enumerable.Range(0, Cells).ToArray();
            for (int i = Cells - 1; i > 0; i--) { int j = rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            int left = Cells;
            foreach (int cell in order) // take numbers away for as long as it can still be worked out one step at a time
            {
                if (left <= Clues) break;
                shown[cell] = 0;
                if (WorksOut(shown)) left--;
                else shown[cell] = solution[cell];
            }
            for (int i = 0; i < Cells; i++) given[i] = shown[i] > 0;
        }

        public int At(int cell) => shown[cell];
        public bool IsGiven(int cell) => given[cell];
        public bool Done => shown.SequenceEqual(solution);
        public bool Full => shown.All(n => n > 0);
        public int Count(int number) => shown.Count(n => n == number);

        // Puts a number in a card (0 clears it).
        public bool Set(int cell, int number)
        {
            if (given[cell] || number < 0 || number > Size) return false;
            shown[cell] = number;
            return true;
        }

        // The same number is already in this card's row, column or box.
        public bool Clashes(int cell) => shown[cell] > 0 && Peers[cell].Any(p => shown[p] == shown[cell]);

        // Fills in one right number: puts a mistake right first, otherwise the easiest next card. Returns the card, or -1 if there's nothing to do.
        public int Hint()
        {
            int cell = -1;
            for (int i = 0; i < Cells && cell < 0; i++) if (shown[i] > 0 && shown[i] != solution[i]) cell = i;
            if (cell < 0) cell = NextStep(shown, out _);
            for (int i = 0; i < Cells && cell < 0; i++) if (shown[i] == 0) cell = i;
            if (cell >= 0) shown[cell] = solution[cell];
            return cell;
        }

        // The numbers so far, so a half-finished puzzle can be carried on later.
        public string Save() => string.Concat(shown);

        public void Load(string saved)
        {
            if (saved == null || saved.Length != Cells) return;
            for (int i = 0; i < Cells; i++) if (saved[i] >= '0' && saved[i] <= '6') Set(i, saved[i] - '0');
        }

        // How it's made and worked out

        private static bool Fill(int cell, int[] grid, Random rng)
        {
            if (cell == Cells) return true;
            foreach (int n in Enumerable.Range(1, Size).OrderBy(_ => rng.Next()).ToArray())
            {
                if (!Fits(grid, cell, n)) continue;
                grid[cell] = n;
                if (Fill(cell + 1, grid, rng)) return true;
                grid[cell] = 0;
            }
            return false;
        }

        private static bool Fits(int[] grid, int cell, int n)
        {
            foreach (int p in Peers[cell]) if (grid[p] == n) return false;
            return true;
        }

        private static bool WorksOut(int[] from)
        {
            var grid = (int[])from.Clone();
            while (true)
            {
                int cell = NextStep(grid, out int n);
                if (cell < 0) return grid.All(v => v > 0);
                grid[cell] = n;
            }
        }

        // A card only one number fits in, or the only place left for a number in a row, column or box.
        private static int NextStep(int[] grid, out int number)
        {
            for (int c = 0; c < Cells; c++)
            {
                if (grid[c] > 0) continue;
                int fits = 0, last = 0;
                for (int n = 1; n <= Size; n++) if (Fits(grid, c, n)) { fits++; last = n; }
                if (fits == 1) { number = last; return c; }
            }
            foreach (int[] group in Groups)
                for (int n = 1; n <= Size; n++)
                {
                    int places = 0, last = -1;
                    bool there = false;
                    foreach (int c in group)
                    {
                        if (grid[c] == n) there = true;
                        else if (grid[c] == 0 && Fits(grid, c, n)) { places++; last = c; }
                    }
                    if (!there && places == 1) { number = n; return last; }
                }
            number = 0;
            return -1;
        }

        private static int Box(int cell) => cell / Size / BoxRows * (Size / BoxColumns) + cell % Size / BoxColumns;

        private static readonly int[][] Groups = Enumerable.Range(0, Size).SelectMany(k => new[]
        {
            Enumerable.Range(0, Cells).Where(c => c / Size == k).ToArray(),
            Enumerable.Range(0, Cells).Where(c => c % Size == k).ToArray(),
            Enumerable.Range(0, Cells).Where(c => Box(c) == k).ToArray()
        }).ToArray();

        private static readonly int[][] Peers = Enumerable.Range(0, Cells)
            .Select(c => Enumerable.Range(0, Cells).Where(o => o != c && (o / Size == c / Size || o % Size == c % Size || Box(o) == Box(c))).ToArray()).ToArray();
    }
}
