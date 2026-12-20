using UnityEngine;

public class HarborRules : MonoBehaviour
{
    [Header("Route and launch")]
    public float length = 1480f, halfWidth = 8f, minimumPull = .035f, fullPull = .24f;
    public float weakLaunch = 6.2f, fullLaunch = 10.5f, baseCruiseSpeed = 7.4f, deceleration = .043f, stopSpeed = .55f, stopDelay = .8f;
    [Header("Water and handling")]
    public float amplitude = .16f, waveLengthFactor = .52f, waveFrequency = 1.8f, spring = 22f, damping = 8f;
    public float steering = 5.6f, response = 7.5f, lowCurrent = .65f, highCurrent = 2.4f;
    public float currentStart = 420f, currentEnd = 960f;
    public float tideCooldown = 4.0f;
    public int shifts = 2;
    [Header("Items and economy")]
    public float hopTime = 1.15f, hopRecovery = 1.35f, hopHeight = 4.2f, bombRange = 22f, bombLane = 3.2f;
    public float lowTideWaterY = -0.65f, highTideWaterY = 1.45f, tideTransitionTime = 0.72f;
    public float distanceRate = .08f, costGrowth = 1.5f, tierBonus = .08f, starTime = 195f;
    public int pickupReward = 5, finishBonus = 60, firstCost = 80, maxTier = 5;
    public float Height(float x, float z, float t) => amplitude * Mathf.Sin(z * waveLengthFactor + x * .14f - t * waveFrequency);
}
