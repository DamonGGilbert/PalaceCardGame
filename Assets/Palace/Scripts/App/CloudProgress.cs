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
    /// <summary>
    /// Backs up coins, unlocked cosmetics, equipped items and purchases to Unity Cloud Save, and restores them
    /// on another phone. Players sign in with the account their phone already has: Google Play Games on
    /// Android, Game Center on iPhone (no separate account to make). Sign-in is tried quietly at start-up;
    /// Settings > Cloud save has a button for when it didn't happen. Without it, progress is still backed up,
    /// but only this device can get it back.
    ///
    /// Merging never loses anything paid for or unlocked: ownership is combined from both copies.
    /// Coins and equipped items come from whichever copy was changed most recently.
    /// Active only when the Cloud Save package is installed (PALACE_CLOUDSAVE is set automatically) and the
    /// project is linked to Unity Cloud. Google sign-in needs the Play Games plugin, Apple's needs the GameKit
    /// plugin; both are optional and found at run time (<see cref="PlatformSignIn"/>). See Docs/Cloud-Save-Setup.md.
    /// </summary>
    public static class CloudProgress
    {
        private const string CloudKey = "palace_progress";
        private const string SavedAtKey = "palace.cloud.savedAt";

        public static string Status { get; private set; } = "";
        public static bool Busy { get; private set; }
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
        }

#if PALACE_CLOUDSAVE
        public static bool Supported => true;
#else
        public static bool Supported => false;
#endif

        /// <summary>"Google Play Games" / "Game Center" on a phone that can sign in, otherwise null.</summary>
        public static string PlatformName => Supported ? PlatformSignIn.Name : null;

        /// <summary>True once this session is signed in with Google Play Games / Game Center.</summary>
        public static bool AccountSignedIn { get; private set; }

        private const string SignInSuggestedKey = "palace.signin.suggested";

        /// <summary>
        /// A one-time "keep your progress safe?" on the menu after the first launch's splash and story, only for players
        /// the quiet sign-in at start-up didn't sign in (so most never see it). Never twice.
        /// </summary>
        public static bool ShouldSuggestSignIn => PlatformName != null && triedQuietSignIn && !AccountSignedIn && !Busy
                                                  && PlayerPrefs.GetInt(SignInSuggestedKey, 0) == 0;

        /// <summary>True once the start-up quiet sign-in has been tried (signed in or not).</summary>
        public static bool QuietSignInTried => triedQuietSignIn;

        public static void SignInSuggested()
        {
            PlayerPrefs.SetInt(SignInSuggestedKey, 1);
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------------ local snapshot

        /// <summary>Call whenever progress changes locally (coins, unlocks, equips, purchases).</summary>
        public static void MarkLocalChange()
        {
            PlayerPrefs.SetString(SavedAtKey, DateTime.UtcNow.Ticks.ToString());
            ScheduleUpload();
        }

        private static long LocalSavedAt => long.TryParse(PlayerPrefs.GetString(SavedAtKey, "0"), out long t) ? t : 0;

        private static Snapshot Capture()
        {
            var snap = new Snapshot { savedAt = LocalSavedAt, coins = Cosmetics.Coins, progress = Progress.ExportJson() };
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
            foreach (var p in ShopCatalog.Products)
                if (Shop.IsOwned(p.Id)) snap.purchases.Add(p.Id);
            return snap;
        }

        private static void Merge(Snapshot remote)
        {
            if (remote == null) return;
            WalletGuard.EnsureChecked(); // check the local save before mixing in the cloud copy
            foreach (string id in remote.owned) PlayerPrefs.SetInt("palace.own." + id, 1);           // never lose unlocks
            foreach (string id in remote.purchases) PlayerPrefs.SetInt("palace.iap.owned." + id, 1); // never lose purchases
            Progress.ImportJson(remote.progress);                                                     // keeps the copy with more XP

            if (remote.savedAt > LocalSavedAt)
            {
                Cosmetics.SetCoinsFromCloud(remote.coins);
                foreach (string pair in remote.equipped)
                {
                    int eq = pair.IndexOf('=');
                    if (eq > 0) PlayerPrefs.SetString("palace.equip." + pair.Substring(0, eq), pair.Substring(eq + 1));
                }
                PlayerPrefs.SetString(SavedAtKey, remote.savedAt.ToString());
            }
            WalletGuard.Resign(); // fingerprints the merged unlocks and coins, and saves
        }

        // ------------------------------------------------------------------ syncing

        private static float uploadAt = -1f;
        private static bool triedQuietSignIn;

        /// <summary>Called every frame by CloudProgressRunner: uploads once the short batching delay has passed.</summary>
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

        /// <summary>Download, merge and upload. Safe to call any time. The first call also tries a quiet sign-in.</summary>
        public static async void SyncNow()
        {
            if (!Supported || Busy) return;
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

        /// <summary>
        /// Settings > Cloud save: sign in with Google Play Games / Game Center so progress follows you to a new
        /// phone. This device's progress is kept; an account that already has progress is merged in.
        /// </summary>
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
                // Testing only: two copies on one computer use different profiles, or they'd sign in as the same
                // player (the same as the network code does when it starts the services first).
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
            var data = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { CloudKey });
            if (data.TryGetValue(CloudKey, out var item))
            {
                Snapshot remote = JsonUtility.FromJson<Snapshot>(item.Value.GetAs<string>());
                Merge(remote);
                Cosmetics.NotifyChanged();
                Shop.NotifyChanged();
            }
            string json = JsonUtility.ToJson(Capture());
            await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { CloudKey, json } });
        }

        /// <summary>
        /// Gets the phone's own sign-in (Google Play Games / Game Center) and uses it for Unity's sign-in:
        /// linked to the player already playing on this device, or, if that Google / Apple account already has
        /// its own player (from another phone), switched to it (progress is merged by the next sync).
        /// Returns false if the player cancelled or the phone isn't signed in.
        /// </summary>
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
                    // That Google account already has a player (or this one is linked already): sign in as it.
                    // Codes are single use, so get a fresh one.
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
