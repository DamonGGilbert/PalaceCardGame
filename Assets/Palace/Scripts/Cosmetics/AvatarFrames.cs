using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    // How a frame is drawn.
    public enum FramePattern { Solid, Double, Dotted, Dashed, Gradient, Rainbow, Studs, Laurel, Rift, Eyes, Hazard, Bolt, Waves, Hearts, Stars, Checker, Rope, Vinyl, Football, Cog, Tentacle, DragonScales, Gas, Folds, Rails }

    // How a frame moves (most don't).
    public enum FrameAnimation { None, Pulse, Spin, Sparkle, Flicker, Shimmer }

    // An avatar frame: a ring round your picture at the table, seen by everyone (sent online too).
    [System.Serializable]
    public class FrameSkin : CosmeticItem, IDrawnArt
    {
        public FramePattern pattern;
        public FrameAnimation animation;
        public Color colour = Color.white, colour2 = Color.white;
        public bool glow;                 // a soft halo outside the ring (the animated ones)

        private Sprite sprite;
        private bool painting;
        private bool Ready => sprite != null && sprite.texture != null; // the texture can be thrown away (see DrawnTextures)

        // False for "No frame".
        public bool HasRing => !(pattern == FramePattern.Solid && colour.a <= 0f);

        // The ring itself (drawn the first time it's needed). Null for "No frame".
        public Sprite Sprite => !HasRing ? null : Ready ? sprite : sprite = AvatarFrames.Draw(this);

        // The ring if it's drawn; otherwise null and it's painted in the background (for screens showing lots at once).
        public Sprite TrySprite()
        {
            if (!HasRing) return null;
            if (Ready) return sprite;
            if (!painting)
            {
                painting = true;
                ArtPainter.Queue(() => AvatarFrames.Paint(this), px =>
                {
                    painting = false;
                    if (!Ready) sprite = AvatarFrames.Make(this, px ?? AvatarFrames.Paint(this));
                }, true, () => painting = false);
            }
            return null;
        }

        public void ReleaseArt(HashSet<Sprite> inUse)
        {
            if (sprite == null || inUse.Contains(sprite)) return;
            DrawnArt.Destroy(sprite);
            sprite = null;
        }
    }

    // The avatar frames, made in code (no image files): mostly simple coloured rings, plus a few animated premium ones.
    public static class AvatarFrames
    {
        private static List<CosmeticItem> items;

        public static List<CosmeticItem> Items => items ?? (items = Build());

        private static FrameSkin F(string id, string name, int price, FramePattern pattern, Color a, Color b,
            FrameAnimation anim = FrameAnimation.None, bool glow = false)
            => new FrameSkin
            {
                id = id, displayName = name, price = price, pattern = pattern, colour = a, colour2 = b, animation = anim, glow = glow,
                premium = anim != FrameAnimation.None
            };

        // A seasonal event reward: no PREMIUM badge (it's earned, not bought).
        private static FrameSkin Ev(FrameSkin f) { f.premium = false; return f; }

        private static Color C(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);

        private static List<CosmeticItem> Build()
        {
            var list = new List<CosmeticItem>
            {
                F("frame_none", "No frame", 0, FramePattern.Solid, Color.clear, Color.clear),
                // Plain rings (1,000-1,500 coins)
                F("frame_silver", "Silver", 100, FramePattern.Solid, C(0xC9CED6), C(0x8A929E)),
                F("frame_gold", "Gold", 150, FramePattern.Solid, C(0xF3C64B), C(0xB07D18)),
                F("frame_bronze", "Bronze", 100, FramePattern.Solid, C(0xD08A4E), C(0x8A5126)),
                F("frame_ruby", "Ruby", 100, FramePattern.Solid, C(0xE0314B), C(0x8E1428)),
                F("frame_emerald", "Emerald", 100, FramePattern.Solid, C(0x2FBF71), C(0x167044)),
                F("frame_sapphire", "Sapphire", 100, FramePattern.Solid, C(0x3A78E0), C(0x1A3F8E)),
                F("frame_amethyst", "Amethyst", 100, FramePattern.Solid, C(0xA55BE0), C(0x5E2A8E)),
                F("frame_onyx", "Onyx", 100, FramePattern.Solid, C(0x3A3A40), C(0x101012)),
                F("frame_pearl", "Pearl", 125, FramePattern.Solid, C(0xFFF8EE), C(0xD8CFC2)),
                F("frame_rose", "Rose", 100, FramePattern.Solid, C(0xF59AC0), C(0xC2547F)),
                F("frame_teal", "Teal", 100, FramePattern.Solid, C(0x2FC7C0), C(0x137B77)),
                F("frame_amber", "Amber", 100, FramePattern.Solid, C(0xFFAE34), C(0xB86A0A)),
                // Patterns (1,500-2,500 coins)
                F("frame_double_silver", "Double Silver", 150, FramePattern.Double, C(0xDDE2EA), C(0x8A929E)),
                F("frame_double_gold", "Double Gold", 175, FramePattern.Double, C(0xF7D36A), C(0xB07D18)),
                F("frame_gold_dots", "Gold Dots", 150, FramePattern.Dotted, C(0xF3C64B), C(0xB07D18)),
                F("frame_silver_dashes", "Silver Dashes", 150, FramePattern.Dashed, C(0xDDE2EA), C(0x8A929E)),
                F("frame_sunset", "Sunset", 200, FramePattern.Gradient, C(0xFF8A2A), C(0xE8357C)),
                F("frame_ocean", "Ocean", 200, FramePattern.Gradient, C(0x2FD6D0), C(0x2A4FD6)),
                F("frame_forest", "Forest", 200, FramePattern.Gradient, C(0x9BE04A), C(0x157A45)),
                F("frame_royal_studs", "Royal Studs", 250, FramePattern.Studs, C(0xF3C64B), C(0xD8243C)),
                F("frame_laurel", "Laurel", 250, FramePattern.Laurel, C(0xE8C35A), C(0x7FA33A)),
                // Animated (premium, 3,000-6,000 coins)
                F("frame_neon_pulse", "Neon Pulse", 300, FramePattern.Gradient, C(0xFF4FD8), C(0x4FC3FF), FrameAnimation.Pulse, true),
                F("frame_rainbow_spin", "Rainbow Spin", 450, FramePattern.Rainbow, Color.white, Color.white, FrameAnimation.Spin, true),
                F("frame_golden_sparkle", "Golden Sparkle", 500, FramePattern.Double, C(0xFFE07A), C(0xC8911E), FrameAnimation.Sparkle, true),
                F("frame_fire_ring", "Fire Ring", 400, FramePattern.Gradient, C(0xFFD23A), C(0xE8301A), FrameAnimation.Flicker, true),
                F("frame_frost_shimmer", "Frost Shimmer", 600, FramePattern.Dashed, C(0xE6FBFF), C(0x6FC8FF), FrameAnimation.Shimmer, true),
                // The violet set and the all-seeing set
                F("frame_violet_rift", "Violet Dominion", 650, FramePattern.Rift, C(0x1A0830), C(0xB27BFF), FrameAnimation.Pulse, true),
                F("frame_thousand_eyes", "Thousand Eyes", 700, FramePattern.Eyes, C(0x0C0608), C(0xE01E2E), FrameAnimation.Flicker, true),
                // More rings: hearts, stars, chequers, rope and new colours
                F("frame_copper", "Copper", 100, FramePattern.Solid, C(0xE08A5A), C(0x8E4A26)),
                F("frame_mint", "Mint", 100, FramePattern.Solid, C(0x8FF0C0), C(0x3AA87A)),
                F("frame_lilac", "Lilac", 100, FramePattern.Solid, C(0xD6B4FF), C(0x8A64C8)),
                F("frame_coral", "Coral", 100, FramePattern.Solid, C(0xFF8A7A), C(0xC24A3E)),
                F("frame_sweethearts", "Sweethearts", 200, FramePattern.Hearts, C(0xFF5C8A), C(0xFFC2D4)),
                F("frame_gold_hearts", "Golden Hearts", 225, FramePattern.Hearts, C(0xF3C64B), C(0xB07D18)),
                F("frame_starry", "Starry", 200, FramePattern.Stars, C(0xFFE36A), C(0x2A3F8E)),
                F("frame_silver_stars", "Silver Stars", 200, FramePattern.Stars, C(0xEEF2F8), C(0x6A7486)),
                F("frame_chequered", "Chequered Flag", 175, FramePattern.Checker, C(0xF4F4F4), C(0x1A1A1A)),
                F("frame_picnic", "Picnic", 175, FramePattern.Checker, C(0xE0314B), C(0xFFF4EE)),
                F("frame_rope", "Sailor's Rope", 150, FramePattern.Rope, C(0xD9B47A), C(0x7A5426)),
                F("frame_golden_rope", "Golden Rope", 225, FramePattern.Rope, C(0xFFE07A), C(0xA8741A)),
                F("frame_berry", "Berry", 200, FramePattern.Gradient, C(0xC2306A), C(0x6A1FA8)),
                F("frame_lagoon", "Lagoon", 200, FramePattern.Waves, C(0x1F7FA8), C(0xF3C64B)),
                F("frame_caution", "Caution", 175, FramePattern.Hazard, C(0xFFD23A), C(0x1A1A1A)),
                F("frame_storm", "Storm", 225, FramePattern.Bolt, C(0x1E2A4A), C(0x8FD8FF)),
                F("frame_love_pulse", "Love Pulse", 350, FramePattern.Hearts, C(0xFF4D7A), C(0xFFB3C8), FrameAnimation.Pulse, true),
                F("frame_starlight", "Starlight", 400, FramePattern.Stars, C(0xFFF2A8), C(0x6FC8FF), FrameAnimation.Sparkle, true),
                // Seasonal event rewards (earned during the event, never sold)
                Ev(F("frame_event_winter", "Holly Wreath", 1, FramePattern.Laurel, C(0xD7263D), C(0x1E8A3A), FrameAnimation.Sparkle, true)),
                Ev(F("frame_event_newyear", "Countdown", 1, FramePattern.Double, C(0xFFE07A), C(0xC8911E), FrameAnimation.Sparkle, true)),
                Ev(F("frame_event_valentine", "Red Rose", 1, FramePattern.Gradient, C(0xFF4D7A), C(0xB0103A), FrameAnimation.Pulse, true)),
                Ev(F("frame_event_clover", "Four-Leaf", 1, FramePattern.Laurel, C(0xE8C35A), C(0x2FA84F), FrameAnimation.Shimmer, true)),
                Ev(F("frame_event_easter", "Spring Bloom", 1, FramePattern.Dotted, C(0xF4A8C4), C(0x9ED8C4), FrameAnimation.Pulse, true)),
                Ev(F("frame_event_summer", "Sunshine", 1, FramePattern.Gradient, C(0xFFD23A), C(0xFF8A2A), FrameAnimation.Spin, true)),
                Ev(F("frame_event_halloween", "Haunted Eyes", 1, FramePattern.Eyes, C(0x1A0F06), C(0xFF8A1A), FrameAnimation.Flicker, true)),
                Ev(F("frame_event_bonfire", "Ember Ring", 1, FramePattern.Gradient, C(0xFFB347), C(0xD7300F), FrameAnimation.Flicker, true))
            };
            // The Strike range (animated, 11,000 coins), before the seasonal rewards.
            int at = list.FindIndex(x => x.id.StartsWith("frame_event_"));
            var strike = StrikeCollections.All.ConvertAll(set =>
                (CosmeticItem)F(set.FrameId, set.name, set.Price(StrikeCollections.FramePrice), set.framePattern, set.frameA, set.frameB, set.frameAnim, true));
            list.InsertRange(at < 0 ? list.Count : at, strike);
            return list;
        }

        // drawing

        private const int Size = 160;
        public const float Inner = 0.80f, Outer = 0.96f;   // the ring, as fractions of the half-size

        // The ring drawn into a white-on-transparent texture with its own colours.
        public static Sprite Draw(FrameSkin f) => Make(f, Paint(f));

        // The ring's pixels only (no texture), so it can be painted away from the main thread.
        public static Color32[] Paint(FrameSkin f)
        {
            var px = new Color32[Size * Size];
            float half = Size * 0.5f;
            float r0 = half * Inner, r1 = half * Outer;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = x + 0.5f - half, dy = y + 0.5f - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Repeat(Mathf.Atan2(dx, dy) / (Mathf.PI * 2f), 1f); // 0..1 clockwise from the top
                    Color col = Shade(f, r, ang, r0, r1, half, out float alpha);
                    col.a = Mathf.Clamp01(alpha);
                    px[y * Size + x] = col;
                }
            return px;
        }

        public static Sprite Make(FrameSkin f, Color32[] px)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = f.id, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px);
            tex.Apply();
            DrawnTextures.Track(tex); // restored if the phone wipes graphics memory
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Color Shade(FrameSkin f, float r, float ang, float r0, float r1, float half, out float alpha)
        {
            float mid = (r0 + r1) * 0.5f, width = (r1 - r0) * 0.5f;
            float band = Mathf.Clamp01(width + 0.7f - Mathf.Abs(r - mid));            // soft-edged ring
            float t = Mathf.Clamp01((r - r0) / (r1 - r0));                            // 0 inside edge .. 1 outside edge
            Color baseCol = Color.Lerp(f.colour, f.colour2, Mathf.Abs(t - 0.35f) * 1.2f); // a little bevel
            alpha = band;

            switch (f.pattern)
            {
                case FramePattern.Double:
                {
                    float w = width * 0.42f;
                    float a1 = Mathf.Clamp01(w + 0.7f - Mathf.Abs(r - (r0 + w)));
                    float a2 = Mathf.Clamp01(w + 0.7f - Mathf.Abs(r - (r1 - w)));
                    alpha = Mathf.Max(a1, a2);
                    baseCol = a2 > a1 ? f.colour : f.colour2;
                    break;
                }
                case FramePattern.Dotted:
                {
                    const int dots = 18;
                    float seg = ang * dots, frac = seg - Mathf.Floor(seg);
                    float along = (frac - 0.5f) * (2f * Mathf.PI * mid / dots);
                    float d = Mathf.Sqrt(along * along + (r - mid) * (r - mid));
                    alpha = Mathf.Clamp01(width * 1.05f + 0.7f - d);
                    baseCol = Color.Lerp(f.colour, f.colour2, d / (width * 1.3f));
                    break;
                }
                case FramePattern.Dashed:
                {
                    const int dashes = 14;
                    float frac = ang * dashes - Mathf.Floor(ang * dashes);
                    float edge = Mathf.Min(frac, 0.62f - frac) * 2f * Mathf.PI * mid / dashes;
                    alpha = band * Mathf.Clamp01(edge + 0.6f) * (frac < 0.62f ? 1f : 0f);
                    break;
                }
                case FramePattern.Gradient:
                    baseCol = Color.Lerp(f.colour, f.colour2, 0.5f + 0.5f * Mathf.Sin(ang * Mathf.PI * 2f));
                    break;
                case FramePattern.Rainbow:
                    baseCol = Color.HSVToRGB(ang, 0.75f, 1f);
                    break;
                case FramePattern.Studs:
                {
                    const int studs = 8;
                    float seg = ang * studs, frac = seg - Mathf.Floor(seg);
                    float along = (frac - 0.5f) * (2f * Mathf.PI * mid / studs);
                    float d = Mathf.Sqrt(along * along + (r - mid) * (r - mid));
                    float gem = Mathf.Clamp01(width * 1.25f + 0.7f - d);
                    alpha = Mathf.Max(band, gem);
                    if (gem > 0.01f) baseCol = Color.Lerp(baseCol, Color.Lerp(f.colour2, Color.white, 0.25f * (1f - d / (width * 1.25f))), gem);
                    break;
                }
                case FramePattern.Laurel:
                {
                    // Leaves along a thin stem, both sides, leaving a gap at the top.
                    float stem = Mathf.Clamp01(width * 0.25f + 0.6f - Mathf.Abs(r - mid));
                    const int leaves = 22;
                    float seg = ang * leaves, frac = seg - Mathf.Floor(seg);
                    float side = (Mathf.Floor(seg) % 2 == 0) ? 1f : -1f;
                    float lr = mid + side * width * 0.75f;
                    float along = (frac - 0.5f) * (2f * Mathf.PI * mid / leaves);
                    float leaf = Mathf.Clamp01(1.4f - Mathf.Sqrt(along * along / 9f + (r - lr) * (r - lr) / (width * width * 0.45f)) * 1.4f);
                    bool gap = ang < 0.05f || ang > 0.95f;
                    alpha = gap ? 0f : Mathf.Max(stem, leaf);
                    baseCol = leaf > stem ? f.colour2 : f.colour;
                    break;
                }
                case FramePattern.Rift:
                {
                    // A dark band split by a glowing zigzag crack.
                    float tri = Mathf.Abs(Mathf.Repeat(ang * 13f, 1f) - 0.5f) * 2f;       // 0..1..0 along each zig
                    float crackR = mid + (tri - 0.5f) * width * 1.3f;
                    float d = Mathf.Abs(r - crackR);
                    baseCol = Color.Lerp(f.colour * 0.7f, f.colour, t);
                    baseCol = Color.Lerp(baseCol, f.colour2, Mathf.Exp(-d * 0.55f));
                    baseCol = Color.Lerp(baseCol, Color.Lerp(f.colour2, Color.white, 0.7f), Mathf.Clamp01(1.2f - d));
                    break;
                }
                case FramePattern.Eyes:
                {
                    // A dark band with eight watching eyes set into it.
                    const int eyes = 8;
                    float seg = ang * eyes, frac = seg - Mathf.Floor(seg);
                    float along = (frac - 0.5f) * (2f * Mathf.PI * mid / eyes);
                    float radial = r - mid;
                    float ew = width * 1.6f, eh = width * 0.8f;
                    float k = Mathf.Clamp01(1f - (along / ew) * (along / ew));
                    float inside = eh * k - Mathf.Abs(radial);                               // > 0 inside the eye
                    baseCol = Color.Lerp(f.colour, f.colour * 1.8f, t);
                    if (inside > -0.8f && Mathf.Abs(along) < ew)
                    {
                        float iris = Mathf.Sqrt(along * along + radial * radial);
                        Color eye = Color.Lerp(new Color(0.9f, 0.86f, 0.8f), f.colour2, Mathf.Clamp01(1.6f + width * 0.55f - iris));
                        float pupil = Mathf.Sqrt(along * along * 6f + radial * radial);
                        eye = Color.Lerp(eye, Color.black, Mathf.Clamp01(width * 0.35f + 0.6f - pupil));
                        baseCol = Color.Lerp(baseCol, eye, Mathf.Clamp01(inside + 0.5f));
                    }
                    break;
                }
            }

            switch (f.pattern)
            {
                case FramePattern.Hazard:
                {
                    // Warning tape: diagonal stripes of the two colours running round the ring.
                    float stripe = Mathf.Repeat(ang * 24f + t * 0.8f, 1f);
                    baseCol = stripe < 0.5f ? f.colour : f.colour2;
                    float edgeBand = Mathf.Min(t, 1f - t) * (r1 - r0);
                    if (edgeBand < 1.4f) baseCol = Color.Lerp(f.colour2 * 0.6f, baseCol, edgeBand / 1.4f); // a dark rim
                    break;
                }
                case FramePattern.Waves:
                {
                    // Rolling waves: lighter water inside a wavy gold crest, deep sea outside it, and a pearl on each crest.
                    const int waves = 10;
                    float crest = mid + Mathf.Sin(ang * Mathf.PI * 2f * waves) * width * 0.42f;
                    float d = r - crest;
                    baseCol = d < 0f ? Color.Lerp(f.colour * 1.55f, f.colour * 1.15f, t) : Color.Lerp(f.colour * 0.85f, f.colour * 0.6f, t);
                    baseCol = Color.Lerp(baseCol, Color.Lerp(f.colour2, Color.white, 0.3f), Mathf.Exp(-Mathf.Abs(d) * 0.6f) * 0.35f);
                    baseCol = Color.Lerp(baseCol, f.colour2, Mathf.Clamp01(1.3f - Mathf.Abs(d)));
                    float seg = ang * waves + 0.25f, frac = seg - Mathf.Floor(seg) - 0.5f;   // the crests
                    float along = frac * (2f * Mathf.PI * mid / waves);
                    float pearl = Mathf.Sqrt(along * along + (r - (mid + width * 0.42f)) * (r - (mid + width * 0.42f)));
                    baseCol = Color.Lerp(baseCol, new Color(0.96f, 0.95f, 0.9f), Mathf.Clamp01(width * 0.42f + 0.6f - pearl));
                    break;
                }
                case FramePattern.Bolt:
                {
                    // A lightning ring: a dark band with a bright jagged bolt zigzagging round it.
                    float zig = Mathf.Repeat(ang * 9f, 1f);
                    float tri = zig < 0.7f ? zig / 0.7f : (1f - zig) / 0.3f;               // a sharp sawtooth, not a smooth wave
                    float boltR = mid + (tri - 0.5f) * width * 1.4f;
                    float d = Mathf.Abs(r - boltR);
                    baseCol = Color.Lerp(f.colour, f.colour * 1.6f, t);
                    baseCol = Color.Lerp(baseCol, f.colour2, Mathf.Exp(-d * 0.45f));
                    baseCol = Color.Lerp(baseCol, Color.white, Mathf.Clamp01(1.4f - d));
                    break;
                }
                case FramePattern.Hearts:
                case FramePattern.Stars:
                {
                    // A thin ring with little hearts or stars set round it.
                    int count = f.pattern == FramePattern.Hearts ? 10 : 12;
                    float seg = ang * count, frac = seg - Mathf.Floor(seg);
                    float along = (frac - 0.5f) * (2f * Mathf.PI * mid / count);   // pixels along the ring from the shape's centre
                    float radial = r - (mid - 1.5f);                                 // pixels outwards (a touch inside, so the tips aren't clipped)
                    float size = f.pattern == FramePattern.Hearts ? width * 1.0f : width * 1.15f;
                    float shape;
                    if (f.pattern == FramePattern.Hearts)
                    {
                        // The classic heart curve, its point towards the middle of the picture.
                        float hx = along / size, hy = radial / size - 0.1f;          // lobes outwards, point inwards
                        float q = hx * hx + hy * hy - 1f;
                        shape = Mathf.Clamp01((hx * hx * hy * hy * hy - q * q * q) * 6f + 0.5f);
                    }
                    else
                    {
                        // A five-pointed star.
                        float a = Mathf.Atan2(along, radial);
                        float d = Mathf.Sqrt(along * along + radial * radial);
                        float spike = Mathf.Cos(5f * a);
                        float edge = size * (0.55f + 0.4f * Mathf.Max(0f, spike) * Mathf.Max(0f, spike));
                        shape = Mathf.Clamp01(edge - d + 0.7f);
                    }
                    float thin = Mathf.Clamp01(width * 0.35f + 0.6f - Mathf.Abs(radial));
                    alpha = Mathf.Max(thin, shape);
                    baseCol = shape > thin ? Color.Lerp(f.colour, Color.white, 0.2f * Mathf.Clamp01(-radial / size + 0.5f)) : f.colour2;
                    break;
                }
                case FramePattern.Checker:
                {
                    // Two rows of squares, like a chequered flag.
                    int col = Mathf.FloorToInt(ang * 28f);
                    int row = t < 0.5f ? 0 : 1;
                    baseCol = (col + row) % 2 == 0 ? f.colour : f.colour2;
                    break;
                }
                case FramePattern.Vinyl:
                {
                    // A record: fine grooves with two wedges of light across them, and gold notes set round it.
                    float groove = 0.5f + 0.5f * Mathf.Sin(r * 2.6f);
                    float shine = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * Mathf.PI * 2f - 0.7f)), 10f);
                    baseCol = Color.Lerp(f.colour * 0.8f, f.colour * 1.9f, groove * 0.5f);
                    baseCol = Color.Lerp(baseCol, new Color(0.8f, 0.76f, 1f), shine * (0.25f + 0.35f * groove));
                    const int count = 8;
                    float seg = ang * count, frac = seg - Mathf.Floor(seg);
                    var p = new Vector2((frac - 0.5f) * (2f * Mathf.PI * mid / count), r - mid) / (width * 1.35f);
                    float note = MusicArt.Note(p, Mathf.FloorToInt(seg) % 2 + 1) * width * 1.35f;
                    baseCol = Color.Lerp(baseCol, f.colour * 0.5f, Mathf.Clamp01(1.6f - note) * 0.8f);
                    float ink = Mathf.Clamp01(0.5f - note);
                    baseCol = Color.Lerp(baseCol, f.colour2, ink);
                    alpha = Mathf.Max(band, ink);
                    float rim = Mathf.Min(r - r0, r1 - r);
                    if (rim < 1.5f && ink < 0.5f) baseCol = Color.Lerp(f.colour2, baseCol, Mathf.Clamp01(rim / 1.5f));
                    break;
                }
                case FramePattern.Football:
                {
                    // A striped scarf round the ring with footballs set into it.
                    const int count = 8;
                    float stripe = Mathf.Repeat(ang * count * 3f, 1f);
                    float edge = (0.25f - Mathf.Abs(stripe - 0.5f)) * (2f * Mathf.PI * mid / (count * 3f));
                    baseCol = Color.Lerp(f.colour, f.colour2, Mathf.Clamp01(edge + 0.5f)) * (0.78f + 0.3f * Mathf.Sin(t * Mathf.PI));
                    float rim = Mathf.Min(r - r0, r1 - r);
                    baseCol = Color.Lerp(f.colour * 0.45f, baseCol, Mathf.Clamp01(rim / 1.6f));
                    float seg = ang * count + 0.5f, frac = seg - Mathf.Floor(seg), size = width * 1.4f;
                    var p = new Vector2((frac - 0.5f) * (2f * Mathf.PI * mid / count), r - mid);
                    float d = p.magnitude - size;
                    baseCol = Color.Lerp(baseCol, f.colour * 0.3f, Mathf.Clamp01(1.8f - d) * 0.85f);
                    if (d < 1f) baseCol = Color.Lerp(baseCol, FootballArt.SmallBall(p / size, f.colour * 0.3f, size), Mathf.Clamp01(0.5f - d));
                    alpha = Mathf.Max(band, Mathf.Clamp01(1f - d));
                    break;
                }
                case FramePattern.DragonScales:
                {
                    // Two rows of overlapping scales, bright at the tips.
                    const float around = 26f;
                    float edge = ThemeArt.ScaleTile(new Vector2(ang * around, t * 1.7f), out float id), d = Mathf.Abs(r - mid) - (r1 - r0) * 0.5f;
                    baseCol = Color.Lerp(f.colour * 0.75f, f.colour2, 0.15f + 0.45f * (1f - edge) + 0.35f * id);
                    baseCol = Color.Lerp(baseCol, f.colour * 0.25f, Mathf.Clamp01((edge - 0.76f) * 5f));
                    baseCol = Color.Lerp(baseCol, f.colour * 0.2f, Mathf.Clamp01(1.4f + d) * 0.7f);
                    baseCol.a = 1f;
                    break;
                }
                case FramePattern.Folds:
                {
                    // Folded paper: a ring of triangles, each side of a crease catching the light differently.
                    float turn = ang * 20f, x = turn - Mathf.Floor(turn), y = Mathf.Clamp01((r - r0) / (r1 - r0));
                    bool point = Mathf.Abs(x - 0.5f) * 2f < 1f - y; // pointing out, or in
                    float crease = Mathf.Abs(Mathf.Abs(x - 0.5f) * 2f - (1f - y));
                    baseCol = point ? Color.Lerp(f.colour, Color.white, x < 0.5f ? 0.18f : 0f) : Color.Lerp(f.colour2, f.colour, x < 0.5f ? 0.12f : 0.3f);
                    baseCol = Color.Lerp(baseCol, Color.white, Mathf.Clamp01(1f - crease * 9f) * 0.7f);
                    baseCol.a = 1f;
                    break;
                }
                case FramePattern.Rails:
                {
                    // A railway running round: two glowing rails laid over dark sleepers.
                    float tie = Mathf.Abs(Mathf.Repeat(ang * 26f, 1f) - 0.5f), y = Mathf.Abs(r - mid) / width;
                    baseCol = Color.Lerp(f.colour * 0.35f, f.colour, Mathf.Clamp01((0.27f - tie) * 12f));
                    float rail = Mathf.Abs(y - 0.62f);
                    baseCol = Color.Lerp(baseCol, f.colour2 * 0.6f, Mathf.Clamp01(1f - rail * 2.6f) * 0.6f);
                    baseCol = Color.Lerp(baseCol, Color.Lerp(f.colour2, Color.white, 0.35f), Mathf.Clamp01((0.2f - rail) * 9f));
                    baseCol.a = 1f;
                    break;
                }
                case FramePattern.Gas:
                {
                    // Burning gas racing round: white-hot at the head, cooling as it trails away.
                    float head = Mathf.Repeat(ang * 2f + t * 0.12f, 1f), streak = 0.5f + 0.5f * Mathf.Sin(ang * Mathf.PI * 2f * 9f + t * 9f);
                    baseCol = ThemeArt.Gas(Mathf.Lerp(0.95f, 0.36f, Mathf.Pow(head, 1.6f)));
                    baseCol = Color.Lerp(baseCol, baseCol * 0.6f, streak * 0.45f);
                    baseCol.a = 1f;
                    break;
                }
                case FramePattern.Tentacle:
                {
                    // A tentacle wrapped right round: suckers along the outside, a shine along the inside.
                    const int cups = 18;
                    float across = (r - mid) / (width * 0.75f), d = Mathf.Abs(r - mid) - width * 0.75f;
                    alpha = Mathf.Clamp01(0.5f - d);
                    baseCol = Color.Lerp(f.colour * 0.6f, Color.Lerp(f.colour, Color.white, 0.25f), Mathf.Exp(-(across + 0.4f) * (across + 0.4f) * 5f));
                    baseCol = Color.Lerp(baseCol, f.colour2 * 0.88f, Mathf.Clamp01((across - 0.05f) * 6f));
                    float seg = ang * cups, along = (seg - Mathf.Floor(seg) - 0.5f) * (2f * Mathf.PI * mid / cups);
                    float cup = Mathf.Sqrt(along * along + (r - mid - width * 0.36f) * (r - mid - width * 0.36f));
                    baseCol = Color.Lerp(baseCol, f.colour * 0.7f, Mathf.Clamp01(width * 0.36f - cup + 0.5f));
                    baseCol = Color.Lerp(baseCol, Color.Lerp(f.colour2, Color.white, 0.5f), Mathf.Clamp01(width * 0.24f - cup + 0.5f));
                    baseCol = Color.Lerp(baseCol, f.colour * 0.25f, Mathf.Clamp01(1.2f - Mathf.Abs(d + 0.7f)) * 0.8f);
                    baseCol.a = 1f;
                    break;
                }
                case FramePattern.Cog:
                {
                    // A brass cog: teeth round the outside, a bright bevel, and rivets set in the band.
                    const int teeth = 18;
                    float f1 = 1f - Mathf.Abs(Mathf.Repeat(ang * teeth, 1f) - 0.5f) * 2f, rise = Mathf.Clamp01((f1 - 0.36f) / 0.2f);
                    float outer = Mathf.Lerp(r1 - width * 0.1f, r1 + width * 0.75f, rise), d = Mathf.Max(r - outer, r0 - r);
                    alpha = Mathf.Clamp01(0.5f - d);
                    float lit = 0.5f + 0.5f * Mathf.Cos((ang - 0.35f) * Mathf.PI * 2f);
                    baseCol = Color.Lerp(f.colour * 0.55f, f.colour2, lit * 0.8f);
                    baseCol = Color.Lerp(baseCol, f.colour * 0.3f, Mathf.Clamp01(1.4f - Mathf.Abs(d + 0.8f)) * 0.8f);
                    float seg = ang * 9f, along = (seg - Mathf.Floor(seg) - 0.5f) * (2f * Mathf.PI * mid / 9f);
                    float rivet = Mathf.Sqrt(along * along + (r - mid) * (r - mid)) - width * 0.42f;
                    baseCol = Color.Lerp(baseCol, f.colour * 0.3f, Mathf.Clamp01(1.4f - rivet) * 0.8f);
                    baseCol = Color.Lerp(baseCol, Color.Lerp(f.colour2, Color.white, 0.45f), Mathf.Clamp01(0.5f - rivet));
                    baseCol.a = 1f;
                    break;
                }
                case FramePattern.Rope:
                {
                    // A twisted rope: diagonal strands with dark grooves between them.
                    float strand = Mathf.Repeat(ang * 30f + t * 1.1f, 1f);
                    float groove = Mathf.Abs(strand - 0.5f) * 2f;                    // 0 in the middle of a strand, 1 at the groove
                    baseCol = Color.Lerp(f.colour, f.colour2, groove * groove);
                    baseCol = Color.Lerp(baseCol, Color.white, Mathf.Clamp01(0.35f - Mathf.Abs(t - 0.35f)) * 0.6f);
                    break;
                }
            }

            if (f.glow)
            {
                // A soft halo just outside the ring (and a little inside).
                float halo = Mathf.Clamp01(1f - Mathf.Abs(r - mid) / (half * 0.26f));
                halo = halo * halo * 0.55f * Mathf.Clamp01((half - r) / (half * 0.06f)); // gone by the edge of the picture, so it never looks cut off
                if (halo > alpha)
                {
                    Color hc = f.pattern == FramePattern.Rainbow ? Color.HSVToRGB(ang, 0.6f, 1f) : Color.Lerp(f.colour, f.colour2, 0.5f);
                    float blend = alpha / Mathf.Max(0.0001f, halo);
                    baseCol = Color.Lerp(hc, baseCol, blend);
                    alpha = halo;
                }
            }
            return baseCol;
        }
    }
}
