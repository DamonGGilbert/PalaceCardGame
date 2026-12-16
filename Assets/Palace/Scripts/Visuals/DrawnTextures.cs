using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    // Every picture the game draws in code (card backs, banners, pictures, frames, emojis, effects, the prize wheel).
    public sealed class DrawnTextures : MonoBehaviour
    {
        private static readonly List<Texture2D> all = new List<Texture2D>();
        private static DrawnTextures hook;

        // Remember a drawn picture (its pixels must still be readable) so it can be restored.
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

        // Send every drawn picture to the graphics chip again (and forget the ones that were thrown away).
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
