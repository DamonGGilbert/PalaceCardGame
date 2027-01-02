using UnityEngine;

namespace Palace
{
    // Shedhead's web pages. If they move, change Site, but older versions keep using the old address.
    public static class WebPages
    {
        public const string Site = "https://damonggilbert.github.io/PalaceCardGame/";

        public static void OpenPrivacy() => Application.OpenURL(Site + "privacy.html");

        // The store's own page of receipts and refunds (null on a computer, where there's no store).
#if UNITY_ANDROID
        public const string StoreOrders = "https://play.google.com/store/account/orderhistory", StoreOrdersLabel = "Google Play receipts";
#elif UNITY_IOS
        public const string StoreOrders = "https://reportaproblem.apple.com/", StoreOrdersLabel = "Apple receipts";
#else
        public static readonly string StoreOrders = null, StoreOrdersLabel = null;
#endif

        public static void OpenStoreOrders() => Application.OpenURL(StoreOrders);
    }
}
