using System;
using System.Collections.Generic;
using System.IO;
using Palace.Core;

namespace Palace
{
    // What a game pays: coins for the place you finish, plus coins for the good plays you made, both worth more against tougher computers.
    // Nothing here is left to chance: the same game always pays the same. No Unity in this file, so thousands of games can be run through it to check the balance.
    public sealed class PlayCoins
    {
        public enum Play { FourOfAKind, Burn, BigBurn, Reverses, Skips, BigSet, SkipPassedOn, LuckyRun, NoPickUps, Comeback, BigTable }

        // Coins each (before the skill multiplier), and the most times it can pay in one game, so dragging a game out never beats winning it.
        private static readonly (string name, int coins, int most)[] Table =
        {
            ("Four of a kind burn", 8, 3),
            ("Pile burnt", 2, 4),
            ("Big burn, 10+ cards", 6, 2),
            ("3 reverses", 8, 2),
            ("3 players skipped", 6, 3),
            ("3 or more cards at once", 4, 3),
            ("Skip passed on", 4, 2),
            ("Face-down cards, no slips", 12, 1),
            ("Never picked up", 8, 1),
            ("Comeback win", 15, 1),
            ("Big table win", 10, 1)
        };

        // What a game is worth: the computers' skill (0 Easy, 1 Normal, 2 Hard), or online, who you're playing. -1 (online with only computers) pays like Easy.
        public const int WithFriends = 3, WithStrangers = 4;

        public const int WinCoins = 30, LastCoins = 10, MostPlayCoins = 80;
        private const int TypicalWin = 50; // what most wins come to with their good plays (checked over thousands of games)

        public struct Line
        {
            public string Name;
            public int Times, Coins;
        }

        private readonly int[] paid = new int[Table.Length]; // times each has paid
        private int points, reverses, skipped, flips;
        private bool burnCard, pickedUp, bigPickUp, badFlip;

        public bool PickedUp => pickedUp;
        public bool BigPickUp => bigPickUp;

        // For SavedMatch: a game that's carried on later still pays for what was already done.
        public void Write(BinaryWriter w)
        {
            w.Write(paid.Length);
            foreach (int n in paid) w.Write(n);
            foreach (int n in new[] { points, reverses, skipped, flips }) w.Write(n);
            foreach (bool on in new[] { burnCard, pickedUp, bigPickUp, badFlip }) w.Write(on);
        }

        public static PlayCoins Read(BinaryReader r)
        {
            var c = new PlayCoins();
            if (r.ReadInt32() != c.paid.Length) throw new InvalidDataException("another version");
            for (int i = 0; i < c.paid.Length; i++) c.paid[i] = r.ReadInt32();
            c.points = r.ReadInt32(); c.reverses = r.ReadInt32(); c.skipped = r.ReadInt32(); c.flips = r.ReadInt32();
            c.burnCard = r.ReadBoolean(); c.pickedUp = r.ReadBoolean(); c.bigPickUp = r.ReadBoolean(); c.badFlip = r.ReadBoolean();
            return c;
        }

        public PlayCoins Copy()
        {
            using (var bytes = new MemoryStream())
            {
                Write(new BinaryWriter(bytes));
                bytes.Position = 0;
                return Read(new BinaryReader(bytes));
            }
        }

        // Everything that happens at the table, in order; only what this player does counts. Returns the plays that just paid, or null.
        public List<Play> OnEvent(GameEvent e, int player)
        {
            if (e.Player != player) return null;
            List<Play> now = null;
            switch (e.Type)
            {
                case GameEventType.CardsPlayed:
                    if (e.Cards.Count >= 3) Pay(Play.BigSet, ref now);
                    burnCard = e.Cards.Exists(c => c.Rank == Rank.Ten);
                    if (e.Source == PlaySource.FaceDown) flips += e.Cards.Count;
                    break;
                case GameEventType.AceChosen:
                    burnCard = e.Burn;
                    break;
                case GameEventType.PileBurned:
                    Pay(burnCard ? Play.Burn : Play.FourOfAKind, ref now);
                    if (e.Cards.Count >= 10) Pay(Play.BigBurn, ref now);
                    burnCard = false;
                    break;
                case GameEventType.DirectionReversed:
                    if (++reverses % 3 == 0) Pay(Play.Reverses, ref now);
                    break;
                case GameEventType.PlayersSkipped:
                    int before = skipped / 3;
                    skipped += e.Players.Count;
                    if (skipped / 3 > before) Pay(Play.Skips, ref now);
                    break;
                case GameEventType.SkipPassedOn:
                    Pay(Play.SkipPassedOn, ref now);
                    break;
                case GameEventType.PileCollected:
                    pickedUp = true;
                    if (e.Cards.Count >= 10) bigPickUp = true;
                    if (flips > 0) badFlip = true;
                    break;
            }
            return now;
        }

        private void Pay(Play play, ref List<Play> now)
        {
            int i = (int)play;
            if (paid[i] >= Table[i].most || points + Table[i].coins > MostPlayCoins) return;
            paid[i]++;
            points += Table[i].coins;
            (now ?? (now = new List<Play>())).Add(play);
        }

        // Call once, when the game is over: the plays only known at the end.
        public void Finish(int position, int players)
        {
            List<Play> now = null;
            if (position == 1 && bigPickUp) Pay(Play.Comeback, ref now);
            if (position == 1 && players >= 6) Pay(Play.BigTable, ref now);
            if (position < players && flips >= 3 && !badFlip) Pay(Play.LuckyRun, ref now);
            if (position < players && !pickedUp) Pay(Play.NoPickUps, ref now);
        }

        // The good plays that paid, best first.
        public List<Line> Lines(int botLevel)
        {
            var lines = new List<Line>();
            for (int i = 0; i < Table.Length; i++)
                if (paid[i] > 0) lines.Add(new Line { Name = Table[i].name, Times = paid[i], Coins = paid[i] * CoinsFor((Play)i, botLevel) });
            lines.Sort((a, b) => b.Coins.CompareTo(a.Coins));
            return lines;
        }

        // Good plays are worth XP as well, a little more against tougher computers.
        public int Xp(int botLevel) => points * (botLevel == 2 || botLevel == WithFriends ? 4 : botLevel == 1 || botLevel == WithStrangers ? 3 : 2) / 4;

        public static string NameOf(Play play) => Table[(int)play].name;
        public static int CoinsFor(Play play, int botLevel) => Scale(Table[(int)play].coins, botLevel);
        public static int TypicalWinCoins(int botLevel) => Scale(TypicalWin, botLevel);

        // For the place on its own. The Shedhead gets the same at every skill.
        public static int PlaceCoins(int position, int players, int botLevel) =>
            position == players ? LastCoins : Scale(position == 1 ? WinCoins : Math.Max(10, 22 - (position - 2) * 3), botLevel);

        // Easy x1, Normal x2.5, Hard and friends x6, strangers x5.
        private static int Scale(int coins, int botLevel) => botLevel == 2 || botLevel == WithFriends ? coins * 6 : botLevel == WithStrangers ? coins * 5 : botLevel == 1 ? (coins * 5 + 1) / 2 : coins;
    }
}
