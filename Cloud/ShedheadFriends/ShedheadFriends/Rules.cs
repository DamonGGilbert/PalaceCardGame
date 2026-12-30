using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Palace;

namespace ShedheadFriends;

// One player's private record. Only this program can read it, never another player.
public class Box
{
    public string Player { get; set; }                  // Unity's id for them: where their notifications go
    public string Secret { get; set; }                  // scrambled: proves the record is theirs
    public bool Push { get; set; }                      // they've said yes to notifications
    public List<string> Friends { get; set; } = new();  // short keys: people who may invite them
    public List<string> Sent { get; set; } = new();     // people they've asked: only these can answer yes
    public List<string> Blocked { get; set; } = new();
    public List<Entry> Inbox { get; set; } = new();     // requests and answers they haven't collected yet
    public Dictionary<string, long> Last { get; set; } = new(); // when they last sent what to whom
    public long Day { get; set; }
    public int Count { get; set; }
    public long AskDay { get; set; }                    // friend requests that have buzzed their phone today
    public int AskCount { get; set; }
}

public class Entry
{
    public string Kind { get; set; } // "ask" or "yes"
    public string From { get; set; }
    public string Name { get; set; }
    public string Look { get; set; }
    public long At { get; set; }
}

// The small note a Unity trigger turns into a phone notification.
public class Note
{
    public string m { get; set; } // the words
    public string l { get; set; } // where tapping it goes: shedhead://<l>
    public long t { get; set; }
}

public interface IStore
{
    Task<(Box box, string stamp)> Load(string id);
    // False if someone else changed it since it was loaded.
    Task<bool> Save(string id, Box box, string stamp);
    Task Notify(string player, Note note);
    Task Delete(string id, string player);
}

// Who may send what to whom. No Unity services in here, so it can be tested on its own (Cloud/Tests).
public class Rules
{
    public const int PerDay = 60, MaxInbox = 40, MaxList = 300, KeepDays = 14, NoteBytes = 120, AsksADay = 5;
    public const long InviteGap = 5 * 60, AskGap = 20 * 3600;

    private readonly IStore store;
    private readonly Func<long> now; // seconds

    public Rules(IStore store, Func<long> now) { this.store = store; this.now = now; }

    // The phone tells us who its friends are and collects what's waiting. "got" = what it already has ("ask:id"), so it isn't sent again.
    public async Task<List<Entry>> Sync(string player, string id, string secret, List<string> friends, List<string> sent, List<string> blocked, bool push, List<string> got)
    {
        CheckId(id);
        for (int attempt = 0; attempt < 4; attempt++)
        {
            var (box, stamp) = await store.Load(id);
            string before = box == null ? null : JsonSerializer.Serialize(box);
            box = Mine(box, player, secret);
            box.Player = player;
            box.Push = push;
            box.Friends = Keys(friends);
            box.Sent = Keys(sent);
            box.Blocked = Keys(blocked);
            box.Inbox.RemoveAll(e => (got ?? new List<string>()).Contains(e.Kind + ":" + e.From) || now() - e.At > KeepDays * 86400L || box.Blocked.Contains(KeyOf(e.From)));
            foreach (string old in box.Last.Where(l => now() - l.Value > AskGap).Select(l => l.Key).ToList()) box.Last.Remove(old);
            if (JsonSerializer.Serialize(box) == before || await store.Save(id, box, stamp)) return box.Inbox;
        }
        throw new InvalidOperationException("busy");
    }

    // "Delete my data": the record and the last note go.
    public async Task Forget(string player, string id, string secret)
    {
        CheckId(id);
        var (box, _) = await store.Load(id);
        if (box != null) Mine(box, player, secret); // stops anyone deleting someone else's
        await store.Delete(box != null ? id : null, player);
    }

