using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Palace
{
    // Friend requests: you ask, they accept or decline (the Pending box on the Friends tab). NetSession.Requests carries them between phones.
    public static partial class Friends
    {
        private const int AskDays = 14, MaxAsks = 20;

        [Serializable]
        private sealed class Answer { public string id; public long day; public bool cloud; }

        // People asking to be your friend, and people you've asked, newest first.
        public static IReadOnlyList<Friend> Asked => Data.asked;
        public static IReadOnlyList<Friend> Sent => Data.sent;
        public static bool HasAsked(string id) => Data.asked.Any(f => f.id == id);
        public static bool HasSent(string id) => Data.sent.Any(f => f.id == id);

        // Someone said yes to you (FriendWatch tells you).
        public static event Action<Friend> Accepted;

        private static Friend FindAsking(string id) => Data.sent.Find(f => f.id == id) ?? Data.asked.Find(f => f.id == id);

        // Ask someone. If they've already asked you, you're friends straight away.
        private static void Ask(Friend f)
        {
            if (HasAsked(f.id)) { Accept(f.id); return; }
            f.askDay = Today;
            f.cloud = false;
            Data.sent.RemoveAll(x => x.id == f.id);
            Data.sent.Insert(0, f);
            if (Data.sent.Count > MaxAsks) Data.sent.RemoveAt(Data.sent.Count - 1);
            Save();
        }

        private static void Befriend(Friend f)
        {
            Data.sent.RemoveAll(x => x.id == f.id);
            Data.asked.RemoveAll(x => x.id == f.id);
            Data.recent.RemoveAll(x => x.id == f.id);
            Data.blocked.Remove(KeyOf(f.id));
            f.lastSeenDay = Today;
            if (Find(f.id) == null) Data.friends.Add(f);
        }

        // Remember to tell them yes. True if that's new.
        private static bool SayYes(string id)
        {
            if (Data.answers.Any(a => a.id == id && Today - a.day <= AskDays)) return false;
            Data.answers.RemoveAll(a => a.id == id);
            Data.answers.Insert(0, new Answer { id = id, day = Today });
            if (Data.answers.Count > MaxAsks) Data.answers.RemoveAt(Data.answers.Count - 1);
            return true;
        }

        public static void Accept(string id)
        {
            Friend f = Data.asked.Find(x => x.id == id);
            if (f == null) return;
            Befriend(f);
            SayYes(id);
            Save();
        }

        // No thanks: they aren't told, and can't ask again (unless you ask them).
        public static void Decline(string id)
        {
            if (Data.asked.RemoveAll(f => f.id == id) == 0) return;
            string key = KeyOf(id);
            if (IsBlocked(key)) Save(); else Block(key);
        }

        // Take back a request. Someone you've played goes back to Recently played.
        public static void CancelAsk(string id)
        {
            Friend f = Data.sent.Find(x => x.id == id);
            if (f == null) return;
            Data.sent.Remove(f);
            if (f.level > 0) Data.recent.Insert(0, f);
            Save();
        }

        // Don't show the banner for this request again (it stays in the Pending box).
        public static void MarkTold(string id)
        {
            Friend f = Data.asked.Find(x => x.id == id);
            if (f == null || f.told) return;
            f.told = true;
            Save();
        }

        // carrying them: each entry can only be read by the phone it's for

        // "their key, ? or y, your id scrambled with theirs", one for each request and answer still to deliver.
        public static string Outgoing
        {
            get
            {
                string Entry(string id, char kind) => KeyOf(id) + kind + Scramble(MyId, id);
                var list = Data.sent.Where(f => Today - f.askDay <= AskDays).Select(f => Entry(f.id, '?'))
                    .Concat(Data.answers.Where(a => Today - a.day <= AskDays).Select(a => Entry(a.id, 'y')));
                return string.Join(",", list);
            }
        }

        public static void TestForget(string id) { Data.blocked.Remove(KeyOf(id)); Forget(id); Save(); } // testing only
        public static string TestScramble(string from, string to) => Scramble(from, to); // testing only

        // The same requests and answers for our cloud program (NetSession.Cloud). Each is sent once, so nobody is asked twice.
        public static List<(string id, string kind)> CloudWaiting =>
            Data.sent.Where(f => !f.cloud).Select(f => (f.id, "ask")).Concat(Data.answers.Where(a => !a.cloud).Select(a => (a.id, "yes"))).ToList();

        public static void CloudSent(string id, string kind)
        {
            Friend f = kind == "ask" ? Data.sent.Find(x => x.id == id) : null;
            Answer a = kind == "yes" ? Data.answers.Find(x => x.id == id) : null;
            if (f != null) f.cloud = true;
            if (a != null) a.cloud = true;
            Save();
        }

        private static string Scramble(string from, string to)
        {
            if (!Regex.IsMatch(from.Length >= 16 ? from.Substring(0, 16) : "", "^[0-9a-f]{16}$")) return "";
            ulong h = 14695981039346656037UL;
            foreach (char ch in "ask" + to) { h ^= ch; h *= 1099511628211UL; }
            h ^= h >> 29; h *= 0xBF58476D1CE4E5B9UL; h ^= h >> 32;
            return (Convert.ToUInt64(from.Substring(0, 16), 16) ^ h).ToString("x16");
        }

        // Someone's open requests and answers (hostKey = their short key). Takes the ones for you.
        public static void Receive(string hostKey, string entries, string name, int avatar, int level, string frame)
        {
            string mine = KeyOf(MyId);
            foreach (string entry in (entries ?? "").Split(','))
            {
                if (entry.Length != 23 || !entry.StartsWith(mine, StringComparison.Ordinal)) continue;
                string id = Scramble(entry.Substring(7), MyId); // scrambling twice gives it back
                if (id.Length == 0 || KeyOf(id) != hostKey || id == MyId) continue;
                Take(entry[6] == 'y' ? "yes" : entry[6] == '?' ? "ask" : "", id, name, avatar, level, frame);
            }
        }

        // One request ("ask") or answer ("yes") from someone.
        public static void Take(string kind, string id, string name, int avatar, int level, string frame)
        {
            if (!Regex.IsMatch(id ?? "", "^[0-9a-f]{16}$") || id == MyId) return;
            string hostKey = KeyOf(id);
            void Look(Friend f) { f.name = name; f.avatar = avatar; f.level = level; f.frame = frame; }
            if (kind == "yes")
            {
                Friend yes = Data.sent.Find(f => f.id == id);
                if (yes == null) return; // only someone you asked can say yes
                Look(yes);
                Befriend(yes);
                Save();
                Accepted?.Invoke(yes);
                return;
            }
            if (kind != "ask" || IsBlocked(hostKey)) return;
            Friend sent = Data.sent.Find(f => f.id == id);
            if (Find(id) != null) { if (SayYes(id)) Save(); } // already your friend: let them know
            else if (sent != null) // you'd asked each other
            {
                Look(sent);
                Befriend(sent);
                SayYes(id);
                Save();
                Accepted?.Invoke(sent);
            }
            else if (!HasAsked(id) && Data.asked.Count < MaxAsks)
            {
                Friend f = Data.recent.Find(x => x.id == id) ?? new Friend { id = id };
                Data.recent.Remove(f);
                Look(f);
                f.askDay = f.lastSeenDay = Today;
                f.told = false;
                Data.asked.Insert(0, f);
                Save();
            }
        }
    }
}
