using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Serializable entry mapping an upgrade ID to its current purchased level.
/// </summary>
[Serializable]
public class UpgradeSaveEntry
{
    public string id;
    public int level;
}

/// <summary>
/// Full persistent save payload serialized to JSON.
/// </summary>
[Serializable]
public class SaveData
{
    public int wallet = 0;
    public int unlockedLevel = 1;
    public int[] levelStars = new int[10];
    public int[] levelBestScores = new int[10];
    public float[] levelBestDistances = new float[10];
    public List<UpgradeSaveEntry> upgrades = new List<UpgradeSaveEntry>();

    public float masterVolume = 0.9f;
    public float musicVolume = 0.7f;
    public float sfxVolume = 0.9f;

    public int totalRuns = 0;
    public int totalCoinsEarned = 0;
}

/// <summary>
/// Handles atomic JSON persistence to Application.persistentDataPath and legacy PlayerPrefs migration.
/// </summary>
public static class SaveSystem
{
    private const string FileName = "breakwater_save.json";
    private const int LevelCount = 10;

    public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

    public static SaveData Load()
    {
        SaveData data = null;
        string path = SavePath;

        if (File.Exists(path))
        {
            try
            {
                string json = File.ReadAllText(path);
                if (!string.IsNullOrEmpty(json))
                {
                    data = JsonUtility.FromJson<SaveData>(json);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Failed reading save file, creating fresh profile: {ex.Message}");
            }
        }

        if (data == null)
        {
            data = CreateDefaultWithLegacyMigration();
            Save(data);
        }

        EnsureArraySizes(data);
        if (PlayerPrefs.HasKey("Breakwater.MasterVolume"))
        {
            data.masterVolume = PlayerPrefs.GetFloat("Breakwater.MasterVolume", 0.9f);
            data.musicVolume = PlayerPrefs.GetFloat("Breakwater.MusicVolume", 0.7f);
            data.sfxVolume = PlayerPrefs.GetFloat("Breakwater.SFXVolume", 0.9f);
        }
        return data;
    }

    public static void Save(SaveData data)
    {
        if (data == null) return;
        EnsureArraySizes(data);

        try
        {
            string dir = Path.GetDirectoryName(SavePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonUtility.ToJson(data, true);
            string tempPath = SavePath + ".tmp";
            File.WriteAllText(tempPath, json);
            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
            }
            File.Move(tempPath, SavePath);

            // Mirror audio & user settings to PlayerPrefs (Course Topic: UI & PlayerPrefs)
            PlayerPrefs.SetFloat("Breakwater.MasterVolume", data.masterVolume);
            PlayerPrefs.SetFloat("Breakwater.MusicVolume", data.musicVolume);
            PlayerPrefs.SetFloat("Breakwater.SFXVolume", data.sfxVolume);
            PlayerPrefs.SetInt("Breakwater.UnlockedLevel", data.unlockedLevel);
            PlayerPrefs.Save();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveSystem] Error saving JSON: {ex.Message}");
        }
    }

    public static SaveData ResetAll()
    {
        var fresh = new SaveData();
        EnsureArraySizes(fresh);
        Save(fresh);
        return fresh;
    }

    public static int GetUpgradeLevel(SaveData data, string id)
    {
        if (data == null || data.upgrades == null) return 0;
        for (int i = 0; i < data.upgrades.Count; i++)
        {
            if (data.upgrades[i].id == id) return data.upgrades[i].level;
        }
        return 0;
    }

    public static void SetUpgradeLevel(SaveData data, string id, int level)
    {
        if (data == null) return;
        if (data.upgrades == null) data.upgrades = new List<UpgradeSaveEntry>();

        for (int i = 0; i < data.upgrades.Count; i++)
        {
            if (data.upgrades[i].id == id)
            {
                data.upgrades[i].level = level;
                return;
            }
        }
        data.upgrades.Add(new UpgradeSaveEntry { id = id, level = level });
    }

    private static SaveData CreateDefaultWithLegacyMigration()
    {
        var data = new SaveData();
        if (PlayerPrefs.HasKey("Breakwater.wallet") || PlayerPrefs.HasKey("Breakwater.unlocked"))
        {
            data.wallet = PlayerPrefs.GetInt("Breakwater.wallet", 0);
            data.unlockedLevel = Mathf.Clamp(PlayerPrefs.GetInt("Breakwater.unlocked", 1), 1, LevelCount);
            SetUpgradeLevel(data, "sling", PlayerPrefs.GetInt("Breakwater.sling", 0));
            SetUpgradeLevel(data, "hull", PlayerPrefs.GetInt("Breakwater.hull", 0));
            SetUpgradeLevel(data, "engine", PlayerPrefs.GetInt("Breakwater.engine", 0));
            data.masterVolume = PlayerPrefs.GetFloat("Breakwater.volume", 0.9f);
        }
        if (PlayerPrefs.HasKey("Breakwater.MasterVolume"))
        {
            data.masterVolume = PlayerPrefs.GetFloat("Breakwater.MasterVolume", 0.9f);
            data.musicVolume = PlayerPrefs.GetFloat("Breakwater.MusicVolume", 0.7f);
            data.sfxVolume = PlayerPrefs.GetFloat("Breakwater.SFXVolume", 0.9f);
        }
        return data;
    }

    private static void EnsureArraySizes(SaveData data)
    {
        if (data.levelStars == null || data.levelStars.Length != LevelCount)
        {
            var resized = new int[LevelCount];
            if (data.levelStars != null) Array.Copy(data.levelStars, resized, Mathf.Min(data.levelStars.Length, LevelCount));
            data.levelStars = resized;
        }
        if (data.levelBestScores == null || data.levelBestScores.Length != LevelCount)
        {
            var resized = new int[LevelCount];
            if (data.levelBestScores != null) Array.Copy(data.levelBestScores, resized, Mathf.Min(data.levelBestScores.Length, LevelCount));
            data.levelBestScores = resized;
        }
        if (data.levelBestDistances == null || data.levelBestDistances.Length != LevelCount)
        {
            var resized = new float[LevelCount];
            if (data.levelBestDistances != null) Array.Copy(data.levelBestDistances, resized, Mathf.Min(data.levelBestDistances.Length, LevelCount));
            data.levelBestDistances = resized;
        }
        if (data.upgrades == null) data.upgrades = new List<UpgradeSaveEntry>();
        data.unlockedLevel = Mathf.Clamp(data.unlockedLevel, 1, LevelCount);
    }
}
