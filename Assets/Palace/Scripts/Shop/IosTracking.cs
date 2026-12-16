#if UNITY_IOS && !UNITY_EDITOR
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Palace
{
    // Apple's App Tracking Transparency prompt ("Allow Shedhead to track your activity...?"), shown once before LevelPlay starts.
    public static class IosTracking
    {
        private delegate void Callback(int status);

        [DllImport("__Internal")] private static extern int _ATT_GetStatus();
        [DllImport("__Internal")] private static extern void _ATT_RequestPermission(Callback callback);

        private const int NotDetermined = 0;
        private static bool done;

        [AOT.MonoPInvokeCallback(typeof(Callback))]
        private static void OnAnswered(int status)
        {
            Debug.Log("ATT: the player answered (status " + status + ")");
            done = true;
        }

        // Asks, if the player hasn't answered before (returning players aren't asked again).
        public static IEnumerator Request()
        {
            if (_ATT_GetStatus() != NotDetermined) yield break;
            done = false;
            _ATT_RequestPermission(OnAnswered);
            yield return new WaitUntil(() => done);
        }
    }
}
#endif
