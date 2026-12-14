using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Every cosmetic you gain (the prize wheel, mystery cards, monthly rewards, seasonal events, real-money packs,
    /// and pictures unlocked by levelling up) waits here, and the menu shows each one in a pop-up (a big preview,
    /// with burns and wins playing) that asks "Do you want to equip it?" as soon as the menu is showing. Anything
    /// gained during a game waits until you're back on the menu. (Coin buys in Customise ask straight away.)
    /// </summary>
    public static class ItemReveal
    {
        public struct Entry
        {
            public CosmeticItem Item; // or, with Item null, a profile picture:
            public int Picture;
            public bool Bought;       // paid for (the pop-up says "bought", not "won")
        }

        private static readonly Queue<Entry> pending = new Queue<Entry>();

        /// <summary>When the last item was won (unscaled time), so the pop-up can wait a moment after the result line.</summary>
        public static float WonAt { get; private set; }

        public static bool HasPending => pending.Count > 0;

        public static void Won(CosmeticItem item) => Add(new Entry { Item = item, Picture = -1 }, item != null);

        /// <summary>Bought with real money (a pack): the same pop-up, worded as a purchase.</summary>
        public static void Bought(CosmeticItem item) => Add(new Entry { Item = item, Picture = -1, Bought = true }, item != null);

        /// <summary>A profile picture unlocked by reaching a new level.</summary>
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
