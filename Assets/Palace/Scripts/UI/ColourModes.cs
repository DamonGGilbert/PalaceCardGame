using UnityEngine;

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
    }
}
