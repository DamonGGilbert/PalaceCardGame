using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Palace.Core;

// Palace rules tests. Run with: dotnet run (from Tests/Palace.Core.Tests) Part 1: one scenario per rule in the brief.
internal static class Program
{
    private static int passed, failed;
    private static int nextId = 10000;

    private static int Main()
    {
        RuleScenarios();
        NetworkMessages();
        Simulations();
        BotLevelsAndTutorial();
        SwapBeforePlay();
        GameModes();
        QuickDuel();
        FiveWaves();
        DontGetBurned();
        Sudoku();
        SavedGames();
        Console.WriteLine();
        Console.WriteLine($"RESULT: {passed} passed, {failed} failed");
        return failed == 0 ? 0 : 1;
    }

    // helpers

    private static Card C(Rank r, Suit s = Suit.Spades) => new Card(nextId++, r, s);

    // A table where every player still has one face-down card (so nobody counts as finished).
    private static bool runsByDefault;

    private static PalaceGame Table(int players, int current = 0, HouseRules rules = null)
    {
        var st = new GameState();
        for (int i = 0; i < players; i++)
        {
            var p = new PlayerState(i, "P" + i, false);
            p.FaceDown[0] = C(Rank.Three);
            st.Players.Add(p);
        }
        st.Current = current;
        return new PalaceGame(st, rules ?? new HouseRules { FaceDownRuns = runsByDefault }, 1);
    }

    private static void Pile(PalaceGame g, params Rank[] ranks)
    {
        foreach (var r in ranks) g.State.Discard.Add(C(r, Suit.Hearts));
    }

    private static List<Card> Give(PalaceGame g, int player, params Rank[] ranks)
    {
        var cards = ranks.Select(r => C(r)).ToList();
        g.State.Players[player].Hand.AddRange(cards);
        return cards;
    }

