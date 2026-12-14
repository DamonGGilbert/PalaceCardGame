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

        private Color colour;   // the image's own colour (it's see-through while the first frame is being painted)
        private bool waiting;

        /// <summary>Animate this image with the design, or just watch over the still when it doesn't move.</summary>
        public static void Apply(Image image, object design) => Apply(image, design, false);

        /// <summary>
        /// The same, and background: true leaves the image empty (see-through) until the first frame has been painted
        /// in the background, for screens that show lots at once (Customise). Otherwise it's painted straight away.
        /// </summary>
        public static void Apply(Image image, object design, bool background)
        {
            if (image == null) return;
            var anim = image.GetComponent<CosmeticAnimator>();
            var art = design as IAnimatedArt;
            if (art == null)
            {
                if (anim != null)
                {
                    if (anim.waiting) image.color = anim.colour;
                    anim.enabled = false;
                }
                return;
            }
            // Still designs keep a (very cheap) watcher too: if the phone ever throws the drawn picture away, it's
            // painted again instead of showing as a white box.
            if (anim == null) anim = image.gameObject.AddComponent<CosmeticAnimator>();
            if (!anim.waiting) anim.colour = image.color;
            anim.art = art;
            anim.image = image;
            anim.shown = -1;
            anim.offset = Random.value * 10f; // cards on the table don't all move in step
            anim.enabled = true;
            Sprite first = background ? art.TryFrame(0, true) : art.Frame(0);
            anim.Show(first, 0);
        }

        /// <summary>Puts a painted frame up (null: nothing painted yet, so the image stays see-through, not a white box).</summary>
        private void Show(Sprite sprite, int frame)
        {
            if (sprite == null)
            {
                if (image.sprite == null || image.sprite.texture == null)
                {
                    if (!waiting) colour = image.color;
                    waiting = true;
                    image.sprite = null;
                    image.color = Color.clear;
                }
                return;
            }
            image.sprite = sprite;
            shown = frame;
            if (waiting)
            {
                waiting = false;
                image.color = colour;
            }
        }

        private void Update()
        {
            if (art == null || image == null) return;
            bool lost = image.sprite == null || image.sprite.texture == null; // never painted yet, or thrown away by the phone
            if (art.FrameCount <= 1)
            {
                if (lost) Show(art.TryFrame(0, true), 0);
                return;
            }
            // Off screen (scrolled out of a list): don't paint more frames for it.
            if (!lost && image.canvasRenderer.cull) return;
            int frame = UIMotion.Enabled ? (int)((Time.unscaledTime + offset) * art.FramesPerSecond) % art.FrameCount : 0;
            if (frame == shown && !lost) return;
            // The next frame if it's painted; if not it's painted in the background and the current one stays up meanwhile.
            Show(art.TryFrame(frame, lost), frame);
            if (lost && image.sprite == null) Show(art.TryFrame(0, true), 0);
        }
    }
}
