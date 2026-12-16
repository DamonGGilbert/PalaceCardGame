using Palace.Core;

namespace Palace
{
    // Quick reactions: a fixed set of friendly phrases (no free typing, so nothing to moderate).
    public static class Reactions
    {
        // The phrases, in button order. Add new ones at the end so online indexes stay the same.
        public static readonly string[] Phrases =
        {
            "Nice one!", "Well played!", "Unlucky!", "Ouch, sorry!",
            "Good game!", "So close!", "Big brain move!", "You're on fire!",
            "Not the pile!", "Respect!", "Hehe, oops!", "My turn to shine!",
            "What a save!", "Lucky escape!", "Plot twist!", "Not again!", "Sneaky!", "Here we go!",
            "Oh no you don't!", "Saved by the 10!", "Pile party!", "Nice shot!"
        };

        // The order the phrases are shown in the React panel: "Nice shot!" sits next to "What a save!".
        public static readonly int[] PanelOrder = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 21, 13, 14, 15, 16, 17, 18, 19, 20 };

        // Every reaction people can send: the phrases first, then the emojis (EmojiArt), in that order.
        public static int Count => Phrases.Length + EmojiArt.Count;
        // ...and the computer characters' own lines after those (Characters), which only they can say.
        public static int Total => Count + Characters.LineCount;
        public static bool IsEmoji(int index) => index >= Phrases.Length;
        public static int Emoji(int emoji) => Phrases.Length + emoji;

        // Emoji numbers (see EmojiArt.Names).
        public const int Smile = 0, Laughing = 1, Wink = 2, Wow = 3, Aww = 4, Cool = 5, HeartEyes = 6, Heart = 7, Fire = 8, Crown = 9, Star = 10, Cards = 11;

        public const int NiceOne = 0, WellPlayed = 1, Unlucky = 2, OuchSorry = 3, GoodGame = 4, SoClose = 5,
            BigBrain = 6, OnFire = 7, NotThePile = 8, Respect = 9, Oops = 10, MyTurn = 11, WhatASave = 12, NotAgain = 15, NiceShot = 21;

        // A character's own line about something that just happened to them, or index -1.
        public static (int player, int index) CharacterLine(GameEvent e, GameState s, System.Random rng)
        {
            Moment moment;
            double chance;
            int who = e.Player;
            switch (e.Type)
            {
                case GameEventType.PileBurned: moment = rng.NextDouble() < 0.5 ? Moment.Burn : Moment.BurnAgain; chance = 0.6; break;
                case GameEventType.PileCollected:
                    if (e.Cards.Count < 4) return (-1, -1);
                    moment = Moment.PickUp; chance = 0.6; break;
                case GameEventType.PlayersSkipped:
                    if (e.Players.Count == 0) return (-1, -1);
                    who = e.Players[rng.Next(e.Players.Count)];
                    moment = Moment.Skipped; chance = 0.35; break;
                case GameEventType.PlayerFinished:
                    if (e.Position != 1 && e.Position != s.Players.Count) return (-1, -1);
                    moment = e.Position == 1 ? Moment.Win : Moment.Lose; chance = 1; break;
                case GameEventType.CardsPlayed: moment = Moment.Quip; chance = 0.03; break;
                default: return (-1, -1);
            }
            if (who < 0 || who >= s.Players.Count || !s.Players[who].IsBot || rng.NextDouble() > chance) return (-1, -1);
            var c = Characters.Find(s.Players[who].Name);
            return c == null ? (-1, -1) : (who, Characters.LineIndex(c, moment));
        }

