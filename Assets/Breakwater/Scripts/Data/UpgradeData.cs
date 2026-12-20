using UnityEngine;

/// <summary>
/// ScriptableObject defining one meta-progression ship upgrade and its exponential cost curve.
/// </summary>
[CreateAssetMenu(fileName = "NewUpgrade", menuName = "Breakwater/Upgrade Data")]
public class UpgradeData : ScriptableObject
{
    public string upgradeId = "sling";
    public string upgradeName = "Sling";
    [TextArea(1, 2)]
    public string description = "Increases launch multiplier.";
    public Color accentColor = new Color(1f, 0.7f, 0.13f);

    [Header("Economy & Scaling")]
    public int baseCost = 60;
    public float costGrowth = 1.55f;
    public float valuePerLevel = 0.1f;
    public int maxLevel = 8;
    public string statFormat = "+{0:0.#}%";

    /// <summary>
    /// Exponential upgrade cost at the given current level.
    /// </summary>
    public int CostAt(int level)
    {
        return Mathf.RoundToInt(baseCost * Mathf.Pow(costGrowth, level));
    }

    /// <summary>
    /// Total bonus value provided at the given upgrade level.
    /// </summary>
    public float BonusAt(int level)
    {
        return level * valuePerLevel;
    }
}
