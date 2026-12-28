using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using UnityEngine;
using UnityEngine.Networking;

namespace Palace.Net
{
    // Friend requests, answers and invites through our small program in Unity Cloud Code (Cloud/ShedheadFriends). It keeps them until the other person
    // opens the game, and turns them into phone notifications for people who've said yes to those. Until it's switched on, NetSession.Requests carries on alone.
    public partial class NetSession
    {
        private const string NoCloud = "not switched on yet";
        private const string CloudModule = "ShedheadFriends", CloudSecretKey = "palace.cloud.friends";
        private static bool cloudOff, cloudBusy, cloudFailed; // off = the program isn't there (looked for again next time the game opens)
        private static string cloudTold = "";
        public static bool CloudWorks { get; private set; } // it has answered since the game opened
        private static float cloudNext;
        private static readonly Dictionary<string, float> cloudRetry = new Dictionary<string, float>(); // people it couldn't reach yet, and when to try again

        [Serializable] private sealed class CloudEntry { public string Kind, From, Name, Look; public long At; }
        [Serializable] private sealed class SyncArgs { public string id, secret; public List<string> friends, sent, blocked, got; public bool push; }
        [Serializable] private sealed class SyncCall { public SyncArgs @params; }
        [Serializable] private sealed class SyncAnswer { public List<CloudEntry> output; }
        [Serializable] private sealed class SendArgs { public string id, secret, to, kind, name, look, code; }
        [Serializable] private sealed class SendCall { public SendArgs @params; }
        [Serializable] private sealed class ForgetArgs { public string id, secret; }
        [Serializable] private sealed class ForgetCall { public ForgetArgs @params; }
        [Serializable] private sealed class SendAnswer { public string output; }

        private static string CloudSecret
        {
            get
            {
                string s = PlayerPrefs.GetString(CloudSecretKey, "");
                if (s.Length == 32) return s;
                s = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(CloudSecretKey, s);
                PlayerPrefs.Save();
                return s;
            }
        }

        // Testing only: -palace-cloud http://localhost:5005/ uses the pretend one in Cloud/Tests.
        private static string TestCloud
        {
            get
            {
                string[] args = Environment.GetCommandLineArgs();
                int at = Array.IndexOf(args, "-palace-cloud");
                return at >= 0 && at + 1 < args.Length && Application.platform == RuntimePlatform.WindowsPlayer ? args[at + 1] : null;
            }
        }

        private static string CloudId => Friends.MyId;
        private static bool CloudReady => !cloudOff && Regex.IsMatch(CloudId, "^[0-9a-f]{16}$") && !string.IsNullOrEmpty(Application.cloudProjectId);

        // Look again straight away (a notification just arrived).
        public static void NudgeCloud() => cloudNext = 0f;

        // Collects what's waiting and sends what you've asked or answered. Cheap to call often: it only goes online when something changed, or every few minutes.
        public static async Task SyncCloud()
        {
            if (!CloudReady || cloudBusy) return;
            string lists = string.Join(",", Friends.All.Select(f => f.id)) + "|" + string.Join(",", Friends.Sent.Select(f => f.id)) + "|" + string.Join(",", Friends.Blocked) + "|" + PushNotes.On;
            if (Time.realtimeSinceStartup < cloudNext && (cloudFailed || lists == cloudTold && CloudToSend().Count == 0)) return;
            cloudBusy = true;
            try
            {
                await SignIn();
                var got = new List<string>();
                for (int round = 0; round < 2; round++) // the second says what arrived, so it's cleared
                {
                    var call = new SyncCall
                    {
                        @params = new SyncArgs
                        {
                            id = CloudId, secret = CloudSecret, push = PushNotes.On || TestCloud != null, got = got,
                            friends = Friends.All.Select(f => Friends.KeyOf(f.id)).ToList(), sent = Friends.Sent.Select(f => Friends.KeyOf(f.id)).ToList(), blocked = Friends.Blocked.ToList()
                        }
                    };
                    var found = JsonUtility.FromJson<SyncAnswer>(await CallCloud("Sync", JsonUtility.ToJson(call)))?.output;
                    if (found == null || found.Count == 0) break;
                    foreach (var e in found)
                    {
                        if (round == 0) TakeCloud(e);
                        got.Add(e.Kind + ":" + e.From);
                    }
                }
                cloudTold = lists;
                cloudNext = Time.realtimeSinceStartup + (TestCloud != null ? 10f : Friends.Sent.Count > 0 ? 60f : 300f);
                foreach (var (to, kind) in CloudToSend())
                {
                    string said = await SendCloud(kind, to, "");
                    if (said == "sent" || said == "no") Friends.CloudSent(to, kind);
                    else cloudRetry[to] = Time.realtimeSinceStartup + (TestCloud != null ? 10f : 600f); // their game is too old or new to this, or you've sent a lot today
                }
                cloudFailed = false;
                CloudWorks = true;
            }
            catch (Exception e)
            {
                cloudNext = Time.realtimeSinceStartup + 60f;
                cloudFailed = true;
                Debug.Log("[Friends] cloud: " + e.Message);
            }
            finally { cloudBusy = false; }
        }

