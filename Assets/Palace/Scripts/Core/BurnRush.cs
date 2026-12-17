using System.Collections.Generic;

namespace Palace.Core
{
    // Burn Rush, the daily 60-second solo game: play cards onto the pile, then burn it for points. One shuffled deck after another, so the cards never run out.
    public sealed class BurnRush
    {
        public const float Seconds = 60f, ComboSeconds = 8f, SweepPenalty = 3f;
        public const int HandSize = 5, MaxCombo = 5, PointsPerCard = 10, ExtraTens = 2;

        // What one tap did.
        public struct Move
        {
            public bool Ok, FourOfAKind;
            public List<Card> Burned;   // null unless the pile burned
            public int Points, Combo;
        }

        public readonly Card[] Hand = new Card[HandSize];
        public readonly List<Card> Pile = new List<Card>();
        private readonly List<int> values = new List<int>(); // what each pile card counts as (a 3 counts as the card below it)
        private readonly List<Card> deck = new List<Card>();
        private uint random;
        private int nextId;

        public float Left { get; private set; } = Seconds;
        public float ComboLeft { get; private set; }
        public int Score { get; private set; }
        public int Combo { get; private set; }               // 0 = no burn within the last few seconds
        public int Burns { get; private set; }
        public int BiggestPile { get; private set; }
        public int CardsPlayed { get; private set; }
        public bool Calling { get; private set; }            // a 7 is waiting for HIGHER or LOWER
        public SevenCall Seven { get; private set; } = SevenCall.None;
        public bool Over => Left <= 0f;

        // The same seed always gives the same cards in the same order, on every kind of phone or PC.
        public BurnRush(int seed)
        {
            random = (uint)seed * 2654435761u ^ 0x9E3779B9u;
            if (random == 0) random = 1;
            for (int i = 0; i < HandSize; i++) Hand[i] = Draw();
            // The first card on the pile is a plain one, so nobody starts with a burn or a question.
            int first = deck.FindLastIndex(c => c.Rank >= Rank.Four && c.Rank <= Rank.Nine && c.Rank != Rank.Seven);
            Pile.Add(deck[first]);
            values.Add((int)deck[first].Rank);
            deck.RemoveAt(first);
        }

        private int Next(int n)
        {
            random ^= random << 13;
            random ^= random >> 17;
            random ^= random << 5;
            return (int)(random % (uint)n);
        }

        private Card Draw()
        {
            if (deck.Count == 0)
            {
                for (int s = 0; s < 4; s++)
                    for (int r = 2; r <= 14; r++) deck.Add(new Card(nextId++, (Rank)r, (Suit)s));
                for (int i = 0; i < ExtraTens; i++) deck.Add(new Card(nextId++, Rank.Ten, (Suit)Next(4)));
                for (int i = deck.Count - 1; i > 0; i--)
                {
                    int j = Next(i + 1);
                    (deck[i], deck[j]) = (deck[j], deck[i]);
                }
            }
            Card c = deck[deck.Count - 1];
            deck.RemoveAt(deck.Count - 1);
            return c;
        }

        // What the next card has to match or beat (0 = anything goes).
        public int Top => values.Count == 0 || values[values.Count - 1] == 2 ? 0 : values[values.Count - 1];

        public static bool Burns10(Rank r) => r == Rank.Ten || r == Rank.Ace; // an Ace is played as a 10 here

        public bool CanPlay(int slot)
        {
            if (Over) return false;
            Rank r = Hand[slot].Rank;
            if (Calling) return r == Rank.Seven || r == Rank.Three; // another 7 (or a copy of it) can still go on top
            if (Top == 7 && Seven == SevenCall.Lower) return (int)r < 7;
            if (Top == 7 && Seven == SevenCall.Higher) return (int)r > 7;
            return r == Rank.Two || r == Rank.Three || Burns10(r) || (int)r >= Top;
        }

        // No card fits: the pile has to be swept away.
        public bool Stuck
        {
            get
            {
                if (Over || Calling) return false;
                for (int i = 0; i < HandSize; i++) if (CanPlay(i)) return false;
                return true;
            }
        }

        public Move Play(int slot)
        {
            if (slot < 0 || slot >= HandSize || !CanPlay(slot)) return new Move();
            Card card = Hand[slot];
            Hand[slot] = Draw();
            CardsPlayed++;
            int value = card.Rank == Rank.Three && values.Count > 0 ? values[values.Count - 1] : (int)card.Rank;
            Pile.Add(card);
            values.Add(value);
            Seven = SevenCall.None;

            int same = 0;
            for (int i = values.Count - 1; i >= 0 && values[i] == value; i--) same++;
            bool four = same >= 4;
            Calling = value == 7 && !four;
            var move = new Move { Ok = true };
            if (!four && !Burns10(card.Rank)) return move;

            Combo = ComboLeft > 0f && Combo < MaxCombo ? Combo + 1 : ComboLeft > 0f ? MaxCombo : 1;
            ComboLeft = ComboSeconds;
            move.FourOfAKind = four;
            move.Burned = new List<Card>(Pile);
            move.Combo = Combo;
            move.Points = Pile.Count * PointsPerCard * (four ? 2 : 1) * Combo;
            Score += move.Points;
            Burns++;
            if (Pile.Count > BiggestPile) BiggestPile = Pile.Count;
            Clear();
            return move;
        }

        public void Call(bool higher)
        {
            if (!Calling) return;
            Calling = false;
            Seven = higher ? SevenCall.Higher : SevenCall.Lower;
        }

        // Stuck: the pile goes for no points, and a few seconds go with it. Returns the cards that were swept away.
        public List<Card> Sweep()
        {
            var gone = new List<Card>(Pile);
            if (!Stuck) { gone.Clear(); return gone; }
            Clear();
            Tick(SweepPenalty);
            return gone;
        }

        private void Clear()
        {
            Pile.Clear();
            values.Clear();
            Calling = false;
            Seven = SevenCall.None;
        }

        // Time passes.
        public void Tick(float seconds)
        {
            Left = Left > seconds ? Left - seconds : 0f;
            ComboLeft = ComboLeft > seconds ? ComboLeft - seconds : 0f;
            if (ComboLeft <= 0f) Combo = 0;
        }

        // Finished early.
        public void Stop() => Left = 0f;

        // A sensible next tap (test games): the lowest card that fits, saving the burns until the pile is big enough or the combo is running out. -1 = call the 7.
        public int Suggest(int burnAt)
        {
            if (Calling) return -1;
            int best = -1, burn = -1;
            for (int i = 0; i < HandSize; i++)
            {
                if (!CanPlay(i)) continue;
                Rank r = Hand[i].Rank;
                if (Burns10(r)) { burn = i; continue; }
                if (best < 0 || Order(r) < Order(Hand[best].Rank)) best = i;
            }
            bool now = burn >= 0 && (best < 0 || Pile.Count >= burnAt || (Pile.Count > 1 && ComboLeft > 0f && ComboLeft < 2f));
            return now ? burn : best;
        }

        private static int Order(Rank r) => r == Rank.Two ? 20 : r == Rank.Three ? 16 : (int)r; // 2s and 3s are kept for when they're needed

        // The call that leaves more cards to play.
        public bool SuggestHigher()
        {
            int up = 0, down = 0;
            foreach (var c in Hand) { if ((int)c.Rank > 7) up++; else if ((int)c.Rank < 7) down++; }
            return up >= down;
        }
    }
}
