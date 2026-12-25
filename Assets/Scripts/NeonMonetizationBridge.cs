using System;
using UnityEngine;

namespace NeonSprint
{
    public interface INeonAdProvider
    {
        void ShowInterstitial(Action<bool> completed);
        void ShowRewarded(Action<bool> rewardGranted);
    }

    public interface INeonPurchaseProvider
    {
        void Purchase(string productId, Action<bool, string> completed);
        void Restore(Action<bool, string> completed);
    }

    public sealed class NeonMonetizationBridge : MonoBehaviour
    {
        public event Action<string> StatusChanged;
        INeonAdProvider ads;
        INeonPurchaseProvider purchases;

        void Awake()
        {
            MonoBehaviour[] components = GetComponents<MonoBehaviour>();
            foreach (var component in components)
            {
                if (component is INeonAdProvider) ads = (INeonAdProvider)component;
                if (component is INeonPurchaseProvider) purchases = (INeonPurchaseProvider)component;
            }

            // Attach the real Google Mobile Ads adapter automatically to this scene object.
            if (ads == null)
            {
                NeonAdMobProvider provider = GetComponent<NeonAdMobProvider>();
                if (provider == null) provider = gameObject.AddComponent<NeonAdMobProvider>();
                ads = provider;
            }
        }

        public void ShowInterstitial(Action<bool> completed = null)
        {
            if (ads == null)
            {
                StatusChanged?.Invoke("AdMob sağlayıcısı bulunamadı.");
                completed?.Invoke(false);
                return;
            }
            ads.ShowInterstitial(ok =>
            {
                StatusChanged?.Invoke(ok ? "Test reklamı kapatıldı." : "Reklam hazır değil veya gösterilemedi.");
                completed?.Invoke(ok);
            });
        }

        public void ShowRewarded(Action rewardGranted)
        {
            if (ads == null) { StatusChanged?.Invoke("AdMob sağlayıcısı bulunamadı; ödül verilmedi."); return; }
            ads.ShowRewarded(ok =>
            {
                if (ok) rewardGranted?.Invoke();
                StatusChanged?.Invoke(ok ? "Ödüllü reklam doğrulandı." : "Ödül doğrulanamadı.");
            });
        }

        public void UnlockCosmeticWithRewardedAd(string cosmeticId, NeonCosmeticStore store)
        {
            if (store == null) { StatusChanged?.Invoke("Mağaza bulunamadı."); return; }
            if (store.IsOwned(cosmeticId)) { StatusChanged?.Invoke("Bu görünüm zaten açık."); return; }
            if (store.RewardedAdsUsedToday >= NeonCosmeticStore.MaxCosmeticRewardAdsPerDay)
            { StatusChanged?.Invoke("Günlük reklamla açma sınırı doldu."); return; }
            if (ads == null) { StatusChanged?.Invoke("Ödüllü reklam sağlayıcısı bağlı değil; görünüm açılmadı."); return; }

            ads.ShowRewarded(ok =>
            {
                if (!ok) { StatusChanged?.Invoke("Reklam ödülü doğrulanmadı; görünüm açılmadı."); return; }
                string result;
                bool granted = store.UnlockWithRewardedAd(cosmeticId, out result);
                StatusChanged?.Invoke(granted ? result : "Reklam tamamlandı ancak ödül açılamadı: " + result);
            });
        }

        public void BuyCrystals(string productId, NeonCosmeticStore store)
        {
            if (store == null) { StatusChanged?.Invoke("Mağaza bulunamadı."); return; }
            if (purchases == null) { StatusChanged?.Invoke("Google Play Billing / Unity IAP henüz bağlanmadı; satın alma başlatılmadı."); return; }
            purchases.Purchase(productId, (ok, receipt) =>
            {
                if (!ok) { StatusChanged?.Invoke("Satın alma tamamlanmadı."); return; }
                store.AddVerifiedPurchase(productId);
                StatusChanged?.Invoke("Satın alma doğrulandı.");
            });
        }

        public void RestorePurchases()
        {
            if (purchases == null) { StatusChanged?.Invoke("Satın alma sağlayıcısı henüz bağlanmadı."); return; }
            purchases.Restore((ok, message) => StatusChanged?.Invoke(ok ? "Satın almalar geri yüklendi." : message));
        }
    }
}