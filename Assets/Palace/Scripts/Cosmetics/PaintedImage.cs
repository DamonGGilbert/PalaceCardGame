using System;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    /// <summary>
    /// Keeps an image hidden until its picture has been painted in the background (see ArtPainter), then shows it
    /// and goes away. Used where lots of drawn pictures appear at once, like the Frame tab in Customise.
    /// Its own file, named after the class, so Unity can find the script in built games.
    /// </summary>
    public sealed class PaintedImage : MonoBehaviour
    {
        private Image image;
        private Func<Sprite> tryGet;

        /// <summary>Show the picture now if it's ready, otherwise as soon as it's painted.</summary>
        public static void Show(Image image, Func<Sprite> tryGet)
        {
            Sprite ready = tryGet();
            if (ready != null)
            {
                image.sprite = ready;
                return;
            }
            image.enabled = false;
            var wait = image.gameObject.AddComponent<PaintedImage>();
            wait.image = image;
            wait.tryGet = tryGet;
        }

        private void Update()
        {
            if (image == null) { Destroy(this); return; }
            Sprite ready = tryGet();
            if (ready == null) return;
            image.sprite = ready;
            image.enabled = true;
            Destroy(this);
        }
    }
}
