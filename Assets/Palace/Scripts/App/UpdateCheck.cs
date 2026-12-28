using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace Palace
{
    // Tells players when a newer version is in their store. The newest numbers are in a small file on the website (Docs/version.json has the same one):
    // change it only once the new version can really be downloaded. No file, no internet or no build number: nothing is shown.
    public static class UpdateCheck
    {
        [Serializable]
        private sealed class Latest
        {
            public int android, androidOldest, ios, iosOldest; // the newest build number, and the oldest one that may carry on without updating
            public string iosId;                               // the number in the App Store link
        }

        private const string LaterKey = "palace.update.later";
        private static Latest latest;
        private static bool looked, tooOldOnline;

        private static bool Iphone => Application.platform == RuntimePlatform.IPhonePlayer;
        private static int Newest => latest == null ? 0 : Iphone ? latest.ios : latest.android;
        private static int Oldest => latest == null ? 0 : Iphone ? latest.iosOldest : latest.androidOldest;
        private static string Today => DateTime.UtcNow.ToString("yyyyMMdd");
        private static bool HasStore => !Iphone || AppStoreId.Length > 0;

        public static string AppStoreId => RatePrompt.AppStoreId.Length > 0 ? RatePrompt.AppStoreId : latest?.iosId ?? "";

        public static bool Available => BuildInfo.Number > 0 && Newest > BuildInfo.Number && HasStore;
        public static bool Must => Available && Oldest > BuildInfo.Number;

        // Tried to join someone on a newer version.
        public static void TooOldOnline() => tooOldOnline = HasStore;

        // Time to show it? "Later" waits until tomorrow.
        public static bool ShouldTell => tooOldOnline || Must || (Available && PlayerPrefs.GetString(LaterKey, "") != Today);

        public static void Later()
        {
            tooOldOnline = false;
            PlayerPrefs.SetString(LaterKey, Today);
            PlayerPrefs.Save();
        }

        // Once each time the game opens.
        public static IEnumerator Look()
        {
            if (looked) yield break;
            looked = true;
            using (var web = UnityWebRequest.Get(WebPages.Site + "version.json?d=" + Today))
            {
                web.timeout = 10;
                yield return web.SendWebRequest();
                if (web.result == UnityWebRequest.Result.Success) Read(web.downloadHandler.text);
            }
        }

        private static void Read(string json)
        {
            try { latest = JsonUtility.FromJson<Latest>(json); }
            catch (Exception) { latest = null; }
            Debug.Log("[Update] this is build " + BuildInfo.Number + ", the newest is " + Newest + ", the oldest allowed is " + Oldest);
        }

        public static void Test(string json, int build)
        {
            BuildInfo.Number = build;
            tooOldOnline = false;
            PlayerPrefs.DeleteKey(LaterKey);
            Read(json);
        }

        public static void OpenStore()
        {
            if (Iphone) Application.OpenURL("https://apps.apple.com/app/id" + AppStoreId);
            else RatePrompt.OpenPlayStore();
        }
    }
}
