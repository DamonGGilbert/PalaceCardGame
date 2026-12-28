using System.Collections.Generic;
using System.IO;

namespace Palace.Core
{
    // A whole game as bytes, so it can be put away and carried on later. Read throws if the bytes aren't a proper game.
    public static class GameSave
    {
        public static void Write(BinaryWriter w, PalaceGame game)
        {
            HouseRules r = game.Rules;
            w.Write(r.HandCards); w.Write(r.FaceDownCards); w.Write(r.DeckCount); w.Write(r.SecondDeckFromPlayers); w.Write(r.DuelHand);
            foreach (bool on in new[] { r.TenPlayableOnAnything, r.BurnAllowedOnLowerSeven, r.AceValueMayEqualTop, r.EightSkipsWithTwoLeft, r.TwoResets, r.ThreeCopies, r.SevenHigherLower,
                         r.EightSkips, r.EightCounters, r.TenBurns, r.QueenReverses, r.AceChoice, r.FaceDownRuns, r.FaceUpPickUpTakesOne, r.PickUpByChoice, r.SwapBeforePlay, r.Duel, r.FourOfAKindBurns })
                w.Write(on);

            GameState s = game.State;
            w.Write(s.Players.Count);
            foreach (PlayerState p in s.Players)
            {
                w.Write(p.Name ?? "");
                w.Write(p.IsBot);
                w.Write(p.FinishPosition);
                w.Write(p.SwapReady);
                WriteCards(w, p.Hand);
                WriteSlots(w, p.FaceUp);
                WriteSlots(w, p.FaceDown);
            }
            WriteCards(w, s.DrawPile);
            WriteCards(w, s.Discard);
            WriteInts(w, s.FinishOrder);
            w.Write(s.TotalCards); w.Write(s.BurnedCount); w.Write(s.Current); w.Write(s.Direction); w.Write((int)s.ActiveSeven); w.Write((int)s.Phase); w.Write(s.TurnNumber);
            w.Write(s.PendingPlayer); w.Write(s.PendingCount);
            w.Write(s.AceValue.HasValue ? (int)s.AceValue.Value : 0);
            WriteInts(w, s.PendingAceValues.ConvertAll(v => (int)v));
            w.Write(s.PendingAceBurnAllowed);
            w.Write((int)s.RunRank); w.Write(s.RunTurnedOver);
            w.Write(s.SkipFrom); w.Write(s.SkipPassedOn); w.Write(s.SkipPos);
            WriteInts(w, s.SkipDeclined);
            WriteInts(w, s.WildAces);
            var (copyOnly, offered, after, made) = game.RunDetails;
            w.Write(copyOnly); w.Write(offered); w.Write(after); w.Write(made);
        }

