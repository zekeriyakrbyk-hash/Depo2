import { Capacitor } from '@capacitor/core';
import {
  AdMob,
  AdmobConsentStatus,
  RewardAdPluginEvents,
} from '@capacitor-community/admob';

const TEST_REWARDED_ANDROID = 'ca-app-pub-3940256099942544/5224354917';
const TEST_INTERSTITIAL_ANDROID = 'ca-app-pub-3940256099942544/1033173712';
let initialization;

async function initializeAds() {
  if (!Capacitor.isNativePlatform()) {
    throw new Error('Reklamlar yalnızca Android uygulamasında kullanılabilir.');
  }

  initialization ??= (async () => {
    let consent = await AdMob.requestConsentInfo();
    if (consent.isConsentFormAvailable && consent.status === AdmobConsentStatus.REQUIRED) {
      consent = await AdMob.showConsentForm();
    }
    if (!consent.canRequestAds) throw new Error('Reklam izni alınmadı.');
    await AdMob.initialize();
  })();
  await initialization;
}

export async function showRewardedContinue() {
  await initializeAds();

  const adId = window.NEON_AD_CONFIG?.rewardedAndroid || TEST_REWARDED_ANDROID;
  await AdMob.prepareRewardVideoAd({ adId });

  return new Promise((resolve, reject) => {
    let rewardEarned = false;
    const listeners = [];
    const cleanup = async () => {
      await Promise.all(listeners.map(listener => listener.remove()));
    };

    Promise.all([
      AdMob.addListener(RewardAdPluginEvents.Rewarded, () => { rewardEarned = true; }),
      AdMob.addListener(RewardAdPluginEvents.Dismissed, async () => {
        await cleanup();
        if (rewardEarned) resolve(true);
        else reject(new Error('Ödül reklamı tamamlanmadı.'));
      }),
      AdMob.addListener(RewardAdPluginEvents.FailedToLoad, async error => {
        await cleanup();
        reject(new Error(error?.message || 'Reklam yüklenemedi.'));
      }),
      AdMob.addListener(RewardAdPluginEvents.FailedToShow, async error => {
        await cleanup();
        reject(new Error(error?.message || 'Reklam gösterilemedi.'));
      }),
    ]).then(handles => {
      listeners.push(...handles);
      return AdMob.showRewardVideoAd();
    }).catch(async error => {
      await cleanup();
      reject(error);
    });
  });
}

export async function showRadioCloseAd() {
  await initializeAds();
  const adId = window.NEON_AD_CONFIG?.interstitialAndroid || TEST_INTERSTITIAL_ANDROID;
  await AdMob.prepareInterstitial({ adId });
  await AdMob.showInterstitial();
}
