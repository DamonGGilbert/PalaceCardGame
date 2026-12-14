using System.Collections.Generic;

namespace Palace.Core
{
    public enum PlaySource { Hand, FaceUp, FaceDown }

    public enum SevenCall { None, Higher, Lower }

    public enum GamePhase
    {
        Playing,
        AwaitingSevenCall,   // a 7 was just played; that player must call HIGHER or LOWER
        AwaitingAceChoice,   // an Ace was just played; that player chooses "high" or "burn"
        GameOver,
        Swapping,            // optional "swap before play": everyone swaps hand / face-up cards, then presses Ready
        FaceDownRun,         // a run: the player may carry on with matching face-up cards or turn over face-down ones
        AwaitingSkipResponse // an 8 is about to skip PendingPlayer, who may pass it on with 8s of their own (house rule)
    }

    public sealed class PlayerState
    {
        public readonly int Index;
        public readonly string Name;
        public readonly bool IsBot;

        public readonly List<Card> Hand = new List<Card>();
        public readonly Card?[] FaceUp = new Card?[HouseRules.TableCards];
        public readonly Card?[] FaceDown = new Card?[HouseRules.TableCards];

        /// <summary>1 = first to finish. 0 = still playing.</summary>
        public int FinishPosition;

        /// <summary>Swap-before-play mode: this player has finished swapping.</summary>
        public bool SwapReady;

        public PlayerState(int index, string name, bool isBot)
        {
            Index = index;
            Name = name;
            IsBot = isBot;
        }

        public bool IsFinished => FinishPosition > 0;
        public int FaceUpCount => CountSlots(FaceUp);
        public int FaceDownCount => CountSlots(FaceDown);
        public int TotalCards => Hand.Count + FaceUpCount + FaceDownCount;

        /// <summary>Where this player must play from: hand first, then face-up, then face-down.</summary>
        public PlaySource ActiveSource
        {
            get
            {
                if (Hand.Count > 0) return PlaySource.Hand;
                if (FaceUpCount > 0) return PlaySource.FaceUp;
                return PlaySource.FaceDown;
            }
        }

        private static int CountSlots(Card?[] slots)
        {
            int n = 0;
            foreach (var c in slots) if (c.HasValue) n++;
            return n;
        }
    }

    /// <summary>
    /// Everything about a game in progress. Plain data: the engine (PalaceGame) is the only
    /// thing that changes it, which keeps the rules in one place.
    /// </summary>
    public sealed class GameState
    {
        public readonly List<PlayerState> Players = new List<PlayerState>();
        public readonly List<Card> DrawPile = new List<Card>();
        public readonly List<Card> Discard = new List<Card>();
        public readonly List<int> FinishOrder = new List<int>();

        public int TotalCards;
        public int BurnedCount;
        public int Current;
        public int Direction = 1;              // +1 clockwise, -1 anticlockwise
        public SevenCall ActiveSeven = SevenCall.None;
        public GamePhase Phase = GamePhase.Playing;
        public int TurnNumber;

        // Pending choice details (only meaningful in the Awaiting* phases)
        public int PendingPlayer = -1;
        public int PendingCount;

        // Ace played as a high card stands for a chosen value (e.g. "this Ace counts as a Queen").
        public Rank? AceValue;
        public readonly List<Rank> PendingAceValues = new List<Rank>();
        public bool PendingAceBurnAllowed;

        /// <summary>Runs: the rank being run (a 3 or an Ace matches it too). Only meaningful in FaceDownRun.</summary>
        public Rank RunRank;

        /// <summary>Runs: a face-down card has been turned over in this run, so the player can't stop now (they keep turning
        /// cards over until one doesn't match).</summary>
        public bool RunTurnedOver;

        /// <summary>
        /// Passing an 8 on (AwaitingSkipResponse): who the skips count from, and whether they've been passed on
        /// already (then they skip the players after the passer, never the passer). PendingCount holds the skips.
        /// </summary>
        public int SkipFrom = -1;
        public bool SkipPassedOn;

        /// <summary>
        /// Skips land one player at a time, and anyone about to be skipped may pass it on. SkipPos is the player the
        /// next skip counts on from (the last one skipped, or SkipFrom); PendingCount is how many skips are still to land.
        /// </summary>
        public int SkipPos = -1;

        /// <summary>Players who chose to take the skip in this chain (they aren't asked again if it comes round).</summary>
        public readonly HashSet<int> SkipDeclined = new HashSet<int>();

        /// <summary>The 3s-copy rule is on (set from the rules when the game is made).</summary>
        public bool ThreesCopy;

        /// <summary>The card actually on top of the pile.</summary>
        public Rank? TopRank => Discard.Count > 0 ? Discard[Discard.Count - 1].Rank : (Rank?)null;

        /// <summary>
        /// Aces on the pile that were played in a set with other cards (J J A): like a 3, each counts as the card
        /// below it. Card ids. Cleared with the pile.
        /// </summary>
        public readonly HashSet<int> WildAces = new HashSet<int>();

        /// <summary>The rank the card at this pile position counts as: a 3 (or an Ace played in a set) copies the card below it.</summary>
        public Rank CountsAs(int index)
        {
            while (index > 0 && ((ThreesCopy && Discard[index].Rank == Rank.Three) || WildAces.Contains(Discard[index].Id))) index--;
            return Discard[index].Rank;
        }

        /// <summary>The rank the top of the pile counts as (3s copy what's under them; a 3 on its own is a 3).</summary>
        public Rank? CopiedTopRank => Discard.Count > 0 ? CountsAs(Discard.Count - 1) : (Rank?)null;

        /// <summary>The value the next card must match or beat (3s copy; an Ace counts as its chosen value).</summary>
        public Rank? EffectiveTopRank => CopiedTopRank == Rank.Ace && AceValue.HasValue ? AceValue : CopiedTopRank;

        public int ActivePlayerCount
        {
            get
            {
                int n = 0;
                foreach (var p in Players) if (!p.IsFinished) n++;
                return n;
            }
        }

        /// <summary>The player who must act now (the chooser during a pending choice).</summary>
        public int ActingPlayer => Phase == GamePhase.AwaitingSevenCall || Phase == GamePhase.AwaitingAceChoice || Phase == GamePhase.FaceDownRun
                                   || Phase == GamePhase.AwaitingSkipResponse
            ? PendingPlayer
            : Current;
    }
}
