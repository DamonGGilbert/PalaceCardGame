using System;
using System.Collections.Generic;
using System.Linq;
using Palace.Net;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Friends with no server: everyone you play an online game with is remembered on this phone
    /// (their chosen name, picture, frame, level and points this week), and a weekly leaderboard ranks you
    /// against them.
    ///
    /// How scores stay up to date without a server: in the game room each phone shares its own weekly points
    /// (in the seat "look"), which replaces what we had for that person. At the end of a game together every
    /// phone also adds the points each person just earned, since everyone sees the finishing order. So a
    /// friend's score is exact after you play together, and may be a few days behind if you haven't.
    ///
    /// Nothing leaves the phone except what's already shared in the game room. Each phone has a random player
    /// id (not tied to any account) so the same person is recognised even if they change their name.
    /// </summary>
    public static class Friends
    {
        public const int PointsFirst = 10, PointsEscape = 5, PointsPlayed = 1;
        private const int MaxFriends = 40;
        private const int ForgetAfterDays = 60;
        private const string IdKey = "palace.player.id", WeekKey = "palace.week.id", PointsKey = "palace.week.points", ListKey = "palace.friends";

        [Serializable]
        public sealed class Friend
        {
            public string id, name, frame;
            public int avatar = -1, level, points, week;
            public long lastSeenDay;   // days since 1 Jan 2000 (local time)
            public bool favourite;     // starred on the Friends tab: never forgotten, and can be shown on their own
        }

        [Serializable]
        private sealed class Store { public List<Friend> friends = new List<Friend>(); }

        public static event Action Changed;

        private static Store store;

        // ------------------------------------------------------------------ you

        /// <summary>This phone's random player id (made once; not linked to any account).</summary>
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
                if (at >= 0 && at + 1 < args.Length) id += "-" + args[at + 1];
                return id;
            }
        }

        /// <summary>Which week it is (weeks start on Monday, local time). Changes at midnight on Sunday.</summary>
        public static int WeekId => WeekOf(DateTime.Now);

        public static int WeekOf(DateTime when)
        {
            DateTime day = when.Date;
            DateTime monday = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
            return (int)((monday - new DateTime(2024, 1, 1)).TotalDays / 7.0);
        }

        /// <summary>Time until the weekly leaderboard starts again (next Monday, 00:00).</summary>
        public static TimeSpan UntilNewWeek
        {
            get
            {
                DateTime now = DateTime.Now, day = now.Date;
                DateTime nextMonday = day.AddDays(7 - (((int)day.DayOfWeek + 6) % 7));
                return nextMonday - now;
            }
        }

        /// <summary>Your points this week.</summary>
        public static int MyWeekPoints
        {
            get
            {
                if (PlayerPrefs.GetInt(WeekKey, -1) != WeekId) return 0;
                return PlayerPrefs.GetInt(PointsKey, 0);
            }
        }

        /// <summary>Points for finishing a game: 10 for 1st, 5 for escaping (not last), 1 for playing.</summary>
        public static int PointsFor(int position, int players)
        {
            if (position == 1) return PointsFirst;
            return position < players ? PointsEscape : PointsPlayed;
        }

        /// <summary>You finished a game (any mode except the guided game).</summary>
        public static void RecordMyGame(int position, int players)
        {
            int points = MyWeekPoints + PointsFor(position, players);
            PlayerPrefs.SetInt(WeekKey, WeekId);
            PlayerPrefs.SetInt(PointsKey, points);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------ the people you meet

        private static Store Data
        {
            get
            {
                if (store != null) return store;
                try { store = JsonUtility.FromJson<Store>(PlayerPrefs.GetString(ListKey, "")); }
                catch (Exception) { store = null; }
                store ??= new Store();
                store.friends ??= new List<Friend>();
                return store;
            }
        }

        private static void Save()
        {
            long today = Today;
            // Favourites stay however long it's been; others are forgotten after a while, and when the list is full
            // the people you played longest ago make room (favourites last).
            Data.friends.RemoveAll(f => !f.favourite && today - f.lastSeenDay > ForgetAfterDays);
            if (Data.friends.Count > MaxFriends)
                Data.friends = Data.friends.OrderByDescending(f => f.favourite).ThenByDescending(f => f.lastSeenDay).Take(MaxFriends).ToList();
            PlayerPrefs.SetString(ListKey, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        private static long Today => (long)(DateTime.Now.Date - new DateTime(2000, 1, 1)).TotalDays;

        /// <summary>Everyone remembered, most recently played first.</summary>
        public static IReadOnlyList<Friend> All => Data.friends.OrderByDescending(f => f.lastSeenDay).ToList();

        /// <summary>A friend's points this week (0 if what we know is from an earlier week).</summary>
        public static int PointsThisWeek(Friend f) => f.week == WeekId ? f.points : 0;

        /// <summary>The players in a game room: remember (or update) everyone who isn't a computer player or you.</summary>
        public static void MeetAll(IReadOnlyList<LobbySeat> seats)
        {
            if (seats == null) return;
            bool changed = false;
            string me = MyId;
            foreach (var s in seats)
            {
                if (s == null || s.IsBot || string.IsNullOrEmpty(s.PlayerId) || s.PlayerId == me) continue;
                Friend f = Data.friends.Find(x => x.id == s.PlayerId);
                if (f == null) { f = new Friend { id = s.PlayerId }; Data.friends.Add(f); }
                f.name = string.IsNullOrEmpty(s.Name) ? f.name : s.Name;
                f.avatar = s.Avatar;
                f.frame = s.Frame;
                if (s.Level > 0) f.level = s.Level;
                // Their own phone's count is the truth: take it (it's this week's, or they have none yet this week).
                if (s.WeekId == WeekId) { f.points = s.WeekPoints; f.week = WeekId; }
                else if (f.week != WeekId) { f.points = 0; f.week = WeekId; }
                f.lastSeenDay = Today;
                changed = true;
                Debug.Log("[Friends] met " + f.name + " (lv " + f.level + ", " + f.points + " pts this week)");
            }
            if (changed) Save();
        }

        /// <summary>A game with friends ended: add what each of them just earned (we all saw the finishing order).</summary>
        public static void GameFinished(IEnumerable<(string playerId, int position)> results, int players)
        {
            bool changed = false;
            string me = MyId;
            foreach (var (playerId, position) in results)
            {
                if (string.IsNullOrEmpty(playerId) || playerId == me || position <= 0) continue;
                Friend f = Data.friends.Find(x => x.id == playerId);
                if (f == null) continue;
                if (f.week != WeekId) { f.points = 0; f.week = WeekId; }
                f.points += PointsFor(position, players);
                f.lastSeenDay = Today;
                changed = true;
                Debug.Log("[Friends] " + f.name + " finished #" + position + " of " + players + ": now " + f.points + " pts this week");
            }
            if (changed) Save();
        }

        /// <summary>How many friends are starred.</summary>
        public static int FavouriteCount => Data.friends.Count(f => f.favourite);

        /// <summary>Star or unstar someone (the Friends tab's star button).</summary>
        public static void SetFavourite(string id, bool on)
        {
            Friend f = Data.friends.Find(x => x.id == id);
            if (f == null || f.favourite == on) return;
            f.favourite = on;
            Save();
        }

        /// <summary>Forget someone (the Friends tab's remove button).</summary>
        public static void Forget(string id)
        {
            if (Data.friends.RemoveAll(f => f.id == id) > 0) Save();
        }

        /// <summary>Testing only: put some friends in the list for screenshots.</summary>
        public static void AddSampleFriendsForTesting()
        {
            var names = new[] { "Mia", "Alfie", "Priya", "Oscar", "Zara" };
            var frames = new[] { "frame_violet_rift", "frame_fire_ring", "", "frame_thousand_eyes", "frame_golden_sparkle" };
            for (int i = 0; i < names.Length; i++)
                Data.friends.Add(new Friend
                {
                    id = "sample" + i, name = names[i], avatar = i * 3, frame = frames[i], level = 4 + i * 5,
                    points = 60 - i * 13, week = WeekId, lastSeenDay = Today - i, favourite = i == 1 || i == 3
                });
            Save();
        }
    }
}
