using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // A burn's cartoon picture on its tile in Customise. Only one is drawn per frame, and in the background, so opening the tab doesn't stutter.
    public class BurnStar : MonoBehaviour
    {
        public FxStyle Style;
        private static int lastFrame = -1;

        private void Update()
        {
            if (lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;
            enabled = false;
            AvatarArt.PaintSoon(() => BurnArt.Star(Style), Show);
        }

        private void Show(Sprite sprite)
        {
            if (this == null || sprite == null) return;
            var image = GetComponent<Image>();
            image.sprite = sprite;
            image.color = Style == FxStyle.Confetti ? new Color(1f, 0.35f, 0.4f) : Style == FxStyle.Galaxy ? new Color(0.72f, 0.52f, 1f) : Style == FxStyle.Gale ? new Color(0.78f, 1f, 0.97f) : Color.white;
        }
    }
}
