using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Items won from the prize wheel, mystery cards, monthly rewards and seasonal events wait here, and the
    /// Customise screen shows each one in a "You won!" pop-up (a big preview, with burns and wins playing) as soon
    /// as the menu is showing. Items won during a game wait until you're back on the menu.
    /// </summary>
    public static class ItemReveal
    {
        private static readonly Queue<CosmeticItem> pending = new Queue<CosmeticItem>();

        /// <summary>When the last item was won (unscaled time), so the pop-up can wait a moment after the result line.</summary>
        public static float WonAt { get; private set; }

        public static bool HasPending => pending.Count > 0;

        public static void Won(CosmeticItem item)
        {
            if (item == null) return;
            pending.Enqueue(item);
            WonAt = Time.unscaledTime;
        }

        public static CosmeticItem Take() => pending.Count > 0 ? pending.Dequeue() : null;

        public static CosmeticCategory CategoryOf(CosmeticItem item)
        {
            switch (item)
            {
                case TableSkin _: return CosmeticCategory.Table;
                case DeckSkin _: return CosmeticCategory.Deck;
                case BackSkin _: return CosmeticCategory.CardBack;
                case BannerSkin _: return CosmeticCategory.Banner;
                case NameStyle _: return CosmeticCategory.NameStyle;
                case EffectSkin _: return CosmeticCategory.Effects;
                case FontSkin _: return CosmeticCategory.Font;
                case CelebrationSkin _: return CosmeticCategory.Celebration;
                default: return CosmeticCategory.Frame;
            }
        }
    }
}
