using System;
using System.Threading.Tasks;
using Palace.Net;
using UnityEngine;
#if PALACE_PUSH && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
using Unity.Services.PushNotifications;
#endif

namespace Palace
{
    // Phone notifications from friends while the game is closed: invites, requests and answers. Off until the player says yes (Settings > Playing > Friend alerts,
    // or the one-time question). Set-up: Docs/Phone-Notifications-Setup.md. The daily reminder is separate (StreakReminder).
    public static class PushNotes
    {
        private const string OnKey = "palace.push.friends", AskedKey = "palace.push.asked";

#if PALACE_PUSH && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        public static bool Supported => true;
#else
        public static bool Supported => false;
#endif

        public static bool On => PlayerPrefs.GetInt(OnKey, 0) == 1;

        // Asked once, and only when there's somebody who could send one and the service is running.
        public static bool ShouldAsk => Supported && NetSession.CloudWorks && !On && PlayerPrefs.GetInt(AskedKey, 0) == 0 && Friends.All.Count + Friends.Sent.Count > 0;

        public static void Asked()
        {
            PlayerPrefs.SetInt(AskedKey, 1);
            PlayerPrefs.Save();
        }

        private static void Set(bool on)
        {
            PlayerPrefs.SetInt(OnKey, on ? 1 : 0);
            PlayerPrefs.Save();
            NetSession.NudgeCloud();
        }

        // Turn on: the phone asks for permission. done(false) = they said no, or it couldn't be set up.
        public static async void TurnOn(Action<bool> done)
        {
            Asked();
            Set(true);
            bool ok = !Supported || await Register();
            if (!ok) Set(false);
            done?.Invoke(ok);
        }

        public static async void TurnOff()
        {
            Asked();
            Set(false); // our program stops sending them, even if the next part has no internet
            await Forget();
        }

        // Google or Apple's address for this phone is given up.
        public static async Task Forget()
        {
#if PALACE_PUSH && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            try { await NetSession.SignedIn(); await PushNotificationsService.Instance.DeregisterDeviceTokenAsync(); }
            catch (Exception e) { Debug.Log("[Push] " + e.Message); }
#else
            await Task.CompletedTask;
#endif
        }

        // Each time the game opens: keeps this phone's address up to date, and finds out if a notification opened the game.
        public static async void Start()
        {
            if (Supported && On) await Register();
        }

#if PALACE_PUSH && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        private static bool listening;

        private static async Task<bool> Register()
        {
            try
            {
                await NetSession.SignedIn();
                if (!listening)
                {
                    PushNotificationsService.Instance.OnRemoteNotification += Arrived;
                    listening = true;
                }
                await PushNotificationsService.Instance.RegisterForPushNotificationsAsync();
                return true;
            }
            catch (Exception e)
            {
                Debug.Log("[Push] " + e.Message);
                return Unity.Services.Core.UnityServices.State == Unity.Services.Core.ServicesInitializationState.Initialized && PushNotificationsService.Instance.HasDeviceToken;
            }
        }

        private static void Arrived(RemoteNotificationEventArgs note)
        {
            NetSession.NudgeCloud();
            if (note.WasOpenedByUser && note.Data != null && note.Data.TryGetValue("deepLinkUrl", out object link)) InviteLinks.Read(link?.ToString());
        }
#else
        private static Task<bool> Register() => Task.FromResult(false);
#endif
    }
}
