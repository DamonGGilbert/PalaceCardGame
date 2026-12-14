using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Every picture the game draws in code (card backs, banners, pictures, frames, emojis, effects, the prize wheel).
    /// On some phones the graphics memory is wiped while the game is in the background (an ad, switching apps), and
    /// pictures made in code came back as plain white boxes. Each one keeps a copy of its pixels, so when the game
    /// comes back to the front they're all sent to the graphics chip again. Its own file, named after the class.
    /// </summary>
    public sealed class DrawnTextures : MonoBehaviour
    {
        private static readonly List<Texture2D> all = new List<Texture2D>();
        private static DrawnTextures hook;

        /// <summary>Remember a drawn picture (its pixels must still be readable) so it can be restored.</summary>
        public static Texture2D Track(Texture2D texture)
        {
            if (texture == null) return texture;
            all.Add(texture);
            if (hook == null && Application.isPlaying)
            {
                var go = new GameObject("DrawnTextures");
                DontDestroyOnLoad(go);
                hook = go.AddComponent<DrawnTextures>();
            }
            return texture;
        }

        /// <summary>Send every drawn picture to the graphics chip again (and forget the ones that were thrown away).</summary>
        public static int Restore()
        {
            int restored = 0;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                Texture2D t = all[i];
                if (t == null || !t.isReadable) { all.RemoveAt(i); continue; }
                t.Apply(false, false);
                restored++;
            }
            return restored;
        }

        private bool away;

        private void OnApplicationPause(bool paused)
        {
            if (paused) away = true;
            else if (away) StartCoroutine(RestoreSoon());
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) { if (Application.isMobilePlatform) away = true; }
            else if (away) StartCoroutine(RestoreSoon());
        }

        private IEnumerator RestoreSoon()
        {
            away = false;
            yield return null; // the graphics are back by the next frame
            int n = Restore();
            Debug.Log("[Palace] restored " + n + " drawn pictures after the game came back");
        }
    }
}
