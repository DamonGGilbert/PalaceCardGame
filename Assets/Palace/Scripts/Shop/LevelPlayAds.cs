using Unity.Services.LevelPlay;
using UnityEngine;

namespace Palace
{
    // Starts LevelPlay once per launch, on phones only, and never for anyone who bought Remove Ads.
    public sealed class LevelPlayAds : MonoBehaviour
    {
        private static LevelPlayAds instance;

        // LevelPlay has started and ads can be loaded.
        public static bool Initialized { get; private set; }

        // Can this build show LevelPlay ads? (Android or iPhone, or the editor's mock ads, with an app key set.)
        public static bool Supported =>
            (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer || Application.isEditor)
            && !string.IsNullOrEmpty(AdsConfig.AppKey);

        // Called once at start-up (AppBootstrap). Safe to call again.
        public static void Begin()
        {
            if (instance != null || !Supported || Shop.HasAdFree) return;
            var go = new GameObject("LevelPlayAds");
            DontDestroyOnLoad(go); // one per launch, across scenes
            instance = go.AddComponent<LevelPlayAds>();
        }

        // No for everybody: ads aren't picked using anything about the player, and the advertising ID isn't read.
        private static void StayPrivate()
        {
            LevelPlay.SetMetaData("is_deviceid_optout", "true");
            LevelPlayPrivacySettings.SetGDPRConsent(false); // UK / EU: no consent to personalised ads
            LevelPlayPrivacySettings.SetCCPA(true);         // California: don't sell or share
        }

        private void Start()
        {
            StayPrivate(); // must come before Init
            Debug.Log("LevelPlay: starting (no personalised ads, no advertising ID)");
#if PALACE_ADS_TESTSUITE
            // Test builds only: LevelPlay's Test Suite, to check real ads network by network.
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
