// Checks the rules in Cloud/ShedheadFriends with a pretend store: dotnet run
// dotnet run serve = a pretend cloud for the game's own test (-palace-cloud http://localhost:5005/)
using System.Text.Json;
using ShedheadFriends;

long clock = 1_800_000_000;
var store = new Pretend();
if (args.Length > 0 && args[0] == "serve") { await Serve(new Rules(store, () => DateTimeOffset.UtcNow.ToUnixTimeSeconds())); return 0; }
var rules = new Rules(store, () => clock);
int passed = 0, failed = 0;
void Check(bool ok, string what) { if (ok) passed++; else failed++; Console.WriteLine((ok ? "ok      " : "FAILED  ") + what); }
async Task<bool> Throws(Func<Task> f) { try { await f(); return false; } catch (Exception) { return true; } }

string mia = "00000000000000a1", tom = "00000000000000b2", eve = "00000000000000c3";
string Secret(string id) => id + id;
var none = new List<string>();
Task<List<Entry>> Sync(string id, bool push, string[] friends = null, string[] sent = null, string[] blocked = null, string[] got = null) =>
    rules.Sync("P-" + id, id, Secret(id), (friends ?? []).Select(Rules.KeyOf).ToList(), (sent ?? []).Select(Rules.KeyOf).ToList(), (blocked ?? []).Select(Rules.KeyOf).ToList(), push, (got ?? []).ToList());
Task<string> Send(string from, string to, string kind, string name = "Mia", string code = null) => rules.Send("P-" + from, from, Secret(from), to, kind, name, "3|12|", code);

await Sync(eve, true);
Check(await Send(mia, eve, "ask") == "sync first", "nothing is sent before the phone has said who it is");
await Sync(mia, true, sent: [tom]);
Check(await Send(mia, tom, "ask") == "unknown", "asking someone with an older version says so");

await Sync(tom, true);
Check(await Send(mia, tom, "ask") == "sent" && store.Notes.Count == 1 && store.Notes[0].player == "P-" + tom && store.Notes[0].note.m == "Mia wants to be friends." && store.Notes[0].note.l == "friends", "a request reaches the right phone, straight after they first open it");
Check(await Send(mia, tom, "ask") == "wait" && store.Notes.Count == 1, "asking again straight away does nothing");
var got = await Sync(tom, true);
Check(got.Count == 1 && got[0].From == mia && got[0].Name == "Mia" && got[0].Kind == "ask", "the request waits until they open the game");
Check((await Sync(tom, true, got: ["ask:" + mia])).Count == 0, "and is cleared once collected");

store.Notes.Clear();
await Sync(tom, true, friends: [mia]);
Check(await Send(tom, mia, "yes", "Tom") == "sent" && store.Notes[^1].note.m == "Tom is now your friend!", "a yes reaches the person who asked");
int n = store.Notes.Count;
await Sync(eve, true);
await Send(eve, mia, "yes", "Eve");
Check(store.Notes.Count == n && !(await Sync(mia, true, sent: [tom])).Any(e => e.From == eve), "nobody can answer a request that wasn't sent");

await Sync(mia, true, friends: [tom]);
Check(await Send(tom, mia, "invite", "Tom", "ab12cd") == "sent" && store.Notes[^1].note.m == "Tom has invited you to their lobby! Tap to join." && store.Notes[^1].note.l == "join/AB12CD", "an invite carries the lobby");
n = store.Notes.Count;
Check(await Send(tom, mia, "invite", "Tom", "ab12cd") == "wait" && store.Notes.Count == n, "one invite every five minutes");
clock += Rules.InviteGap;
Check(await Send(tom, mia, "invite", "Tom", "ab12cd") == "sent" && store.Notes.Count == n + 1, "then another is fine");
n = store.Notes.Count;
await Send(eve, mia, "invite", "Eve", "ab12cd");
Check(store.Notes.Count == n, "a stranger can't invite");
Check(await Send(tom, mia, "invite", "Tom", "bad code/../") == "no" && await Send(tom, mia, "shout") == "no", "odd codes and kinds are refused");

await Sync(tom, true, friends: [mia], blocked: [eve]);
n = store.Notes.Count;
Check(await Send(eve, tom, "ask", "Eve") == "sent" && store.Notes.Count == n && (await Sync(tom, true, friends: [mia], blocked: [eve])).Count == 0, "a declined person gets nowhere, and isn't told");

await Sync(tom, false, friends: [mia]);
clock += Rules.InviteGap;
await Send(mia, tom, "invite", "Mia", "ab12cd");
Check(store.Notes.Count == n, "notifications off means none are sent");

Check(await Throws(() => rules.Sync("P-x", mia, Secret(eve), none, none, none, true, none)), "someone who knows your friend code can't take over your notifications");
Check(await Throws(() => rules.Send("P-x", mia, Secret(eve), tom, "ask", "Mia", "", null)), "or send as you");
await rules.Sync("P-new", mia, Secret(mia), none, none, none, true, none);
Check(store.Boxes[mia].box.Player == "P-new", "your own phone can move to a new sign-in");
Check(await Send(mia, tom, "ask") == "sync first", "and the old sign-in stops working");

