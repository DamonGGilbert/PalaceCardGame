namespace Palace.Core
{
    // The adjustable rules. Each one answers a question in Docs/DESIGN.md.
    public sealed class HouseRules
    {
        public const int TableCards = 3;   // face-down and face-up cards per player
        public const int HandSize = 3;     // the school rule: cards kept in hand while the deck lasts

        // Cards kept in hand while the deck lasts (3 = the school rule).
        public int HandCards = HandSize;

        // Five Waves: face-down cards each (3 = the school rule).
        public int FaceDownCards = TableCards;

        // How many packs are shuffled together. 0 = automatic (two from SecondDeckFromPlayers players).
        public int DeckCount = 0;

        // Q1: from this many players a second 52-card deck is shuffled in.
        public int SecondDeckFromPlayers = 6;

        // Q2: a 10 (and an Ace used as a 10) can be played on any card.
        public bool TenPlayableOnAnything = true;

        // Q3: may a 10 / Ace-as-10 burn when the previous player called LOWER on a 7?
        public bool BurnAllowedOnLowerSeven = false;

        // An Ace stands for a value the player picks. true = it may equal the top card.
        public bool AceValueMayEqualTop = true;

        // Q24: does an 8 skip when only two are left? If so you go again, and play on your own 8.
        public bool EightSkipsWithTwoLeft = true;

        // Card powers. Switched off, the card plays as a plain card of its value.

        // A 2 can go on anything and resets the pile (anything can follow it).
        public bool TwoResets = true;

        // A 3 copies the card below, value and power: on an 8 it skips, on a Queen it reverses.
        public bool ThreeCopies = true;

        // A 7 makes the next player play HIGHER or LOWER than 7 (the player who played it chooses).
        public bool SevenHigherLower = true;

        // Each 8 skips the next player.
        public bool EightSkips = true;

        // About to be skipped and holding an 8? You may play it out of turn to pass the skip on.
        public bool EightCounters = true;

        // A 10 can go on anything and burns the pile; whoever burns goes again.
        public bool TenBurns = true;

        // A Queen reverses the direction of play.
        public bool QueenReverses = true;

        // An Ace takes any equal or higher value, with that card's power, or burns like a 10.
        public bool AceChoice = true;

        // Face-down runs: after playing a face-down card, the player may turn over another.
        public bool FaceDownRuns = true;

        // Q11 (your school rule): when you're on your face-up cards and can't play.
        public bool FaceUpPickUpTakesOne = true;

        // Pick up the pile instead of playing, while you still have cards in your hand.
        public bool PickUpByChoice = true;

        // Optional game mode "Swap before play" (not part of the school rules, off by default): after the deal.
        public bool SwapBeforePlay = false;

        // The daily quick duel: three face-down cards each plus DuelHand, no face-up cards and no deck.
        public bool Duel = false;

        // Quick duel: the cards each player holds at the start.
        public int DuelHand = 0;

        // Q20 (decided: on): four cards of the same rank in a row on top of the pile burn it.
        public bool FourOfAKindBurns = true;

        public int DecksFor(int playerCount)
        {
            int chosen = DeckCount > 0 ? DeckCount : (playerCount >= SecondDeckFromPlayers ? 2 : 1);
            int dealt = playerCount * (FaceDownCards + TableCards + System.Math.Max(1, HandCards)); // the deal must fit
            int needed = (dealt + 51) / 52;
            return System.Math.Max(chosen, needed);
        }
    }
}
