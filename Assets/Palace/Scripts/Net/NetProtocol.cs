using System;
using System.Collections.Generic;
using System.IO;
using Palace.Core;

namespace Palace.Net
{
    public enum MsgType : byte
    {
        Hello = 1,        // client -> host: my name
        Lobby = 2,        // host -> clients: who is in the room
        Ready = 3,        // client -> host: ready / not ready
        StartGame = 4,    // host -> clients: load the game scene
        InGame = 5,       // client -> host: game scene loaded, send me the table
        Update = 6,       // host -> client: events + the table as THIS player may see it
        Command = 7,      // client -> host: a move
        Error = 8,        // host -> client: that move was refused
        Closing = 9,      // host -> clients: the host has left
        Reaction = 10,    // client -> host: a quick reaction; host -> clients: who sent which reaction
        Rematch = 11,     // client -> host: I want a rematch; host -> clients: who wants one
        Rejoined = 12,    // host -> client: after a dropped connection, you have your seat back (player index)
        Speed = 13        // client -> host: speed the computers up (only people have finished); host -> clients: the table's speed (0-2)
    }

    public sealed class LobbySeat
    {
        public ulong ClientId;   // network id (host = 0); unused for bots
        public string Name;
        public bool IsBot;
        public bool Ready;
        public int Avatar = -1;  // profile picture (AvatarArt), -1 = initial letter
        // What this player wears (cosmetic ids), so everyone at the table sees it. Empty = the default.
        public string Banner = "", NameStyle = "", Font = "", Effect = "", Celebration = "", Frame = "", Back = "";
        public int Level;        // the player's level, shown next to their picture (0 = not known, e.g. a computer player)
        // For the friends leaderboard (Friends): a random id per phone, and that phone's points this week.
        public string PlayerId = "";
        public int WeekPoints, WeekId;
        public int WeekWins, WeekShedheads; // this week: games won, and times the Shedhead (last), for the leaderboard rivalries
        // Their Crew's id, tag, name and colour.
        public string CrewId = "", CrewTag = "", CrewName = "";
        public int CrewColour;
        // What they show off (Showcase ids) and how many items they own. Null = an older version.
        public string Showcase;
        public int Collected;
        // Host only (never sent): the device's rejoin token, and whether it dropped out mid-game.
        public string Token = "";
        public bool Dropped;

        public void WriteLook(BinaryWriter w)
        {
            w.Write(Banner ?? ""); w.Write(NameStyle ?? ""); w.Write(Font ?? ""); w.Write(Effect ?? ""); w.Write(Celebration ?? ""); w.Write(Frame ?? ""); w.Write(Back ?? "");
            w.Write((short)Math.Max(0, Math.Min(Level, 9999)));
            w.Write(PlayerId ?? "");
            w.Write(Math.Max(0, Math.Min(WeekPoints, 1000000)));
            w.Write(WeekId);
            w.Write((short)Math.Max(0, Math.Min(WeekWins, 9999)));
            w.Write((short)Math.Max(0, Math.Min(WeekShedheads, 9999)));
            w.Write(CrewId ?? ""); w.Write(CrewTag ?? ""); w.Write(CrewName ?? ""); w.Write((byte)Math.Max(0, Math.Min(CrewColour, 255)));
        }

        public void ReadLook(BinaryReader r)
        {
            Banner = Clip(r.ReadString()); NameStyle = Clip(r.ReadString()); Font = Clip(r.ReadString());
            Effect = Clip(r.ReadString()); Celebration = Clip(r.ReadString()); Frame = Clip(r.ReadString()); Back = Clip(r.ReadString());
            Level = Math.Max(0, Math.Min((int)r.ReadInt16(), 9999));
            PlayerId = Clip(r.ReadString());
            WeekPoints = Math.Max(0, Math.Min(r.ReadInt32(), 1000000));
            WeekId = r.ReadInt32();
            WeekWins = Math.Max(0, (int)r.ReadInt16());
            WeekShedheads = Math.Max(0, (int)r.ReadInt16());
            CrewId = Crew.CleanId(r.ReadString()); CrewTag = Crew.CleanTag(Clip(r.ReadString()));
            CrewName = PlayerNames.CleanText(r.ReadString(), Crew.NameMax); CrewColour = r.ReadByte();
            if (NameFilter.IsBlocked(CrewTag)) CrewTag = "";
            if (NameFilter.IsBlocked(CrewName)) CrewName = "";
        }

