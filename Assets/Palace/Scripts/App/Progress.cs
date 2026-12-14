using System;
using System.Collections.Generic;
using Palace.Core;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Everything that gives players a reason to come back, saved on the device (and in the cloud
    /// backup): lifetime stats, XP and levels, achievements, three daily challenges and a daily
    /// streak reward. All rewards are coins for the Customise screen; the rules of the game are
    /// never affected.
    ///
    /// The game reports the local player's moves with OnLocalEvent() as they are animated, and the
    /// result with FinishGame(). Unlocks raise Celebrate so the table can show a banner straight away.
    /// Every number worth tuning (XP, coin rewards, targets) is in the tables at the top.
    /// </summary>
    public static class Progress
    {
        public enum Stat
        {
            GamesPlayed, Wins, Shedheads, CardsPlayed, Burns, AceBurns, PickUps, BiggestPickUp, PlayersSkipped,
            BiggestSkip, Reverses, SevensCalled, MultiPlays, Quads, WinStreak, BestWinStreak, HardWins, CleanWins,
            BigTableWins, TenPlayerWins, ComebackWins, MultiplayerGames, DailiesDone, DayStreak, BestDayStreak,
            TutorialDone, Level,
            // The fun stats (saved by name, so new ones go at the end)
            Escapes, EscapeStreak, BestEscapeStreak, TopHalfFinishes, TenBurns, FourKindBurns, BiggestBurn,
            TwoResets, ThreesPlayed, TimesSkipped, CardsPickedUp, TacticalPickUps, FaceDownFlips, ReactionsSent,
            // Streak freezes held, and days of all-3-dailies towards the next one
            StreakFreezes, FreezeProgress,
            // Seconds spent at the table (counted while a game is on, not paused)
            SecondsPlayed
        }

        /// <summary>A challenge or achievement target: reach Target in one stat.</summary>
        public sealed class Goal
        {
            public string Id, Title, Description;
            public Stat Stat;
            public int Target, Coins;
            public Goal(string id, string title, string description, Stat stat, int target, int coins)
            {
                Id = id; Title = title; Description = description; Stat = stat; Target = target; Coins = coins;
            }
        }

        // ------------------------------------------------------------------ tuning

        public const int DailyBonusCoins = 75, DailyBonusXp = 50, TutorialXp = 60;
        public static int XpToNextLevel(int level) => 100 + 25 * (level - 1);
        public static int LevelUpCoins(int newLevel) => 40 + 10 * newLevel;

        public static readonly Goal[] Achievements =
        {
            new Goal("tutorial", "Class Dismissed", "Finish the guided game.", Stat.TutorialDone, 1, 100),
            new Goal("win1", "Winner Winner", "Win your first game.", Stat.Wins, 1, 50),
            new Goal("win10", "Card Shark", "Win 10 games.", Stat.Wins, 10, 150),
            new Goal("win50", "Top Dog", "Win 50 games.", Stat.Wins, 50, 400),
            new Goal("games10", "Regular", "Play 10 games.", Stat.GamesPlayed, 10, 75),
            new Goal("games50", "Pub Legend", "Play 50 games.", Stat.GamesPlayed, 50, 200),
            new Goal("games200", "Lifer", "Play 200 games.", Stat.GamesPlayed, 200, 500),
            new Goal("burn25", "Pyromaniac", "Burn the pile 25 times.", Stat.Burns, 25, 100),
            new Goal("burn100", "Inferno", "Burn the pile 100 times.", Stat.Burns, 100, 250),
            new Goal("streak3", "On Fire", "Win 3 games in a row.", Stat.BestWinStreak, 3, 150),
            new Goal("streak5", "Unstoppable", "Win 5 games in a row.", Stat.BestWinStreak, 5, 300),
            new Goal("bigtable", "Crowd Pleaser", "Win a game with 6 or more players.", Stat.BigTableWins, 1, 150),
            new Goal("fullhouse", "Full House", "Win a 10-player game.", Stat.TenPlayerWins, 1, 250),
            new Goal("hard1", "Giant Slayer", "Win against Hard computers.", Stat.HardWins, 1, 150),
            new Goal("hard10", "Boss Level", "Win 10 games against Hard computers.", Stat.HardWins, 10, 400),
            new Goal("clean", "Untouchable", "Win without picking up the pile once.", Stat.CleanWins, 1, 150),
            new Goal("comeback", "Comeback Kid", "Win after picking up 10 or more cards at once.", Stat.ComebackWins, 1, 200),
            new Goal("hoarder", "Hoarder", "Pick up 15 or more cards at once.", Stat.BiggestPickUp, 15, 50),
            new Goal("skip3", "Skip Day", "Skip 3 players with one play.", Stat.BiggestSkip, 3, 100),
            new Goal("quad", "Four of a Kind", "Play four cards of the same rank at once.", Stat.Quads, 1, 150),
            new Goal("social1", "Social Butterfly", "Finish a multiplayer game.", Stat.MultiplayerGames, 1, 75),
            new Goal("social10", "Party Animal", "Finish 10 multiplayer games.", Stat.MultiplayerGames, 10, 200),
            new Goal("shedhead", "Wear the Crown", "Be the Shedhead for the first time.", Stat.Shedheads, 1, 25),
            new Goal("daily10", "Daily Grind", "Complete 10 daily challenges.", Stat.DailiesDone, 10, 150),
            new Goal("days7", "Week Streak", "Play 7 days in a row.", Stat.BestDayStreak, 7, 200),
            new Goal("level10", "Double Digits", "Reach level 10.", Stat.Level, 10, 250),
            new Goal("cards1000", "Card Thrower", "Play 1,000 cards.", Stat.CardsPlayed, 1000, 200),
            new Goal("escape5", "Escape Artist", "Avoid being the Shedhead 5 games in a row.", Stat.BestEscapeStreak, 5, 150),
            new Goal("tactic10", "Mastermind", "Pick up the pile by choice 10 times.", Stat.TacticalPickUps, 10, 100),
            new Goal("bonfire", "Bonfire Night", "Burn a pile of 15 or more cards.", Stat.BiggestBurn, 15, 100)
        };

        /// <summary>What a daily challenge counts.</summary>
        public enum Track
        {
            Games, Wins, Burns, Skips, Reverses, MultiPlays, TopHalf, NoPickUpGame, Sevens, AceBurns, BigTableGame,
            HardWin, SpecialCards,
            // added later (keep the order: saves don't store these, but keep it tidy)
            CardsPlayed, Twos, Tens, FourOfAKind, Threes, FaceDownPlays, DoubleSkip, WheelSpins, NormalWin
        }

        public sealed class Daily
        {
            public string Id, Text;
            public Track Track;
            public int Target, Coins;
            public Daily(string id, string text, Track track, int target, int coins)
            {
                Id = id; Text = text; Track = track; Target = target; Coins = coins;
            }
        }

        public static readonly Daily[] DailyPool =
        {
            new Daily("games3", "Play 3 games", Track.Games, 3, 40),
            new Daily("games5", "Play 5 games", Track.Games, 5, 70),
            new Daily("win1", "Win a game", Track.Wins, 1, 50),
            new Daily("win2", "Win 2 games", Track.Wins, 2, 80),
            new Daily("burn3", "Burn the pile 3 times", Track.Burns, 3, 50),
            new Daily("burn5", "Burn the pile 5 times", Track.Burns, 5, 80),
            new Daily("skip3", "Skip 3 players with 8s", Track.Skips, 3, 40),
            new Daily("rev2", "Reverse play twice with a Queen", Track.Reverses, 2, 40),
            new Daily("multi4", "Play 2 or more cards together, 4 times", Track.MultiPlays, 4, 40),
            new Daily("top2", "Be one of the first half of players to finish, twice (like 1st or 2nd of 4)", Track.TopHalf, 2, 60),
            new Daily("clean1", "Finish a game without picking up the pile", Track.NoPickUpGame, 1, 70),
            new Daily("seven3", "Call HIGHER or LOWER with a 7, 3 times", Track.Sevens, 3, 40),
            new Daily("ace1", "Burn the pile with an Ace", Track.AceBurns, 1, 50),
            new Daily("big1", "Play a game with 5 or more players to the end", Track.BigTableGame, 1, 50),
            new Daily("hard1", "Win a game against Hard computers", Track.HardWin, 1, 90),
            new Daily("special5", "Play 5 special cards (2, 7, 8, 10, Q or A)", Track.SpecialCards, 5, 40),
            new Daily("cards30", "Play 30 cards", Track.CardsPlayed, 30, 40),
            new Daily("two3", "Reset the pile with a 2, 3 times", Track.Twos, 3, 40),
            new Daily("ten2", "Burn the pile with a 10, twice", Track.Tens, 2, 50),
            new Daily("quad1", "Burn the pile with four of a kind", Track.FourOfAKind, 1, 80),
            new Daily("three3", "Copy the card below with a 3, 3 times", Track.Threes, 3, 40),
            new Daily("down3", "Play 3 of your face-down cards", Track.FaceDownPlays, 3, 50),
            new Daily("dskip1", "Skip 2 players at once with two 8s", Track.DoubleSkip, 1, 60),
            new Daily("spin1", "Spin the prize wheel", Track.WheelSpins, 1, 30),
            new Daily("normal1", "Win a game against Normal or Hard computers (or friends)", Track.NormalWin, 1, 70)
        };

        // ------------------------------------------------------------------ events

        /// <summary>Something worth a banner: (headline, detail), e.g. ("Achievement unlocked!", "Pyromaniac  +100 coins").</summary>
        public static event Action<string, string> Celebrate;
        public static event Action Changed;

        // ------------------------------------------------------------------ stats, XP, levels

        public static int Get(Stat s) => PlayerPrefs.GetInt("palace.stat." + s, 0);

        private static void Set(Stat s, int value) => PlayerPrefs.SetInt("palace.stat." + s, value);
        private static void Add(Stat s, int amount = 1) => Set(s, Get(s) + amount);

        /// <summary>Time at the table, added by the game every so often (and when you leave it).</summary>
        public static void AddPlayTime(int seconds)
        {
            if (seconds <= 0) return;
            Add(Stat.SecondsPlayed, seconds);
            PlayerPrefs.Save();
        }

        /// <summary>"3h 25m", or "12 min" under an hour.</summary>
        public static string PlayTimeText()
        {
            int minutes = Get(Stat.SecondsPlayed) / 60;
            return minutes >= 60 ? Loc.F("{0}h {1}m", (minutes / 60).ToString("N0"), minutes % 60) : Loc.F("{0} min", minutes);
        }
        private static void Max(Stat s, int value) { if (value > Get(s)) Set(s, value); }

        public static int TotalXp => PlayerPrefs.GetInt("palace.xp", 0);

        public static int LevelFor(int xp, out int into, out int needed)
        {
            int level = 1;
            needed = XpToNextLevel(level);
            while (xp >= needed)
            {
                xp -= needed;
                level++;
                needed = XpToNextLevel(level);
            }
            into = xp;
            return level;
        }

        public static int Level => LevelFor(TotalXp, out _, out _);

        /// <summary>0..1 progress through the current level.</summary>
        public static float LevelFraction
        {
            get
            {
                LevelFor(TotalXp, out int into, out int needed);
                return into / (float)needed;
            }
        }

        /// <summary>XP from outside a game (the prize wheel). Level-ups pay their coins as usual.</summary>
        public static void AwardXp(int amount)
        {
            AddXp(amount);
            if (!inGame) gameXp = 0; // not part of any game's results
            Save();
        }

        private static void AddXp(int amount)
        {
            if (amount <= 0) return;
            int before = Level;
            PlayerPrefs.SetInt("palace.xp", TotalXp + amount);
            gameXp += amount;
            int after = Level;
            for (int l = before + 1; l <= after; l++)
            {
                int coins = LevelUpCoins(l);
                Cosmetics.AddCoins(coins);
                string reward = Loc.F("+{0} coins", coins);
                // Profile pictures that unlock at this level (Customise > Picture).
                for (int i = 0; i < AvatarArt.Count; i++)
                    if (AvatarArt.Pictures[i].level == l)
                    {
                        reward += "  " + Loc.F("New picture: {0}!", Loc.T(AvatarArt.Pictures[i].name));
                        ItemReveal.NewPicture(i); // back on the menu: "Do you want to equip it?"
                    }
                Earned(Loc.F("Level {0}!", l), reward);
            }
            Set(Stat.Level, after);
        }

        // ------------------------------------------------------------------ one game

        private static bool inGame, pickedUp, bigPickUp;
        private static bool lastPlayHadTen, aceBurnPending; // what caused the next burn (a 10, an Ace, or four of a kind)
        private static int gameXp;
        private static readonly List<string> gameLines = new List<string>();

        /// <summary>Call when a game starts on this device with a seat for the local player.</summary>
        public static void StartGame()
        {
            inGame = true;
            pickedUp = bigPickUp = false;
            lastPlayHadTen = aceBurnPending = false;
            gameXp = 0;
            gameLines.Clear();
            RollDailiesIfNeeded();
        }

        /// <summary>Something the local player did. Called as each event is shown on the table.</summary>
        public static void OnLocalEvent(GameEvent e, int localPlayer)
        {
            if (!inGame) return;
            // Things done TO you count too.
            if (e.Type == GameEventType.PlayersSkipped && e.Player != localPlayer && e.Players.Contains(localPlayer))
            {
                Add(Stat.TimesSkipped);
                Save();
                return;
            }
            if (e.Player != localPlayer) return;
            switch (e.Type)
            {
                case GameEventType.CardsPlayed:
                {
                    int n = e.Cards.Count;
                    Add(Stat.CardsPlayed, n);
                    if (n >= 2) { Add(Stat.MultiPlays); Bump(Track.MultiPlays); }
                    if (n >= 4) Add(Stat.Quads);
                    Rank r = e.Cards[0].Rank;
                    if (r == Rank.Two || r == Rank.Seven || r == Rank.Eight || r == Rank.Ten || r == Rank.Queen || r == Rank.Ace)
                        Bump(Track.SpecialCards, n);
                    Bump(Track.CardsPlayed, n);
                    if (e.Source == PlaySource.FaceDown) Bump(Track.FaceDownPlays, n);
                    lastPlayHadTen = e.Cards.Exists(c => c.Rank == Rank.Ten);
                    if (e.Cards.Exists(c => c.Rank == Rank.Two)) Bump(Track.Twos);
                    if (e.Cards.Exists(c => c.Rank == Rank.Three)) { Bump(Track.Threes); Add(Stat.ThreesPlayed, e.Cards.FindAll(c => c.Rank == Rank.Three).Count); }
                    break;
                }
                case GameEventType.PileBurned:
                    Add(Stat.Burns);
                    Bump(Track.Burns);
                    Max(Stat.BiggestBurn, e.Cards.Count);
                    if (aceBurnPending) { }                                                 // an Ace burn (counted when the Ace was chosen)
                    else if (lastPlayHadTen) { Bump(Track.Tens); Add(Stat.TenBurns); }      // a 10 burned it
                    else { Bump(Track.FourOfAKind); Add(Stat.FourKindBurns); }              // otherwise it was four of a kind
                    aceBurnPending = lastPlayHadTen = false;
                    break;
                case GameEventType.Reset:
                    Add(Stat.TwoResets);
                    break;
                case GameEventType.FaceDownRevealed:
                    Add(Stat.FaceDownFlips);
                    break;
                case GameEventType.AceChosen:
                    if (e.Burn) { Add(Stat.AceBurns); Bump(Track.AceBurns); aceBurnPending = true; }
                    break;
                case GameEventType.PlayersSkipped:
                    Add(Stat.PlayersSkipped, e.Players.Count);
                    Max(Stat.BiggestSkip, e.Players.Count);
                    Bump(Track.Skips, e.Players.Count);
                    if (e.Players.Count >= 2) Bump(Track.DoubleSkip);
                    break;
                case GameEventType.DirectionReversed:
                    Add(Stat.Reverses);
                    Bump(Track.Reverses);
                    break;
                case GameEventType.SevenDeclared:
                    Add(Stat.SevensCalled);
                    Bump(Track.Sevens);
                    break;
                case GameEventType.PileCollected:
                    pickedUp = true;
                    if (e.Cards.Count >= 10) bigPickUp = true;
                    Add(Stat.PickUps);
                    Add(Stat.CardsPickedUp, e.Cards.Count);
                    if (e.Count == 1) Add(Stat.TacticalPickUps); // Pick up any time: they could have played
                    Max(Stat.BiggestPickUp, e.Cards.Count);
                    break;
                default:
                    return;
            }
            CheckAchievements();
            Save();
        }

        /// <summary>
        /// Escapes (games you weren't the Shedhead) were added later: older saves get theirs from games played minus
        /// times they were the Shedhead, once.
        /// </summary>
        public static void BackfillFunStats()
        {
            if (PlayerPrefs.GetInt("palace.stat.backfill1", 0) == 1) return;
            PlayerPrefs.SetInt("palace.stat.backfill1", 1);
            if (Get(Stat.Escapes) == 0) Set(Stat.Escapes, Mathf.Max(0, Get(Stat.GamesPlayed) - Get(Stat.Shedheads)));
            Save();
        }

        /// <summary>The local player sent a quick reaction (for the stats).</summary>
        public static void ReactionSent()
        {
            Add(Stat.ReactionsSent);
            Save();
        }

        /// <summary>What this game earned, for the results screen.</summary>
        public sealed class Report
        {
            public int Xp, LevelBefore, Level;
            public float FractionBefore, Fraction;
            public readonly List<string> Lines = new List<string>();
        }

        /// <summary>
        /// The local player finished in <paramref name="position"/> of <paramref name="players"/>.
        /// botLevel is -1 for multiplayer games.
        /// </summary>
        public static Report FinishGame(int position, int players, int botLevel, bool multiplayer, bool tutorial, int bonusPercent = 0)
        {
            var report = new Report();
            int xpBefore = TotalXp - gameXp; // XP already earned this game (mid-game level-ups) is shown as part of it
            report.LevelBefore = LevelFor(xpBefore, out int into0, out int need0);
            report.FractionBefore = into0 / (float)need0;
            if (!inGame) StartGame();
            inGame = false;

            bool won = position == 1;
            Add(Stat.GamesPlayed);
            if (PrizeWheel.GameFinished()) Earned(Loc.T("Bonus spin earned!"), Loc.T("Spin the prize wheel on the main menu"));
            Bump(Track.Games);
            if (multiplayer) Add(Stat.MultiplayerGames);
            if (position == players)
            {
                Add(Stat.Shedheads);
                Set(Stat.EscapeStreak, 0);
            }
            else
            {
                // Anything but last is an escape: in Shedhead, not losing is the main thing.
                Add(Stat.Escapes);
                Add(Stat.EscapeStreak);
                Max(Stat.BestEscapeStreak, Get(Stat.EscapeStreak));
            }
            if (players >= 5) Bump(Track.BigTableGame);
            if (position <= players / 2) { Bump(Track.TopHalf); Add(Stat.TopHalfFinishes); }
            if (!pickedUp) Bump(Track.NoPickUpGame);
            if (tutorial) Set(Stat.TutorialDone, 1);

            if (won)
            {
                Add(Stat.Wins);
                Bump(Track.Wins);
                Add(Stat.WinStreak);
                Max(Stat.BestWinStreak, Get(Stat.WinStreak));
                if (botLevel == (int)BotLevel.Hard && !multiplayer) { Add(Stat.HardWins); Bump(Track.HardWin); }
                if (multiplayer || botLevel >= (int)BotLevel.Normal) Bump(Track.NormalWin);
                if (!pickedUp) Add(Stat.CleanWins);
                if (bigPickUp) Add(Stat.ComebackWins);
                if (players >= 6) Add(Stat.BigTableWins);
                if (players >= 10) Add(Stat.TenPlayerWins);
            }
            else Set(Stat.WinStreak, 0);

            // XP: everyone gets some, more for finishing higher.
            int xp = tutorial ? TutorialXp : 20 + Mathf.RoundToInt(30f * (players - position) / Mathf.Max(1, players - 1));
            if (won && Get(Stat.WinStreak) >= 2) xp += 10; // streak bonus
            if (bonusPercent > 0) xp += Mathf.RoundToInt(xp * bonusPercent / 100f); // playing with your Crew
            AddXp(xp);

            CheckAchievements();
            Save();

            report.Xp = gameXp;
            report.Level = LevelFor(TotalXp, out int into1, out int need1);
            report.Fraction = into1 / (float)need1;
            report.Lines.AddRange(gameLines);
            return report;
        }

        // ------------------------------------------------------------------ achievements

        public static bool IsUnlocked(Goal a) => PlayerPrefs.GetInt("palace.ach." + a.Id, 0) == 1;

        public static int UnlockedCount
        {
            get
            {
                int n = 0;
                foreach (var a in Achievements) if (IsUnlocked(a)) n++;
                return n;
            }
        }

        private static void CheckAchievements()
        {
            foreach (var a in Achievements)
            {
                if (IsUnlocked(a) || Get(a.Stat) < a.Target) continue;
                PlayerPrefs.SetInt("palace.ach." + a.Id, 1);
                Cosmetics.AddCoins(a.Coins);
                Earned(Loc.T("Achievement unlocked!"), Loc.T(a.Title) + "  " + Loc.F("+{0} coins", a.Coins));
            }
        }

        // ------------------------------------------------------------------ daily challenges

        /// <summary>Days since 1 Jan 2024 in the player's own time zone (new challenges at local midnight).</summary>
        public static int Today => (int)(DateTime.Now.Date - new DateTime(2024, 1, 1)).TotalDays;

        public static TimeSpan UntilTomorrow => DateTime.Now.Date.AddDays(1) - DateTime.Now;

        /// <summary>Today's three challenges.</summary>
        public static Daily[] Dailies
        {
            get
            {
                RollDailiesIfNeeded();
                var ids = PlayerPrefs.GetString("palace.daily.ids", "").Split(',');
                var list = new List<Daily>();
                foreach (string id in ids)
                    foreach (var d in DailyPool)
                        if (d.Id == id) list.Add(d);
                return list.ToArray();
            }
        }

        public static int DailyProgress(int slot) => PlayerPrefs.GetInt("palace.daily.p" + slot, 0);
        public static bool DailyDone(int slot) => PlayerPrefs.GetInt("palace.daily.done" + slot, 0) == 1;
        public static bool DailyBonusClaimed => PlayerPrefs.GetInt("palace.daily.bonus", 0) == 1;

        /// <summary>
        /// The Progress button's red dot: things new since the player last opened Progress — today's fresh challenges
        /// (until they've been looked at) and achievements unlocked since. Opening Progress clears it (<see cref="MarkSeen"/>).
        /// </summary>
        public static int NewToSee
        {
            get
            {
                int n = PlayerPrefs.GetInt("palace.progress.seenDay", -1) != Today ? DailiesLeft : 0;
                int seenAch = PlayerPrefs.GetInt("palace.progress.seenAch", -1);
                if (seenAch >= 0) n += Mathf.Max(0, UnlockedCount - seenAch);
                return n;
            }
        }

        /// <summary>The Progress screen was opened: everything on it has been seen.</summary>
        public static void MarkSeen()
        {
            PlayerPrefs.SetInt("palace.progress.seenDay", Today);
            PlayerPrefs.SetInt("palace.progress.seenAch", UnlockedCount);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static int DailiesLeft
        {
            get
            {
                int n = 0;
                var d = Dailies;
                for (int i = 0; i < d.Length; i++) if (!DailyDone(i)) n++;
                return n;
            }
        }

        private static void RollDailiesIfNeeded()
        {
            int today = Today;
            if (PlayerPrefs.GetInt("palace.daily.day", -1) == today && PlayerPrefs.HasKey("palace.daily.ids")) return;

            // The same three for everyone on a given day, never three of the same kind.
            var rng = new System.Random(today * 7919 + 17);
            var picked = new List<Daily>();
            while (picked.Count < 3)
            {
                Daily d = DailyPool[rng.Next(DailyPool.Length)];
                if (picked.Exists(p => p.Track == d.Track)) continue;
                picked.Add(d);
            }
            PlayerPrefs.SetInt("palace.daily.day", today);
            PlayerPrefs.SetString("palace.daily.ids", string.Join(",", picked.ConvertAll(p => p.Id)));
            for (int i = 0; i < 3; i++)
            {
                PlayerPrefs.SetInt("palace.daily.p" + i, 0);
                PlayerPrefs.SetInt("palace.daily.done" + i, 0);
            }
            PlayerPrefs.SetInt("palace.daily.bonus", 0);
        }

        /// <summary>The prize wheel was spun (for the "Spin the prize wheel" daily).</summary>
        public static void WheelSpun()
        {
            RollDailiesIfNeeded();
            Bump(Track.WheelSpins);
            Save();
        }

        private static void Bump(Track track, int amount = 1)
        {
            var d = Dailies;
            bool completedOne = false;
            for (int i = 0; i < d.Length; i++)
            {
                if (d[i].Track != track || DailyDone(i)) continue;
                int p = Mathf.Min(d[i].Target, DailyProgress(i) + amount);
                PlayerPrefs.SetInt("palace.daily.p" + i, p);
                if (p < d[i].Target) continue;
                PlayerPrefs.SetInt("palace.daily.done" + i, 1);
                Add(Stat.DailiesDone);
                Cosmetics.AddCoins(d[i].Coins);
                Earned(Loc.T("Daily challenge complete!"), Loc.T(d[i].Text) + "  " + Loc.F("+{0} coins", d[i].Coins));
                completedOne = true;
            }

            if (completedOne && !DailyBonusClaimed && DailiesLeft == 0)
            {
                PlayerPrefs.SetInt("palace.daily.bonus", 1);
                Cosmetics.AddCoins(DailyBonusCoins);
                Earned(Loc.T("All 3 daily challenges done!"), Loc.F("+{0} coins", DailyBonusCoins) + "  " + Loc.F("+{0} XP", DailyBonusXp));
                AddXp(DailyBonusXp);
                if (PrizeWheel.AddBonusSpin()) Earned(Loc.T("Bonus spin earned!"), Loc.T("Spin the prize wheel on the main menu"));
                FreezeStep();
            }
        }

        // ------------------------------------------------------------------ daily streak

        public static int DayStreak => Get(Stat.DayStreak);

        /// <summary>
        /// Call when the menu opens. The first visit of each day moves the day streak on (or back to 1 after a
        /// missed day), and today's daily reward is then waiting to be claimed (DailyRewards). Returns true on
        /// the first visit of the day. A clock that's gone backwards counts as already checked in, so changing
        /// the date about never hands out extra rewards.
        /// </summary>
        public static bool CheckIn()
        {
            int today = Today;
            int last = PlayerPrefs.GetInt("palace.streak.last", -10);
            if (last >= today) return false;

            // Everyone starts with one streak freeze (players from before freezes existed get theirs here too).
            if (PlayerPrefs.GetInt("palace.freeze.init", 0) == 0)
            {
                PlayerPrefs.SetInt("palace.freeze.init", 1);
                if (StreakFreezes == 0) Set(Stat.StreakFreezes, 1);
            }

            bool known = last >= 0; // -10 = never played before
            int missed = known ? today - last - 1 : 0;
            int streak;
            if (known && missed == 0) streak = DayStreak + 1;
            else if (known && DayStreak >= 2 && missed <= StreakFreezes)
            {
                // Missed a day or two: freezes cover them (one each) and the streak carries on.
                Set(Stat.StreakFreezes, StreakFreezes - missed);
                streak = DayStreak + 1;
                PlayerPrefs.SetInt(FreezeUsedKey, missed);
                PlayerPrefs.SetInt(FreezeSavedKey, streak);
            }
            else streak = 1;
            WelcomeBack.Check(known ? last : -1, today);
            Set(Stat.DayStreak, streak);
            Max(Stat.BestDayStreak, streak);
            PlayerPrefs.SetInt("palace.streak.last", today);
            CheckAchievements();
            Save();
            return true;
        }

        // ------------------------------------------------------------------ streak freezes

        /// <summary>You can hold this many; earn one by finishing all 3 daily challenges on this many days.</summary>
        public const int MaxStreakFreezes = 2, FreezeDaysNeeded = 3;
        private const string FreezeUsedKey = "palace.freeze.used", FreezeSavedKey = "palace.freeze.saved";

        public static int StreakFreezes => Get(Stat.StreakFreezes);
        public static int FreezeProgress => Get(Stat.FreezeProgress);

        /// <summary>A freeze saved the streak at today's check-in and the player hasn't been told yet.</summary>
        public static bool FreezeNoticePending => PlayerPrefs.GetInt(FreezeUsedKey, 0) > 0;

        /// <summary>How many freezes were used today (0 = none) and the streak they kept; clears the notice.</summary>
        public static int TakeFreezeNotice(out int savedStreak)
        {
            int used = PlayerPrefs.GetInt(FreezeUsedKey, 0);
            savedStreak = PlayerPrefs.GetInt(FreezeSavedKey, 0);
            PlayerPrefs.SetInt(FreezeUsedKey, 0);
            PlayerPrefs.Save();
            return used;
        }

        /// <summary>All 3 dailies done today: a step towards the next streak freeze (while you have room for one).</summary>
        private static void FreezeStep()
        {
            if (StreakFreezes >= MaxStreakFreezes) return;
            Add(Stat.FreezeProgress);
            if (FreezeProgress < FreezeDaysNeeded) return;
            Set(Stat.FreezeProgress, 0);
            Add(Stat.StreakFreezes);
            Earned(Loc.T("Streak freeze earned!"), Loc.T("It keeps your day streak going if you miss a day."));
        }

        /// <summary>Testing only: pretend the last visit was this many days ago (to try freezes and the welcome-back gift).</summary>
        public static void TestDaysAway(int days, int streak, int freezes)
        {
            Set(Stat.DayStreak, streak);
            Set(Stat.StreakFreezes, freezes);
            PlayerPrefs.SetInt("palace.freeze.init", 1);
            PlayerPrefs.SetInt("palace.streak.last", Today - days);
            PlayerPrefs.SetInt("palace.comeback.last", -1000);
        }

        /// <summary>Today's visit has been counted (the daily reward can be claimed once).</summary>
        public static bool CheckedInToday => PlayerPrefs.GetInt("palace.streak.last", -10) == Today;

        // ------------------------------------------------------------------ saving and cloud

        private static void Earned(string headline, string detail)
        {
            gameLines.Add(headline + "  " + detail);
            Celebrate?.Invoke(headline, detail);
        }

        private static void Save()
        {
            PlayerPrefs.Save();
            CloudProgress.MarkLocalChange();
            Changed?.Invoke();
        }

        [Serializable]
        private class SaveData
        {
            public int xp, streakLast;
            public List<string> stats = new List<string>();        // "Name=value"
            public List<string> achievements = new List<string>(); // unlocked ids
        }

        public static string ExportJson()
        {
            var data = new SaveData { xp = TotalXp, streakLast = PlayerPrefs.GetInt("palace.streak.last", -10) };
            foreach (Stat s in Enum.GetValues(typeof(Stat))) data.stats.Add(s + "=" + Get(s));
            foreach (var a in Achievements) if (IsUnlocked(a)) data.achievements.Add(a.Id);
            return JsonUtility.ToJson(data);
        }

        /// <summary>Cloud restore: unlocked achievements are always kept; stats come from whichever copy has more XP.</summary>
        public static void ImportJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            SaveData data;
            try { data = JsonUtility.FromJson<SaveData>(json); }
            catch (ArgumentException) { return; }
            if (data == null) return;

            foreach (string id in data.achievements) PlayerPrefs.SetInt("palace.ach." + id, 1);
            if (data.xp > TotalXp)
            {
                PlayerPrefs.SetInt("palace.xp", data.xp);
                PlayerPrefs.SetInt("palace.streak.last", Mathf.Max(data.streakLast, PlayerPrefs.GetInt("palace.streak.last", -10)));
                foreach (string pair in data.stats)
                {
                    int eq = pair.IndexOf('=');
                    if (eq > 0 && Enum.TryParse(pair.Substring(0, eq), out Stat s) && int.TryParse(pair.Substring(eq + 1), out int v)) Set(s, v);
                }
            }
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
