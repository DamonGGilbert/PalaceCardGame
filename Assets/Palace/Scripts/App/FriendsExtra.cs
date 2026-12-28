using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Palace
{
    // Friend codes, who can see your rooms, and what playing together builds up: a daily streak and a friendship level with each friend.
    public static partial class Friends
    {
        private const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // no 0/O or 1/I to mix up
        private const string OpenKey = "palace.friends.open", SharedKey = "palace.friends.shared";

        // friend codes

        // Your friend code, e.g. K3M9Q-7TXWA-2BCD: your player id in letters, with one letter to catch typing mistakes.
        public static string MyCode => CodeOf(MyId);

        public static string CodeOf(string player)
        {
            ulong id = Convert.ToUInt64(player.Substring(0, 16), 16);
            var c = new char[14];
            for (int i = 0; i < 13; i++) { c[i] = Letters[(int)(id & 31)]; id >>= 5; }
            c[13] = Check(new string(c, 0, 13));
            string s = new string(c);
            return s.Substring(0, 5) + "-" + s.Substring(5, 5) + "-" + s.Substring(10);
        }

        // The code with your name in front (Mia#K3M9Q-7TXWA-2BCD), so you're not a stranger on their list.
        public static string MyNamedCode => GameSettings.PlayerName.Replace("#", "") + "#" + MyCode;

        private static char Check(string s)
        {
            int sum = 7;
            foreach (char ch in s) sum = sum * 31 + Letters.IndexOf(ch) & 0xFFFF;
            return Letters[sum % 32];
        }

        // Finds a friend code in some text (typed, or a whole pasted message). Null if there isn't a good one.
        public static (string id, string name)? ParseCode(string text)
        {
            foreach (Match m in Regex.Matches(text ?? "", @"(?:([^\n#:]{1,20})#)?\b([A-Z2-9]{5})[- ]?([A-Z2-9]{5})[- ]?([A-Z2-9]{4})\b", RegexOptions.IgnoreCase))
            {
                string code = (m.Groups[2].Value + m.Groups[3].Value + m.Groups[4].Value).ToUpperInvariant();
                if (code.Any(ch => Letters.IndexOf(ch) < 0) || Check(code.Substring(0, 13)) != code[13] || Letters.IndexOf(code[12]) > 15) continue;
                ulong id = 0;
                for (int i = 12; i >= 0; i--) id = id << 5 | (uint)Letters.IndexOf(code[i]);
                string name = PlayerNames.Clean(m.Groups[1].Value, "");
                return (id.ToString("x16"), NameFilter.IsBlocked(name) ? "" : name);
            }
            return null;
        }

        // Asks someone to be a friend, from their code. Returns what to tell the player, and whether it worked.
        public static (bool ok, string message) AddByCode(string text)
        {
            var found = ParseCode(text);
            if (found == null) return (false, Loc.T("That code doesn't look right. Copy it again from your friend's message."));
            var (id, name) = found.Value;
            if (id == MyId) return (false, Loc.T("That's your own code! Send it to a friend."));
            Friend f = Find(id);
            if (f != null) return (false, Loc.F("{0} is already your friend.", f.name));
            if (HasAsked(id))
            {
                f = FindAsking(id);
                Accept(id);
                return (true, Loc.F("You and {0} are now friends!", f.name));
            }
            if (HasSent(id)) return (false, Loc.F("You've already asked {0}. They haven't answered yet.", FindAsking(id).name));
            f = Data.recent.Find(x => x.id == id) ?? new Friend { id = id, name = name.Length > 0 ? name : Loc.T("New friend") };
            Data.recent.Remove(f);
            Data.blocked.Remove(KeyOf(id));
            f.lastSeenDay = Today;
            Ask(f);
            return (true, Loc.F(Net.NetSession.CloudWorks ? "Request sent to {0}! They can answer it when they next open Shedhead." : "Request sent to {0}! It arrives when you both have Shedhead open.", f.name));
        }

        // Your code has been sent to someone, so watch for them adding you.
        public static void CodeShared()
        {
            PlayerPrefs.SetInt(SharedKey, 1);
            PlayerPrefs.Save();
        }

        // Worth looking for friends' rooms?
        public static bool Social => Data.friends.Count + Data.recent.Count + Data.sent.Count + Data.asked.Count + Data.answers.Count > 0 || PlayerPrefs.GetInt(SharedKey, 0) == 1;

        // Your friends see the rooms you open and can join with no code.
        public static bool OpenToFriends
        {
            get => PlayerPrefs.GetInt(OpenKey, 1) == 1;
            set { PlayerPrefs.SetInt(OpenKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        // short keys: what an open room shows instead of anyone's player id

        public static string KeyOf(string id)
        {
            ulong h = 14695981039346656037UL;
            foreach (char ch in "shed" + id) { h ^= ch; h *= 1099511628211UL; }
            h ^= h >> 32;
            var c = new char[6];
            for (int i = 0; i < 6; i++) { c[i] = Letters[(int)(h & 31)]; h >>= 5; }
            return new string(c);
        }

        public static Friend FindByKey(string key) => Data.friends.Find(f => KeyOf(f.id) == key);

        // Someone who added you, and you said no: their rooms aren't shown again.
        public static bool IsBlocked(string key) => Data.blocked.Contains(key);

        public static IReadOnlyList<string> Blocked => Data.blocked;

        public static void Block(string key)
        {
            if (Data.blocked.Contains(key)) return;
            Data.blocked.Add(key);
            if (Data.blocked.Count > 100) Data.blocked.RemoveAt(0);
            Save();
        }

        // Someone you don't want to meet: off every list, no requests or invites from them, and never in the same random game.
        public static void BlockPerson(string id)
        {
            Block(KeyOf(id));
            Forget(id);
        }

        // An email to us about a player's name, ready to send.
        public static void ReportName(string id, string name)
        {
            string body = Loc.F("I'd like to report this player's name: {0}", name) + "\n\n" + Loc.T("What's wrong with it:") + "\n\n\n---\nPlayer " + KeyOf(id) + ", " + BuildInfo.Label;
            Application.OpenURL("mailto:" + RatePrompt.FeedbackEmail + "?subject=" + Uri.EscapeDataString("Shedhead: report a player") + "&body=" + Uri.EscapeDataString(body));
        }

        // playing together

        // Friendship levels: games together, the name, and the coins for reaching it.
        public static readonly (int games, string name, int coins)[] BondLevels =
        {
            (0, "New friends", 0), (3, "Table mates", 50), (10, "Card buddies", 100), (25, "Partners in crime", 250), (50, "Best of rivals", 500), (100, "Shedhead legends", 1000)
        };

        public static int BondLevel(int together)
        {
            int level = 0;
            while (level + 1 < BondLevels.Length && together >= BondLevels[level + 1].games) level++;
            return level;
        }

        // Days in a row you've played together (0 once a day is missed).
        public static int DayStreak(Friend f) => Today - f.streakDay <= 1 ? f.dayStreak : 0;

        // The longest streak that ends today unless you play that friend (for the menu and the reminder).
        public static Friend StreakAtRisk(long day) =>
            Data.friends.Where(f => f.dayStreak >= 2 && f.streakDay == day - 1).OrderByDescending(f => f.dayStreak).FirstOrDefault();

        // Another game with a friend (already counted in f.together).
        private static void Bond(Friend f, List<string> lines)
        {
            if (f.streakDay != Today)
            {
                f.dayStreak = Today - f.streakDay == 1 ? f.dayStreak + 1 : 1;
                f.streakDay = Today;
                if (f.dayStreak >= 2) lines.Add(Loc.F("{0} days in a row with {1}! Play again tomorrow to keep it going.", f.dayStreak, f.name));
            }
            int level = BondLevel(f.together);
            if (BondLevels[level].games != f.together) return;
            Cosmetics.AddCoins(BondLevels[level].coins);
            lines.Add(Loc.F("You and {0} are now {1}!  +{2} coins", f.name, Loc.T(BondLevels[level].name), BondLevels[level].coins));
        }

        // One line about a friendship, e.g. "Card buddies  ·  3 days in a row  ·  4 more games to Partners in crime".
        public static string BondLine(Friend f)
        {
            int level = BondLevel(f.together), streak = DayStreak(f);
            string line = Loc.T(BondLevels[level].name);
            if (streak >= 2) line += "  ·  " + Loc.F("{0} days in a row", streak);
            if (level + 1 < BondLevels.Length)
            {
                var next = BondLevels[level + 1];
                int left = next.games - f.together;
                line += "  ·  " + Loc.F(left == 1 ? "{0} more game to {1} (+{2} coins)" : "{0} more games to {1} (+{2} coins)", left, Loc.T(next.name), next.coins);
            }
            return line;
        }

        // Testing only: a friend with this id, for the rest of the run.
        // Testing only: the made-up players that test games leave behind.
        public static void ForgetTestPlayers()
        {
            bool Test(Friend f) => f.name == "Host" || f.name == "Guest" || f.id.StartsWith(MyId + "-");
            if (Data.friends.RemoveAll(Test) + Data.recent.RemoveAll(Test) + Data.sent.RemoveAll(Test) + Data.asked.RemoveAll(Test) > 0) Save();
        }

        public static void AddForTesting(string id, string name)
        {
            if (Find(id) == null) Data.friends.Add(new Friend { id = id, name = name, lastSeenDay = Today });
        }
    }
}
