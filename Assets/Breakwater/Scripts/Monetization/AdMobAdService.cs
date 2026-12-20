// Lab 14 — AdMobAdService.cs
// Needs the Google Mobile Ads Unity plugin (Section 5). Implements the IAdService interface of Section 7.
#if !UNITY_WEBGL
using System;
using System.Threading.Tasks;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine;

public class AdMobAdService : IAdService
{
    // Google's TEST ad unit IDs. Replace with your own only in the release build.
#if UNITY_ANDROID
    const string BannerId = "ca-app-pub-3940256099942544/9214589741";
    const string InterstitialId = "ca-app-pub-3940256099942544/1033173712";
    const string RewardedId = "ca-app-pub-3940256099942544/5224354917";
#elif UNITY_IPHONE
    const string BannerId = "ca-app-pub-3940256099942544/2435281174";
    const string InterstitialId = "ca-app-pub-3940256099942544/4411468910";
    const string RewardedId = "ca-app-pub-3940256099942544/1712485313";
#else
    const string BannerId = "unused", InterstitialId = "unused", RewardedId = "unused";
#endif

    BannerView banner;
    InterstitialAd interstitial;
    RewardedAd rewarded;
    int interstitialRetry, rewardedRetry;

    public bool IsInterstitialReady => interstitial != null && interstitial.CanShowAd();
    public bool IsRewardedReady => rewarded != null && rewarded.CanShowAd();

    public void Initialize(Action onReady)
    {
        MobileAds.Initialize(status => MobileAdsEventExecutor.ExecuteInUpdate(() =>
        {
            LoadInterstitial();
            LoadRewarded();
            onReady?.Invoke();
        }));
    }

    // ---------- banner
    public void ShowBanner()
    {
        if (banner == null)
        {
            AdSize size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(MobileAds.Utils.GetDeviceSafeWidth());
            banner = new BannerView(BannerId, size, AdPosition.Bottom);
            banner.LoadAd(new AdRequest());
        }
        banner.Show();
    }

    public void HideBanner() => banner?.Hide();

    // ---------- interstitial
    void LoadInterstitial()
    {
        interstitial?.Destroy();
        interstitial = null;
        InterstitialAd.Load(InterstitialId, new AdRequest(), (ad, error) =>
        {
            if (error != null || ad == null) { Retry(++interstitialRetry, LoadInterstitial); return; }
            interstitialRetry = 0;
            interstitial = ad;
        });
    }

    public void ShowInterstitial(Action onClosed)
    {
        var ad = interstitial;
        ad.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(() => { onClosed?.Invoke(); LoadInterstitial(); });
        ad.OnAdFullScreenContentFailed += e => MobileAdsEventExecutor.ExecuteInUpdate(() => { onClosed?.Invoke(); LoadInterstitial(); });
        ad.Show();
    }

    // ---------- rewarded
    void LoadRewarded()
    {
        rewarded?.Destroy();
        rewarded = null;
        RewardedAd.Load(RewardedId, new AdRequest(), (ad, error) =>
        {
            if (error != null || ad == null) { Retry(++rewardedRetry, LoadRewarded); return; }
            rewardedRetry = 0;
            rewarded = ad;
        });
    }

    public void ShowRewarded(Action onRewardEarned, Action onClosed)
    {
        var ad = rewarded;
        bool earned = false;
        ad.OnAdFullScreenContentClosed += () => MobileAdsEventExecutor.ExecuteInUpdate(() =>
        {
            if (earned) onRewardEarned?.Invoke();   // pay only if the video was watched to the end
            onClosed?.Invoke();
            LoadRewarded();
        });
        ad.OnAdFullScreenContentFailed += e => MobileAdsEventExecutor.ExecuteInUpdate(() => { onClosed?.Invoke(); LoadRewarded(); });
        ad.Show(reward => earned = true);
    }

    // 2, 4, 8 ... 64 seconds between attempts
    static void Retry(int attempt, Action load)
    {
        int seconds = (int)Math.Pow(2, Math.Min(6, attempt));
        MobileAdsEventExecutor.ExecuteInUpdate(async () => { await Task.Delay(seconds * 1000); load(); });
    }
}
#endif
