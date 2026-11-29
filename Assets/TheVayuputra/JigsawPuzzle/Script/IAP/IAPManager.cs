using System;
using System.Collections.Generic;
using System.Linq;
using TheVayuputra.Core;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Security;

namespace JigsawPuzzleGame.IAP
{
    /// <summary>
    /// Google Play Billing through Unity IAP 5 (Google Play Billing Library 9). One store connection for the whole app.
    ///
    /// Rewards are granted only from a Google Play order that arrives as <see cref="PendingOrder"/> AND passes the
    /// Google signature check (<see cref="CrossPlatformValidator"/> with this app's licence key). Each transaction is
    /// fulfilled once: its id is written in the same save as the reward, then the order is confirmed (consumed /
    /// acknowledged). A delivery that comes back after a crash or restart is only confirmed, never granted again.
    /// Unconfirmed purchases are refunded by Google after 3 days, so nothing is confirmed that was not delivered.
    /// </summary>
    public sealed class IAPManager : MonoBehaviour
    {
        public enum StoreState { Connecting, Ready, Unavailable }

        public enum Result { Success, Cancelled, Pending, Failed, Unavailable, AlreadyOwned, Busy }

        public static IAPManager Instance { get; private set; }

        public static StoreState State { get; private set; } = StoreState.Connecting;

        /// <summary>Connection, prices or ownership changed: buttons refresh.</summary>
        public static event Action Changed;

        /// <summary>A purchase finished (any outcome). Product id, result, reward (Success only).</summary>
        public static event Action<string, Result, IAPReward> PurchaseFinished;

        private const string LedgerKey = "JigsawPuzzleGame_IAPFulfilled";
        private const string OwnedKeyPrefix = "JigsawPuzzleGame_IAPOwned_";
        private const int LedgerSize = 300;

