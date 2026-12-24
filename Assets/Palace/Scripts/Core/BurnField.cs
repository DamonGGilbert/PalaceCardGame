using System;
using System.Collections.Generic;

namespace Palace.Core
{
    // Don't Get Burned: face-down cards, a few of them burn cards. Turn over every other card; a number says how many burn cards touch it.
    public sealed class BurnField
    {
        public const int Columns = 6, Rows = 4, Cells = Columns * Rows, BurnCards = 4;
        private const int LeaveAtLeast = 5; // the first card never does nearly all the work

        public enum Result { Playing, Cleared, Burned }

        private readonly Random rng;
        private readonly bool[] burn = new bool[Cells], open = new bool[Cells], mark = new bool[Cells];
        private bool dealt;

        public Result State { get; private set; }
        public int Hit { get; private set; } = -1; // the burn card that was turned over

        public BurnField(int seed) { rng = new Random(seed); }

        public bool IsBurn(int cell) => burn[cell];
        public bool IsOpen(int cell) => open[cell];
        public bool IsMarked(int cell) => mark[cell];
        public int Marks { get { int n = 0; foreach (bool m in mark) if (m) n++; return n; } }
        public int SafeLeft { get { int n = Cells - BurnCards; foreach (bool o in open) if (o) n--; return n; } }
        public int Number(int cell) => CountIn(burn, Around[cell]);

        // Turns a card over, and everything round it while nothing there touches a burn card. Returns the cards turned, nearest first.
        public List<int> Turn(int cell)
        {
            var turned = new List<int>();
            if (State != Result.Playing || open[cell] || mark[cell]) return turned;
            if (!dealt) Deal(cell);
            if (burn[cell])
            {
                State = Result.Burned;
                Hit = cell;
                turned.Add(cell);
                return turned;
            }
            Spread(cell, open, turned);
            foreach (int c in turned) mark[c] = false;
            if (SafeLeft == 0) State = Result.Cleared;
            return turned;
        }

        // Marks a card as a burn card (it can't be turned by accident), or takes the mark off.
        public bool ToggleMark(int cell)
        {
            if (State != Result.Playing || open[cell]) return false;
            mark[cell] = !mark[cell];
            return true;
        }

        // A card that can be proved safe from what is showing, or -1 (before the first card, or when the table is over).
        public int SafeCard()
        {
            if (State != Result.Playing || !dealt) return -1;
            ulong safe = CannotBurn();
            if (safe == 0) return -1;
            var found = new List<int>();
            for (int i = 0; i < Cells; i++) if ((safe >> i & 1) != 0) found.Add(i);
            int pick = found[rng.Next(found.Count)];
            mark[pick] = false; // a wrong mark would stop it being turned
            return pick;
        }

        // Deals the burn cards away from the first card, and only keeps a table that can be cleared without ever guessing.
        private void Deal(int first)
        {
            dealt = true;
            var places = new List<int>();
            for (int i = 0; i < Cells; i++) if (i != first && (Around[first] >> i & 1) == 0) places.Add(i);
            do
            {
                Array.Clear(burn, 0, Cells);
                for (int i = 0; i < BurnCards; i++)
                {
                    int j = rng.Next(i, places.Count);
                    (places[i], places[j]) = (places[j], places[i]);
                    burn[places[i]] = true;
                }
                Tries++;
            }
            while (!NeedsNoGuess(first));
        }

        public int Tries { get; private set; }

        private bool NeedsNoGuess(int first)
        {
            var seen = new bool[Cells];
            Spread(first, seen, null);
            if (Cells - BurnCards - CountIn(seen, ~0UL) < LeaveAtLeast) return false;
            while (true)
            {
                int left = Cells - BurnCards - CountIn(seen, ~0UL);
                if (left == 0) return true;
                ulong safe = Proved(seen);
                if (safe == 0) return false;
                for (int i = 0; i < Cells; i++) if ((safe >> i & 1) != 0 && !seen[i]) Spread(i, seen, null);
            }
        }

        private void Spread(int cell, bool[] shown, List<int> turned)
        {
            var next = new Queue<int>();
            shown[cell] = true;
            next.Enqueue(cell);
            while (next.Count > 0)
            {
                int c = next.Dequeue();
                turned?.Add(c);
                if (Number(c) > 0) continue;
                for (int i = 0; i < Cells; i++)
                    if ((Around[c] >> i & 1) != 0 && !shown[i]) { shown[i] = true; next.Enqueue(i); }
            }
        }

