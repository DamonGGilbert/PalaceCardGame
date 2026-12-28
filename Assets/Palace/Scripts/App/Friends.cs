using System;
using System.Collections.Generic;
using System.Linq;
using Palace.Net;
using UnityEngine;

namespace Palace
{
    // Friends with no server: everyone you play an online game with is remembered on this phone.
    public static partial class Friends
    {
        public const int PointsFirst = 10, PointsEscape = 5, PointsPlayed = 1;
        private const int MaxFriends = 40;
        private const int ForgetAfterDays = 60;
        private const int MaxRecent = 12;
        private const string IdKey = "palace.player.id", WeekKey = "palace.week.id", PointsKey = "palace.week.points", ListKey = "palace.friends",
            WinsKey = "palace.week.wins", ShedheadsKey = "palace.week.shedheads", LeaderKey = "palace.week.leader", ChampionKey = "palace.week.champion";

        [Serializable]
        public sealed class Friend
        {
            public string id, name, frame;
            public int avatar = -1, level, points, week;
            public int wins, shedheads;            // this week (with points and week): games won, and times the Shedhead
            public int together, ahead, behind;     // all time, in games with you: games together, and who finished higher
            public int streak;                     // head-to-head run: +3 = you finished above them 3 games running, -2 = they did twice
            public long lastSeenDay;   // days since 1 Jan 2000 (local time)
            public int dayStreak;      // days in a row you've played together
            public long streakDay;     // the last of them
            public bool favourite;     // starred on the Friends tab: never forgotten, and can be shown on their own
            public string crewId = "", crewTag = "", crewName = ""; // their Crew the last time you played (empty = none)
            public int crewColour;
            // What they wore the last time you played, and what they show off (PlayerCard).
            public string banner, nameStyle, font, back, effect, celebration, showcase;
            public int collected;
            public long askDay; // friend requests (FriendRequests): the day it was sent or came
            public bool told;   // its banner has been shown
            public bool cloud;  // our cloud program has passed the request on
        }

        [Serializable]
        private sealed class Store
        {
            public List<Friend> friends = new List<Friend>(), recent = new List<Friend>(), sent = new List<Friend>(), asked = new List<Friend>();
            public List<Answer> answers = new List<Answer>();
            public List<string> blocked = new List<string>();
        }

        public static event Action Changed;

        private static Store store;

        // you

        // This phone's random player id (made once; not linked to any account).
        public static string MyId
        {
            get
            {
                string id = PlayerPrefs.GetString(IdKey, "");
                if (string.IsNullOrEmpty(id))
                {
                    id = Guid.NewGuid().ToString("N").Substring(0, 16);
                    PlayerPrefs.SetString(IdKey, id);
                    PlayerPrefs.Save();
                }
                // Testing only: two copies on one computer share their saved data, so give each test profile its own id.
                string[] args = Environment.GetCommandLineArgs();
                int at = Array.IndexOf(args, "-palace-profile");
                if (at >= 0 && at + 1 < args.Length) id = Array.IndexOf(args, "-palace-bycode") >= 0 ? id.Substring(0, 15) + args[at + 1].ToLowerInvariant() : id + "-" + args[at + 1]; // a friend code only holds a real-length id
                return id;
            }
        }

        // Which week it is (weeks start on Monday, local time). Changes at midnight on Sunday.
        public static int WeekId => WeekOf(DateTime.Now);

        public static int WeekOf(DateTime when)
        {
            DateTime day = when.Date;
            DateTime monday = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
            return (int)((monday - new DateTime(2024, 1, 1)).TotalDays / 7.0);
        }

        // Time until the weekly leaderboard starts again (next Monday, 00:00).
        public static TimeSpan UntilNewWeek
        {
            get
            {
                DateTime now = DateTime.Now, day = now.Date;
                DateTime nextMonday = day.AddDays(7 - (((int)day.DayOfWeek + 6) % 7));
                return nextMonday - now;
            }
        }

        // Your points this week.
        public static int MyWeekPoints
        {
            get
            {
                if (PlayerPrefs.GetInt(WeekKey, -1) != WeekId) return 0;
                return PlayerPrefs.GetInt(PointsKey, 0);
            }
        }

        // Points for finishing a game: 10 for 1st, 5 for escaping (not last), 1 for playing.
        public static int PointsFor(int position, int players)
        {
            if (position == 1) return PointsFirst;
            return position < players ? PointsEscape : PointsPlayed;
        }

