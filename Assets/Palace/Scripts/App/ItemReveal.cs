using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    // Every cosmetic you gain (the prize wheel, mystery cards, monthly rewards, seasonal events, real-money packs, and pictures unlocked by levelling.
    public static class ItemReveal
    {
        public struct Entry
        {
            public CosmeticItem Item; // or, with Item null, a profile picture:
            public int Picture;
            public bool Bought;       // paid for (the pop-up says "bought", not "won")
        }

        private static readonly Queue<Entry> pending = new Queue<Entry>();

        // When the last item was won (unscaled time), so the pop-up can wait a moment after the result line.
        public static float WonAt { get; private set; }

        public static bool HasPending => pending.Count > 0;

        public static void Won(CosmeticItem item) => Add(new Entry { Item = item, Picture = -1 }, item != null);

        // Show an item already won again, straight away (tapped on its prize card).
        public static Transform Over { get; private set; } // the screen it opens on top of
        public static void Show(CosmeticItem item, Transform over)
        {
            Over = over;
            Won(item);
            WonAt = -10f;
        }

        // Bought with real money (a pack): the same pop-up, worded as a purchase.
        public static void Bought(CosmeticItem item) => Add(new Entry { Item = item, Picture = -1, Bought = true }, item != null);

        // A profile picture unlocked by reaching a new level.
        public static void NewPicture(int index) => Add(new Entry { Picture = index }, index >= 0);

        private static void Add(Entry entry, bool valid)
        {
            if (!valid) return;
            pending.Enqueue(entry);
            WonAt = Time.unscaledTime;
        }

        public static Entry? Take() => pending.Count > 0 ? pending.Dequeue() : (Entry?)null;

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
