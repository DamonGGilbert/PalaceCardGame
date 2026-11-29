#if PALACE_IAP
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;

namespace Palace
{
    /// <summary>
    /// Real purchases through Unity IAP 5 (Google Play and the App Store). In the Unity editor
    /// Unity IAP shows its own fake store, so purchases can be tested without spending money.
    ///
    /// Flow: PurchaseProduct -> OnPurchasePending -> Shop.Grant (saves) -> ConfirmPurchase.
    /// Compiled only when the In App Purchasing package is installed (PALACE_IAP is added
    /// automatically by Palace/EditorDefines/PalaceStoreDefines.cs).
    /// </summary>
    public sealed class UnityIapBackend : IStoreBackend
    {
        private StoreController store;
        private bool ready;
        private string status = "Connecting to the store...";

        public bool IsReady => ready;
        public string StatusMessage => status;

        public async void Initialize()
        {
            store = UnityIAPServices.StoreController();

            // Subscribe to everything BEFORE Connect: unfinished purchases may arrive straight away.
            store.OnPurchasePending += OnPurchasePending;
            store.OnPurchaseConfirmed += OnPurchaseConfirmed;
            store.OnPurchaseFailed += failed => Shop.Report("Purchase didn't go through (" + failed.FailureReason + ").");
            store.OnPurchaseDeferred += deferred => Shop.Report("Your purchase is waiting for approval.");
            store.OnStoreConnected += OnStoreConnected;
            store.OnStoreDisconnected += failure =>
            {
                ready = false;
                status = "The store is unavailable right now.";
                Debug.LogWarning("[Palace] Store disconnected: " + failure.Message);
                Shop.NotifyChanged();
            };
            store.OnProductsFetched += products =>
            {
                ready = true;
                status = "";
                Shop.NotifyChanged();
            };
            store.OnProductsFetchFailed += failure =>
            {
                status = "Couldn't load the shop.";
                Debug.LogWarning("[Palace] Product fetch failed: " + failure.FailureReason);
                Shop.NotifyChanged();
            };
            store.OnPurchasesFetched += orders =>
            {
                // Re-apply non-consumables bought earlier (e.g. on a reinstall or a new device).
                foreach (var order in orders.ConfirmedOrders)
                    foreach (var item in order.CartOrdered.Items())
                        if (item.Product.definition.type == ProductType.NonConsumable)
                            Shop.Grant(item.Product.definition.id, null);
            };
            store.OnPurchasesFetchFailed += failure => Debug.LogWarning("[Palace] Purchases fetch failed: " + failure.Message);

            try
            {
                await store.Connect();
            }
            catch (Exception e)
            {
                status = "The store is unavailable right now.";
                Debug.LogWarning("[Palace] Store connect failed: " + e.Message);
                Shop.NotifyChanged();
            }
        }

        private void OnStoreConnected()
        {
            var definitions = ShopCatalog.Offered()
                .Select(p => new ProductDefinition(p.Id, p.Type == ShopProductType.Consumable ? ProductType.Consumable : ProductType.NonConsumable))
                .ToList();
            store.FetchProducts(definitions);
            store.FetchPurchases();
        }

        private void OnPurchasePending(PendingOrder order)
        {
            // Fake purchases (from cheat apps on hacked phones) are closed without giving anything.
            if (!ReceiptIsGenuine(order))
            {
                Shop.Report(Loc.T("That purchase couldn't be verified, so nothing was added."));
                store.ConfirmPurchase(order);
                return;
            }

            // Grant + save first; only then confirm. If saving failed, leaving it unconfirmed
            // means the store delivers it again next launch.
            foreach (var item in order.CartOrdered.Items())
                if (!Shop.Grant(item.Product.definition.id, order.Info.TransactionID)) return;
            store.ConfirmPurchase(order);
        }

#if PALACE_RECEIPT_CHECK && UNITY_ANDROID && !UNITY_EDITOR
        private UnityEngine.Purchasing.Security.CrossPlatformValidator validator;
#endif

        /// <summary>
        /// Google Play: checks the purchase was really signed by Google, using the licence key Unity stored
        /// in GooglePlayTangle (Services > In-App Purchasing > Receipt Validation Obfuscator; see
        /// Docs/Monetization-Setup.md). Until that key is added this lets every purchase through. On iPhone,
        /// Apple's StoreKit checks purchases itself; the editor's fake store isn't checked.
        /// </summary>
        private bool ReceiptIsGenuine(PendingOrder order)
        {
#if PALACE_RECEIPT_CHECK && UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Purchasing.Security.GooglePlayTangle.IsPopulated) return true;
            try
            {
                validator ??= new UnityEngine.Purchasing.Security.CrossPlatformValidator(
                    UnityEngine.Purchasing.Security.GooglePlayTangle.Data(), Application.identifier);
                validator.Validate(order.Info.Receipt);
                return true;
            }
            catch (UnityEngine.Purchasing.Security.IAPSecurityException e)
            {
                Debug.LogWarning("[Palace] Purchase receipt failed the check: " + e.Message);
                return false;
            }
#else
            return true;
#endif
        }

        private static void OnPurchaseConfirmed(Order order)
        {
            if (order is FailedOrder failed)
                Debug.LogWarning("[Palace] Purchase confirmation failed: " + failed.FailureReason + " " + failed.Details);
        }

        public string LocalizedPrice(string productId)
        {
            if (!ready || store == null) return null;
            // In the editor Unity's pretend store reports $0.01 for everything: show our own price instead.
            if (Application.isEditor) return null;
            string price = store.GetProductById(productId)?.metadata.localizedPriceString;
            return string.IsNullOrEmpty(price) ? null : price; // no price from the store yet: our own price is shown
        }

        public void Purchase(string productId)
        {
            if (!ready)
            {
                Shop.Report(status);
                return;
            }
            Product product = store.GetProductById(productId);
            if (product == null || !product.availableToPurchase)
            {
                Shop.Report("That item isn't available right now.");
                return;
            }
            store.PurchaseProduct(product);
        }

        public void Restore()
        {
            if (store == null) return;
            store.RestoreTransactions((ok, error) => Shop.Report(ok ? "Purchases restored." : "Couldn't restore purchases: " + error));
        }
    }
}
#endif