        public static PalaceGame Read(BinaryReader r, int seed)
        {
            var rules = new HouseRules
            {
                HandCards = r.ReadInt32(), FaceDownCards = r.ReadInt32(), DeckCount = r.ReadInt32(), SecondDeckFromPlayers = r.ReadInt32(), DuelHand = r.ReadInt32(),
                TenPlayableOnAnything = r.ReadBoolean(), BurnAllowedOnLowerSeven = r.ReadBoolean(), AceValueMayEqualTop = r.ReadBoolean(), EightSkipsWithTwoLeft = r.ReadBoolean(),
                TwoResets = r.ReadBoolean(), ThreeCopies = r.ReadBoolean(), SevenHigherLower = r.ReadBoolean(), EightSkips = r.ReadBoolean(), EightCounters = r.ReadBoolean(),
                TenBurns = r.ReadBoolean(), QueenReverses = r.ReadBoolean(), AceChoice = r.ReadBoolean(), FaceDownRuns = r.ReadBoolean(), FaceUpPickUpTakesOne = r.ReadBoolean(),
                PickUpByChoice = r.ReadBoolean(), SwapBeforePlay = r.ReadBoolean(), Duel = r.ReadBoolean(), FourOfAKindBurns = r.ReadBoolean()
            };

            var s = new GameState();
            int players = Between(r.ReadInt32(), 2, 10);
            for (int i = 0; i < players; i++)
            {
                var p = new PlayerState(i, r.ReadString(), r.ReadBoolean(), Between(rules.FaceDownCards, 0, 20)) { FinishPosition = r.ReadInt32(), SwapReady = r.ReadBoolean() };
                ReadCards(r, p.Hand);
                ReadSlots(r, p.FaceUp);
                ReadSlots(r, p.FaceDown);
                s.Players.Add(p);
            }
            ReadCards(r, s.DrawPile);
            ReadCards(r, s.Discard);
            ReadInts(r, s.FinishOrder);
            s.TotalCards = r.ReadInt32(); s.BurnedCount = r.ReadInt32(); s.Current = Between(r.ReadInt32(), 0, players - 1); s.Direction = r.ReadInt32();
            s.ActiveSeven = (SevenCall)r.ReadInt32(); s.Phase = (GamePhase)r.ReadInt32(); s.TurnNumber = r.ReadInt32();
            s.PendingPlayer = Between(r.ReadInt32(), -1, players - 1); s.PendingCount = r.ReadInt32();
            int ace = r.ReadInt32();
            s.AceValue = ace > 0 ? (Rank)ace : (Rank?)null;
            var values = new List<int>();
            ReadInts(r, values);
            foreach (int v in values) s.PendingAceValues.Add((Rank)v);
            s.PendingAceBurnAllowed = r.ReadBoolean();
            s.RunRank = (Rank)r.ReadInt32(); s.RunTurnedOver = r.ReadBoolean();
            s.SkipFrom = r.ReadInt32(); s.SkipPassedOn = r.ReadBoolean(); s.SkipPos = r.ReadInt32();
            ReadInts(r, s.SkipDeclined);
            ReadInts(r, s.WildAces);

            int cards = s.DrawPile.Count + s.Discard.Count + s.BurnedCount;
            foreach (PlayerState p in s.Players) cards += p.TotalCards;
            if (cards != s.TotalCards) throw new InvalidDataException("cards are missing");
            return new PalaceGame(s, rules, seed) { RunDetails = (r.ReadBoolean(), r.ReadInt32(), r.ReadBoolean(), r.ReadBoolean()) };
        }

        private static int Between(int value, int least, int most) => value >= least && value <= most ? value : throw new InvalidDataException("out of range");

        private static void WriteCard(BinaryWriter w, Card c) { w.Write((short)c.Id); w.Write((byte)c.Rank); w.Write((byte)c.Suit); }

        private static Card ReadCard(BinaryReader r) => new Card(r.ReadInt16(), (Rank)Between(r.ReadByte(), 2, 14), (Suit)Between(r.ReadByte(), 0, 3));

        private static void WriteCards(BinaryWriter w, List<Card> cards)
        {
            w.Write(cards.Count);
            foreach (Card c in cards) WriteCard(w, c);
        }

        private static void ReadCards(BinaryReader r, List<Card> cards)
        {
            for (int n = Between(r.ReadInt32(), 0, 2000); n > 0; n--) cards.Add(ReadCard(r));
        }

        private static void WriteSlots(BinaryWriter w, Card?[] slots)
        {
            foreach (Card? c in slots)
            {
                w.Write(c.HasValue);
                if (c.HasValue) WriteCard(w, c.Value);
            }
        }

        private static void ReadSlots(BinaryReader r, Card?[] slots)
        {
            for (int i = 0; i < slots.Length; i++) if (r.ReadBoolean()) slots[i] = ReadCard(r);
        }

        private static void WriteInts(BinaryWriter w, ICollection<int> list)
        {
            w.Write(list.Count);
            foreach (int v in list) w.Write(v);
        }

        private static void ReadInts(BinaryReader r, ICollection<int> list)
        {
            for (int n = Between(r.ReadInt32(), 0, 2000); n > 0; n--) list.Add(r.ReadInt32());
        }
    }
}
