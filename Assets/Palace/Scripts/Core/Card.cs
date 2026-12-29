using System;

namespace Palace.Core
{
    public enum Suit
    {
        Clubs = 0,
        Diamonds = 1,
        Hearts = 2,
        Spades = 3
    }

    // The number is the playing strength, so "higher or equal" is a plain comparison.
    public enum Rank
    {
        Two = 2,
        Three = 3,
        Four = 4,
        Five = 5,
        Six = 6,
        Seven = 7,
        Eight = 8,
        Nine = 9,
        Ten = 10,
        Jack = 11,
        Queen = 12,
        King = 13,
        Ace = 14
    }

    // One playing card. No Unity types, so the rules can be tested on their own.
    public readonly struct Card : IEquatable<Card>
    {
        public readonly int Id;
        public readonly Rank Rank;
        public readonly Suit Suit;

        public Card(int id, Rank rank, Suit suit)
        {
            Id = id;
            Rank = rank;
            Suit = suit;
        }

        public bool IsRed => Suit == Suit.Hearts || Suit == Suit.Diamonds;

        public bool IsCourt => Rank == Rank.Jack || Rank == Rank.Queen || Rank == Rank.King;

        public string RankLabel => RankToLabel(Rank);

        public static string RankToLabel(Rank rank)
        {
            switch (rank)
            {
                case Rank.Jack: return "J";
                case Rank.Queen: return "Q";
                case Rank.King: return "K";
                case Rank.Ace: return "A";
                default: return ((int)rank).ToString();
            }
        }

        public static char SuitToSymbol(Suit suit)
        {
            switch (suit)
            {
                case Suit.Clubs: return '♣';
                case Suit.Diamonds: return '♦';
                case Suit.Hearts: return '♥';
                default: return '♠';
            }
        }

        public bool Equals(Card other) => Id == other.Id;
        public override bool Equals(object obj) => obj is Card other && Equals(other);
        public override int GetHashCode() => Id;
        public override string ToString() => RankLabel + SuitToSymbol(Suit);
    }
}