        // Your wins this week (1st place, any mode except the guided game).
        public static int MyWeekWins => PlayerPrefs.GetInt(WeekKey, -1) == WeekId ? PlayerPrefs.GetInt(WinsKey, 0) : 0;

        // Times you were the Shedhead (last) this week.
        public static int MyWeekShedheads => PlayerPrefs.GetInt(WeekKey, -1) == WeekId ? PlayerPrefs.GetInt(ShedheadsKey, 0) : 0;

        // You finished a game (any mode except the guided game).
        public static void RecordMyGame(int position, int players)
        {
            int points = MyWeekPoints + PointsFor(position, players);
            int wins = MyWeekWins + (position == 1 ? 1 : 0);
            int shedheads = MyWeekShedheads + (players >= 2 && position == players ? 1 : 0);
            PlayerPrefs.SetInt(WeekKey, WeekId);
            PlayerPrefs.SetInt(PointsKey, points);
            PlayerPrefs.SetInt(WinsKey, wins);
            PlayerPrefs.SetInt(ShedheadsKey, shedheads);
            TrackLeader();
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        // this week's leader, last week's champion

        // Whoever tops this week's table (you included), remembered so it can be shown as the champion next week.
        private static void TrackLeader()
        {
            RollOverLeader();
            string bestName = GameSettings.PlayerName;
            int best = MyWeekPoints;
            bool mine = true;
            foreach (var f in Data.friends)
            {
                int pts = PointsThisWeek(f);
                if (pts > best) { best = pts; bestName = f.name; mine = false; }
            }
            if (best <= 0) return;
            PlayerPrefs.SetString(LeaderKey, WeekId + "|" + best + "|" + (mine ? "1" : "0") + "|" + (bestName ?? "?"));
        }

        // A new week: last week's leader becomes the champion.
        private static void RollOverLeader()
        {
            string leader = PlayerPrefs.GetString(LeaderKey, "");
            if (leader.Length == 0 || ParseLeader(leader).week == WeekId) return;
            PlayerPrefs.SetString(ChampionKey, leader);
            PlayerPrefs.DeleteKey(LeaderKey);
        }

        private static (int week, int points, bool you, string name) ParseLeader(string s)
        {
            string[] parts = (s ?? "").Split(new[] { '|' }, 4);
            if (parts.Length < 4 || !int.TryParse(parts[0], out int week) || !int.TryParse(parts[1], out int pts)) return (-1, 0, false, "");
            return (week, pts, parts[2] == "1", parts[3]);
        }

        // The top of the table in an earlier week (lastWeek = it was the week just gone), or null if none yet.
        public static (string name, int points, bool you, bool lastWeek)? Champion
        {
            get
            {
                RollOverLeader();
                var c = ParseLeader(PlayerPrefs.GetString(ChampionKey, ""));
                if (c.week < 0 || c.week >= WeekId) return null;
                return (c.name, c.points, c.you, c.week == WeekId - 1);
            }
        }

        // the people you meet

        private static Store Data
        {
            get
            {
                if (store != null) return store;
                try { store = JsonUtility.FromJson<Store>(PlayerPrefs.GetString(ListKey, "")); }
                catch (Exception) { store = null; }
                store ??= new Store();
                store.friends ??= new List<Friend>();
                store.recent ??= new List<Friend>();
                store.blocked ??= new List<string>();
                store.sent ??= new List<Friend>();
                store.asked ??= new List<Friend>();
                store.answers ??= new List<Answer>();
                return store;
            }
        }

        private static void Save()
        {
            long today = Today;
            // Favourites stay however long it's been; others are forgotten after a while.
            Data.friends.RemoveAll(f => !f.favourite && today - f.lastSeenDay > ForgetAfterDays);
            if (Data.friends.Count > MaxFriends)
                Data.friends = Data.friends.OrderByDescending(f => f.favourite).ThenByDescending(f => f.lastSeenDay).Take(MaxFriends).ToList();
            Data.sent.RemoveAll(f => today - f.askDay > AskDays);
            Data.answers.RemoveAll(a => today - a.day > AskDays);
            if (Data.recent.Count > MaxRecent) Data.recent = Data.recent.OrderByDescending(f => f.lastSeenDay).Take(MaxRecent).ToList();
            PlayerPrefs.SetString(ListKey, JsonUtility.ToJson(Data));
            TrackLeader();
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static long Today => (long)(DateTime.Now.Date - new DateTime(2000, 1, 1)).TotalDays;

        // Everyone remembered, most recently played first.
        public static IReadOnlyList<Friend> All => Data.friends.OrderByDescending(f => f.lastSeenDay).ToList();

        // A friend's points this week (0 if what we know is from an earlier week).
        public static int PointsThisWeek(Friend f) => f.week == WeekId ? f.points : 0;

        // A friend's wins this week.
        public static int WinsThisWeek(Friend f) => f.week == WeekId ? f.wins : 0;

        // Times a friend was the Shedhead this week.
        public static int ShedheadsThisWeek(Friend f) => f.week == WeekId ? f.shedheads : 0;

        // Everyone remembered, by id (null if not known).
        public static Friend Find(string id) => Data.friends.Find(f => f.id == id);

        // A friend, or someone you recently played.
        public static Friend FindAnyone(string id) => Find(id) ?? Data.recent.Find(f => f.id == id) ?? FindAsking(id);

        private static void NewWeek(Friend f)
        {
            if (f.week == WeekId) return;
            f.points = f.wins = f.shedheads = 0;
            f.week = WeekId;
        }

        // The players in a game room: update everyone you know and remember the rest (as friends, or in random games just as recently played).
        public static void MeetAll(IReadOnlyList<LobbySeat> seats, bool addNew = true)
        {
            if (seats == null) return;
            bool changed = false;
            string me = MyId;
            foreach (var s in seats)
            {
                if (s == null || s.IsBot || string.IsNullOrEmpty(s.PlayerId) || s.PlayerId == me || IsBlocked(KeyOf(s.PlayerId))) continue;
                Friend f = Data.friends.Find(x => x.id == s.PlayerId);
                Friend asking = f == null ? FindAsking(s.PlayerId) : null;
                if (asking != null) // a request was waiting: playing with a code settles it, and a random game leaves it waiting
                {
                    f = asking;
                    if (addNew) Befriend(f);
                }
                else if (f == null)
                {
                    f = Data.recent.Find(x => x.id == s.PlayerId);
                    if (f != null) Data.recent.Remove(f); else f = new Friend { id = s.PlayerId };
                    if (addNew) Data.friends.Add(f); else Data.recent.Insert(0, f); // newest first
                }
                f.name = string.IsNullOrEmpty(s.Name) ? f.name : s.Name;
                f.avatar = s.Avatar;
                f.frame = s.Frame;
                if (s.Level > 0) f.level = s.Level;
                f.crewId = s.CrewId ?? ""; f.crewTag = s.CrewTag ?? ""; f.crewName = s.CrewName ?? ""; f.crewColour = s.CrewColour;
                f.banner = s.Banner; f.nameStyle = s.NameStyle; f.font = s.Font; f.back = s.Back; f.effect = s.Effect; f.celebration = s.Celebration;
                if (s.Showcase != null) { f.showcase = s.Showcase; f.collected = s.Collected; } // an older version doesn't send these: keep what we knew
                // Their own phone's count is the truth: take it (it's this week's, or they have none yet this week).
                if (s.WeekId == WeekId) { f.points = s.WeekPoints; f.wins = s.WeekWins; f.shedheads = s.WeekShedheads; f.week = WeekId; }
                else NewWeek(f);
                f.lastSeenDay = Today;
                changed = true;
                Debug.Log("[Friends] met " + f.name + " (lv " + f.level + ", " + f.points + " pts this week, showing " + (s.Showcase ?? "(not sent)") + ", " + f.collected + " items)");
            }
            Crew.Met(seats); // joined a Crew by code? Its name and colour come from the first Crewmate you play
            if (changed) Save();
        }

        // A game with friends ended: add what each of them just earned (we all saw the finishing order), and the head-to-head result against you.
        // Returns lines for the results screen: streaks with friends, and friendship levels reached (with their coins).
        public static List<string> GameFinished(IEnumerable<(string playerId, int position)> results, int players, int myPosition)
        {
            var lines = new List<string>();
            bool changed = false;
            string me = MyId;
            foreach (var (playerId, position) in results)
            {
                if (string.IsNullOrEmpty(playerId) || playerId == me || position <= 0) continue;
                Friend f = FindAnyone(playerId);
                if (f == null) continue;
                NewWeek(f);
                f.points += PointsFor(position, players);
                if (position == 1) f.wins++;
                if (players >= 2 && position == players) f.shedheads++;
                if (myPosition > 0)
                {
                    f.together++;
                    if (myPosition < position) { f.ahead++; f.streak = f.streak > 0 ? f.streak + 1 : 1; }
                    else { f.behind++; f.streak = f.streak < 0 ? f.streak - 1 : -1; }
                }
                if (myPosition > 0 && Find(playerId) != null) Bond(f, lines);
                f.lastSeenDay = Today;
                changed = true;
                Debug.Log("[Friends] " + f.name + " finished #" + position + " of " + players + ": now " + f.points + " pts this week");
            }
            if (changed) Save();
            return lines;
        }

        // People from random games who aren't friends yet, newest first.
        public static IReadOnlyList<Friend> Recent => Data.recent;

        // Ask someone you just played to be a friend, or say yes if they've asked you (the + Friend buttons). Keeps the result of the games you've had.
        public static void Add(string id)
        {
            if (HasAsked(id)) { Accept(id); return; }
            Friend f = Data.recent.Find(x => x.id == id);
            if (f == null || Find(id) != null) return;
            Data.recent.Remove(f);
            Data.blocked.Remove(KeyOf(id));
            Ask(f);
        }

        // How many friends are starred.
        public static int FavouriteCount => Data.friends.Count(f => f.favourite);

        // Star or unstar someone (the Friends tab's star button).
        public static void SetFavourite(string id, bool on)
        {
            Friend f = Data.friends.Find(x => x.id == id);
            if (f == null || f.favourite == on) return;
            f.favourite = on;
            Save();
        }

        // Forget someone (the Friends tab's remove button).
        public static void Forget(string id)
        {
            Data.answers.RemoveAll(a => a.id == id);
            if (Data.friends.RemoveAll(f => f.id == id) + Data.recent.RemoveAll(f => f.id == id) + Data.sent.RemoveAll(f => f.id == id) + Data.asked.RemoveAll(f => f.id == id) > 0) Save();
        }

        // Testing only: put the first two sample friends in your Crew and the next two in another.
        public static void SetCrewForTesting(string id, string tag, string name, int colour, string otherId, string otherTag, string otherName, int otherColour)
        {
            for (int i = 0; i < Data.friends.Count && i < 4; i++)
            {
                var f = Data.friends[i];
                bool mine = i < 2;
                f.crewId = mine ? id : otherId; f.crewTag = mine ? tag : otherTag; f.crewName = mine ? name : otherName; f.crewColour = mine ? colour : otherColour;
            }
            Save();
        }

        public static void AddSampleFriendsForTesting()
        {
            var names = new[] { "Mia", "Alfie", "Priya", "Oscar", "Zara" };
            var frames = new[] { "frame_violet_rift", "frame_fire_ring", "", "frame_thousand_eyes", "frame_golden_sparkle" };
            Data.recent.Add(new Friend { id = "recent0", name = "Tom", avatar = 46, level = 9, lastSeenDay = Today });
            Data.recent.Add(new Friend { id = "recent1", name = "Freya", avatar = 45, level = 14, lastSeenDay = Today });
            for (int i = 0; i < names.Length; i++)
                Data.friends.Add(new Friend
                {
                    id = "sample" + i, name = names[i], avatar = i * 3, frame = frames[i], level = 4 + i * 5,
                    points = 60 - i * 13, week = WeekId, lastSeenDay = Today - i, favourite = i == 1 || i == 3,
                    wins = 4 - i, shedheads = i % 3, together = 6 + i * 2, ahead = 3 + i, behind = 3 + i - (i % 2) * 2, streak = i % 2 == 0 ? 2 : -1,
                    banner = i == 0 ? "cbn_anim_galaxy" : "cbn_tartan", nameStyle = i == 0 ? "name_gold" : "", back = "cb_anim_flames", effect = "fx_neon", celebration = "win_fireworks",
                    showcase = i == 0 ? "table_live_reef,cb_strike_matchblue,fx_strike_matchred,deck_premium_neon" : i == 1 ? "" : null, collected = i == 0 ? 87 : 0
                });
            Save();
        }
    }
}
