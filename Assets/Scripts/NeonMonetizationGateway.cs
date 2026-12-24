using System;
using UnityEngine;

namespace NeonSprint
{
    /// <summary>
    /// Safe integration boundary for AdMob and Google Play/RevenueCat.
    /// No rewards or purchases are granted by this class until a real SDK
    /// adapter reports a verified callback/receipt.
    /// </summary>
    public sealed class NeonMonetizationGateway : MonoBehaviour
    {
        public static NeonMonetizationGateway Instance { get; private set; }
        public event Action<string> StatusChanged;
        public event Action<bool> RewardedAdFinished;
        public event Action<bool> PurchaseFinished;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void ShowRewardedContinue()
        {
            StatusChanged?.Invoke("Ödüllü reklam SDK bağlantısı henüz yapılandırılmadı.");
            RewardedAdFinished?.Invoke(false);
        }

        public void ShowInterstitial(string placement)
        {
            // Intentionally no fake ad and no blocking gameplay when SDK is absent.
            StatusChanged?.Invoke("Reklam sağlayıcısı yapılandırılmadı.");
        }

        public void PurchaseCrystalPack(string productId)
        {
            if (productId != "neon_crystals_200" && productId != "neon_crystals_450" &&
                productId != "neon_crystals_1000" && productId != "neon_crystals_1650")
            {
                PurchaseFinished?.Invoke(false);
                StatusChanged?.Invoke("Bilinmeyen kristal paketi.");
                return;
            }
            // Never add currency here. A verified store receipt must be processed
            // by a concrete RevenueCat/Unity IAP adapter before credit is granted.
            PurchaseFinished?.Invoke(false);
            StatusChanged?.Invoke("Satın alma SDK'sı ve ürün kataloğu yapılandırılmalı.");
        }

        public void ApplyVerifiedCrystalPurchase(string productId)
        {
            var store = FindObjectOfType<NeonCosmeticStore>();
            if (!store) { StatusChanged?.Invoke("Mağaza bulunamadı."); return; }
            store.AddVerifiedPurchase(productId);
            StatusChanged?.Invoke("Doğrulanmış satın alma işlendi.");
        }
    }
}