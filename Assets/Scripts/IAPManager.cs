using System;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

/// <summary>
/// DOD pattern: manages Unity IAP initialization, purchasing, and restore.
/// Init once in Game.Awake(). Game registers a single purchase callback.
/// All products are consumable.
/// </summary>
public class IAPManager : IDetailedStoreListener
{
    static IAPManager s_instance;
    static IStoreController s_storeController;
    static IExtensionProvider s_extensionProvider;

    Action<string> m_onPurchaseSuccess;  // product ID
    Action<string> m_onPurchaseFailed;   // error message

    // Pending callback for a specific purchase
    Action<string> m_pendingSuccess;
    Action<string> m_pendingFailure;
    string         m_pendingProductId;

    public static bool IsInitialized => s_storeController != null;

    public static void Init(Action<string> onPurchaseSuccess, Action<string> onPurchaseFailed)
    {
        if (s_instance != null) return;

        s_instance = new IAPManager();
        s_instance.m_onPurchaseSuccess = onPurchaseSuccess;
        s_instance.m_onPurchaseFailed  = onPurchaseFailed;

        var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());

        // All products are consumable
        builder.AddProduct(ShopScreen.PRODUCT_BUNDLE,   ProductType.Consumable);
        builder.AddProduct(ShopScreen.PRODUCT_BUMPER,   ProductType.Consumable);
        builder.AddProduct(ShopScreen.PRODUCT_WILDCARD, ProductType.Consumable);
        builder.AddProduct(ShopScreen.PRODUCT_BOMB,     ProductType.Consumable);
        builder.AddProduct(ShopScreen.PRODUCT_GOLD_100,  ProductType.Consumable);
        builder.AddProduct(ShopScreen.PRODUCT_GOLD_250,  ProductType.Consumable);
        builder.AddProduct(ShopScreen.PRODUCT_GOLD_600,  ProductType.Consumable);
        builder.AddProduct(ShopScreen.PRODUCT_GOLD_1400, ProductType.Consumable);

        UnityPurchasing.Initialize(s_instance, builder);
    }

    /// <summary>
    /// Initiates a purchase. onSuccess receives the product ID,
    /// onFailure receives an error message.
    /// </summary>
    public static void Purchase(string productId, Action<string> onSuccess = null, Action<string> onFailure = null)
    {
        if (!IsInitialized)
        {
            Debug.LogWarning("[IAPManager] Not initialized — cannot purchase");
            onFailure?.Invoke("IAP not initialized");
            return;
        }

        var product = s_storeController.products.WithID(productId);
        if (product == null || !product.availableToPurchase)
        {
            Debug.LogWarning($"[IAPManager] Product not available: {productId}");
            onFailure?.Invoke("Product not available");
            return;
        }

        s_instance.m_pendingProductId = productId;
        s_instance.m_pendingSuccess   = onSuccess;
        s_instance.m_pendingFailure   = onFailure;

        s_storeController.InitiatePurchase(product);
    }

    /// <summary>
    /// Returns the localized price string for a product (e.g. "$0.99").
    /// Returns null if IAP is not initialized or product not found.
    /// </summary>
    public static string GetLocalizedPrice(string productId)
    {
        if (!IsInitialized) return null;
        var product = s_storeController.products.WithID(productId);
        if (product == null) return null;
        return product.metadata.localizedPriceString;
    }

    /// <summary>
    /// Restore purchases (iOS only — required by Apple).
    /// Android restores automatically on init.
    /// </summary>
    public static void RestorePurchases(Action onComplete = null)
    {
        if (!IsInitialized)
        {
            onComplete?.Invoke();
            return;
        }

#if UNITY_IOS
        var apple = s_extensionProvider.GetExtension<IAppleExtensions>();
        apple.RestoreTransactions((success, error) =>
        {
            Debug.Log($"[IAPManager] Restore result: {success}");
            onComplete?.Invoke();
        });
#else
        Debug.Log("[IAPManager] Restore not needed on this platform");
        onComplete?.Invoke();
#endif
    }

    // ── IDetailedStoreListener ──────────────────────────────────────────

    public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
    {
        Debug.Log("[IAPManager] Initialized successfully");
        s_storeController    = controller;
        s_extensionProvider  = extensions;
    }

    public void OnInitializeFailed(InitializationFailureReason error)
    {
        Debug.LogError($"[IAPManager] Init failed: {error}");
    }

    public void OnInitializeFailed(InitializationFailureReason error, string message)
    {
        Debug.LogError($"[IAPManager] Init failed: {error} — {message}");
    }

    public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
    {
        string productId = args.purchasedProduct.definition.id;
        Debug.Log($"[IAPManager] Purchase succeeded: {productId}");

        // Fire the per-purchase callback if set
        m_pendingSuccess?.Invoke(productId);
        m_pendingSuccess = null;
        m_pendingFailure = null;
        m_pendingProductId = null;

        // Fire the global callback
        m_onPurchaseSuccess?.Invoke(productId);

        return PurchaseProcessingResult.Complete;
    }

    public void OnPurchaseFailed(Product product, PurchaseFailureReason reason)
    {
        Debug.LogWarning($"[IAPManager] Purchase failed: {product.definition.id} — {reason}");
        m_pendingFailure?.Invoke(reason.ToString());
        m_pendingSuccess = null;
        m_pendingFailure = null;
        m_pendingProductId = null;

        m_onPurchaseFailed?.Invoke(reason.ToString());
    }

    public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
    {
        Debug.LogWarning($"[IAPManager] Purchase failed: {product.definition.id} — {failureDescription.message}");
        m_pendingFailure?.Invoke(failureDescription.message);
        m_pendingSuccess = null;
        m_pendingFailure = null;
        m_pendingProductId = null;

        m_onPurchaseFailed?.Invoke(failureDescription.message);
    }
}