        // Every hidden card that can't be a burn card: tries each way the burn cards could lie that fits the numbers showing.
        private ulong CannotBurn()
        {
            ulong hidden = 0, edge = 0;
            for (int i = 0; i < Cells; i++) if (!open[i]) hidden |= 1UL << i;
            var near = new List<ulong>();
            var need = new List<int>();
            for (int i = 0; i < Cells; i++)
            {
                if (!open[i] || (Around[i] & hidden) == 0) continue;
                near.Add(Around[i] & hidden);
                need.Add(Number(i));
                edge |= Around[i] & hidden;
            }
            var cells = new List<int>(); // the cards beside a number, neighbours one after another so a wrong start is dropped early
            foreach (ulong group in near) for (int i = 0; i < Cells; i++) if ((group >> i & 1) != 0 && !cells.Contains(i)) cells.Add(i);
            ulong inside = hidden & ~edge, could = 0; // could: the cards that are a burn card in at least one way

            void Try(int at, ulong burns, ulong decided, int used)
            {
                if (could == hidden) return;
                for (int g = 0; g < near.Count; g++)
                {
                    int have = Bits(near[g] & burns);
                    if (have > need[g] || have + Bits(near[g] & ~decided) < need[g]) return;
                }
                if (at == cells.Count)
                {
                    int rest = BurnCards - used;
                    if (rest > Bits(inside)) return;
                    could |= burns;
                    if (rest > 0) could |= inside;
                    return;
                }
                ulong bit = 1UL << cells[at];
                if (used < BurnCards) Try(at + 1, burns | bit, decided | bit, used + 1);
                Try(at + 1, burns, decided | bit, used);
            }
            Try(0, 0, 0, 0);
            return hidden & ~could;
        }

        // The hidden cards a person could show to be safe, by comparing the numbers with each other and with how many burn cards there are.
        private ulong Proved(bool[] shown)
        {
            ulong hidden = 0;
            for (int i = 0; i < Cells; i++) if (!shown[i]) hidden |= 1UL << i;
            var facts = new List<(ulong cards, int burns)> { (hidden, BurnCards) }; // "this many of these cards are burn cards"
            for (int i = 0; i < Cells; i++)
                if (shown[i] && (Around[i] & hidden) != 0) Learn(facts, Around[i] & hidden, Number(i));
            ulong safe = 0;
            for (int a = 0; a < facts.Count && facts.Count < 600; a++)
            {
                if (facts[a].burns == 0) safe |= facts[a].cards;
                for (int b = 0; b < a; b++)
                {
                    // one group inside another: the rest of the bigger group holds the rest of its burn cards
                    if ((facts[a].cards & ~facts[b].cards) == 0) Learn(facts, facts[b].cards & ~facts[a].cards, facts[b].burns - facts[a].burns);
                    else if ((facts[b].cards & ~facts[a].cards) == 0) Learn(facts, facts[a].cards & ~facts[b].cards, facts[a].burns - facts[b].burns);
                    else
                    {
                        // overlapping groups: if one needs every card it doesn't share, the shared cards are settled too
                        ulong onlyA = facts[a].cards & ~facts[b].cards, onlyB = facts[b].cards & ~facts[a].cards;
                        if (facts[a].burns - facts[b].burns == Bits(onlyA)) { Learn(facts, onlyA, Bits(onlyA)); Learn(facts, onlyB, 0); }
                        else if (facts[b].burns - facts[a].burns == Bits(onlyB)) { Learn(facts, onlyB, Bits(onlyB)); Learn(facts, onlyA, 0); }
                    }
                }
            }
            foreach (var f in facts) if (f.burns == 0) safe |= f.cards;
            return safe;
        }

        private static void Learn(List<(ulong cards, int burns)> facts, ulong cards, int burns)
        {
            if (cards == 0) return;
            foreach (var f in facts) if (f.cards == cards) return;
            facts.Add((cards, burns));
        }

        private static int Bits(ulong v) { int n = 0; for (; v != 0; v &= v - 1) n++; return n; }
        private static int CountIn(bool[] of, ulong where) { int n = 0; for (int i = 0; i < Cells; i++) if (of[i] && (where >> i & 1) != 0) n++; return n; }

        // The cards touching each card, corners included.
        private static readonly ulong[] Around = MakeAround();
        private static ulong[] MakeAround()
        {
            var all = new ulong[Cells];
            for (int i = 0; i < Cells; i++)
                for (int j = 0; j < Cells; j++)
                    if (i != j && Math.Abs(i % Columns - j % Columns) <= 1 && Math.Abs(i / Columns - j / Columns) <= 1) all[i] |= 1UL << j;
            return all;
        }
    }
}