        // Sent on the end of a message, where older versions stop reading, so they can still play with this one.
        public void WriteExtras(BinaryWriter w)
        {
            w.Write(Showcase != null);
            w.Write(Showcase ?? "");
            w.Write((short)Math.Max(0, Math.Min(Collected, 9999)));
        }

        public void ReadExtras(BinaryReader r)
        {
            bool known = r.ReadBoolean();
            string ids = r.ReadString();
            int collected = r.ReadInt16();
            if (!known) return;
            Showcase = ids.Length <= 200 ? ids : "";
            Collected = Math.Max(0, collected);
        }

        private static string Clip(string id) => id != null && id.Length <= 48 ? id : "";
    }

    public enum NetCommandType : byte { PlayCards, PlayFaceDown, PickUp, DeclareSeven, ChooseAce, Swap, SwapDone, EndRun, DeclineSkip }

    public sealed class NetCommand
    {
        public NetCommandType Type;
        public PlaySource Source;
        public List<int> CardIds = new List<int>();
        public int Slot;
        public SevenCall Call;
        public bool Burn;
        public Rank AceValue = Rank.Ace;

        public CommandResult ApplyTo(PalaceGame game, int player)
        {
            switch (Type)
            {
                case NetCommandType.PlayCards: return game.PlayCards(player, Source, CardIds);
                case NetCommandType.PlayFaceDown: return game.PlayFaceDown(player, Slot);
                case NetCommandType.PickUp: return game.PickUp(player, Slot);
                case NetCommandType.DeclareSeven: return game.DeclareSeven(player, Call);
                case NetCommandType.Swap: return game.SwapCards(player, CardIds.Count > 0 ? CardIds[0] : -1, Slot);
                case NetCommandType.SwapDone: return game.FinishSwap(player);
                case NetCommandType.EndRun: return game.EndFaceDownRun(player);
                case NetCommandType.DeclineSkip: return game.DeclineSkip(player);
                default: return game.ChooseAce(player, Burn, AceValue);
            }
        }
    }

    // Turns messages into bytes and back.
    public static class NetProtocol
    {
        // lobby

        // Raise this whenever a change means older copies of the game can't play with newer ones.
        public const int ProtocolVersion = 14; // 3: card powers, 3 copy, face-down runs; 4: avatar frames in the look; 5: Aces in sets, face-up runs, card backs in the look; 6: pick up any time; 7: Wi-Fi room codes; 8: levels in the look; 9: player id and weekly points (friends); 10: passing 8s on; 11: more reaction phrases, skips that anyone in line can pass on, speeding up the computers once everyone has finished, weekly wins and Shedheads in the look; 12: no stopping a run once face-down cards are being turned over; 13: Crews in the look; 14: an Ace has the power of the card it stands for
        // Testing only (-palace-fake-version): pretend to be another version.
        public static int VersionOverride = -1;

        // Asking for a seat.
        public static byte[] Hello(string name, int avatar = -1, LobbySeat look = null, string token = "", string roomCode = "") => Build(MsgType.Hello, w =>
        {
            w.Write(name ?? "Player");
            w.Write((sbyte)avatar);
            (look ?? new LobbySeat()).WriteLook(w);
            w.Write(VersionOverride >= 0 ? VersionOverride : ProtocolVersion);
            w.Write(token ?? "");
            w.Write(roomCode ?? "");
            (look ?? new LobbySeat()).WriteExtras(w);
        });
        public static byte[] Ready(bool ready) => Build(MsgType.Ready, w => w.Write(ready));
        public static byte[] InGame() => Build(MsgType.InGame, w => { });
        public static byte[] Closing(string reason) => Build(MsgType.Closing, w => w.Write(reason ?? ""));
        public static byte[] Error(string error) => Build(MsgType.Error, w => w.Write(error ?? ""));

        // A quick reaction (index into Reactions.Phrases) from a player; the host fills in who sent it.
        public static byte[] Reaction(int player, int index) => Build(MsgType.Reaction, w => { w.Write(player); w.Write((byte)index); });
        public static byte[] Rematch(int player) => Build(MsgType.Rematch, w => w.Write(player));
        public static byte[] Speed(int index) => Build(MsgType.Speed, w => w.Write((byte)Math.Max(0, Math.Min(index, 2))));
        public static byte[] Rejoined(int player) => Build(MsgType.Rejoined, w => w.Write(player));

