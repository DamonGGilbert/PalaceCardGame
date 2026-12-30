using System.Collections.Generic;
using System.Linq;
using static Palace.LivingLook;

namespace Palace
{
    // How each moving picture in the shop moves. Anything not listed keeps still.
    public static class LivingLooks
    {
        private static readonly string[] Fires = { "frame_fire_ring", "frame_strike_inferno", "frame_event_bonfire" };

        // True for rings that throw off embers.
        public static bool Burning(string id) => Fires.Contains(id);

        private static readonly Dictionary<FrameAnimation, LivingLook> rings = new Dictionary<FrameAnimation, LivingLook>
        {
            { FrameAnimation.Pulse, new LivingLook().Round().Sheen(0.5f, 7f).Glow(Beat.Breathes, 0.9f, 3.0f) },
            { FrameAnimation.Flicker, new LivingLook().Round().Sheen(0.4f, 7f).Glow(Beat.Flickers, 1.0f, 3.4f) },
            { FrameAnimation.Spin, new LivingLook().Round().Sheen(0.6f, 6f).Glow(Beat.Breathes, 0.5f, 2.0f).Turn(0f, 0f, 0.8f, 0.09f) },
            { FrameAnimation.Sparkle, new LivingLook().Round().Sheen(0.6f, 5f).Glow(Beat.Breathes, 0.6f, 1.8f) },
            { FrameAnimation.Shimmer, new LivingLook().Round().Sheen(0.8f, 3.4f).Glow(Beat.Breathes, 0.5f, 2.2f) },
            { FrameAnimation.Wings, new LivingLook().Round().Sheen(0.8f, 5f).Glow(Beat.Breathes, 0.7f, 1.6f) },
            { FrameAnimation.Crown, new LivingLook().Round().Sheen(0.9f, 4f).Glow(Beat.Breathes, 0.7f, 1.6f) }
        };

        // Rings with a movement of their own.
        private static readonly Dictionary<string, LivingLook> special = new Dictionary<string, LivingLook>
        {
            ["frame_fire_ring"] = new LivingLook().Glow(Beat.Flickers, 1.1f, 4.0f).Lick(0.007f, 30f, 6f),
            ["frame_strike_inferno"] = new LivingLook().Round().Sheen(0.4f, 7f).Glow(Beat.Flickers, 1.1f, 4.0f).Lick(0.007f, 30f, 6f),
            ["frame_event_bonfire"] = new LivingLook().Glow(Beat.Flickers, 1.1f, 4.0f).Lick(0.007f, 30f, 6f),
            ["frame_strike_thunder"] = new LivingLook().Round().Sheen(0.5f, 7f).Glow(Beat.Flashes, 1.2f, 0.34f),
            ["frame_strike_circuit"] = new LivingLook().Round().Sheen(0.5f, 7f).Glow(Beat.Climbs, 1.0f, 3.4f, 7f),
            ["frame_thousand_eyes"] = new LivingLook().Glow(Beat.Twinkles, 1.0f, 2.2f, 6f),
            ["frame_event_halloween"] = new LivingLook().Glow(Beat.Twinkles, 1.0f, 2.6f, 5f),
            ["frame_event_newyear"] = new LivingLook().Round().Sheen(1.0f, 5f).Glow(Beat.Twinkles, 1.0f, 3.4f, 9f)
        };

        public static LivingLook Ring(FrameSkin skin) => special.TryGetValue(skin.id, out var look) ? look : rings[skin.animation];
    }
}
