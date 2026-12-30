using UnityEngine;

namespace Palace
{
    // How a cosmetic's picture moves: what the light, the glow and the little things drifting past do (see LivingPicture.shader).
    public sealed class LivingLook
    {
        public enum Beat { Breathes, Flickers, Spreads, Climbs, Flashes, Twinkles }

        // In the order they're drawn on Resources/Living/drift.png.
        public enum Bit { Mote, Twinkle, Ember, Snow, Petal, Leaf, Bubble, Heart, Star, Coin, Note, Feather, Rain, Confetti, Ice, Smoke }

        private Vector4 window = new Vector4(0f, 0f, 0f, 2f), sheen = new Vector4(0f, 0f, 1f, 0f), glow, warp, warpWhere, bitsA, bitsFlow;
        private Color sheenColour = Color.white, bitsColour = Color.white, bitsColourB = Color.white;
        private readonly Vector4[] turning = new Vector4[3];
        private int parts;
        private float sway;

        public static Color C(int hex, float a = 1f) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, a);

        // Light passes over the raised, shiny parts.
        public LivingLook Sheen(float strength, float every, int tint = 0xFFFFFF, float sharp = 60f)
        {
            sheen = new Vector4(strength, 1f / every, sharp, sheen.w);
            sheenColour = C(tint);
            return this;
        }

        // The light runs round a ring instead of straight across.
        public LivingLook Round()
        {
            sheen.w = 1f;
            return this;
        }

        // The glowing parts get brighter and dimmer.
        public LivingLook Glow(Beat how, float strength, float speed, float ripples = 14f)
        {
            glow = new Vector4(strength, speed, (float)how, ripples);
            return this;
        }

        // Things sway like water, smoke or flames: whatever stands between these heights (0 = the surface, 1 = the highest).
        public LivingLook Ripple(float amount, float scale, float flowX, float flowY, float from, float to)
        {
            warp = new Vector4(amount, scale, flowX, flowY);
            warpWhere = new Vector4(from, to, 0f, 0f);
            return this;
        }

        // The same, but only what glows.
        public LivingLook Lick(float amount, float scale, float speed)
        {
            warp = new Vector4(amount, scale, 0f, speed);
            warpWhere = new Vector4(0f, 1f, 1f, 0f);
            return this;
        }

        // A round part that turns. x and y are from the middle and the radius goes with them, all in picture heights; turns a second, clockwise.
        public LivingLook Turn(float x, float y, float radius, float turns)
        {
            turning[parts++] = new Vector4(x, y, radius, turns);
            return this;
        }

        // Little things drifting past. across: how many fit in the picture's height; size: how much of its space each fills; many: 0-1.
        public LivingLook Drift(Bit what, float across, float size, float many, float x, float y, int colour, int colour2, float sway = 0.15f, float spin = 0f, float twinkle = 0f, bool light = false)
        {
            bitsA = new Vector4((float)what, across, size, many);
            bitsFlow = new Vector4(x, y, sway, spin);
            bitsColour = C(colour, twinkle);
            bitsColourB = C(colour2, light ? 1f : 0f);
            return this;
        }

        // They pass behind anything taller than this.
        public LivingLook Behind(float height)
        {
            window.w = height;
            return this;
        }

        // Raised parts lean gently from side to side, as if the card were being tipped.
        public LivingLook Sway(float amount)
        {
            sway = amount;
            return this;
        }

        // The border round the edge that never moves: how wide it is and how round its corners are, in picture heights.
        public LivingLook Border(float x, float y, float corner)
        {
            window = new Vector4(x, y, corner, window.w);
            return this;
        }

        internal void Set(Material m)
        {
            m.SetVector("_Window", window);
            m.SetVector("_Sheen", sheen);
            m.SetColor("_SheenColour", sheenColour);
            m.SetVector("_Glow", glow);
            m.SetVector("_Warp", warp);
            m.SetVector("_WarpWhere", warpWhere);
            m.SetVector("_SpinA", turning[0]);
            m.SetVector("_SpinB", turning[1]);
            m.SetVector("_SpinC", turning[2]);
            m.SetVector("_BitsA", bitsA);
            m.SetVector("_BitsFlow", bitsFlow);
            m.SetColor("_BitsColour", bitsColour);
            m.SetColor("_BitsColourB", bitsColourB);
            m.SetFloat("_Sway", sway);
        }
    }
}
