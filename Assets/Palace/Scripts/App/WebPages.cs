using UnityEngine;

namespace Palace
{
    // Shedhead's own web pages. If they move, change Site here (older versions of the game keep looking at the old address).
    public static class WebPages
    {
        public const string Site = "https://damonggilbert.github.io/PalaceCardGame/";

        public static void OpenPrivacy() => Application.OpenURL(Site + "privacy.html");
    }
}
