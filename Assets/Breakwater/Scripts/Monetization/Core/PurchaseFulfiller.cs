// Lab 14 — PurchaseFulfiller.cs
using System.Collections.Generic;

// Product IDs must match the IDs you create in Google Play Console / App Store Connect EXACTLY.
public static class ShopIds
{
    public const string Coins100 = "coins_100";      // Consumable
    public const string Coins500 = "coins_500";      // Consumable
    public const string RemoveAds = "remove_ads";    // Non-consumable
}

// Decides what a product gives the player. Kept apart from Unity IAP so it can be unit-tested.
// It also remembers transaction IDs, so the same order is never granted twice.
public class PurchaseFulfiller
{
    readonly Wallet wallet;
    readonly HashSet<string> granted = new HashSet<string>();

    public PurchaseFulfiller(Wallet wallet) { this.wallet = wallet; }

    // Returns true if something was granted.
    public bool Grant(string productId, string transactionId)
    {
        if (!string.IsNullOrEmpty(transactionId) && !granted.Add(transactionId))
            return false;                                   // duplicate callback: already granted

        switch (productId)
        {
            case ShopIds.Coins100: wallet.AddCoins(100); return true;
            case ShopIds.Coins500: wallet.AddCoins(500); return true;
            case ShopIds.RemoveAds: wallet.RemoveAds(); return true;
            default: return false;                          // unknown product: grant nothing
        }
    }
}
