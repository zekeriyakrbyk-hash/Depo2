import { Capacitor } from '@capacitor/core';

const crystalProducts = {
  neon_crystals_200: 200,
  neon_crystals_450: 450,
  neon_crystals_1000: 1000,
  neon_crystals_1650: 1650,
};

let sdkPromise;
let productsPromise;

async function getPurchases() {
  if (Capacitor.getPlatform() !== 'android') {
    throw new Error('Kristal paketleri Android uygulamasında satın alınabilir.');
  }

  const apiKey = import.meta.env.VITE_REVENUECAT_ANDROID_API_KEY?.trim();
  if (!apiKey) {
    throw new Error('Satın alma henüz hazır değil. RevenueCat Android anahtarı eklenmeli.');
  }

  // RevenueCat, yayın sürümünde test anahtarı görürse uygulamayı kapatır; bunu önceden engelle.
  if (apiKey.startsWith('test_') && import.meta.env.PROD) {
    throw new Error('Satın alma henüz hazır değil. Yayın sürümü için RevenueCat production (goog_) anahtarı gerekli.');
  }

  sdkPromise ??= import('@revenuecat/purchases-capacitor').then(async ({ Purchases }) => {
    await Purchases.configure({ apiKey });
    return Purchases;
  });
  return sdkPromise;
}

export async function getCrystalProducts() {
  if (!productsPromise) {
    productsPromise = (async () => {
      const Purchases = await getPurchases();
      const { products } = await Purchases.getProducts({
        productIdentifiers: Object.keys(crystalProducts),
        type: 'NON_SUBSCRIPTION',
      });
      return products;
    })();
    productsPromise.catch(() => { productsPromise = null; });
  }
  return productsPromise;
}

export async function purchaseCrystalProduct(identifier) {
  const products = await getCrystalProducts();
  const product = products.find(item => item.identifier === identifier);
  if (!product || !crystalProducts[identifier]) {
    throw new Error('Bu kristal paketi Google Play mağazasında bulunamadı.');
  }

  const Purchases = await getPurchases();
  const result = await Purchases.purchaseStoreProduct({ product });
  const crystals = crystalProducts[result.productIdentifier];
  if (!crystals) {
    throw new Error('Satın alma doğrulandı ancak paket tanınmadı; kristaller eklenmedi.');
  }
  return crystals;
}
