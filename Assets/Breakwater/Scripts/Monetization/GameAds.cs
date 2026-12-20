// Lab 14 — GameAds.cs
using System.Collections.Generic;
#if !UNITY_WEBGL
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif
using UnityEngine;

// The only MonoBehaviour that talks to the ad layer and UMP consent.
public class GameAds : MonoBehaviour
{
    public static GameAds Instance { get; private set; }

    AdController ads;
    IAdService service;

    public bool IsRewardedReady => service != null && service.IsRewardedReady;
#if !UNITY_WEBGL
    public bool CanShowPrivacyOptions =>
        ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
#else
    public bool CanShowPrivacyOptions => false;
#endif

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
#if UNITY_EDITOR || UNITY_WEBGL
        service = new FakeAdService();
        InitializeAds();
#else
        service = new AdMobAdService();
        RequestConsentThenInitialize();
#endif
    }

#if !UNITY_WEBGL
    void RequestConsentThenInitialize()
    {
        var request = new ConsentRequestParameters
        {
            // TESTING ONLY - remove ConsentDebugSettings before release
            ConsentDebugSettings = new ConsentDebugSettings
            {
                DebugGeography = DebugGeography.EEA,
                TestDeviceHashedIds = new List<string>()
            }
        };
        ConsentInformation.Update(request, OnConsentInfoUpdated);
    }

    void OnConsentInfoUpdated(FormError error)
    {
        if (error != null)
        {
            Debug.LogWarning("UMP update error: " + error.Message);
            return;
        }
        ConsentForm.LoadAndShowConsentFormIfRequired((FormError formError) =>
        {
            if (formError != null) Debug.LogWarning("UMP form error: " + formError.Message);
            Debug.Log($"CanRequestAds: {ConsentInformation.CanRequestAds()}");
            if (ConsentInformation.CanRequestAds())
                InitializeAds();
        });
    }
#endif

    void InitializeAds()
    {
        var wallet = IAPManager.Instance != null ? IAPManager.Instance.Wallet : new Wallet();
        wallet.OnChanged += () =>
        {
            if (wallet.AdsRemoved) service?.HideBanner();
        };
        service.Initialize(() => ads = new AdController(service, wallet, new AdFrequencyCapper(2, 60f)));
    }

    public void OnLevelComplete(System.Action onDone = null)
    {
        if (ads != null) ads.TryShowInterstitial(Time.unscaledTime, onDone);
        else onDone?.Invoke();
    }

    public void OnWatchAdButton(System.Action onClosed = null) =>
        ads?.TryShowRewarded(50, onClosed);

    public void OnMenuOpened() => ads?.OnMenuOpened();

    public void HideBanner() => service?.HideBanner();

    // Settings screen: let the player change their consent choice later
    public void OnPrivacyButton()
    {
#if !UNITY_WEBGL
        ConsentForm.ShowPrivacyOptionsForm((FormError e) =>
        {
            if (e != null) Debug.LogWarning("Privacy form error: " + e.Message);
        });
#endif
    }
}
