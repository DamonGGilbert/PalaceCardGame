using System;
using System.Collections;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Palace
{
    // The optional "watch an ad for 100 coins" (twice a day) bonus through Unity LevelPlay (rewarded ad unit "Bonus Coins", AdsConfig.RewardedId).
    public sealed class RewardedAdManager : MonoBehaviour, IRewardedAdBackend
    {
        private LevelPlayRewardedAd rewardedAd;
        private Action<bool> pendingFinished; // RewardedAds' callback: true = watched to the end, pay the reward
        private bool rewarded;
        private bool showing;          // our ad is on screen (a reward event at any other time is ignored)
        private DateTime shownAt, closedAt;
        private bool hasClosed;
        // Rewarded ads pay out at the end of a 15-30 second advert; a "reward" for an ad closed sooner than this was not watched.
        private const double MinWatchSeconds = 10;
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

        // Shows the ad; calls finished(true) only if LevelPlay confirmed the reward for this ad and it stayed on screen long enough to have been.
        public void Show(Action<bool> finished)
        {
            RewardedAds.LastClosedEarly = false;
            if (!IsReady || (showing && (DateTime.UtcNow - shownAt).TotalMinutes < 3)) // (a stuck ad never blocks the button for good)
            {
                finished?.Invoke(false);
                return;
            }
            StopAllCoroutines();
            closing = false;
            rewarded = false;
            hasClosed = false;
            showing = true;
            shownAt = DateTime.UtcNow;
            pendingFinished = finished;
            rewardedAd.ShowAd();
        }

        private void Finish()
        {
            Action<bool> done = pendingFinished;
            pendingFinished = null;
            showing = false;
            if (done == null) return;
            double watched = ((hasClosed ? closedAt : DateTime.UtcNow) - shownAt).TotalSeconds;
            bool earned = rewarded && watched >= MinWatchSeconds;
            if (rewarded && !earned) Debug.LogWarning("[Ads] Reward reported after only " + watched.ToString("0.0") + "s: not paid");
            RewardedAds.LastClosedEarly = hasClosed && !earned;
            Debug.Log("[Ads] Rewarded finished: watched " + watched.ToString("0.0") + "s, reward " + (earned ? "paid" : "not paid"));
            done.Invoke(earned);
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

        private void OnAdDisplayed(LevelPlayAdInfo info)
        {
            Debug.Log("[Ads] Rewarded shown");
            if (showing) shownAt = DateTime.UtcNow; // count from when the advert actually appeared
        }

        private void OnAdDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
        {
            Debug.LogWarning("[Ads] Rewarded failed to show: " + error.ErrorCode + " " + error.ErrorMessage);
            rewarded = false;
            Finish();
            LoadAd();
        }

        private void OnAdRewarded(LevelPlayAdInfo info, LevelPlayReward reward)
        {
            if (!showing)
            {
                Debug.LogWarning("[Ads] Reward reported with no bonus ad on screen: ignored");
                return;
            }
            Debug.Log("[Ads] Reward confirmed");
            rewarded = true; // paid when the ad closes...
            if (closing) { StopAllCoroutines(); closing = false; Finish(); } // ...or now, if it already has
        }

        private bool closing; // the ad has closed and we're giving a late reward a moment to arrive

        // The game is back on screen but the ad never said it closed (the player left through the ad and came back by the game's icon): settle up and carry on.
        private void OnApplicationPause(bool paused)
        {
            if (back != null) StopCoroutine(back);
            back = null;
            if (!paused && showing && !hasClosed && Application.platform == RuntimePlatform.Android) back = StartCoroutine(BackWithoutWord());
        }

        private Coroutine back;

        private IEnumerator BackWithoutWord()
        {
            yield return new WaitForSecondsRealtime(2.5f); // the usual message normally arrives first
            back = null;
            if (!showing || hasClosed) yield break;
            Debug.Log("[Ads] Back in the game with no word from the bonus ad: carrying on");
            hasClosed = true;
            closedAt = DateTime.UtcNow;
            Finish(); // pays only if the reward was confirmed
            LoadAd();
        }

        private void OnAdClosed(LevelPlayAdInfo info)
        {
            Debug.Log("[Ads] Rewarded closed");
            if (showing && !hasClosed)
            {
                hasClosed = true;
                closedAt = DateTime.UtcNow;
                if (rewarded) Finish();
                else { closing = true; StartCoroutine(WaitForLateReward()); } // some networks confirm just after closing
            }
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
