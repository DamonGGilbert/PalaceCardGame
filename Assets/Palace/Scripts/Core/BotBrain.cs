using System;
using System.Collections.Generic;
using System.Linq;

namespace Palace.Core
{
    public enum BotMoveType { PlayCards, PlayFaceDown, PickUp, DeclareSeven, ChooseAce, EndRun, DeclineSkip }

    // How well a computer player plays. The rules are the same at every level.
    public enum BotLevel { Easy = 0, Normal = 1, Hard = 2 }

    public struct BotMove
    {
        public BotMoveType Type;
        public PlaySource Source;
        public List<int> CardIds;
        public int Slot;
        public SevenCall Call;
        public bool Burn;
        public Rank AceValue;
    }

    // The computer players.
    public static class BotBrain
    {
        public static BotMove Decide(PalaceGame game, int player, Random rng) => Decide(game, player, rng, BotLevel.Normal);

        public static BotMove Decide(PalaceGame game, int player, Random rng, BotLevel level)
        {
            GameState s = game.State;

            if (s.Phase == GamePhase.AwaitingSevenCall)
                return new BotMove { Type = BotMoveType.DeclareSeven, Call = ChooseSevenCall(game, player, rng, level) };

            if (s.Phase == GamePhase.AwaitingAceChoice)
                return ChooseAce(game, player, rng, level);

            if (s.Phase == GamePhase.AwaitingSkipResponse)
            {
                // Pass an 8's skip on with every 8 we can play (more skips land on the others).
                PlayerState self = s.Players[player];
                var eights = self.ActiveSource == PlaySource.Hand
                    ? self.Hand.Where(c => c.Rank == Rank.Eight).ToList()
                    : self.FaceUp.Where(c => c.HasValue && c.Value.Rank == Rank.Eight).Select(c => c.Value).ToList();
                double chance = level == BotLevel.Hard ? 1.0 : level == BotLevel.Normal ? 0.85 : 0.25;
                if (eights.Count > 0 && rng.NextDouble() < chance)
                    return new BotMove { Type = BotMoveType.PlayCards, Source = self.ActiveSource, CardIds = eights.Select(c => c.Id).ToList() };
                // No 8: an Ace can pass it on too (as an 8), but it's usually worth more kept for a burn.
                var aces = self.ActiveSource == PlaySource.Hand
                    ? self.Hand.Where(c => c.Rank == Rank.Ace).ToList()
                    : self.FaceUp.Where(c => c.HasValue && c.Value.Rank == Rank.Ace).Select(c => c.Value).ToList();
                double aceChance = level == BotLevel.Hard ? 0.5 : level == BotLevel.Normal ? 0.4 : 0.0;
                if (eights.Count == 0 && aces.Count > 0 && game.Rules.AceChoice && rng.NextDouble() < aceChance)
                    return new BotMove { Type = BotMoveType.PlayCards, Source = self.ActiveSource, CardIds = new List<int> { aces[0].Id } };
                return new BotMove { Type = BotMoveType.DeclineSkip };
            }

            PlayerState me = s.Players[player];
            PlaySource source = me.ActiveSource;

            if (s.Phase == GamePhase.FaceDownRun && source != PlaySource.FaceDown)
            {
                // Carrying a run on (a matching card just drawn, or the face-up row): play every card of the same rank.
                var up = source == PlaySource.Hand ? new List<Card>(me.Hand) : me.FaceUp.Where(c => c.HasValue).Select(c => c.Value).ToList();

                var same = up.Where(c => c.Rank == s.RunRank).ToList();
                var extra = up.Where(c => c.Rank != s.RunRank && game.CarriesRun(c, s.RunRank)).ToList();
                if (level != BotLevel.Easy && game.Rules.FourOfAKindBurns && extra.Count > 0
                    && game.TopRunLength() + same.Count + extra.Count >= 4)
                    same.AddRange(extra);
                else if (extra.Count > 0 && same.Count + extra.Count == me.TotalCards) same.AddRange(extra); // their last card(s): play them and go out
                if (same.Count > 0) return new BotMove { Type = BotMoveType.PlayCards, Source = source, CardIds = same.Select(c => c.Id).ToList() };
                return new BotMove { Type = BotMoveType.EndRun };
            }

            if (s.Phase == GamePhase.FaceDownRun)
            {
                // Turn over another face-down card? Only a match (or a 3) is played; anything else goes into the hand.
                double chance = level == BotLevel.Easy ? 0.5 : level == BotLevel.Normal ? 0.2 : 0.05;
                if (game.MustTurnOver(player) || rng.NextDouble() < chance) // on face-down cards there's no stopping
                {
                    var down = Enumerable.Range(0, me.FaceDown.Length).Where(i => me.FaceDown[i].HasValue).ToList();
                    if (down.Count > 0) return new BotMove { Type = BotMoveType.PlayFaceDown, Slot = down[rng.Next(down.Count)] };
                }
                return new BotMove { Type = BotMoveType.EndRun };
            }

            if (source == PlaySource.FaceDown)
            {
                var slots = Enumerable.Range(0, me.FaceDown.Length).Where(i => me.FaceDown[i].HasValue).ToList();
                return new BotMove { Type = BotMoveType.PlayFaceDown, Slot = slots[rng.Next(slots.Count)] };
            }

            List<Card> available = source == PlaySource.Hand
                ? new List<Card>(me.Hand)
                : me.FaceUp.Where(c => c.HasValue).Select(c => c.Value).ToList();

            var legal = available.Where(c => game.CheckRank(c.Rank).Legal).ToList();
            if (legal.Count == 0) return new BotMove { Type = BotMoveType.PickUp, Slot = FaceUpToTake(game, me, level, rng) };

            var ranks = legal.Select(c => c.Rank).Distinct().OrderBy(r => Cost(game, r)).ToList();

            // If our cards (and any 3s) make four in a row on the pile, burn it and go again.
            if (level != BotLevel.Easy && game.Rules.FourOfAKindBurns)
            {
                var threes = game.Rules.ThreeCopies ? available.Where(c => c.Rank == Rank.Three).ToList() : new List<Card>();
                foreach (Rank r in ranks)
                {
                    bool copying = game.Rules.ThreeCopies && r == Rank.Three;
                    var set = copying ? threes : available.Where(c => c.Rank == r).Concat(threes).ToList();
                    if (copying ? RunAfterCopies(game, set.Count) >= 4 : RunAfter(game, r, set.Count) >= 4)
                        return new BotMove { Type = BotMoveType.PlayCards, Source = source, CardIds = set.Select(c => c.Id).ToList() };
                }
            }

            // Only people pick up when they could play; it felt random when the computers did it.

            Rank best;
            List<int> ids;
            switch (level)
            {
                case BotLevel.Easy:
                    // Plays like a beginner: mostly any legal card (best ones included, so they are gone when it needs them).
                    best = rng.NextDouble() < (s.TurnNumber > 200 ? 0.5 : 0.95) ? ranks[rng.Next(ranks.Count)] : ranks[0];
                    ids = available.Where(c => c.Rank == best).Select(c => c.Id).ToList();
                    if (ids.Count > 1 && rng.NextDouble() < 0.8) ids = ids.Take(1).ToList();
                    break;

                case BotLevel.Hard:
                    best = HardPick(game, player, ranks, rng);
                    ids = available.Where(c => c.Rank == best).Select(c => c.Id).ToList();
                    // Keep spare 2s, 3s, 10s and Aces for later; play every copy of anything else.
                    if (IsSpecial(game, best) && ids.Count > 1) ids = ids.Take(1).ToList();
                    break;

                default:
                    // Usually the cheapest legal rank, saving 2s, 10s and Aces.
                    best = rng.NextDouble() < 0.15 ? ranks[rng.Next(ranks.Count)] : ranks[0];
                    ids = available.Where(c => c.Rank == best).Select(c => c.Id).ToList();
                    if (ids.Count > 1 && rng.NextDouble() < 0.2) ids = ids.Take(1 + rng.Next(ids.Count - 1)).ToList();
                    break;
            }
            return new BotMove { Type = BotMoveType.PlayCards, Source = source, CardIds = ids };
        }

