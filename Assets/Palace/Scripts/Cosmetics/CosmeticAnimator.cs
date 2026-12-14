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

        /// <summary>Animate this image with the design, or just watch over the still when it doesn't move.</summary>
        public static void Apply(Image image, object design)
        {
            if (image == null) return;
            var anim = image.GetComponent<CosmeticAnimator>();
            var art = design as IAnimatedArt;
            if (art == null)
            {
                if (anim != null) anim.enabled = false;
                return;
            }
            // Still designs keep a (very cheap) watcher too: if the phone ever throws the drawn picture away, it's
            // drawn again straight away instead of showing as a white box.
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
            if (art.FrameCount <= 1)
            {
                Sprite s = image.sprite;
                if (s == null || s.texture == null) image.sprite = art.Frame(0); // thrown away: draw it again
                return;
            }
            if (image.sprite == null || image.sprite.texture == null) shown = -1; // the same for a moving one
            int frame = UIMotion.Enabled ? (int)((Time.unscaledTime + offset) * art.FramesPerSecond) % art.FrameCount : 0;
            if (frame == shown) return;
            shown = frame;
            image.sprite = art.Frame(frame);
        }
    }
}
