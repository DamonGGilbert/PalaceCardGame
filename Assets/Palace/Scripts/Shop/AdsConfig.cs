using UnityEngine;

namespace Palace
{
    /// <summary>
    /// The LevelPlay app keys and ad unit IDs, all in one place (from the LevelPlay dashboard: Apps for the keys,
    /// Setup > Ad units for the IDs). None of these are secret: they're built into the app anyway.
    /// An empty app key means no ads on that platform yet.
    /// </summary>
    public static class AdsConfig
    {
        // Android (Shedhead, com.shedhead.game)
        public const string AndroidAppKey = "2a03b069d";
        public const string AndroidInterstitial = "656mbq5stdsw10q1"; // "After Match"
        public const string AndroidRewarded = "bs9wnoomy3086ahh";     // "Bonus Coins"

        // iPhone (Shedhead, com.shedhead.game): fill in once the iOS app and its ad units are made
        public const string IosAppKey = "";
        public const string IosInterstitial = "";
        public const string IosRewarded = "";

        private static bool Ios => Application.platform == RuntimePlatform.IPhonePlayer;

        public static string AppKey => Ios ? IosAppKey : AndroidAppKey;
        public static string InterstitialId => Ios ? IosInterstitial : AndroidInterstitial;
        public static string RewardedId => Ios ? IosRewarded : AndroidRewarded;
    }
}
