using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
using PlanetBee.Network;

namespace PlanetBee.Monetization
{
    public class IAPManager : MonoBehaviour, IDetailedStoreListener
    {
        private static IAPManager _instance;
        public static IAPManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("IAPManager");
                    _instance = go.AddComponent<IAPManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        [Header("Product IDs (must match App Store Connect / Google Play Console)")]
        [SerializeField] private string _removeAdsProductId = "com.planetbee.remove_ads";
        [SerializeField] private string _premiumPassProductId = "com.planetbee.premium_pass";
        [SerializeField] private string _cosmeticBundleProductId = "com.planetbee.cosmetic_bundle";
        [SerializeField] private string _resourcePackSmallProductId = "com.planetbee.resource_pack_small";
        [SerializeField] private string _resourcePackMediumProductId = "com.planetbee.resource_pack_medium";
        [SerializeField] private string _resourcePackLargeProductId = "com.planetbee.resource_pack_large";

        private IStoreController _storeController;
        private IExtensionProvider _storeExtensionProvider;
        private bool _isInitialized = false;
        private bool _isInitializing = false;
        private string _pendingPurchaseId;
        private Action<IAPPurchaseResult> _purchaseCallback;

        public bool IsInitialized => _isInitialized;

        public event Action<string> OnPurchaseSucceeded;
        public event Action<string, string> OnPurchaseFailed;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized || _isInitializing) return;

            _isInitializing = true;