    // An invite, a friend request or a yes. The answer says whether it got there; someone who's been declined isn't told.
    public async Task<string> Send(string player, string id, string secret, string to, string kind, string name, string look, string code)
    {
        CheckId(id);
        CheckId(to);
        if (id == to || kind != "invite" && kind != "ask" && kind != "yes") return "no";
        if (kind == "invite" && !Regex.IsMatch(code ?? "", "^[A-Za-z0-9]{4,8}$")) return "no";
        name = Clean(name);
        if (look == null || look.Length > 90) look = "";

        if ((await store.Load(to)).box == null) return "unknown"; // they haven't opened a version with this in yet

        // The limits.
        bool allowed = false;
        for (int attempt = 0; attempt < 4 && !allowed; attempt++)
        {
            var (mine, stamp) = await store.Load(id);
            if (mine == null) return "sync first";
            Mine(mine, player, secret);
            if (mine.Player != player) return "sync first";
            string what = kind + ":" + KeyOf(to);
            if (mine.Last.TryGetValue(what, out long last) && now() - last < (kind == "invite" ? InviteGap : AskGap)) return "wait";
            long today = now() / 86400;
            if (mine.Day != today) { mine.Day = today; mine.Count = 0; }
            if (mine.Count >= PerDay) return "wait";
            mine.Count++;
            mine.Last[what] = now();
            allowed = await store.Save(id, mine, stamp);
        }
        if (!allowed) return "busy";

        string from = KeyOf(id);
        for (int attempt = 0; attempt < 4; attempt++)
        {
            var (theirs, stamp) = await store.Load(to);
            if (theirs == null) return "unknown";
            if (theirs.Blocked.Contains(from)) return "sent";
            if (kind == "invite" && !theirs.Friends.Contains(from)) return "sent";
            if (kind == "yes" && !theirs.Sent.Contains(from) && !theirs.Friends.Contains(from)) return "sent";
            bool buzz = theirs.Push;
            if (kind != "invite")
            {
                theirs.Inbox.RemoveAll(e => e.From == id && e.Kind == kind);
                if (theirs.Inbox.Count >= MaxInbox) return "sent";
                theirs.Inbox.Add(new Entry { Kind = kind, From = id, Name = name, Look = look, At = now() });
                if (kind == "ask") // strangers can ask, so only the first few a day make the phone buzz; the rest wait quietly
                {
                    long today = now() / 86400;
                    if (theirs.AskDay != today) { theirs.AskDay = today; theirs.AskCount = 0; }
                    buzz &= ++theirs.AskCount <= AsksADay;
                }
                if (!await store.Save(to, theirs, stamp)) continue;
            }
            if (buzz) await store.Notify(theirs.Player, NoteFor(kind, name, code, now()));
            return "sent";
        }
        return "busy";
    }

    // Unity only passes on notes under 128 bytes, so a long name in a long alphabet is left out.
    public static Note NoteFor(string kind, string name, string code, long time)
    {
        Note Make(string who) => new()
        {
            m = who + (kind == "invite" ? " has invited you to their lobby! Tap to join." : kind == "ask" ? " wants to be friends." : " is now your friend!"),
            l = kind == "invite" ? "join/" + code.ToUpperInvariant() : "friends",
            t = time % 100000
        };
        var note = Make(name);
        return Size(note) <= NoteBytes ? note : Make("A friend");
    }

    private static readonly JsonSerializerOptions Plain = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    public static int Size(Note note) => Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(note, Plain));

    // A new record, or theirs if they know its secret.
    private static Box Mine(Box box, string player, string secret)
    {
        if (!Regex.IsMatch(secret ?? "", "^[0-9a-f]{32}$")) throw new ArgumentException("secret");
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
        if (box == null) return new Box { Player = player, Secret = hash };
        if (box.Secret != hash) throw new UnauthorizedAccessException("not yours");
        return box;
    }

    private static void CheckId(string id)
    {
        if (!Regex.IsMatch(id ?? "", "^[0-9a-f]{16}$")) throw new ArgumentException("id");
    }

    private static List<string> Keys(List<string> keys) => (keys ?? new List<string>()).Where(k => Regex.IsMatch(k ?? "", "^[0-9A-Z]{6}$")).Distinct().Take(MaxList).ToList();

    private static string Clean(string name)
    {
        var sb = new StringBuilder();
        foreach (char c in name ?? "") if (c != '<' && c != '>' && c != '{' && c != '}' && !char.IsControl(c)) sb.Append(c);
        string s = sb.ToString().Trim();
        if (s.Length > 16) s = s.Substring(0, char.IsHighSurrogate(s[15]) ? 15 : 16).Trim();
        return s.Length == 0 || s == "You" || s == "Player" || NameFilter.IsBlocked(s) ? "A friend" : s;
    }

    // The same short key as the game's Friends.KeyOf.
    private const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public static string KeyOf(string id)
    {
        ulong h = 14695981039346656037UL;
        foreach (char ch in "shed" + id) { h ^= ch; h *= 1099511628211UL; }
        h ^= h >> 32;
        var c = new char[6];
        for (int i = 0; i < 6; i++) { c[i] = Letters[(int)(h & 31)]; h >>= 5; }
        return new string(c);
    }
}
