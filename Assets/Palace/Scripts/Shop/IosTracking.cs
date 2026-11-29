#if UNITY_IOS && !UNITY_EDITOR
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Apple's App Tracking Transparency prompt ("Allow Shedhead to track your activity...?"), shown once before
    /// LevelPlay starts, and only if the player chose personalised ads. The native side is
    /// Assets/Plugins/iOS/ATTRequester.mm; the sentence Apple shows is added by Editor/PalaceIosPlist.cs.
    /// </summary>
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

        /// <summary>Asks, if the player hasn't answered before (returning players aren't asked again).</summary>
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