await Sync(tom, true, friends: [eve]);
await Send(eve, tom, "invite", "shit", "ab12cd");
Check(store.Notes[^1].note.m.StartsWith("A friend has"), "a rude name is hidden");
Check(Rules.NoteFor("invite", new string('漢', 16), "ABC123", clock).m.StartsWith("A friend") && Rules.Size(Rules.NoteFor("invite", new string('W', 16), "ABCD1234", clock)) <= Rules.NoteBytes, "every note is small enough for Unity to pass on");

string[] many = Enumerable.Range(0, 80).Select(i => i.ToString("x16")).ToArray();
foreach (string m in many) await Sync(m, true);
await Sync(eve, true);
int reached = 0;
foreach (string m in many) if (await Send(eve, m, "ask", "Eve") == "sent") reached++;
Check(reached < Rules.PerDay && reached > 50, "at most " + Rules.PerDay + " a day (" + reached + " more today)");

Check(await Throws(() => rules.Forget("P-" + tom, tom, Secret(eve))) && store.Boxes.ContainsKey(tom), "nobody else can delete your record");
await Sync(many[0], true);
await rules.Forget("P-" + many[0], many[0], Secret(many[0]));
await rules.Forget("P-" + many[0], many[0], Secret(many[0]));
Check(!store.Boxes.ContainsKey(many[0]), "Delete my data removes it, and doing it twice is fine");

clock += 86400;
n = store.Notes.Count;
foreach (string m in many.Skip(1).Take(8)) await Send(m, tom, "ask", "Zed");
Check(store.Notes.Count == n + Rules.AsksADay && (await Sync(tom, true)).Count(e => many.Contains(e.From)) == 8, "only the first few requests a day buzz the phone; the rest wait in the game");

store.ClashNext = 2;
clock += 86400;
Check(await Send(eve, tom, "ask", "Eve") == "sent" && (await Sync(tom, true)).Any(e => e.From == eve), "two phones writing at once doesn't lose anything");
clock += 15 * 86400L;
Check((await Sync(tom, true)).Count == 0, "requests are dropped after two weeks");

Console.WriteLine($"\n{passed} passed, {failed} failed");
return failed;

static async Task Serve(Rules rules)
{
    var web = new System.Net.HttpListener();
    web.Prefixes.Add("http://localhost:5005/");
    web.Start();
    Console.WriteLine("listening");
    while (true)
    {
        var call = await web.GetContextAsync();
        string body = new StreamReader(call.Request.InputStream).ReadToEnd(), player = call.Request.Headers["Authorization"], answer;
        var p = JsonDocument.Parse(body).RootElement.GetProperty("params");
        string S(string k) => p.GetProperty(k).GetString();
        List<string> L(string k) => p.GetProperty(k).EnumerateArray().Select(x => x.GetString()).ToList();
        player = System.Text.Json.Nodes.JsonNode.Parse(Convert.FromBase64String(Pad(player.Split('.')[1])))["sub"].ToString(); // who signed in
        try
        {
            object made = call.Request.Url.AbsolutePath == "/Sync"
                ? await rules.Sync(player, S("id"), S("secret"), L("friends"), L("sent"), L("blocked"), p.GetProperty("push").GetBoolean(), L("got"))
                : await rules.Send(player, S("id"), S("secret"), S("to"), S("kind"), S("name"), S("look"), S("code"));
            answer = JsonSerializer.Serialize(new { output = made });
        }
        catch (Exception e) { call.Response.StatusCode = 422; answer = e.Message; }
        Console.WriteLine(call.Request.Url.AbsolutePath + " " + player[..6] + " " + (call.Request.Url.AbsolutePath == "/Send" ? S("kind") : "") + " -> " + answer);
        call.Response.OutputStream.Write(System.Text.Encoding.UTF8.GetBytes(answer));
        call.Response.Close();
    }
}
static string Pad(string s) => (s + new string('=', (4 - s.Length % 4) % 4)).Replace('-', '+').Replace('_', '/');

class Pretend : IStore
{
    public Dictionary<string, (string json, int stamp, Box box)> Boxes = new();
    public List<(string player, Note note)> Notes = new();
    public int ClashNext;
    public Task<(Box box, string stamp)> Load(string id) =>
        Task.FromResult(Boxes.TryGetValue(id, out var b) ? (JsonSerializer.Deserialize<Box>(b.json), b.stamp.ToString()) : (null, null));
    public Task<bool> Save(string id, Box box, string stamp)
    {
        if (ClashNext > 0) { ClashNext--; return Task.FromResult(false); }
        int at = Boxes.TryGetValue(id, out var b) ? b.stamp : 0;
        if (stamp != null && stamp != at.ToString()) return Task.FromResult(false);
        Boxes[id] = (JsonSerializer.Serialize(box), at + 1, box);
        return Task.FromResult(true);
    }
    public Task Delete(string id, string player) { if (id != null) Boxes.Remove(id); return Task.CompletedTask; }
    public Task Notify(string player, Note note) { Notes.Add((player, note)); Console.WriteLine("  NOTIFICATION for " + player[..Math.Min(6, player.Length)] + ": " + note.m + " [" + note.l + "]"); return Task.CompletedTask; }
}
