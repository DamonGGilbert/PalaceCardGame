using System;
using System.Collections.Generic;
using System.Linq;

namespace Palace.Core
{
    public struct PlayCheck
    {
        public bool Legal;
        public string Reason;

        public static PlayCheck Ok => new PlayCheck { Legal = true };
        public static PlayCheck No(string reason) => new PlayCheck { Legal = false, Reason = reason };
    }

    /// <summary>
    /// THE RULES ENGINE. The single place where the school rules live.
    ///
    /// Every player action is a command (PlayCards, PlayFaceDown, PickUp, DeclareSeven,
    /// ChooseAce). The engine checks it, changes the GameState and returns a list of
    /// GameEvents describing what happened, which the Unity side animates. Nothing here
    /// knows about Unity, so it can be unit-tested and later run on a multiplayer host.
    /// </summary>
    public sealed class PalaceGame
    {
        public GameState State { get; }
        public HouseRules Rules { get; }
        public IReadOnlyList<GameEvent> StartEvents => startEvents;

        private readonly Random rng;
        private readonly List<GameEvent> startEvents = new List<GameEvent>();

        public PalaceGame(GameState state, HouseRules rules, int seed)
        {
            State = state;
            Rules = rules ?? new HouseRules();
            State.ThreesCopy = Rules.ThreeCopies;
            rng = new Random(seed);
        }

        // ==================================================================
        // Setting up
        // ==================================================================

        public static PalaceGame Create(IReadOnlyList<string> names, IReadOnlyList<bool> isBot, HouseRules rules, int seed)
            => Create(names, isBot, rules, seed, null, -1);

        /// <summary>
        /// A game with a stacked deck (used by the guided first game). <paramref name="dealOrder"/> lists
        /// the ranks of the cards in the order they come off the deck: the deal first (face-down round,
        /// face-up round, then hands, one card to each player in turn), then the draws. The rest of the
        /// deck is shuffled as normal. The rules are exactly the same as any other game.
        /// </summary>
        public static PalaceGame Create(IReadOnlyList<string> names, IReadOnlyList<bool> isBot, HouseRules rules, int seed,
            IReadOnlyList<Rank> dealOrder, int firstPlayer)
        {
            int n = names.Count;
            if (n < 2 || n > 10) throw new ArgumentException("Palace needs 2-10 players.");

            rules = rules ?? new HouseRules();
            var state = new GameState();
            for (int i = 0; i < n; i++) state.Players.Add(new PlayerState(i, names[i], isBot[i]));

            var game = new PalaceGame(state, rules, seed);

            int id = 0;
            int decks = rules.DecksFor(n);
            for (int d = 0; d < decks; d++)
                for (int s = 0; s < 4; s++)
                    for (int r = 2; r <= 14; r++)
                        state.DrawPile.Add(new Card(id++, (Rank)r, (Suit)s));
            state.TotalCards = id;
            game.Shuffle(state.DrawPile);
            if (dealOrder != null) game.Stack(dealOrder);

            // Deal like at a real table: a round of face-down, a round of face-up, then hands.
            for (int slot = 0; slot < HouseRules.TableCards; slot++)
                foreach (var p in state.Players) p.FaceDown[slot] = game.DrawTop();
            for (int slot = 0; slot < HouseRules.TableCards && !rules.Duel; slot++)
                foreach (var p in state.Players) p.FaceUp[slot] = game.DrawTop();
            for (int k = 0; k < (rules.Duel ? rules.DuelHand : rules.HandCards); k++)
                foreach (var p in state.Players) p.Hand.Add(game.DrawTop());

            if (rules.Duel)
            {
                int starter = state.DrawPile.FindLastIndex(c => c.Rank == Rank.Four || c.Rank == Rank.Five || c.Rank == Rank.Six); // a plain low card to play on
                state.Discard.Add(state.DrawPile[starter]);
                state.DrawPile.Clear();
                state.TotalCards = 1 + state.Players.Sum(p => p.TotalCards);
            }

            state.Current = firstPlayer >= 0 && firstPlayer < n ? firstPlayer : game.rng.Next(n); // Q6: random first player
            game.startEvents.Add(new GameEvent { Type = GameEventType.GameStarted });
            if (rules.SwapBeforePlay) state.Phase = GamePhase.Swapping; // the first turn starts when everyone is ready
            else game.startEvents.Add(new GameEvent { Type = GameEventType.TurnChanged, Player = state.Current });
            return game;
        }

        private void Shuffle(List<Card> cards)
        {
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (cards[i], cards[j]) = (cards[j], cards[i]);
            }
        }

        /// <summary>Moves cards of the given ranks to the top of the deck, first rank drawn first.</summary>
        private void Stack(IReadOnlyList<Rank> order)
        {
            var pile = State.DrawPile;
            var top = new List<Card>();
            foreach (Rank r in order)
            {
                int i = pile.FindIndex(c => c.Rank == r);
                if (i < 0) continue; // no more of that rank: the next card is a random one
                top.Add(pile[i]);
                pile.RemoveAt(i);
            }
            for (int i = top.Count - 1; i >= 0; i--) pile.Add(top[i]); // drawn from the end
        }

        private Card DrawTop()
        {
            var pile = State.DrawPile;
            Card c = pile[pile.Count - 1];
            pile.RemoveAt(pile.Count - 1);
            return c;
        }

        // ==================================================================
        // Questions the UI and bots can ask
        // ==================================================================

        /// <summary>Is a card of this rank playable on the current pile? Includes a reason if not.</summary>
        public PlayCheck CheckRank(Rank rank)
        {
            if (rank == Rank.Two && Rules.TwoResets)                       // 2 goes on anything but a HIGHER 7 (it isn't higher)
                return ActiveSeven == SevenCall.Higher ? PlayCheck.No("Must be HIGHER than 7") : PlayCheck.Ok;
            if (rank == Rank.Three && Rules.ThreeCopies)                    // 3 copies: anything but a HIGHER 7
                return ActiveSeven == SevenCall.Higher ? PlayCheck.No("Must be HIGHER than 7") : PlayCheck.Ok;
            if (rank == Rank.Ten && Rules.TenBurns) return CheckBurn();
            if (rank == Rank.Ace && Rules.AceChoice)
            {
                if (AceValueOptions().Count > 0 || AceBurnLegal) return PlayCheck.Ok;
                return CheckValue(14);
            }
            return CheckValue((int)rank);
        }

        public bool AceBurnLegal => Rules.AceChoice && Rules.TenBurns && CheckBurn().Legal;

        /// <summary>A 3 played as a copy of the card below it (rather than as a plain 3).</summary>
        private bool IsCopy(Card c) => Rules.ThreeCopies && c.Rank == Rank.Three;

