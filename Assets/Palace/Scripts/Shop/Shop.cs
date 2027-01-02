using System;
using System.Linq;
using UnityEngine;

namespace Palace
{
    // A real-money store (Unity IAP), or a stand-in for testing.
    public interface IStoreBackend
    {
        bool IsReady { get; }
        string StatusMessage { get; }
        void Initialize();
        void Retry(); // no internet when the game opened? Tries again
        string LocalizedPrice(string productId);   // null until the store reports it
        void Purchase(string productId);
        void Restore();
    }

    // The real-money shop: delivers what was bought and remembers one-off purchases.
    public static class Shop
    {
        public static IStoreBackend Backend { get; private set; }
        public static event Action Changed;
        public static event Action<string> Message;

        public static void Initialize()
        {
            if (Backend != null) { Backend.Retry(); return; }
#if PALACE_IAP
            Backend = new UnityIapBackend();
#else
            // Without the In App Purchasing package: a free test store in the editor and development builds only.
            Backend = Application.isEditor || Debug.isDebugBuild ? (IStoreBackend)new TestStoreBackend() : new UnavailableStoreBackend();
#endif
            Backend.Initialize();
        }

        public static bool IsOwned(string productId)
        {
            WalletGuard.EnsureChecked(); // edited saves are put back before anything is read
            return PlayerPrefs.GetInt("palace.iap.owned." + productId, 0) == 1;
        }

        // Remove Ads bought: no ads at all, and a day's ad coins added quietly (DailyGift).
        public static bool HasAdFree => ShopCatalog.Products.Any(p => p.AdFree && IsOwned(p.Id));

        public static string PriceLabel(ShopProduct product) => Backend?.LocalizedPrice(product.Id) ?? product.FallbackPrice;

        public static void Buy(ShopProduct product)
        {
            Initialize();
            if (product.Type == ShopProductType.NonConsumable && IsOwned(product.Id))
            {
                Report(Loc.F("You already own {0}.", Loc.T(product.Title)));
                return;
            }
            Backend.Purchase(product.Id);
        }

        public static void Restore()
        {
            Initialize();
            Backend.Restore();
        }

        // Deliver a purchase. Returns true once it is saved, meaning the backend may confirm it.
        // No transaction = a one-off purchase the store says is already theirs (a new phone).
        public static bool Grant(string productId, string transactionId, string orderNumber = null)
        {
            WalletGuard.EnsureChecked();
            ShopProduct product = ShopCatalog.Find(productId);
            if (product == null)
            {
                Debug.LogWarning("[Palace] Unknown product purchased: " + productId);
                return true; // confirm so it doesn't re-deliver forever
            }

            string txKey = string.IsNullOrEmpty(transactionId) ? null : "palace.iap.tx." + transactionId;
            if (txKey != null && PlayerPrefs.GetInt(txKey, 0) == 1) return true;                 // already delivered
            if (product.Type == ShopProductType.NonConsumable && IsOwned(product.Id))
            {
                if (txKey != null) PlayerPrefs.SetInt(txKey, 1);
                PlayerPrefs.Save();
                return true;
            }

            if (txKey != null) PlayerPrefs.SetInt(txKey, 1);
            if (product.Type == ShopProductType.NonConsumable) PlayerPrefs.SetInt("palace.iap.owned." + product.Id, 1);
            foreach (string unlock in product.Unlocks)
            {
                if (PlayerPrefs.GetInt("palace.own." + unlock, 0) != 1) ItemReveal.Bought(FindItem(unlock)); // "Do you want to equip it?"
                PlayerPrefs.SetInt("palace.own." + unlock, 1);
            }
            if (product.Coins > 0) Cosmetics.AddCoins(product.Coins);
            WalletGuard.Resign(); // fingerprints the new unlocks and coins, and saves
            CloudProgress.MarkLocalChange(); // back the purchase up to the cloud too
            PurchaseHistory.AddMoney(product, Backend?.LocalizedPrice(product.Id), orderNumber, txKey == null);

            if (product.AdFree) DailyGift.PayAdFree();
            Report(Loc.F("Thank you! {0} has been added.", Loc.T(product.Title)));
            NotifyChanged();
            return true;
        }

        private static CosmeticItem FindItem(string id)
        {
            var lib = CosmeticLibrary.Instance;
            if (lib == null) return null;
            foreach (CosmeticCategory c in System.Enum.GetValues(typeof(CosmeticCategory)))
            {
                var item = lib.Find(c, id);
                if (item != null) return item;
            }
            return null;
        }

        public static void Report(string message) => Message?.Invoke(message);
        public static void NotifyChanged() => Changed?.Invoke();
    }

    // Editor / development builds: purchases succeed instantly and cost nothing.
    public sealed class TestStoreBackend : IStoreBackend
    {
        public bool IsReady => true;
        public string StatusMessage => "Test store: purchases are free (editor / development builds only).";
        public void Initialize() { }
        public void Retry() { }
        public string LocalizedPrice(string productId) => null;

        public void Purchase(string productId)
        {
            Shop.Grant(productId, "test-" + Guid.NewGuid().ToString("N"));
        }

        public void Restore() => Shop.Report("Test store: nothing to restore.");
    }

    // Release builds without the In App Purchasing package.
    public sealed class UnavailableStoreBackend : IStoreBackend
    {
        public bool IsReady => false;
        public string StatusMessage => "The shop isn't available in this version.";
        public void Initialize() { }
        public void Retry() { }
        public string LocalizedPrice(string productId) => null;
        public void Purchase(string productId) => Shop.Report(StatusMessage);
        public void Restore() => Shop.Report(StatusMessage);
    }
}