        public static CommandResult Execute(PalaceGame game, int player, BotMove move)
        {
            switch (move.Type)
            {
                case BotMoveType.PlayCards: return game.PlayCards(player, move.Source, move.CardIds);
                case BotMoveType.PlayFaceDown: return game.PlayFaceDown(player, move.Slot);
                case BotMoveType.PickUp: return game.PickUp(player, move.Slot);
                case BotMoveType.EndRun: return game.EndFaceDownRun(player);
                case BotMoveType.DeclineSkip: return game.DeclineSkip(player);
                case BotMoveType.DeclareSeven: return game.DeclareSeven(player, move.Call);
                default: return game.ChooseAce(player, move.Burn, move.AceValue);
            }
        }

        // swap before play

        // Swap-before-play mode: which hand cards to swap with which face-up slots.
        public static List<(int handCardId, int faceUpSlot)> DecideSwaps(PlayerState p, HouseRules rules, BotLevel level)
        {
            var swaps = new List<(int, int)>();
            if (level == BotLevel.Easy) return swaps; // beginners keep the cards they were dealt

            var hand = new List<Card>(p.Hand);
            var up = (Card?[])p.FaceUp.Clone();
            int Value(Card c) => SwapValue(rules, c.Rank);
            for (int guard = 0; guard < 6; guard++)
            {
                int bestHand = -1, worstSlot = -1;
                for (int i = 0; i < hand.Count; i++)
                    if (bestHand < 0 || Value(hand[i]) > Value(hand[bestHand])) bestHand = i;
                for (int k = 0; k < up.Length; k++)
                    if (up[k].HasValue && (worstSlot < 0 || Value(up[k].Value) < Value(up[worstSlot].Value))) worstSlot = k;
                if (bestHand < 0 || worstSlot < 0 || Value(hand[bestHand]) <= Value(up[worstSlot].Value)) break;

                swaps.Add((hand[bestHand].Id, worstSlot));
                Card h = hand[bestHand];
                hand[bestHand] = up[worstSlot].Value;
                up[worstSlot] = h;
            }
            return swaps;
        }

