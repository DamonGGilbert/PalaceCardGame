using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The silly bits: something trundles or waddles across the whole screen (Secrets).
    public static class RunAcross
    {
        // A gaggle of geese, with a golden one at the back.
        public static IEnumerator Geese(RectTransform layer)
        {
            for (int i = 0; i < 7; i++)
            {
                if (layer == null) yield break;
                bool golden = i == 6;
                CoroutineHost.Run(One(layer, CharacterArt.Loose(golden ? "Golden Goose" : "Goose"), golden ? 260f : 150f + 22f * (i % 3),
                    new Vector2(0f, golden ? -300f : -380f + 70f * (i % 3)), 3.4f, 5f, 24f, 9f, Sfx.Honk));
                yield return new WaitForSecondsRealtime(golden ? 0f : i == 5 ? 0.9f : 0.38f);
            }
        }

        // Big Van Stan's van with the enormous wheels, straight over the table.
        public static IEnumerator Van(RectTransform layer) =>
            One(layer, CharacterArt.Loose("Monster Van"), 620f, new Vector2(0f, -20f), 2.6f, 11f, 16f, 3.5f, Sfx.Horn);

        private static IEnumerator One(RectTransform layer, Sprite sprite, float size, Vector2 at, float seconds, float steps, float bounce, float tilt, Sfx sound)
        {
            if (layer == null) yield break;
            var img = UIBuild.Image("Silly", layer, sprite, Color.white, new Vector2(size, size), at + new Vector2(-1300f, 0f));
            img.raycastTarget = false;
            img.transform.SetAsLastSibling();
            var rt = img.rectTransform;
            bool honked = false;
            yield return Tween.Run(seconds, t =>
            {
                if (rt == null) return;
                float step = t * steps * Mathf.PI;
                rt.anchoredPosition = at + new Vector2(Mathf.Lerp(-1300f, 1300f, t), Mathf.Abs(Mathf.Sin(step)) * bounce);
                rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(step) * tilt);
                if (!honked && t > 0.3f) { honked = true; AudioManager.Play(sound, 0.6f); }
            }, t => t);
            if (rt != null) UnityEngine.Object.Destroy(rt.gameObject);
        }
    }
}
