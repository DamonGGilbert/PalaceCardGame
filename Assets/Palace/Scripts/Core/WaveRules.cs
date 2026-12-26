using System;
using System.Collections.Generic;

namespace Palace.Core
{
    // Five Waves: five games in a row, each with its own players, card powers, face-down cards and twist. The same seed always gives the same five.
    public sealed class WaveRules
    {
        public const int Count = 5;

        // The powers a wave can switch off, in the order they're shown.
        public static readonly string[] Names = { "2 resets", "3 copies", "7 higher/lower", "8 skips", "10 burns", "Queen reverses", "Ace: any value", "Four of a kind" };

        // One of these in each wave of a run.
        public enum Twist { FourInHand, FiveInHand, SwapFirst, NoPassingSkips, StuckPickUps }
        public static readonly string[] TwistNames = { "4 cards in your hand", "5 cards in your hand", "Swap cards before you start", "8s can't be passed on", "Only pick up when you're stuck" };

        // Busier tables in the middle, then down to just you and the boss.
        private static readonly int[] FewestPlayers = { 4, 5, 6, 3, 2 }, MostPlayers = { 5, 6, 7, 5, 2 };
        private static readonly int[] Levels = { 0, 1, 1, 2, 2 }, SwitchedOff = { 1, 2, 2, 3, 3 };

        public bool Boss => Number == Count; // the last wave: one against one
        public int Number, Players, Level; // Number: 1 to 5. Level: 0 easy to 2 hard
        public HouseRules Rules;
        public Twist Extra;

        public static WaveRules Build(int seed, int number)
        {
            int i = Math.Min(Math.Max(number, 1), Count) - 1;
            var downs = new List<int> { 1, 1, 3, 5, 5 };
            var twists = new List<int> { 0, 1, 2, 3, 4 };
            var once = new Random(seed); // shuffled once for the whole run, so every run has all three sizes and all five twists
            Shuffle(downs, once);
            Shuffle(twists, once);
            var extra = (Twist)twists[i];
            var rules = new HouseRules { FaceDownCards = downs[i] };
            if (extra == Twist.FourInHand) rules.HandCards = 4;
            if (extra == Twist.FiveInHand) rules.HandCards = 5;
            if (extra == Twist.SwapFirst) rules.SwapBeforePlay = true;
            if (extra == Twist.NoPassingSkips) rules.EightCounters = false;
            if (extra == Twist.StuckPickUps) rules.PickUpByChoice = false;
            var rng = new Random(unchecked(seed * 31 + number * 7919));
            int players = rng.Next(FewestPlayers[i], MostPlayers[i] + 1);
            var order = new List<int>();
            for (int k = 0; k < Names.Length; k++) order.Add(k);
            Shuffle(order, rng);
            for (int k = 0, off = 0; k < order.Count && off < SwitchedOff[i]; k++)
            {
                if ((order[k] == 0 && !rules.TenBurns) || (order[k] == 4 && !rules.TwoResets)) continue; // one of the 2 and the 10 always works, so nobody gets stuck
                if (order[k] == 3 && extra == Twist.NoPassingSkips) continue; // that twist needs 8s that skip
                Set(rules, order[k], false);
                off++;
            }
            return new WaveRules { Number = i + 1, Players = players, Level = Levels[i], Rules = rules, Extra = extra };
        }

        public static bool IsOn(HouseRules r, int power) =>
            power == 0 ? r.TwoResets : power == 1 ? r.ThreeCopies : power == 2 ? r.SevenHigherLower : power == 3 ? r.EightSkips
            : power == 4 ? r.TenBurns : power == 5 ? r.QueenReverses : power == 6 ? r.AceChoice : r.FourOfAKindBurns;

        private static void Set(HouseRules r, int power, bool on)
        {
            switch (power)
            {
                case 0: r.TwoResets = on; break;
                case 1: r.ThreeCopies = on; break;
                case 2: r.SevenHigherLower = on; break;
                case 3: r.EightSkips = on; break;
                case 4: r.TenBurns = on; break;
                case 5: r.QueenReverses = on; break;
                case 6: r.AceChoice = on; break;
                default: r.FourOfAKindBurns = on; break;
            }
        }

        private static void Shuffle(List<int> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