            var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());

            // Add all products
            builder.AddProduct(_removeAdsProductId, ProductType.NonConsumable);
            builder.AddProduct(_premiumPassProductId, ProductType.NonConsumable);
            builder.AddProduct(_cosmeticBundleProductId, ProductType.NonConsumable);
            builder.AddProduct(_resourcePackSmallProductId, ProductType.Consumable);
            builder.AddProduct(_resourcePackMediumProductId, ProductType.Consumable);
            builder.AddProduct(_resourcePackLargeProductId, ProductType.Consumable);

            await UnityPurchasing.Initialize(this, builder);

            // Wait for initialization
            var timeout = DateTime.Now.AddSeconds(30);
            while (!_isInitialized && DateTime.Now < timeout)
            {
                await Task.Yield();
            }

            _isInitializing = false;

            if (!_isInitialized)
            {
                Debug.LogError("[IAPManager] Initialization timed out");
            }
        }

        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            _storeController = controller;
            _storeExtensionProvider = extensions;
            _isInitialized = true;
            Debug.Log("[IAPManager] Unity IAP initialized successfully");

            // Log available products
            foreach (var product in controller.products.all)
            {
                Debug.Log($"[IAPManager] Product: {product.definition.id} - {product.metadata.localizedTitle} - {product.metadata.localizedPriceString}");
            }
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            _isInitialized = false;
            _isInitializing = false;
            Debug.LogError($"[IAPManager] Unity IAP initialization failed: {error}");
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            _isInitialized = false;
            _isInitializing = false;
            Debug.LogError($"[IAPManager] Unity IAP initialization failed: {error} - {message}");
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            var product = args.purchasedProduct;

            if (string.IsNullOrEmpty(product.receipt))
            {
                Debug.LogWarning("[IAPManager] Purchase has no receipt, may be sandbox/test");
                // In production, validate receipt with backend
                return PurchaseProcessingResult.Complete;
            }

            _pendingPurchaseId = product.transactionID;
            ValidatePurchaseWithBackendAsync(product);
            return PurchaseProcessingResult.Pending;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
        {
            Debug.LogError($"[IAPManager] Purchase failed: {product.definition.id} - {failureReason}");
            OnPurchaseFailed?.Invoke(product.definition.id, failureReason.ToString());
            _pendingPurchaseId = null;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
        {
            Debug.LogError($"[IAPManager] Purchase failed: {product.definition.id} - {failureDescription.reason} - {failureDescription.message}");
            OnPurchaseFailed?.Invoke(product.definition.id, $"{failureDescription.reason}: {failureDescription.message}");
            _pendingPurchaseId = null;
        }

        private async void ValidatePurchaseWithBackendAsync(Product product)
        {
            try
            {
                var networkManager = NetworkManager.Instance;
                if (!networkManager.IsAuthenticated)
                {
                    Debug.LogError("[IAPManager] Not authenticated, cannot validate purchase");
                    _storeController.ConfirmPendingPurchase(product);
                    _pendingPurchaseId = null;
                    return;
                }

                var receipt = product.receipt;
                var productId = product.definition.id;
                var price = product.metadata.localizedPrice;
                var currency = product.metadata.isoCurrencyCode;

                // Map Unity product ID to backend product type
                var backendProductId = MapToBackendProductId(productId);

                var validationRequest = new IAPValidationRequest
                {
                    purchaseId = product.transactionID,
                    productId = backendProductId,
                    price = price,
                    currency = currency,
                    signature = receipt
                };

                var response = await networkManager.PostAsync<IAPValidationResponse>("/api/iap/validate", validationRequest);

                if (response.valid)
                {
                    Debug.Log($"[IAPManager] Purchase validated: {productId}");
                    OnPurchaseSucceeded?.Invoke(productId);

                    // Apply grants locally
                    ApplyGrantsLocally(response.granted);

                    // Confirm purchase with store
                    _storeController.ConfirmPendingPurchase(product);
                }
                else
                {
                    Debug.LogError($"[IAPManager] Purchase validation failed: {response.error}");
                    OnPurchaseFailed?.Invoke(productId, response.error);
                    _storeController.ConfirmPendingPurchase(product); // Still confirm to avoid stuck purchases
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[IAPManager] Purchase validation error: {ex.Message}");
                OnPurchaseFailed?.Invoke(product.definition.id, ex.Message);
                // Don't confirm - let it retry
            }
            finally
            {
                _pendingPurchaseId = null;
            }
        }

        private string MapToBackendProductId(string unityProductId)
        {
            if (unityProductId == _removeAdsProductId) return "remove_ads";
            if (unityProductId == _premiumPassProductId) return "premium_pass";
            if (unityProductId == _cosmeticBundleProductId) return "cosmetic_bundle";
            if (unityProductId == _resourcePackSmallProductId) return "resource_pack_small";
            if (unityProductId == _resourcePackMediumProductId) return "resource_pack_medium";
            if (unityProductId == _resourcePackLargeProductId) return "resource_pack_large";
            return unityProductId;
        }

        private void ApplyGrantsLocally(IAPGrantResponse granted)
        {
            // Apply granted resources locally
            if (granted.honey > 0 || granted.pollen > 0 || granted.wax > 0)
            {
                // Update local economy - this would integrate with your colony system
                Debug.Log($"[IAPManager] Granted: Honey={granted.honey}, Pollen={granted.pollen}, Wax={granted.wax}");
            }

            if (granted.experience > 0)
            {
                Debug.Log($"[IAPManager] Granted experience: {granted.experience}");
            }

            if (!string.IsNullOrEmpty(granted.cosmeticId))
            {
                Debug.Log($"[IAPManager] Granted cosmetic: {granted.cosmeticId}");
                // Trigger cosmetic unlock
                CosmeticManager.Instance?.UnlockCosmetic(granted.cosmeticId);
            }
        }

        public void PurchaseProduct(string productId, Action<IAPPurchaseResult> callback = null)
        {
            if (!_isInitialized)
            {
                Debug.LogError("[IAPManager] Not initialized");
                callback?.Invoke(new IAPPurchaseResult { success = false, error = "IAP not initialized" });
                return;
            }

            var product = _storeController.products.WithID(productId);
            if (product == null)
            {
                Debug.LogError($"[IAPManager] Product not found: {productId}");
                callback?.Invoke(new IAPPurchaseResult { success = false, error = "Product not found" });
                return;
            }

            if (!product.availableToPurchase)
            {
                Debug.LogError($"[IAPManager] Product not available: {productId}");
                callback?.Invoke(new IAPPurchaseResult { success = false, error = "Product not available" });
                return;
            }

            _purchaseCallback = callback;
            _storeController.InitiatePurchase(product);
        }

        public Product GetProductInfo(string productId)
        {
            return _storeController?.products.WithID(productId);
        }

        public bool HasProduct(string productId)
        {
            var product = _storeController?.products.WithID(productId);
            return product != null && product.hasReceipt;
        }

        public async Task RestorePurchasesAsync()
        {
            if (!_isInitialized) return;

            // Apple App Store restore
#if UNITY_IOS
            var appleExtensions = _storeExtensionProvider.GetExtension<IAppleExtensions>();
            appleExtensions.RestoreTransactions(result =>
            {
                Debug.Log($"[IAPManager] Restore transactions: {result}");
            });
#elif UNITY_ANDROID
            var googleExtensions = _storeExtensionProvider.GetExtension<IGooglePlayStoreExtensions>();
            googleExtensions.RestoreTransactions(result =>
            {
                Debug.Log($"[IAPManager] Restore transactions: {result}");
            });
#endif
            await Task.Yield();
        }

        public async Task<IAPProductListResponse> GetAvailableProductsAsync()
        {
            var networkManager = NetworkManager.Instance;
            if (!networkManager.IsAuthenticated)
            {
                return new IAPProductListResponse { products = new List<IAPProductInfo>() };
            }

            return await networkManager.GetAsync<IAPProductListResponse>("/api/iap/products");
        }
    }

    [Serializable]
    public class IAPValidationRequest
    {
        public string purchaseId;
        public string productId;
        public float price;
        public string currency;
        public string signature;
    }

    [Serializable]
    public class IAPValidationResponse
    {
        public bool valid;
        public string purchaseId;
        public string userId;
        public string productId;
        public IAPGrantResponse granted;
        public string error;
        public string message;
    }

    [Serializable]
    public class IAPGrantResponse
    {
        public int honey;
        public int pollen;
        public int wax;
        public int experience;
        public string cosmeticId;
    }

    [Serializable]
    public class IAPPurchaseResult
    {
        public bool success;
        public string productId;
        public string error;
    }

    [Serializable]
    public class IAPProductListResponse
    {
        public List<IAPProductInfo> products;
    }

    [Serializable]
    public class IAPProductInfo
    {
        public string productId;
        public IAPGrantResponse grants;
    }
}
