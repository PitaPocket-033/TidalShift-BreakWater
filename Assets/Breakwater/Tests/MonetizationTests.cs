// Lab 14 — MonetizationTests.cs
using NUnit.Framework;

public class MonetizationTests
{
    Wallet wallet;
    FakeAdService ads;
    AdController ctrl;

    [SetUp]
    public void Setup()
    {
        wallet = new Wallet(persist: false);
        ads = new FakeAdService();
        ctrl = new AdController(ads, wallet, new AdFrequencyCapper(everyNLevels: 2, cooldownSeconds: 60));
    }

    [Test]
    public void Interstitial_RespectsLevelCountAndCooldown()
    {
        Assert.IsFalse(ctrl.TryShowInterstitial(0, null));    // level 1: too early
        Assert.IsTrue(ctrl.TryShowInterstitial(10, null));    // level 2: shown
        Assert.IsFalse(ctrl.TryShowInterstitial(20, null));   // level 3
        Assert.IsFalse(ctrl.TryShowInterstitial(30, null));   // level 4 but only 20 s since last ad
        Assert.IsTrue(ctrl.TryShowInterstitial(80, null));    // cooldown passed
        Assert.AreEqual(2, ads.InterstitialsShown);
    }

    [Test]
    public void RemoveAds_BlocksBannerAndInterstitial_ButNotRewarded()
    {
        var f = new PurchaseFulfiller(wallet);
        Assert.IsTrue(f.Grant(ShopIds.RemoveAds, "GPA.1"));
        ctrl.OnMenuOpened();
        Assert.IsFalse(ads.BannerVisible);
        ctrl.TryShowInterstitial(0, null);
        ctrl.TryShowInterstitial(100, null);
        Assert.AreEqual(0, ads.InterstitialsShown);
        Assert.IsTrue(ctrl.TryShowRewarded(50, null));
        Assert.AreEqual(50, wallet.Coins);
    }

    [Test]
    public void Rewarded_OnlyPaysWhenWatchedToEnd()
    {
        ads.UserWatchesToEnd = false;
        ctrl.TryShowRewarded(50, null);
        Assert.AreEqual(0, wallet.Coins);
        ads.UserWatchesToEnd = true;
        ctrl.TryShowRewarded(50, null);
        Assert.AreEqual(50, wallet.Coins);
    }

    [Test]
    public void Fulfiller_GrantsOncePerTransaction()
    {
        var f = new PurchaseFulfiller(wallet);
        Assert.IsTrue(f.Grant(ShopIds.Coins100, "GPA.7"));
        Assert.IsFalse(f.Grant(ShopIds.Coins100, "GPA.7"));   // same order delivered twice
        Assert.IsTrue(f.Grant(ShopIds.Coins500, "GPA.8"));
        Assert.IsFalse(f.Grant("unknown_id", "GPA.9"));
        Assert.AreEqual(600, wallet.Coins);
    }

    [Test]
    public void Wallet_CannotOverspend()
    {
        wallet.AddCoins(100);
        Assert.IsFalse(wallet.TrySpend(150));
        Assert.IsTrue(wallet.TrySpend(100));
        Assert.AreEqual(0, wallet.Coins);
    }
}