        // Picking up while on face-up cards (Q11): which face-up card goes into the hand with the pile.
        private static int FaceUpToTake(PalaceGame game, PlayerState me, BotLevel level, Random rng)
        {
            if (!game.PickUpNeedsFaceUpChoice(me.Index)) return -1;
            var slots = Enumerable.Range(0, me.FaceUp.Length).Where(k => me.FaceUp[k].HasValue).ToList();
            if (level == BotLevel.Easy) return slots[rng.Next(slots.Count)];
            return LowestFaceUp(game.Rules, me);
        }

        // The face-up card that is least worth keeping on the table.
        internal static int LowestFaceUp(HouseRules rules, PlayerState p) =>
            Enumerable.Range(0, p.FaceUp.Length).Where(k => p.FaceUp[k].HasValue).OrderBy(k => SwapValue(rules, p.FaceUp[k].Value.Rank)).First();

        // A 10 or a 2 is only worth having if its power is on.
        private static int SwapValue(HouseRules rules, Rank r) => r == Rank.Ten && rules.TenBurns ? 30 : r == Rank.Two && rules.TwoResets ? 29 : r == Rank.Ace ? 28 : (int)r;

        // How long the run of same-rank cards on top of the pile would be after playing 'count' cards of rank r.
        private static int RunAfter(PalaceGame game, Rank r, int count) =>
            count + (game.State.CopiedTopRank == r ? game.TopRunLength() : 0);

        // The same, when playing only 3s: they copy the top card, so they extend whatever run is there.
        private static int RunAfterCopies(PalaceGame game, int count) => count + game.TopRunLength();

        // Cards worth keeping for later: 2s, 3s, 10s and Aces, whichever still have their power.
        private static bool IsSpecial(PalaceGame game, Rank r) =>
            (r == Rank.Two && game.Rules.TwoResets) || (r == Rank.Three && game.Rules.ThreeCopies)
            || (r == Rank.Ten && game.Rules.TenBurns) || r == Rank.Ace;