        private PurchasingController controller;
        private string storeName;
        private CrossPlatformValidator validator;
        private bool validatorReady;
        private readonly Dictionary<string, Product> products = new Dictionary<string, Product>();
        private string purchasing; // product id of the purchase in flight
        private RectTransform coinSource; // the tapped button, where bought coins fly from
        private float retryAt = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (Instance != null)
                return;
            var go = new GameObject("IAPManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<IAPManager>();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Start()
        {
            // A Remove Ads bought under its old id stays owned under the Play Console id.
            if (IsOwned(IAPCatalog.LegacyRemoveAds) && !IsOwned(IAPCatalog.RemoveAds))
            {
                MarkOwned(IAPCatalog.RemoveAds);
                PlayerPrefs.Save();
            }
            // Restore the entitlement right away from the saved state; Google's list confirms it after connecting.
            if (IsOwned(IAPCatalog.RemoveAds) || IsOwned(IAPCatalog.StarterBundle))
                AdsManagerBase.SetAdsRemoved(true);
            Connect();
        }

        private void Update()
        {
            // Billing unavailable (offline, Play Store signed out): try again now and then.
            if (retryAt > 0f && Time.realtimeSinceStartup >= retryAt)
            {
                retryAt = -1f;
                Connect();
            }
        }

        // ------------------------------------------------------------------ public API

        /// <summary>Google Play's localized price ("₹49.00"), or empty while unknown. Never a hardcoded price.</summary>
        public static string PriceOf(string productId)
        {
            if (Instance == null || !Instance.products.TryGetValue(productId, out Product p) || p == null)
                return string.Empty;
            return p.metadata?.localizedPriceString ?? string.Empty;
        }

        public static bool IsAvailable(string productId) =>
            State == StoreState.Ready && Instance != null && Instance.products.TryGetValue(productId, out Product p) &&
            p != null && p.availableToPurchase;

        /// <summary>Non-consumables already bought (Remove Ads, Starter Bundle).</summary>
        public static bool IsOwned(string productId) => PlayerPrefs.GetInt(OwnedKeyPrefix + productId, 0) == 1;

        public static bool IsBusy => Instance != null && Instance.purchasing != null;

        /// <summary>Opens Google Play's purchase sheet. Nothing is granted here; see <see cref="PurchaseFinished"/>.</summary>
        public static Result Buy(string productId, RectTransform coinSource = null)
        {
            IAPProduct item = IAPCatalog.Find(productId);
            if (Instance == null || item == null)
                return Result.Unavailable;
            if (Instance.purchasing != null)
                return Result.Busy;
            if (item.Type == ProductType.NonConsumable && IsOwned(productId))
                return Result.AlreadyOwned;
            if (!IsAvailable(productId))
            {
                if (State == StoreState.Unavailable)
                    Instance.Connect();
                return Result.Unavailable;
            }

            Instance.purchasing = productId;
            Instance.coinSource = coinSource;
            Changed?.Invoke();
            Debug.Log("[IAP] Purchase started: " + productId);
            Instance.controller.PurchaseProduct(Instance.products[productId]);
            return Result.Success;
        }

        /// <summary>Asks Google Play again for owned purchases (non-consumables and anything unfinished).</summary>
        public static void RestorePurchases()
        {
            if (Instance != null && Instance.controller != null && State == StoreState.Ready)
                Instance.controller.FetchPurchases(Instance.storeName);
        }

        // ------------------------------------------------------------------ connection

        private async void Connect()
        {
            State = StoreState.Connecting;
            Changed?.Invoke();
            try
            {
                if (controller == null)
                {
                    storeName = UnityIAPServices.GetDefaultStore();
                    controller = new PurchasingController(storeName);
                    controller.OnStoreConnected += OnStoreConnected;
                    controller.OnStoreDisconnected += OnStoreDisconnected;
                    controller.OnProductsFetched += OnProductsFetched;
                    controller.OnProductsFetchFailed += OnProductsFetchFailed;
                    controller.OnPurchasePending += OnPurchasePending;
                    controller.OnPurchaseConfirmed += OnPurchaseConfirmed;
                    controller.OnPurchaseFailed += OnPurchaseFailed;
                    controller.OnPurchaseDeferred += OnPurchaseDeferred;
                    controller.OnPurchasesFetched += OnPurchasesFetched;
                    controller.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
                    // Unfinished purchases found at startup go through the same verified fulfilment.
                    controller.ProcessPendingOrdersOnPurchasesFetched(true, storeName);
                }
                Debug.Log("[IAP] Connecting to " + storeName);
                await controller.Connect(storeName);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[IAP] Connect failed: " + e.Message);
                SetUnavailable();
            }
        }

        private void SetUnavailable()
        {
            State = StoreState.Unavailable;
            retryAt = Time.realtimeSinceStartup + 30f;
            Changed?.Invoke();
        }

        private void OnStoreConnected(string store)
        {
            Debug.Log("[IAP] Store connected: " + store);
            InitValidator();
            var definitions = IAPCatalog.All.Select(p => new ProductDefinition(p.Id, p.Type)).ToList();
            controller.FetchProducts(definitions, store);
        }

        private void OnStoreDisconnected(string store, StoreConnectionFailureDescription description)
        {
            Debug.LogWarning("[IAP] Store unavailable: " + description?.message);
            SetUnavailable();
        }

        private void OnProductsFetched(string store, List<Product> fetched)
        {
            foreach (Product p in fetched)
                if (p?.definition != null)
                    products[p.definition.id] = p;
            Debug.Log("[IAP] Products: " + string.Join(", ", fetched.Select(p => p.definition.id + "=" + p.metadata?.localizedPriceString)));
            ReportMissingProducts();
            State = StoreState.Ready;
            Changed?.Invoke();
            // Owned non-consumables (reinstall, other device) and unfinished purchases.
            controller.FetchPurchases(store);
        }

        private void OnProductsFetchFailed(string store, ProductFetchFailed failure)
        {
            Debug.LogWarning("[IAP] Products failed: " + failure?.FailureReason + " (" + failure?.FailedFetchProducts?.Count + " products)");
            ReportMissingProducts();
            if (products.Count == 0)
                SetUnavailable();
            else
            {
                State = StoreState.Ready; // the ones that loaded can be bought
                Changed?.Invoke();
            }
        }

        /// <summary>Catalog ids Google Play did not return as purchasable (missing or inactive in Play Console).</summary>
        public static IEnumerable<string> MissingProducts =>
            IAPCatalog.All.Select(p => p.Id).Where(id => Instance == null || !Instance.products.TryGetValue(id, out Product p) ||
                                                        p == null || !p.availableToPurchase);

        private void ReportMissingProducts()
        {
            List<string> missing = MissingProducts.ToList();
            if (missing.Count > 0)
                Debug.LogWarning("[IAP] Not available from " + storeName + " (on Google Play: missing or inactive in Play Console): " +
                                 string.Join(", ", missing));
            else
                Debug.Log("[IAP] All " + IAPCatalog.All.Length + " products are available from " + storeName + ".");
        }

        // ------------------------------------------------------------------ purchases

        private void OnPurchasePending(string store, PendingOrder order)
        {
            Product product = FirstProduct(order);
            string id = product?.definition?.id;
            IAPProduct item = IAPCatalog.Find(id);
            string tx = order.Info?.TransactionID;

            if (item == null || string.IsNullOrEmpty(tx))
            {
                Debug.LogWarning("[IAP] Unknown order for '" + id + "'; left unconfirmed.");
                Finish(id, Result.Failed, default);
                return;
            }

            if (IsFulfilled(tx))
            {
                // Delivered before (a confirmation that did not reach Google): confirm only, never grant twice.
                Debug.Log("[IAP] Already delivered " + id + " (" + Short(tx) + "); confirming again.");
                controller.ConfirmPurchase(order);
                return;
            }

            if (!Verify(order, id))
            {
                // Not confirmed: Google refunds it automatically; nothing is granted.
                Finish(id, Result.Failed, default);
                return;
            }

            Grant(item, tx);
            Debug.Log("[IAP] Delivered " + id + " (" + Short(tx) + ")");
            controller.ConfirmPurchase(order);
            Finish(id, Result.Success, item.Reward);
        }

        private void OnPurchaseConfirmed(string store, Order order)
        {
            if (order is FailedOrder failed)
                Debug.LogWarning("[IAP] Confirmation failed (retried at next start): " + failed.FailureReason + " " + failed.Details);
            else
                Debug.Log("[IAP] Confirmed " + FirstProduct(order)?.definition?.id);
        }

        private void OnPurchaseFailed(string store, FailedOrder order)
        {
            string id = FirstProduct(order)?.definition?.id ?? purchasing;
            Debug.Log("[IAP] Purchase failed: " + id + " " + order.FailureReason + " " + order.Details);
            switch (order.FailureReason)
            {
                case PurchaseFailureReason.UserCancelled:
                    Finish(id, Result.Cancelled, default);
                    break;
                case PurchaseFailureReason.DuplicateTransaction:
                case PurchaseFailureReason.ExistingPurchasePending:
                    // Already owned or still being processed: Google's purchase list settles it.
                    RestorePurchases();
                    Finish(id, order.FailureReason == PurchaseFailureReason.DuplicateTransaction ? Result.AlreadyOwned : Result.Pending, default);
                    break;
                case PurchaseFailureReason.PurchasingUnavailable:
                case PurchaseFailureReason.StoreNotConnected:
                    Finish(id, Result.Unavailable, default);
                    break;
                default:
                    Finish(id, Result.Failed, default);
                    break;
            }
        }

        private void OnPurchaseDeferred(string store, DeferredOrder order)
        {
            // Google Play "pending" payment (e.g. paid in cash later): delivered when Google completes it.
            string id = FirstProduct(order)?.definition?.id ?? purchasing;
            Debug.Log("[IAP] Payment pending for " + id);
            Finish(id, Result.Pending, default);
        }

        private void OnPurchasesFetched(string store, Orders orders)
        {
            // Already-confirmed non-consumables: restore the entitlement only (their coins were given when bought).
            bool changed = false;
            foreach (ConfirmedOrder order in orders.ConfirmedOrders)
            {
                string id = FirstProduct(order)?.definition?.id;
                IAPProduct item = IAPCatalog.Find(id);
                if (item == null || item.Type != ProductType.NonConsumable || IsOwned(id))
                    continue;
                if (!Verify(order, id))
                    continue;
                MarkOwned(id);
                if (item.Reward.RemoveAds)
                    AdsManagerBase.SetAdsRemoved(true);
                changed = true;
                Debug.Log("[IAP] Restored " + id);
            }
            if (changed)
            {
                GameData.Flush();
                Changed?.Invoke();
            }
        }

        private void OnPurchasesFetchFailed(string store, PurchasesFetchFailureDescription description)
        {
            Debug.LogWarning("[IAP] Purchase list unavailable: " + description?.message);
        }

        // ------------------------------------------------------------------ verification and delivery

        private void InitValidator()
        {
            validatorReady = false;
#if UNITY_EDITOR
            // The Editor's fake store has no Google signature; editor test purchases are never shipped.
            validatorReady = true;
#else
            try
            {
                // Generated by Tools > Jigsaw > IAP > Set Google Play Licence Key (Unity's receipt obfuscator).
                Type tangle = Type.GetType("UnityEngine.Purchasing.Security.GooglePlayTangle, Assembly-CSharp");
                byte[] key = tangle?.GetMethod("Data")?.Invoke(null, null) as byte[];
                if (key == null || key.Length == 0)
                {
                    Debug.LogError("[IAP] Google Play licence key missing: purchases cannot be verified, so nothing is granted.");
                    return;
                }
                validator = new CrossPlatformValidator(key, Application.identifier);
                validatorReady = true;
            }
            catch (Exception e)
            {
                Debug.LogError("[IAP] Validator unavailable: " + e.Message);
            }
#endif
        }

        /// <summary>Google's signature over the purchase, for this app and this product, in the "purchased" state.</summary>
        private bool Verify(Order order, string productId)
        {
#if UNITY_EDITOR
            return validatorReady;
#else
            if (!validatorReady || validator == null)
                return false;
            try
            {
                foreach (IPurchaseReceipt receipt in validator.Validate(order.Info.Receipt))
                {
                    if (receipt.productID != productId)
                        continue;
                    if (receipt is GooglePlayReceipt google && google.purchaseState != GooglePurchaseState.Purchased)
                    {
                        Debug.LogWarning("[IAP] " + productId + " not in purchased state: " + google.purchaseState);
                        return false;
                    }
                    return true;
                }
                Debug.LogWarning("[IAP] Receipt does not contain " + productId);
            }
            catch (IAPSecurityException e)
            {
                Debug.LogWarning("[IAP] Invalid receipt for " + productId + ": " + e.Message);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[IAP] Receipt check failed for " + productId + ": " + e.Message);
            }
            return false;
#endif
        }

        /// <summary>
        /// One save for the transaction id and the reward, so a crash cannot give it twice or lose it.
        /// Coins arrive through the existing collection animation.
        /// </summary>
        private void Grant(IAPProduct item, string tx)
        {
            RecordFulfilled(tx);
            IAPReward r = item.Reward;
            if (item.Type == ProductType.NonConsumable)
                MarkOwned(item.Id);
            if (r.Hints > 0)
                GameData.Hint.Value += r.Hints;
            if (r.RemoveAds)
                AdsManagerBase.SetAdsRemoved(true); // saves as well
            if (r.Coins > 0)
                CoinCollectionManager.Collect(r.Coins, coinSource != null && coinSource.gameObject.activeInHierarchy ? coinSource : null); // adds, saves (Flush) and animates
            else
                GameData.Flush();
            Cloud.DataSynchronizationManager.Request(); // back up to the cloud when signed in
        }

        private void Finish(string productId, Result result, IAPReward reward)
        {
            if (purchasing == productId || result != Result.Success)
                purchasing = null;
            Changed?.Invoke();
            PurchaseFinished?.Invoke(productId, result, reward);
        }

        private static void MarkOwned(string productId) => PlayerPrefs.SetInt(OwnedKeyPrefix + productId, 1);

        private static bool IsFulfilled(string tx) => Ledger().Contains(tx);

        private static void RecordFulfilled(string tx)
        {
            List<string> ledger = Ledger();
            ledger.Add(tx);
            if (ledger.Count > LedgerSize)
                ledger.RemoveRange(0, ledger.Count - LedgerSize);
            PlayerPrefs.SetString(LedgerKey, string.Join("\n", ledger));
        }

        private static List<string> Ledger()
        {
            string saved = PlayerPrefs.GetString(LedgerKey, string.Empty);
            return saved.Length == 0 ? new List<string>() : saved.Split('\n').ToList();
        }

        private static Product FirstProduct(Order order) => order?.CartOrdered?.Items()?.FirstOrDefault()?.Product;

        private static string Short(string tx) => tx.Length > 12 ? tx.Substring(0, 12) + "…" : tx;
    }
}
