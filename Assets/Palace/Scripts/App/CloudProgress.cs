using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
#if PALACE_CLOUDSAVE
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.Core;
#endif

namespace Palace
{
    // Backs up coins, unlocked cosmetics, equipped items and purchases to Unity Cloud Save, and restores them on another phone.
    public static class CloudProgress
    {
        private const string CloudKey = "palace_progress";
        private const string SavedAtKey = "palace.cloud.savedAt";
        private const string SyncedKey = "palace.cloud.synced.";   // + player id: how many of that cloud save's coins are already counted here
        private const string SendingKey = "palace.cloud.sending";  // "player|coins|stamp" of the last upload, in case its answer never arrived
        private const string OldSaveKey = "palace.cloud.oldsave";  // 1 = this save was here before coins were counted this way

        public static string Status { get; private set; } = "";
        public static bool Busy { get; private set; }
        public static bool Stopped; // the player is deleting their data: nothing more is uploaded
        public static event Action Changed;

        [Serializable]
        private class Snapshot
        {
            public int version = 1;
            public long savedAt;
            public int coins;
            public List<string> owned = new List<string>();
            public List<string> purchases = new List<string>();
            public List<string> equipped = new List<string>(); // "Category=itemId"
            public string progress;                            // stats, XP and achievements (Progress.ExportJson)
            public int secrets;                                // easter eggs found (Secrets.Bits)
            public string name;                                // the player's name, once they've chosen one
            public int avatar = -2;                            // profile picture (-1 = initial, -2 = not saved by older versions)
            public string stamp;                               // marks which upload this is
        }

#if PALACE_CLOUDSAVE
        public static bool Supported => true;
#else
        public static bool Supported => false;
#endif

        // "Google Play Games" / "Game Center" on a phone that can sign in, otherwise null.
        public static string PlatformName => Supported ? PlatformSignIn.Name : null;

        // True once this session is signed in with Google Play Games / Game Center.
        public static bool AccountSignedIn { get; private set; }

        private const string SignInSuggestedKey = "palace.signin.suggested";

        // A one-time "keep your progress safe?" on the menu after the first launch's splash and story.
        public static bool ShouldSuggestSignIn => PlatformName != null && triedQuietSignIn && !AccountSignedIn && !Busy
                                                  && PlayerPrefs.GetInt(SignInSuggestedKey, 0) == 0;

        // True once the start-up quiet sign-in has been tried (signed in or not).
        public static bool QuietSignInTried => triedQuietSignIn;

        public static void SignInSuggested()
        {
            PlayerPrefs.SetInt(SignInSuggestedKey, 1);
            PlayerPrefs.Save();
        }

        // local snapshot

        // Call whenever progress changes locally (coins, unlocks, equips, purchases).
        public static void MarkLocalChange()
        {
            NoteOldSave();
            PlayerPrefs.SetString(SavedAtKey, DateTime.UtcNow.Ticks.ToString());
            ScheduleUpload();
        }

        private static void NoteOldSave()
        {
            if (!PlayerPrefs.HasKey(OldSaveKey)) PlayerPrefs.SetInt(OldSaveKey, PlayerPrefs.HasKey(SavedAtKey) ? 1 : 0);
        }

        private static long LocalSavedAt => long.TryParse(PlayerPrefs.GetString(SavedAtKey, "0"), out long t) ? t : 0;

        private static Snapshot Capture()
        {
            var snap = new Snapshot { savedAt = LocalSavedAt, coins = Cosmetics.Coins, progress = Progress.ExportJson(), secrets = Secrets.Bits };
            var lib = CosmeticLibrary.Instance;
            if (lib != null)
            {
                foreach (CosmeticCategory c in Enum.GetValues(typeof(CosmeticCategory)))
                {
                    foreach (var item in lib.Items(c))
                        if (PlayerPrefs.GetInt("palace.own." + item.id, 0) == 1) snap.owned.Add(item.id);
                    string equip = Cosmetics.EquippedId(c);
                    if (!string.IsNullOrEmpty(equip)) snap.equipped.Add(c + "=" + equip);
                }
            }
            foreach (string id in CosmeticLibrary.Retired.Keys)
                if (PlayerPrefs.GetInt("palace.own." + id, 0) == 1) snap.owned.Add(id);
            string name = GameSettings.PlayerName;
            snap.name = name == GameSettings.NoName ? "" : name;
            snap.avatar = GameSettings.Avatar;
            if (Showcase.CloudPair != null) snap.equipped.Add(Showcase.CloudPair); // restored along with what you wear
            foreach (var p in ShopCatalog.Products)
                if (Shop.IsOwned(p.Id)) snap.purchases.Add(p.Id);
            return snap;
        }