        public static byte[] Lobby(IReadOnlyList<LobbySeat> seats, HouseRules mode = null, int startsIn = -1) => Build(MsgType.Lobby, w =>
        {
            w.Write(seats.Count);
            foreach (var s in seats)
            {
                w.Write(s.ClientId);
                w.Write(s.Name ?? "");
                w.Write(s.IsBot);
                w.Write(s.Ready);
                w.Write((sbyte)s.Avatar);
                s.WriteLook(w);
            }
            WriteMode(w, mode ?? new HouseRules());
            w.Write((short)startsIn);
            foreach (var s in seats) s.WriteExtras(w);
        });

        // Everyone's extras, sent last (nothing there from an older host).
        public static void ReadSeatExtras(BinaryReader r, List<LobbySeat> seats)
        {
            if (r.BaseStream.Position >= r.BaseStream.Length) return;
            try { foreach (var s in seats) s.ReadExtras(r); }
            catch (Exception) { } // only decoration: never worth losing the room over
        }

        // Random games: seconds until the game starts, sent after the mode (-1 if it isn't counting down).
        public static int ReadStartsIn(BinaryReader r) => r.BaseStream.Position + 2 <= r.BaseStream.Length ? r.ReadInt16() : -1;

        // The host's game mode, sent after the seats (older versions simply stop reading before it).
        private static void WriteMode(BinaryWriter w, HouseRules r)
        {
            w.Write((byte)2); // mode format version (2 adds the card-power switches)
            w.Write((byte)r.DeckCount);
            w.Write((byte)r.HandCards);
            w.Write(r.FourOfAKindBurns);
            w.Write(r.SwapBeforePlay);
            // Card powers, one bit each.
            int powers = (r.TwoResets ? 1 : 0) | (r.ThreeCopies ? 2 : 0) | (r.SevenHigherLower ? 4 : 0) | (r.EightSkips ? 8 : 0)
                       | (r.EightSkipsWithTwoLeft ? 16 : 0) | (r.TenBurns ? 32 : 0) | (r.QueenReverses ? 64 : 0) | (r.AceChoice ? 128 : 0)
                       | (r.FaceDownRuns ? 256 : 0) | (r.PickUpByChoice ? 512 : 0) | (r.EightCounters ? 1024 : 0);
            w.Write(powers);
        }

        // Reads the mode after the lobby seats, or null if the host's version doesn't send one.
        public static HouseRules ReadMode(BinaryReader r)
        {
            if (r.BaseStream.Position + 5 > r.BaseStream.Length) return null;
            int version = r.ReadByte();
            if (version < 1) return null;
            var rules = new HouseRules
            {
                DeckCount = r.ReadByte(),
                HandCards = r.ReadByte(),
                FourOfAKindBurns = r.ReadBoolean(),
                SwapBeforePlay = r.ReadBoolean()
            };
            if (version >= 2 && r.BaseStream.Position + 4 <= r.BaseStream.Length)
            {
                int p = r.ReadInt32();
                rules.TwoResets = (p & 1) != 0;
                rules.ThreeCopies = (p & 2) != 0;
                rules.SevenHigherLower = (p & 4) != 0;
                rules.EightSkips = (p & 8) != 0;
                rules.EightSkipsWithTwoLeft = (p & 16) != 0;
                rules.TenBurns = (p & 32) != 0;
                rules.QueenReverses = (p & 64) != 0;
                rules.AceChoice = (p & 128) != 0;
                rules.FaceDownRuns = (p & 256) != 0;
                rules.PickUpByChoice = (p & 512) != 0;
                rules.EightCounters = (p & 1024) != 0;
            }
            if (rules.HandCards < 1 || rules.HandCards > 9) rules.HandCards = HouseRules.HandSize;
            if (rules.DeckCount > 4) rules.DeckCount = 0;
            return rules;
        }

        public static List<LobbySeat> ReadLobby(BinaryReader r)
        {
            int n = ReadCount(r, 64);
            var seats = new List<LobbySeat>(n);
            for (int i = 0; i < n; i++)
                {
                var seat = new LobbySeat { ClientId = r.ReadUInt64(), Name = PlayerNames.Clean(r.ReadString()), IsBot = r.ReadBoolean(), Ready = r.ReadBoolean(), Avatar = r.ReadSByte() };
                seat.ReadLook(r);
                seats.Add(seat);
            }
            return seats;
        }

        // Host tells a client which player number they are.
        public static byte[] StartGame(int yourPlayerIndex) => Build(MsgType.StartGame, w => w.Write(yourPlayerIndex));

        // commands

