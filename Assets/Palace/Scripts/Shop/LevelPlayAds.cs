using System.Collections;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Starts Unity LevelPlay (ads) once per launch, on Android and iPhone only:
    ///   1. waits until the player has answered the personalised-ads question (AdConsent),
    ///   2. on iPhone, if they said yes, shows Apple's "Allow tracking?" prompt (IosTracking),
    ///   3. applies their privacy choice, then initialises LevelPlay with the app key from AdsConfig.
    /// If it can't start (no signal, no key), the game carries on with no ads. The game's own ad code
    /// (InterstitialAds, RewardedAds) is plugged into LevelPlay by InterstitialAdManager / RewardedAdManager once it starts.
    /// Its own file, named after the class, so Unity can find the script in built games.
    /// </summary>
    public sealed class LevelPlayAds : MonoBehaviour
    {
        private static LevelPlayAds instance;

        /// <summary>LevelPlay has started and ads can be loaded.</summary>
        public static bool Initialized { get; private set; }

        /// <summary>Can this build show LevelPlay ads? (Android or iPhone, or the editor's mock ads, with an app key set.)</summary>
        public static bool Supported =>
            (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer || Application.isEditor)
            && !string.IsNullOrEmpty(AdsConfig.AppKey);

        /// <summary>Called once at start-up (AppBootstrap). Safe to call again.</summary>
        public static void Begin()
        {
            if (instance != null || !Supported) return;
            var go = new GameObject("LevelPlayAds");
            DontDestroyOnLoad(go); // one per launch, across scenes
            instance = go.AddComponent<LevelPlayAds>();
        }

        /// <summary>Passes the player's choice to LevelPlay. Must run before Init, and again whenever it changes.</summary>
        public static void ApplyPrivacy()
        {
            if (!Supported || !AdConsent.Answered) return;
            bool personalised = AdConsent.Personalised;
            LevelPlayPrivacySettings.SetGDPRConsent(personalised); // UK / EU: consent for personalised ads
            LevelPlayPrivacySettings.SetCCPA(!personalised);       // California: "no" also opts out of data sale
        }

        private IEnumerator Start()
        {
            // The main menu asks on first launch; nothing starts (or is collected) before the player answers.
            if (!AdConsent.Answered) Debug.Log("LevelPlay: waiting for the personalised-ads answer (the \"Ads in Shedhead\" question)");
            while (!AdConsent.Answered) yield return null;

#if UNITY_IOS && !UNITY_EDITOR
            // Apple requires its tracking prompt before any tracking. Only asked if the player wants personalised ads.
            if (AdConsent.Personalised) yield return IosTracking.Request();
#endif
            ApplyPrivacy();
            Debug.Log("LevelPlay: starting (personalised ads: " + (AdConsent.Personalised ? "yes" : "no") + ")");
#if PALACE_ADS_TESTSUITE
            // Test builds only (never release): LevelPlay's Test Suite, to check real ads on a phone network by network.
            LevelPlay.SetMetaData("is_test_suite", "enable");
#endif
            LevelPlay.OnInitSuccess += OnInitSuccess;
            LevelPlay.OnInitFailed += OnInitFailed;
            LevelPlay.Init(AdsConfig.AppKey);
        }

        private void OnInitSuccess(LevelPlayConfiguration config)
        {
            Initialized = true;
            Debug.Log("LevelPlay SDK initialized successfully");
            // The ad units: each keeps an ad loaded and plugs itself into the game's ad code.
            if (GetComponent<InterstitialAdManager>() == null) gameObject.AddComponent<InterstitialAdManager>();
            if (GetComponent<RewardedAdManager>() == null) gameObject.AddComponent<RewardedAdManager>();
#if PALACE_ADS_TESTSUITE
            LevelPlay.LaunchTestSuite(); // test builds only
#endif
        }

        private void OnInitFailed(LevelPlayInitError error)
        {
            // No ads this launch; the game carries on as normal.
            Debug.LogWarning("LevelPlay initialization failed: " + error.ErrorCode + " " + error.ErrorMessage);
        }

        private void OnDestroy()
        {
            LevelPlay.OnInitSuccess -= OnInitSuccess;
            LevelPlay.OnInitFailed -= OnInitFailed;
            if (instance == this) instance = null;
        }
    }
}