        /// <summary>
        /// The values an Ace could stand for right now: equal to or higher than the card on the
        /// pile (never lower). On a HIGHER 7 that means 8+, and on a LOWER 7 the Ace can be a
        /// low card, 2-6. 10 is never offered because "Ace as 10" means burn.
        /// </summary>
        public List<Rank> AceValueOptions()
        {
            var options = new List<Rank>();
            Rank? top = State.EffectiveTopRank;
            for (int r = 2; r <= 14; r++)
            {
                if (r == 10) continue;
                if (!CheckValue(r).Legal) continue;
                if (!Rules.AceValueMayEqualTop && top.HasValue && top != Rank.Two && r == (int)top.Value) continue;
                options.Add((Rank)r);
            }
            return options;
        }

        /// <summary>The 7 restriction currently in force (only while that 7, or an Ace played as a 7, is on top).</summary>
        public SevenCall ActiveSeven => State.EffectiveTopRank == Rank.Seven ? State.ActiveSeven : SevenCall.None;

        public bool HasLegalPlay(int player)
        {
            PlayerState p = State.Players[player];
            switch (p.ActiveSource)
            {
                case PlaySource.Hand:
                    foreach (var c in p.Hand) if (CheckRank(c.Rank).Legal) return true;
                    return false;
                case PlaySource.FaceUp:
                    foreach (var c in p.FaceUp) if (c.HasValue && CheckRank(c.Value.Rank).Legal) return true;
                    return false;
                default:
                    return true; // turning over a face-down card is always allowed
            }
        }

        /// <summary>True when the player has no legal card and must collect the pile.</summary>
        public bool MustPickUp(int player)
        {
            return State.Phase == GamePhase.Playing && State.Current == player
                   && State.Players[player].ActiveSource != PlaySource.FaceDown
                   && !HasLegalPlay(player);
        }

        /// <summary>Who would play after this player in the current direction.</summary>
        public int NextActiveFrom(int player)
        {
            int n = State.Players.Count;
            for (int k = 1; k <= n; k++)
            {
                int j = Mod(player + State.Direction * k, n);
                if (!State.Players[j].IsFinished) return j;
            }
            return player;
        }

        /// <summary>Short description of what the next card must be, e.g. "9 or higher".</summary>
        public string Requirement()
        {
            SevenCall seven = ActiveSeven;
            if (seven == SevenCall.Higher) return "HIGHER than 7";
            if (seven == SevenCall.Lower) return "LOWER than 7";
            Rank? top = State.EffectiveTopRank;
            if (!top.HasValue || top == Rank.Two) return "any card";
            return Card.RankToLabel(top.Value) + " or higher";
        }

        private PlayCheck CheckValue(int value)
        {
            SevenCall seven = ActiveSeven;
            if (seven == SevenCall.Higher)
                return value > 7 ? PlayCheck.Ok : PlayCheck.No("Must be HIGHER than 7");
            if (seven == SevenCall.Lower)
                return value < 7 ? PlayCheck.Ok : PlayCheck.No("Must be LOWER than 7");

            Rank? top = State.EffectiveTopRank;
            if (!top.HasValue || value >= (int)top.Value) return PlayCheck.Ok;
            return PlayCheck.No("Needs " + Card.RankToLabel(top.Value) + " or higher");
        }

        private PlayCheck CheckBurn()
        {
            if (!Rules.TenPlayableOnAnything) return CheckValue(10);
            if (ActiveSeven == SevenCall.Lower && !Rules.BurnAllowedOnLowerSeven)
                return PlayCheck.No("Must be LOWER than 7");
            return PlayCheck.Ok;
        }

        // ==================================================================
        // Commands
        // ==================================================================

        /// <summary>
        /// Play one or more cards of the same rank from the hand or the face-up cards. 3s join any set and copy it
        /// ("9 9 3" is three 9s), and so does an Ace played with other cards ("J J A" is three Jacks).
        /// During a run, face-up cards that carry it on (same rank, a 3 or an Ace) are played this way too.
        /// </summary>
        public CommandResult PlayCards(int player, PlaySource source, IReadOnlyList<int> cardIds)
        {
            if (State.Phase == GamePhase.AwaitingSkipResponse) return PassSkipOn(player, source, cardIds); // 8s played to pass a skip on
            bool inRun = State.Phase == GamePhase.FaceDownRun;
            if (inRun && player != State.PendingPlayer) return CommandResult.Fail("It isn't your turn");
            if (!inRun && State.Phase != GamePhase.Playing) return CommandResult.Fail("Waiting for a choice to be made");
            if (!inRun && player != State.Current) return CommandResult.Fail("It isn't your turn");
            if (!inRun) State.RunTurnedOver = false; // a fresh play from the hand or face-up row
            if (source == PlaySource.FaceDown) return CommandResult.Fail("Face-down cards are turned over one at a time");
            if (cardIds == null || cardIds.Count == 0) return CommandResult.Fail("Select a card first");

            PlayerState p = State.Players[player];
            if (source != p.ActiveSource)
                return CommandResult.Fail(p.ActiveSource == PlaySource.Hand ? "Play the cards in your hand first"
                    : inRun ? "Turn over a face-down card, or end your turn" : "You have no face-up cards left");

            var cards = new List<Card>();
            var slots = new List<int>();
            foreach (int id in cardIds)
            {
                bool found = false;
                if (source == PlaySource.Hand)
                {
                    foreach (var c in p.Hand)
                        if (c.Id == id && !cards.Contains(c)) { cards.Add(c); found = true; break; }
                }
                else
                {
                    for (int s = 0; s < p.FaceUp.Length; s++)
                        if (p.FaceUp[s].HasValue && p.FaceUp[s].Value.Id == id && !slots.Contains(s))
                        { cards.Add(p.FaceUp[s].Value); slots.Add(s); found = true; break; }
                }
                if (!found) return CommandResult.Fail("That card isn't available");
            }

            // Split into the cards that set the rank and the "copies" (3s, and Aces played with other cards),
            // which go on top of them on the pile, so they copy them.
            bool anyPlain = cards.Exists(c => !IsCopy(c) && !IsWildAceCandidate(c));
            var main = new List<Card>();
            var copies = new List<Card>();
            var mainSlots = new List<int>();
            var copySlots = new List<int>();
            for (int i = 0; i < cards.Count; i++)
            {
                Card c = cards[i];
                bool copy = inRun
                    ? c.Rank != State.RunRank && (IsCopy(c) || IsWildAceCandidate(c))
                    : IsCopy(c) || (anyPlain && IsWildAceCandidate(c));
                (copy ? copies : main).Add(c);
                if (source == PlaySource.FaceUp) (copy ? copySlots : mainSlots).Add(slots[i]);
            }

            if (inRun)
            {
                foreach (var c in main)
                    if (c.Rank != State.RunRank)
                        return CommandResult.Fail("Only cards that carry the run on: " + Card.RankToLabel(State.RunRank) + ", a 3 or an Ace");
                return ContinueRunWith(player, p, source, main, copies, mainSlots, copySlots);
            }

            Rank rank = main.Count > 0 ? main[0].Rank : Rank.Three;
            foreach (var c in main)
                if (c.Rank != rank)
                    return CommandResult.Fail(Rules.ThreeCopies || Rules.AceChoice ? "Cards played together must be the same rank (3s and Aces can join any)" : "Multiple cards must all be the same rank");

            PlayCheck check = CheckRank(rank);
            if (!check.Legal) return CommandResult.Fail(check.Reason);
            List<Rank> aceValues = AceValueOptions();
            bool aceBurn = AceBurnLegal;

            // Only 3s: they copy whatever is on the pile now (on an empty pile they're plain 3s).
            bool copyOnly = main.Count == 0;
            Rank counts = copyOnly ? (State.CopiedTopRank ?? Rank.Three) : rank;

            if (source == PlaySource.Hand) foreach (var c in cards) p.Hand.Remove(c);
            else foreach (int s in slots) p.FaceUp[s] = null;
            var ordered = new List<Card>(main);
            ordered.AddRange(copies);
            State.Discard.AddRange(ordered);
            foreach (var c in copies) if (c.Rank == Rank.Ace) State.WildAces.Add(c.Id);
            if (!(copyOnly && counts == Rank.Ace)) State.AceValue = null; // a 3 on an Ace keeps the Ace's value

            var result = new CommandResult { Ok = true };
            var orderedSlots = new List<int>(mainSlots);
            orderedSlots.AddRange(copySlots);
            result.Events.Add(new GameEvent
            {
                Type = GameEventType.CardsPlayed, Player = player, Source = source,
                Cards = ordered, Slots = orderedSlots
            });

            // Runs: emptying the hand (deck gone) or the face-up row lets the player carry on with the next
            // cards in the same go: matching face-up cards, or face-down cards turned over (see TryStartRun).
            runAfterChoice = false;
            if (TryStartRun(result, p, player, source, counts, cards.Count, copyOnly, aceValues, aceBurn))
                return result;
            Resolve(result, player, counts, cards.Count, aceValues, aceBurn, copyOnly);
            return result;
        }

