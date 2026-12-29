using UnityEngine;

namespace Palace
{
    // Shedhead's web pages. If they move, change Site, but older versions keep using the old address.
    public static class WebPages
    {
        public const string Site = "https://damonggilbert.github.io/PalaceCardGame/";

        public static void OpenPrivacy() => Application.OpenURL(Site + "privacy.html");
    }
}
