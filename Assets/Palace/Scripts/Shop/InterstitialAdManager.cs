using System;
using System.Collections;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Palace
{
    // The after-match ad through Unity LevelPlay (interstitial ad unit "After Match", AdsConfig.InterstitialId).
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

        // Shows the ad if one is ready; always calls closed afterwards (or straight away if not ready).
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

        // The game is back on screen but the ad never said it closed (the player left through the ad and came back by the game's icon): carry on, don't wait for ever.
        private void OnApplicationPause(bool paused)
        {
            StopAllCoroutines();
            if (!paused && pendingClosed != null && Application.platform == RuntimePlatform.Android) StartCoroutine(BackWithoutWord());
        }

        private IEnumerator BackWithoutWord()
        {
            yield return new WaitForSecondsRealtime(1.5f); // the usual message normally arrives first
            if (pendingClosed == null) yield break;
            Debug.Log("[Ads] Back in the game with no word from the ad: carrying on");
            Finish();
            LoadAd();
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