        /// <summary>An Ace that would join a set as a copy (the Ace's power is on).</summary>
        private bool IsWildAceCandidate(Card c) => Rules.AceChoice && c.Rank == Rank.Ace;

        /// <summary>
        /// A run carried on with hand cards (a match just drawn from the deck) or face-up cards (after the hand
        /// ran out). Hand cards are drawn back up straight away, so another match can keep it going.
        /// </summary>
        private CommandResult ContinueRunWith(int player, PlayerState p, PlaySource source, List<Card> main, List<Card> copies, List<int> mainSlots, List<int> copySlots)
        {
            if (source == PlaySource.Hand)
            {
                foreach (var c in main) p.Hand.Remove(c);
                foreach (var c in copies) p.Hand.Remove(c);
            }
            else
            {
                foreach (int s in mainSlots) p.FaceUp[s] = null;
                foreach (int s in copySlots) p.FaceUp[s] = null;
            }
            var ordered = new List<Card>(main);
            ordered.AddRange(copies);
            State.Discard.AddRange(ordered);
            foreach (var c in copies) if (c.Rank == Rank.Ace) State.WildAces.Add(c.Id);
            State.PendingCount += ordered.Count;
            if (main.Count > 0) runCopyOnly = false;

            var result = new CommandResult { Ok = true };
            var orderedSlots = new List<int>(mainSlots);
            orderedSlots.AddRange(copySlots);
            result.Events.Add(new GameEvent
            {
                Type = GameEventType.CardsPlayed, Player = player, Source = source,
                Cards = ordered, Slots = orderedSlots
            });
            bool four = Rules.FourOfAKindBurns && TopRunLength() >= 4;
            if (!four && source == PlaySource.Hand) OfferDrawnAce(Replenish(result, player), State.RunRank); // draw back up: another match (or an Ace) carries on
            if (four || !CanContinueRun(p, State.RunRank)) return FinishRun(result, player);
            return result; // still their go: more cards, or stop
        }

        /// <summary>
        /// Can this player carry a run of this rank on? Only once their hand is empty and the deck is gone: then
        /// with a face-up card of the same rank (or 3s / Aces, but only if they'd make four of a kind, so the
        /// game doesn't stop to ask every time a 3 or an Ace is in the row), or, with no face-up cards left, by
        /// turning over a face-down card.
        /// </summary>
        public bool CanContinueRun(PlayerState p, Rank rank)
        {
            if (!Rules.FaceDownRuns) return false;
            if (p.Hand.Count > 0) return p.Hand.Exists(c => c.Rank == rank || (c.Id == offeredAceId)); // the card just drawn matches, or an Ace / 3 just picked up (the player chooses)
            if (State.DrawPile.Count > 0) return false;
            if (p.FaceUpCount > 0)
            {
                var up = new List<Card>();
                foreach (var c in p.FaceUp) if (c.HasValue) up.Add(c.Value);
                return HasRunCard(up, rank);
            }
            return p.FaceDownCount > 0;
        }

        /// <summary>A card of the same rank, or 3s / Aces only if they'd make four of a kind.</summary>
        private bool HasRunCard(List<Card> cards, Rank rank)
        {
            int copies = 0;
            foreach (var c in cards)
            {
                if (c.Rank == rank) return true;
                if (CarriesRun(c, rank)) copies++;
            }
            return copies > 0 && Rules.FourOfAKindBurns && TopRunLength() + copies >= 4;
        }

        /// <summary>Would this card carry a run of this rank on (same rank, a 3, or an Ace)?</summary>
        public bool CarriesRun(Card c, Rank rank) => c.Rank == rank || IsCopy(c) || IsWildAceCandidate(c);

