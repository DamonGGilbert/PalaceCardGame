using System;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// The after-match ad through Unity LevelPlay (interstitial ad unit "After Match", AdsConfig.InterstitialId).
    /// Added to the persistent LevelPlayAds object once LevelPlay has started, and plugged into InterstitialAds,
    /// which decides when an ad is due (every 2nd single-player match, never with Remove Ads). Keeps one ad
    /// loaded; if none is ready, or it fails to show, the game simply carries on.
    /// Its own file, named after the class, so Unity can find the script in built games.
    /// </summary>
    public sealed class InterstitialAdManager : MonoBehaviour, IInterstitialAdBackend
    {
        private LevelPlayInterstitialAd interstitialAd;
        private Action pendingClosed;   // the game's next step, run once the ad is closed (or fails)
        private float retryDelay = RetryMin;
        private const float RetryMin = 15f, RetryMax = 300f;

        public bool IsReady => interstitialAd != null && interstitialAd.IsAdReady();

        private void Start()
        {
            if (string.IsNullOrEmpty(AdsConfig.InterstitialId)) { Destroy(this); return; }
            interstitialAd = new LevelPlayInterstitialAd(AdsConfig.InterstitialId);
            interstitialAd.OnAdLoaded += OnAdLoaded;
            interstitialAd.OnAdLoadFailed += OnAdLoadFailed;
            interstitialAd.OnAdDisplayed += OnAdDisplayed;
            interstitialAd.OnAdDisplayFailed += OnAdDisplayFailed;
            interstitialAd.OnAdClosed += OnAdClosed;
            InterstitialAds.Backend = this;
            LoadAd();
        }

        private void OnDestroy()
        {
            if (interstitialAd == null) return;
            interstitialAd.OnAdLoaded -= OnAdLoaded;
            interstitialAd.OnAdLoadFailed -= OnAdLoadFailed;
            interstitialAd.OnAdDisplayed -= OnAdDisplayed;
            interstitialAd.OnAdDisplayFailed -= OnAdDisplayFailed;
            interstitialAd.OnAdClosed -= OnAdClosed;
            interstitialAd.DestroyAd(); // free the native ad
            interstitialAd = null;
            if (ReferenceEquals(InterstitialAds.Backend, this)) InterstitialAds.Backend = new NoInterstitialBackend();
            Finish(); // never leave the game waiting
        }

        private void LoadAd()
        {
            if (interstitialAd == null) return;
            Debug.Log("[Ads] Loading interstitial (after-match) ad");
            interstitialAd.LoadAd();
        }

        /// <summary>Shows the ad if one is ready; always calls closed afterwards (or straight away if not ready).</summary>
        public void Show(Action closed)
        {
            if (!IsReady)
            {
                Debug.Log("[Ads] After-match ad not ready: carrying on without one");
                closed?.Invoke();
                return;
            }
            pendingClosed = closed;
            interstitialAd.ShowAd();
        }

        private void Finish()
        {
            Action next = pendingClosed;
            pendingClosed = null;
            next?.Invoke();
        }

        private void OnAdLoaded(LevelPlayAdInfo info)
        {
            retryDelay = RetryMin;
            Debug.Log("[Ads] Interstitial loaded (" + info.AdNetwork + ")");
        }

        private void OnAdLoadFailed(LevelPlayAdError error)
        {
            // No signal or nothing to show: try again later, waiting a little longer each time.
            Debug.LogWarning("[Ads] Interstitial failed to load: " + error.ErrorCode + " " + error.ErrorMessage + " (retry in " + retryDelay + "s)");
            CancelInvoke(nameof(LoadAd));
            Invoke(nameof(LoadAd), retryDelay);
            retryDelay = Mathf.Min(retryDelay * 2f, RetryMax);
        }

        private void OnAdDisplayed(LevelPlayAdInfo info) => Debug.Log("[Ads] Interstitial shown");

        private void OnAdDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
        {
            Debug.LogWarning("[Ads] Interstitial failed to show: " + error.ErrorCode + " " + error.ErrorMessage);
            Finish();
            LoadAd();
        }

        private void OnAdClosed(LevelPlayAdInfo info)
        {
            Debug.Log("[Ads] Interstitial closed");
            Finish();
            LoadAd(); // ready for the next one
        }
    }
}