        // Coins are added up, not overwritten: the cloud's coins, plus what was won or spent here since this save last matched it.
        private static int MergedCoins(string player, Snapshot remote, bool firstTime)
        {
            int here = Cosmetics.Coins;
            if (!firstTime) return Mathf.Max(0, remote.coins + here - PlayerPrefs.GetInt(SyncedKey + player));
            // A save from an older version most likely holds the same coins already, so keep the bigger amount.
            return PlayerPrefs.GetInt(OldSaveKey, 0) == 1 ? Mathf.Max(remote.coins, here) : remote.coins + here;
        }

        private static void Merge(string player, Snapshot remote)
        {
            if (remote == null) return;
            NoteOldSave();
            // The last upload did arrive, even if we never heard back.
            string[] sent = PlayerPrefs.GetString(SendingKey, "").Split('|');
            if (sent.Length == 3 && sent[0] == player && sent[2] == remote.stamp && int.TryParse(sent[1], out int sentCoins)) PlayerPrefs.SetInt(SyncedKey + player, sentCoins);
            bool firstTime = !PlayerPrefs.HasKey(SyncedKey + player);
            WalletGuard.EnsureChecked(); // check the local save before mixing in the cloud copy
            foreach (string id in remote.owned) PlayerPrefs.SetInt("palace.own." + id, 1);           // never lose unlocks
            foreach (string id in remote.purchases) PlayerPrefs.SetInt("palace.iap.owned." + id, 1); // never lose purchases
            Progress.ImportJson(remote.progress);                                                     // keeps the copy with more XP
            Secrets.MergeFromCloud(remote.secrets);

            int coins = MergedCoins(player, remote, firstTime);
            PlayerPrefs.SetInt(SyncedKey + player, remote.coins);
            Cosmetics.SetCoinsFromCloud(coins); // saves both together

            // What you wear, your name and picture: the newer copy, and always the cloud's when signing in on a new phone.
            if (remote.savedAt > LocalSavedAt || (firstTime && PlayerPrefs.GetInt(OldSaveKey, 0) == 0))
            {
                foreach (string pair in remote.equipped)
                {
                    int eq = pair.IndexOf('=');
                    if (eq > 0) PlayerPrefs.SetString("palace.equip." + pair.Substring(0, eq), pair.Substring(eq + 1));
                }
                if (!string.IsNullOrEmpty(remote.name)) GameSettings.RestoreName(remote.name);
                if (remote.avatar >= -1) GameSettings.Avatar = remote.avatar;
                if (remote.savedAt > LocalSavedAt) PlayerPrefs.SetString(SavedAtKey, remote.savedAt.ToString());
            }
            WalletGuard.Resign(); // fingerprints the merged unlocks and coins, and saves
        }

        // This save, ready to send, with a note of what's being sent.
        private static string PackForCloud(string player)
        {
            NoteOldSave();
            var snap = Capture();
            snap.stamp = Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(SendingKey, player + "|" + snap.coins + "|" + snap.stamp);
            PlayerPrefs.Save();
            return JsonUtility.ToJson(snap);
        }

        private static void ArrivedInCloud()
        {
            string[] sent = PlayerPrefs.GetString(SendingKey, "").Split('|');
            if (sent.Length != 3 || !int.TryParse(sent[1], out int coins)) return;
            PlayerPrefs.SetInt(SyncedKey + sent[0], coins);
            PlayerPrefs.Save();
        }

        // Testing only: one sync with a pretend cloud. answered = false: the upload arrives but the phone never hears back.
        public static void TestSync(string player, Dictionary<string, string> cloud, bool arrives = true, bool answered = true)
        {
            if (cloud.TryGetValue(player, out string json)) Merge(player, JsonUtility.FromJson<Snapshot>(json));
            string mine = PackForCloud(player);
            if (arrives) cloud[player] = mine;
            if (arrives && answered) ArrivedInCloud();
        }

        // syncing

        private static float uploadAt = -1f;
        private static bool triedQuietSignIn;

        // Called every frame by CloudProgressRunner: uploads once the short batching delay has passed.
        internal static void TickUpload()
        {
            if (uploadAt > 0f && Time.unscaledTime >= uploadAt && !Busy)
            {
                uploadAt = -1f;
                SyncNow();
            }
        }

        private static void ScheduleUpload()
        {
            if (!Supported) return;
            uploadAt = Time.unscaledTime + 4f; // batch quick changes together
            CloudProgressRunner.Ensure();
        }

        // Download, merge and upload. Safe to call any time. The first call also tries a quiet sign-in.
        public static async void SyncNow()
        {
            if (!Supported || Busy || Stopped) return;
            Busy = true;
            SetStatus("Syncing...");
            try
            {
                if (!triedQuietSignIn && PlatformName != null && !Net.NetSession.Active)
                {
                    triedQuietSignIn = true;
                    try { AccountSignedIn = await PlatformSignInAsync(false); }
                    catch (Exception e) { Debug.LogWarning("[Palace] Quiet sign-in: " + e.Message); }
                }
                await SyncAsync();
                SetStatus(AccountSignedIn ? "Progress saved to your account." : "Progress backed up on this device's cloud save.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Palace] Cloud save: " + e.Message);
                SetStatus(Friendly(e));
            }
            finally
            {
                Busy = false;
                Changed?.Invoke();
            }
        }

