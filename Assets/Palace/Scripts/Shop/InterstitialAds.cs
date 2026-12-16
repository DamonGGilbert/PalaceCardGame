using System;
using UnityEngine;

namespace Palace
{
    // An ad network that can show a full-screen ad between matches.
    public interface IInterstitialAdBackend
    {
        bool IsReady { get; }
        void Show(Action closed); // always calls closed (shown, skipped or failed), so the game carries on
    }

    // The ad after a single-player match: after every 2nd finished single-player game, never in a player's first 3 games, never online.
    public static class InterstitialAds
    {
        public const int EveryNthGame = 2;
        public const int FreeGamesFirst = 3;

        private const string CountKey = "palace.ads.spgames";

        private static IInterstitialAdBackend backend;

        public static IInterstitialAdBackend Backend
        {
            get
            {
                // The real ad network (Unity LevelPlay) plugs in here once it's installed and set up.
                if (backend == null)
                    backend = Application.isEditor || Debug.isDebugBuild ? new TestInterstitialBackend() : (IInterstitialAdBackend)new NoInterstitialBackend();
                return backend;
            }
            set => backend = value;
        }

        // Does this build show after-match ads at all? False in release builds until an ad network is set up.
        public static bool Available => !(Backend is NoInterstitialBackend);

        // Single-player games finished so far (counted whether or not ads are on, so the first-3 rule is fair).
        public static int GamesFinished => PlayerPrefs.GetInt(CountKey, 0);

        // Call once when a single-player match (not the guided game) ends.
        public static void SinglePlayerGameFinished()
        {
            PlayerPrefs.SetInt(CountKey, GamesFinished + 1);
            PlayerPrefs.Save();
        }

        // Is an ad due after the match just finished?
        public static bool Due
        {
            get
            {
                int n = GamesFinished;
                return Available && !Shop.HasAdFree && n > FreeGamesFirst && n % EveryNthGame == 0
                       && PlayerPrefs.GetInt(ShownKey, -1) != n; // only once per match, however the results screen is left
            }
        }

        private const string ShownKey = "palace.ads.shownat";

        // Shows the after-match ad if one is due and ready, then carries on (always calls then).
        public static void ShowIfDue(Action then)
        {
            if (!Due || !Backend.IsReady)
            {
                then?.Invoke();
                return;
            }
            PlayerPrefs.SetInt(ShownKey, GamesFinished);
            PlayerPrefs.Save();
            bool done = false;
            Backend.Show(() =>
            {
                if (done) return; // a network calling back twice must not run the next step twice
                done = true;
                then?.Invoke();
            });
        }
    }

    // Release builds before the ad network is set up: no ads.
    public sealed class NoInterstitialBackend : IInterstitialAdBackend
    {
        public bool IsReady => false;
        public void Show(Action closed) => closed?.Invoke();
    }

    // Editor / development builds: the 3-second stand-in "ad", so the flow can be tested.
    public sealed class TestInterstitialBackend : IInterstitialAdBackend
    {
        public bool IsReady => true;
        public void Show(Action closed) => new TestAdBackend().Show(_ => closed?.Invoke());
    }
}
