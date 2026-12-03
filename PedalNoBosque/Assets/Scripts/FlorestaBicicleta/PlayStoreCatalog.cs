using System;
using UnityEngine;
#if UNITY_PURCHASING
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
#endif

namespace FlorestaBicicleta
{
    public enum StoreBundleKind
    {
        AccessoriesAndPuppy,
        OutfitsAndBiomes,
        FullNoAds
    }

    public readonly struct StoreBundleDef
    {
        public readonly StoreBundleKind kind;
        public readonly string productId;
        public readonly string title;
        public readonly string description;
        public readonly string fallbackPrice;

        public StoreBundleDef(StoreBundleKind kind, string productId, string title, string description, string fallbackPrice)
        {
            this.kind = kind;
            this.productId = productId;
            this.title = title;
            this.description = description;
            this.fallbackPrice = fallbackPrice;
        }
    }

    /// <summary>
    /// Catálogo e ponte de compras únicas (Non-Consumable) do Google Play para o Pedal no Bosque.
    /// Compila com zero dependências externas e ativa automaticamente o Google Play Billing
    /// quando o pacote "In-App Purchasing" (com.unity.purchasing / UNITY_PURCHASING) for instalado.
    /// </summary>
    public class PlayStoreCatalog : MonoBehaviour
#if UNITY_PURCHASING
        , IDetailedStoreListener
#endif
    {
        public const string SkuAccessoriesAndPuppy = "com.wisocki.florestabicicleta.pack_acessorios";
        public const string SkuOutfitsAndBiomes = "com.wisocki.florestabicicleta.pack_roupas_biomas";
        public const string SkuFullNoAds = "com.wisocki.florestabicicleta.full_sem_anuncios";

        private const string PrefKeyPrefix = "PedalNoBosque_IAP_";

        public static readonly StoreBundleDef[] Bundles =
        {
            new StoreBundleDef(
                StoreBundleKind.AccessoriesAndPuppy,
                SkuAccessoriesAndPuppy,
                "Pacote Bicicleta & Cachorrinho",
                "Desbloqueia todas as bicicletas, cestas, acessórios e roupinhas do cachorrinho.",
                "R$ 9,90"),
            new StoreBundleDef(
                StoreBundleKind.OutfitsAndBiomes,
                SkuOutfitsAndBiomes,
                "Pacote Roupas & Biomas Extras",
                "Libera todos os estilos da ciclista e o passe para áreas e biomas extras.",
                "R$ 12,90"),
            new StoreBundleDef(
                StoreBundleKind.FullNoAds,
                SkuFullNoAds,
                "Versão Completa Sem Anúncios",
                "Desbloqueia todos os pacotes acima de uma vez e remove anúncios permanentemente.",
                "R$ 19,90")
        };

        public static PlayStoreCatalog Instance { get; private set; }

        public event Action OnEntitlementsUpdated;
        public event Action<string> OnStoreFeedback;

#if UNITY_PURCHASING
        private IStoreController storeController;
        private IExtensionProvider storeExtensions;
        private bool initializing = false;
#endif

        public static bool IsBillingPackageEnabled
        {
            get
            {
#if UNITY_PURCHASING
                return true;
#else
                return false;
#endif
            }
        }

        public static PlayStoreCatalog EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("PlayStoreCatalog");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PlayStoreCatalog>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializePurchasingIfAvailable();
        }

        public void InitializePurchasingIfAvailable()
        {
#if UNITY_PURCHASING
            if (storeController != null || initializing) return;
            initializing = true;
            ConfigurationBuilder builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
            for (int i = 0; i < Bundles.Length; i++)
            {
                builder.AddProduct(Bundles[i].productId, ProductType.NonConsumable);
            }
            UnityPurchasing.Initialize(this, builder);
#endif
        }

        public static bool HasBundle(StoreBundleKind kind)
        {
            if (HasStoredSku(SkuFullNoAds)) return true;
            switch (kind)
            {
                case StoreBundleKind.AccessoriesAndPuppy: return HasStoredSku(SkuAccessoriesAndPuppy);
                case StoreBundleKind.OutfitsAndBiomes:    return HasStoredSku(SkuOutfitsAndBiomes);
                case StoreBundleKind.FullNoAds:           return HasStoredSku(SkuFullNoAds);
                default: return false;
            }
        }

        public static bool HasFullNoAds => HasStoredSku(SkuFullNoAds);
        public static bool HasExtraBiomesPass => HasBundle(StoreBundleKind.OutfitsAndBiomes);

        public string GetDisplayPrice(StoreBundleDef bundle)
        {
#if UNITY_PURCHASING
            if (storeController != null)
            {
                Product p = storeController.products.WithID(bundle.productId);
                if (p != null && p.availableToPurchase && !string.IsNullOrEmpty(p.metadata.localizedPriceString))
                    return p.metadata.localizedPriceString;
            }
#endif
            return bundle.fallbackPrice;
        }

