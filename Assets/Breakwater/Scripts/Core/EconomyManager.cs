using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages coins, ScriptableObject upgrades, exponential cost curves, and stat calculation.
/// </summary>
public class EconomyManager
{
    public IReadOnlyList<UpgradeData> Upgrades => upgrades;
    private readonly List<UpgradeData> upgrades = new List<UpgradeData>();
    private SaveData save;

    public int Wallet => save.wallet;

    public void Initialize(SaveData saveData)
    {
        save = saveData;
        upgrades.Clear();
        var loaded = Resources.LoadAll<UpgradeData>("Upgrades");
        Array.Sort(loaded, (a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
        upgrades.AddRange(loaded);
    }

    public int GetLevel(string upgradeId) => SaveSystem.GetUpgradeLevel(save, upgradeId);

    public int GetCost(UpgradeData data)
    {
        int lv = GetLevel(data.upgradeId);
        return data.CostAt(lv);
    }

    public bool CanAfford(UpgradeData data)
    {
        int lv = GetLevel(data.upgradeId);
        return lv < data.maxLevel && save.wallet >= data.CostAt(lv);
    }

    public bool TryPurchase(UpgradeData data)
    {
        int lv = GetLevel(data.upgradeId);
        if (lv >= data.maxLevel) return false;
        int cost = data.CostAt(lv);
        if (save.wallet < cost) return false;

        save.wallet -= cost;
        SaveSystem.SetUpgradeLevel(save, data.upgradeId, lv + 1);
        SaveSystem.Save(save);
        return true;
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;
        save.wallet += amount;
        save.totalCoinsEarned += amount;
        SaveSystem.Save(save);
    }

    public int TotalUpgradeLevels
    {
        get
        {
            int sum = 0;
            for (int i = 0; i < upgrades.Count; i++)
            {
                sum += GetLevel(upgrades[i].upgradeId);
            }
            return sum;
        }
    }

    public float SlingMultiplier => 1f + GetBonus("sling");
    public float MaxLaunchSpeed => 7.2f + GetBonus("engine");
    public float CruiseSpeed => Mathf.Clamp(7.4f + GetBonus("engine") * 0.40f, 7.4f, 9.45f);
    public int MaxHull => 1 + Mathf.RoundToInt(GetBonus("hull"));
    public float SteeringSpeed => 5.6f + GetBonus("sail");
    public float DragReductionFactor => Mathf.Clamp(1f - GetLevel("sail") * 0.04f, 0.65f, 1f);

    private float GetBonus(string id)
    {
        for (int i = 0; i < upgrades.Count; i++)
        {
            if (upgrades[i].upgradeId == id)
            {
                return upgrades[i].BonusAt(GetLevel(id));
            }
        }
        return 0f;
    }
}