        private static List<(string id, string kind)> CloudToSend() =>
            Friends.CloudWaiting.Where(w => !cloudRetry.TryGetValue(w.id, out float at) || Time.realtimeSinceStartup > at).ToList();

        // Deletes what our program keeps about this player, and stops using it until the game is opened again.
        public static async Task ForgetCloud()
        {
            cloudOff = true;
            while (cloudBusy) await Task.Yield();
            if (!Regex.IsMatch(CloudId, "^[0-9a-f]{16}$") || string.IsNullOrEmpty(Application.cloudProjectId)) return;
            try { await CallCloud("Forget", JsonUtility.ToJson(new ForgetCall { @params = new ForgetArgs { id = CloudId, secret = CloudSecret } })); }
            catch (Exception e) when (e.Message == NoCloud) { } // it was never switched on, so it knows nothing
        }

        public static void ResumeCloud() => cloudOff = false;

        private static void TakeCloud(CloudEntry e)
        {
            string[] look = (e.Look ?? "").Split('|');
            string name = PlayerNames.Clean(e.Name);
            int avatar = int.TryParse(look[0], out int a) && AvatarArt.Exists(a) ? a : -1;
            int level = look.Length > 1 && int.TryParse(look[1], out int l) ? Mathf.Clamp(l, 0, 9999) : 0;
            string frame = look.Length > 2 && look[2].Length < 60 ? look[2] : "";
            Friends.Take(e.Kind, e.From, NameFilter.IsBlocked(name) ? "Player" : name, avatar, level, frame);
        }

        // Host: tells a friend's phone about this room, even if their game is closed.
        private async void InviteByCloud(string friendId)
        {
            if (!CloudReady || string.IsNullOrEmpty(friendId) || string.IsNullOrEmpty(JoinCode)) return;
            try
            {
                await SignIn();
                await SendCloud("invite", friendId, JoinCode);
            }
            catch (Exception e) { Debug.Log("[Friends] cloud invite: " + e.Message); }
        }

        private static async Task<string> SendCloud(string kind, string to, string code)
        {
            if (!Regex.IsMatch(to, "^[0-9a-f]{16}$")) return "no";
            var call = new SendCall
            {
                @params = new SendArgs
                {
                    id = CloudId, secret = CloudSecret, to = to, kind = kind, name = GameSettings.PlayerName, code = code,
                    look = GameSettings.AvatarIfUnlocked + "|" + Progress.Level + "|" + Cosmetics.WornId(CosmeticCategory.Frame)
                }
            };
            string said = JsonUtility.FromJson<SendAnswer>(await CallCloud("Send", JsonUtility.ToJson(call)))?.output ?? "";
            Debug.Log("[Friends] cloud " + kind + ": " + said);
            return said;
        }

        private static async Task<string> CallCloud(string function, string json)
        {
            string url = TestCloud != null ? TestCloud + function : "https://cloud-code.services.api.unity.com/v1/projects/" + Application.cloudProjectId + "/modules/" + CloudModule + "/" + function;
            using (var web = new UnityWebRequest(url, "POST"))
            {
                web.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                web.downloadHandler = new DownloadHandlerBuffer();
                web.SetRequestHeader("Content-Type", "application/json");
                web.SetRequestHeader("Authorization", "Bearer " + AuthenticationService.Instance.AccessToken);
                web.timeout = 20;
                var going = web.SendWebRequest();
                while (!going.isDone) await Task.Yield();
                if (web.result == UnityWebRequest.Result.Success) return web.downloadHandler.text;
                if (web.responseCode == 404 || web.responseCode == 403) cloudOff = true;
                throw new Exception(web.responseCode == 404 ? NoCloud : web.responseCode + " " + web.error);
            }
        }
    }
}