        /// <summary>Turn over one face-down card. Played if legal, otherwise the pile is collected with it.</summary>
        public CommandResult PlayFaceDown(int player, int slot)
        {
            bool inRun = State.Phase == GamePhase.FaceDownRun;
            if (inRun && player != State.PendingPlayer) return CommandResult.Fail("It isn't your turn");
            if (!inRun && State.Phase != GamePhase.Playing) return CommandResult.Fail("Waiting for a choice to be made");
            if (!inRun && player != State.Current) return CommandResult.Fail("It isn't your turn");
            PlayerState p = State.Players[player];
            if (p.ActiveSource != PlaySource.FaceDown) return CommandResult.Fail("Play your other cards first");
            State.RunTurnedOver = true; // a face-down card has been turned over in this run
            if (slot < 0 || slot >= p.FaceDown.Length || !p.FaceDown[slot].HasValue) return CommandResult.Fail("No card there");

            Card card = p.FaceDown[slot].Value;
            p.FaceDown[slot] = null;

            var result = new CommandResult { Ok = true };
            result.Events.Add(new GameEvent
            {
                Type = GameEventType.FaceDownRevealed, Player = player, Source = PlaySource.FaceDown,
                Cards = new List<Card> { card }, Slots = new List<int> { slot }
            });
            if (inRun) return ContinueRun(result, player, card, slot);

            PlayCheck check = CheckRank(card.Rank);
            List<Rank> aceValues = AceValueOptions();
            bool aceBurn = AceBurnLegal;
            bool copyOnly = IsCopy(card) && State.Discard.Count > 0;
            State.Discard.Add(card);

            if (check.Legal)
            {
                result.Events.Add(new GameEvent
                {
                    Type = GameEventType.CardsPlayed, Player = player, Source = PlaySource.FaceDown,
                    Cards = new List<Card> { card }, Slots = new List<int> { slot }
                });
                Rank counts = State.CopiedTopRank.Value;
                if (!(copyOnly && counts == Rank.Ace)) State.AceValue = null;

                // Face-down run: the player may turn over another card of the same rank before anything happens.
                runAfterChoice = false;
                if (TryStartRun(result, p, player, PlaySource.FaceDown, counts, 1, copyOnly, aceValues, aceBurn)) return result;
                Resolve(result, player, counts, 1, aceValues, aceBurn, copyOnly);
            }
            else
            {
                // Illegal: the revealed card goes into the hand along with the whole pile.
                Collect(result, player);
                SetTurn(result, NextActiveFrom(player));
            }
            return result;
        }

        /// <summary>Face-down run: stop turning cards over. What was played so far counts as one play.</summary>
        /// <summary>
        /// A run on face-down cards can't be stopped: once a player is turning over their face-down cards they keep
        /// going until one doesn't match (it goes into the hand), four of a kind burns, or they run out. (An Ace or a 3
        /// just picked up waits in the hand, so they can still choose to keep it, which ends the run.)
        /// </summary>
        public bool MustTurnOver(int player)
        {
            if (State.Phase != GamePhase.FaceDownRun || player != State.PendingPlayer) return false;
            PlayerState p = State.Players[player];
            return p.ActiveSource == PlaySource.FaceDown && p.FaceDownCount > 0;
        }

        public CommandResult EndFaceDownRun(int player)
        {
            if (State.Phase != GamePhase.FaceDownRun || player != State.PendingPlayer)
                return CommandResult.Fail("There's nothing to finish");
            if (MustTurnOver(player)) return CommandResult.Fail("Turn over a face-down card");
            return FinishRun(new CommandResult { Ok = true }, player);
        }

        /// <summary>
        /// Start a face-down run if the player is now on their face-down cards (and the play doesn't burn the
        /// pile straight away). What's been played waits until the run ends, then counts as one play.
        /// </summary>
        private bool TryStartRun(CommandResult result, PlayerState p, int player, PlaySource source, Rank counts, int played, bool copyOnly, List<Rank> aceValues, bool aceBurn)
        {
            bool burnsNow = (counts == Rank.Ten && Rules.TenBurns) || (Rules.FourOfAKindBurns && TopRunLength() >= 4);
            if (burnsNow || !Rules.FaceDownRuns) return false;
            // From the hand: draw back up first, so a matching card straight off the deck can carry the run on.
            // (Only a card just drawn starts a run from the hand: one you chose to keep back doesn't.)
            List<Card> drawn = source == PlaySource.Hand && State.DrawPile.Count > 0 ? Replenish(result, player) : null;
            if (source == PlaySource.Hand && p.Hand.Count > 0)
            {
                // A drawn card of the same value carries it on. A drawn Ace: the player is asked whether to play it for the
                // run or keep hold of it (a drawn 3 stays in the hand for later).
                OfferDrawnAce(drawn, counts);
                if (drawn == null || !drawn.Exists(c => c.Rank == counts || c.Id == offeredAceId)) return false;
            }
            else if (!CanContinueRun(p, counts)) return false;
            if (source == PlaySource.FaceUp && p.FaceUpCount > 0) return false;                      // matching face-up cards could have gone down together
            if (NeedsChoice(counts, aceValues, copyOnly))
            {
                // A 7 or an Ace: the player decides first (higher / lower, or the Ace's value), then the run
                // starts (see DeclareSeven / ChooseAce), so the question never comes after the run.
                runAfterChoice = true;
                return false;
            }
            runChoiceMade = false;
            State.Phase = GamePhase.FaceDownRun;
            State.PendingPlayer = player;
            State.PendingCount = played;
            State.RunRank = counts;
            runCopyOnly = copyOnly;
            State.PendingAceValues.Clear();
            State.PendingAceValues.AddRange(aceValues);
            State.PendingAceBurnAllowed = aceBurn;
            return true;
        }

        private bool runCopyOnly; // host only: the run so far is only 3s copying the card below (e.g. an Ace's value)
        private int offeredAceId = -1; // host only: an Ace (or a face-down 3) picked up during this run, which the player may play for the run or keep

        /// <summary>An Ace just drawn during a run of another rank: offered to the player (play it for the run, or keep it).</summary>
        private void OfferDrawnAce(List<Card> drawn, Rank runRank)
        {
            offeredAceId = -1;
            if (drawn == null || runRank == Rank.Ace) return;
            int i = drawn.FindIndex(c => IsWildAceCandidate(c));
            if (i >= 0) offeredAceId = drawn[i].Id;
        }

        private bool runAfterChoice; // host only: a 7 / Ace was played onto face-down cards; once it's decided, a run may start
        private bool runChoiceMade;  // host only: this run's 7 call / Ace value was already decided, so ending it asks nothing

        /// <summary>Would this play stop to ask the player something (a 7's higher / lower, an Ace's value)?</summary>
        private bool NeedsChoice(Rank counts, List<Rank> aceValues, bool copyOnly) =>
            (counts == Rank.Seven && Rules.SevenHigherLower)
            || (counts == Rank.Ace && Rules.AceChoice && !copyOnly && aceValues.Count > 0)
            || (counts == Rank.Ace && copyOnly && State.AceValue == Rank.Seven && Rules.SevenHigherLower);

        /// <summary>After a 7 call / Ace choice on face-down cards: start the run (the decision already stands).</summary>
        private bool StartRunAfterChoice(int player, Rank rank, int count)
        {
            PlayerState p = State.Players[player];
            if (!CanContinueRun(p, rank)) return false;
            State.Phase = GamePhase.FaceDownRun;
            State.PendingPlayer = player;
            State.PendingCount = count;
            State.RunRank = rank;
            runCopyOnly = false;
            runChoiceMade = true;
            State.PendingAceValues.Clear();
            return true;
        }