        // Settings > Cloud save: sign in with Google Play Games / Game Center so progress follows you to a new phone.
        public static async void SignInWithAccount()
        {
            if (!Supported || Busy) return;
            if (PlatformName == null) { SetStatus("Signing in works on Android and iPhone."); return; }
            if (Net.NetSession.Active) { SetStatus("Finish your online game first."); return; }
            Busy = true;
            SetStatus("Signing in...");
            try
            {
                AccountSignedIn = await PlatformSignInAsync(true);
                if (!AccountSignedIn) SetStatus("Sign-in was cancelled.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Palace] Account sign-in: " + e.Message);
                SetStatus(Friendly(e));
            }
            finally
            {
                Busy = false;
                Changed?.Invoke();
            }
            if (AccountSignedIn) SyncNow();
        }

#if PALACE_CLOUDSAVE
        private static async Task EnsureServicesAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                // Testing only: two copies on one computer use different profiles, or they'd sign in as the same player.
                string[] args = Environment.GetCommandLineArgs();
                int at = Array.IndexOf(args, "-palace-profile");
                var options = new InitializationOptions();
                if (at >= 0 && at + 1 < args.Length) options.SetProfile(args[at + 1]);
                await UnityServices.InitializeAsync(options);
            }
        }

        private static async Task EnsureSignedInAsync()
        {
            await EnsureServicesAsync();
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        private static async Task SyncAsync()
        {
            await EnsureSignedInAsync();
            string player = AuthenticationService.Instance.PlayerId;
            var data = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { CloudKey });
            if (data.TryGetValue(CloudKey, out var item))
            {
                Snapshot remote = JsonUtility.FromJson<Snapshot>(item.Value.GetAs<string>());
                Merge(player, remote);
                Cosmetics.NotifyChanged();
                Shop.NotifyChanged();
            }
            string json = PackForCloud(player);
            await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { CloudKey, json } });
            ArrivedInCloud();
        }

        // Gets the phone's own sign-in (Google Play Games / Game Center) and uses it for Unity's sign-in.
        private static async Task<bool> PlatformSignInAsync(bool manual)
        {
            await EnsureServicesAsync();
            var auth = AuthenticationService.Instance;
            if (PlatformSignIn.GoogleAvailable)
            {
                string code = await PlatformSignIn.GoogleCodeAsync(manual);
                if (code == null) return false;
                if (!auth.IsSignedIn) { await auth.SignInWithGooglePlayGamesAsync(code); return true; }
                try { await auth.LinkWithGooglePlayGamesAsync(code); }
                catch (AuthenticationException e) when (e.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked
                                                        || e.ErrorCode == AuthenticationErrorCodes.AccountLinkLimitExceeded)
                {
                    // That Google account already has a player (or this one is linked already): sign in as it. Codes are single use, so get a fresh one.
                    string again = await PlatformSignIn.GoogleCodeAsync(false);
                    if (again == null) return false;
                    auth.SignOut();
                    await auth.SignInWithGooglePlayGamesAsync(again);
                }
                return true;
            }
            if (PlatformSignIn.AppleAvailable)
            {
                var gc = await PlatformSignIn.GameCenterAsync();
                if (gc == null) return false;
                var p = gc.Value;
                if (!auth.IsSignedIn) { await auth.SignInWithAppleGameCenterAsync(p.Signature, p.TeamPlayerId, p.PublicKeyUrl, p.Salt, p.Timestamp); return true; }
                try { await auth.LinkWithAppleGameCenterAsync(p.Signature, p.TeamPlayerId, p.PublicKeyUrl, p.Salt, p.Timestamp); }
                catch (AuthenticationException e) when (e.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked
                                                        || e.ErrorCode == AuthenticationErrorCodes.AccountLinkLimitExceeded)
                {
                    var again = await PlatformSignIn.GameCenterAsync();
                    if (again == null) return false;
                    var q = again.Value;
                    auth.SignOut();
                    await auth.SignInWithAppleGameCenterAsync(q.Signature, q.TeamPlayerId, q.PublicKeyUrl, q.Salt, q.Timestamp);
                }
                return true;
            }
            return false;
        }

#else
        private static Task SyncAsync() => Task.CompletedTask;
        private static Task<bool> PlatformSignInAsync(bool manual) => Task.FromResult(false);
#endif

        private static string Friendly(Exception e)
        {
            string m = e.Message ?? "";
            if (m.Contains("project") || m.Contains("Project") || m.Contains("cloud") || m.Contains("Cloud"))
                return "Cloud save isn't set up yet (the game needs linking to Unity Cloud).";
            if (m.Contains("network") || m.Contains("Network") || m.Contains("connect"))
                return "No internet connection - progress is still saved on this device.";
            return "Couldn't sync right now - progress is still saved on this device.";
        }

        private static void SetStatus(string s)
        {
            Status = s;
            Changed?.Invoke();
        }
    }
}
