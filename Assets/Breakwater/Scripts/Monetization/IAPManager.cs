// Lab 14 — IAPManager.cs
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;

// Unity IAP 5.5+ (Unity 6). Connect -> fetch products -> buy -> grant -> ConfirmPurchase.
public class IAPManager : MonoBehaviour
{
    public static IAPManager Instance { get; private set; }

    PurchasingController controller;
    string storeName;
    PurchaseFulfiller fulfiller;

    public Wallet Wallet { get; private set; }
    public bool IsReady { get; private set; }
    public event System.Action OnStoreReady;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Wallet = new Wallet();
        fulfiller = new PurchaseFulfiller(Wallet);
    }

    async void Start()
    {
#if UNITY_WEBGL
        IsReady = false;
        return;
#else
        storeName = UnityIAPServices.GetDefaultStore();     // Google Play on Android, App Store on iOS, Fake Store in Editor
        controller = new PurchasingController(storeName);

        controller.OnStoreConnected += OnStoreConnected;
        controller.OnStoreDisconnected += (s, d) => Debug.LogWarning($"Store disconnected: {d.message}");
        controller.OnProductsFetched += OnProductsFetched;
        controller.OnProductsFetchFailed += (s, f) => Debug.LogWarning($"Fetch failed: {f.FailureReason}");
        controller.OnPurchasesFetched += OnPurchasesFetched;
        controller.OnPurchasePending += OnPurchasePending;
        controller.OnPurchaseConfirmed += (s, o) => Debug.Log($"Confirmed: {FirstId(o)}");
        controller.OnPurchaseFailed += (s, o) => Debug.LogWarning($"Purchase failed: {o.FailureReason} {o.Details}");

        await controller.Connect();
#endif
    }

    void OnStoreConnected(string store)
    {
        controller.FetchProducts(new List<ProductDefinition>
        {
            new(ShopIds.Coins100, ProductType.Consumable),
            new(ShopIds.Coins500, ProductType.Consumable),
            new(ShopIds.RemoveAds, ProductType.NonConsumable),
        }, storeName);
    }

    void OnProductsFetched(string store, List<Product> products)
    {
        IsReady = true;
        foreach (var p in products)
            Debug.Log($"{p.definition.id}: {p.metadata.localizedPriceString}");
        controller.FetchPurchases(storeName);                // restores Remove Ads + finishes unconfirmed orders
        OnStoreReady?.Invoke();
    }

    void OnPurchasesFetched(string store, Orders orders)
    {
        foreach (var o in orders.ConfirmedOrders)
            if (FirstId(o) == ShopIds.RemoveAds) Wallet.RemoveAds();
    }

    // Called for new purchases AND for old purchases that were never confirmed.
    void OnPurchasePending(string store, PendingOrder order)
    {
        fulfiller.Grant(FirstId(order), order.Info.TransactionID);  // 1. give the item
        controller.ConfirmPurchase(order);                          // 2. then tell the store we delivered it
    }

    public void Buy(string productId)
    {
        if (!IsReady) { Debug.LogWarning("Store not ready yet"); return; }
        controller.PurchaseProduct(productId, storeName);
    }

    public string PriceOf(string productId) =>
        controller?.GetProductById(productId, storeName)?.metadata.localizedPriceString ?? "...";

    static string FirstId(Order order) => order.CartOrdered.Items().First()?.Product.definition.id;
}
