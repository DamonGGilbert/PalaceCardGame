using System;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Keeps an image hidden until its picture has been painted in the background (see ArtPainter), then shows it and goes away.
    public sealed class PaintedImage : MonoBehaviour
    {
        private Image image;
        private Func<Sprite> tryGet;

        // Show the picture now if it's ready, otherwise as soon as it's painted.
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