        private static int Cost(PalaceGame game, Rank rank)
        {
            if (rank == Rank.Three && game.Rules.ThreeCopies) return 19;
            if (rank == Rank.Two && game.Rules.TwoResets) return 20;
            if (rank == Rank.Ten && game.Rules.TenBurns) return 21;
            if (rank == Rank.Ace) return 22;
            return (int)rank;
        }

        // A player with this few cards left is close to finishing.
        private static bool AboutToFinish(PlayerState p) => !p.IsFinished && p.TotalCards <= 3;

        // hard: which card

        private static Rank HardPick(PalaceGame game, int player, List<Rank> ranks, Random rng)
        {
            GameState s = game.State;
            var normal = ranks.Where(r => !IsSpecial(game, r)).ToList();

            // Very long games are usually two players swapping the same cards: play less predictably.
            if (rng.NextDouble() < (s.TurnNumber > 250 ? 0.35 : 0.04)) return ranks[rng.Next(ranks.Count)];

            if (normal.Count > 0)
            {
                PlayerState next = s.Players[game.NextActiveFrom(player)];
                int others = s.ActivePlayerCount - 1;

                // Someone about to go out next: skip them with an 8, or turn play away with a Queen.
                if (AboutToFinish(next) && others >= 2)
                {
                    if (normal.Contains(Rank.Eight) && game.Rules.EightSkips) return Rank.Eight;
                    if (normal.Contains(Rank.Queen) && game.Rules.QueenReverses && !AboutToFinish(s.Players[PreviousActive(game, player)])) return Rank.Queen;
                }

                // The next player is on face-up cards we can all see: play something none of them can beat.
                if (next.Hand.Count == 0 && next.FaceUpCount > 0
                    && next.FaceUp.All(c => !c.HasValue || !IsSpecial(game, c.Value.Rank)))
                {
                    int theirBest = next.FaceUp.Where(c => c.HasValue).Max(c => (int)c.Value.Rank);
                    foreach (Rank r in normal)
                        if ((int)r > theirBest && (r != Rank.Seven || !game.Rules.SevenHigherLower)) return r;
                }

                // Otherwise the cheapest normal card, but never leave three of a kind for someone to finish.
                if (game.Rules.FourOfAKindBurns)
                {
                    PlayerState me = s.Players[player];
                    var hand = me.ActiveSource == PlaySource.Hand ? me.Hand : me.FaceUp.Where(c => c.HasValue).Select(c => c.Value).ToList();
                    foreach (Rank r in normal)
                        if (RunAfter(game, r, hand.Count(c => c.Rank == r)) != 3) return r;
                }
                return normal[0];
            }

            // Only special cards can be played: burn a big pile (and go again), otherwise reset with a 2.
            if (ranks.Contains(Rank.Ten) && (s.Discard.Count >= 3 || !ranks.Contains(Rank.Two))) return Rank.Ten;
            if (ranks.Contains(Rank.Two)) return Rank.Two;
            if (ranks.Contains(Rank.Ten)) return Rank.Ten;
            return ranks[0];
        }

        private static int PreviousActive(PalaceGame game, int player)
        {
            GameState s = game.State;
            int n = s.Players.Count;
            for (int k = 1; k <= n; k++)
            {
                int j = (((player - s.Direction * k) % n) + n) % n;
                if (!s.Players[j].IsFinished) return j;
            }
            return player;
        }

        // aces

        private static BotMove ChooseAce(PalaceGame game, int player, Random rng, BotLevel level)
        {
            GameState s = game.State;
            List<Rank> values = s.PendingAceValues;
            bool burn;
            Rank value;

            switch (level)
            {
                // Every level makes the Ace as high as it can when it doesn't burn.
                case BotLevel.Easy:
                    burn = s.PendingAceBurnAllowed && (values.Count == 0 || rng.NextDouble() < 0.3);
                    value = values.Count > 0 ? values.Max() : Rank.Ace;
                    break;

                case BotLevel.Hard:
                {
                    // Burning whenever allowed wins the most games in testing (the pile is gone and you go again).
                    burn = s.PendingAceBurnAllowed;
                    value = AceValueFor(game, player, values);
                    break;
                }

                default:
                    // Usually burns (like most players would); otherwise as hard as possible for the next player.
                    burn = s.PendingAceBurnAllowed && (values.Count == 0 || s.Discard.Count >= 4 || rng.NextDouble() < 0.85);
                    value = AceValueFor(game, player, values);
                    break;
            }
            return new BotMove { Type = BotMoveType.ChooseAce, Burn = burn, AceValue = value };
        }

