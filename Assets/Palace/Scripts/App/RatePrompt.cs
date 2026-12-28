using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Palace
{
    // "Enjoying Shedhead?" — asked on the main menu after a game, once the player has played a few games and won a couple.
    public static class RatePrompt
    {
        public const string FeedbackEmail = "shedheadgame@gmail.com";
        private const string AndroidPackage = "com.shedhead.game";

        private const int FirstAfterGames = 6, MoreGamesBetween = 20, MinWins = 2, MaxAsks = 3, DaysBetween = 5;
        private const string AsksKey = "palace.rate.asks", DoneKey = "palace.rate.done", LastKey = "palace.rate.last";

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void _Shedhead_RequestReview();
#endif

        private static int Asks => PlayerPrefs.GetInt(AsksKey, 0);

        // Whether to ask now (call on the main menu after a game).
        public static bool ShouldAsk
        {
            get
            {
                if (PlayerPrefs.GetInt(DoneKey, 0) == 1 || Asks >= MaxAsks) return false;
                int games = Progress.Get(Progress.Stat.GamesPlayed);
                if (games < FirstAfterGames + Asks * MoreGamesBetween || Progress.Get(Progress.Stat.Wins) < MinWins) return false;
                string last = PlayerPrefs.GetString(LastKey, "");
                return !DateTime.TryParse(last, null, System.Globalization.DateTimeStyles.RoundtripKind, out var when)
                       || (DateTime.UtcNow - when).TotalDays >= DaysBetween;
            }
        }

        // The question was shown (counts towards the three).
        public static void Asked()
        {
            PlayerPrefs.SetInt(AsksKey, Asks + 1);
            PlayerPrefs.SetString(LastKey, DateTime.UtcNow.ToString("o"));
            PlayerPrefs.Save();
        }

        // Rated, or "Don't ask again": never ask again.
        public static void Done()
        {
            PlayerPrefs.SetInt(DoneKey, 1);
            PlayerPrefs.Save();
        }

        // Opens the rating: Apple's box on iPhone, the store page on Android, the web page elsewhere.
        public static void OpenStore()
        {
            Done();
#if UNITY_IOS && !UNITY_EDITOR
            _Shedhead_RequestReview();
#else
            OpenPlayStore();
#endif
        }

        // Shedhead's own page in the Play Store.
        public static void OpenPlayStore()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                // The Play Store app straight to Shedhead's page (falls back to the web page without it).
                using (var uri = new AndroidJavaClass("android.net.Uri"))
                using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW",
                           uri.CallStatic<AndroidJavaObject>("parse", "market://details?id=" + AndroidPackage)))
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    intent.Call<AndroidJavaObject>("addFlags", 0x10000000); // FLAG_ACTIVITY_NEW_TASK
                    activity.Call("startActivity", intent);
                }
            }
            catch (Exception)
            {
                Application.OpenURL(NativeShare.StoreLink);
            }
#else
            Application.OpenURL(NativeShare.StoreLink);
#endif
        }

        // Shedhead's App Store id (the number in its App Store link), once the iPhone version is listed.
        public const string AppStoreId = "";

        // Whether Settings can show "Rate Shedhead" (on iPhone that needs the App Store id).
        public static bool CanOpenStorePage => Application.platform != RuntimePlatform.IPhonePlayer || AppStoreId.Length > 0;

        // The Settings button: always opens the store page to write a review.
        public static void OpenStorePage()
        {
#if UNITY_IOS && !UNITY_EDITOR
            Done();
            Application.OpenURL("https://apps.apple.com/app/id" + AppStoreId + "?action=write-review");
#else
            OpenStore();
#endif
        }

        // An email to us, with the version and device filled in to help.
        public static void SendFeedback()
        {
            string subject = Uri.EscapeDataString("Shedhead feedback");
            string body = Uri.EscapeDataString("\n\n\n---\n" + BuildInfo.Label + ", " + SystemInfo.deviceModel + ", " + SystemInfo.operatingSystem);
            Application.OpenURL("mailto:" + FeedbackEmail + "?subject=" + subject + "&body=" + body);
        }
    }
}
