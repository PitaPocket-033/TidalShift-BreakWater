// Lab 14 — AdService.cs
using System;
using UnityEngine;

// One interface for every ad network. AdMobAdService, MaxAdService and FakeAdService all implement it,
// so the game code never changes when you switch networks.
public interface IAdService
{
    void Initialize(Action onReady);
    bool IsInterstitialReady { get; }
    bool IsRewardedReady { get; }
    void ShowBanner();
    void HideBanner();
    void ShowInterstitial(Action onClosed);
    void ShowRewarded(Action onRewardEarned, Action onClosed);
}

// Limits interstitials: one after every N finished levels, and never twice inside 'cooldownSeconds'.
public class AdFrequencyCapper
{
    readonly int everyNLevels;
    readonly float cooldownSeconds;
    int levelsSinceAd;
    float lastShownTime = float.NegativeInfinity;

    public AdFrequencyCapper(int everyNLevels, float cooldownSeconds)
    {
        this.everyNLevels = Mathf.Max(1, everyNLevels);
        this.cooldownSeconds = cooldownSeconds;
    }

    public void LevelCompleted() => levelsSinceAd++;

    public bool CanShow(float now) =>
        levelsSinceAd >= everyNLevels && now - lastShownTime >= cooldownSeconds;

    public void MarkShown(float now) { levelsSinceAd = 0; lastShownTime = now; }
}

// Game-facing ad logic: frequency cap, Remove Ads gate, reward only when earned.
public class AdController
{
    readonly IAdService ads;
    readonly Wallet wallet;
    readonly AdFrequencyCapper capper;

    public AdController(IAdService ads, Wallet wallet, AdFrequencyCapper capper)
    { this.ads = ads; this.wallet = wallet; this.capper = capper; }

    public void OnMenuOpened() { if (!wallet.AdsRemoved) ads.ShowBanner(); }

    // Call at a natural break (level complete), never in the middle of gameplay.
    public bool TryShowInterstitial(float now, Action onDone)
    {
        capper.LevelCompleted();
        if (wallet.AdsRemoved || !ads.IsInterstitialReady || !capper.CanShow(now)) { onDone?.Invoke(); return false; }
        capper.MarkShown(now);
        ads.HideBanner();
        ads.ShowInterstitial(onDone);
        return true;
    }

    // Rewarded ads stay available after Remove Ads: the player chooses to watch them.
    public bool TryShowRewarded(int coins, Action onClosed)
    {
        if (!ads.IsRewardedReady) return false;
        ads.ShowRewarded(() => wallet.AddCoins(coins), onClosed);
        return true;
    }
}

// Editor stand-in so the game runs without any SDK. Tests drive it by hand.
public class FakeAdService : IAdService
{
    public bool BannerVisible { get; private set; }
    public int InterstitialsShown { get; private set; }
    public bool IsInterstitialReady { get; set; } = true;
    public bool IsRewardedReady { get; set; } = true;
    public bool UserWatchesToEnd { get; set; } = true;

    public void Initialize(Action onReady) => onReady?.Invoke();
    public void ShowBanner() => BannerVisible = true;
    public void HideBanner() => BannerVisible = false;

    public void ShowInterstitial(Action onClosed) { InterstitialsShown++; onClosed?.Invoke(); }

    public void ShowRewarded(Action onRewardEarned, Action onClosed)
    {
        if (UserWatchesToEnd) onRewardEarned?.Invoke();
        onClosed?.Invoke();
    }
}