        public static byte[] Command(NetCommand c) => Build(MsgType.Command, w =>
        {
            w.Write((byte)c.Type);
            w.Write((byte)c.Source);
            w.Write(c.CardIds.Count);
            foreach (int id in c.CardIds) w.Write(id);
            w.Write(c.Slot);
            w.Write((byte)c.Call);
            w.Write(c.Burn);
            w.Write((byte)c.AceValue);
        });

        public static NetCommand ReadCommand(BinaryReader r)
        {
            var c = new NetCommand
            {
                Type = (NetCommandType)r.ReadByte(),
                Source = (PlaySource)r.ReadByte()
            };
            int n = ReadCount(r, 64);
            for (int i = 0; i < n; i++) c.CardIds.Add(r.ReadInt32());
            c.Slot = r.ReadInt32();
            c.Call = (SevenCall)r.ReadByte();
            c.Burn = r.ReadBoolean();
            c.AceValue = (Rank)r.ReadByte();
            return c;
        }

        // game updates

        // Events plus the full table, as seen by viewer.
        public static byte[] Update(GameState state, IReadOnlyList<GameEvent> events, int viewer) => Build(MsgType.Update, w =>
        {
            w.Write(viewer);
            w.Write(events.Count);
            foreach (var e in events) WriteEvent(w, e, viewer);
            WriteState(w, state, viewer);
        });

        public static (int viewer, List<GameEvent> events, GameState state) ReadUpdate(BinaryReader r)
        {
            int viewer = r.ReadInt32();
            int n = ReadCount(r, 4096);
            var events = new List<GameEvent>(n);
            for (int i = 0; i < n; i++) events.Add(ReadEvent(r));
            return (viewer, events, ReadState(r));
        }

        private static int hiddenId = -1;
        private static Card Hidden() => new Card(hiddenId--, Rank.Two, Suit.Clubs);

        private static void WriteEvent(BinaryWriter w, GameEvent e, int viewer)
        {
            w.Write((byte)e.Type);
            w.Write(e.Player);
            // Cards drawn from the deck are secret to everyone but the person drawing them.
            bool secret = e.Type == GameEventType.CardsDrawn && e.Player != viewer;
            w.Write(e.Cards.Count);
            foreach (var c in e.Cards) WriteCard(w, c, secret);
            WriteInts(w, e.Slots);
            WriteInts(w, e.Players);
            w.Write((byte)e.Source);
            w.Write((byte)e.Call);
            w.Write(e.Burn);
            w.Write((byte)e.AceValue);
            w.Write(e.Count);
            w.Write(e.Position);
            w.Write(e.Direction);
        }

        private static GameEvent ReadEvent(BinaryReader r)
        {
            var e = new GameEvent { Type = (GameEventType)r.ReadByte(), Player = r.ReadInt32() };
            int n = ReadCount(r, 1024);
            for (int i = 0; i < n; i++) e.Cards.Add(ReadCard(r));
            e.Slots = ReadInts(r);
            e.Players = ReadInts(r);
            e.Source = (PlaySource)r.ReadByte();
            e.Call = (SevenCall)r.ReadByte();
            e.Burn = r.ReadBoolean();
            e.AceValue = (Rank)r.ReadByte();
            e.Count = r.ReadInt32();
            e.Position = r.ReadInt32();
            e.Direction = r.ReadInt32();
            return e;
        }

        private static void WriteState(BinaryWriter w, GameState s, int viewer)
        {
            w.Write(s.Players.Count);
            foreach (var p in s.Players)
            {
                w.Write(p.Name ?? "");
                w.Write(p.IsBot);
                w.Write(p.FinishPosition);
                w.Write(p.SwapReady);
                bool hideHand = p.Index != viewer;
                w.Write(p.Hand.Count);
                foreach (var c in p.Hand) WriteCard(w, c, hideHand);
                foreach (var c in p.FaceUp) WriteSlot(w, c, false);
                foreach (var c in p.FaceDown) WriteSlot(w, c, true); // nobody may see face-down cards
            }
            w.Write(s.DrawPile.Count);   // only the size of the deck, never its order
            w.Write(s.Discard.Count);
            foreach (var c in s.Discard) WriteCard(w, c, false);
            WriteInts(w, s.FinishOrder);
            w.Write(s.TotalCards);
            w.Write(s.BurnedCount);
            w.Write(s.Current);
            w.Write(s.Direction);
            w.Write((byte)s.ActiveSeven);
            w.Write((byte)s.Phase);
            w.Write(s.TurnNumber);
            w.Write(s.PendingPlayer);
            w.Write(s.PendingCount);
            w.Write(s.AceValue.HasValue);
            w.Write((byte)(s.AceValue ?? Rank.Ace));
            w.Write(s.PendingAceValues.Count);
            foreach (var v in s.PendingAceValues) w.Write((byte)v);
            w.Write(s.PendingAceBurnAllowed);
            w.Write((byte)s.RunRank);
            WriteInts(w, new List<int>(s.WildAces));   // Aces played in a set, which copy the card below
            w.Write(s.RunTurnedOver);
        }

