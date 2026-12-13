using System.Runtime.InteropServices;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// The phone's own share sheet ("Send with WhatsApp, Messages..."), used to send the join code to friends.
    /// Android uses a share intent; iPhone uses Plugins/iOS/ShedheadNative.mm. Elsewhere (PC, editor) the text is
    /// copied to the clipboard instead.
    /// </summary>
    public static class NativeShare
    {
        public const string StoreLink = "https://play.google.com/store/apps/details?id=com.shedhead.game";

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void _Shedhead_Share(string text);
#endif

        /// <summary>True when a real share sheet opens; false when the text was copied to the clipboard instead.</summary>
        public static bool Share(string text, string title)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                using (var intent = new AndroidJavaObject("android.content.Intent"))
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    intent.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND"));
                    intent.Call<AndroidJavaObject>("setType", "text/plain");
                    intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), text);
                    using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, title))
                        activity.Call("startActivity", chooser);
                }
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Palace] share failed, copying instead: " + e.Message);
            }
#elif UNITY_IOS && !UNITY_EDITOR
            _Shedhead_Share(text);
            return true;
#endif
            GUIUtility.systemCopyBuffer = text;
            return false;
        }

        /// <summary>Puts text on the phone's clipboard, ready to paste into any message.</summary>
        public static void Copy(string text) => GUIUtility.systemCopyBuffer = text ?? "";

        /// <summary>
        /// A join code from the clipboard: the code on its own, or picked out of a whole pasted invite message
        /// (codes are 6 to 8 capital letters and numbers). Null if there isn't one.
        /// </summary>
        public static string PasteCode()
        {
            string text;
            try { text = GUIUtility.systemCopyBuffer; }
            catch (System.Exception) { return null; }
            if (string.IsNullOrWhiteSpace(text)) return null;
            text = text.Trim();
            if (text.Length <= 8 && System.Text.RegularExpressions.Regex.IsMatch(text, "^[A-Za-z0-9]{4,8}$")) return text.ToUpperInvariant();
            var found = System.Text.RegularExpressions.Regex.Matches(text, @"\b[A-Z0-9]{6,8}\b");
            return found.Count > 0 ? found[found.Count - 1].Value : null; // the invite message ends with the code
        }
    }
}
