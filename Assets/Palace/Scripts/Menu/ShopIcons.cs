using System;
using UnityEngine;

namespace Palace
{
    // The little pictures beside each section of the Customise screen, drawn in code. In tab order.
    public static class ShopIcons
    {
        private const int Size = 96;
        private static readonly Sprite[] made = new Sprite[Shapes.Length];

        public static Sprite Get(int i)
        {
            if (made[i] == null)
            {
                var shape = Shapes[i];
                made[i] = AvatarArt.Make("shop_icon_" + i, (x, y) => new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - shape(x, y) * Size * 0.5f)), Size);
            }
            return made[i];
        }

        // A calendar with a tick on it, for the main menu's Today button.
        private static Sprite calendar;
        public static Sprite Calendar => calendar != null ? calendar : calendar = AvatarArt.Make("menu_calendar", (x, y) =>
        {
            float page = Mathf.Max(Box(x, y + 0.08f, 0.74f, 0.72f, 0.18f), -Box(x, y + 0.22f, 0.56f, 0.42f, 0.06f));
            float rings = Mathf.Min(Line(x, y, -0.36f, 0.56f, -0.36f, 0.86f), Line(x, y, 0.36f, 0.56f, 0.36f, 0.86f)) - 0.09f;
            float tick = Mathf.Min(Line(x, y, -0.26f, -0.22f, -0.07f, -0.40f), Line(x, y, -0.07f, -0.40f, 0.29f, -0.02f)) - 0.085f;
            return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - Mathf.Min(page, Mathf.Min(rings, tick)) * Size * 0.5f));
        }, Size);

        // Distances from each shape's edge: below 0 is inside.
        private static Func<float, float, float>[] Shapes => new Func<float, float, float>[]
        {
            // Table
            (x, y) => Mathf.Min(Mathf.Abs(Box(x, y, 0.84f, 0.5f, 0.5f)) - 0.09f, Box(x, y, 0.13f, 0.19f, 0.04f)),
            // Cards
            (x, y) =>
            {
                float front = Turned(x - 0.24f, y + 0.04f, -12f, 0.4f, 0.6f, 0.1f), back = Turned(x + 0.3f, y - 0.04f, 14f, 0.4f, 0.6f, 0.1f);
                return Mathf.Min(front, Mathf.Max(Mathf.Abs(back) - 0.06f, 0.1f - front));
            },
            // Card back
            (x, y) =>
            {
                float d = Mathf.Abs(x) * 1.25f + Mathf.Abs(y);
                return Mathf.Min(Mathf.Max(Box(x, y, 0.56f, 0.82f, 0.14f), (0.5f - d) * 0.65f), (d - 0.24f) * 0.65f);
            },
            // Banner
            (x, y) => Mathf.Max(Box(x, y, 0.88f, 0.4f, 0.06f), Mathf.Max((x - 0.5f - Mathf.Abs(y) * 0.95f) * 0.72f, (-x - 0.5f - Mathf.Abs(y) * 0.95f) * 0.72f)),
            // Name style
            (x, y) => Mathf.Min(Mathf.Min(Line(x, y, -0.52f, -0.7f, 0f, 0.7f), Line(x, y, 0f, 0.7f, 0.52f, -0.7f)), Line(x, y, -0.3f, -0.2f, 0.3f, -0.2f)) - 0.12f,
            // Effects: a flame
            (x, y) => Mathf.Max(Flame(x, y + 0.85f, 1.7f, 0.56f), -Flame(x, y + 0.72f, 0.75f, 0.24f)),
            // Font
            (x, y) => Mathf.Min(Mathf.Min(Line(x, y, -0.55f, 0.6f, 0.55f, 0.6f), Line(x, y, 0f, 0.6f, 0f, -0.65f)),
                Mathf.Min(Mathf.Min(Line(x, y, -0.55f, 0.6f, -0.55f, 0.38f), Line(x, y, 0.55f, 0.6f, 0.55f, 0.38f)), Line(x, y, -0.2f, -0.65f, 0.2f, -0.65f))) - 0.1f,
            // Win: a cup
            (x, y) => Mathf.Min(Mathf.Min(Mathf.Max(Box(x, y - 0.42f, 0.42f, 0.62f, 0.4f), y - 0.78f), Mathf.Abs(Length(Mathf.Abs(x) - 0.48f, y - 0.42f) - 0.24f) - 0.07f),
                Mathf.Min(Box(x, y + 0.36f, 0.09f, 0.3f, 0.02f), Box(x, y + 0.7f, 0.4f, 0.11f, 0.05f))),
            // Frame
            (x, y) => Mathf.Min(Mathf.Abs(Length(x, y) - 0.7f) - 0.1f, Mathf.Min(Length(x, y) - 0.3f, Length(Mathf.Abs(x) - 0.5f, Mathf.Abs(y) - 0.5f) - 0.19f)),
            // Picture
            (x, y) => Mathf.Min(Length(x, y - 0.36f) - 0.36f, Mathf.Max(Length(x * 0.9f, y + 0.85f) - 0.72f, -y - 0.8f)),
            // Shop: a bag
            (x, y) => Mathf.Min(Box(x, y + 0.22f, 0.66f, 0.56f, 0.14f), Mathf.Max(Mathf.Abs(Length(x, y - 0.38f) - 0.32f) - 0.08f, 0.3f - y))
        };

        private static float Length(float x, float y) => Mathf.Sqrt(x * x + y * y);

        private static float Box(float x, float y, float halfWide, float halfHigh, float round)
        {
            float qx = Mathf.Abs(x) - halfWide + round, qy = Mathf.Abs(y) - halfHigh + round;
            return Length(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f) - round;
        }

        private static float Turned(float x, float y, float degrees, float halfWide, float halfHigh, float round)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return Box(x * c + y * s, y * c - x * s, halfWide, halfHigh, round);
        }

        private static float Line(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy));
            return Length(x - ax - dx * t, y - ay - dy * t);
        }

        // Stands on y = 0, round at the foot, with a bent tip.
        private static float Flame(float x, float y, float high, float half)
        {
            if (y < half) return Length(x, y - half) - half;
            float t = Mathf.Clamp01((y - half) / (high - half));
            float wide = half * Mathf.Pow(1f - t, 0.8f) * (1f + 0.25f * t);
            return Mathf.Max((Mathf.Abs(x - half * 0.5f * t * t) - wide) * 0.8f, y - high);
        }
    }
}
