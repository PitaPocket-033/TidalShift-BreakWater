// Lab 14 — Wallet.cs
using System;
using UnityEngine;

// Holds the player's soft currency and the "Remove Ads" flag, and saves them with PlayerPrefs.
// Plain C# class (not a MonoBehaviour) so the shop, the ads and the tests can all share it.
public class Wallet
{
    const string CoinsKey = "wallet_coins";
    const string NoAdsKey = "wallet_no_ads";

    public int Coins { get; private set; }
    public bool AdsRemoved { get; private set; }

    public event Action OnChanged;

    readonly bool persist;

    public Wallet(bool persist = true)
    {
        this.persist = persist;
        if (persist)
        {
            Coins = PlayerPrefs.GetInt(CoinsKey, 0);
            AdsRemoved = PlayerPrefs.GetInt(NoAdsKey, 0) == 1;
        }
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        Coins += amount;
        Save();
    }

    public bool TrySpend(int amount)
    {
        if (amount <= 0 || amount > Coins) return false;
        Coins -= amount;
        Save();
        return true;
    }

    public void RemoveAds()
    {
        if (AdsRemoved) return;
        AdsRemoved = true;
        Save();
    }

    void Save()
    {
        if (persist)
        {
            PlayerPrefs.SetInt(CoinsKey, Coins);
            PlayerPrefs.SetInt(NoAdsKey, AdsRemoved ? 1 : 0);
            PlayerPrefs.Save();
        }
        OnChanged?.Invoke();
    }
}