        private CommandResult ContinueRun(CommandResult result, int player, Card card, int slot)
        {
            PlayerState p = State.Players[player];
            bool matches = CarriesRun(card, State.RunRank);
            // An Ace or a 3 turned over in a run of another rank may be worth more kept (an Ace can burn, a 3 copies), so
            // the player always chooses, even with their last card: it goes into the hand and the run stays open (play it to
            // keep going, or END TURN to keep it). The game never plays it for them.
            bool offerable = (card.Rank == Rank.Ace && State.RunRank != Rank.Ace) || (IsCopy(card) && State.RunRank != Rank.Three);
            if (matches && offerable)
            {
                p.Hand.Add(card);
                offeredAceId = card.Id;
                result.Events.Add(new GameEvent
                {
                    Type = GameEventType.FaceDownTaken, Player = player, Source = PlaySource.FaceDown,
                    Cards = new List<Card> { card }, Slots = new List<int> { slot }
                });
                return result; // still their go
            }
            if (!matches)
            {
                // Not part of the run: it goes into the hand, and the run so far is played as it stands.
                p.Hand.Add(card);
                result.Events.Add(new GameEvent
                {
                    Type = GameEventType.FaceDownTaken, Player = player, Source = PlaySource.FaceDown,
                    Cards = new List<Card> { card }, Slots = new List<int> { slot }
                });
                return FinishRun(result, player);
            }

            State.Discard.Add(card);
            if (card.Rank == Rank.Ace && State.RunRank != Rank.Ace && IsWildAceCandidate(card)) State.WildAces.Add(card.Id); // an Ace joins the run as a copy
            State.PendingCount++;
            if (card.Rank == State.RunRank) runCopyOnly = false;
            result.Events.Add(new GameEvent
            {
                Type = GameEventType.CardsPlayed, Player = player, Source = PlaySource.FaceDown,
                Cards = new List<Card> { card }, Slots = new List<int> { slot }
            });
            bool four = Rules.FourOfAKindBurns && TopRunLength() >= 4;
            if (four || !CanContinueRun(p, State.RunRank)) return FinishRun(result, player);
            return result; // still their go: another card, or stop
        }

        private CommandResult FinishRun(CommandResult result, int player)
        {
            offeredAceId = -1;
            State.RunTurnedOver = false;
            State.Phase = GamePhase.Playing;
            State.PendingPlayer = -1;
            if (runChoiceMade)
            {
                // The 7's call / the Ace's value was chosen before the run, so it stands: just check for four of
                // a kind, then play passes on.
                runChoiceMade = false;
                Replenish(result, player);
                CheckFinished(result, player);
                if (CheckGameOver(result)) return result;
                if (Rules.FourOfAKindBurns && TopRunLength() >= 4) ApplyEffects(result, player, State.RunRank, State.PendingCount, true);
                else if (State.RunRank == Rank.Ace && State.AceValue.HasValue && State.AceValue != Rank.Seven)
                    ApplyAceValue(result, player, State.AceValue.Value, State.PendingCount); // the whole run has the power (two Aces as 8s skip two)
                else SetTurn(result, NextActiveFrom(player));
                return result;
            }
            var aceValues = new List<Rank>(State.PendingAceValues);
            bool aceBurn = State.PendingAceBurnAllowed;
            State.PendingAceValues.Clear();
            Resolve(result, player, State.RunRank, State.PendingCount, aceValues, aceBurn, runCopyOnly);
            return result;
        }

        /// <summary>
        /// Pick up any time (house rule): on your turn, while you still have cards in your hand, you may take
        /// the pile instead of playing.
        /// </summary>
        public bool CanPickUpByChoice(int player) =>
            Rules.PickUpByChoice && State.Phase == GamePhase.Playing && State.Current == player
            && State.Discard.Count > 0 && State.Players[player].ActiveSource == PlaySource.Hand;

        /// <summary>The player may pick up the pile now: they have to, or they choose to.</summary>
        public bool CanPickUp(int player) => (MustPickUp(player) && State.Discard.Count > 0) || CanPickUpByChoice(player);

        /// <summary>Collect the whole discard pile: when no card can be played (Q9), or by choice (PickUpByChoice).</summary>
        /// <summary>
        /// Q11: when you're down to face-up cards and can't play, you also take one of your face-up
        /// cards (your choice, <paramref name="faceUpSlot"/>) into your hand with the pile.
        /// </summary>
        public bool PickUpNeedsFaceUpChoice(int player) =>
            Rules.FaceUpPickUpTakesOne && State.Players[player].ActiveSource == PlaySource.FaceUp;

        public CommandResult PickUp(int player, int faceUpSlot = -1)
        {
            if (State.Phase != GamePhase.Playing) return CommandResult.Fail("Waiting for a choice to be made");
            if (player != State.Current) return CommandResult.Fail("It isn't your turn");
            if (State.Discard.Count == 0) return CommandResult.Fail("There is nothing to pick up");
            PlayerState p = State.Players[player];
            if (p.ActiveSource == PlaySource.FaceDown) return CommandResult.Fail("Turn over a face-down card");
            bool byChoice = HasLegalPlay(player);
            if (byChoice && !CanPickUpByChoice(player)) return CommandResult.Fail("You have a card you can play");

            bool takeOne = PickUpNeedsFaceUpChoice(player);
            if (takeOne && (faceUpSlot < 0 || faceUpSlot >= p.FaceUp.Length || !p.FaceUp[faceUpSlot].HasValue))
                return CommandResult.Fail("Choose a face-up card to take with the pile");

            var result = new CommandResult { Ok = true };
            if (takeOne)
            {
                Card taken = p.FaceUp[faceUpSlot].Value;
                p.FaceUp[faceUpSlot] = null;
                p.Hand.Add(taken);
                result.Events.Add(new GameEvent
                {
                    Type = GameEventType.FaceUpTaken, Player = player, Source = PlaySource.FaceUp,
                    Cards = new List<Card> { taken }, Slots = new List<int> { faceUpSlot }
                });
            }
            Collect(result, player);
            if (byChoice) result.Events[result.Events.Count - 1].Count = 1; // they could have played
            SetTurn(result, NextActiveFrom(player)); // Q8: play passes on
            return result;
        }

