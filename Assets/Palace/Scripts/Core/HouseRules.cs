namespace Palace.Core
{
    /// <summary>
    /// The adjustable parts of the school rules. Every option here answers one of the
    /// open questions in Docs/DESIGN.md. The defaults are the proposed answers, and each
    /// can be changed in one place without touching the rules engine.
    /// </summary>
    public sealed class HouseRules
    {
        public const int TableCards = 3;   // face-down and face-up cards per player
        public const int HandSize = 3;     // the school rule: cards kept in hand while the deck lasts

        /// <summary>
        /// Game mode option: cards kept in hand while the deck lasts (3 = the school rule; 4 or 5 give
        /// more choice each turn). Dealt at the start and topped up after each play.
        /// </summary>
        public int HandCards = HandSize;

        /// <summary>
        /// Game mode option: how many 52-card decks are shuffled together. 0 = automatic (one, or two
        /// from <see cref="SecondDeckFromPlayers"/> players). More decks are added if the deal needs them.
        /// </summary>
        public int DeckCount = 0;

        /// <summary>Q1: from this many players a second 52-card deck is shuffled in.</summary>
        public int SecondDeckFromPlayers = 6;

        /// <summary>Q2: a 10 (and an Ace used as a 10) can be played on any card.</summary>
        public bool TenPlayableOnAnything = true;

        /// <summary>Q3: may a 10 / Ace-as-10 burn when the previous player called LOWER on a 7?</summary>
        public bool BurnAllowedOnLowerSeven = false;

        /// <summary>
        /// An Ace played as a high card stands for a value the player picks. true = the value may
        /// equal the top card (like the normal "equal or higher" rule); false = it must be strictly higher.
        /// </summary>
        public bool AceValueMayEqualTop = true;

        /// <summary>
        /// Q24: with only 2 players still in (a 1v1), does an 8 skip? Skipping the only other player means
        /// you go again (and must play on your own 8). Changed after play-testing: yes, by default.
        /// </summary>
        public bool EightSkipsWithTwoLeft = true;

        // ------------------------------------------------------------------ card powers
        // Each can be switched off in the House rules checklist; the card then plays as a plain card
        // of its value (a 2 is the lowest card, a 10 is just a 10, an Ace is just the highest card...).

        /// <summary>A 2 can go on anything and resets the pile (anything can follow it).</summary>
        public bool TwoResets = true;

        /// <summary>
        /// A 3 copies the card below it, value and power: a 3 on an 8 skips, on a Queen reverses, on a 7
        /// calls again. It goes on anything except a HIGHER 7. Played with other cards ("9 9 3") it counts
        /// as their rank, so it can complete four of a kind. On an empty pile it's just a 3.
        /// </summary>
        public bool ThreeCopies = true;

        /// <summary>A 7 makes the next player play HIGHER or LOWER than 7 (the player who played it chooses).</summary>
        public bool SevenHigherLower = true;

        /// <summary>Each 8 skips the next player.</summary>
        public bool EightSkips = true;

        /// <summary>
        /// 8s can be passed on: if an 8 is about to skip you and you have an 8, you may play it (out of turn) to pass
        /// the skip on. The skips add up and land on the players after you (their 8 plus yours skips the next two),
        /// and the next player can pass it on again. Or take the skip as normal.
        /// </summary>
        public bool EightCounters = true;

        /// <summary>A 10 can go on anything and burns the pile; whoever burns goes again.</summary>
        public bool TenBurns = true;

        /// <summary>A Queen reverses the direction of play.</summary>
        public bool QueenReverses = true;

        /// <summary>An Ace stands for any value the player picks (equal or higher) and has that card's power, or burns like a 10.</summary>
        public bool AceChoice = true;

        /// <summary>
        /// Face-down runs: after playing a face-down card, the player may turn over another. If it's the same
        /// rank (or a 3, which copies it) it's played too and they may keep going; if not, it goes into their
        /// hand and play passes on. The cards count as one play (two 8s skip two players).
        /// </summary>
        public bool FaceDownRuns = true;

        /// <summary>
        /// Q11 (your school rule): when you're on your face-up cards and can't play, you pick up the pile
        /// AND one face-up card of your choice goes into your hand with it. false = pile only.
        /// </summary>
        public bool FaceUpPickUpTakesOne = true;

        /// <summary>
        /// Pick up any time: on your turn, while you still have cards in your hand, you may pick up the pile
        /// instead of playing (to save your 2s and 10s, or to collect a pile of high cards). Play passes on as
        /// with any pick-up. Not from face-up or face-down cards.
        /// </summary>
        public bool PickUpByChoice = true;

        /// <summary>
        /// Optional game mode "Swap before play" (not part of the school rules, off by default): after the
        /// deal, everyone may swap any of their hand cards with their face-up cards, then presses Ready.
        /// Play starts once everyone is ready.
        /// </summary>
        public bool SwapBeforePlay = false;

        /// <summary>The daily quick duel: three face-down cards each plus DuelHand in hand, no face-up cards and no deck, on one plain starter card.</summary>
        public bool Duel = false;

        /// <summary>Quick duel: the cards each player holds at the start.</summary>
        public int DuelHand = 0;

        /// <summary>
        /// Q20 (decided: on): four cards of the same rank in a row on top of the pile burn it, whether they
        /// were played together or one after another by different players. The player who completes the
        /// four goes again, as with a 10.
        /// </summary>
        public bool FourOfAKindBurns = true;

        public int DecksFor(int playerCount)
        {
            int chosen = DeckCount > 0 ? DeckCount : (playerCount >= SecondDeckFromPlayers ? 2 : 1);
            int dealt = playerCount * (TableCards * 2 + System.Math.Max(1, HandCards)); // the deal must fit
            int needed = (dealt + 51) / 52;
            return System.Math.Max(chosen, needed);
        }
    }
}
