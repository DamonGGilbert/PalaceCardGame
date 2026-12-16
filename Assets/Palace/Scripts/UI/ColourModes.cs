using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Settings > Display > Colour-blind: the colours that carry meaning in the menus.
    public static class ColourModes
    {
        public static readonly string[] Names = { "Off", "Red-green", "Blue-yellow" };

        // Testing only (-palace-colour N): use this mode without changing the saved setting.
        public static int TestMode = -1;

        public static int Mode => TestMode >= 0 ? TestMode : GameSettings.ColourMode;
        public static bool On => Mode != 0;

        // Done / earned: ticks, claimed badges.
        public static Color Good => Mode == 1 ? new Color(0.16f, 0.47f, 0.95f, 0.97f)
                                  : Mode == 2 ? new Color(0.12f, 0.66f, 0.30f, 0.97f)
                                  : new Color(0.18f, 0.62f, 0.30f, 0.95f);

        // A finished row's background (a darker "done" colour, so light text still reads on it).
        public static Color GoodRow
        {
            get
            {
                Color c = Color.Lerp(new Color(0.05f, 0.05f, 0.05f), Good, 0.5f);
                c.a = 0.95f;
                return c;
            }
        }

        // "Something new" dots on buttons.
        public static Color Alert => Mode == 1 ? new Color(1f, 0.58f, 0.05f, 1f)
                                   : Mode == 2 ? new Color(0.92f, 0.10f, 0.42f, 1f)
                                   : new Color(0.80f, 0.16f, 0.12f, 1f);

        // A "something new" dot; in the colour-blind modes it has a white ring so it stands out by shape too.
        public static Image AlertDot(Transform parent, float size, Vector2 position, string name = "New")
        {
            Image ring = null;
            if (On)
            {
                ring = UIBuild.Image(name, parent, UIKit.CircleSprite, Color.white, new Vector2(size + 8f, size + 8f), position);
                ring.raycastTarget = false;
            }
            var dot = UIBuild.Image(ring != null ? "Dot" : name, ring != null ? ring.transform : parent, UIKit.CircleSprite, Alert,
                new Vector2(size, size), ring != null ? Vector2.zero : position);
            dot.raycastTarget = false;
            return ring != null ? ring : dot;
        }
    }
}