        /// <summary>
        /// Multiplayer turn timer: the player ran out of time, so they pick up the pile whether or not they
        /// could have played (no face-up card goes with it). Fails when the pile is empty, so the caller
        /// can make a move for them instead.
        /// </summary>
        public CommandResult PickUpOnTimeout(int player)
        {
            if (State.Phase != GamePhase.Playing) return CommandResult.Fail("Waiting for a choice to be made");
            if (player != State.Current) return CommandResult.Fail("It isn't your turn");
            if (State.Discard.Count == 0) return CommandResult.Fail("There is nothing to pick up");

            var result = new CommandResult { Ok = true };
            result.Events.Add(new GameEvent { Type = GameEventType.TurnTimedOut, Player = player });
            Collect(result, player);
            SetTurn(result, NextActiveFrom(player));
            return result;
        }

        // ------------------------------------------------------------------ swap before play (optional mode)

        /// <summary>Swap one hand card with one face-up card. Only before play starts, and only until you're ready.</summary>
        public CommandResult SwapCards(int player, int handCardId, int faceUpSlot)
        {
            if (State.Phase != GamePhase.Swapping) return CommandResult.Fail("Swapping is over");
            if (player < 0 || player >= State.Players.Count) return CommandResult.Fail("No such player");
            PlayerState p = State.Players[player];
            if (p.SwapReady) return CommandResult.Fail("You've already pressed Ready");
            if (faceUpSlot < 0 || faceUpSlot >= p.FaceUp.Length || !p.FaceUp[faceUpSlot].HasValue) return CommandResult.Fail("No card there");
            int i = p.Hand.FindIndex(c => c.Id == handCardId);
            if (i < 0) return CommandResult.Fail("That card isn't available");

            Card fromHand = p.Hand[i], fromTable = p.FaceUp[faceUpSlot].Value;
            p.Hand[i] = fromTable;
            p.FaceUp[faceUpSlot] = fromHand;
            var result = new CommandResult { Ok = true };
            result.Events.Add(new GameEvent
            {
                Type = GameEventType.CardsSwapped, Player = player, Source = PlaySource.Hand,
                Cards = new List<Card> { fromHand, fromTable }, Slots = new List<int> { faceUpSlot }
            });
            return result;
        }

        /// <summary>Done swapping. When everyone is ready, the first turn begins.</summary>
        public CommandResult FinishSwap(int player)
        {
            if (State.Phase != GamePhase.Swapping) return CommandResult.Fail("Swapping is over");
            if (player < 0 || player >= State.Players.Count) return CommandResult.Fail("No such player");
            PlayerState p = State.Players[player];
            if (p.SwapReady) return CommandResult.Fail("You've already pressed Ready");

            p.SwapReady = true;
            var result = new CommandResult { Ok = true };
            result.Events.Add(new GameEvent { Type = GameEventType.PlayerReady, Player = player });
            if (State.Players.TrueForAll(x => x.SwapReady))
            {
                State.Phase = GamePhase.Playing;
                result.Events.Add(new GameEvent { Type = GameEventType.TurnChanged, Player = State.Current });
            }
            return result;
        }

        public CommandResult DeclareSeven(int player, SevenCall call)
        {
            if (State.Phase != GamePhase.AwaitingSevenCall || player != State.PendingPlayer)
                return CommandResult.Fail("No 7 to call");
            if (call != SevenCall.Higher && call != SevenCall.Lower) return CommandResult.Fail("Choose HIGHER or LOWER"); // also refuses made-up values from a modified client

            var result = new CommandResult { Ok = true };
            bool run = runAfterChoice;
            runAfterChoice = false;
            State.ActiveSeven = call;
            State.Phase = GamePhase.Playing;
            State.PendingPlayer = -1;
            result.Events.Add(new GameEvent { Type = GameEventType.SevenDeclared, Player = player, Call = call });
            if (run && StartRunAfterChoice(player, State.CopiedTopRank ?? Rank.Seven, State.PendingCount)) return result; // now they may turn over more 7s (or Aces, after an Ace as a 7)
            SetTurn(result, NextActiveFrom(player));
            return result;
        }

        /// <summary>
        /// After playing an Ace: burn the pile (Ace as a 10), or keep it standing for <paramref name="value"/>,
        /// which must be one of State.PendingAceValues. It has that card's power too: as an 8 it skips, as a Queen
        /// it reverses, as a 7 the player then calls HIGHER or LOWER, and as a 2 it resets.
        /// </summary>
        public CommandResult ChooseAce(int player, bool burn, Rank value = Rank.Ace)
        {
            if (State.Phase != GamePhase.AwaitingAceChoice || player != State.PendingPlayer)
                return CommandResult.Fail("No Ace choice to make");
            if (burn && !State.PendingAceBurnAllowed) return CommandResult.Fail("The Ace can't burn right now");
            if (!burn && !State.PendingAceValues.Contains(value))
                return CommandResult.Fail("The Ace can be: " + string.Join(", ", State.PendingAceValues.ConvertAll(Card.RankToLabel)));

            var result = new CommandResult { Ok = true };
            bool run = runAfterChoice;
            runAfterChoice = false;
            State.Phase = GamePhase.Playing;
            State.PendingPlayer = -1;
            result.Events.Add(new GameEvent { Type = GameEventType.AceChosen, Player = player, Burn = burn, AceValue = value });
            State.PendingAceValues.Clear();
            int count = State.PendingCount;
            if (burn)
            {
                ApplyEffects(result, player, Rank.Ace, count, true);
                return result;
            }
            State.ActiveSeven = SevenCall.None;
            State.AceValue = value;
            if (run && value == Rank.Seven && Rules.SevenHigherLower) runAfterChoice = true; // call it first, then the run (see DeclareSeven)
            // Played onto face-down cards: the value stands, and now they may turn over more Aces (or 3s).
            else if (run && StartRunAfterChoice(player, Rank.Ace, count)) return result;
            ApplyAceValue(result, player, value, count);
            return result;
        }

        /// <summary>An Ace standing for a value does what that card does. The Ace keeps the value while it's on the pile.</summary>
        private void ApplyAceValue(CommandResult result, int player, Rank value, int count)
        {
            if (value == Rank.Seven && Rules.SevenHigherLower)
            {
                State.AceValue = value;
                AskForSevenCall(result, player, count);
                return;
            }
            ApplyEffects(result, player, value, count, false);
            State.AceValue = value;
        }

        private void AskForSevenCall(CommandResult result, int player, int count)
        {
            State.Phase = GamePhase.AwaitingSevenCall;
            State.PendingPlayer = player;
            State.PendingCount = count;
            result.Events.Add(new GameEvent { Type = GameEventType.SevenCallNeeded, Player = player });
        }

        // ==================================================================
        // What happens after cards land on the pile
        // ==================================================================