        public void PurchaseBundle(StoreBundleKind kind)
        {
            StoreBundleDef def = GetBundleDef(kind);
            if (HasBundle(kind))
            {
                ApplyEntitlementsToProgress(PlayerProgressManager.Instance);
                OnStoreFeedback?.Invoke($"Pacote '{def.title}' já está ativo nesta conta!");
                return;
            }

#if UNITY_PURCHASING
            if (storeController == null)
            {
                InitializePurchasingIfAvailable();
                OnStoreFeedback?.Invoke("Conectando ao Google Play Billing... tente novamente em alguns segundos.");
                return;
            }

            Product product = storeController.products.WithID(def.productId);
            if (product != null && product.availableToPurchase)
            {
                storeController.InitiatePurchase(product);
            }
            else
            {
                OnStoreFeedback?.Invoke("Produto ainda não disponível no Google Play Console para este build.");
            }
#else
            OnStoreFeedback?.Invoke(
                "Loja pronta no código! Para cobrar via Google Play, instale o pacote 'In-App Purchasing' no Package Manager do Unity e cadastre o SKU no Play Console.");
#endif
        }

        public void RestorePurchases()
        {
#if UNITY_PURCHASING
            if (storeController == null)
            {
                InitializePurchasingIfAvailable();
                OnStoreFeedback?.Invoke("Conectando ao Google Play para restaurar compras...");
                return;
            }

            bool restoredAny = false;
            for (int i = 0; i < Bundles.Length; i++)
            {
                Product p = storeController.products.WithID(Bundles[i].productId);
                if (p != null && p.hasReceipt)
                {
                    GrantSku(Bundles[i].productId);
                    restoredAny = true;
                }
            }
            ApplyEntitlementsToProgress(PlayerProgressManager.Instance);
            OnEntitlementsUpdated?.Invoke();
            OnStoreFeedback?.Invoke(restoredAny
                ? "Compras restauradas com sucesso!"
                : "Nenhuma compra anterior encontrada nesta conta Google.");
#else
            ApplyEntitlementsToProgress(PlayerProgressManager.Instance);
            OnEntitlementsUpdated?.Invoke();
            OnStoreFeedback?.Invoke("Instale 'In-App Purchasing' no Package Manager para restaurar compras do Google Play.");
#endif
        }

        public static void ApplyEntitlementsToProgress(PlayerProgressManager pm)
        {
            if (pm == null || pm.Data == null) return;
            bool changed = false;

            if (HasBundle(StoreBundleKind.AccessoriesAndPuppy))
            {
                changed |= pm.UnlockCustomizationCategories(
                    CustomizationCategory.Bicicletas,
                    CustomizationCategory.Cestas,
                    CustomizationCategory.Acessorios,
                    CustomizationCategory.Cachorrinho);
            }

            if (HasBundle(StoreBundleKind.OutfitsAndBiomes))
            {
                changed |= pm.UnlockCustomizationCategories(CustomizationCategory.Personagem);
            }

            if (changed)
            {
                SaveSystem.Save(pm.Data);
            }
        }

        private static StoreBundleDef GetBundleDef(StoreBundleKind kind)
        {
            for (int i = 0; i < Bundles.Length; i++)
                if (Bundles[i].kind == kind) return Bundles[i];
            return Bundles[0];
        }

        private static bool HasStoredSku(string sku)
        {
            return PlayerPrefs.GetInt(PrefKeyPrefix + sku, 0) == 1;
        }

        private static void GrantSku(string sku)
        {
            PlayerPrefs.SetInt(PrefKeyPrefix + sku, 1);
            PlayerPrefs.Save();
        }

#if UNITY_PURCHASING
        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            storeController = controller;
            storeExtensions = extensions;
            initializing = false;

            for (int i = 0; i < Bundles.Length; i++)
            {
                Product p = controller.products.WithID(Bundles[i].productId);
                if (p != null && p.hasReceipt)
                    GrantSku(Bundles[i].productId);
            }
            ApplyEntitlementsToProgress(PlayerProgressManager.Instance);
            OnEntitlementsUpdated?.Invoke();
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            initializing = false;
            OnStoreFeedback?.Invoke($"Google Play Billing indisponível: {error}");
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            initializing = false;
            OnStoreFeedback?.Invoke($"Google Play Billing indisponível: {error} ({message})");
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            string id = args.purchasedProduct.definition.id;
            GrantSku(id);
            ApplyEntitlementsToProgress(PlayerProgressManager.Instance);
            OnEntitlementsUpdated?.Invoke();
            OnStoreFeedback?.Invoke("Compra confirmada! Pacote desbloqueado.");
            return PurchaseProcessingResult.Complete;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
        {
            OnStoreFeedback?.Invoke($"Compra não concluída ({failureReason}).");
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
        {
            OnStoreFeedback?.Invoke($"Compra não concluída ({failureDescription.reason}).");
        }
#endif
    }
}
