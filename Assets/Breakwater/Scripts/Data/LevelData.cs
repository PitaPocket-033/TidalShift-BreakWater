using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Serializable placement record for a coin, crate, or hazard along a level route.
/// </summary>
[Serializable]
public struct MarkerPlacement
{
    public Marker kind;
    public float x;
    public float z;
}

/// <summary>
/// Serializable tide-shift gate zone along a level route.
/// </summary>
[Serializable]
public struct TideGateZone
{
    public float startZ;
    public float endZ;
}

/// <summary>
/// ScriptableObject defining one playable course/zone, its wave physics, rewards, and layout.
/// </summary>
[CreateAssetMenu(fileName = "Level_01", menuName = "Breakwater/Level Data")]
public class LevelData : ScriptableObject
{
    public int levelNumber = 1;
    public string levelName = "Harbor Mouth";
    [TextArea(1, 2)]
    public string subtitle = "Calm cove with gentle reefs";

    [Header("Course & Physics")]
    public float length = 1480f;
    public float deceleration = 0.045f;
    public float waveAmplitude = 0.14f;
    public float waveFrequency = 1.8f;
    public float tideCooldown = 4.0f;
    public int tideCharges = 2;
    [Range(1, 5)]
    public int disasterCount = 1;

    [Header("Current Zone")]
    public float currentStart = 110f;
    public float currentEnd = 160f;
    public float lowCurrent = 0.65f;
    public float highCurrent = 2.4f;

    [Header("Rewards & Stars")]
    public float starTime = 48f;
    public int targetCoins = 3;
    public int finishBonus = 45;
    public float distanceRate = 0.35f;

    [Header("Atmosphere")]
    public Color skyColor = new Color(0.64f, 0.85f, 0.90f);
    public Color lowTideColor = new Color(0.05f, 0.49f, 0.57f);
    public Color highTideColor = new Color(0.04f, 0.35f, 0.58f);
    public Color coastColor = new Color(0.43f, 0.66f, 0.42f);

    [Header("Layout")]
    public List<TideGateZone> tideZones = new List<TideGateZone>();
    public List<MarkerPlacement> placements = new List<MarkerPlacement>();
}
