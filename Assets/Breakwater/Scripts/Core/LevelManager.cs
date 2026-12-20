using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages the 5 ScriptableObject levels, progression unlocking, star ratings, and best scores.
/// </summary>
public class LevelManager
{
    public IReadOnlyList<LevelData> Levels => levels;
    private readonly List<LevelData> levels = new List<LevelData>();
    private SaveData save;

    public int CurrentLevelIndex { get; set; } = 0;
    public int UnlockedLevel => save.unlockedLevel;
    public LevelData CurrentLevel => levels.Count > 0 ? levels[Mathf.Clamp(CurrentLevelIndex, 0, levels.Count - 1)] : null;

    public void Initialize(SaveData saveData)
    {
        save = saveData;
        levels.Clear();
        var loaded = Resources.LoadAll<LevelData>("Levels");
        Array.Sort(loaded, (a, b) => a.levelNumber.CompareTo(b.levelNumber));
        levels.AddRange(loaded);
        CurrentLevelIndex = Mathf.Clamp(save.unlockedLevel - 1, 0, Mathf.Max(0, levels.Count - 1));
    }

    public bool IsUnlocked(int index) => index + 1 <= save.unlockedLevel;
    public int GetStars(int index) => (index >= 0 && index < save.levelStars.Length) ? save.levelStars[index] : 0;
    public int GetBestScore(int index) => (index >= 0 && index < save.levelBestScores.Length) ? save.levelBestScores[index] : 0;
    public float GetBestDistance(int index) => (index >= 0 && index < save.levelBestDistances.Length) ? save.levelBestDistances[index] : 0f;

    public int TotalStars
    {
        get
        {
            int total = 0;
            for (int i = 0; i < save.levelStars.Length; i++) total += save.levelStars[i];
            return total;
        }
    }

    public bool RecordRun(int index, bool won, float distance, int stars, int score)
    {
        bool newRecord = false;
        save.totalRuns++;

        if (index >= 0 && index < levels.Count)
        {
            if (distance > save.levelBestDistances[index])
            {
                save.levelBestDistances[index] = distance;
            }
            if (score > save.levelBestScores[index])
            {
                save.levelBestScores[index] = score;
                newRecord = true;
            }
            if (stars > save.levelStars[index])
            {
                save.levelStars[index] = stars;
            }
            if (won && index + 2 > save.unlockedLevel)
            {
                save.unlockedLevel = Mathf.Min(levels.Count, index + 2);
            }
        }

        SaveSystem.Save(save);
        return newRecord;
    }
}