        private static GameState ReadState(BinaryReader r)
        {
            var s = new GameState();
            int n = ReadCount(r, 64);
            for (int i = 0; i < n; i++)
            {
                var p = new PlayerState(i, PlayerNames.Clean(r.ReadString()), r.ReadBoolean()) { FinishPosition = r.ReadInt32(), SwapReady = r.ReadBoolean() };
                int h = ReadCount(r, 1024);
                for (int k = 0; k < h; k++) p.Hand.Add(ReadCard(r));
                for (int k = 0; k < p.FaceUp.Length; k++) p.FaceUp[k] = ReadSlot(r);
                for (int k = 0; k < p.FaceDown.Length; k++) p.FaceDown[k] = ReadSlot(r);
                s.Players.Add(p);
            }
            int deck = ReadCount(r, 1024);
            for (int i = 0; i < deck; i++) s.DrawPile.Add(Hidden());
            int d = ReadCount(r, 1024);
            for (int i = 0; i < d; i++) s.Discard.Add(ReadCard(r));
            s.FinishOrder.AddRange(ReadInts(r));
            s.TotalCards = r.ReadInt32();
            s.BurnedCount = r.ReadInt32();
            s.Current = r.ReadInt32();
            s.Direction = r.ReadInt32();
            s.ActiveSeven = (SevenCall)r.ReadByte();
            s.Phase = (GamePhase)r.ReadByte();
            s.TurnNumber = r.ReadInt32();
            s.PendingPlayer = r.ReadInt32();
            s.PendingCount = r.ReadInt32();
            bool hasAce = r.ReadBoolean();
            var ace = (Rank)r.ReadByte();
            s.AceValue = hasAce ? ace : (Rank?)null;
            int pv = ReadCount(r, 16);
            for (int i = 0; i < pv; i++) s.PendingAceValues.Add((Rank)r.ReadByte());
            s.PendingAceBurnAllowed = r.ReadBoolean();
            s.RunRank = (Rank)r.ReadByte();
            foreach (int id in ReadInts(r)) s.WildAces.Add(id);
            s.RunTurnedOver = r.ReadBoolean();
            return s;
        }

        // helpers

        private static void WriteCard(BinaryWriter w, Card c, bool hidden)
        {
            if (hidden)
            {
                w.Write(-1);
                w.Write((byte)0);
                w.Write((byte)0);
                return;
            }
            w.Write(c.Id);
            w.Write((byte)c.Rank);
            w.Write((byte)c.Suit);
        }

        private static Card ReadCard(BinaryReader r)
        {
            int id = r.ReadInt32();
            byte rank = r.ReadByte();
            byte suit = r.ReadByte();
            return id < 0 ? Hidden() : new Card(id, (Rank)rank, (Suit)suit);
        }

        private static void WriteSlot(BinaryWriter w, Card? c, bool hidden)
        {
            w.Write(c.HasValue);
            if (c.HasValue) WriteCard(w, c.Value, hidden);
        }

        private static Card? ReadSlot(BinaryReader r) => r.ReadBoolean() ? ReadCard(r) : (Card?)null;

        private static void WriteInts(BinaryWriter w, List<int> values)
        {
            w.Write(values.Count);
            foreach (int v in values) w.Write(v);
        }

        private static List<int> ReadInts(BinaryReader r)
        {
            int n = ReadCount(r, 4096);
            var list = new List<int>(n);
            for (int i = 0; i < n; i++) list.Add(r.ReadInt32());
            return list;
        }

        // Reads how many items follow, refusing silly numbers.
        private static int ReadCount(BinaryReader r, int max)
        {
            int n = r.ReadInt32();
            if (n < 0 || n > max) throw new InvalidDataException("Bad count in a network message");
            return n;
        }

        private static byte[] Build(MsgType type, Action<BinaryWriter> body)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write((byte)type);
                body(w);
                w.Flush();
                return ms.ToArray();
            }
        }
    }
}
