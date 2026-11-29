using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    /// <summary>
    /// Plays an animated card back or banner by stepping its image through the design's frames (each frame is
    /// drawn the first time it's shown, so the cost is spread out). Respects Settings > Animations (Off = still).
    /// Its own file, named after the class, so Unity can find the script in built games.
    /// </summary>
    public sealed class CosmeticAnimator : MonoBehaviour
    {
        private IAnimatedArt art;
        private Image image;
        private int shown = -1;
        private float offset;

        /// <summary>Animate this image with the design, or stop (and show the still) when it doesn't move.</summary>
        public static void Apply(Image image, object design)
        {
            if (image == null) return;
            var anim = image.GetComponent<CosmeticAnimator>();
            var art = design as IAnimatedArt;
            if (art == null || art.FrameCount <= 1)
            {
                if (anim != null) anim.enabled = false;
                return;
            }
            if (anim == null) anim = image.gameObject.AddComponent<CosmeticAnimator>();
            anim.art = art;
            anim.image = image;
            anim.shown = -1;
            anim.offset = Random.value * 10f; // cards on the table don't all move in step
            anim.enabled = true;
        }

        private void Update()
        {
            if (art == null || image == null) return;
            int frame = UIMotion.Enabled ? (int)((Time.unscaledTime + offset) * art.FramesPerSecond) % art.FrameCount : 0;
            if (frame == shown) return;
            shown = frame;
            image.sprite = art.Frame(frame);
        }
    }
}
