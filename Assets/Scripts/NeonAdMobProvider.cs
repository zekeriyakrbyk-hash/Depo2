using System;
using System.Threading;
using GoogleMobileAds.Api;
using UnityEngine;

namespace NeonSprint
{
    /// <summary>
    /// Google Mobile Ads adapter. Uses Google's test units only; no production ad IDs are embedded.
    /// The game's broad/family audience is treated as child-directed and under-age-of-consent.
    /// </summary>
    public sealed class NeonAdMobProvider : MonoBehaviour, INeonAdProvider
    {
#if UNITY_ANDROID
        const string InterstitialUnitId = "ca-app-pub-3940256099942544/1033173712";
        const string RewardedUnitId = "ca-app-pub-3940256099942544/5224354917";
#else
        const string InterstitialUnitId = "unused";
        const string RewardedUnitId = "unused";
#endif

        InterstitialAd interstitial;
        RewardedAd rewarded;
        SynchronizationContext unityContext;
        bool initialized;
        bool interstitialLoading;
        bool rewardedLoading;

        void Awake()
        {
            unityContext = SynchronizationContext.Current;
        }

        void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var requestConfiguration = new RequestConfiguration
            {
                TagForChildDirectedTreatment = TagForChildDirectedTreatment.True,
                TagForUnderAgeOfConsent = TagForUnderAgeOfConsent.True,
                MaxAdContentRating = MaxAdContentRating.G
            };
            MobileAds.SetRequestConfiguration(requestConfiguration);
            MobileAds.Initialize(status =>
            {
                RunOnUnityThread(() =>
                {
                    initialized = status != null;
                    if (!initialized)
                    {
                        Debug.LogError("[Neon Ads] Google Mobile Ads initialization failed.");
                        return;
                    }
                    Debug.Log("[Neon Ads] Initialized with child-safe request settings; test ads only.");
                    LoadInterstitial();
                    LoadRewarded();
                });
            });
#else
            Debug.Log("[Neon Ads] Live SDK requests are disabled outside Android device builds.");
#endif
        }

        public void ShowInterstitial(Action<bool> completed)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!initialized || interstitial == null || !interstitial.CanShowAd())
            {
                completed?.Invoke(false);
                LoadInterstitial();
                return;
            }

            InterstitialAd ad = interstitial;
            interstitial = null;
            bool finished = false;
            Action finish = () =>
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                completed?.Invoke(true);
                LoadInterstitial();
            };
            ad.OnAdFullScreenContentClosed += () => RunOnUnityThread(finish);
            ad.OnAdFullScreenContentFailed += error => RunOnUnityThread(() =>
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                completed?.Invoke(false);
                LoadInterstitial();
            });
            ad.Show();
#else
            completed?.Invoke(false);
#endif
        }

        public void ShowRewarded(Action<bool> rewardGranted)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!initialized || rewarded == null || !rewarded.CanShowAd())
            {
                rewardGranted?.Invoke(false);
                LoadRewarded();
                return;
            }

            RewardedAd ad = rewarded;
            rewarded = null;
            bool earned = false;
            bool finished = false;
            Action finish = () =>
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                rewardGranted?.Invoke(earned);
                LoadRewarded();
            };
            ad.OnAdFullScreenContentClosed += () => RunOnUnityThread(finish);
            ad.OnAdFullScreenContentFailed += error => RunOnUnityThread(() =>
            {
                if (finished) return;
                finished = true;
                ad.Destroy();
                rewardGranted?.Invoke(false);
                LoadRewarded();
            });
            ad.Show(reward => earned = true);
#else
            rewardGranted?.Invoke(false);
#endif
        }

        void LoadInterstitial()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!initialized || interstitialLoading || interstitial != null) return;
            interstitialLoading = true;
            InterstitialAd.Load(InterstitialUnitId, new AdRequest(), (ad, error) =>
            {
                RunOnUnityThread(() =>
                {
                    interstitialLoading = false;
                    if (error != null || ad == null)
                    {
                        Debug.LogWarning("[Neon Ads] Interstitial load failed: " + (error == null ? "unknown" : error.GetMessage()));
                        return;
                    }
                    interstitial = ad;
                });
            });
#endif
        }

        void LoadRewarded()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!initialized || rewardedLoading || rewarded != null) return;
            rewardedLoading = true;
            RewardedAd.Load(RewardedUnitId, new AdRequest(), (ad, error) =>
            {
                RunOnUnityThread(() =>
                {
                    rewardedLoading = false;
                    if (error != null || ad == null)
                    {
                        Debug.LogWarning("[Neon Ads] Rewarded load failed: " + (error == null ? "unknown" : error.GetMessage()));
                        return;
                    }
                    rewarded = ad;
                });
            });
#endif
        }

        void RunOnUnityThread(Action action)
        {
            if (action == null) return;
            if (unityContext == null) action();
            else unityContext.Post(_ => action(), null);
        }

        void OnDestroy()
        {
            if (interstitial != null) { interstitial.Destroy(); interstitial = null; }
            if (rewarded != null) { rewarded.Destroy(); rewarded = null; }
        }
    }
}