using System;
using System.Collections;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// The optional "watch an ad for 100 coins" (twice a day) bonus through Unity LevelPlay (rewarded ad unit "Bonus Coins",
    /// AdsConfig.RewardedId). Added to the persistent LevelPlayAds object once LevelPlay has started, and plugged
    /// into RewardedAds, which pays the coins and keeps the daily limit. The reward only counts once LevelPlay
    /// confirms it (some networks confirm just after the ad closes, so it waits a moment for that).
    /// Its own file, named after the class, so Unity can find the script in built games.
    /// </summary>
    public sealed class RewardedAdManager : MonoBehaviour, IRewardedAdBackend
    {
        private LevelPlayRewardedAd rewardedAd;
        private Action<bool> pendingFinished; // RewardedAds' callback: true = watched to the end, pay the reward
        private bool rewarded;
        private float retryDelay = RetryMin;
        private const float RetryMin = 15f, RetryMax = 300f;

        public bool IsReady => rewardedAd != null && rewardedAd.IsAdReady();

        private void Start()
        {
            if (string.IsNullOrEmpty(AdsConfig.RewardedId)) { Destroy(this); return; }
            rewardedAd = new LevelPlayRewardedAd(AdsConfig.RewardedId);
            rewardedAd.OnAdLoaded += OnAdLoaded;
            rewardedAd.OnAdLoadFailed += OnAdLoadFailed;
            rewardedAd.OnAdDisplayed += OnAdDisplayed;
            rewardedAd.OnAdDisplayFailed += OnAdDisplayFailed;
            rewardedAd.OnAdRewarded += OnAdRewarded;
            rewardedAd.OnAdClosed += OnAdClosed;
            RewardedAds.Backend = this;
            LoadAd(); // keep one ready, so the bonus button works straight away
        }

        private void OnDestroy()
        {
            if (rewardedAd == null) return;
            rewardedAd.OnAdLoaded -= OnAdLoaded;
            rewardedAd.OnAdLoadFailed -= OnAdLoadFailed;
            rewardedAd.OnAdDisplayed -= OnAdDisplayed;
            rewardedAd.OnAdDisplayFailed -= OnAdDisplayFailed;
            rewardedAd.OnAdRewarded -= OnAdRewarded;
            rewardedAd.OnAdClosed -= OnAdClosed;
            rewardedAd.DestroyAd();
            rewardedAd = null;
            if (ReferenceEquals(RewardedAds.Backend, this)) RewardedAds.Backend = new NoAdBackend();
            Finish();
        }

        private void LoadAd()
        {
            if (rewardedAd == null) return;
            Debug.Log("[Ads] Loading rewarded (bonus coins) ad");
            rewardedAd.LoadAd();
        }

        /// <summary>Shows the ad; calls finished(true) only if LevelPlay confirmed the reward.</summary>
        public void Show(Action<bool> finished)
        {
            if (!IsReady)
            {
                finished?.Invoke(false);
                return;
            }
            rewarded = false;
            pendingFinished = finished;
            rewardedAd.ShowAd();
        }

        private void Finish()
        {
            Action<bool> done = pendingFinished;
            pendingFinished = null;
            done?.Invoke(rewarded);
        }

        private void OnAdLoaded(LevelPlayAdInfo info)
        {
            retryDelay = RetryMin;
            Debug.Log("[Ads] Rewarded loaded (" + info.AdNetwork + ")");
        }

        private void OnAdLoadFailed(LevelPlayAdError error)
        {
            Debug.LogWarning("[Ads] Rewarded failed to load: " + error.ErrorCode + " " + error.ErrorMessage + " (retry in " + retryDelay + "s)");
            CancelInvoke(nameof(LoadAd));
            Invoke(nameof(LoadAd), retryDelay);
            retryDelay = Mathf.Min(retryDelay * 2f, RetryMax);
        }

        private void OnAdDisplayed(LevelPlayAdInfo info) => Debug.Log("[Ads] Rewarded shown");

        private void OnAdDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
        {
            Debug.LogWarning("[Ads] Rewarded failed to show: " + error.ErrorCode + " " + error.ErrorMessage);
            rewarded = false;
            Finish();
            LoadAd();
        }

        private void OnAdRewarded(LevelPlayAdInfo info, LevelPlayReward reward)
        {
            Debug.Log("[Ads] Reward confirmed");
            rewarded = true; // paid when the ad closes...
            if (closing) { StopAllCoroutines(); closing = false; Finish(); } // ...or now, if it already has
        }

        private bool closing; // the ad has closed and we're giving a late reward a moment to arrive

        private void OnAdClosed(LevelPlayAdInfo info)
        {
            Debug.Log("[Ads] Rewarded closed");
            if (rewarded) Finish();
            else { closing = true; StartCoroutine(WaitForLateReward()); } // some networks confirm just after closing
            LoadAd();
        }

        private IEnumerator WaitForLateReward()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            closing = false;
            Finish(); // rewarded is still false: closed early, no coins
        }
    }
}