        /// <param name="rank">What the played cards count as (3s that copied a card count as that card).</param>
        /// <param name="copyOnly">Only 3s were played, copying the card below (a copied Ace keeps its value, with no new choice).</param>
        private void Resolve(CommandResult result, int player, Rank rank, int count, List<Rank> aceValues, bool aceBurn, bool copyOnly = false)
        {
            Replenish(result, player);
            CheckFinished(result, player);
            if (CheckGameOver(result)) return;

            bool fourOfAKind = Rules.FourOfAKindBurns && TopRunLength() >= 4;

            if (copyOnly && rank == Rank.Ace && !fourOfAKind)
            {
                // The 3 is the same Ace again: same value and power, no new choice (on an Ace as an 8 it skips).
                if (State.AceValue.HasValue) ApplyAceValue(result, player, State.AceValue.Value, count);
                else ApplyEffects(result, player, rank, count, false);
                return;
            }

            if (rank == Rank.Seven && Rules.SevenHigherLower && !fourOfAKind)
            {
                AskForSevenCall(result, player, count);
                return;
            }

            if (rank == Rank.Ace && Rules.AceChoice && !fourOfAKind)
            {
                if (aceValues.Count > 0)
                {
                    // The player picks a value for the Ace (or to burn, if allowed).
                    State.Phase = GamePhase.AwaitingAceChoice;
                    State.PendingPlayer = player;
                    State.PendingCount = count;
                    State.PendingAceValues.Clear();
                    State.PendingAceValues.AddRange(aceValues);
                    State.PendingAceBurnAllowed = aceBurn;
                    result.Events.Add(new GameEvent { Type = GameEventType.AceChoiceNeeded, Player = player });
                    return;
                }
                ApplyEffects(result, player, rank, count, aceBurn); // only the burn was legal (or nothing: a plain high card)
                return;
            }

            ApplyEffects(result, player, rank, count, (rank == Rank.Ten && Rules.TenBurns) || fourOfAKind);
        }

        private void ApplyEffects(CommandResult result, int player, Rank rank, int count, bool burn)
        {
            State.ActiveSeven = SevenCall.None;
            State.AceValue = null;
            PlayerState p = State.Players[player];

            if (burn)
            {
                var burned = new List<Card>(State.Discard);
                State.BurnedCount += burned.Count;
                State.Discard.Clear();
                State.WildAces.Clear();
                result.Events.Add(new GameEvent { Type = GameEventType.PileBurned, Player = player, Cards = burned });
                // Burning earns another turn (unless that was the player's last card).
                SetTurn(result, p.IsFinished ? NextActiveFrom(player) : player);
                return;
            }

            int next;
            switch (rank)
            {
                case Rank.Eight:
                {
                    // Switched off, or Q24 (8s in a 1v1) switched off: a normal card.
                    if (!Rules.EightSkips || (State.ActivePlayerCount <= 2 && !Rules.EightSkipsWithTwoLeft))
                    {
                        next = NextActiveFrom(player);
                        break;
                    }
                    // Each 8 skips one player (wrapping round the table if needed). House rule: anyone about to be
                    // skipped may pass it on with an 8 of their own; the turn is set once the skips have landed.
                    StartSkips(result, player, count, false);
                    return;
                }
                case Rank.Queen when Rules.QueenReverses:
                    if (count % 2 == 1) State.Direction = -State.Direction;
                    result.Events.Add(new GameEvent
                    {
                        Type = GameEventType.DirectionReversed, Player = player, Count = count, Direction = State.Direction
                    });
                    next = NextActiveFrom(player);
                    break;
                case Rank.Two when Rules.TwoResets:
                    result.Events.Add(new GameEvent { Type = GameEventType.Reset, Player = player });
                    next = NextActiveFrom(player);
                    break;
                default:
                    next = NextActiveFrom(player);
                    break;
            }

            SetTurn(result, next);
        }

        // ------------------------------------------------------------------ passing an 8's skip on (house rule)

        /// <summary>
        /// <paramref name="count"/> skips counted from <paramref name="from"/>. Once a skip has been passed on, it never
        /// lands on the player who passed it (in a 1v1 they go again). Returns true while waiting for someone to answer.
        /// </summary>
        private bool StartSkips(CommandResult result, int from, int count, bool passedOn)
        {
            if (!passedOn) State.SkipDeclined.Clear();
            State.SkipFrom = from;
            State.SkipPos = from;
            State.SkipPassedOn = passedOn;
            State.PendingCount = count;
            return ContinueSkips(result);
        }

        /// <summary>
        /// Lands the skips one player at a time. Anyone about to be skipped who holds an 8 (or an Ace) is asked first
        /// whether to pass it on; if nobody does, the turn goes to the player after the last one skipped.
        /// </summary>
        private bool ContinueSkips(CommandResult result)
        {
            var skipped = new List<int>();
            while (State.PendingCount > 0)
            {
                int target = NextActiveFrom(State.SkipPos);
                if (State.SkipPassedOn && target == State.SkipFrom) target = NextActiveFrom(target);
                if (Rules.EightCounters && target != State.SkipFrom && !State.SkipDeclined.Contains(target) && CanPassSkipOn(target))
                {
                    AddSkipped(result, skipped);
                    State.Phase = GamePhase.AwaitingSkipResponse;
                    State.PendingPlayer = target;
                    result.Events.Add(new GameEvent { Type = GameEventType.SkipResponseNeeded, Player = target, Count = State.PendingCount });
                    return true;
                }
                skipped.Add(target);
                State.SkipPos = target;
                State.PendingCount--;
            }
            AddSkipped(result, skipped);
            State.Phase = GamePhase.Playing;
            State.PendingPlayer = -1;
            SetTurn(result, NextActiveFrom(State.SkipPos));
            return false;
        }

        private void AddSkipped(CommandResult result, List<int> skipped)
        {
            if (skipped.Count == 0) return;
            result.Events.Add(new GameEvent { Type = GameEventType.PlayersSkipped, Player = State.SkipFrom, Players = new List<int>(skipped), Count = skipped.Count });
        }

        /// <summary>Can this card pass a skip on? An 8, or an Ace (it can be any card, so it plays as an 8).</summary>
        public bool PassesSkip(Card c) => c.Rank == Rank.Eight || IsWildAceCandidate(c);

        /// <summary>Can this player pass a skip on (an 8 or an Ace among the cards they're playing from now)?</summary>
        public bool CanPassSkipOn(int player)
        {
            PlayerState p = State.Players[player];
            if (p.IsFinished) return false;
            if (p.ActiveSource == PlaySource.Hand) return p.Hand.Exists(PassesSkip);
            if (p.ActiveSource == PlaySource.FaceUp)
                foreach (var c in p.FaceUp) if (c.HasValue && PassesSkip(c.Value)) return true;
            return false;
        }

