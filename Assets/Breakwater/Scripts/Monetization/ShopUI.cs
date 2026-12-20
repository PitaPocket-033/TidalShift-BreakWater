// Lab 14 — ShopUI.cs
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Connects the Shop panel buttons (100 Coins, 500 Coins, Remove Ads, Watch Ad, Privacy) to IAPManager & GameAds.
public class ShopUI : MonoBehaviour
{
    [SerializeField] TMP_Text coinsText;
    [SerializeField] Button coins100Button;
    [SerializeField] Button coins500Button;
    [SerializeField] Button removeAdsButton;
    [SerializeField] Button watchAdButton;
    [SerializeField] Button privacyButton;

    void OnEnable()
    {
        if (IAPManager.Instance != null)
        {
            IAPManager.Instance.Wallet.OnChanged += Refresh;
            Refresh();
        }
    }

    void OnDisable()
    {
        if (IAPManager.Instance != null)
            IAPManager.Instance.Wallet.OnChanged -= Refresh;
    }

    void Start()
    {
        if (coins100Button != null) coins100Button.onClick.AddListener(() => IAPManager.Instance?.Buy(ShopIds.Coins100));
        if (coins500Button != null) coins500Button.onClick.AddListener(() => IAPManager.Instance?.Buy(ShopIds.Coins500));
        if (removeAdsButton != null) removeAdsButton.onClick.AddListener(() => IAPManager.Instance?.Buy(ShopIds.RemoveAds));
        if (watchAdButton != null) watchAdButton.onClick.AddListener(() => GameAds.Instance?.OnWatchAdButton(Refresh));
        if (privacyButton != null) privacyButton.onClick.AddListener(() => GameAds.Instance?.OnPrivacyButton());
        Refresh();
    }

    public void Refresh()
    {
        var iap = IAPManager.Instance;
        if (iap != null && coinsText != null)
            coinsText.text = $"Coins: {iap.Wallet.Coins}";

        if (iap != null && iap.IsReady)
        {
            SetLabel(coins100Button, $"100 Coins ({iap.PriceOf(ShopIds.Coins100)})");
            SetLabel(coins500Button, $"500 Coins ({iap.PriceOf(ShopIds.Coins500)})");
            SetLabel(removeAdsButton, iap.Wallet.AdsRemoved ? "Ads Removed" : $"Remove Ads ({iap.PriceOf(ShopIds.RemoveAds)})");
            if (removeAdsButton != null) removeAdsButton.interactable = !iap.Wallet.AdsRemoved;
        }

        if (watchAdButton != null && GameAds.Instance != null)
            watchAdButton.interactable = GameAds.Instance.IsRewardedReady;
    }

    static void SetLabel(Button btn, string text)
    {
        if (btn == null) return;
        var tmp = btn.GetComponentInChildren<TMP_Text>();
        if (tmp != null) tmp.text = text;
    }
}
