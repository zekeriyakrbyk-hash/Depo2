using System;
using System.Threading;
using GoogleMobileAds.Api;
using UnityEngine;

namespace NeonSprint
{
    /// <summary>
    /// Google Mobile Ads adapter. Uses Google's test units only; no production ad IDs are embedded.
    /// The game's broad/family audience receives child-directed ad treatment and a G content rating.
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
            try
            {
                var requestConfiguration = new RequestConfiguration
                {
                    AgeRestrictedTreatment = AgeRestrictedTreatment.Child,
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
                            Debug.LogError("[Neon Ads] Google Mobile Ads initialization failed; gameplay continues without ads.");
                            return;
                        }
                        Debug.Log("[Neon Ads] Initialized with child-safe request settings; test ads only.");
                        LoadInterstitial();
                        LoadRewarded();
                    });
                });
            }
            catch (Exception ex)
            {
                initialized = false;
                Debug.LogWarning("[Neon Ads] Initialization exception; ads disabled for this session: " + ex.Message);
            }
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
                SafeDestroy(ad);
                completed?.Invoke(true);
                LoadInterstitial();
            };
            ad.OnAdFullScreenContentClosed += () => RunOnUnityThread(finish);
            ad.OnAdFullScreenContentFailed += error => RunOnUnityThread(() =>
            {
                if (finished) return;
                finished = true;
                SafeDestroy(ad);
                completed?.Invoke(false);
                LoadInterstitial();
            });
            try
            {
                ad.Show();
            }
            catch (Exception ex)
            {
                finished = true;
                try { SafeDestroy(ad); } catch { }
                Debug.LogWarning("[Neon Ads] Interstitial show exception; gameplay continues: " + ex.Message);
                completed?.Invoke(false);
                LoadInterstitial();
            }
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
                SafeDestroy(ad);
                rewardGranted?.Invoke(earned);
                LoadRewarded();
            };
            ad.OnAdFullScreenContentClosed += () => RunOnUnityThread(finish);
            ad.OnAdFullScreenContentFailed += error => RunOnUnityThread(() =>
            {
                if (finished) return;
                finished = true;
                SafeDestroy(ad);
                rewardGranted?.Invoke(false);
                LoadRewarded();
            });
            try
            {
                ad.Show(reward => earned = true);
            }
            catch (Exception ex)
            {
                finished = true;
                try { SafeDestroy(ad); } catch { }
                Debug.LogWarning("[Neon Ads] Rewarded show exception; no reward granted: " + ex.Message);
                rewardGranted?.Invoke(false);
                LoadRewarded();
            }
#else
            rewardGranted?.Invoke(false);
#endif
        }

        void LoadInterstitial()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!initialized || interstitialLoading || interstitial != null) return;
            interstitialLoading = true;
            try
            {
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
            }
            catch (Exception ex)
            {
                interstitialLoading = false;
                Debug.LogWarning("[Neon Ads] Interstitial request exception; ignored: " + ex.Message);
            }
#endif
        }

        void LoadRewarded()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!initialized || rewardedLoading || rewarded != null) return;
            rewardedLoading = true;
            try
            {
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
            }
            catch (Exception ex)
            {
                rewardedLoading = false;
                Debug.LogWarning("[Neon Ads] Rewarded request exception; ignored: " + ex.Message);
            }
#endif
        }

        static void SafeDestroy(InterstitialAd ad)
        {
            if (ad == null) return;
            try { ad.Destroy(); }
            catch (Exception ex) { Debug.LogWarning("[Neon Ads] Interstitial cleanup warning: " + ex.Message); }
        }

        static void SafeDestroy(RewardedAd ad)
        {
            if (ad == null) return;
            try { ad.Destroy(); }
            catch (Exception ex) { Debug.LogWarning("[Neon Ads] Rewarded cleanup warning: " + ex.Message); }
        }

        void RunOnUnityThread(Action action)
        {
            if (action == null) return;
            if (unityContext == null) action();
            else unityContext.Post(_ => action(), null);
        }

        void OnDestroy()
        {
            if (interstitial != null) { SafeDestroy(interstitial); interstitial = null; }
            if (rewarded != null) { SafeDestroy(rewarded); rewarded = null; }
        }
    }
}