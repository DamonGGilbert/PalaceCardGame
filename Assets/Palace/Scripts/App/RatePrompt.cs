using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// "Enjoying Shedhead?" — asked on the main menu after a game, once the player has played a few games and won a
    /// couple. Yes leads to the store's rating (Apple's own rating box on iPhone, the Play Store page on Android);
    /// no offers to send feedback by email instead, so unhappy players tell us rather than the store.
    /// Asked at most three times, well apart, and never again once they've rated or said "Don't ask again".
    /// </summary>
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

        /// <summary>Whether to ask now (call on the main menu after a game).</summary>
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

        /// <summary>The question was shown (counts towards the three).</summary>
        public static void Asked()
        {
            PlayerPrefs.SetInt(AsksKey, Asks + 1);
            PlayerPrefs.SetString(LastKey, DateTime.UtcNow.ToString("o"));
            PlayerPrefs.Save();
        }

        /// <summary>Rated, or "Don't ask again": never ask again.</summary>
        public static void Done()
        {
            PlayerPrefs.SetInt(DoneKey, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Opens the rating: Apple's box on iPhone, the store page on Android, the web page elsewhere.</summary>
        public static void OpenStore()
        {
            Done();
#if UNITY_IOS && !UNITY_EDITOR
            _Shedhead_RequestReview();
#elif UNITY_ANDROID && !UNITY_EDITOR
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

        /// <summary>Shedhead's App Store id (the number in its App Store link), once the iPhone version is listed.</summary>
        public const string AppStoreId = "";

        /// <summary>Whether Settings can show "Rate Shedhead" (on iPhone that needs the App Store id).</summary>
        public static bool CanOpenStorePage => Application.platform != RuntimePlatform.IPhonePlayer || AppStoreId.Length > 0;

        /// <summary>The Settings button: always opens the store page to write a review (Apple's box may not appear when asked
        /// for by a button, so iPhone goes to the App Store page instead).</summary>
        public static void OpenStorePage()
        {
#if UNITY_IOS && !UNITY_EDITOR
            Done();
            Application.OpenURL("https://apps.apple.com/app/id" + AppStoreId + "?action=write-review");
#else
            OpenStore();
#endif
        }

        /// <summary>An email to us, with the version and device filled in to help.</summary>
        public static void SendFeedback()
        {
            string subject = Uri.EscapeDataString("Shedhead feedback");
            string body = Uri.EscapeDataString("\n\n\n---\nVersion " + Application.version + ", " + SystemInfo.deviceModel + ", " + SystemInfo.operatingSystem);
            Application.OpenURL("mailto:" + FeedbackEmail + "?subject=" + subject + "&body=" + body);
        }
    }
}
