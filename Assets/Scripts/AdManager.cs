// To enable: import Google Mobile Ads .unitypackage, then add HAS_GOOGLE_ADS
// to Project Settings > Player > Scripting Define Symbols for each platform.

using System;
using UnityEngine;
#if HAS_GOOGLE_ADS
using GoogleMobileAds.Api;
#endif

/// <summary>
/// DOD pattern: static class managing AdMob rewarded video ads.
/// Init once in Game.Awake(). Pre-loads ads automatically.
/// Game calls ShowRewardedAd with success/failure callbacks.
///
/// When HAS_GOOGLE_ADS is not defined, ShowRewardedAd simulates
/// success immediately so the flow can be tested without the SDK.
/// </summary>
public static class AdManager
{
#if HAS_GOOGLE_ADS
    #if UNITY_ANDROID
    const string REWARDED_AD_UNIT_ID = "ca-app-pub-2715576489475489/9283703152";
    #elif UNITY_IOS
    const string REWARDED_AD_UNIT_ID = "ca-app-pub-2715576489475489/4972923052";
    #else
    const string REWARDED_AD_UNIT_ID = "unused";
    #endif

    static RewardedAd s_rewardedAd;
    static bool s_initialized;
    static Action s_onSuccess;
    static Action s_onFailure;
#endif

    public static bool IsAdLoaded
    {
        get
        {
#if HAS_GOOGLE_ADS
            return s_rewardedAd != null && s_rewardedAd.CanShowAd();
#else
            return true; // simulated
#endif
        }
    }

    public static void Init()
    {
#if HAS_GOOGLE_ADS
        if (s_initialized) return;
        s_initialized = true;

#if UNITY_IOS && !UNITY_EDITOR
        // Request ATT permission BEFORE initializing AdMob.
        // This must happen first so the IDFA is available when ads load.
        ATTHelper.RequestTracking(() =>
        {
            Debug.Log("[AdManager] ATT response received — initializing AdMob");
            initAdMob();
        });
#else
        initAdMob();
#endif
#else
        Debug.Log("[AdManager] HAS_GOOGLE_ADS not defined — ads will simulate success");
#endif
    }

#if HAS_GOOGLE_ADS
    static void initAdMob()
    {
        MobileAds.Initialize(status =>
        {
            Debug.Log("[AdManager] SDK initialized");
            LoadRewardedAd();
        });
    }
#endif

    public static void LoadRewardedAd()
    {
#if HAS_GOOGLE_ADS
        if (s_rewardedAd != null)
        {
            s_rewardedAd.Destroy();
            s_rewardedAd = null;
        }

        var request = new AdRequest();
        RewardedAd.Load(REWARDED_AD_UNIT_ID, request, (ad, error) =>
        {
            if (error != null)
            {
                Debug.LogWarning($"[AdManager] Failed to load rewarded ad: {error}");
                return;
            }
            Debug.Log("[AdManager] Rewarded ad loaded");
            s_rewardedAd = ad;

            s_rewardedAd.OnAdFullScreenContentClosed += () =>
            {
                Debug.Log("[AdManager] Ad closed — loading next");
                LoadRewardedAd();
            };

            s_rewardedAd.OnAdFullScreenContentFailed += (adError) =>
            {
                Debug.LogWarning($"[AdManager] Ad failed to show: {adError}");
                s_onFailure?.Invoke();
                s_onFailure = null;
                s_onSuccess = null;
                LoadRewardedAd();
            };
        });
#endif
    }

    /// <summary>
    /// Shows a rewarded video ad. Calls onSuccess when the user earns the reward,
    /// or onFailure if the ad isn't loaded or the user dismisses early.
    /// Without HAS_GOOGLE_ADS, simulates success immediately for testing.
    /// </summary>
    public static void ShowRewardedAd(Action onSuccess, Action onFailure)
    {
#if HAS_GOOGLE_ADS
        if (s_rewardedAd != null && s_rewardedAd.CanShowAd())
        {
            s_onSuccess = onSuccess;
            s_onFailure = onFailure;

            s_rewardedAd.Show(reward =>
            {
                Debug.Log($"[AdManager] Reward earned: {reward.Amount} {reward.Type}");
                s_onSuccess?.Invoke();
                s_onSuccess = null;
                s_onFailure = null;
            });
        }
        else
        {
            Debug.LogWarning("[AdManager] No ad loaded — calling failure");
            onFailure?.Invoke();
        }
#else
        Debug.Log("[AdManager] Simulating ad success");
        onSuccess?.Invoke();
#endif
    }
}
