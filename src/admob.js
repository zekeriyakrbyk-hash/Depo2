
import { Capacitor } from '@capacitor/core';
import {
  AdMob,
  AdmobConsentStatus,
  RewardAdPluginEvents,
} from '@capacitor-community/admob';

// Kapalı testte gerçek reklamlar kapalı kalacak.
const ENABLE_PRODUCTION_ADS = false;

// Google test reklam kimlikleri
const TEST_REWARDED_ANDROID =
  'ca-app-pub-3940256099942544/5224354917';

const TEST_INTERSTITIAL_ANDROID =
  'ca-app-pub-3940256099942544/1033173712';

let initialization;
let interstitialInProgress = false;

function getAdId(type) {
  if (!ENABLE_PRODUCTION_ADS) {
    return type === 'rewarded'
      ? TEST_REWARDED_ANDROID
      : TEST_INTERSTITIAL_ANDROID;
  }

  const config = window.NEON_AD_CONFIG || {};
  const id = type === 'rewarded'
    ? config.rewardedAndroid
    : config.interstitialAndroid;

  if (
    typeof id !== 'string' ||
    !id.startsWith('ca-app-pub-') ||
    !id.includes('/')
  ) {
    throw new Error('Reklam kimliği geçersiz.');
  }

  return id;
}

async function initializeAds() {
  if (!Capacitor.isNativePlatform()) {
    throw new Error('Reklamlar yalnızca Android uygulamasında kullanılabilir.');
  }

  if (!initialization) {
    initialization = (async () => {
      let consent = await AdMob.requestConsentInfo();

      if (
        consent.isConsentFormAvailable &&
        consent.status === AdmobConsentStatus.REQUIRED
      ) {
        consent = await AdMob.showConsentForm();
      }

      if (!consent.canRequestAds) {
        throw new Error('Reklam izni alınmadı.');
      }

      await AdMob.initialize();
    })().catch(error => {
      initialization = undefined;
      throw error;
    });
  }

  await initialization;
}

async function showInterstitialAd() {
  if (interstitialInProgress) return false;

  interstitialInProgress = true;

  try {
    await initializeAds();

    const adId = getAdId('interstitial');

    await AdMob.prepareInterstitial({ adId });
    await AdMob.showInterstitial();

    return true;
  } finally {
    interstitialInProgress = false;
  }
}

// İlk açılış ve koşu öncesi reklamı
export async function showRunInterstitial() {
  try {
    return await showInterstitialAd();
  } catch (error) {
    console.warn('Koşu reklamı gösterilemedi:', error);
    return false;
  }
}

// Radyo kapatma reklamı
export async function showRadioCloseAd() {
  try {
    return await showInterstitialAd();
  } catch (error) {
    console.warn('Radyo reklamı gösterilemedi:', error);
    return false;
  }
}

// Ödüllü devam reklamı
export async function showRewardedContinue() {
  await initializeAds();

  const adId = getAdId('rewarded');

  await AdMob.prepareRewardVideoAd({ adId });

  return new Promise((resolve, reject) => {
    let rewardEarned = false;
    let settled = false;
    const listeners = [];

    const cleanup = async () => {
      await Promise.all(
        listeners.map(listener =>
          listener.remove().catch(() => {})
        )
      );
    };

    const finish = async (success, result) => {
      if (settled) return;
      settled = true;
      await cleanup();

      if (success) resolve(result);
      else reject(result);
    };

    Promise.all([
      AdMob.addListener(
        RewardAdPluginEvents.Rewarded,
        () => {
          rewardEarned = true;
        }
      ),

      AdMob.addListener(
        RewardAdPluginEvents.Dismissed,
        async () => {
          if (rewardEarned) {
            await finish(true, true);
          } else {
            await finish(
              false,
              new Error('Ödül reklamı tamamlanmadı.')
            );
          }
        }
      ),

      AdMob.addListener(
        RewardAdPluginEvents.FailedToLoad,
        async error => {
          await finish(
            false,
            new Error(error?.message || 'Reklam yüklenemedi.')
          );
        }
      ),

      AdMob.addListener(
        RewardAdPluginEvents.FailedToShow,
        async error => {
          await finish(
            false,
            new Error(error?.message || 'Reklam gösterilemedi.')
          );
        }
      ),
    ])
      .then(async handles => {
        listeners.push(...handles);
        await AdMob.showRewardVideoAd();
      })
      .catch(async error => {
        await finish(false, error);
      });
  });
}
