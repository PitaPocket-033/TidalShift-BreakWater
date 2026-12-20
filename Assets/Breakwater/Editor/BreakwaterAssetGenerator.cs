using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Editor utility to generate Breakwater's ScriptableObjects (Upgrades & Levels),
/// AudioMixer asset, and Build Settings scene registration.
/// </summary>
public static class BreakwaterAssetGenerator
{
    [MenuItem("Breakwater/Generate All Assets")]
    public static void GenerateAll()
    {
        GenerateUpgrades();
        GenerateLevels();
        GenerateBaseMaterial();
        GenerateAssetTheme();
        GenerateAudioMixer();
        GenerateBoatAnimator();
        RegisterBuildScene();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Breakwater] Generated all 10 LevelData, 4 UpgradeData, BoatAnimator, Material, AssetTheme, AudioMixer, and BuildSettings.");
    }

    [MenuItem("Breakwater/Auto-Link Asset Store Assets")]
    public static void AutoLinkAssetStoreAssets()
    {
        var theme = GenerateAssetTheme();
        if (theme == null) return;

        var islands = new List<GameObject>();
        var palms = new List<GameObject>();
        var coastalRocks = new List<GameObject>();
        var harborProps = new List<GameObject>();
        var bgShips = new List<GameObject>();

        // 1. Auto-link Prefabs from imported Unity Asset Store packs (e.g., Low Poly Tropical Island Lite,
        //    25 Boats And Ships, Boats - PolyPack, Stylized Low Poly Rocks, Low Poly Nature collection)
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.StartsWith("Assets/Breakwater") || path.StartsWith("Assets/TextMesh Pro") || path.StartsWith("Assets/GoogleMobileAds"))
                continue;

            string lower = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;

            // Player vessels & background ships
            if (lower.Contains("raft") || lower.Contains("rowboat") || lower.Contains("dinghy") || lower.Contains("canoe") || lower.Contains("kayak"))
            {
                if (theme.stage0RaftPrefab == null) theme.stage0RaftPrefab = prefab;
                if (bgShips.Count < 8) bgShips.Add(prefab);
            }
            else if (lower.Contains("sail") || lower.Contains("yacht") || lower.Contains("fishing"))
            {
                if (theme.stage1SailboatPrefab == null) theme.stage1SailboatPrefab = prefab;
                if (bgShips.Count < 8) bgShips.Add(prefab);
            }
            else if (lower.Contains("speed") || lower.Contains("motor") || lower.Contains("cruiser") || lower.Contains("steam"))
            {
                if (theme.stage2SpeedboatPrefab == null) theme.stage2SpeedboatPrefab = prefab;
                if (bgShips.Count < 8) bgShips.Add(prefab);
            }
            else if (lower.Contains("boat") || lower.Contains("ship"))
            {
                if (theme.stage1SailboatPrefab == null) theme.stage1SailboatPrefab = prefab;
                if (bgShips.Count < 8) bgShips.Add(prefab);
            }

            // Environment: Islands, Palms/Trees, Rocks, Harbor Props
            if (lower.Contains("island") || lower.Contains("mountain") || lower.Contains("cliff"))
            {
                if (islands.Count < 8) islands.Add(prefab);
            }
            else if (lower.Contains("palm") || lower.Contains("tree") || lower.Contains("plant") || lower.Contains("bush"))
            {
                if (palms.Count < 10) palms.Add(prefab);
            }
            else if (lower.Contains("rock") || lower.Contains("boulder") || lower.Contains("stone"))
            {
                if (theme.rockPrefab == null) theme.rockPrefab = prefab;
                if (coastalRocks.Count < 10) coastalRocks.Add(prefab);
            }
            else if (lower.Contains("pier") || lower.Contains("dock") || lower.Contains("barrel") || lower.Contains("chest") || lower.Contains("tent") || lower.Contains("harbour") || lower.Contains("harbor"))
            {
                if (harborProps.Count < 10) harborProps.Add(prefab);
            }
            else if (lower.Contains("log") || lower.Contains("plank"))
            {
                if (theme.logPrefab == null) theme.logPrefab = prefab;
            }
            else if (lower.Contains("coin") || lower.Contains("gold") || lower.Contains("gem"))
            {
                if (theme.coinPrefab == null) theme.coinPrefab = prefab;
            }
            else if (lower.Contains("crate") || lower.Contains("box"))
            {
                if (theme.cratePrefab == null) theme.cratePrefab = prefab;
            }
        }

        if (islands.Count > 0) theme.islandPrefabs = islands.ToArray();
        if (palms.Count > 0) theme.palmTreePrefabs = palms.ToArray();
        if (coastalRocks.Count > 0) theme.coastalRockPrefabs = coastalRocks.ToArray();
        if (harborProps.Count > 0) theme.harborPropPrefabs = harborProps.ToArray();
        if (bgShips.Count > 0) theme.backgroundShipPrefabs = bgShips.ToArray();

        // 2. Auto-link Skybox materials (e.g., Fantasy Skybox FREE / AllSky Free)
        var skyMats = new List<Material>();
        string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
        foreach (string guid in matGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.StartsWith("Assets/Breakwater") || path.StartsWith("Assets/TextMesh Pro")) continue;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null && mat.shader != null && mat.shader.name.ToLowerInvariant().Contains("skybox"))
            {
                skyMats.Add(mat);
            }
        }
        if (skyMats.Count > 0)
        {
            if (theme.levelSkyboxes == null || theme.levelSkyboxes.Length < 5)
                theme.levelSkyboxes = new Material[5];
            for (int i = 0; i < 5; i++)
            {
                if (theme.levelSkyboxes[i] == null)
                    theme.levelSkyboxes[i] = skyMats[i % skyMats.Count];
            }
        }

        BreakwaterAssetTheme.ClearCache();
        EditorUtility.SetDirty(theme);
        AssetDatabase.SaveAssets();
        Selection.activeObject = theme;
        Debug.Log($"[Breakwater] Auto-linked Asset Store assets: {islands.Count} islands, {palms.Count} trees/palms, {coastalRocks.Count} rocks, {harborProps.Count} harbor props, {bgShips.Count} ships, {skyMats.Count} skyboxes.");
    }

    private static BreakwaterAssetTheme GenerateAssetTheme()
    {
        EnsureFolder("Assets/Breakwater/Resources");
        const string path = "Assets/Breakwater/Resources/BreakwaterAssetTheme.asset";
        var theme = AssetDatabase.LoadAssetAtPath<BreakwaterAssetTheme>(path);
        if (theme == null)
        {
            theme = ScriptableObject.CreateInstance<BreakwaterAssetTheme>();
            AssetDatabase.CreateAsset(theme, path);
        }
        EditorUtility.SetDirty(theme);
        return theme;
    }

    private static void GenerateBaseMaterial()
    {
        EnsureFolder("Assets/Breakwater/Resources/Materials");
        const string matPath = "Assets/Breakwater/Resources/Materials/BreakwaterBaseMat.mat";
        Shader s = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(s);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else if (s != null && mat.shader != s)
        {
            mat.shader = s;
        }
        EditorUtility.SetDirty(mat);

        // Also ensure Standard shader is never stripped from standalone/Android builds
        if (s != null)
        {
            var graphicsSettings = AssetDatabase.LoadMainAssetAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphicsSettings != null)
            {
                var so = new SerializedObject(graphicsSettings);
                var prop = so.FindProperty("m_AlwaysIncludedShaders");
                if (prop != null && prop.isArray)
                {
                    bool exists = false;
                    for (int i = 0; i < prop.arraySize; i++)
                    {
                        if (prop.GetArrayElementAtIndex(i).objectReferenceValue == s)
                        {
                            exists = true;
                            break;
                        }
                    }
                    if (!exists)
                    {
                        int idx = prop.arraySize;
                        prop.InsertArrayElementAtIndex(idx);
                        prop.GetArrayElementAtIndex(idx).objectReferenceValue = s;
                        so.ApplyModifiedProperties();
                    }
                }
            }
        }
    }

    private static void EnsureFolder(string assetPath)
    {
        string[] parts = assetPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }

    private static void GenerateUpgrades()
    {
        EnsureFolder("Assets/Breakwater/Resources/Upgrades");

        CreateUpgrade(
            "Assets/Breakwater/Resources/Upgrades/01_SlingUpgrade.asset",
            "sling", "Sling Power", "Multiplies initial harbor launch impulse.",
            new Color(1f, 0.7f, 0.13f), 60, 1.55f, 0.12f, 8, "+{0:0.#}%"
        );

        CreateUpgrade(
            "Assets/Breakwater/Resources/Upgrades/02_EngineUpgrade.asset",
            "engine", "Outboard Engine", "Raises top launch speed for longer crossings.",
            new Color(0.98f, 0.35f, 0.2f), 85, 1.55f, 0.65f, 8, "+{0:0.##} m/s"
        );

        CreateUpgrade(
            "Assets/Breakwater/Resources/Upgrades/03_HullUpgrade.asset",
            "hull", "Reinforced Hull", "Adds +1 hull durability per level against hazards.",
            new Color(0.18f, 0.72f, 0.82f), 90, 1.60f, 1f, 6, "+{0:0} HP"
        );

        CreateUpgrade(
            "Assets/Breakwater/Resources/Upgrades/04_SailUpgrade.asset",
            "sail", "Sail & Rudder", "Improves lateral steering and reduces water drag.",
            new Color(0.32f, 0.82f, 0.52f), 75, 1.50f, 0.75f, 8, "+{0:0.##} steer"
        );
    }

    private static void CreateUpgrade(string path, string id, string displayName, string desc, Color accent,
        int baseCost, float growth, float valPerLv, int maxLv, string fmt)
    {
        var asset = AssetDatabase.LoadAssetAtPath<UpgradeData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<UpgradeData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.upgradeId = id;
        asset.upgradeName = displayName;
        asset.description = desc;
        asset.accentColor = accent;
        asset.baseCost = baseCost;
        asset.costGrowth = growth;
        asset.valuePerLevel = valPerLv;
        asset.maxLevel = maxLv;
        asset.statFormat = fmt;
        EditorUtility.SetDirty(asset);
    }

    private static void GenerateLevels()
    {
        EnsureFolder("Assets/Breakwater/Resources/Levels");

        // All 10 playable crossings (1,480m - 2,200m, 2.5 to 4+ minutes each, 25+ min total play time), NO checkpoints.
        // Reef & Bridge barriers span full channel width so Tidal Shift is required; disasters scale 1..5 across the 10 zones.
        BuildAndCreateLevel("Assets/Breakwater/Resources/Levels/Level_01.asset", 1, "Harbor Mouth",
            "Calm 1.5km inner channel. Master tide cooldowns & reefs.",
            1480f, 0.045f, 0.14f, 1.8f, 4.0f, 380f, 880f, 0.60f, 2.0f, 200f, 18, 80, 0.08f,
            new Color(0.64f, 0.85f, 0.92f), new Color(0.05f, 0.49f, 0.57f), new Color(0.04f, 0.35f, 0.58f), new Color(0.43f, 0.66f, 0.42f),
            101, 1.00f, 1);

        BuildAndCreateLevel("Assets/Breakwater/Resources/Levels/Level_02.asset", 2, "Reef Run",
            "1.56km coral shallows and brisk afternoon cross-currents.",
            1560f, 0.048f, 0.17f, 1.95f, 4.0f, 400f, 960f, 0.72f, 2.20f, 210f, 20, 100, 0.085f,
            new Color(0.84f, 0.78f, 0.69f), new Color(0.04f, 0.45f, 0.55f), new Color(0.03f, 0.31f, 0.52f), new Color(0.54f, 0.63f, 0.38f),
            202, 1.08f, 1);

        BuildAndCreateLevel("Assets/Breakwater/Resources/Levels/Level_03.asset", 3, "Storm Gate",
            "1.64km rising ocean swell with tight bridge & reef locks.",
            1640f, 0.051f, 0.20f, 2.10f, 3.9f, 430f, 1060f, 0.85f, 2.40f, 218f, 22, 125, 0.09f,
            new Color(0.49f, 0.62f, 0.74f), new Color(0.05f, 0.36f, 0.47f), new Color(0.03f, 0.24f, 0.42f), new Color(0.35f, 0.50f, 0.38f),
            303, 1.16f, 2);

        BuildAndCreateLevel("Assets/Breakwater/Resources/Levels/Level_04.asset", 4, "Squall Channel",
            "1.72km dusk squalls, rival patrol skiffs & rock slaloms.",
            1720f, 0.054f, 0.23f, 2.25f, 3.8f, 460f, 1180f, 0.96f, 2.60f, 226f, 24, 150, 0.095f,
            new Color(0.36f, 0.42f, 0.58f), new Color(0.05f, 0.31f, 0.44f), new Color(0.04f, 0.20f, 0.38f), new Color(0.28f, 0.42f, 0.34f),
            404, 1.24f, 2);

        BuildAndCreateLevel("Assets/Breakwater/Resources/Levels/Level_05.asset", 5, "Open Breakwater",
            "1.80km outer lighthouse gauntlet with twin split forks.",
            1800f, 0.057f, 0.26f, 2.35f, 3.7f, 490f, 1280f, 1.05f, 2.75f, 234f, 26, 175, 0.10f,
            new Color(0.23f, 0.33f, 0.50f), new Color(0.04f, 0.25f, 0.40f), new Color(0.02f, 0.16f, 0.33f), new Color(0.23f, 0.35f, 0.30f),
            505, 1.32f, 3);

        BuildAndCreateLevel("Assets/Breakwater/Resources/Levels/Level_06.asset", 6, "Coral Atoll",
            "1.88km turquoise lagoon ringed by razor-sharp barrier reefs.",
            1880f, 0.059f, 0.28f, 2.45f, 3.65f, 510f, 1360f, 1.12f, 2.88f, 242f, 28, 200, 0.105f,
            new Color(0.52f, 0.86f, 0.88f), new Color(0.03f, 0.54f, 0.56f), new Color(0.02f, 0.38f, 0.52f), new Color(0.68f, 0.64f, 0.42f),
            606, 1.40f, 3);

        BuildAndCreateLevel("Assets/Breakwater/Resources/Levels/Level_07.asset", 7, "Fog Strait",
            "1.96km misty narrows patrolled by interceptor skiffs.",
            1960f, 0.061f, 0.30f, 2.55f, 3.6f, 530f, 1440f, 1.18f, 2.98f, 250f, 30, 230, 0.11f,
            new Color(0.62f, 0.67f, 0.72f), new Color(0.08f, 0.34f, 0.42f), new Color(0.05f, 0.22f, 0.32f), new Color(0.32f, 0.42f, 0.38f),
            707, 1.48f, 4);

        BuildAndCreateLevel("Assets/Breakwater/Resources/Levels/Level_08.asset", 8, "Caldera Run",
            "2.04km volcanic waters with ember squalls & canyon gates.",
            2040f, 0.063f, 0.32f, 2.65f, 3.55f, 550f, 1520f, 1.24f, 3.08f, 258f, 32, 265, 0.115f,
            new Color(0.58f, 0.34f, 0.28f), new Color(0.14f, 0.24f, 0.34f), new Color(0.09f, 0.15f, 0.26f), new Color(0.30f, 0.24f, 0.22f),
            808, 1.56f, 4);

        BuildAndCreateLevel("Assets/Breakwater/Resources/Levels/Level_09.asset", 9, "Tempest Trench",
            "2.12km deep storm abyss with rapid tide shifts & maelstroms.",
            2120f, 0.065f, 0.35f, 2.75f, 3.5f, 570f, 1600f, 1.30f, 3.20f, 266f, 34, 300, 0.12f,
            new Color(0.22f, 0.28f, 0.44f), new Color(0.03f, 0.20f, 0.34f), new Color(0.02f, 0.12f, 0.26f), new Color(0.18f, 0.28f, 0.26f),
            909, 1.64f, 5);

        BuildAndCreateLevel("Assets/Breakwater/Resources/Levels/Level_10.asset", 10, "Kraken's Breakwater",
            "2.20km legendary final crossing. 5 disasters. Zero checkpoints.",
            2200f, 0.068f, 0.38f, 2.85f, 3.4f, 600f, 1700f, 1.38f, 3.35f, 275f, 36, 360, 0.13f,
            new Color(0.16f, 0.14f, 0.32f), new Color(0.05f, 0.16f, 0.32f), new Color(0.03f, 0.09f, 0.24f), new Color(0.20f, 0.18f, 0.28f),
            1010, 1.72f, 5);
    }

    private static void BuildAndCreateLevel(string path, int num, string name, string sub,
        float length, float decel, float waveAmp, float waveFreq, float tideCooldown,
        float curStart, float curEnd, float lowCur, float highCur, float starTime,
        int targetCoins, int finishBonus, float distRate,
        Color sky, Color lowTide, Color highTide, Color coast, int seed, float intensity, int disasterCount)
    {
        var rng = new System.Random(seed);
        var zones = new List<TideGateZone>();
        var placements = new List<MarkerPlacement>();

        // Opening showcase: Coins, Speed Pad, and Jump + Bomb pickups leading right toward the first Split-Path Fork!
        placements.Add(P(Marker.Coin, 0f, 22f));
        placements.Add(P(Marker.SpeedPad, 0f, 38f));
        placements.Add(P(Marker.Jump, -1.8f, 58f));
        placements.Add(P(Marker.Bomb, 1.8f, 58f));

        float z = 98f;
        bool nextIsReef = true;
        bool hardOnRight = true;
        int segment = 0;

        while (z < length - 115f)
        {
            // SPLIT-PATH FORK (segments 0, 4, 8, 12...):
            // Central Divider Wall splits the harbor into TWO COMPLETELY SEPARATE PATHS:
            //   - EASY PATH (Safe cruising, light coins, no buff)
            //   - DIFFICULT PATH (Timber Boom to JUMP + Buff Boulder to JUMP & BOMB -> Unlocks INVULN BUFF [G] + Speed Pad!)
            if (segment % 4 == 0 && z < length - 150f)
            {
                float hardX = hardOnRight ? 4.6f : -4.6f;
                float easyX = hardOnRight ? -4.6f : 4.6f;
                hardOnRight = !hardOnRight;

                // Overhead Entry Arches clearly labeling EASY PATH vs HARD PATH (INVULN BUFF!)
                placements.Add(P(Marker.EasyArch, easyX, z));
                placements.Add(P(Marker.HardArch, hardX, z));

                // Solid 64m Center Divider Breakwater Wall (4 x 16m) separating the two paths completely!
                float wallStart = z + 8f;
                for (int w = 0; w < 4; w++)
                {
                    placements.Add(P(Marker.DividerWall, 0f, wallStart + w * 16f));
                }

                // --- EASY PATH (Safe, open, simple coin line, 1 easy dodgeable rock) ---
                placements.Add(P(Marker.Coin, easyX, z + 16f));
                placements.Add(P(Marker.Rock, easyX + (easyX < 0 ? -1.4f : 1.4f), z + 34f));
                placements.Add(P(Marker.Coin, easyX, z + 52f));

                // --- DIFFICULT PATH (Requires Jump + Bomb -> unlocks INVULN BUFF + exit Speed Pad + bonus coins!) ---
                placements.Add(P(Marker.Jump, hardX - 1.1f, z + 10f));
                placements.Add(P(Marker.Bomb, hardX + 1.1f, z + 10f));
                placements.Add(P(Marker.HalfLog, hardX, z + 26f));         // Must JUMP over this timber boom!
                placements.Add(P(Marker.BuffRock, hardX, z + 50f));        // Must JUMP + BOMB to blast through & unlock INVULN BUFF!
                placements.Add(P(Marker.SpeedPad, hardX, z + 68f));        // Victory turbo boost out of the Hard Path!
                placements.Add(P(Marker.Coin, hardX, z + 78f));
                placements.Add(P(Marker.Coin, hardX, z + 86f));

                z += 116f;
                segment++;
                continue;
            }

            // ONE-WAY GAUNTLET (segments 2, 6, 10...):
            // Narrow sea-walled corridor -> pick up Jump & Bomb -> JUMP Timber Boom -> BOMB Gate Boulder -> Exit Speed Pad!
            if (segment % 4 == 2 && z < length - 140f)
            {
                placements.Add(P(Marker.Jump, -1.3f, z));
                placements.Add(P(Marker.Bomb, 1.3f, z));

                float wallStart = z + 18f;
                for (int w = 0; w < 3; w++)
                {
                    float wz = wallStart + w * 16f;
                    placements.Add(P(Marker.CanyonWall, -6.4f, wz));
                    placements.Add(P(Marker.CanyonWall, 6.4f, wz));
                }

                placements.Add(P(Marker.Log, 0f, wallStart + 6f));
                placements.Add(P(Marker.GateRock, 0f, wallStart + 30f));
                placements.Add(P(Marker.SpeedPad, 0f, wallStart + 46f));
                placements.Add(P(Marker.Coin, 0f, wallStart + 58f));

                z += 100f;
                segment++;
                continue;
            }

            // Full-channel Tide Shift obstacle (Reef or Bridge) centered at x = 0
            Marker barrier = nextIsReef ? Marker.Reef : Marker.Bridge;
            zones.Add(new TideGateZone { startZ = z - 15f, endZ = z + 15f });
            placements.Add(P(barrier, 0f, z));
            nextIsReef = !nextIsReef;

            // Mid-segment pickups, Speed Pads, & hazards between tide gates
            float midZ = z + 26f;
            float lane = (float)(rng.NextDouble() * 8.0 - 4.0);
            if (segment % 3 == 0)
            {
                placements.Add(P(Marker.Jump, lane * 0.45f, midZ));
                placements.Add(P(Marker.Log, 0f, midZ + 20f));
            }
            else if (segment % 3 == 1)
            {
                placements.Add(P(Marker.Bomb, lane * 0.45f, midZ));
                placements.Add(P(Marker.Rock, lane * 0.45f, midZ + 22f));
            }
            else
            {
                placements.Add(P(Marker.SpeedPad, -lane * 0.45f, midZ + 6f));
                placements.Add(P(Marker.Rock, lane, midZ + 24f));
            }

            // Reward coin arc
            float coinX = (float)(rng.NextDouble() * 8.0 - 4.0);
            placements.Add(P(Marker.Coin, coinX, z + 56f));
            if (segment % 2 == 0)
            {
                placements.Add(P(Marker.Coin, coinX, z + 66f));
            }

            float step = Mathf.Lerp(96f, 82f, Mathf.Clamp01((intensity - 1f) / 0.65f));
            z += step;
            segment++;
        }

        // Final victory coins approaching the finish arch
        placements.Add(P(Marker.Coin, 0f, length - 42f));
        placements.Add(P(Marker.Coin, 0f, length - 24f));

        CreateLevel(path, num, name, sub, length, decel, waveAmp, waveFreq, tideCooldown,
            curStart, curEnd, lowCur, highCur, starTime, targetCoins, finishBonus, distRate,
            sky, lowTide, highTide, coast, disasterCount, zones.ToArray(), placements.ToArray());
    }

    private static MarkerPlacement P(Marker kind, float x, float z) => new MarkerPlacement { kind = kind, x = x, z = z };

    private static void CreateLevel(string path, int num, string name, string sub,
        float length, float decel, float waveAmp, float waveFreq, float tideCooldown,
        float curStart, float curEnd, float lowCur, float highCur, float starTime,
        int targetCoins, int finishBonus, float distRate,
        Color sky, Color lowTide, Color highTide, Color coast, int disasterCount,
        TideGateZone[] zones, MarkerPlacement[] placements)
    {
        var asset = AssetDatabase.LoadAssetAtPath<LevelData>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<LevelData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.levelNumber = num;
        asset.levelName = name;
        asset.subtitle = sub;
        asset.length = length;
        asset.deceleration = decel;
        asset.waveAmplitude = waveAmp;
        asset.waveFrequency = waveFreq;
        asset.tideCooldown = tideCooldown;
        asset.tideCharges = 99;
        asset.disasterCount = Mathf.Clamp(disasterCount, 1, 5);
        asset.currentStart = curStart;
        asset.currentEnd = curEnd;
        asset.lowCurrent = lowCur;
        asset.highCurrent = highCur;
        asset.starTime = starTime;
        asset.targetCoins = targetCoins;
        asset.finishBonus = finishBonus;
        asset.distanceRate = distRate;
        asset.skyColor = sky;
        asset.lowTideColor = lowTide;
        asset.highTideColor = highTide;
        asset.coastColor = coast;
        asset.tideZones = new List<TideGateZone>(zones);
        asset.placements = new List<MarkerPlacement>(placements);

        EditorUtility.SetDirty(asset);
    }

    private static void GenerateAudioMixer()
    {
        EnsureFolder("Assets/Breakwater/Resources/Audio");
        const string mixerPath = "Assets/Breakwater/Resources/Audio/BreakwaterMixer.mixer";

        if (AssetDatabase.LoadAssetAtPath<AudioMixer>(mixerPath) != null)
        {
            AssetDatabase.DeleteAsset(mixerPath);
        }

        var controllerType = Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor");
        var groupType = Type.GetType("UnityEditor.Audio.AudioMixerGroupController, UnityEditor");
        var exposedType = Type.GetType("UnityEditor.Audio.ExposedAudioParameter, UnityEditor");
        if (controllerType == null || groupType == null || exposedType == null)
        {
            Debug.LogWarning("[Breakwater] AudioMixerController reflection types not found.");
            return;
        }

        var createMethod = controllerType.GetMethod("CreateMixerControllerAtPath", BindingFlags.Public | BindingFlags.Static);
        var mixerObj = createMethod.Invoke(null, new object[] { mixerPath });

        var masterProp = controllerType.GetProperty("masterGroup", BindingFlags.Public | BindingFlags.Instance);
        var masterGroup = masterProp.GetValue(mixerObj);

        var createGroupMethod = controllerType.GetMethod("CreateNewGroup", BindingFlags.Public | BindingFlags.Instance);
        var musicGroup = createGroupMethod.Invoke(mixerObj, new object[] { "Music", true });
        var sfxGroup = createGroupMethod.Invoke(mixerObj, new object[] { "SFX", true });

        var addChildMethod = controllerType.GetMethod("AddChildToParent", BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);
        if (addChildMethod != null)
        {
            addChildMethod.Invoke(mixerObj, new object[] { musicGroup, masterGroup });
            addChildMethod.Invoke(mixerObj, new object[] { sfxGroup, masterGroup });
        }

        var getGuidMethod = groupType.GetMethod("GetGUIDForVolume", BindingFlags.Public | BindingFlags.Instance);
        GUID masterGuid = (GUID)getGuidMethod.Invoke(masterGroup, null);
        GUID musicGuid = (GUID)getGuidMethod.Invoke(musicGroup, null);
        GUID sfxGuid = (GUID)getGuidMethod.Invoke(sfxGroup, null);

        var array = Array.CreateInstance(exposedType, 3);
        SetExposed(array, 0, exposedType, masterGuid, "MasterVolume");
        SetExposed(array, 1, exposedType, musicGuid, "MusicVolume");
        SetExposed(array, 2, exposedType, sfxGuid, "SFXVolume");

        var exposedProp = controllerType.GetProperty("exposedParameters", BindingFlags.Public | BindingFlags.Instance);
        exposedProp.SetValue(mixerObj, array);

        EditorUtility.SetDirty((UnityEngine.Object)mixerObj);
    }

    private static void SetExposed(Array arr, int idx, Type exposedType, GUID guid, string paramName)
    {
        object item = Activator.CreateInstance(exposedType);
        exposedType.GetField("guid", BindingFlags.Public | BindingFlags.Instance).SetValue(item, guid);
        exposedType.GetField("name", BindingFlags.Public | BindingFlags.Instance).SetValue(item, paramName);
        arr.SetValue(item, idx);
    }

    [MenuItem("Breakwater/Generate Boat Animator")]
    public static void GenerateBoatAnimator()
    {
        EnsureFolder("Assets/Breakwater/Resources/Animations");
        const string ctrlPath = "Assets/Breakwater/Resources/Animations/BoatAnimator.controller";

        if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ctrlPath) != null)
        {
            AssetDatabase.DeleteAsset(ctrlPath);
        }

        // Create 5 distinct looping/one-shot AnimationClips driving subtle hull motion & scale juice
        var idleClip = CreateBoatClip("Assets/Breakwater/Resources/Animations/Boat_IdleDock.anim", true,
            new[] { new Keyframe(0f, 1.00f), new Keyframe(0.75f, 1.02f), new Keyframe(1.5f, 1.00f) },
            new[] { new Keyframe(0f, 1.00f), new Keyframe(0.75f, 0.985f), new Keyframe(1.5f, 1.00f) },
            new[] { new Keyframe(0f, 0f), new Keyframe(0.75f, 0.08f), new Keyframe(1.5f, 0f) });

        var sailClip = CreateBoatClip("Assets/Breakwater/Resources/Animations/Boat_Sailing.anim", true,
            new[] { new Keyframe(0f, 1.00f), new Keyframe(0.35f, 1.03f), new Keyframe(0.70f, 1.00f) },
            new[] { new Keyframe(0f, 1.00f), new Keyframe(0.35f, 0.97f), new Keyframe(0.70f, 1.00f) },
            new[] { new Keyframe(0f, 0f), new Keyframe(0.35f, 0.05f), new Keyframe(0.70f, 0f) });

        var jumpClip = CreateBoatClip("Assets/Breakwater/Resources/Animations/Boat_Jumping.anim", true,
            new[] { new Keyframe(0f, 0.92f), new Keyframe(0.20f, 1.10f), new Keyframe(0.55f, 1.04f), new Keyframe(0.90f, 0.96f) },
            new[] { new Keyframe(0f, 1.12f), new Keyframe(0.20f, 1.08f), new Keyframe(0.55f, 1.00f), new Keyframe(0.90f, 1.05f) },
            new[] { new Keyframe(0f, 0f), new Keyframe(0.45f, 0.18f), new Keyframe(0.90f, 0f) });

        var boostClip = CreateBoatClip("Assets/Breakwater/Resources/Animations/Boat_TurboBoost.anim", true,
            new[] { new Keyframe(0f, 0.96f), new Keyframe(0.12f, 1.06f), new Keyframe(0.24f, 0.96f) },
            new[] { new Keyframe(0f, 0.95f), new Keyframe(0.12f, 1.04f), new Keyframe(0.24f, 0.95f) },
            new[] { new Keyframe(0f, 0f), new Keyframe(0.12f, 0.12f), new Keyframe(0.24f, 0f) });

        var hitClip = CreateBoatClip("Assets/Breakwater/Resources/Animations/Boat_HitRecoil.anim", false,
            new[] { new Keyframe(0f, 1.18f), new Keyframe(0.12f, 0.84f), new Keyframe(0.26f, 1.08f), new Keyframe(0.40f, 1.00f) },
            new[] { new Keyframe(0f, 0.82f), new Keyframe(0.12f, 1.15f), new Keyframe(0.26f, 0.94f), new Keyframe(0.40f, 1.00f) },
            new[] { new Keyframe(0f, 0f), new Keyframe(0.12f, -0.18f), new Keyframe(0.40f, 0f) });

        var controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        controller.AddParameter("IsSailing", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsJumping", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsBoosting", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);

        var sm = controller.layers[0].stateMachine;
        var stIdle = sm.AddState("IdleDock", new Vector3(220, 80, 0));
        stIdle.motion = idleClip;
        sm.defaultState = stIdle;

        var stSail = sm.AddState("Sailing", new Vector3(480, 80, 0));
        stSail.motion = sailClip;

        var stJump = sm.AddState("Jumping", new Vector3(480, 220, 0));
        stJump.motion = jumpClip;

        var stBoost = sm.AddState("TurboBoost", new Vector3(740, 80, 0));
        stBoost.motion = boostClip;

        var stHit = sm.AddState("HitRecoil", new Vector3(480, -70, 0));
        stHit.motion = hitClip;

        // IdleDock <-> Sailing
        var t1 = stIdle.AddTransition(stSail);
        t1.hasExitTime = false; t1.duration = 0.15f;
        t1.AddCondition(AnimatorConditionMode.If, 0, "IsSailing");

        var t2 = stSail.AddTransition(stIdle);
        t2.hasExitTime = false; t2.duration = 0.2f;
        t2.AddCondition(AnimatorConditionMode.IfNot, 0, "IsSailing");

        // Sailing <-> Jumping
        var t3 = stSail.AddTransition(stJump);
        t3.hasExitTime = false; t3.duration = 0.08f;
        t3.AddCondition(AnimatorConditionMode.If, 0, "IsJumping");

        var t4 = stJump.AddTransition(stSail);
        t4.hasExitTime = false; t4.duration = 0.12f;
        t4.AddCondition(AnimatorConditionMode.IfNot, 0, "IsJumping");

        // Sailing <-> TurboBoost
        var t5 = stSail.AddTransition(stBoost);
        t5.hasExitTime = false; t5.duration = 0.08f;
        t5.AddCondition(AnimatorConditionMode.If, 0, "IsBoosting");

        var t6 = stBoost.AddTransition(stSail);
        t6.hasExitTime = false; t6.duration = 0.15f;
        t6.AddCondition(AnimatorConditionMode.IfNot, 0, "IsBoosting");

        // TurboBoost -> Jumping
        var t7 = stBoost.AddTransition(stJump);
        t7.hasExitTime = false; t7.duration = 0.08f;
        t7.AddCondition(AnimatorConditionMode.If, 0, "IsJumping");

        // AnyState -> HitRecoil -> Sailing
        var tHit = sm.AddAnyStateTransition(stHit);
        tHit.hasExitTime = false; tHit.duration = 0.04f;
        tHit.AddCondition(AnimatorConditionMode.If, 0, "Hit");

        var tHitDone = stHit.AddTransition(stSail);
        tHitDone.hasExitTime = true; tHitDone.exitTime = 0.92f; tHitDone.duration = 0.12f;

        EditorUtility.SetDirty(controller);
        Debug.Log("[Breakwater] Generated 5-state BoatAnimator.controller + 5 AnimationClips.");
    }

    private static AnimationClip CreateBoatClip(string assetPath, bool loop, Keyframe[] scaleX, Keyframe[] scaleY, Keyframe[] posY)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath) != null)
        {
            AssetDatabase.DeleteAsset(assetPath);
        }
        var clip = new AnimationClip { frameRate = 30f };
        clip.SetCurve("", typeof(Transform), "localScale.x", new AnimationCurve(scaleX));
        clip.SetCurve("", typeof(Transform), "localScale.y", new AnimationCurve(scaleY));
        clip.SetCurve("", typeof(Transform), "localScale.z", new AnimationCurve(scaleX));
        clip.SetCurve("", typeof(Transform), "localPosition.y", new AnimationCurve(posY));

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, assetPath);
        return clip;
    }

    private static void RegisterBuildScene()
    {
        const string scenePath = "Assets/Scenes/SampleScene.unity";
        if (File.Exists(scenePath))
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        }
    }
}