        // A character set off by someone else's move (or their own): who, or null. Their quirk decides what they say.
        public static (int player, Character who) QuirkFor(GameEvent e, GameState s, System.Random rng)
        {
            When others, own = 0;
            double often = 1;
            switch (e.Type)
            {
                case GameEventType.PileBurned: others = When.OthersBurn; break;
                case GameEventType.PileCollected: others = When.OthersPickUp; break;
                case GameEventType.PlayersSkipped: others = When.OthersSkip; break;
                case GameEventType.CardsPlayed: others = When.OthersPlay; own = When.OwnPlay; often = 0.2; break; // it happens all the time, so only now and then
                default: return (-1, null);
            }
            int n = s.Players.Count, start = rng.Next(n);
            for (int k = 0; k < n; k++)
            {
                int i = (start + k) % n;
                if (!s.Players[i].IsBot) continue;
                var c = Characters.Find(s.Players[i].Name);
                if (c == null || (c.Triggers & (i == e.Player ? own : others)) == 0 || rng.NextDouble() > c.Chance * often) continue;
                return (i, c);
            }
            return (-1, null);
        }

        // How a computer player might react to something that just happened. Returns the reaction index and who says it, or index -1 for no reaction.
        public static (int player, int index) BotReaction(GameEvent e, GameState s, System.Random rng)
        {
            int Bot(int except)
            {
                // A random computer player still at the table, not the one the event is about.
                int n = s.Players.Count, start = rng.Next(n);
                for (int k = 0; k < n; k++)
                {
                    int i = (start + k) % n;
                    if (i != except && s.Players[i].IsBot) return i;
                }
                return -1;
            }

            int[] pick(params int[] options) => options;
            int[] lines;
            int who;
            switch (e.Type)
            {
                case GameEventType.PileBurned:
                    if (rng.NextDouble() > 0.35) return (-1, -1);
                    who = Bot(e.Player);
                    lines = pick(NiceOne, OnFire, BigBrain, Respect, Emoji(Fire), Emoji(Fire), Emoji(Wow));
                    break;
                case GameEventType.PileCollected:
                    if (e.Count == 1) // picked up by choice: a bot admires (or doubts) the tactic
                    {
                        if (rng.NextDouble() > 0.4) return (-1, -1);
                        who = Bot(e.Player);
                        lines = pick(BigBrain, Respect, Emoji(Wow));
                        break;
                    }
                    if (e.Cards.Count < 5 || rng.NextDouble() > 0.5) return (-1, -1);
                    if (s.Players[e.Player].IsBot && rng.NextDouble() < 0.5) { who = e.Player; lines = pick(NotThePile, Oops); }
                    else { who = Bot(e.Player); lines = pick(Unlucky, OuchSorry, SoClose, Emoji(Aww), Emoji(Wow)); }
                    break;
                case GameEventType.PlayersSkipped:
                    if (!s.Players[e.Player].IsBot || rng.NextDouble() > 0.3) return (-1, -1);
                    who = e.Player;
                    lines = pick(Oops, OuchSorry, Emoji(Wink));
                    break;
                case GameEventType.PlayerFinished:
                    if (e.Position != 1 || rng.NextDouble() > 0.6) return (-1, -1);
                    who = Bot(e.Player);
                    lines = pick(WellPlayed, Respect, NiceOne, Emoji(Crown), Emoji(Star));
                    break;
                case GameEventType.GameOver:
                    if (rng.NextDouble() > 0.7) return (-1, -1);
                    who = Bot(-1);
                    lines = pick(GoodGame, WellPlayed, Emoji(Heart), Emoji(Smile));
                    break;
                default:
                    return (-1, -1);
            }
            return who < 0 ? (-1, -1) : (who, lines[rng.Next(lines.Length)]);
        }

        // A computer player's friendly reply to a person's reaction (or -1 for none).
        public static int BotReply(int index, System.Random rng)
        {
            if (rng.NextDouble() > 0.35) return -1;
            switch (index)
            {
                case GoodGame: return GoodGame;
                case WellPlayed: case NiceOne: case Respect: case BigBrain: case OnFire: case NiceShot: return rng.NextDouble() < 0.5 ? Respect : Oops;
                case Unlucky: case OuchSorry: case SoClose: return rng.NextDouble() < 0.5 ? MyTurn : SoClose;
                case NotThePile: return Unlucky;
                default: return rng.NextDouble() < 0.5 ? Oops : NiceOne;
            }
        }
    }
}