    private static List<int> Ids(IEnumerable<Card> cards) => cards.Select(c => c.Id).ToList();

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else
        {
            failed++;
            Console.WriteLine("  FAIL: " + name);
        }
    }

    private static void Section(string title) => Console.WriteLine("- " + title);

    // For tests about something else that empty a hand onto the face-down card (where a run would start).
    private static HouseRules NoRuns => new HouseRules { FaceDownRuns = false };

    // part 1

    private static void RuleScenarios()
    {
        Console.WriteLine("Rule scenarios");

        Section("Building upwards");
        {
            var g = Table(3);
            Pile(g, Rank.Nine);
            var hand = Give(g, 0, Rank.Five, Rank.Nine, Rank.Jack);
            Check(!g.CheckRank(Rank.Five).Legal, "5 on 9 is illegal");
            Check(g.CheckRank(Rank.Five).Reason == "Needs 9 or higher", "reason explains the requirement");
            Check(g.CheckRank(Rank.Nine).Legal, "equal value (9 on 9) is legal");
            Check(!g.PlayCards(0, PlaySource.Hand, Ids(new[] { hand[0] })).Ok, "engine rejects the 5");
            var r = g.PlayCards(0, PlaySource.Hand, Ids(new[] { hand[2] }));
            Check(r.Ok && g.State.Current == 1, "J is played and the turn passes to the next player");
        }

        Section("2 resets (King on top, hand 2/6/9)");
        {
            var g = Table(3);
            Pile(g, Rank.King);
            var hand = Give(g, 0, Rank.Two, Rank.Six, Rank.Nine);
            Check(!g.CheckRank(Rank.Six).Legal && !g.CheckRank(Rank.Nine).Legal, "6 and 9 can't go on a King");
            Check(g.CheckRank(Rank.Two).Legal, "2 can go on a King");
            g.PlayCards(0, PlaySource.Hand, Ids(new[] { hand[0] }));
            Check(g.CheckRank(Rank.Three).Legal, "after a 2 the next player can play anything (3)");
        }

        Section("7 HIGHER");
        {
            var g = Table(3);
            Pile(g, Rank.Five);
            var hand = Give(g, 0, Rank.Seven, Rank.Four);
            var r = g.PlayCards(0, PlaySource.Hand, Ids(new[] { hand[0] }));
            Check(r.Ok && g.State.Phase == GamePhase.AwaitingSevenCall, "playing a 7 asks for HIGHER/LOWER");
            Check(!g.PlayCards(1, PlaySource.Hand, new List<int> { 1 }).Ok, "nobody can play until the call is made");
            g.DeclareSeven(0, SevenCall.Higher);
            Check(g.State.Current == 1, "after the call it is the next player's turn");
            Check(g.CheckRank(Rank.Eight).Legal && g.CheckRank(Rank.Ace).Legal, "8 and Ace are higher than 7");
            Check(!g.CheckRank(Rank.Six).Legal && !g.CheckRank(Rank.Seven).Legal, "6 and 7 are not higher than 7");
            Check(!g.CheckRank(Rank.Two).Legal, "a 2 can't go on a HIGHER 7 (changed after play-testing)");
            Check(g.CheckRank(Rank.Ten).Legal, "10 can burn on a HIGHER 7");
        }

        Section("7 LOWER");
        {
            var g = Table(3);
            var hand = Give(g, 0, Rank.Seven);
            g.PlayCards(0, PlaySource.Hand, Ids(hand));
            g.DeclareSeven(0, SevenCall.Lower);
            Check(g.CheckRank(Rank.Six).Legal && g.CheckRank(Rank.Three).Legal, "6 and 3 are lower than 7");
            Check(!g.CheckRank(Rank.Eight).Legal && !g.CheckRank(Rank.Seven).Legal, "8 and 7 are not lower");
            Check(!g.CheckRank(Rank.Ten).Legal && !g.AceBurnLegal, "10 / Ace can't burn on a LOWER 7 (default)");
            Check(g.CheckRank(Rank.Ace).Legal, "but an Ace can be played as a low card");
            Check(g.CheckRank(Rank.Ten).Reason == "Must be LOWER than 7", "reason explains the 7 call");
            Check(g.CheckRank(Rank.Two).Legal, "2 is allowed on a LOWER 7");
        }

        Section("7 call ends after the next player picks up");
        {
            var g = Table(3, 0, NoRuns);
            var hand = Give(g, 0, Rank.Seven);
            Give(g, 1, Rank.King);
            g.PlayCards(0, PlaySource.Hand, Ids(hand));
            g.DeclareSeven(0, SevenCall.Lower);
            var r = g.PickUp(1);
            Check(r.Ok && g.State.Discard.Count == 0 && g.ActiveSeven == SevenCall.None, "pile collected, call cleared");
            Check(g.State.Current == 2, "turn passes after picking up");
        }

        Section("8 skips: 3 players, two 8s");
        {
            var g = Table(3, 0, NoRuns);
            var hand = Give(g, 0, Rank.Eight, Rank.Eight, Rank.Four);
            var r = g.PlayCards(0, PlaySource.Hand, Ids(hand.Take(2)));
            var skip = r.Events.First(e => e.Type == GameEventType.PlayersSkipped);
            Check(skip.Players.SequenceEqual(new[] { 1, 2 }), "players 2 and 3 are skipped");
            Check(g.State.Current == 0, "player 1 gets another turn");
        }

        Section("8 skips: 5 players, two 8s");
        {
            var g = Table(5, 0, NoRuns);
            var hand = Give(g, 0, Rank.Eight, Rank.Eight);
            g.PlayCards(0, PlaySource.Hand, Ids(hand));
            Check(g.State.Current == 3, "players 2 and 3 skipped, player 4 is next");
        }

        Section("8 skips: three 8s skip three players");
        {
            var g = Table(6, 0, NoRuns);
            var hand = Give(g, 0, Rank.Eight, Rank.Eight, Rank.Eight);
            g.PlayCards(0, PlaySource.Hand, Ids(hand));
            Check(g.State.Current == 4, "players 2, 3 and 4 skipped, player 5 is next");
            Check(g.CheckRank(Rank.Seven).Legal == false && g.CheckRank(Rank.Eight).Legal, "next player must beat the 8");
        }

        Section("8 in a 1v1 skips the other player (Q24, changed after play-testing)");
        {
            var g = Table(2, 0, NoRuns);
            var hand = Give(g, 0, Rank.Eight, Rank.Four);
            var r = g.PlayCards(0, PlaySource.Hand, Ids(hand.Take(1)));
            Check(r.Ok && r.Events.Any(e => e.Type == GameEventType.PlayersSkipped), "2 players: the 8 skips the other player");
            Check(g.State.Current == 0, "2 players: the same player goes again");
            Check(!g.CheckRank(Rank.Seven).Legal && g.CheckRank(Rank.Eight).Legal, "2 players: the 8 still has to be beaten");

            var old = Table(2, 0, new HouseRules { EightSkipsWithTwoLeft = false });
            var oh = Give(old, 0, Rank.Eight, Rank.Four);
            var or = old.PlayCards(0, PlaySource.Hand, Ids(oh.Take(1)));
            Check(or.Ok && !or.Events.Any(e => e.Type == GameEventType.PlayersSkipped) && old.State.Current == 1,
                "with '8 skips in a 1v1' switched off, the other player is next");

            // The bug report: a face-down 8 in a 1v1 must skip too.
            runsByDefault = true;
            var fd = Table(2);
            fd.State.Players[0].FaceDown[0] = C(Rank.Four);
            fd.State.Players[0].FaceDown[1] = C(Rank.Eight);
            fd.PlayFaceDown(0, 1);                   // the 8 (then the player must try for another 8)
            var fr = fd.PlayFaceDown(0, 0);          // ...a 4: it goes into the hand and the run ends
            Check(fr.Ok && fr.Events.Any(e => e.Type == GameEventType.PlayersSkipped) && fd.State.Current == 0,
                "a face-down 8 in a 1v1 skips the other player");
            runsByDefault = false;

            var g3 = Table(3);
            g3.State.Players[2].FaceDown[0] = null; // player 3 has finished
            g3.State.Players[2].FinishPosition = 1;
            g3.State.FinishOrder.Add(2);
            var h3 = Give(g3, 0, Rank.Eight, Rank.Eight, Rank.Four);
            g3.PlayCards(0, PlaySource.Hand, Ids(h3.Take(2)));
            Check(g3.State.Current == 1, "3 players with one finished: two 8s skip nobody");

            var g4 = Table(2);
            g4.Rules.EightSkipsWithTwoLeft = true;
            var h4 = Give(g4, 0, Rank.Eight, Rank.Four);
            g4.PlayCards(0, PlaySource.Hand, Ids(h4.Take(1)));
            Check(g4.State.Current == 0, "switch on: the 8 skips the other player as before");
        }

        Section("10 burns and gives another turn");
        {
            var g = Table(3);
            Pile(g, Rank.Four, Rank.Nine, Rank.King);
            var hand = Give(g, 0, Rank.Ten, Rank.Three);
            Check(g.CheckRank(Rank.Ten).Legal, "10 can go on a King");
            var r = g.PlayCards(0, PlaySource.Hand, Ids(hand.Take(1)));
            Check(r.Ok && g.State.Discard.Count == 0 && g.State.BurnedCount == 4, "pile (including the 10) is removed from play");
            Check(g.State.Current == 0, "same player goes again");
            Check(g.PlayCards(0, PlaySource.Hand, Ids(hand.Skip(1))).Ok, "and can now play anything (3)");
        }

        Section("Ace: high card or burn");
        {
            var g = Table(3, 0, NoRuns);
            Pile(g, Rank.King);
            var hand = Give(g, 0, Rank.Ace, Rank.Five);
            g.PlayCards(0, PlaySource.Hand, Ids(hand.Take(1)));
            Check(g.State.Phase == GamePhase.AwaitingAceChoice, "playing an Ace asks high or burn");
            g.ChooseAce(0, true);
            Check(g.State.Discard.Count == 0 && g.State.Current == 0, "burn: pile gone, same player again");

            var g2 = Table(3, 0, NoRuns);
            Pile(g2, Rank.King);
            var hand2 = Give(g2, 0, Rank.Ace);
            g2.PlayCards(0, PlaySource.Hand, Ids(hand2));
            g2.ChooseAce(0, false);
            Check(g2.State.TopRank == Rank.Ace && g2.State.Current == 1, "high: Ace stays on top, turn passes");
            Check(!g2.CheckRank(Rank.King).Legal && g2.CheckRank(Rank.Ace).Legal, "next must play an Ace...");
            Check(g2.CheckRank(Rank.Two).Legal && g2.CheckRank(Rank.Ten).Legal, "...or a 2 or 10");
        }

        Section("Ace as a chosen value: on a Jack it can be J/Q/K/A but never 9");
        {
            var g = Table(3, 0, NoRuns);
            Pile(g, Rank.Jack);
            var hand = Give(g, 0, Rank.Ace);
            g.PlayCards(0, PlaySource.Hand, Ids(hand));
            var options = g.State.PendingAceValues;
            Check(options.SequenceEqual(new[] { Rank.Jack, Rank.Queen, Rank.King, Rank.Ace }), "options are J, Q, K, A");
            Check(g.State.PendingAceBurnAllowed, "burning is also offered");
            Check(!g.ChooseAce(0, false, Rank.Nine).Ok, "choosing 9 on a Jack is rejected");
            Check(g.ChooseAce(0, false, Rank.Queen).Ok, "choosing Queen is accepted");
            Check(g.State.Current == 2 && g.State.Direction == -1, "the Ace-as-Queen reverses, like a Queen");
            Check(!g.CheckRank(Rank.Jack).Legal && g.CheckRank(Rank.Queen).Legal && g.CheckRank(Rank.King).Legal,
                "next player must play a Queen or higher");
            Check(g.Requirement() == "Q or higher", "requirement text shows the Ace's value");
        }

        Section("Ace gets the power of the card it stands for");
        {
            // Plays an Ace from player 1's hand on a 4-player table and chooses its value.
            PalaceGame AceAs(Rank value, HouseRules rules = null, int aces = 1, int players = 4)
            {
                var t = Table(players, 0, rules ?? NoRuns);
                t.PlayCards(0, PlaySource.Hand, Ids(Give(t, 0, Enumerable.Repeat(Rank.Ace, aces).ToArray())));
                Check(t.ChooseAce(0, false, value).Ok, $"{aces} Ace(s) as {value}");
                return t;
            }

            var eight = AceAs(Rank.Eight);
            Check(eight.State.Current == 2 && eight.State.EffectiveTopRank == Rank.Eight && !eight.CheckRank(Rank.Six).Legal, "as an 8: skips one, and the next must beat an 8");
            Check(AceAs(Rank.Eight, null, 2).State.Current == 3, "two Aces as 8s skip two");
            Check(AceAs(Rank.Eight, null, 1, 2).State.Current == 0, "in a 1v1 an Ace as an 8 means you go again");
            Check(AceAs(Rank.Queen, null, 2).State.Direction == 1, "two Aces as Queens: no change of direction");

            var seven = AceAs(Rank.Seven);
            Check(seven.State.Phase == GamePhase.AwaitingSevenCall && seven.State.PendingPlayer == 0, "as a 7: the player calls HIGHER or LOWER");
            seven.DeclareSeven(0, SevenCall.Lower);
            Check(seven.State.Current == 1 && seven.ActiveSeven == SevenCall.Lower && seven.CheckRank(Rank.Five).Legal && !seven.CheckRank(Rank.King).Legal,
                "...and the next player has to follow the call");
            seven.PlayCards(1, PlaySource.Hand, Ids(Give(seven, 1, Rank.Five)));
            Check(seven.ActiveSeven == SevenCall.None && seven.State.Current == 2 && seven.CheckRank(Rank.King).Legal, "the call is over once it's been answered");

            var two = Table(4, 0, NoRuns);
            var tr2 = two.PlayCards(0, PlaySource.Hand, Ids(Give(two, 0, Rank.Ace)));
            tr2 = two.ChooseAce(0, false, Rank.Two);
            Check(tr2.Events.Any(e => e.Type == GameEventType.Reset) && two.CheckRank(Rank.Four).Legal, "as a 2: resets the pile");
            Check(AceAs(Rank.King).State.Current == 1, "as a King: no power, play just moves on");

            // A 3 on top copies the power as well.
            var copy8 = AceAs(Rank.Eight);
            copy8.PlayCards(2, PlaySource.Hand, Ids(Give(copy8, 2, Rank.Three)));
            Check(copy8.State.Current == 0 && copy8.State.EffectiveTopRank == Rank.Eight, "a 3 on an Ace-as-8 skips too");
            var copy7 = AceAs(Rank.Seven);
            copy7.DeclareSeven(0, SevenCall.Lower);
            copy7.PlayCards(1, PlaySource.Hand, Ids(Give(copy7, 1, Rank.Three)));
            Check(copy7.State.Phase == GamePhase.AwaitingSevenCall && copy7.State.PendingPlayer == 1, "a 3 on an Ace-as-7 calls again");

            // Passing an Ace-as-8's skip on with another Ace: it's an 8 too.
            var pass = Table(4, 0, NoRuns);
            var passer = Give(pass, 1, Rank.Ace);
            pass.PlayCards(0, PlaySource.Hand, Ids(Give(pass, 0, Rank.Ace)));
            pass.ChooseAce(0, false, Rank.Eight);
            Check(pass.State.Phase == GamePhase.AwaitingSkipResponse && pass.State.PendingPlayer == 1, "an Ace-as-8's skip can be passed on");
            Check(pass.PlayCards(1, PlaySource.Hand, Ids(passer)).Ok && pass.State.Current == 0 && pass.State.EffectiveTopRank == Rank.Eight,
                "passed on with an Ace: the next two are skipped, and the top card is still an 8");

            // Powers that are switched off stay off.
            var off = new HouseRules { FaceDownRuns = false, EightSkips = false, QueenReverses = false, SevenHigherLower = false };
            Check(AceAs(Rank.Eight, off).State.Current == 1 && AceAs(Rank.Queen, off).State.Direction == 1
                  && AceAs(Rank.Seven, off).State.Phase == GamePhase.Playing, "a switched-off power stays off for an Ace");

            // Face-down runs: the value (and a 7's call) first, then the run, then the power for all of it.
            runsByDefault = true;
            PalaceGame RunAce(Rank value)
            {
                var t = Table(4);
                var me = t.State.Players[0];
                me.FaceDown[0] = C(Rank.Ace); me.FaceDown[1] = C(Rank.Ace); me.FaceDown[2] = C(Rank.Four);
                t.PlayFaceDown(0, 0);
                t.ChooseAce(0, false, value);
                return t;
            }
            var run8 = RunAce(Rank.Eight);
            Check(run8.State.Phase == GamePhase.FaceDownRun, "a face-down Ace as an 8 carries on with the run first");
            run8.PlayFaceDown(0, 1);
            run8.PlayFaceDown(0, 2);
            Check(run8.State.Current == 3 && run8.State.EffectiveTopRank == Rank.Eight, "...and two Aces as 8s then skip two");
            var run7 = RunAce(Rank.Seven);
            Check(run7.State.Phase == GamePhase.AwaitingSevenCall, "a face-down Ace as a 7 asks for the call before the run");
            run7.DeclareSeven(0, SevenCall.Higher);
            Check(run7.State.Phase == GamePhase.FaceDownRun, "...then the run carries on");
            run7.PlayFaceDown(0, 2);
            Check(run7.State.Current == 1 && run7.ActiveSeven == SevenCall.Higher, "...and the call stands for the next player");
            runsByDefault = false;
        }

        Section("Ace on an empty pile can stand for any value except 10");
        {
            var g = Table(3, 0, NoRuns);
            var hand = Give(g, 0, Rank.Ace);
            g.PlayCards(0, PlaySource.Hand, Ids(hand));
            Check(g.State.PendingAceValues.Count == 12 && !g.State.PendingAceValues.Contains(Rank.Ten), "2-9, J, Q, K, A");
            g.ChooseAce(0, false, Rank.Five);
            Check(g.CheckRank(Rank.Five).Legal && !g.CheckRank(Rank.Four).Legal, "next player must beat a 5");
        }

        Section("Ace on a HIGHER 7 must stand for 8 or more");
        {
            var g = Table(3, 0, NoRuns);
            var seven = Give(g, 0, Rank.Seven);
            g.PlayCards(0, PlaySource.Hand, Ids(seven));
            g.DeclareSeven(0, SevenCall.Higher);
            var ace = Give(g, 1, Rank.Ace);
            g.PlayCards(1, PlaySource.Hand, Ids(ace));
            Check(g.State.PendingAceValues.First() == Rank.Eight && !g.State.PendingAceValues.Contains(Rank.Seven), "options start at 8");
        }

        Section("Ace on a LOWER 7 can be a low card, 2-6 (no burn)");
        {
            var g = Table(3, 0, NoRuns);
            var seven = Give(g, 0, Rank.Seven);
            g.PlayCards(0, PlaySource.Hand, Ids(seven));
            g.DeclareSeven(0, SevenCall.Lower);
            var ace = Give(g, 1, Rank.Ace);
            Check(g.PlayCards(1, PlaySource.Hand, Ids(ace)).Ok, "Ace can be played on a LOWER 7");
            Check(g.State.PendingAceValues.SequenceEqual(new[] { Rank.Two, Rank.Three, Rank.Four, Rank.Five, Rank.Six }), "options are 2-6");
            Check(!g.State.PendingAceBurnAllowed, "burning isn't offered on a LOWER 7");
            Check(!g.ChooseAce(1, false, Rank.Eight).Ok, "choosing 8 is rejected");
            g.ChooseAce(1, false, Rank.Five);
            Check(g.CheckRank(Rank.Five).Legal && !g.CheckRank(Rank.Four).Legal, "next player must beat the Ace-as-5");
        }

        Section("Queen reverses");
        {
            var g = Table(4, 0, NoRuns);
            var hand = Give(g, 0, Rank.Queen, Rank.Queen);
            g.PlayCards(0, PlaySource.Hand, Ids(hand.Take(1)));
            Check(g.State.Direction == -1 && g.State.Current == 3, "one Queen: direction flips, player 4 is next");

            var g2 = Table(4);
            var hand2 = Give(g2, 0, Rank.Queen, Rank.Queen);
            g2.PlayCards(0, PlaySource.Hand, Ids(hand2));
            Check(g2.State.Direction == 1 && g2.State.Current == 1, "two Queens: no change");

            var g3 = Table(2);
            var hand3 = Give(g3, 0, Rank.Queen);
            g3.PlayCards(0, PlaySource.Hand, Ids(hand3));
            Check(g3.State.Current == 1, "2 players: the other player is still next");
        }

        Section("Multiple cards are optional and must match");
        {
            var g = Table(3);
            var hand = Give(g, 0, Rank.Eight, Rank.Eight, Rank.Eight, Rank.Nine);
            Check(!g.PlayCards(0, PlaySource.Hand, Ids(new[] { hand[0], hand[3] })).Ok, "8 + 9 together is rejected");
            g.PlayCards(0, PlaySource.Hand, Ids(hand.Take(1)));
            Check(g.State.Players[0].Hand.Count(c => c.Rank == Rank.Eight) == 2, "playing one 8 keeps the other two");
        }

        Section("Picking up");
        {
            var g = Table(3);
            Pile(g, Rank.Five, Rank.Ace);
            Give(g, 0, Rank.Four, Rank.Four);
            Check(g.MustPickUp(0), "no legal card means the player must pick up");
            var r = g.PickUp(0);
            Check(r.Ok && g.State.Players[0].Hand.Count == 4 && g.State.Discard.Count == 0, "whole pile goes into the hand");

            var g2 = Table(3, 0, new HouseRules { FaceDownRuns = false, PickUpByChoice = false });
            Pile(g2, Rank.Five);
            Give(g2, 0, Rank.Nine);
            Check(!g2.CanPickUp(0) && !g2.PickUp(0).Ok, "Pick up any time off: can't pick up when a card is playable");
        }

        Section("Pick up any time (by choice)");
        {
            var g = Table(3);
            Pile(g, Rank.King, Rank.Queen);
            Give(g, 0, Rank.Two, Rank.Ten);
            Check(!g.MustPickUp(0) && g.CanPickUpByChoice(0) && g.CanPickUp(0), "holding a playable 2: may still choose to pick up");
            var r = g.PickUp(0);
            var collected = r.Events.FirstOrDefault(e => e.Type == GameEventType.PileCollected);
            Check(r.Ok && g.State.Players[0].Hand.Count == 4 && g.State.Discard.Count == 0, "the whole pile goes into the hand");
            Check(collected != null && collected.Count == 1, "the event says it was by choice");
            Check(g.State.Current == 1, "play passes on, as with any pick-up");

            var forced = Table(3);
            Pile(forced, Rank.King);
            Give(forced, 0, Rank.Four);
            var fr = forced.PickUp(0);
            Check(fr.Ok && fr.Events.First(e => e.Type == GameEventType.PileCollected).Count == 0, "a forced pick-up isn't marked as by choice");

            var empty = Table(3);
            Give(empty, 0, Rank.Nine);
            Check(!empty.CanPickUp(0) && !empty.PickUp(0).Ok, "nothing to pick up on an empty pile");

            var notMine = Table(3);
            Pile(notMine, Rank.Five);
            Give(notMine, 1, Rank.Nine);
            Check(!notMine.CanPickUpByChoice(1) && !notMine.PickUp(1).Ok, "only on your own turn");

            var faceUp = Table(3);
            Pile(faceUp, Rank.Five);
            faceUp.State.Players[0].FaceUp[0] = C(Rank.Nine);
            Check(!faceUp.CanPickUpByChoice(0) && !faceUp.PickUp(0, 0).Ok, "not from face-up cards (only while you have a hand)");

            var seven = Table(3);
            Pile(seven, Rank.Seven);
            seven.State.Players[0].Hand.Add(C(Rank.Five));
            seven.State.Phase = GamePhase.AwaitingSevenCall;
            Check(!seven.CanPickUpByChoice(0), "not while a choice (7 / Ace) is waiting");

            // Bots always play when they can (the option is for people).
            bool botPickedUp = false;
            var rng = new Random(7);
            foreach (BotLevel level in new[] { BotLevel.Easy, BotLevel.Normal, BotLevel.Hard })
                for (int k = 0; k < 200; k++)
                {
                    var bg = Table(3);
                    Pile(bg, Rank.King, Rank.Queen);
                    Give(bg, 0, Rank.Two, Rank.Ten);
                    if (BotBrain.Decide(bg, 0, rng, level).Type == BotMoveType.PickUp) botPickedUp = true;
                }
            Check(!botPickedUp, "bots never pick up when they could play");
        }

        Section("3 copies the card below it, value and power");
        {
            var g = Table(3);
            Pile(g, Rank.Eight);
            var h = Give(g, 0, Rank.Three, Rank.Four);
            var r = g.PlayCards(0, PlaySource.Hand, Ids(h.Take(1)));
            Check(r.Ok && r.Events.Any(e => e.Type == GameEventType.PlayersSkipped) && g.State.Current == 2, "a 3 on an 8 skips like an 8");
            Check(!g.CheckRank(Rank.Seven).Legal && g.CheckRank(Rank.Eight).Legal, "...and the next player must beat an 8");

            var q = Table(3);
            Pile(q, Rank.Queen);
            var qh = Give(q, 0, Rank.Three);
            var qr = q.PlayCards(0, PlaySource.Hand, Ids(qh));
            Check(qr.Ok && qr.Events.Any(e => e.Type == GameEventType.DirectionReversed) && q.State.Direction == -1 && q.State.Current == 2,
                "a 3 on a Queen reverses play");

            var hi = Table(3);
            Pile(hi, Rank.Seven);
            hi.State.ActiveSeven = SevenCall.Higher;
            Check(!hi.CheckRank(Rank.Three).Legal, "a 3 can't go on a HIGHER 7");
            var lo = Table(3);
            Pile(lo, Rank.Seven);
            lo.State.ActiveSeven = SevenCall.Lower;
            var lh = Give(lo, 0, Rank.Three);
            Check(lo.CheckRank(Rank.Three).Legal && lo.PlayCards(0, PlaySource.Hand, Ids(lh)).Ok && lo.State.Phase == GamePhase.AwaitingSevenCall,
                "a 3 on a LOWER 7 copies the 7: its player calls again");

            var em = Table(3);
            var eh = Give(em, 0, Rank.Three);
            em.PlayCards(0, PlaySource.Hand, Ids(eh));
            Check(em.State.Current == 1 && em.Requirement() == "3 or higher", "on an empty pile a 3 is just a 3");

            var four = Table(3);
            Pile(four, Rank.Nine);
            var fh = Give(four, 0, Rank.Nine, Rank.Nine, Rank.Three, Rank.King);
            var fr = four.PlayCards(0, PlaySource.Hand, Ids(fh.Take(3)));
            Check(fr.Ok && fr.Events.Any(ev => ev.Type == GameEventType.PileBurned) && four.State.Current == 0,
                "9 + 9 9 3: the 3 counts as a 9, four of a kind burns, same player again");

            var two = Table(3);
            Pile(two, Rank.Two);
            var th = Give(two, 0, Rank.Three);
            var tr = two.PlayCards(0, PlaySource.Hand, Ids(th));
            Check(tr.Ok && tr.Events.Any(ev => ev.Type == GameEventType.Reset) && two.CheckRank(Rank.Four).Legal, "a 3 on a 2 resets like a 2");

            var mix = Table(3);
            var mh = Give(mix, 0, Rank.Nine, Rank.Eight, Rank.Three);
            Check(!mix.PlayCards(0, PlaySource.Hand, Ids(mh)).Ok, "9 + 8 + 3 together is still rejected");

            var ace = Table(3);
            Pile(ace, Rank.Ace);
            ace.State.AceValue = Rank.Queen;
            var ah = Give(ace, 0, Rank.Three);
            var ar = ace.PlayCards(0, PlaySource.Hand, Ids(ah));
            Check(ar.Ok && ace.State.Phase == GamePhase.Playing && !ace.CheckRank(Rank.Jack).Legal && ace.CheckRank(Rank.Queen).Legal,
                "a 3 on an Ace-as-Queen is a Queen too (no new Ace choice)");

            var off = Table(3, 0, new HouseRules { ThreeCopies = false });
            Pile(off, Rank.Eight);
            Check(!off.CheckRank(Rank.Three).Legal, "with 3 copies switched off, a 3 is a plain low card");
        }

        Section("Face-down runs: keep turning over cards of the same rank");
        runsByDefault = true;
        {
            var g = Table(3);
            Pile(g, Rank.Five);
            var me = g.State.Players[0];
            me.FaceDown[0] = C(Rank.Nine); me.FaceDown[1] = C(Rank.Nine); me.FaceDown[2] = C(Rank.Four);
            g.PlayFaceDown(0, 0);
            Check(g.State.Phase == GamePhase.FaceDownRun && g.State.ActingPlayer == 0, "after a face-down 9 the player may keep going");
            g.PlayFaceDown(0, 1);
            Check(g.State.Phase == GamePhase.FaceDownRun && g.State.PendingCount == 2, "a second 9 is played too");
            Check(!g.EndFaceDownRun(0).Ok && g.State.Phase == GamePhase.FaceDownRun, "once face-down cards are being turned over, the player can't stop (no END TURN)");
            var end = g.PlayFaceDown(0, 2);
            Check(end.Ok && g.State.Phase == GamePhase.Playing && g.State.Current == 1 && g.State.Discard.Count(c => c.Rank == Rank.Nine) == 2 && me.Hand.Any(c => c.Rank == Rank.Four),
                "the run ends when a card doesn't match: it goes into the hand and play passes on, with both 9s on the pile");

            var miss = Table(3);
            Pile(miss, Rank.Five);
            var mm = miss.State.Players[0];
            mm.FaceDown[0] = C(Rank.Nine); mm.FaceDown[1] = C(Rank.Four); mm.FaceDown[2] = C(Rank.Six);
            miss.PlayFaceDown(0, 0);
            var mr = miss.PlayFaceDown(0, 1);
            Check(mr.Ok && mr.Events.Any(ev => ev.Type == GameEventType.FaceDownTaken) && mm.Hand.Any(c => c.Rank == Rank.Four)
                  && miss.State.Phase == GamePhase.Playing && miss.State.Current == 1, "a card that doesn't match goes into the hand and play passes on");

            var three = Table(4);
            var tm = three.State.Players[0];
            tm.FaceDown[0] = C(Rank.Eight); tm.FaceDown[1] = C(Rank.Three); tm.FaceDown[2] = C(Rank.King);
            three.PlayFaceDown(0, 0);
            three.PlayFaceDown(0, 1);
            Check(three.State.Phase == GamePhase.FaceDownRun && tm.Hand.Exists(c => c.Rank == Rank.Three) && three.TopRunLength() == 1,
                "a face-down 3 turned over in a run of 8s goes into the hand, and the player is asked: play it or keep it");
            Check(!three.PlayFaceDown(0, 2).Ok, "while the 3 is waiting, no more face-down cards are turned over");
            three.PlayCards(0, PlaySource.Hand, new List<int> { tm.Hand.First(c => c.Rank == Rank.Three).Id });
            Check(!three.EndFaceDownRun(0).Ok, "after playing the 3, the player is back on face-down cards and must turn over the next");
            var tr = three.PlayFaceDown(0, 2); // a King: into the hand, and the run (8 + 3) ends
            Check(tr.Events.Any(ev => ev.Type == GameEventType.PlayersSkipped && ev.Count == 2) && three.State.Current == 3,
                "play it: 8 then a 3 (copying it) is two 8s: two players skipped");

            var keep3 = Table(4);
            var k3 = keep3.State.Players[0];
            k3.FaceDown[0] = C(Rank.Eight); k3.FaceDown[1] = C(Rank.Three); k3.FaceDown[2] = C(Rank.King);
            keep3.PlayFaceDown(0, 0);
            keep3.PlayFaceDown(0, 1);
            var k3r = keep3.EndFaceDownRun(0);
            Check(k3r.Events.Any(ev => ev.Type == GameEventType.PlayersSkipped && ev.Count == 1) && keep3.State.Current == 2 && k3.Hand.Exists(c => c.Rank == Rank.Three),
                "keep it (END TURN): the 3 stays in the hand and the single 8 skips one player");

            var burn = Table(3);
            Pile(burn, Rank.Nine, Rank.Nine);
            var bm = burn.State.Players[0];
            bm.FaceDown[0] = C(Rank.Nine); bm.FaceDown[1] = C(Rank.Nine); bm.FaceDown[2] = C(Rank.Four);
            burn.PlayFaceDown(0, 0);
            var br = burn.PlayFaceDown(0, 1);
            Check(br.Events.Any(ev => ev.Type == GameEventType.PileBurned) && burn.State.Phase == GamePhase.Playing && burn.State.Current == 0,
                "a run that makes four of a kind burns the pile: same player again");

            var last = Table(3);
            var lm = last.State.Players[0];
            lm.FaceDown[0] = C(Rank.Nine); lm.FaceDown[1] = C(Rank.Nine); lm.FaceDown[2] = null;
            last.PlayFaceDown(0, 0);
            last.PlayFaceDown(0, 1);
            Check(last.State.Phase == GamePhase.Playing && lm.IsFinished, "turning over the last card ends the run (and the player is out)");

            var off = Table(3, 0, new HouseRules { FaceDownRuns = false });
            var om = off.State.Players[0];
            om.FaceDown[0] = C(Rank.Nine); om.FaceDown[1] = C(Rank.Nine);
            off.PlayFaceDown(0, 0);
            Check(off.State.Phase == GamePhase.Playing && off.State.Current == 1, "with runs switched off, one face-down card per go");

            // Finishing the face-up row: the player may turn over face-down cards to carry the run on.
            var up = Table(3);
            Pile(up, Rank.Five);
            var um = up.State.Players[0];
            var lastUp = C(Rank.Nine);
            um.FaceUp[0] = lastUp;
            um.FaceDown[0] = C(Rank.Nine); um.FaceDown[1] = C(Rank.Four);
            var ur = up.PlayCards(0, PlaySource.FaceUp, new List<int> { lastUp.Id });
            Check(ur.Ok && up.State.Phase == GamePhase.FaceDownRun && up.State.ActingPlayer == 0 && up.State.RunRank == Rank.Nine,
                "playing the last face-up card lets the player try a face-down card");
            up.PlayFaceDown(0, 0);
            Check(up.State.Phase == GamePhase.FaceDownRun && up.State.PendingCount == 2, "a matching face-down card joins the run");
            var um2 = up.PlayFaceDown(0, 1);
            Check(um2.Events.Any(ev => ev.Type == GameEventType.FaceDownTaken) && um.Hand.Any(c => c.Rank == Rank.Four)
                  && up.State.Phase == GamePhase.Playing && up.State.Current == 1, "a face-down card that doesn't match goes into the hand");

            var stop = Table(3);
            var sm = stop.State.Players[0];
            var sUp = C(Rank.Six);
            sm.FaceUp[0] = sUp;
            stop.PlayCards(0, PlaySource.FaceUp, new List<int> { sUp.Id });
            var se = stop.EndFaceDownRun(0);
            Check(!se.Ok && stop.State.Phase == GamePhase.FaceDownRun && stop.MustTurnOver(0),
                "once on the face-down cards there's no ending the turn: a face-down card must be turned over");

            var notLast = Table(3);
            var nm = notLast.State.Players[0];
            var nUp = C(Rank.Six);
            nm.FaceUp[0] = nUp; nm.FaceUp[1] = C(Rank.King);
            notLast.PlayCards(0, PlaySource.FaceUp, new List<int> { nUp.Id });
            Check(notLast.State.Phase == GamePhase.Playing && notLast.State.Current == 1, "with face-up cards left, play passes on as normal");

            // An Ace (here with a 3 copying it) as the last face-up cards: choose its value first, then the run.
            var ace = Table(3);
            Pile(ace, Rank.Five);
            var am = ace.State.Players[0];
            var upAce = C(Rank.Ace); var upThree = C(Rank.Three);
            am.FaceUp[0] = upAce; am.FaceUp[1] = upThree;
            am.FaceDown[0] = C(Rank.Six); am.FaceDown[1] = C(Rank.Nine);
            ace.PlayCards(0, PlaySource.FaceUp, new List<int> { upAce.Id, upThree.Id });
            Check(ace.State.Phase == GamePhase.AwaitingAceChoice && ace.State.PendingPlayer == 0,
                "an Ace on the last face-up play asks for its value straight away");
            var ac = ace.ChooseAce(0, false, Rank.King);
            Check(ac.Ok && ace.State.Phase == GamePhase.FaceDownRun && ace.State.AceValue == Rank.King && ace.State.RunRank == Rank.Ace,
                "after choosing, the player may turn over face-down cards");
            var miss6 = ace.PlayFaceDown(0, 0);
            Check(miss6.Ok && am.Hand.Any(c => c.Rank == Rank.Six) && ace.State.Phase == GamePhase.Playing && ace.State.Current == 1
                  && ace.State.AceValue == Rank.King && !miss6.Events.Any(ev => ev.Type == GameEventType.AceChoiceNeeded),
                "a 6 that doesn't match goes into the hand, the Ace keeps its value and nothing is asked again");

            var aceBurn = Table(3);
            Pile(aceBurn, Rank.Five);
            var abm = aceBurn.State.Players[0];
            var abUp = C(Rank.Ace);
            abm.FaceUp[0] = abUp;
            abm.FaceDown[0] = C(Rank.Six); abm.FaceDown[1] = C(Rank.Nine);
            aceBurn.PlayCards(0, PlaySource.FaceUp, new List<int> { abUp.Id });
            var ab = aceBurn.ChooseAce(0, true);
            Check(ab.Ok && ab.Events.Any(ev => ev.Type == GameEventType.PileBurned) && aceBurn.State.Phase == GamePhase.Playing && aceBurn.State.Current == 0,
                "burning with the Ace burns at once (no run), and the player goes again");

            // Aces join sets like 3s: J J A is three Jacks.
            var wild = Table(3);
            Pile(wild, Rank.Five);
            wild.State.DrawPile.Add(C(Rank.Four)); // a deck left, so no run
            var wj = Give(wild, 0, Rank.Jack, Rank.Jack, Rank.Ace);
            var wr = wild.PlayCards(0, PlaySource.Hand, Ids(wj));
            Check(wr.Ok && wild.State.Phase == GamePhase.Playing && wild.State.Current == 1 && wild.State.EffectiveTopRank == Rank.Jack
                  && wild.TopRunLength() == 3 && !wr.Events.Any(ev => ev.Type == GameEventType.AceChoiceNeeded),
                "J J A is three Jacks: no Ace question, the next player must beat a Jack");

            // The hand runs out (deck gone): carry the run on from the face-up row. J J A + a face-up J burns.
            var jj = Table(3);
            Pile(jj, Rank.Two);
            var jm = jj.State.Players[0];
            var upJack = C(Rank.Jack);
            jm.FaceUp[0] = upJack; jm.FaceUp[1] = C(Rank.Queen); jm.FaceUp[2] = C(Rank.Eight);
            var jh = Give(jj, 0, Rank.Jack, Rank.Jack, Rank.Ace);
            jj.PlayCards(0, PlaySource.Hand, Ids(jh));
            Check(jj.State.Phase == GamePhase.FaceDownRun && jj.State.ActingPlayer == 0 && jj.State.RunRank == Rank.Jack,
                "emptying the hand with a Jack in the face-up row lets the player carry the run on");
            var jb = jj.PlayCards(0, PlaySource.FaceUp, new List<int> { upJack.Id });
            Check(jb.Ok && jb.Events.Any(ev => ev.Type == GameEventType.PileBurned) && jj.State.Phase == GamePhase.Playing && jj.State.Current == 0,
                "the face-up Jack makes four Jacks: the pile burns and the player goes again");

            var wrong = Table(3);
            Pile(wrong, Rank.Two);
            var wm = wrong.State.Players[0];
            var wUp = C(Rank.Jack); var wQ = C(Rank.Queen);
            wm.FaceUp[0] = wUp; wm.FaceUp[1] = wQ;
            wrong.PlayCards(0, PlaySource.Hand, Ids(Give(wrong, 0, Rank.Jack)));
            Check(!wrong.PlayCards(0, PlaySource.FaceUp, new List<int> { wQ.Id }).Ok, "a face-up card that doesn't match can't carry the run on");
            var wEnd = wrong.EndFaceDownRun(0);
            Check(wEnd.Ok && wrong.State.Current == 1 && wm.FaceUpCount == 2, "END TURN keeps the face-up cards");

            var noMatch = Table(3);
            var nmm = noMatch.State.Players[0];
            nmm.FaceUp[0] = C(Rank.Three); nmm.FaceUp[1] = C(Rank.King);
            noMatch.PlayCards(0, PlaySource.Hand, Ids(Give(noMatch, 0, Rank.Nine)));
            Check(noMatch.State.Phase == GamePhase.Playing && noMatch.State.Current == 1,
                "no matching face-up card (a lone 3 wouldn't make four): play passes as normal");

            // Hand, then face-up, then face-down: one long run.
            var chain = Table(3);
            Pile(chain, Rank.Four);
            var cm = chain.State.Players[0];
            var cUp = C(Rank.Six);
            cm.FaceUp[0] = cUp;
            cm.FaceDown[0] = C(Rank.Ace); cm.FaceDown[1] = C(Rank.King);
            chain.PlayCards(0, PlaySource.Hand, Ids(Give(chain, 0, Rank.Six)));
            chain.PlayCards(0, PlaySource.FaceUp, new List<int> { cUp.Id });
            Check(chain.State.Phase == GamePhase.FaceDownRun && cm.FaceUpCount == 0, "with the face-up row empty, the run carries on face down");
            chain.PlayFaceDown(0, 0); // an Ace (not the last card, and no four of a kind): the player chooses
            Check(chain.State.Phase == GamePhase.FaceDownRun && chain.State.ActingPlayer == 0 && cm.Hand.Exists(c => c.Rank == Rank.Ace) && chain.TopRunLength() == 2,
                "a face-down Ace turned over in a run of 6s goes into the hand, and the player is asked: play it or keep it");
            Check(!chain.PlayFaceDown(0, 1).Ok, "while the Ace is waiting, no more face-down cards are turned over");
            chain.EndFaceDownRun(0);
            Check(chain.State.Current == 1 && chain.State.EffectiveTopRank == Rank.Six && cm.Hand.Exists(c => c.Rank == Rank.Ace),
                "keep it (END TURN): the Ace stays in the hand and the next player must beat a 6");

            var chainPlay = Table(3);
            Pile(chainPlay, Rank.Four);
            var cpm = chainPlay.State.Players[0];
            cpm.FaceDown[0] = C(Rank.Ace); cpm.FaceDown[1] = C(Rank.King);
            chainPlay.PlayCards(0, PlaySource.Hand, Ids(Give(chainPlay, 0, Rank.Six)));
            chainPlay.PlayFaceDown(0, 0);
            var offered = cpm.Hand.First(c => c.Rank == Rank.Ace);
            var playIt = chainPlay.PlayCards(0, PlaySource.Hand, new List<int> { offered.Id });
            Check(playIt.Ok && chainPlay.TopRunLength() == 2 && chainPlay.State.Phase == GamePhase.FaceDownRun && cpm.Hand.Count == 0,
                "play it: the Ace joins the run of 6s and the player can turn over the next face-down card");

            // ...but an Ace that makes four of a kind still joins (and burns).
            var quadAce = Table(3);
            Pile(quadAce, Rank.Four, Rank.Six, Rank.Six);
            var quadP = quadAce.State.Players[0];
            quadP.FaceDown[0] = C(Rank.Ace); quadP.FaceDown[1] = C(Rank.King);
            quadAce.PlayCards(0, PlaySource.Hand, Ids(Give(quadAce, 0, Rank.Six)));
            quadAce.PlayFaceDown(0, 0);
            Check(quadAce.State.Phase == GamePhase.FaceDownRun && quadP.Hand.Exists(c => c.Rank == Rank.Ace),
                "a face-down Ace that would make four of a kind is offered too, never played for you");
            quadAce.PlayCards(0, PlaySource.Hand, quadP.Hand.Select(c => c.Id).ToList());
            Check(quadAce.State.Discard.Count == 0 && quadAce.State.Current == 0, "play it: four of a kind burns the pile and they go again");

            // The player's report: a Queen, then an Ace as the very last card was played (and won) without asking.
            foreach (Rank lastRank in new[] { Rank.Ace, Rank.Three })
            {
                PalaceGame LastCard()
                {
                    var g = Table(3);
                    var p = g.State.Players[0];
                    p.FaceDown[0] = C(Rank.Queen); p.FaceDown[1] = C(lastRank); p.FaceDown[2] = null;
                    g.PlayFaceDown(0, 0);
                    g.PlayFaceDown(0, 1);
                    return g;
                }
                var ask = LastCard();
                Check(ask.State.Phase == GamePhase.FaceDownRun && ask.State.ActingPlayer == 0 && !ask.State.Players[0].IsFinished && ask.State.Players[0].Hand.Count == 1,
                    lastRank + " as the last card: the player is asked, it isn't played for them");
                ask.PlayCards(0, PlaySource.Hand, ask.State.Players[0].Hand.Select(c => c.Id).ToList());
                Check(ask.State.Players[0].IsFinished, lastRank + " as the last card: play it and they're out");
                var keepLast = LastCard();
                Check(keepLast.EndFaceDownRun(0).Ok && !keepLast.State.Players[0].IsFinished && keepLast.State.Players[0].Hand.Count == 1 && keepLast.State.Current != 0,
                    lastRank + " as the last card: keep it and play passes on");
                foreach (BotLevel lv in new[] { BotLevel.Easy, BotLevel.Normal, BotLevel.Hard })
                {
                    var botLast = LastCard();
                    BotBrain.Execute(botLast, 0, BotBrain.Decide(botLast, 0, new Random(1), lv));
                    Check(botLast.State.Players[0].IsFinished, lv + " bot plays a " + lastRank + " that is its last card and goes out");
                }
            }

            Section("8s can be passed on (house rule)");
            {
                // Four players: P0 plays an 8 at P1, who holds an 8.
                var pass = Table(4, 0, NoRuns);
                Pile(pass, Rank.Five);
                Give(pass, 1, Rank.Eight, Rank.Nine);
                pass.PlayCards(0, PlaySource.Hand, Ids(Give(pass, 0, Rank.Eight)));
                Check(pass.State.Phase == GamePhase.AwaitingSkipResponse && pass.State.PendingPlayer == 1 && pass.State.ActingPlayer == 1,
                    "an 8 aimed at a player holding an 8: they get to answer");
                Check(!pass.PassSkipOn(1, PlaySource.Hand, pass.State.Players[1].Hand.Where(c => c.Rank == Rank.Nine).Select(c => c.Id).ToList()).Ok,
                    "only 8s can pass it on");
                var pr = pass.PlayCards(1, PlaySource.Hand, pass.State.Players[1].Hand.Where(c => c.Rank == Rank.Eight).Select(c => c.Id).ToList());
                var skippedEv = pr.Events.FirstOrDefault(e => e.Type == GameEventType.PlayersSkipped);
                Check(pr.Ok && skippedEv != null && skippedEv.Players.SequenceEqual(new[] { 2, 3 }) && pass.State.Current == 0,
                    "passed on: the two skips land on P2 and P3, and P0 plays next");

                // Taking the skip: as normal.
                var take = Table(4, 0, NoRuns);
                Pile(take, Rank.Five);
                Give(take, 1, Rank.Eight);
                take.PlayCards(0, PlaySource.Hand, Ids(Give(take, 0, Rank.Eight)));
                var takeRes = take.DeclineSkip(1);
                Check(takeRes.Ok && take.State.Current == 2 && take.State.Players[1].Hand.Count == 1, "taking the skip: P1 is skipped and keeps their 8");

                // A chain: P2 has an 8 too, and passes it on again.
                var chain8 = Table(4, 0, NoRuns);
                Pile(chain8, Rank.Five);
                Give(chain8, 1, Rank.Eight);
                Give(chain8, 2, Rank.Eight);
                chain8.PlayCards(0, PlaySource.Hand, Ids(Give(chain8, 0, Rank.Eight)));
                chain8.PlayCards(1, PlaySource.Hand, Ids(chain8.State.Players[1].Hand));
                Check(chain8.State.Phase == GamePhase.AwaitingSkipResponse && chain8.State.PendingPlayer == 2 && chain8.State.PendingCount == 2,
                    "passed on to a player who also holds an 8: they can pass it on again");
                chain8.PlayCards(2, PlaySource.Hand, Ids(chain8.State.Players[2].Hand));
                Check(chain8.State.Current == 2 || chain8.State.Current == 3 || chain8.State.Discard.Count == 0,
                    "three 8s passed along: three skips after P2 (or a burn if four 8s are in a row)");
                Check(chain8.State.Phase == GamePhase.Playing, "the chain ends when no one else can answer");

                // 1v1: passing it back means you go again.
                var duel = Table(2, 0, NoRuns);
                Pile(duel, Rank.Five);
                Give(duel, 1, Rank.Eight, Rank.King);
                duel.PlayCards(0, PlaySource.Hand, Ids(Give(duel, 0, Rank.Eight, Rank.Four).Take(1)));
                Check(duel.State.Phase == GamePhase.AwaitingSkipResponse, "1v1: the 8 can be answered too");
                duel.PlayCards(1, PlaySource.Hand, duel.State.Players[1].Hand.Where(c => c.Rank == Rank.Eight).Select(c => c.Id).ToList());
                Check(duel.State.Current == 1, "1v1: passing the 8 back skips the other player, so you go again");

                // Play-test bug: 3 players.
                var three8 = Table(3, 0, NoRuns);
                Pile(three8, Rank.Five);
                var p0Eights = Give(three8, 0, Rank.Eight, Rank.Eight, Rank.King);
                var p1Ace = Give(three8, 1, Rank.Ace, Rank.Nine);
                Give(three8, 2, Rank.Nine);
                three8.PlayCards(0, PlaySource.Hand, Ids(p0Eights.Take(1)));
                var aceRes = three8.PlayCards(1, PlaySource.Hand, Ids(p1Ace.Take(1)));
                Check(aceRes.Ok && aceRes.Events.Any(e => e.Type == GameEventType.PlayersSkipped && e.Players.SequenceEqual(new[] { 2 })),
                    "3 players: the Ace passes it on, P2 (no 8) is skipped first");
                Check(three8.State.Phase == GamePhase.AwaitingSkipResponse && three8.State.PendingPlayer == 0 && three8.State.PendingCount == 1,
                    "3 players: then P0, next in line to be skipped, holds an 8 and gets to pass it on");
                var backRes = three8.PlayCards(0, PlaySource.Hand, Ids(p0Eights.Skip(1).Take(1)));
                var backSkip = backRes.Events.FirstOrDefault(e => e.Type == GameEventType.PlayersSkipped);
                Check(backRes.Ok && backSkip != null && backSkip.Players.SequenceEqual(new[] { 1, 2 }) && three8.State.Current == 0,
                    "3 players: P0 passes it back: the two skips land on P1 and P2, and P0 goes again");

                // Taking the skip doesn't stop the players after you from passing it on.
                var later = Table(4, 0, NoRuns);
                Pile(later, Rank.Five);
                Give(later, 1, Rank.Eight);
                Give(later, 2, Rank.Eight);
                later.PlayCards(0, PlaySource.Hand, Ids(Give(later, 0, Rank.Eight, Rank.Eight)));   // two skips: P1 and P2
                Check(later.State.PendingPlayer == 1, "two skips: P1 is asked first");
                later.DeclineSkip(1);
                Check(later.State.Phase == GamePhase.AwaitingSkipResponse && later.State.PendingPlayer == 2 && later.State.PendingCount == 1,
                    "P1 takes the skip: P2, also about to be skipped, is asked next");
                later.DeclineSkip(2);
                Check(later.State.Phase == GamePhase.Playing && later.State.Current == 3, "both take it: P3 plays next");

                // No 8 to answer with, or the rule off: a normal skip.
                var none = Table(4, 0, NoRuns);
                Pile(none, Rank.Five);
                Give(none, 1, Rank.Nine);
                none.PlayCards(0, PlaySource.Hand, Ids(Give(none, 0, Rank.Eight)));
                Check(none.State.Phase == GamePhase.Playing && none.State.Current == 2, "no 8 to answer with: skipped as normal");
                var passOff = Table(4, 0, new HouseRules { FaceDownRuns = false, EightCounters = false });
                Pile(passOff, Rank.Five);
                Give(passOff, 1, Rank.Eight);
                passOff.PlayCards(0, PlaySource.Hand, Ids(Give(passOff, 0, Rank.Eight)));
                Check(passOff.State.Phase == GamePhase.Playing && passOff.State.Current == 2, "rule off: skipped as normal even with an 8");

                // Bots answer: a Hard bot always passes it on.
                var botPass = Table(4, 0, NoRuns);
                Pile(botPass, Rank.Five);
                Give(botPass, 1, Rank.Eight);
                botPass.PlayCards(0, PlaySource.Hand, Ids(Give(botPass, 0, Rank.Eight)));
                var botMove = BotBrain.Decide(botPass, 1, new Random(3), BotLevel.Hard);
                Check(botMove.Type == BotMoveType.PlayCards && BotBrain.Execute(botPass, 1, botMove).Ok && botPass.State.Phase == GamePhase.Playing,
                    "a Hard bot passes the skip on with its 8");
            }

            // Drawing a match from the deck carries the run on: play a Jack, draw a Jack, play that too.
            var draw = Table(3);
            Pile(draw, Rank.Five);
            draw.State.DrawPile.Add(C(Rank.Four));
            draw.State.DrawPile.Add(C(Rank.Jack));            // drawn first (the top of the deck)
            var dh = Give(draw, 0, Rank.Jack, Rank.Six, Rank.King);
            draw.PlayCards(0, PlaySource.Hand, Ids(dh.Take(1)));
            var dm = draw.State.Players[0];
            Card drawnJack = dm.Hand.FirstOrDefault(c => c.Rank == Rank.Jack);
            Check(draw.State.Phase == GamePhase.FaceDownRun && draw.State.ActingPlayer == 0 && draw.State.RunRank == Rank.Jack && drawnJack.Rank == Rank.Jack,
                "a Jack drawn straight after playing a Jack: the player may play it too");
            var dr = draw.PlayCards(0, PlaySource.Hand, new List<int> { drawnJack.Id });
            Check(dr.Ok && draw.State.Discard.Count(c => c.Rank == Rank.Jack) == 2 && dm.Hand.Count == 3
                  && draw.State.Phase == GamePhase.Playing && draw.State.Current == 1,
                "it's played, the hand is drawn back up (a 4, no match), and play passes on");

            var keep = Table(3);
            Pile(keep, Rank.Five);
            keep.State.DrawPile.Add(C(Rank.Four));
            var kh = Give(keep, 0, Rank.Jack, Rank.Jack, Rank.King);
            keep.PlayCards(0, PlaySource.Hand, Ids(kh.Take(1)));
            Check(keep.State.Phase == GamePhase.Playing && keep.State.Current == 1, "a Jack you kept back doesn't start a run (only a card just drawn)");

            var drawStop = Table(3);
            Pile(drawStop, Rank.Five);
            drawStop.State.DrawPile.Add(C(Rank.Jack));
            drawStop.PlayCards(0, PlaySource.Hand, Ids(Give(drawStop, 0, Rank.Jack, Rank.Six, Rank.King).Take(1)));
            var ds = drawStop.EndFaceDownRun(0);
            Check(ds.Ok && drawStop.State.Current == 1 && drawStop.State.Players[0].Hand.Count(c => c.Rank == Rank.Jack) == 1,
                "END TURN keeps the drawn Jack in the hand");

            // The bug report: the last hand card (cards picked up earlier) with no face-up cards left carries the run on face down: a 2.
            var lastTwo = Table(3);
            Pile(lastTwo, Rank.Six);
            var lt = lastTwo.State.Players[0];
            lt.FaceDown[0] = C(Rank.Ace);
            lastTwo.PlayCards(0, PlaySource.Hand, Ids(Give(lastTwo, 0, Rank.Two)));
            Check(lastTwo.State.Phase == GamePhase.FaceDownRun && lastTwo.State.ActingPlayer == 0,
                "a 2 as the last hand card (no face-up cards): the player may turn over their face-down card");
            lastTwo.PlayFaceDown(0, 0);
            Check(!lt.IsFinished && lt.Hand.Count == 1, "the face-down Ace is offered, not played for them");
            lastTwo.PlayCards(0, PlaySource.Hand, lt.Hand.Select(c => c.Id).ToList());
            Check(lt.IsFinished, "play it: the face-down Ace joins the 2s and the player is out");

            // The bug report: a card, then an Ace drawn (which would make four of a kind): the Ace is kept for later, no run prompt.
            var qa = Table(3);
            Pile(qa, Rank.Jack, Rank.Jack);
            qa.State.DrawPile.Add(C(Rank.Ace));
            qa.PlayCards(0, PlaySource.Hand, Ids(Give(qa, 0, Rank.Jack, Rank.Six, Rank.King).Take(1)));
            Check(qa.State.Phase == GamePhase.FaceDownRun && qa.State.ActingPlayer == 0 && qa.State.Players[0].Hand.Any(c => c.Rank == Rank.Ace),
                "a drawn Ace: the player is asked whether to play it for the run or keep it");
            qa.EndFaceDownRun(0);
            Check(qa.State.Phase == GamePhase.Playing && qa.State.Current == 1 && qa.State.Players[0].Hand.Any(c => c.Rank == Rank.Ace),
                "keep it: the Ace stays in the hand (to burn with later) and play passes on");

            var qp = Table(3);
            Pile(qp, Rank.Jack, Rank.Jack);
            qp.State.DrawPile.Add(C(Rank.Ace));
            qp.PlayCards(0, PlaySource.Hand, Ids(Give(qp, 0, Rank.Jack, Rank.Six, Rank.King).Take(1)));
            var drawnAce = qp.State.Players[0].Hand.First(c => c.Rank == Rank.Ace);
            var qpPlay = qp.PlayCards(0, PlaySource.Hand, new List<int> { drawnAce.Id });
            Check(qpPlay.Ok && qp.State.Discard.Count == 0 && qp.State.Current == 0,
                "play it: the drawn Ace makes four Jacks, which burns the pile, and the player goes again");

            var plainDraw = Table(3);
            Pile(plainDraw, Rank.Four);
            plainDraw.State.DrawPile.Add(C(Rank.Three));
            plainDraw.PlayCards(0, PlaySource.Hand, Ids(Give(plainDraw, 0, Rank.Five, Rank.Six, Rank.King).Take(1)));
            Check(plainDraw.State.Phase == GamePhase.Playing && plainDraw.State.Current == 1, "a drawn 3 still doesn't start a run");

            // A face-down 7: call higher / lower first, then turn over more 7s.
            var seven = Table(3);
            var s7 = seven.State.Players[0];
            s7.FaceDown[0] = C(Rank.Seven); s7.FaceDown[1] = C(Rank.Seven); s7.FaceDown[2] = C(Rank.King);
            seven.PlayFaceDown(0, 0);
            Check(seven.State.Phase == GamePhase.AwaitingSevenCall, "a face-down 7 asks higher or lower straight away");
            seven.DeclareSeven(0, SevenCall.Lower);
            Check(seven.State.Phase == GamePhase.FaceDownRun, "then the player may turn over more");
            seven.PlayFaceDown(0, 1);
            var s7end = seven.PlayFaceDown(0, 2); // a King: into the hand, and the run ends
            Check(s7end.Ok && seven.State.Phase == GamePhase.Playing && seven.State.Current == 1 && seven.ActiveSeven == SevenCall.Lower
                  && seven.State.Discard.Count(c => c.Rank == Rank.Seven) == 2 && !s7end.Events.Any(ev => ev.Type == GameEventType.SevenCallNeeded),
                "ending the run keeps the call (LOWER) without asking again");
        }

        runsByDefault = false;
        Section("Card powers can be switched off (House rules)");
        {
            var two = Table(3, 0, new HouseRules { TwoResets = false, FaceDownRuns = false });
            Pile(two, Rank.Five);
            Check(!two.CheckRank(Rank.Two).Legal, "2 off: a 2 is the lowest card");

            var ten = Table(3, 0, new HouseRules { TenBurns = false, FaceDownRuns = false });
            Pile(ten, Rank.Jack);
            Check(!ten.CheckRank(Rank.Ten).Legal, "10 off: a 10 can't go on a Jack");
            var ten2 = Table(3, 0, new HouseRules { TenBurns = false, FaceDownRuns = false });
            Pile(ten2, Rank.Five);
            var t2 = Give(ten2, 0, Rank.Ten);
            var t2r = ten2.PlayCards(0, PlaySource.Hand, Ids(t2));
            Check(t2r.Ok && !t2r.Events.Any(ev => ev.Type == GameEventType.PileBurned) && ten2.State.Current == 1, "10 off: a 10 doesn't burn");

            var qn = Table(3, 0, new HouseRules { QueenReverses = false, FaceDownRuns = false });
            var qnh = Give(qn, 0, Rank.Queen);
            var qnr = qn.PlayCards(0, PlaySource.Hand, Ids(qnh));
            Check(!qnr.Events.Any(ev => ev.Type == GameEventType.DirectionReversed) && qn.State.Direction == 1 && qn.State.Current == 1, "Queen off: no reverse");

            var s7 = Table(3, 0, new HouseRules { SevenHigherLower = false, FaceDownRuns = false });
            var s7h = Give(s7, 0, Rank.Seven);
            s7.PlayCards(0, PlaySource.Hand, Ids(s7h));
            Check(s7.State.Phase == GamePhase.Playing && s7.State.Current == 1 && !s7.CheckRank(Rank.Six).Legal, "7 off: a plain 7, no call");

            var e8 = Table(3, 0, new HouseRules { EightSkips = false, FaceDownRuns = false });
            var e8h = Give(e8, 0, Rank.Eight);
            var e8r = e8.PlayCards(0, PlaySource.Hand, Ids(e8h));
            Check(!e8r.Events.Any(ev => ev.Type == GameEventType.PlayersSkipped) && e8.State.Current == 1, "8 off: no skip");

            var an = Table(3, 0, new HouseRules { AceChoice = false, FaceDownRuns = false });
            Pile(an, Rank.King);
            var anh = Give(an, 0, Rank.Ace);
            an.PlayCards(0, PlaySource.Hand, Ids(anh));
            Check(an.State.Phase == GamePhase.Playing && an.State.Current == 1 && !an.CheckRank(Rank.King).Legal, "Ace off: a plain high card, no choice");

            // The host's switches reach every phone.
            var rules = new HouseRules { TwoResets = false, ThreeCopies = true, SevenHigherLower = false, EightSkips = true,
                EightSkipsWithTwoLeft = false, TenBurns = false, QueenReverses = true, AceChoice = false, FaceDownRuns = false };
            var seats = new List<Palace.Net.LobbySeat> { new Palace.Net.LobbySeat { Name = "Host", Ready = true } };
            byte[] lobby = Palace.Net.NetProtocol.Lobby(seats, rules);
            var rd = new BinaryReader(new MemoryStream(lobby, 1, lobby.Length - 1));
            Palace.Net.NetProtocol.ReadLobby(rd);
            var m = Palace.Net.NetProtocol.ReadMode(rd);
            Check(m != null && !m.TwoResets && m.ThreeCopies && !m.SevenHigherLower && m.EightSkips && !m.EightSkipsWithTwoLeft
                  && !m.TenBurns && m.QueenReverses && !m.AceChoice && !m.FaceDownRuns, "the host's card powers reach every phone");
        }

        Section("Running out of time picks up the pile (multiplayer turn timer)");
        {
            var g = Table(3);
            Pile(g, Rank.Five, Rank.Six);
            Give(g, 0, Rank.Nine, Rank.Ten);
            var r = g.PickUpOnTimeout(0);
            Check(r.Ok && g.State.Players[0].Hand.Count == 4 && g.State.Discard.Count == 0, "the pile is taken even with playable cards");
            Check(r.Events[0].Type == GameEventType.TurnTimedOut, "the time-out is announced first");
            Check(g.State.Current == 1, "play passes on");
            Check(!g.PickUpOnTimeout(0).Ok, "only on your own turn");

            var g2 = Table(3);
            Give(g2, 0, Rank.Nine);
            Check(!g2.PickUpOnTimeout(0).Ok, "nothing to pick up: refused (a move is made for them instead)");
        }

        Section("Four of a kind in a row burns the pile (Q20)");
        {
            var g = Table(3);
            Pile(g, Rank.Three, Rank.Five, Rank.Five);
            var h = Give(g, 0, Rank.Five, Rank.Five, Rank.Nine);
            var r = g.PlayCards(0, PlaySource.Hand, Ids(h.Take(2)));
            Check(r.Ok && r.Events.Any(e => e.Type == GameEventType.PileBurned) && g.State.Discard.Count == 0, "two 5s on two 5s: four in a row burns");
            Check(g.State.Current == 0, "the player who completed the four goes again");

            var g2 = Table(3);
            Pile(g2, Rank.Six, Rank.Six, Rank.Six);
            var h2 = Give(g2, 0, Rank.Six, Rank.King);
            g2.PlayCards(0, PlaySource.Hand, Ids(h2.Take(1)));
            Check(g2.State.Discard.Count == 0 && g2.State.Current == 0, "a single 6 on three 6s (played by others) burns too");

            var g3 = Table(3);
            Pile(g3, Rank.Seven, Rank.Seven);
            var h3 = Give(g3, 0, Rank.Seven, Rank.Seven, Rank.Four);
            g3.PlayCards(0, PlaySource.Hand, Ids(h3.Take(2)));
            Check(g3.State.Phase == GamePhase.Playing && g3.State.Discard.Count == 0, "four 7s burn instead of asking HIGHER / LOWER");

            var g4 = Table(3);
            Pile(g4, Rank.Five, Rank.Nine, Rank.Nine);
            var h4 = Give(g4, 0, Rank.Nine, Rank.Four);
            g4.PlayCards(0, PlaySource.Hand, Ids(h4.Take(1)));
            Check(g4.State.Discard.Count == 4 && g4.State.Current == 1, "three in a row doesn't burn");

            var g5 = Table(3);
            g5.Rules.FourOfAKindBurns = false;
            Pile(g5, Rank.Five, Rank.Five, Rank.Five);
            var h5 = Give(g5, 0, Rank.Five, Rank.Four);
            g5.PlayCards(0, PlaySource.Hand, Ids(h5.Take(1)));
            Check(g5.State.Discard.Count == 4, "switch off: no burn");

            // The computers use it: they finish a four when they can.
            var g6 = Table(3);
            Pile(g6, Rank.Eight, Rank.Eight);
            Give(g6, 0, Rank.Eight, Rank.Eight, Rank.Four, Rank.Jack);
            var move = BotBrain.Decide(g6, 0, new Random(3), BotLevel.Normal);
            Check(move.Type == BotMoveType.PlayCards && move.CardIds.Count == 2 && BotBrain.Execute(g6, 0, move).Events.Any(e => e.Type == GameEventType.PileBurned),
                "a Normal computer completes four 8s to burn (instead of playing its cheaper card)");

            // Hard computers don't leave three of a kind on top for the next player to finish.
            var g7 = Table(3);
            Pile(g7, Rank.Four, Rank.Six, Rank.Six);
            Give(g7, 0, Rank.Six, Rank.Nine, Rank.Jack);
            var hard = BotBrain.Decide(g7, 0, new Random(9), BotLevel.Hard);
            int sixes = hard.CardIds.Count(id => g7.State.Players[0].Hand.First(c => c.Id == id).Rank == Rank.Six);
            Check(hard.Type == BotMoveType.PlayCards && sixes == 0, "a Hard computer avoids making three 6s in a row");
        }

        Section("Stuck on face-up cards: take one face-up card with the pile (Q11)");
        {
            var g = Table(3);
            var p = g.State.Players[0];
            Pile(g, Rank.Jack, Rank.King);
            p.FaceUp[0] = C(Rank.Nine); p.FaceUp[1] = C(Rank.Five); p.FaceUp[2] = C(Rank.Eight);
            Check(g.MustPickUp(0) && g.PickUpNeedsFaceUpChoice(0), "no playable face-up card: a choice is needed");
            Check(!g.PickUp(0).Ok, "picking up without choosing a face-up card is refused");
            Card five = p.FaceUp[1].Value;
            var r = g.PickUp(0, 1);
            Check(r.Ok && p.Hand.Count == 3 && p.Hand.Contains(five) && !p.FaceUp[1].HasValue && p.FaceUpCount == 2,
                "the chosen face-up card and the pile go into the hand");
            Check(r.Events[0].Type == GameEventType.FaceUpTaken && r.Events[1].Type == GameEventType.PileCollected, "events: card taken, then pile");
            Check(g.State.Current == 1 && p.ActiveSource == PlaySource.Hand, "turn passes; you're back to playing from your hand");

            var g2 = Table(3);
            g2.Rules.FaceUpPickUpTakesOne = false;
            var p2 = g2.State.Players[0];
            Pile(g2, Rank.King);
            p2.FaceUp[0] = C(Rank.Four);
            Check(g2.PickUp(0).Ok && p2.Hand.Count == 1 && p2.FaceUpCount == 1, "switch off: pile only, face-up card stays");

            var g3 = Table(3);
            Pile(g3, Rank.King);
            Give(g3, 0, Rank.Four);
            g3.State.Players[0].FaceUp[0] = C(Rank.Three);
            Check(!g3.PickUpNeedsFaceUpChoice(0) && g3.PickUp(0).Ok && g3.State.Players[0].FaceUpCount == 1, "from the hand: no face-up card is taken");

            var g4 = Table(3);
            var p4 = g4.State.Players[0];
            Pile(g4, Rank.Jack, Rank.King);
            p4.FaceUp[0] = C(Rank.Nine); p4.FaceUp[2] = C(Rank.Five);
            Card low = p4.FaceUp[2].Value;
            var t4 = g4.PickUpOnTimeout(0);
            Check(t4.Ok && p4.Hand.Count == 3 && p4.Hand.Contains(low) && p4.FaceUpCount == 1, "out of time: the lowest face-up card goes with the pile");
            Check(t4.Events[1].Type == GameEventType.FaceUpTaken && t4.Events[2].Type == GameEventType.PileCollected, "out of time: card taken, then pile");
        }

        Section("Hand is topped back up to 3 while the deck lasts");
        {
            var g = Table(3);
            var hand = Give(g, 0, Rank.Five, Rank.Five, Rank.Six);
            g.State.DrawPile.AddRange(new[] { C(Rank.Nine), C(Rank.Jack), C(Rank.King) });
            g.PlayCards(0, PlaySource.Hand, Ids(hand.Take(2)));
            Check(g.State.Players[0].Hand.Count == 3 && g.State.DrawPile.Count == 1, "drew 2 replacements");
        }

        Section("Three stages: hand, then face-up, then face-down");
        {
            var g = Table(3);
            var p = g.State.Players[0];
            p.FaceUp[0] = C(Rank.Nine);
            Give(g, 0, Rank.Four);
            Check(!g.PlayCards(0, PlaySource.FaceUp, new List<int> { p.FaceUp[0].Value.Id }).Ok, "face-up blocked while hand has cards");
            p.Hand.Clear();
            Check(!g.PlayFaceDown(0, 0).Ok, "face-down blocked while face-up cards remain");
            Check(g.PlayCards(0, PlaySource.FaceUp, new List<int> { p.FaceUp[0].Value.Id }).Ok, "face-up allowed once the hand is empty");
        }

        Section("Face-up: several of the same rank at once");
        {
            var g = Table(3);
            var p = g.State.Players[0];
            p.FaceUp[0] = C(Rank.Jack); p.FaceUp[2] = C(Rank.Jack); p.FaceUp[1] = C(Rank.Four);
            var r = g.PlayCards(0, PlaySource.FaceUp, new List<int> { p.FaceUp[0].Value.Id, p.FaceUp[2].Value.Id });
            Check(r.Ok && p.FaceUpCount == 1, "both Jacks played from the table");
        }

        Section("Face-down: illegal card is collected with the pile");
        {
            var g = Table(3);
            var p = g.State.Players[0];
            p.FaceDown[0] = C(Rank.Four);
            p.FaceDown[1] = C(Rank.Queen);
            Pile(g, Rank.Six, Rank.King);
            var r = g.PlayFaceDown(0, 0);
            Check(r.Ok && p.Hand.Count == 3 && p.Hand.Any(c => c.Rank == Rank.Four), "hand = pile + revealed 4");
            Check(g.State.Discard.Count == 0 && g.State.Current == 1, "pile empty, turn passes");
            Check(p.ActiveSource == PlaySource.Hand, "must clear the collected hand before more face-down cards");
        }

        Section("Face-down: legal card is played");
        {
            var g = Table(3);
            var p = g.State.Players[0];
            p.FaceDown[0] = C(Rank.Queen);
            p.FaceDown[1] = C(Rank.Three);
            Pile(g, Rank.Five);
            var r = g.PlayFaceDown(0, 0);
            Check(r.Ok && g.State.TopRank == Rank.Queen && p.Hand.Count == 0, "revealed Queen is played");
        }

        Section("Finishing order and the game continuing");
        {
            var g = Table(3);
            var p0 = g.State.Players[0];
            p0.FaceDown[0] = null;
            var hand = Give(g, 0, Rank.Nine);
            var r = g.PlayCards(0, PlaySource.Hand, Ids(hand));
            Check(p0.FinishPosition == 1 && g.State.Phase == GamePhase.Playing, "first out is 1st and the game carries on");
            Check(g.State.Current == 1, "next player continues");

            var p1 = g.State.Players[1];
            p1.FaceDown[0] = null;
            var h1 = Give(g, 1, Rank.King);
            r = g.PlayCards(1, PlaySource.Hand, Ids(h1));
            Check(p1.FinishPosition == 2, "second out is 2nd");
            Check(g.State.Phase == GamePhase.GameOver && g.State.Players[2].FinishPosition == 3, "last player is 3rd and the game ends");
            Check(r.Events.Any(e => e.Type == GameEventType.GameOver), "GameOver event sent");
        }

        Section("Finished players are skipped in turn order");
        {
            var g = Table(4);
            g.State.Players[1].FaceDown[0] = null;
            g.State.Players[1].FinishPosition = 1;
            g.State.FinishOrder.Add(1);
            var hand = Give(g, 0, Rank.Five);
            g.PlayCards(0, PlaySource.Hand, Ids(hand));
            Check(g.State.Current == 2, "player 2 (finished) is skipped");
        }

        Section("Finishing on a 10 passes the turn on");
        {
            var g = Table(3);
            g.State.Players[0].FaceDown[0] = null;
            var hand = Give(g, 0, Rank.Ten);
            Pile(g, Rank.Six);
            g.PlayCards(0, PlaySource.Hand, Ids(hand));
            Check(g.State.Current == 1 && g.State.Discard.Count == 0, "next player starts on an empty pile");
        }
    }

    // network messages

    private static void NetworkMessages()
    {
        Console.WriteLine();
        Console.WriteLine("Network messages");
        var rng = new Random(99);
        bool privacyOk = true, roundTripOk = true, legalityOk = true, eventsOk = true;
        int updates = 0;

        for (int g = 0; g < 60; g++)
        {
            int players = 2 + g % 9;
            var game = PalaceGame.Create(Enumerable.Range(0, players).Select(i => "P" + i).ToList(),
                Enumerable.Repeat(true, players).ToList(), new HouseRules(), rng.Next());
            var events = game.StartEvents.ToList();

            for (int step = 0; step < 400 && game.State.Phase != GamePhase.GameOver; step++)
            {
                int viewer = step % players;
                var (v, evs, view) = Decode(Palace.Net.NetProtocol.Update(game.State, events, viewer));
                updates++;
                var s = game.State;

                // Privacy: only the viewer's own hand is real; face-down cards and the deck never are.
                for (int p = 0; p < players; p++)
                {
                    var real = s.Players[p];
                    var seen = view.Players[p];
                    if (seen.Hand.Count != real.Hand.Count) roundTripOk = false;
                    if (p == viewer && !seen.Hand.Select(c => c.Id).SequenceEqual(real.Hand.Select(c => c.Id))) roundTripOk = false;
                    if (p != viewer && seen.Hand.Any(c => c.Id >= 0)) privacyOk = false;
                    if (seen.FaceDown.Any(c => c.HasValue && c.Value.Id >= 0)) privacyOk = false;
                    if (seen.FaceDownCount != real.FaceDownCount || seen.FinishPosition != real.FinishPosition) roundTripOk = false;
                    for (int k = 0; k < 3; k++) if (!Equals(seen.FaceUp[k], real.FaceUp[k])) roundTripOk = false;
                }
                if (view.DrawPile.Any(c => c.Id >= 0)) privacyOk = false;
                if (view.DrawPile.Count != s.DrawPile.Count || !view.Discard.SequenceEqual(s.Discard)) roundTripOk = false;
                if (view.Current != s.Current || view.Phase != s.Phase || view.Direction != s.Direction || view.PendingPlayer != s.PendingPlayer
                    || view.AceValue != s.AceValue || view.ActiveSeven != s.ActiveSeven || !view.PendingAceValues.SequenceEqual(s.PendingAceValues))
                    roundTripOk = false;

                // The viewer's device must reach the same rule decisions as the host.
                var mirror = new PalaceGame(view, new HouseRules(), 0);
                for (int r = 2; r <= 14; r++)
                    if (mirror.CheckRank((Rank)r).Legal != game.CheckRank((Rank)r).Legal) legalityOk = false;
                if (mirror.MustPickUp(viewer) != game.MustPickUp(viewer)) legalityOk = false;

                foreach (var e in evs.Where(e => e.Type == GameEventType.CardsDrawn && e.Player != viewer))
                    if (e.Cards.Any(c => c.Id >= 0)) eventsOk = false;

                int actor = s.ActingPlayer;
                var move = BotBrain.Decide(game, actor, rng);
                var result = BotBrain.Execute(game, actor, move);
                events = result.Events;
            }
        }

        var cmd = new Palace.Net.NetCommand { Type = Palace.Net.NetCommandType.PlayCards, Source = PlaySource.FaceUp, Slot = 2, AceValue = Rank.Queen };
        cmd.CardIds.AddRange(new[] { 5, 17 });
        byte[] bytes = Palace.Net.NetProtocol.Command(cmd);
        var back = Palace.Net.NetProtocol.ReadCommand(new BinaryReader(new MemoryStream(bytes, 1, bytes.Length - 1)));
        Check(back.Type == cmd.Type && back.Source == cmd.Source && back.CardIds.SequenceEqual(cmd.CardIds) && back.AceValue == Rank.Queen,
            "a move survives the trip to the host unchanged");

        // A modified copy of the game sending a silly count must be refused, not make this device build millions of cards.
        var evil = new MemoryStream();
        using (var w = new BinaryWriter(evil, System.Text.Encoding.UTF8, true)) { w.Write((byte)0); w.Write((byte)0); w.Write(int.MaxValue); }
        bool refused = false;
        try { Palace.Net.NetProtocol.ReadCommand(new BinaryReader(new MemoryStream(evil.ToArray()))); }
        catch (InvalidDataException) { refused = true; }
        Check(refused, "a move claiming two billion cards is refused");

        Check(Palace.PlayerNames.Clean("<size=400>BIG") == "size=400BIG", "formatting tags are stripped from names");
        Check(Palace.PlayerNames.Clean("  Damon   G  ") == "Damon G", "spaces in names are tidied");
        Check(Palace.PlayerNames.Clean("Abcdefghijklmnopqrst").Length == Palace.PlayerNames.MaxLength, "names are limited in length");
        Check(Palace.PlayerNames.Clean("Da" + (char)0x200B + "mon") == "Damon", "invisible characters are removed from names");
        Check(Palace.PlayerNames.Clean("   ") == "Player" && Palace.PlayerNames.Clean("<>") == "Player", "an empty name gets a stand-in");

        // Bad-name filter: disguised rude names are caught, ordinary names (with rude words hidden inside) are not.
        string[] rude =
        {
            "fuck", "FUCK", "Fuuuuck", "f.u.c.k", "f u c k", "f*ck", "xXfuckXx", "sh1t", "$hit", "a$$hole", "b1tch",
            "dick", "Big Dick", "d.i.c.k", "diiick", "cock", "tits", "sexy girl", "porn star", "boobs", "69",
            "nigger", "N1gga", "hitler", "rapist", "kurwa", "KURWA", "chuj", "jebać", "dupa", "puta", "mierda", "cabrón",
            // French, German, Italian, Portuguese, Dutch, Turkish, Swedish
            "putain", "Merde", "salope", "nique", "Scheiße", "scheisse", "Arschloch", "Hurensohn", "fotze",
            "cazzo", "vaffanculo", "stronzo", "caralho", "porra", "klootzak", "kanker", "orospu", "siktir", "fitta",
            // Russian / Ukrainian in Cyrillic and Latin letters, and Cyrillic look-alikes inside English words
            "хуй", "ХУЙ", "сука", "пиздец", "блять", "blyat", "suka", "fuсk" /* Cyrillic с */, "аss" /* Cyrillic а */,
            // Hindi / Urdu, Arabic, Chinese (romanised) and hate symbols
            "chutiya", "madarchod", "sharmouta", "caonima", "1488", "sieg heil"
        };
        var missed = rude.Where(n => !Palace.NameFilter.IsBlocked(n)).ToList();
        Check(missed.Count == 0, "rude names are blocked" + (missed.Count > 0 ? " (missed: " + string.Join(", ", missed) + ")" : ""));
        string[] fine =
        {
            "Damon", "Bob", "Bobby", "Dickens", "Hancock", "Peacock", "Cassandra", "Essex", "Sexton", "Grape",
            "Therapist", "Titus", "Analise", "Cumberbatch", "Pollard", "Vergara", "Fukuda", "Pedro", "Milford",
            "Sushi Tom", "Matt", "Ashton", "Kuba", "Zoë", "José", "Łukasz", "Grandma 2024", "Player 7",
            // Real names from the other languages that contain a filtered word
            "Monique", "Amina", "Randi", "Merdan", "Figaro", "Nutter", "Porras", "Nguyen Huy", "Hui", "Sebastian",
            "Françoise", "Jürgen", "Søren", "Çağla", "Иван", "Наташа", "Олександр", "Priya", "Mohammed", "Wei"
        };
        var wrong = fine.Where(Palace.NameFilter.IsBlocked).ToList();
        Check(wrong.Count == 0, "ordinary names are allowed" + (wrong.Count > 0 ? " (blocked: " + string.Join(", ", wrong) + ")" : ""));
        Check(Palace.PlayerNames.Clean("fuck") == "Player", "a blocked name from another device shows as Player");

        Check(roundTripOk, "every player's view of the table arrives intact (" + updates + " updates checked)");
        Check(privacyOk, "no other player's hand, face-down card or deck order is ever sent");
        Check(eventsOk, "cards drawn by other players stay hidden");
        Check(legalityOk, "each device works out the same legal moves as the host");
    }

    private static (int viewer, List<GameEvent> events, GameState state) Decode(byte[] data)
    {
        var r = new BinaryReader(new MemoryStream(data));
        r.ReadByte(); // message type
        return Palace.Net.NetProtocol.ReadUpdate(r);
    }

    // part 2

    private static void Simulations()
    {
        Console.WriteLine();
        Console.WriteLine("Simulated bot games");

        var rng = new Random(12345);
        int games = 0, longest = 0;
        bool conservationOk = true, positionsOk = true, finishedOk = true, noErrors = true;
        var turnsByCount = new Dictionary<int, List<int>>();

        for (int players = 2; players <= 10; players++)
        {
            turnsByCount[players] = new List<int>();
            for (int k = 0; k < 400; k++)
            {
                var names = Enumerable.Range(0, players).Select(i => "Bot" + i).ToList();
                var bots = Enumerable.Repeat(true, players).ToList();
                var game = PalaceGame.Create(names, bots, new HouseRules(), rng.Next());
                int expectedTotal = game.Rules.DecksFor(players) * 52;
                if (game.State.TotalCards != expectedTotal) conservationOk = false;

                int actions = 0;
                while (game.State.Phase != GamePhase.GameOver && actions < 20000)
                {
                    int actor = game.State.ActingPlayer;
                    var move = BotBrain.Decide(game, actor, rng);
                    var result = BotBrain.Execute(game, actor, move);
                    if (!result.Ok)
                    {
                        if (noErrors) Console.WriteLine($"  first error ({players}p): {result.Error} for {move.Type}");
                        noErrors = false;
                        break;
                    }
                    if (CountCards(game.State) != game.State.TotalCards) conservationOk = false;
                    actions++;
                }

                games++;
                longest = Math.Max(longest, actions);
                turnsByCount[players].Add(actions);
                if (game.State.Phase != GamePhase.GameOver) finishedOk = false;

                var positions = game.State.Players.Select(p => p.FinishPosition).OrderBy(x => x).ToList();
                if (!positions.SequenceEqual(Enumerable.Range(1, players))) positionsOk = false;
            }
        }

        Check(noErrors, "bots never attempt an illegal move");
        Check(finishedOk, "every game ends");
        Check(conservationOk, "no card is ever created or lost (checked after every action)");
        Check(positionsOk, "finishing positions are always 1..N with no gaps or repeats");

        // House rules: random mixes of card powers on and off, at every bot level.
        bool mixLegal = true, mixEnded = true, mixConserved = true;
        int mixGames = 0;
        for (int k = 0; k < 600; k++)
        {
            int players = 2 + rng.Next(5);
            var mixRules = new HouseRules
            {
                TwoResets = rng.Next(2) == 0, ThreeCopies = rng.Next(4) != 0, SevenHigherLower = rng.Next(2) == 0,
                EightSkips = rng.Next(2) == 0, EightSkipsWithTwoLeft = rng.Next(2) == 0, TenBurns = rng.Next(2) == 0,
                QueenReverses = rng.Next(2) == 0, AceChoice = rng.Next(2) == 0, FaceDownRuns = rng.Next(4) != 0,
                FourOfAKindBurns = rng.Next(2) == 0
            };
            var level = (BotLevel)rng.Next(3);
            var mg = PalaceGame.Create(Enumerable.Range(0, players).Select(i => "Bot" + i).ToList(),
                Enumerable.Repeat(true, players).ToList(), mixRules, rng.Next());
            int acts = 0;
            while (mg.State.Phase != GamePhase.GameOver && acts < 20000)
            {
                int actor = mg.State.ActingPlayer;
                var mv = BotBrain.Decide(mg, actor, rng, level);
                var res = BotBrain.Execute(mg, actor, mv);
                if (!res.Ok)
                {
                    if (mixLegal) Console.WriteLine($"  first error (house rules, {players}p): {res.Error} for {mv.Type}");
                    mixLegal = false;
                    break;
                }
                if (CountCards(mg.State) != mg.State.TotalCards) mixConserved = false;
                acts++;
            }
            if (mg.State.Phase != GamePhase.GameOver) mixEnded = false;
            mixGames++;
        }
        Check(mixLegal, "house rules: bots only make legal moves with any mix of card powers");
        Check(mixConserved, "house rules: no card is created or lost");
        Check(mixEnded, $"house rules: {mixGames} games with random card powers all end");

        foreach (var kv in turnsByCount)
            Console.WriteLine($"  {kv.Key,2} players: 400 games, average {kv.Value.Average():F0} actions, max {kv.Value.Max()}");
        Console.WriteLine($"  {games} games total, longest {longest} actions");
    }

    // part 3

    private static void BotLevelsAndTutorial()
    {
        Console.WriteLine();
        Console.WriteLine("Bot skill levels and the guided game");

        // Head-to-head: seat 0 plays at one level, everyone else at another. The first player is random, so the only difference is skill.
        bool allLegal = true;
        int stalemates = 0, played = 0;
        double Rate(BotLevel a, BotLevel b, int players, int games)
        {
            var rng = new Random(777 + players * 13 + (int)a * 5 + (int)b);
            int wins = 0;
            for (int k = 0; k < games; k++)
            {
                var names = Enumerable.Range(0, players).Select(i => "Bot" + i).ToList();
                var game = PalaceGame.Create(names, Enumerable.Repeat(true, players).ToList(), new HouseRules(), rng.Next());
                int actions = 0;
                while (game.State.Phase != GamePhase.GameOver && actions < 5000)
                {
                    int actor = game.State.ActingPlayer;
                    var res = BotBrain.Execute(game, actor, BotBrain.Decide(game, actor, rng, actor == 0 ? a : b));
                    if (!res.Ok) { allLegal = false; break; }
                    actions++;
                }
                played++;
                if (game.State.Phase != GamePhase.GameOver) stalemates++;
                else if (game.State.FinishOrder[0] == 0) wins++;
            }
            return wins / (double)games;
        }

        double hardVsEasy = Rate(BotLevel.Hard, BotLevel.Easy, 2, 3000);
        double hardVsNormal = Rate(BotLevel.Hard, BotLevel.Normal, 2, 3000);
        double normalVsEasy = Rate(BotLevel.Normal, BotLevel.Easy, 2, 3000);
        double hardVsNormal4 = Rate(BotLevel.Hard, BotLevel.Normal, 4, 3000);
        double easyVsHard6 = Rate(BotLevel.Easy, BotLevel.Hard, 6, 1000);
        double normalVsEasy4 = Rate(BotLevel.Normal, BotLevel.Easy, 4, 3000);
        Console.WriteLine($"  4 players, Normal against 3 Easy: Normal wins {normalVsEasy4:P0} (fair share 25%)");
        Console.WriteLine($"  1 v 1 win rate: Hard v Easy {hardVsEasy:P0}, Hard v Normal {hardVsNormal:P0}, Normal v Easy {normalVsEasy:P0}");
        Console.WriteLine($"  4 players, Hard against 3 Normal: Hard wins {hardVsNormal4:P0} (fair share 25%)");
        Console.WriteLine($"  6 players, Easy against 5 Hard: Easy wins {easyVsHard6:P0} (fair share 17%)");
        Console.WriteLine($"  stalemates: {stalemates} of {played} games");
        Check(allLegal, "every skill level only makes legal moves");
        Check(stalemates == 0, "no game ever gets stuck (the 2-player 8s loop is gone)");
        Check(hardVsEasy > 0.6, "Hard beats Easy most of the time");
        Check(normalVsEasy > 0.55, "Normal beats Easy more often than not");
        Check(hardVsNormal > 0.53, "Hard beats Normal more often than not");
        Check(hardVsNormal4 > 0.28, "Hard wins clearly more than its fair share at a 4-player table");

        // The guided game: a stacked deck, otherwise normal.
        var t = TutorialSetup.Create("You", new HouseRules(), 99);
        var you = t.State.Players[0];
        Check(t.State.Current == 0, "guided game: you go first");
        Check(you.Hand.Select(c => c.Rank).OrderBy(r => r).SequenceEqual(new[] { Rank.Four, Rank.Four, Rank.Seven }), "guided game: you hold 4, 4, 7");
        Check(you.FaceUp.Count(c => c.HasValue && c.Value.Rank == Rank.King) == 2, "guided game: two Kings face up (to learn playing a pair)");
        Check(t.State.DrawPile[t.State.DrawPile.Count - 1].Rank == Rank.Ten, "guided game: the first card drawn is a 10");
        Check(CountCards(t.State) == 52 && t.State.DrawPile.Select(c => c.Id).Concat(t.State.Players.SelectMany(p => p.Hand.Select(c => c.Id))).Distinct().Count() == 52 - 27 + 9,
            "guided game: one normal 52-card deck");
        var trng = new Random(5);
        bool tutorialEnds = true;
        for (int k = 0; k < 300; k++)
        {
            var g = TutorialSetup.Create("You", new HouseRules(), k);
            int actions = 0;
            while (g.State.Phase != GamePhase.GameOver && actions < 20000)
            {
                int actor = g.State.ActingPlayer;
                if (!BotBrain.Execute(g, actor, BotBrain.Decide(g, actor, trng, actor == 0 ? BotLevel.Normal : BotLevel.Easy)).Ok) break;
                actions++;
            }
            if (g.State.Phase != GamePhase.GameOver) tutorialEnds = false;
        }
        Check(tutorialEnds, "guided game: 300 played-out games all end normally");
    }

    // part 4

    private static void SwapBeforePlay()
    {
        Console.WriteLine();
        Console.WriteLine("Optional mode: swap before play");

        var names = new List<string> { "A", "B", "C" };
        var bots = new List<bool> { false, true, true };
        var g = PalaceGame.Create(names, bots, new HouseRules { SwapBeforePlay = true }, 42);
        var s = g.State;
        Check(s.Phase == GamePhase.Swapping, "the game starts in the swap phase");
        Check(!g.StartEvents.Any(e => e.Type == GameEventType.TurnChanged), "no first turn until everyone is ready");
        var me = s.Players[0];
        Check(!g.PlayCards(s.Current, PlaySource.Hand, new List<int> { s.Players[s.Current].Hand[0].Id }).Ok, "nobody can play while swapping");

        Card hand0 = me.Hand[0], up1 = me.FaceUp[1].Value;
        var r = g.SwapCards(0, hand0.Id, 1);
        Check(r.Ok && me.FaceUp[1].Value.Id == hand0.Id && me.Hand.Any(c => c.Id == up1.Id), "a hand card and a face-up card change places");
        Check(r.Events.Count == 1 && r.Events[0].Type == GameEventType.CardsSwapped, "the swap is reported as one event");
        Check(!g.SwapCards(0, 99999, 0).Ok, "a card you don't hold can't be swapped");
        Check(!g.SwapCards(0, me.Hand[0].Id, 5).Ok, "a face-up slot that doesn't exist is refused");
        Check(me.Hand.Count == 3 && me.FaceUpCount == 3 && CountCards(s) == 52, "no card is created or lost by swapping");

        Check(g.FinishSwap(0).Ok && !g.FinishSwap(0).Ok, "Ready can only be pressed once");
        Check(!g.SwapCards(0, me.Hand[0].Id, 0).Ok, "no more swaps after pressing Ready");
        Check(s.Phase == GamePhase.Swapping, "still swapping while others aren't ready");
        g.FinishSwap(1);
        var last = g.FinishSwap(2);
        Check(s.Phase == GamePhase.Playing && last.Events.Any(e => e.Type == GameEventType.TurnChanged && e.Player == s.Current),
            "when the last player is ready, the first turn begins");

        // Bots put their best cards face up.
        var p = new PlayerState(0, "Bot", true);
        p.Hand.AddRange(new[] { C(Rank.Ten), C(Rank.Ace), C(Rank.Three) });
        p.FaceUp[0] = C(Rank.Four); p.FaceUp[1] = C(Rank.King); p.FaceUp[2] = C(Rank.Five);
        var swaps = BotBrain.DecideSwaps(p, new HouseRules(), BotLevel.Normal);
        foreach (var (id, slot) in swaps)
        {
            int i = p.Hand.FindIndex(c => c.Id == id);
            Card t = p.Hand[i]; p.Hand[i] = p.FaceUp[slot].Value; p.FaceUp[slot] = t;
        }
        var upRanks = p.FaceUp.Select(c => c.Value.Rank).OrderBy(x => x).ToList();
        Check(upRanks.SequenceEqual(new[] { Rank.Ten, Rank.King, Rank.Ace }), "a bot moves its 10 and Ace face up and keeps the low cards");

        var plain10 = new PlayerState(0, "Bot", true);
        plain10.Hand.AddRange(new[] { C(Rank.Ten), C(Rank.Two), C(Rank.Three) });
        plain10.FaceUp[0] = C(Rank.Jack); plain10.FaceUp[1] = C(Rank.King); plain10.FaceUp[2] = C(Rank.Queen);
        Check(BotBrain.DecideSwaps(plain10, new HouseRules { TenBurns = false, TwoResets = false }, BotLevel.Hard).Count == 0, "a bot doesn't save a 10 or a 2 whose power is off");

        // Full games in swap mode, every level, many table sizes.
        var rng = new Random(2024);
        bool allEnd = true, legal = true, conserved = true;
        for (int k = 0; k < 600; k++)
        {
            int n = 2 + k % 9;
            var game = PalaceGame.Create(Enumerable.Range(0, n).Select(i => "P" + i).ToList(), Enumerable.Repeat(true, n).ToList(),
                new HouseRules { SwapBeforePlay = true }, rng.Next());
            BotLevel level = (BotLevel)(k % 3);
            foreach (var pl in game.State.Players)
            {
                foreach (var (id, slot) in BotBrain.DecideSwaps(pl, game.Rules, level))
                    if (!game.SwapCards(pl.Index, id, slot).Ok) legal = false;
                if (!game.FinishSwap(pl.Index).Ok) legal = false;
            }
            if (CountCards(game.State) != game.State.TotalCards) conserved = false;
            int actions = 0;
            while (game.State.Phase != GamePhase.GameOver && actions < 5000)
            {
                int actor = game.State.ActingPlayer;
                if (!BotBrain.Execute(game, actor, BotBrain.Decide(game, actor, rng, level)).Ok) { legal = false; break; }
                actions++;
            }
            if (game.State.Phase != GamePhase.GameOver) allEnd = false;
        }
        Check(legal, "swap mode: bots only make legal swaps and moves");
        Check(conserved, "swap mode: every card is still there after swapping");
        Check(allEnd, "swap mode: 600 games at every level and table size all end");

        // Online: the swap phase and who is ready travel to every device; swap commands reach the host intact.
        var g2 = PalaceGame.Create(names, bots, new HouseRules { SwapBeforePlay = true }, 7);
        g2.FinishSwap(1);
        byte[] bytes = Palace.Net.NetProtocol.Update(g2.State, new List<GameEvent>(), 0);
        var (_, _, view) = Decode(bytes);
        Check(view.Phase == GamePhase.Swapping && view.Players[1].SwapReady && !view.Players[0].SwapReady, "the swap phase and Ready flags reach other devices");
        var mirror = new PalaceGame(view, new HouseRules(), 0);
        var cmd = new Palace.Net.NetCommand { Type = Palace.Net.NetCommandType.Swap, Slot = 2 };
        cmd.CardIds.Add(view.Players[0].Hand[0].Id);
        byte[] cb = Palace.Net.NetProtocol.Command(cmd);
        var back = Palace.Net.NetProtocol.ReadCommand(new BinaryReader(new MemoryStream(cb, 1, cb.Length - 1)));
        Check(back.ApplyTo(g2, 0).Ok && g2.State.Players[0].FaceUp[2].Value.Id == cmd.CardIds[0], "a swap sent from a phone is applied by the host");
        Check(mirror.State.Phase == GamePhase.Swapping, "a phone's copy of the game knows it's the swap phase");

        // Online: each player's picture and cosmetics reach everyone in the game room.
        var seats = new List<Palace.Net.LobbySeat>
        {
            new Palace.Net.LobbySeat { ClientId = 0, Name = "Host", Ready = true, Avatar = 4, Banner = "banner_flag_poland", NameStyle = "name_neon",
                Font = "font_bangers", Effect = "fx_galaxy", Celebration = "win_fireworks" },
            new Palace.Net.LobbySeat { Name = "Bot", IsBot = true, Ready = true }
        };
        byte[] lobby = Palace.Net.NetProtocol.Lobby(seats);
        var got = Palace.Net.NetProtocol.ReadLobby(new BinaryReader(new MemoryStream(lobby, 1, lobby.Length - 1)));
        Check(got.Count == 2 && got[0].Avatar == 4 && got[0].Banner == "banner_flag_poland" && got[0].NameStyle == "name_neon" && got[0].Font == "font_bangers"
              && got[0].Effect == "fx_galaxy" && got[0].Celebration == "win_fireworks" && got[1].IsBot && got[1].Avatar == -1 && got[1].Effect == "",
            "pictures, banners, name styles, fonts, effects and celebrations reach every device");
    }

    // game modes

    private static void QuickDuel()
    {
        Console.WriteLine();
        Console.WriteLine("Quick Duel: 3 face-down cards and 2 in hand, one against one");
        int firstWins = 0;
        for (int seed = 1; seed <= 400; seed++)
        {
            var rules = new HouseRules { Duel = true, DuelHand = 2 };
            var g = PalaceGame.Create(new List<string> { "You", "Bot" }, new List<bool> { true, true }, rules, seed, null, 0);
            if (seed == 1)
            {
                Check(g.State.Players.All(p => p.Hand.Count == 2 && p.FaceDownCount == 3 && p.FaceUpCount == 0), "each player gets 2 in hand, 3 face down and none face up");
                Check(g.State.DrawPile.Count == 0 && g.State.Discard.Count == 1 && g.State.TotalCards == 11, "no deck, and one card to start the pile");
                Check(g.State.Current == 0, "you go first");
            }
            var rng = new Random(seed);
            int turns = 0;
            while (g.State.Phase != GamePhase.GameOver && turns++ < 2000)
            {
                int actor = g.State.ActingPlayer;
                BotBrain.Execute(g, actor, BotBrain.Decide(g, actor, rng, actor == 0 ? BotLevel.Normal : BotLevel.Easy));
            }
            if (g.State.Phase != GamePhase.GameOver) { Check(false, "duel " + seed + " never ended"); return; }
            if (g.State.Players[0].FinishPosition == 1) firstWins++;
        }
        Check(true, "400 duels all finish");
        Check(firstWins > 200 && firstWins < 300, "a fair player wins a bit more than half (" + firstWins + " of 400)");
    }

    private static void GameModes()
    {
        Console.WriteLine();
        Console.WriteLine("Game modes: decks and cards in hand");

        var classic = new HouseRules();
        Check(classic.DecksFor(2) == 1 && classic.DecksFor(5) == 1 && classic.DecksFor(6) == 2 && classic.DecksFor(10) == 2,
            "Classic: one deck, two from 6 players (unchanged)");
        Check(new HouseRules { DeckCount = 2 }.DecksFor(4) == 2 && new HouseRules { DeckCount = 3 }.DecksFor(2) == 3,
            "a chosen number of decks is used (e.g. a 4-player game with 2 decks)");
        Check(new HouseRules { DeckCount = 1 }.DecksFor(10) == 2, "if one deck can't deal 10 players, a second is added");
        Check(new HouseRules { HandCards = 5 }.DecksFor(10) == 3, "10 players with 5 cards in hand get 3 decks so the deal fits");

        var names = new List<string> { "A", "B", "C", "D" };
        var bots = Enumerable.Repeat(true, 4).ToList();
        var g = PalaceGame.Create(names, bots, new HouseRules { DeckCount = 2, HandCards = 5 }, 99);
        Check(g.State.TotalCards == 104 && g.State.Players.All(p => p.Hand.Count == 5 && p.FaceDownCount == 3 && p.FaceUpCount == 3),
            "a 2-deck, 5-card game deals 104 cards and 5 to each hand");
        Check(g.State.DrawPile.Count == 104 - 4 * 11, "the rest of both decks is the draw pile");
        Check(g.State.Players.Select(p => p.Hand.Concat(p.FaceUp.Where(c => c.HasValue).Select(c => c.Value))).SelectMany(x => x)
                .Select(c => c.Id).Distinct().Count() == 4 * 8, "every card has its own id, even with two decks");

        // After a play the hand is topped back up to the mode's size.
        int actor = g.State.Current;
        var move = BotBrain.Decide(g, actor, new Random(3));
        BotBrain.Execute(g, actor, move);
        Check(g.State.Players[actor].Hand.Count >= 5 || g.State.DrawPile.Count == 0, "the hand is refilled to 5 cards while the deck lasts");

        // Full games in every mode mix: always legal, nothing lost, every game ends.
        var rng = new Random(5150);
        bool legal = true, conserved = true, ended = true, handsOk = true;
        int played = 0;
        for (int k = 0; k < 720; k++)
        {
            int n = 2 + k % 9;
            var rules = new HouseRules
            {
                DeckCount = k % 4,
                HandCards = 3 + (k / 4) % 3,
                FourOfAKindBurns = (k / 12) % 2 == 0,
                SwapBeforePlay = (k / 24) % 2 == 0
            };
            var game = PalaceGame.Create(Enumerable.Range(0, n).Select(i => "P" + i).ToList(), Enumerable.Repeat(true, n).ToList(), rules, rng.Next());
            if (game.State.TotalCards != rules.DecksFor(n) * 52) conserved = false;
            if (game.State.Players.Any(p => p.Hand.Count != rules.HandCards)) handsOk = false;
            BotLevel level = (BotLevel)(k % 3);
            if (rules.SwapBeforePlay)
                foreach (var pl in game.State.Players)
                {
                    foreach (var (id, slot) in BotBrain.DecideSwaps(pl, game.Rules, level))
                        if (!game.SwapCards(pl.Index, id, slot).Ok) legal = false;
                    if (!game.FinishSwap(pl.Index).Ok) legal = false;
                }
            int actions = 0;
            while (game.State.Phase != GamePhase.GameOver && actions < 8000)
            {
                int a = game.State.ActingPlayer;
                if (!BotBrain.Execute(game, a, BotBrain.Decide(game, a, rng, level)).Ok) { legal = false; break; }
                if (CountCards(game.State) != game.State.TotalCards) conserved = false;
                actions++;
            }
            if (game.State.Phase != GamePhase.GameOver) ended = false;
            played++;
        }
        Check(handsOk, "every mode deals the chosen number of cards to each hand");
        Check(legal, "every mode: bots only make legal moves");
        Check(conserved, "every mode: no card is created or lost, with 1, 2 or 3 decks");
        Check(ended, $"every mode: {played} games (1-3 decks, 3-5 cards, burns on/off, swap on/off) all end");

        // Online: the host's mode reaches everyone in the room; an older host (no mode) means Classic.
        var seats = new List<Palace.Net.LobbySeat> { new Palace.Net.LobbySeat { Name = "Host", Ready = true } };
        byte[] lobby = Palace.Net.NetProtocol.Lobby(seats, new HouseRules { DeckCount = 2, HandCards = 4, FourOfAKindBurns = false, SwapBeforePlay = true });
        var r = new BinaryReader(new MemoryStream(lobby, 1, lobby.Length - 1));
        Palace.Net.NetProtocol.ReadLobby(r);
        var mode = Palace.Net.NetProtocol.ReadMode(r);
        Check(mode != null && mode.DeckCount == 2 && mode.HandCards == 4 && !mode.FourOfAKindBurns && mode.SwapBeforePlay,
            "the host's game mode reaches every phone in the room");
        Check(Palace.Net.NetProtocol.ReadStartsIn(r) == -1, "a room that isn't counting down says so");
        lobby = Palace.Net.NetProtocol.Lobby(seats, new HouseRules(), 30);
        var counting = new BinaryReader(new MemoryStream(lobby, 1, lobby.Length - 1));
        Palace.Net.NetProtocol.ReadLobby(counting);
        Palace.Net.NetProtocol.ReadMode(counting);
        Check(Palace.Net.NetProtocol.ReadStartsIn(counting) == 30, "a random game's countdown reaches every phone in the room");
        var old = new BinaryReader(new MemoryStream(lobby, 1, lobby.Length - 1 - 11)); // without the mode (9 bytes) and the countdown (2)
        Palace.Net.NetProtocol.ReadLobby(old);
        Check(Palace.Net.NetProtocol.ReadMode(old) == null, "a room from an older version (no mode sent) is treated as Classic");
    }

    // The daily card game Don't Get Burned.
    private static void FiveWaves()
    {
        Console.WriteLine();
        Console.WriteLine("Five Waves: changing powers and 1, 3 or 5 face-down cards");

        var plain = PalaceGame.Create(new List<string> { "A", "B" }, new List<bool> { true, true }, new HouseRules(), 1);
        Check(plain.State.Players.All(p => p.FaceDownCount == 3 && p.FaceUpCount == 3 && p.Hand.Count == 3), "a normal game still deals 3 face-down, 3 face-up and 3 in hand");

        string broken = null; // a switched-off power that still did something
        var fired = new HashSet<GameEventType>();
        bool sizes = true, mix = true, twisted = true, tables = true, same = true, ends = true, dealt = true;
        int games = 0, longest = 0;
        for (int seed = 1; seed <= 200; seed++)
        {
            var downs = new List<int>();
            var twists = new HashSet<WaveRules.Twist>();
            for (int number = 1; number <= WaveRules.Count; number++)
            {
                var wave = WaveRules.Build(seed, number);
                var again = WaveRules.Build(seed, number);
                downs.Add(wave.Rules.FaceDownCards);
                twists.Add(wave.Extra);
                var x = wave.Extra;
                if ((wave.Rules.HandCards == 4) != (x == WaveRules.Twist.FourInHand) || (wave.Rules.HandCards == 5) != (x == WaveRules.Twist.FiveInHand) || wave.Rules.SwapBeforePlay != (x == WaveRules.Twist.SwapFirst)
                    || wave.Rules.EightCounters == (x == WaveRules.Twist.NoPassingSkips) || wave.Rules.PickUpByChoice == (x == WaveRules.Twist.StuckPickUps) || (x == WaveRules.Twist.NoPassingSkips && !wave.Rules.EightSkips)) twisted = false;
                if (wave.Players < 2 || wave.Players > 7 || wave.Boss != (number == 5) || (wave.Boss && wave.Players != 2)) tables = false;
                int off = Enumerable.Range(0, WaveRules.Names.Length).Count(k => !WaveRules.IsOn(wave.Rules, k));
                if (off < 1 || off > 3 || (!wave.Rules.TwoResets && !wave.Rules.TenBurns)) mix = false;
                if (again.Players != wave.Players || again.Extra != wave.Extra || again.Rules.FaceDownCards != wave.Rules.FaceDownCards || Enumerable.Range(0, WaveRules.Names.Length).Any(k => WaveRules.IsOn(wave.Rules, k) != WaveRules.IsOn(again.Rules, k))) same = false;

                var names = Enumerable.Range(0, wave.Players).Select(i => "P" + i).ToList();
                var g = PalaceGame.Create(names, names.Select(_ => true).ToList(), wave.Rules, seed * 10 + number);
                if (g.State.Players.Any(p => p.FaceDownCount != wave.Rules.FaceDownCards || p.FaceUpCount != 3 || p.Hand.Count != wave.Rules.HandCards)) dealt = false;
                var rng = new Random(seed);
                var rules = wave.Rules;
                if (g.State.Phase == GamePhase.Swapping) for (int i = 0; i < wave.Players; i++) g.FinishSwap(i);
                int turns = 0;
                while (g.State.Phase != GamePhase.GameOver && turns < 20000)
                {
                    int who = g.State.ActingPlayer;
                    var done = BotBrain.Execute(g, who, BotBrain.Decide(g, who, rng, (BotLevel)wave.Level));
                    if (!done.Ok) break;
                    foreach (var e in done.Events)
                    {
                        fired.Add(e.Type);
                        if ((e.Type == GameEventType.Reset && !rules.TwoResets) || (e.Type == GameEventType.SevenCallNeeded && !rules.SevenHigherLower)
                            || (e.Type == GameEventType.PlayersSkipped && !rules.EightSkips) || (e.Type == GameEventType.SkipResponseNeeded && !(rules.EightSkips && rules.EightCounters))
                            || (e.Type == GameEventType.DirectionReversed && !rules.QueenReverses) || (e.Type == GameEventType.AceChoiceNeeded && !rules.AceChoice)
                            || (e.Type == GameEventType.PileBurned && !rules.TenBurns && !rules.FourOfAKindBurns)) broken = e.Type + " in run " + seed + ", wave " + number;
                    }
                    turns++;
                }
                longest = Math.Max(longest, turns);
                games++;
                if (g.State.Phase != GamePhase.GameOver || g.State.FinishOrder.Count != wave.Players) ends = false;
            }
            if (twists.Count != WaveRules.Count) twisted = false;
            downs.Sort();
            if (!downs.SequenceEqual(new[] { 1, 1, 3, 5, 5 })) sizes = false;
        }
        Check(broken == null, "a power a wave switches off never does anything" + (broken == null ? "" : " (" + broken + ")"));
        Check(new[] { GameEventType.Reset, GameEventType.SevenCallNeeded, GameEventType.PlayersSkipped, GameEventType.SkipResponseNeeded, GameEventType.DirectionReversed, GameEventType.AceChoiceNeeded, GameEventType.PileBurned }.All(fired.Contains), "and the ones left on all still work");
        Check(sizes, "every run has waves with 1, 3 and 5 face-down cards");
        Check(twisted, "every run has all five twists, one a wave, and each does what it says");
        Check(tables, "waves have 2 to 7 players, and the boss is always one against one");
        Check(mix, "each wave switches 1 to 3 powers off, never both the 2 and the 10");
        Check(same, "trying a wave again keeps its rules");
        Check(dealt, "each wave deals its own number of face-down cards");
        Check(ends, $"{games} waves played by computers all finish (longest {longest} moves)");
    }

    private static void DontGetBurned()
    {
        Console.WriteLine("\nDon't Get Burned");
        var rng = new Random(5);
        bool opens = true, seven = true, numbers = true, solvable = true, together = true;
        int tries = 0, worst = 0;
        long slowest = 0, slowHint = 0;
        for (int t = 0; t < 1500; t++)
        {
            var f = new BurnField(t);
            int first = rng.Next(BurnField.Cells);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var turned = f.Turn(first);
            slowest = Math.Max(slowest, watch.ElapsedMilliseconds);
            tries += f.Tries;
            worst = Math.Max(worst, f.Tries);
            if (f.State == BurnField.Result.Burned || f.Number(first) != 0 || turned.Count < 4 || turned[0] != first || f.SafeLeft < 5) opens = false;
            int burns = 0;
            for (int i = 0; i < BurnField.Cells; i++)
            {
                if (f.IsBurn(i)) burns++;
                int n = 0;
                for (int j = 0; j < BurnField.Cells; j++)
                    if (j != i && f.IsBurn(j) && Math.Abs(i % BurnField.Columns - j % BurnField.Columns) <= 1 && Math.Abs(i / BurnField.Columns - j / BurnField.Columns) <= 1) n++;
                if (f.Number(i) != n) numbers = false;
            }
            if (burns != BurnField.BurnCards) seven = false;
            // play it only with cards that can be proved safe
            while (f.State == BurnField.Result.Playing)
            {
                watch.Restart();
                int c = f.SafeCard();
                slowHint = Math.Max(slowHint, watch.ElapsedMilliseconds);
                if (c < 0 || f.IsBurn(c) || f.IsOpen(c)) { solvable = false; break; }
                f.Turn(c);
            }
            if (f.State != BurnField.Result.Cleared || f.SafeLeft != 0) together = false;
        }
        Check(opens, "the first card is never a burn card and always opens up some of the table");
        Check(seven, $"every table has {BurnField.BurnCards} burn cards");
        Check(numbers, "every number is right");
        Check(solvable, "every table can be cleared without guessing, and a hint is never a burn card");
        Check(together, "turning over every safe card clears the table");
        Check(slowest < 400, $"dealing is quick (slowest {slowest} ms; {tries / 1500f:0.0} deals on average, {worst} at most)");

        Check(slowHint < 200, $"a hint is quick (slowest {slowHint} ms)");

        var g = new BurnField(3);
        Check(g.SafeCard() == -1, "no hint before the first card");
        g.Turn(0);
        int burn = -1;
        for (int i = 0; i < BurnField.Cells; i++) if (g.IsBurn(i)) burn = i;
        g.ToggleMark(burn);
        Check(g.IsMarked(burn) && g.Turn(burn).Count == 0 && g.State == BurnField.Result.Playing, "a marked card can't be turned over by accident");
        g.ToggleMark(burn);
        Check(!g.IsMarked(burn) && g.Turn(burn).Count == 1 && g.State == BurnField.Result.Burned && g.Hit == burn, "turning over a burn card ends the table");
        Check(g.Turn(BurnField.Cells - 1).Count == 0 && !g.ToggleMark(1), "nothing can be turned or marked once it's over");
    }

    // The daily 6 x 6 Card Sudoku.
    private static void Sudoku()
    {
        Console.WriteLine("\nCard Sudoku");
        bool rules = true, clues = true, hints = true, one = true, same = true;
        int most = 0;
        long slowest = 0;
        for (int day = 0; day < 1500; day++)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var s = new CardSudoku(day);
            slowest = Math.Max(slowest, watch.ElapsedMilliseconds);
            string start = s.Save();
            if (start != new CardSudoku(day).Save()) same = false;
            int given = 0;
            for (int i = 0; i < CardSudoku.Cells; i++) if (s.IsGiven(i)) given++;
            most = Math.Max(most, given);
            if (given < CardSudoku.Clues || given > 20) clues = false;
            if (day < 300 && Answers(start.Select(c => c - '0').ToArray()) != 1) one = false;
            int steps = 0;
            while (!s.Done && steps++ < 40) if (s.Hint() < 0) break;
            if (!s.Done || !s.Full || steps != CardSudoku.Cells - given) hints = false;
            for (int k = 0; k < 6; k++)
                for (int n = 1; n <= 6; n++)
                {
                    int row = 0, col = 0, box = 0;
                    for (int c = 0; c < 36; c++)
                    {
                        if (s.At(c) != n) continue;
                        if (c / 6 == k) row++;
                        if (c % 6 == k) col++;
                        if (c / 12 * 2 + c % 6 / 3 == k) box++;
                    }
                    if (row != 1 || col != 1 || box != 1) rules = false;
                }
        }
        Check(rules, "every row, column and box holds 1 to 6 once");
        Check(clues, $"every puzzle starts with {CardSudoku.Clues} to 20 numbers (most {most})");
        Check(one, "every puzzle has exactly one answer");
        Check(hints, "hints finish every puzzle, one right number at a time");
        Check(same, "everyone gets the same puzzle on the same day");
        Check(slowest < 300, $"a puzzle is made quickly (slowest {slowest} ms)");

        var p = new CardSudoku(7);
        int fixedCell = -1, empty = -1;
        for (int i = 0; i < 36; i++) if (p.IsGiven(i)) fixedCell = i; else empty = i;
        Check(!p.Set(fixedCell, 1) && !p.Set(empty, 7) && p.Set(empty, 3) && p.At(empty) == 3, "only empty cards can be filled, with 1 to 6");
        var q = new CardSudoku(7);
        q.Load(p.Save());
        q.Load("rubbish");
        Check(q.Save() == p.Save(), "a half-finished puzzle comes back as it was left");
        var w = new CardSudoku(7);
        int row0 = empty / 6 * 6, there = 0;
        for (int i = row0; i < row0 + 6; i++) if (w.At(i) > 0) there = w.At(i);
        if (there > 0) { w.Set(empty, there); Check(w.Clashes(empty) && w.Hint() == empty && !w.Clashes(empty), "a repeated number clashes, and a hint puts the mistake right first"); }
    }

    // Every move of whole games, played side by side with a copy that's saved and loaded after each one.
    private static void SavedGames()
    {
        Section("saved games");
        var fields = typeof(HouseRules).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        bool rulesKept = true;
        foreach (var f in fields)
        {
            var odd = new HouseRules();
            if (f.FieldType == typeof(bool)) f.SetValue(odd, !(bool)f.GetValue(odd)); else f.SetValue(odd, (int)f.GetValue(odd) + 1);
            var g = PalaceGame.Create(new[] { "A", "B" }, new[] { true, true }, f.Name == nameof(HouseRules.FaceDownCards) ? odd : new HouseRules(), 3);
            var back = Again(new PalaceGame(g.State, odd, 1)); // (otherwise dealt by the usual rules)
            if (!fields.All(x => Equals(x.GetValue(odd), x.GetValue(back.Rules)))) { rulesKept = false; Console.WriteLine("     " + f.Name); }
        }
        Check(rulesKept, "every house rule is kept");

        int games = 0, moves = 0, phases = 0;
        string wrong = null;
        for (int seed = 1; seed <= 120 && wrong == null; seed++)
        {
            int n = 2 + seed % 9;
            var rules = new HouseRules { SwapBeforePlay = seed % 5 == 0, DeckCount = seed % 3, HandCards = 3 + seed % 3, EightCounters = seed % 7 != 0, FaceDownRuns = seed % 11 != 0 };
            var names = Enumerable.Range(0, n).Select(i => "P" + i).ToArray();
            var bots = names.Select((_, i) => i > 0).ToArray();
            PalaceGame a = PalaceGame.Create(names, bots, rules, seed), b = Again(PalaceGame.Create(names, bots, rules, seed));
            Random ra = new Random(seed), rb = new Random(seed);
            for (int step = 0; step < 5000 && a.State.Phase != GamePhase.GameOver; step++)
            {
                if (a.State.Phase == GamePhase.Swapping) { int p = a.State.Players.First(x => !x.SwapReady).Index; a.FinishSwap(p); b.FinishSwap(p); }
                else
                {
                    int actor = a.State.ActingPlayer;
                    BotBrain.Execute(a, actor, BotBrain.Decide(a, actor, ra, BotLevel.Normal));
                    BotBrain.Execute(b, actor, BotBrain.Decide(b, actor, rb, BotLevel.Normal));
                }
                moves++;
                phases |= 1 << (int)a.State.Phase;
                b = Again(b);
                if (!Bytes(a).SequenceEqual(Bytes(b))) { wrong = "seed " + seed + " step " + step + " " + a.State.Phase; break; }
            }
            if (a.State.Phase == GamePhase.GameOver) games++;
        }
        Check(wrong == null && games == 120, "120 games (" + moves + " moves) go exactly the same when saved and loaded after every move" + (wrong != null ? ": " + wrong : ""));
        Check(phases == 127, "they were saved in every kind of turn (" + phases + ")");

        byte[] whole = Bytes(PalaceGame.Create(new[] { "A", "B" }, new[] { false, true }, new HouseRules(), 5));
        int refused = 0;
        for (int cut = 0; cut < whole.Length; cut++) try { GameSave.Read(new System.IO.BinaryReader(new System.IO.MemoryStream(whole, 0, cut)), 1); } catch (Exception) { refused++; }
        Check(refused == whole.Length, "a damaged save is refused");
    }

    private static byte[] Bytes(PalaceGame g)
    {
        var m = new System.IO.MemoryStream();
        var w = new System.IO.BinaryWriter(m);
        GameSave.Write(w, g);
        w.Flush();
        return m.ToArray();
    }

    private static PalaceGame Again(PalaceGame g) => GameSave.Read(new System.IO.BinaryReader(new System.IO.MemoryStream(Bytes(g))), 99);

    private static int Answers(int[] grid, int cell = 0)
    {
        while (cell < 36 && grid[cell] > 0) cell++;
        if (cell == 36) return 1;
        int found = 0;
        for (int n = 1; n <= 6 && found < 2; n++)
        {
            bool fits = true;
            for (int c = 0; c < 36; c++)
                if (grid[c] == n && (c / 6 == cell / 6 || c % 6 == cell % 6 || (c / 12 == cell / 12 && c % 6 / 3 == cell % 6 / 3))) fits = false;
            if (!fits) continue;
            grid[cell] = n;
            found += Answers(grid, cell + 1);
            grid[cell] = 0;
        }
        return found;
    }

    private static int CountCards(GameState s)
    {
        int n = s.DrawPile.Count + s.Discard.Count + s.BurnedCount;
        foreach (var p in s.Players) n += p.TotalCards;
        return n;
    }
}
