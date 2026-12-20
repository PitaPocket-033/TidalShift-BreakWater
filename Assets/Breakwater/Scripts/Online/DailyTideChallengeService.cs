// Ahmed Sajeel - 241976
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Live Online REST API feature (Course Topic: APIs & UnityWebRequest, Section 5.3).
/// Fetches real-time coastal harbor wind & weather from the public Open-Meteo HTTPS REST API
/// to compute today's Daily Tide Forecast, challenge seed, and Coin Bonus multiplier.
/// Gracefully degrades to cached/deterministic Offline Mode with a friendly status message when offline.
/// </summary>
public class DailyTideChallengeService : MonoBehaviour
{
    public static DailyTideChallengeService Instance { get; private set; }

    private const string EndpointUrl =
        "https://api.open-meteo.com/v1/forecast?latitude=24.86&longitude=67.01&current=wind_speed_10m,weather_code&timezone=auto";

    private const string PrefKeyWind = "Breakwater.Online.CachedWind";
    private const string PrefKeyCode = "Breakwater.Online.CachedWeatherCode";
    private const string PrefKeyDate = "Breakwater.Online.CachedDate";

    [Serializable]
    private class OpenMeteoResponse
    {
        public CurrentBlock current;
    }

    [Serializable]
    private class CurrentBlock
    {
        public string time;
        public float wind_speed_10m;
        public int weather_code;
    }

    public bool IsFetching { get; private set; }
    public bool IsOnlineSuccess { get; private set; }
    public string StatusBadge { get; private set; } = "CONNECTING...";
    public string ForecastSummary { get; private set; } = "Fetching live harbor tide forecast...";
    public float LiveWindKmh { get; private set; } = 12.0f;
    public int DailySeed { get; private set; }
    public float CoinBonusMultiplier { get; private set; } = 1.10f; // +10% offline, +15% to +30% live

    public event Action OnForecastUpdated;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DailySeed = ComputeDateSeed();
    }

    private void Start()
    {
        RefreshForecast();
    }

    public void RefreshForecast()
    {
        if (IsFetching) return;
        StartCoroutine(FetchLiveWeatherCoroutine());
    }

    private IEnumerator FetchLiveWeatherCoroutine()
    {
        IsFetching = true;
        StatusBadge = "SYNCING LIVE TIDE...";
        ForecastSummary = "Contacting Open-Meteo Marine REST API...";
        OnForecastUpdated?.Invoke();

        using (var req = UnityWebRequest.Get(EndpointUrl))
        {
            req.timeout = 7;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(req.downloadHandler.text))
            {
                try
                {
                    var parsed = JsonUtility.FromJson<OpenMeteoResponse>(req.downloadHandler.text);
                    if (parsed != null && parsed.current != null)
                    {
                        LiveWindKmh = Mathf.Clamp(parsed.current.wind_speed_10m, 0f, 120f);
                        int wCode = parsed.current.weather_code;
                        string dateTag = DateTime.UtcNow.ToString("yyyy-MM-dd");
                        DailySeed = ComputeDateSeed() ^ (Mathf.RoundToInt(LiveWindKmh * 10f) * 31);

                        // Stronger real-world harbor winds award higher live tide payout bonuses (+15% to +30%)
                        int bonusPct = LiveWindKmh >= 24f ? 30 : (LiveWindKmh >= 14f ? 20 : 15);
                        CoinBonusMultiplier = 1f + bonusPct / 100f;
                        IsOnlineSuccess = true;

                        PlayerPrefs.SetFloat(PrefKeyWind, LiveWindKmh);
                        PlayerPrefs.SetInt(PrefKeyCode, wCode);
                        PlayerPrefs.SetString(PrefKeyDate, dateTag);
                        PlayerPrefs.Save();

                        string cond = DescribeWeatherCode(wCode, LiveWindKmh);
                        StatusBadge = "LIVE ONLINE";
                        ForecastSummary = $"{cond} • Wind {LiveWindKmh:0.0} km/h • +{bonusPct}% Daily Coin Bonus (Seed #{DailySeed % 10000:0000})";
                        Debug.Log($"[DailyTideChallenge] Live REST forecast loaded: {ForecastSummary}");
                    }
                    else
                    {
                        ApplyOfflineFallback("Unexpected API payload");
                    }
                }
                catch (Exception ex)
                {
                    ApplyOfflineFallback($"Parse error: {ex.Message}");
                }
            }
            else
            {
                ApplyOfflineFallback(req.error);
            }
        }

        IsFetching = false;
        OnForecastUpdated?.Invoke();
    }

    private void ApplyOfflineFallback(string reason)
    {
        IsOnlineSuccess = false;
        DailySeed = ComputeDateSeed();

        bool hasCache = PlayerPrefs.HasKey(PrefKeyWind);
        LiveWindKmh = hasCache ? PlayerPrefs.GetFloat(PrefKeyWind, 11.5f) : 11.5f;
        int cachedCode = hasCache ? PlayerPrefs.GetInt(PrefKeyCode, 1) : 1;
        string cachedDate = PlayerPrefs.GetString(PrefKeyDate, "");

        CoinBonusMultiplier = 1.10f;
        StatusBadge = "OFFLINE MODE";
        ForecastSummary = hasCache
            ? $"Offline — Using cached forecast ({cachedDate}, {LiveWindKmh:0.0} km/h) • +10% Coin Bonus"
            : $"Offline — Local Tide Forecast active ({DescribeWeatherCode(cachedCode, LiveWindKmh)}) • +10% Coin Bonus";

        Debug.LogWarning($"[DailyTideChallenge] REST request unavailable ({reason}). Friendly offline mode active.");
    }

    private static int ComputeDateSeed()
    {
        var now = DateTime.UtcNow;
        return now.Year * 10000 + now.Month * 100 + now.Day;
    }

    private static string DescribeWeatherCode(int code, float windKmh)
    {
        if (code >= 95) return "Thunderstorm Swell";
        if (code >= 61) return "Coastal Rain Squall";
        if (code >= 45) return "Harbor Fog";
        if (windKmh >= 22f) return "High Gale Surge";
        if (code >= 1 && code <= 3) return "Partly Cloudy Sea";
        return "Clear Harbor Skies";
    }
}
