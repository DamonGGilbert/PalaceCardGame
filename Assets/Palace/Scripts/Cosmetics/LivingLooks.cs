using System;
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

        // How this item's picture moves, or null if it keeps still.
        public static LivingLook Of(PictureSkin skin)
        {
            if (skin is FrameSkin ring) return ring.animation != FrameAnimation.None ? Ring(ring) : null;
            if (cards == null) ListCards();
            return cards.TryGetValue(skin.id, out var look) ? look : null;
        }

        private static Dictionary<string, LivingLook> cards; // card backs and banners

        // The borders are where the drawn frame ends, so nothing drifts over it or bends it.
        private static LivingLook Back(string id) => cards["cb_" + id] = new LivingLook().Border(0.036f, 0.036f, 0.029f);
        private static LivingLook Banner(string id) => cards["cbn_" + id] = new LivingLook().Border(0.05f, 0.05f, 0.145f);

        private static void Both(string id, Action<LivingLook> move)
        {
            move(Back(id));
            move(Banner(id));
        }

        private static void ListCards()
        {
            cards = new Dictionary<string, LivingLook>();

            Both("anim_gold", l => l.Sheen(0.9f, 4.5f, 0xFFE2A0).Drift(Bit.Twinkle, 3.6f, 0.34f, 0.32f, 0f, 0.05f, 0xFFF3C8, 0xFFD36A, 0.03f, 0f, 1f, true));
            Both("anim_hearts", l => l.Sway(0.016f).Sheen(0.5f, 6f).Drift(Bit.Heart, 4.2f, 0.36f, 0.42f, 0f, 0.3f, 0xFFFFFF, 0xFF8FB6, 0.12f).Behind(0.32f));
            Both("anim_rainbow", l => l.Ripple(0.010f, 9f, 1.2f, 1.6f, -1f, -0.5f).Sheen(0.5f, 5f));
            Both("anim_glitter", l => l.Glow(Beat.Twinkles, 1f, 2.4f, 9f).Sheen(0.8f, 3.4f));
            Both("anim_flames", l => l.Lick(0.012f, 14f, 3.5f).Glow(Beat.Flickers, 0.8f, 1.6f).Drift(Bit.Ember, 6f, 0.17f, 0.36f, 0.1f, 0.9f, 0xFFD060, 0xFF6A1A, 0.2f, 0f, 0.3f, true));
            Both("anim_violet_rift", l => l.Glow(Beat.Spreads, 1f, 2.2f, 16f).Sheen(0.4f, 7f, 0xD9C4FF).Drift(Bit.Mote, 5f, 0.16f, 0.36f, 0f, 0.25f, 0xC79BFF, 0x8A4BFF, 0.2f, 0f, 0.8f, true));
            Both("anim_all_seeing", l => l.Glow(Beat.Breathes, 0.8f, 1.2f).Sway(0.014f));
            Back("anim_chrysalis").Glow(Beat.Breathes, 0.9f, 1.4f).Sway(0.016f).Drift(Bit.Mote, 5f, 0.16f, 0.4f, 0f, 0.2f, 0xE2C2FF, 0xB06BFF, 0.2f, 0f, 0.8f, true);
            Back("anim_galaxy").Turn(0f, 0f, 0.286f, 0.02f).Glow(Beat.Breathes, 0.5f, 1.1f).Drift(Bit.Twinkle, 5f, 0.2f, 0.3f, 0f, 0f, 0xFFFFFF, 0xBFD0FF, 0f, 0f, 1f, true);
            Banner("anim_galaxy").Turn(0f, 0f, 0.43f, 0.02f).Glow(Beat.Breathes, 0.5f, 1.1f).Drift(Bit.Twinkle, 5f, 0.2f, 0.3f, 0f, 0f, 0xFFFFFF, 0xBFD0FF, 0f, 0f, 1f, true);
            Banner("anim_neon").Glow(Beat.Flickers, 0.9f, 1.6f);

            // Event rewards
            Back("event_winter").Glow(Beat.Breathes, 0.8f, 1.3f).Drift(Bit.Snow, 6f, 0.3f, 0.45f, 0.08f, -0.35f, 0xFFFFFF, 0xDDEBFF, 0.2f);
            Back("event_newyear").Glow(Beat.Twinkles, 1f, 3f, 5f);
            Banner("event_newyear").Sheen(0.9f, 5f, 0xFFE9B8).Drift(Bit.Confetti, 5f, 0.26f, 0.5f, 0.05f, -0.45f, 0xFFD75A, 0xFFF2C0, 0.25f, 2.5f);
            Back("event_valentine").Glow(Beat.Flashes, 1f, 1f);
            Back("event_clover").Sheen(0.8f, 5f, 0xFFE9A8).Drift(Bit.Twinkle, 4f, 0.3f, 0.28f, 0f, 0.05f, 0xFFF0B0, 0xFFD24A, 0.04f, 0f, 1f, true);
            Back("event_easter").Drift(Bit.Petal, 4.5f, 0.28f, 0.35f, 0.12f, -0.28f, 0xFFD3E2, 0xFFFFFF, 0.25f, 1.2f);
            Back("event_summer").Ripple(0.006f, 14f, 1.4f, 1f, 0.1f, 0.02f).Sheen(0.4f, 6f);
            Back("event_halloween").Glow(Beat.Flickers, 1f, 1.7f).Drift(Bit.Ember, 6f, 0.14f, 0.25f, 0.05f, 0.5f, 0xFFB24A, 0xFF6A1A, 0.25f, 0f, 0.4f, true);
            Back("event_bonfire").Lick(0.012f, 12f, 3.2f).Glow(Beat.Flickers, 0.8f, 1.6f).Drift(Bit.Ember, 6f, 0.17f, 0.36f, 0.1f, 0.9f, 0xFFD060, 0xFF6A1A, 0.2f, 0f, 0.3f, true);
            Banner("event_bonfire").Glow(Beat.Twinkles, 1f, 5f, 12f).Drift(Bit.Ember, 7f, 0.14f, 0.36f, 0f, -0.5f, 0xFFE9A8, 0xFFB24A, 0.3f, 0f, 0.6f, true);

            Both("level_aurora", l => l.Glow(Beat.Climbs, 0.9f, 1.6f, 8f).Ripple(0.008f, 5f, 0.5f, 0.7f, 0.12f, 0.02f).Drift(Bit.Twinkle, 5f, 0.24f, 0.3f, 0f, 0.04f, 0xE6FBFF, 0xC7A4FF, 0.04f, 0f, 1f, true));

            // The sets
            Both("strike_circuit", l => l.Glow(Beat.Climbs, 1f, 3.2f, 9f));
            Both("strike_inferno", l => l.Lick(0.010f, 14f, 3.6f).Glow(Beat.Flickers, 0.9f, 1.7f).Drift(Bit.Ember, 6f, 0.15f, 0.3f, 0.08f, 0.8f, 0xFFD060, 0xFF5A14, 0.2f, 0f, 0.3f, true));
            Back("strike_carbon").Turn(0f, 0f, 0.264f, 0.35f).Sheen(0.7f, 5f);
            Banner("strike_carbon").Turn(-1.375f, 0f, 0.39f, 0.35f).Turn(1.375f, 0f, 0.39f, 0.35f).Sheen(0.7f, 5f);
            Both("strike_frost", l => l.Sheen(1f, 5f, 0xDFF4FF).Drift(Bit.Snow, 6f, 0.27f, 0.4f, 0.06f, -0.3f, 0xFFFFFF, 0xD8F0FF, 0.2f));
            Both("strike_biohazard", l => l.Glow(Beat.Breathes, 0.8f, 1.6f).Drift(Bit.Bubble, 7f, 0.3f, 0.55f, 0f, 0.6f, 0xD8FF9A, 0x8CFF3A, 0.15f));
            cards["cb_strike_biohazard"].Border(0.127f, 0.27f, 0.23f); // the bubbles stay behind the glass
            cards["cbn_strike_biohazard"].Border(0.72f, 0.27f, 0.23f);
            Both("strike_thunder", l => l.Glow(Beat.Flashes, 1f, 0.32f).Drift(Bit.Rain, 7f, 0.7f, 0.5f, -0.4f, -6f, 0xCFE4FF, 0x8FB8FF, 0f).Behind(0.35f));
            Both("strike_blast", l => l.Glow(Beat.Flickers, 0.9f, 1.9f).Drift(Bit.Ember, 7f, 0.17f, 0.36f, 0.3f, 0.6f, 0xFFE08A, 0xFF7A1A, 0.3f, 0f, 0.3f, true));
            Both("strike_sanctuary", l => l.Sway(0.010f).Drift(Bit.Leaf, 4.5f, 0.27f, 0.32f, -0.15f, -0.3f, 0x9CCB5A, 0xE0C050, 0.3f, 1.5f).Behind(0.45f));
            Both("strike_veil", l => l.Glow(Beat.Breathes, 0.9f, 1.2f).Drift(Bit.Smoke, 1.8f, 0.95f, 0.6f, 0.12f, 0.03f, 0xB79AFF, 0x7A5AD8, 0.02f));
            Both("strike_ronin", l => l.Sheen(0.7f, 6f).Drift(Bit.Petal, 5f, 0.25f, 0.4f, -0.25f, -0.32f, 0xFFC7D6, 0xFFFFFF, 0.25f, 1.4f).Behind(0.6f));
            Both("strike_syrenka", l => l.Ripple(0.005f, 10f, 0.8f, 1f, 0.12f, 0.02f).Sheen(0.8f, 5f, 0xD8F4FF).Drift(Bit.Bubble, 5f, 0.24f, 0.36f, 0f, 0.35f, 0xE6FFFF, 0x9FF0EA, 0.15f).Behind(0.8f));
            Both("strike_frontier", l => l.Sheen(0.8f, 5f, 0xFFE9C0).Drift(Bit.Mote, 6f, 0.14f, 0.4f, 0.18f, 0.02f, 0xFFE2A8, 0xD9A860, 0.2f, 0f, 0.5f));
            Back("strike_encore").Turn(-0.007f, 0.064f, 0.17f, 0.556f).Drift(Bit.Note, 3.6f, 0.4f, 0.32f, 0.1f, 0.25f, 0xFFE9B0, 0xFFFFFF, 0.2f); // thirty-three and a third a minute, like the real thing
            Banner("strike_encore").Sheen(0.6f, 6f).Drift(Bit.Note, 3f, 0.42f, 0.32f, 0.15f, 0.25f, 0xFFE9B0, 0xFFFFFF, 0.2f);
            Back("strike_matchred").Turn(0f, 0.029f, 0.20f, 0.12f).Drift(Bit.Confetti, 5f, 0.22f, 0.36f, 0f, -0.4f, 0xFF5A5A, 0xFFFFFF, 0.25f, 2.5f).Behind(0.5f);
            Banner("strike_matchred").Turn(0f, 0f, 0.36f, 0.12f).Drift(Bit.Confetti, 5f, 0.22f, 0.36f, 0f, -0.4f, 0xFF5A5A, 0xFFFFFF, 0.25f, 2.5f).Behind(0.5f);
            Both("strike_matchblue", l => l.Sway(0.012f).Drift(Bit.Confetti, 5f, 0.22f, 0.36f, 0f, -0.4f, 0x5AA0FF, 0xFFD24A, 0.25f, 2.5f).Behind(0.26f));
            Both("strike_matchwhite", l => l.Sheen(1f, 4.5f).Drift(Bit.Confetti, 5f, 0.22f, 0.36f, 0f, -0.4f, 0xFFFFFF, 0xFFD24A, 0.25f, 2.5f).Behind(0.5f));
            Both("strike_sunset", l => l.Glow(Beat.Climbs, 0.9f, 2.4f, 12f));
            Both("strike_vapor", l => l.Sheen(0.8f, 5f).Sway(0.012f).Glow(Beat.Breathes, 0.7f, 1.5f).Drift(Bit.Twinkle, 4f, 0.28f, 0.3f, 0f, 0.05f, 0xFFFFFF, 0xFFC8F4, 0.04f, 0f, 1f, true));
            Back("strike_clan").Turn(0f, 0f, 0.235f, -0.03f).Sheen(0.6f, 6f, 0xFFE0A0).Drift(Bit.Petal, 5f, 0.23f, 0.3f, -0.15f, -0.25f, 0xFFC0CC, 0xFFFFFF, 0.2f, 1.2f);
            Banner("strike_clan").Turn(0f, 0f, 0.38f, -0.03f).Sheen(0.6f, 6f, 0xFFE0A0).Drift(Bit.Petal, 5f, 0.23f, 0.3f, -0.15f, -0.25f, 0xFFC0CC, 0xFFFFFF, 0.2f, 1.2f);
            Both("strike_magic", l => l.Sheen(0.5f, 6f).Drift(Bit.Star, 5f, 0.25f, 0.3f, 0f, 0.35f, 0xFFE08A, 0xFFFFFF, 0.2f, 0.8f, 0.6f, true));
            // 22 teeth driving 14, so the small wheels go round faster, and the other way.
            Back("strike_cog").Turn(0f, 0f, 0.214f, 0.05f).Turn(0.179f, 0.314f, 0.129f, -0.05f * 22f / 14f).Turn(-0.179f, -0.314f, 0.129f, -0.05f * 22f / 14f).Sheen(0.6f, 6f, 0xFFD9A8);
            Banner("strike_cog").Turn(0f, 0f, 0.40f, 0.05f).Turn(-0.81f, -0.03f, 0.30f, -0.05f * 22f / 14f).Turn(0.81f, 0.03f, 0.30f, -0.05f * 22f / 14f).Sheen(0.6f, 6f, 0xFFD9A8);
            Back("strike_rain").Turn(0f, 0.043f, 0.25f, 0.04f).Turn(0.161f, -0.321f, 0.124f, -0.05f).Turn(-0.179f, -0.321f, 0.120f, 0.06f).Drift(Bit.Rain, 7f, 0.7f, 0.5f, -0.3f, -6f, 0xE6F4FF, 0xB8D8F4, 0f);
            Banner("strike_rain").Turn(0f, 0f, 0.42f, 0.04f).Turn(-1.31f, 0f, 0.42f, -0.05f).Turn(1.31f, 0f, 0.42f, -0.05f).Drift(Bit.Rain, 7f, 0.7f, 0.5f, -0.3f, -6f, 0xE6F4FF, 0xB8D8F4, 0f);
            Both("strike_vein", l => l.Glow(Beat.Spreads, 1f, 1.8f, 14f).Drift(Bit.Mote, 5f, 0.15f, 0.4f, 0f, 0.2f, 0xA8DCFF, 0x4AA0FF, 0.2f, 0f, 0.8f, true));
            Back("strike_kraken").Ripple(0.007f, 7f, 0.5f, 0.9f, 0.22f, 0.4f).Turn(0.179f, 0.307f, 0.115f, 0.03f);
            Banner("strike_kraken").Ripple(0.007f, 7f, 0.5f, 0.9f, 0.27f, 0.4f).Turn(-1.36f, 0.03f, 0.333f, 0.03f);
            Back("strike_candy").Turn(0f, 0.143f, 0.236f, 0.05f).Drift(Bit.Confetti, 6f, 0.17f, 0.4f, 0f, -0.3f, 0xFF7AC0, 0x6AD8E0, 0.2f, 2f);
            Banner("strike_candy").Turn(0f, 0f, 0.38f, 0.05f).Turn(-1.25f, 0f, 0.38f, -0.05f).Turn(1.25f, 0f, 0.38f, -0.05f).Drift(Bit.Confetti, 6f, 0.17f, 0.4f, 0f, -0.3f, 0xFF7AC0, 0x6AD8E0, 0.2f, 2f);
            Both("strike_pharaoh", l => l.Sheen(1f, 4.5f, 0xFFE6A0).Drift(Bit.Mote, 6f, 0.14f, 0.45f, 0.35f, 0.05f, 0xFFE08A, 0xD9A441, 0.2f, 0f, 0.6f, true));
            Both("strike_dragon", l => l.Ripple(0.007f, 6f, 0.5f, 1f, 0.1f, 0.3f).Sheen(0.9f, 5f, 0xD8FFE0).Drift(Bit.Mote, 5f, 0.15f, 0.36f, 0f, 0.2f, 0x9CFFC0, 0x3ADB86, 0.2f, 0f, 0.8f, true));
            Back("strike_hole").Turn(0f, 0f, 0.286f, 0.06f).Glow(Beat.Breathes, 0.8f, 1.4f).Drift(Bit.Mote, 6f, 0.13f, 0.4f, 0.25f, 0.05f, 0xFFD9A0, 0xFF9A4A, 0.1f, 0f, 0.8f, true);
            Banner("strike_hole").Glow(Beat.Breathes, 0.8f, 1.4f).Drift(Bit.Mote, 6f, 0.13f, 0.4f, 0.3f, 0f, 0xFFD9A0, 0xFF9A4A, 0.1f, 0f, 0.8f, true);
            Both("strike_paper", l => l.Sway(0.014f).Drift(Bit.Petal, 4.5f, 0.25f, 0.32f, 0.15f, -0.22f, 0xFFFFFF, 0xFFC2D6, 0.25f, 1.2f).Behind(0.5f));
            Both("strike_train", l => l.Glow(Beat.Flickers, 0.6f, 1.2f).Drift(Bit.Smoke, 1.8f, 0.95f, 0.6f, 0.18f, 0.12f, 0xBFFFE8, 0x5AC8A8, 0.02f));
        }
    }
}
