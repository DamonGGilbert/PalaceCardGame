using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// The phone's own sign-in, for cloud save: Google Play Games on Android, Game Center on iPhone.
    ///
    /// Both plugins are optional and found by name at run time, so the game always compiles, with or without
    /// them, and removing one can never leave a broken build. (link.xml keeps their code in release builds.)
    ///   Google: the Play Games plugin for Unity (ThirdParty/GooglePlayGames, see Docs/Cloud-Save-Setup.md).
    ///   Apple:  Apple's GameKit plugin (com.apple.unityplugin.gamekit, built on a Mac).
    /// </summary>
    public static class PlatformSignIn
    {
        private const BindingFlags Static = BindingFlags.Public | BindingFlags.Static;
        private const BindingFlags Inst = BindingFlags.Public | BindingFlags.Instance;

        private static Type Find(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        private static readonly Lazy<Type> GooglePlatform = new Lazy<Type>(() => Find("GooglePlayGames.PlayGamesPlatform"));
        private static readonly Lazy<Type> GoogleStatus = new Lazy<Type>(() => Find("GooglePlayGames.BasicApi.SignInStatus"));
        private static readonly Lazy<Type> ApplePlayer = new Lazy<Type>(() => Find("Apple.GameKit.GKLocalPlayer"));

        public static bool GoogleAvailable =>
            Application.platform == RuntimePlatform.Android && GooglePlatform.Value != null && GoogleStatus.Value != null;

        public static bool AppleAvailable => Application.platform == RuntimePlatform.IPhonePlayer && ApplePlayer.Value != null;

        /// <summary>"Google Play Games" / "Game Center" when this phone can sign in, otherwise null.</summary>
        public static string Name => GoogleAvailable ? "Google Play Games" : AppleAvailable ? "Game Center" : null;

        // ------------------------------------------------------------------ Google Play Games

        private static bool googleActive;

        /// <summary>
        /// Signs in to Google Play Games (quietly, or with Google's sign-in screen when <paramref name="manual"/>)
        /// and returns a one-time code for Unity's sign-in, or null if the player isn't signed in.
        /// </summary>
        public static Task<string> GoogleCodeAsync(bool manual)
        {
            var done = new TaskCompletionSource<string>();
            Type platform = GooglePlatform.Value, status = GoogleStatus.Value;
            if (platform == null || status == null) { done.SetResult(null); return done.Task; }

            if (!googleActive) { platform.GetMethod("Activate", Static, null, Type.EmptyTypes, null)?.Invoke(null, null); googleActive = true; }
            object instance = platform.GetProperty("Instance", Static)?.GetValue(null);
            if (instance == null) { done.SetResult(null); return done.Task; }

            Action<string> gotCode = code => done.TrySetResult(string.IsNullOrEmpty(code) ? null : code);
            MethodInfo request = platform.GetMethod("RequestServerSideAccess", Inst, null, new[] { typeof(bool), typeof(Action<string>) }, null);
            Action<object> signedIn = result =>
            {
                if (result == null || result.ToString() != "Success" || request == null) { done.TrySetResult(null); return; }
                try { request.Invoke(instance, new object[] { true, gotCode }); }
                catch (Exception e) { Debug.LogWarning("[Palace] Play Games code: " + e.Message); done.TrySetResult(null); }
            };

            bool already = platform.GetMethod("IsAuthenticated", Inst, null, Type.EmptyTypes, null)?.Invoke(instance, null) is bool b && b;
            if (already) { signedIn("Success"); return done.Task; }

            // Authenticate / ManuallyAuthenticate take an Action<SignInStatus>: build one that calls signedIn.
            Type callbackType = typeof(Action<>).MakeGenericType(status);
            var wrap = typeof(PlatformSignIn).GetMethod(nameof(Wrap), BindingFlags.NonPublic | BindingFlags.Static).MakeGenericMethod(status);
            var callback = (Delegate)wrap.Invoke(null, new object[] { signedIn });
            MethodInfo auth = platform.GetMethod(manual ? "ManuallyAuthenticate" : "Authenticate", Inst, null, new[] { callbackType }, null);
            if (auth == null) { done.SetResult(null); return done.Task; }
            auth.Invoke(instance, new object[] { callback });
            return done.Task;
        }

        private static Action<T> Wrap<T>(Action<object> inner) => value => inner(value);

        // ------------------------------------------------------------------ Game Center

        /// <summary>Apple's proof of who the Game Center player is, in the form Unity's sign-in wants.</summary>
        public struct GameCenterProof
        {
            public string Signature, TeamPlayerId, PublicKeyUrl, Salt;
            public ulong Timestamp;
        }

        /// <summary>Signs in to Game Center (Apple shows its own banner or sign-in sheet) and fetches the proof.</summary>
        public static async Task<GameCenterProof?> GameCenterAsync()
        {
            Type player = ApplePlayer.Value;
            if (player == null) return null;

            object local = player.GetProperty("Local", Static)?.GetValue(null);
            bool signedIn = local != null && player.GetProperty("IsAuthenticated", Inst)?.GetValue(local) is bool b && b;
            if (!signedIn)
            {
                var authTask = player.GetMethod("Authenticate", Static, null, Type.EmptyTypes, null)?.Invoke(null, null) as Task;
                if (authTask == null) return null;
                await authTask;
                local = player.GetProperty("Local", Static)?.GetValue(null);
            }
            if (local == null) return null;

            var fetchTask = player.GetMethod("FetchItems", Inst, null, Type.EmptyTypes, null)?.Invoke(local, null) as Task;
            if (fetchTask == null) return null;
            await fetchTask;
            object items = fetchTask.GetType().GetProperty("Result")?.GetValue(fetchTask);
            if (items == null) return null;
            Type it = items.GetType();
            var signature = it.GetMethod("GetSignature", Inst, null, Type.EmptyTypes, null)?.Invoke(items, null) as byte[];
            var salt = it.GetMethod("GetSalt", Inst, null, Type.EmptyTypes, null)?.Invoke(items, null) as byte[];
            if (signature == null || salt == null) return null;
            return new GameCenterProof
            {
                Signature = Convert.ToBase64String(signature),
                Salt = Convert.ToBase64String(salt),
                PublicKeyUrl = it.GetProperty("PublicKeyUrl", Inst)?.GetValue(items) as string,
                Timestamp = Convert.ToUInt64(it.GetProperty("Timestamp", Inst)?.GetValue(items) ?? 0UL),
                TeamPlayerId = player.GetProperty("TeamPlayerId", Inst)?.GetValue(local) as string
            };
        }
    }
}
