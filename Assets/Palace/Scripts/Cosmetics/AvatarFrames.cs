using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    // How a frame moves (most don't).
    public enum FrameAnimation { None, Pulse, Spin, Sparkle, Flicker, Shimmer, Wings, Crown }

    // An avatar frame: a ring round your picture at the table, seen by everyone (sent online too).
    [System.Serializable]
    public class FrameSkin : PictureSkin
    {
        public FrameAnimation animation;
        public bool grand; // more to it than a glow or a shine, so it costs more

        protected override string Folder => "Frames";

        // False for "No frame".
        public bool HasRing => id != "frame_none";

        // The ring itself. Null for "No frame".
        public Sprite Sprite => HasRing ? Picture : null;
    }

    // The avatar frames. Their pictures are drawn in Blender (Art-Source/Blender/frames.py).
    public static class AvatarFrames
    {
        public const float Inner = 0.70f, Outer = 0.84f; // where the ring sits, as fractions of half the picture

        private static List<CosmeticItem> items;

        public static List<CosmeticItem> Items => items ?? (items = Build());

        private static FrameSkin F(string id, string name, int price, FrameAnimation anim = FrameAnimation.None, bool grand = false)
            => new FrameSkin { id = id, displayName = name, price = price, animation = anim, grand = grand, premium = anim != FrameAnimation.None };

        // A seasonal event reward: no PREMIUM badge (it's earned, not bought).
        private static FrameSkin Ev(FrameSkin f) { f.premium = false; return f; }

        private static List<CosmeticItem> Build()
        {
            var list = new List<CosmeticItem>
            {
                F("frame_none", "No frame", 0),
                // Plain rings (1,000-1,500 coins)
                F("frame_silver", "Silver", 100),
                F("frame_gold", "Gold", 150),
                F("frame_bronze", "Bronze", 100),
                F("frame_ruby", "Ruby", 100),
                F("frame_emerald", "Emerald", 100),
                F("frame_sapphire", "Sapphire", 100),
                F("frame_amethyst", "Amethyst", 100),
                F("frame_onyx", "Onyx", 100),
                F("frame_pearl", "Pearl", 125),
                F("frame_rose", "Rose", 100),
                F("frame_teal", "Teal", 100),
                F("frame_amber", "Amber", 100),
                // Patterns (1,500-2,500 coins)
                F("frame_double_silver", "Double Silver", 150),
                F("frame_double_gold", "Double Gold", 175),
                F("frame_gold_dots", "Gold Dots", 150),
                F("frame_silver_dashes", "Silver Dashes", 150),
                F("frame_sunset", "Sunset", 200),
                F("frame_ocean", "Ocean", 200),
                F("frame_forest", "Forest", 200),
                F("frame_royal_studs", "Royal Studs", 250),
                F("frame_laurel", "Laurel", 250),
                // Animated (premium, 3,000-6,000 coins)
                F("frame_neon_pulse", "Neon Pulse", 300, FrameAnimation.Pulse),
                F("frame_rainbow_spin", "Rainbow Spin", 450, FrameAnimation.Spin),
                F("frame_golden_sparkle", "Golden Sparkle", 500, FrameAnimation.Sparkle),
                F("frame_fire_ring", "Fire Ring", 400, FrameAnimation.Flicker),
                F("frame_frost_shimmer", "Frost Shimmer", 600, FrameAnimation.Shimmer),
                // The violet set and the all-seeing set
                F("frame_violet_rift", "Violet Dominion", 650, FrameAnimation.Pulse),
                F("frame_thousand_eyes", "Thousand Eyes", 700, FrameAnimation.Flicker),
                // More rings: hearts, stars, chequers, rope and new colours
                F("frame_copper", "Copper", 100),
                F("frame_mint", "Mint", 100),
                F("frame_lilac", "Lilac", 100),
                F("frame_coral", "Coral", 100),
                F("frame_sweethearts", "Sweethearts", 200),
                F("frame_gold_hearts", "Golden Hearts", 225),
                F("frame_starry", "Starry", 200),
                F("frame_silver_stars", "Silver Stars", 200),
                F("frame_chequered", "Chequered Flag", 175),
                F("frame_picnic", "Picnic", 175),
                F("frame_rope", "Sailor's Rope", 150),
                F("frame_golden_rope", "Golden Rope", 225),
                F("frame_berry", "Berry", 200),
                F("frame_lagoon", "Lagoon", 200),
                F("frame_caution", "Caution", 175),
                F("frame_storm", "Storm", 225),
                F("frame_love_pulse", "Love Pulse", 350, FrameAnimation.Pulse),
                F("frame_starlight", "Starlight", 400, FrameAnimation.Sparkle),
                // Seasonal event rewards (earned during the event, never sold)
                Ev(F("frame_event_winter", "Holly Wreath", 1, FrameAnimation.Sparkle)),
                Ev(F("frame_event_newyear", "Countdown", 1, FrameAnimation.Sparkle)),
                Ev(F("frame_event_valentine", "Red Rose", 1, FrameAnimation.Pulse)),
                Ev(F("frame_event_clover", "Four-Leaf", 1, FrameAnimation.Shimmer)),
                Ev(F("frame_event_easter", "Spring Bloom", 1, FrameAnimation.Pulse)),
                Ev(F("frame_event_summer", "Sunshine", 1, FrameAnimation.Spin, true)),
                Ev(F("frame_event_halloween", "Haunted Eyes", 1, FrameAnimation.Flicker)),
                Ev(F("frame_event_bonfire", "Ember Ring", 1, FrameAnimation.Flicker))
            };
            // The Strike range (animated, 11,000 coins), before the seasonal rewards.
            int at = list.FindIndex(x => x.id.StartsWith("frame_event_"));
            var strike = StrikeCollections.All.ConvertAll(set =>
                (CosmeticItem)F(set.FrameId, set.name, set.Price(StrikeCollections.FramePrice), set.frameAnim, set.grandFrame));
            list.InsertRange(at < 0 ? list.Count : at, strike);
            list.Add(LevelRewards.Earn(F(LevelRewards.Frame, "Aurora Wings", 1, FrameAnimation.Wings)));
            list.Add(LevelRewards.Earn(F(LevelRewards.Crowned, "Crown of Stars", 1, FrameAnimation.Crown)));
            return list;
        }
    }
}