        // As high as possible, or if the next player is about to go out, skip them (8) or turn play away (Queen).
        private static Rank AceValueFor(PalaceGame game, int player, List<Rank> values)
        {
            if (values.Count == 0) return Rank.Ace;
            GameState s = game.State;
            if (AboutToFinish(s.Players[game.NextActiveFrom(player)]))
            {
                if (game.Rules.EightSkips && values.Contains(Rank.Eight)) return Rank.Eight;
                if (game.Rules.QueenReverses && values.Contains(Rank.Queen) && s.ActivePlayerCount > 2
                    && !AboutToFinish(s.Players[PreviousActive(game, player)])) return Rank.Queen;
            }
            return values.Max();
        }

        // sevens

        private static SevenCall ChooseSevenCall(PalaceGame game, int player, Random rng, BotLevel level)
        {
            if (level == BotLevel.Easy) return rng.NextDouble() < 0.5 ? SevenCall.Lower : SevenCall.Higher;

            PlayerState next = game.State.Players[game.NextActiveFrom(player)];

            // If the next player is down to face-up cards, aim the call at the side they can't play.
            double aim = level == BotLevel.Hard ? 0.9 : 0.75;
            if (next.Hand.Count == 0 && next.FaceUpCount > 0 && rng.NextDouble() < aim)
            {
                int high = next.FaceUp.Count(c => c.HasValue && Beats(game.Rules, c.Value.Rank, SevenCall.Higher));
                int low = next.FaceUp.Count(c => c.HasValue && Beats(game.Rules, c.Value.Rank, SevenCall.Lower));
                return high <= low ? SevenCall.Higher : SevenCall.Lower;
            }

            if (level == BotLevel.Hard && rng.NextDouble() < 0.9)
            {
                // Counts the cards nobody can see yet and picks the likelier side for the next player.
                int[] unseen = UnseenCounts(game, player);
                int higher = 0, lower = 0;
                for (int r = 3; r <= 14; r++)
                {
                    if (Beats(game.Rules, (Rank)r, SevenCall.Higher)) higher += unseen[r];
                    if (Beats(game.Rules, (Rank)r, SevenCall.Lower)) lower += unseen[r];
                }
                return lower <= higher ? SevenCall.Lower : SevenCall.Higher;
            }

            return rng.NextDouble() < 0.6 ? SevenCall.Lower : SevenCall.Higher;
        }

        // Can a card of this rank be played on a 7 with this call? (2s always can, so they're left out.)
        private static bool Beats(HouseRules rules, Rank r, SevenCall call)
        {
            if (r == Rank.Ace && rules.AceChoice) return true; // an Ace can stand for a low or a high value
            if (call == SevenCall.Higher) return (int)r > 7;
            return (int)r < 7 && r != Rank.Two;
        }

        private static int[] UnseenCounts(PalaceGame game, int player)
        {
            GameState s = game.State;
            var counts = new int[15];
            int decks = Math.Max(1, s.TotalCards / 52);
            for (int r = 2; r <= 14; r++) counts[r] = 4 * decks;
            foreach (var c in s.Players[player].Hand) counts[(int)c.Rank]--;
            foreach (var c in s.Discard) counts[(int)c.Rank]--;
            foreach (var p in s.Players)
                foreach (var c in p.FaceUp)
                    if (c.HasValue) counts[(int)c.Value.Rank]--;
            for (int r = 2; r <= 14; r++) counts[r] = Math.Max(0, counts[r]);
            return counts;
        }
    }
}
