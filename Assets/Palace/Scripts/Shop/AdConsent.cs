using System;
using UnityEngine;

namespace Palace
{
    // The player's choice about personalised ads: asked once on first launch (main menu) and changeable any time in Settings.
    public static class AdConsent
    {
        private const string Key = "palace.ads.personalised"; // -1 = not asked yet, 0 = no, 1 = yes

        public static event Action Changed;

        public static bool Answered => PlayerPrefs.GetInt(Key, -1) >= 0;
        public static bool Personalised => PlayerPrefs.GetInt(Key, -1) == 1;

        // Should the main menu ask? Only where this build can show ads, and only once.
        public static bool NeedsAsking => (!Answered && LevelPlayAds.Supported) || TestAsk;

        // Testing only (-palace-firstrun): ask even where this build can't show ads.
        public static bool TestAsk;

        public static void Set(bool personalised)
        {
            TestAsk = false;
            PlayerPrefs.SetInt(Key, personalised ? 1 : 0);
            PlayerPrefs.Save();
            LevelPlayAds.ApplyPrivacy(); // takes effect for the next ads (before start-up it's applied then)
            Changed?.Invoke();
        }
    }
}