        /// <summary>
        /// Pass the skip on: play one or more 8s (out of turn). The skips still to land add up with yours and land on
        /// the players after you; any of them may pass it on again. Four 8s in a row burn the pile as usual.
        /// </summary>
        public CommandResult PassSkipOn(int player, PlaySource source, IReadOnlyList<int> cardIds)
        {
            if (State.Phase != GamePhase.AwaitingSkipResponse || player != State.PendingPlayer) return CommandResult.Fail("It isn't your turn");
            if (source == PlaySource.FaceDown) return CommandResult.Fail(Rules.AceChoice ? "Only an 8 or an Ace can pass the skip on" : "Only an 8 can pass the skip on");
            if (cardIds == null || cardIds.Count == 0) return CommandResult.Fail("Select an 8 first");
            PlayerState p = State.Players[player];
            if (source != p.ActiveSource) return CommandResult.Fail("Play the cards in your hand first");

            var cards = new List<Card>();
            var slots = new List<int>();
            foreach (int id in cardIds)
            {
                bool found = false;
                if (source == PlaySource.Hand)
                {
                    foreach (var c in p.Hand)
                        if (c.Id == id && !cards.Contains(c)) { cards.Add(c); found = true; break; }
                }
                else
                {
                    for (int s = 0; s < p.FaceUp.Length; s++)
                        if (p.FaceUp[s].HasValue && p.FaceUp[s].Value.Id == id && !slots.Contains(s))
                        { cards.Add(p.FaceUp[s].Value); slots.Add(s); found = true; break; }
                }
                if (!found) return CommandResult.Fail("That card isn't available");
            }
            if (cards.Exists(c => !PassesSkip(c)))
                return CommandResult.Fail(Rules.AceChoice ? "Only an 8 or an Ace can pass the skip on" : "Only an 8 can pass the skip on");

            // 8s first, then any Aces, which go down as 8s (they copy the 8 below them, like an Ace in a set).
            var ordered = new List<Card>();
            var orderedSlots = new List<int>();
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < cards.Count; i++)
                    if ((cards[i].Rank == Rank.Eight) == (pass == 0))
                    {
                        ordered.Add(cards[i]);
                        if (source == PlaySource.FaceUp) orderedSlots.Add(slots[i]);
                    }
            cards = ordered;
            slots = orderedSlots;

            if (source == PlaySource.Hand) foreach (var c in cards) p.Hand.Remove(c);
            else foreach (int s in slots) p.FaceUp[s] = null;
            State.Discard.AddRange(cards);
            foreach (var c in cards) if (c.Rank == Rank.Ace) State.WildAces.Add(c.Id);
            int total = State.PendingCount + cards.Count;
            State.Phase = GamePhase.Playing;
            State.PendingPlayer = -1;
            State.ActiveSeven = SevenCall.None;
            State.AceValue = State.CopiedTopRank == Rank.Ace ? Rank.Eight : (Rank?)null; // an Ace passing on an Ace-as-8 is an 8 too

            var result = new CommandResult { Ok = true };
            result.Events.Add(new GameEvent { Type = GameEventType.CardsPlayed, Player = player, Source = source, Cards = cards, Slots = slots });
            result.Events.Add(new GameEvent { Type = GameEventType.SkipPassedOn, Player = player, Count = total });
            if (source == PlaySource.Hand) Replenish(result, player);
            CheckFinished(result, player);
            if (CheckGameOver(result)) return result;

            // Four 8s in a row: the pile burns and the passer goes again (the skips are gone with it).
            if (Rules.FourOfAKindBurns && TopRunLength() >= 4)
            {
                ApplyEffects(result, player, Rank.Eight, total, true);
                return result;
            }
            StartSkips(result, player, total, true); // anyone they land on can pass it on too
            return result;
        }

        /// <summary>Take the skip: don't pass it on (the skips land as they would have; later players may still pass it on).</summary>
        public CommandResult DeclineSkip(int player)
        {
            if (State.Phase != GamePhase.AwaitingSkipResponse || player != State.PendingPlayer) return CommandResult.Fail("No skip to answer");
            var result = new CommandResult { Ok = true };
            State.Phase = GamePhase.Playing;
            State.PendingPlayer = -1;
            State.SkipDeclined.Add(player);
            ContinueSkips(result);
            return result;
        }

        private List<Card> Replenish(CommandResult result, int player)
        {
            PlayerState p = State.Players[player];
            var drawn = new List<Card>();
            while (p.Hand.Count < Rules.HandCards && State.DrawPile.Count > 0)
            {
                Card c = DrawTop();
                p.Hand.Add(c);
                drawn.Add(c);
            }
            if (drawn.Count > 0)
                result.Events.Add(new GameEvent { Type = GameEventType.CardsDrawn, Player = player, Cards = drawn });
            return drawn;
        }

        private void Collect(CommandResult result, int player)
        {
            var pile = new List<Card>(State.Discard);
            State.Players[player].Hand.AddRange(pile);
            State.Discard.Clear();
            State.WildAces.Clear();
            State.ActiveSeven = SevenCall.None;
            State.AceValue = null;
            result.Events.Add(new GameEvent { Type = GameEventType.PileCollected, Player = player, Cards = pile });
        }

        private void CheckFinished(CommandResult result, int player)
        {
            PlayerState p = State.Players[player];
            if (p.IsFinished || p.TotalCards > 0) return;
            State.FinishOrder.Add(player);
            p.FinishPosition = State.FinishOrder.Count;
            result.Events.Add(new GameEvent { Type = GameEventType.PlayerFinished, Player = player, Position = p.FinishPosition });
        }

        private bool CheckGameOver(CommandResult result)
        {
            if (State.ActivePlayerCount > 1) return false;

            foreach (var p in State.Players)
            {
                if (p.IsFinished) continue;
                State.FinishOrder.Add(p.Index);
                p.FinishPosition = State.FinishOrder.Count;
                result.Events.Add(new GameEvent { Type = GameEventType.PlayerFinished, Player = p.Index, Position = p.FinishPosition });
            }

            State.Phase = GamePhase.GameOver;
            State.PendingPlayer = -1;
            result.Events.Add(new GameEvent { Type = GameEventType.GameOver, Players = new List<int>(State.FinishOrder) });
            return true;
        }

        private void SetTurn(CommandResult result, int next)
        {
            State.Current = next;
            State.TurnNumber++;
            result.Events.Add(new GameEvent { Type = GameEventType.TurnChanged, Player = next });
        }

        /// <summary>
        /// How many cards of the same rank are in a row on top of the pile (for four of a kind). 3s count as
        /// the card they copy, so 9 9 3 9 is four 9s.
        /// </summary>
        public int TopRunLength()
        {
            var d = State.Discard;
            if (d.Count == 0) return 0;
            Rank top = State.CountsAs(d.Count - 1);
            int n = 1;
            for (int i = d.Count - 2; i >= 0 && State.CountsAs(i) == top; i--) n++;
            return n;
        }

        private static int Mod(int a, int n) => ((a % n) + n) % n;
    }
}
