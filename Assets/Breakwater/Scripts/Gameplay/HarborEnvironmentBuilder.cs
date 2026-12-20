using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds and animates a rich, layered maritime background environment:
/// - Unity Asset Store skyboxes (Fantasy Skybox FREE / AllSky Free) or procedural sun/sky dome
/// - Scrolling coastal islands, cliffs, palm trees, rocks, piers, lighthouses, buoys, moored ships
/// - Drifting clouds and animated circling seagulls
/// Automatically uses any Asset Store prefabs assigned in BreakwaterAssetTheme, with sculpted
/// low-poly custom meshes (never bland primitive spheres) as seamless built-in visuals.
/// </summary>
public class HarborEnvironmentBuilder : MonoBehaviour
{
    private const float ScrollSpan = 340f;
    private const float WrapBehind = 45f;

    private HarborRules rules;
    private BreakwaterAssetTheme theme;

    private Material proceduralSkyMat;
    private Light sunLight;

    // Shared materials (updated dynamically per level atmosphere)
    private Material matGrass;
    private Material matSand;
    private Material matCliff;
    private Material matTrunk;
    private Material matPalmLeaf;
    private Material matWood;
    private Material matDarkWood;
    private Material matRed;
    private Material matWhite;
    private Material matGreen;
    private Material matGoldGlow;
    private Material matCloud;

    // Cached custom low-poly meshes
    private Mesh facetedRockMesh;
    private Mesh facetedIslandMesh;
    private Mesh facetedHillMesh;
    private Mesh sailTriangleMesh;
    private Mesh cloudPuffMesh;

    private readonly List<Transform> scrollItems = new List<Transform>();
    private readonly List<Transform> bobbingBuoys = new List<Transform>();
    private readonly List<Transform> bobbingShips = new List<Transform>();
    private readonly List<Transform> lighthouseBeams = new List<Transform>();
    private readonly List<CloudEntry> clouds = new List<CloudEntry>();
    private readonly List<GullEntry> gulls = new List<GullEntry>();

    private class CloudEntry
    {
        public Transform tr;
        public float driftSpeed;
        public float baseY;
        public float zOffset;
    }

    private class GullEntry
    {
        public Transform root;
        public Transform wingL;
        public Transform wingR;
        public float angle;
        public float radius;
        public float angularSpeed;
        public float height;
        public float flapOffset;
        public float zOffset;
    }

    public void Initialize(HarborRules harborRules)
    {
        rules = harborRules;
        theme = BreakwaterAssetTheme.Load();

        EnsureLighting();
        CreateMaterials();
        BuildCustomMeshes();

        BuildLaunchHarborPier();
        BuildScrollingCoastline();
        BuildChannelBuoys();
        BuildBackgroundClouds();
        BuildSeagulls();
    }

    private void EnsureLighting()
    {
        sunLight = FindAnyObjectByType<Light>();
        if (sunLight == null)
        {
            var sunGo = new GameObject("SunLight");
            sunLight = sunGo.AddComponent<Light>();
            sunLight.type = LightType.Directional;
        }
        sunLight.color = new Color(1.0f, 0.96f, 0.88f);
        sunLight.intensity = 1.3f;
        sunLight.transform.rotation = Quaternion.Euler(42f, -30f, 0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 78f;
        RenderSettings.fogEndDistance = 210f;

        Shader procSky = Shader.Find("Skybox/Procedural");
        if (procSky != null)
        {
            proceduralSkyMat = new Material(procSky);
            proceduralSkyMat.SetFloat("_SunSize", 0.045f);
            proceduralSkyMat.SetFloat("_SunSizeConvergence", 6f);
            proceduralSkyMat.SetFloat("_AtmosphereThickness", 0.95f);
            proceduralSkyMat.SetFloat("_Exposure", 1.18f);
        }
    }

    public void ApplyAtmosphere(LevelData lvl, Camera cam)
    {
        if (lvl == null) return;

        // 1. Skybox: prefer Asset Store skybox if assigned, else vibrant Procedural Skybox with Sun Disc
        Material chosenSky = null;
        if (theme != null && theme.levelSkyboxes != null && lvl.levelNumber >= 1 && lvl.levelNumber <= theme.levelSkyboxes.Length)
        {
            chosenSky = theme.levelSkyboxes[lvl.levelNumber - 1];
        }

        if (chosenSky != null)
        {
            RenderSettings.skybox = chosenSky;
            if (cam != null) cam.clearFlags = CameraClearFlags.Skybox;
        }
        else if (proceduralSkyMat != null)
        {
            proceduralSkyMat.SetColor("_SkyTint", lvl.skyColor);
            proceduralSkyMat.SetColor("_GroundColor", Color.Lerp(lvl.lowTideColor, lvl.skyColor, 0.35f));
            float thickness = lvl.levelNumber == 2 ? 1.35f : (lvl.levelNumber == 4 ? 1.55f : 0.92f);
            proceduralSkyMat.SetFloat("_AtmosphereThickness", thickness);
            RenderSettings.skybox = proceduralSkyMat;
            if (cam != null) cam.clearFlags = CameraClearFlags.Skybox;
        }
        else if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = lvl.skyColor;
        }

        // 2. Time-of-day Sun & Ambient per level
        if (sunLight != null)
        {
            switch (lvl.levelNumber)
            {
                case 1: // Bright Tropical Morning
                    sunLight.transform.rotation = Quaternion.Euler(46f, -28f, 0f);
                    sunLight.color = new Color(1.0f, 0.97f, 0.89f);
                    sunLight.intensity = 1.32f;
                    break;
                case 2: // Golden Sunlit Afternoon
                    sunLight.transform.rotation = Quaternion.Euler(30f, -45f, 0f);
                    sunLight.color = new Color(1.0f, 0.87f, 0.68f);
                    sunLight.intensity = 1.28f;
                    break;
                case 3: // Overcast Storm Swell
                    sunLight.transform.rotation = Quaternion.Euler(52f, -15f, 0f);
                    sunLight.color = new Color(0.82f, 0.90f, 0.98f);
                    sunLight.intensity = 1.05f;
                    break;
                case 4: // Warm Dusk Squall
                    sunLight.transform.rotation = Quaternion.Euler(18f, -55f, 0f);
                    sunLight.color = new Color(1.0f, 0.72f, 0.54f);
                    sunLight.intensity = 1.15f;
                    break;
                default: // Deep Twilight Breakwater
                    sunLight.transform.rotation = Quaternion.Euler(22f, 35f, 0f);
                    sunLight.color = new Color(0.75f, 0.84f, 1.0f);
                    sunLight.intensity = 1.0f;
                    break;
            }
        }

        RenderSettings.fogColor = Color.Lerp(lvl.skyColor, Color.white, 0.14f);
        RenderSettings.ambientSkyColor = Color.Lerp(lvl.skyColor, Color.white, 0.2f);
        RenderSettings.ambientEquatorColor = Color.Lerp(lvl.lowTideColor, lvl.skyColor, 0.55f);
        RenderSettings.ambientGroundColor = lvl.lowTideColor * 0.45f;

        if (matGrass != null) matGrass.color = lvl.coastColor;
        if (matCloud != null) matCloud.color = Color.Lerp(Color.white, lvl.skyColor, 0.16f);
    }

    private void CreateMaterials()
    {
        matGrass = BreakwaterMaterials.CreateLitMaterial(new Color(0.32f, 0.64f, 0.34f), 0.18f, 0f);
        matSand = BreakwaterMaterials.CreateLitMaterial(new Color(0.90f, 0.82f, 0.58f), 0.15f, 0f);
        matCliff = BreakwaterMaterials.CreateLitMaterial(new Color(0.46f, 0.45f, 0.44f), 0.12f, 0.04f);
        matTrunk = BreakwaterMaterials.CreateLitMaterial(new Color(0.50f, 0.33f, 0.18f), 0.15f, 0f);
        matPalmLeaf = BreakwaterMaterials.CreateLitMaterial(new Color(0.20f, 0.58f, 0.25f), 0.25f, 0f);
        matWood = BreakwaterMaterials.CreateLitMaterial(new Color(0.56f, 0.36f, 0.20f), 0.22f, 0f);
        matDarkWood = BreakwaterMaterials.CreateLitMaterial(new Color(0.35f, 0.22f, 0.12f), 0.18f, 0f);
        matRed = BreakwaterMaterials.CreateLitMaterial(new Color(0.92f, 0.24f, 0.18f), 0.40f, 0.05f);
        matWhite = BreakwaterMaterials.CreateLitMaterial(new Color(0.96f, 0.96f, 0.95f), 0.35f, 0.02f);
        matGreen = BreakwaterMaterials.CreateLitMaterial(new Color(0.18f, 0.72f, 0.36f), 0.40f, 0.05f);
        matGoldGlow = BreakwaterMaterials.CreateLitMaterial(new Color(1.0f, 0.84f, 0.26f), 0.75f, 0.2f);
        matCloud = BreakwaterMaterials.CreateLitMaterial(new Color(0.97f, 0.98f, 1.0f), 0.08f, 0f);
    }

    private void BuildCustomMeshes()
    {
        facetedRockMesh = CreateFacetedPolyMesh(12, 0.34f, 1337, false);
        facetedIslandMesh = CreateFacetedIslandMesh(16, 4242);
        facetedHillMesh = CreateFacetedPolyMesh(14, 0.24f, 777, true);
        sailTriangleMesh = CreateTriangleSailMesh();
        cloudPuffMesh = CreateFacetedPolyMesh(10, 0.16f, 909, false);
    }

    /// <summary>
    /// Builds a detailed wooden launch harbor around z = -8..+10 with pilings, plank decks, bollards, and lanterns.
    /// </summary>
    private void BuildLaunchHarborPier()
    {
        var pierRoot = new GameObject("LaunchHarborPier").transform;
        pierRoot.SetParent(transform, false);

        for (int side = -1; side <= 1; side += 2)
        {
            float baseX = side * 3.1f;

            if (theme != null && theme.pierPrefab != null)
            {
                // Use real Unity Asset Store wooden pier prefab along both sides of the launch slip
                SpawnNormalizedPrefab(theme.pierPrefab, pierRoot,
                    new Vector3(baseX + side * 0.4f, -0.35f, -1.5f),
                    Quaternion.identity, targetExtent: 11.5f, alignBottomY: false);
            }
            else
            {
                // Main timber deck planks fallback
                for (int p = 0; p < 10; p++)
                {
                    float pz = -6.5f + p * 1.15f;
                    MakePrim(pierRoot, "DeckPlank", PrimitiveType.Cube,
                        new Vector3(baseX, 0.18f, pz), new Vector3(2.3f, 0.14f, 0.96f), Vector3.zero,
                        p % 2 == 0 ? matWood : matDarkWood);
                }

                // Support pilings reaching into the sea
                for (int k = 0; k < 4; k++)
                {
                    float kz = -5.5f + k * 3.1f;
                    MakePrim(pierRoot, "PilingInner", PrimitiveType.Cylinder,
                        new Vector3(baseX - side * 0.95f, -0.5f, kz), new Vector3(0.32f, 1.3f, 0.32f), Vector3.zero, matDarkWood);
                    MakePrim(pierRoot, "PilingOuter", PrimitiveType.Cylinder,
                        new Vector3(baseX + side * 0.95f, -0.5f, kz), new Vector3(0.32f, 1.3f, 0.32f), Vector3.zero, matDarkWood);
                }
            }

            // Mount real Unity Asset Store lifebuoy on the dockside piling if available
            if (theme != null && theme.lifebuoyPrefab != null)
            {
                SpawnNormalizedPrefab(theme.lifebuoyPrefab, pierRoot,
                    new Vector3(side * 2.15f, 1.15f, 1.6f),
                    Quaternion.Euler(0f, side * 90f, 0f), targetExtent: 0.95f, alignBottomY: false);
            }

            // Slingshot launcher bollard at z = 0.2
            MakePrim(pierRoot, "LauncherPost", PrimitiveType.Cylinder,
                new Vector3(side * 1.95f, 0.35f, 0.2f), new Vector3(0.34f, 0.95f, 0.34f), Vector3.zero, matDarkWood);
            MakePrim(pierRoot, "LauncherCap", PrimitiveType.Sphere,
                new Vector3(side * 1.95f, 1.38f, 0.2f), new Vector3(0.42f, 0.42f, 0.42f), Vector3.zero, matGoldGlow);

            // Optional Asset Store harbor props on the launch pier (barrels/chests/crates)
            if (theme != null && theme.harborPropPrefabs != null && theme.harborPropPrefabs.Length > 0)
            {
                var prop = SpawnThemePrefab(theme.harborPropPrefabs[Mathf.Abs(side) % theme.harborPropPrefabs.Length],
                    pierRoot, new Vector3(baseX + side * 0.25f, 0.26f, -3.5f),
                    Quaternion.Euler(0f, side * 25f, 0f), theme.harborPropScale);
                if (prop != null) prop.name = "AssetStore_DockProp";
            }
        }
    }

    /// <summary>
    /// Builds scrolling islands, cliffs, palm trees, rocks, piers, lighthouses, and distant moored ships along both banks.
    /// </summary>
    private void BuildScrollingCoastline()
    {
        var rng = new System.Random(241976);
        int clusterCount = 14;
        float spacing = ScrollSpan / clusterCount;

        for (int i = 0; i < clusterCount; i++)
        {
            float z = 14f + i * spacing;

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (22.0f + (float)rng.NextDouble() * 7.5f);
                var cluster = new GameObject($"CoastCluster_{i}_{(side < 0 ? "L" : "R")}").transform;
                cluster.SetParent(transform, false);
                cluster.position = new Vector3(x, 0f, z + (side < 0 ? 0f : spacing * 0.42f));

                float islandRadius = 6.2f + (float)rng.NextDouble() * 4.2f;
                float islandHeight = 2.8f + (float)rng.NextDouble() * 3.4f;

                // 1. Island Base (Auto-normalized Asset Store Island prefab centered & kept strictly outside navigable channel)
                bool usedStoreIsland = false;
                float palmBaseY = 1.6f;
                if (theme != null && theme.islandPrefabs != null && theme.islandPrefabs.Length > 0)
                {
                    var prefab = theme.islandPrefabs[(i + (side > 0 ? 1 : 0)) % theme.islandPrefabs.Length];
                    if (prefab != null)
                    {
                        float targetSpan = (18f + (float)rng.NextDouble() * 6f) * (theme.islandScale > 0.01f ? theme.islandScale : 1f);
                        var inst = SpawnNormalizedPrefab(prefab, cluster, new Vector3(side * 2.5f, 0f, 0f),
                            Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), targetSpan, alignBottomY: false);
                        if (inst != null)
                        {
                            // Ground island solidly into the ocean AND push clear of the navigable channel (|x| >= 11.8)
                            var bounds = CalculateBounds(inst);
                            float topTarget = 2.4f + (float)rng.NextDouble() * 2.2f;
                            float dy = topTarget - bounds.max.y;
                            float dx = 0f;
                            if (side > 0 && bounds.min.x < 11.8f) dx = 11.8f - bounds.min.x;
                            else if (side < 0 && bounds.max.x > -11.8f) dx = -11.8f - bounds.max.x;
                            inst.transform.position += new Vector3(dx, dy, 0f);
                            palmBaseY = Mathf.Max(0.8f, topTarget - 0.8f);
                            usedStoreIsland = true;
                        }
                    }
                }

                if (!usedStoreIsland)
                {
                    // Sculpted sandy beach shelf
                    MakeMeshObj(cluster, "SandBeach", facetedIslandMesh,
                        new Vector3(0f, -0.25f, 0f),
                        new Vector3(islandRadius * 1.15f, 1.3f, islandRadius * 1.25f),
                        Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), matSand);

                    // Sculpted green cliff/hill dome on top
                    MakeMeshObj(cluster, "IslandHill", facetedHillMesh,
                        new Vector3(side * 0.6f, 0.55f, 0f),
                        new Vector3(islandRadius * 0.82f, islandHeight, islandRadius * 0.88f),
                        Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), matGrass);
                    palmBaseY = islandHeight * 0.45f;
                }

                // Coastal rocky outcrops around waterline (Asset Store rocks auto-normalized to 2.8 - 4.8 units!)
                int rockCount = 2 + rng.Next(2);
                for (int r = 0; r < rockCount; r++)
                {
                    float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    Vector3 rPos = new Vector3(Mathf.Cos(ang) * islandRadius * 0.85f - side * 2.2f, -0.35f, Mathf.Sin(ang) * islandRadius * 0.85f);
                    if (Mathf.Abs(cluster.position.x + rPos.x) < 11.2f)
                    {
                        rPos.x = side * 11.6f - cluster.position.x;
                    }
                    if (theme != null && theme.coastalRockPrefabs != null && theme.coastalRockPrefabs.Length > 0)
                    {
                        var rp = theme.coastalRockPrefabs[rng.Next(theme.coastalRockPrefabs.Length)];
                        float targetSize = (2.8f + (float)rng.NextDouble() * 2.2f) * (theme.coastalRockScale > 0.01f ? theme.coastalRockScale : 1f);
                        SpawnNormalizedPrefab(rp, cluster, rPos,
                            Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), targetSize, alignBottomY: true);
                    }
                    else
                    {
                        float rs = 1.2f + (float)rng.NextDouble() * 1.4f;
                        MakeMeshObj(cluster, "CoastRock", facetedRockMesh, rPos,
                            new Vector3(rs, rs * 0.8f, rs * 1.1f),
                            Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), matCliff);
                    }
                }

                // Palm trees on the island (Asset Store palms auto-normalized to 6.5 - 9.5 units tall!)
                int treeCount = 3 + rng.Next(2);
                for (int t = 0; t < treeCount; t++)
                {
                    Vector3 tPos = new Vector3(
                        side * 2.2f + (float)(rng.NextDouble() - 0.5) * islandRadius * 1.05f,
                        palmBaseY,
                        (float)(rng.NextDouble() - 0.5) * islandRadius * 1.05f);
                    if (theme != null && theme.palmTreePrefabs != null && theme.palmTreePrefabs.Length > 0)
                    {
                        var tp = theme.palmTreePrefabs[rng.Next(theme.palmTreePrefabs.Length)];
                        float targetHeight = (6.8f + (float)rng.NextDouble() * 3.0f) * (theme.palmTreeScale > 0.01f ? theme.palmTreeScale : 1f);
                        SpawnNormalizedPrefab(tp, cluster, tPos,
                            Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), targetHeight, alignBottomY: true);
                    }
                    else
                    {
                        BuildSculptedPalmTree(cluster, tPos, 0.85f + (float)rng.NextDouble() * 0.45f, (float)rng.NextDouble() * 360f);
                    }
                }

                // 2. Signature Lighthouse right at the opening harbor entrance (i == 0) and every 3rd cluster
                if (i % 3 == 0 && ((i / 3) % 2 == 0 ? side == 1 : side == -1))
                {
                    Vector3 lhPos = new Vector3(-side * 2.4f, Mathf.Max(0.4f, palmBaseY - 0.4f), -1.5f);
                    if (Mathf.Abs(cluster.position.x + lhPos.x) < 13.0f)
                    {
                        lhPos.x = side * 13.8f - cluster.position.x;
                    }
                    BuildLighthouse(cluster, lhPos, i);
                }

                // 3. Background Moored Sailboat / Galleon Ship along the outer channel
                if (i % 2 == 0)
                {
                    Vector3 shipPos = new Vector3(-side * (islandRadius + 1.5f), -0.05f, (float)(rng.NextDouble() - 0.5) * 6f);
                    float worldX = cluster.position.x + shipPos.x;
                    if (Mathf.Abs(worldX) < 12.8f)
                    {
                        shipPos.x = side * 13.2f - cluster.position.x;
                    }
                    var bgShip = BuildBackgroundShip(cluster, shipPos, side * -65f + (float)(rng.NextDouble() * 50f - 25f), rng);
                    if (bgShip != null) bobbingShips.Add(bgShip);
                }

                scrollItems.Add(cluster);
            }
        }
    }

    private void BuildSculptedPalmTree(Transform parent, Vector3 localPos, float scale, float yaw)
    {
        var tree = new GameObject("PalmTree").transform;
        tree.SetParent(parent, false);
        tree.localPosition = localPos;
        tree.localRotation = Quaternion.Euler(0f, yaw, 0f);
        tree.localScale = Vector3.one * scale;

        // Curved 4-segment trunk
        Vector3 p = Vector3.zero;
        for (int s = 0; s < 4; s++)
        {
            float tilt = 6f + s * 6f;
            float w = Mathf.Lerp(0.32f, 0.16f, s / 3f);
            MakePrim(tree, "TrunkSeg", PrimitiveType.Cylinder, p + new Vector3(s * 0.14f, 0.55f, 0f),
                new Vector3(w, 0.65f, w), new Vector3(0f, 0f, -tilt), matTrunk);
            p += new Vector3(0.24f, 1.05f, 0f);
        }

        // 6 arching palm fronds
        for (int f = 0; f < 6; f++)
        {
            float ang = f * 60f;
            var frondPivot = new GameObject("FrondPivot").transform;
            frondPivot.SetParent(tree, false);
            frondPivot.localPosition = p;
            frondPivot.localRotation = Quaternion.Euler(26f, ang, 0f);

            MakePrim(frondPivot, "FrondBase", PrimitiveType.Cube, new Vector3(0f, 0f, 0.85f),
                new Vector3(0.45f, 0.06f, 1.7f), Vector3.zero, matPalmLeaf);
            MakePrim(frondPivot, "FrondTip", PrimitiveType.Cube, new Vector3(0f, -0.32f, 2.05f),
                new Vector3(0.30f, 0.05f, 1.15f), new Vector3(28f, 0f, 0f), matPalmLeaf);
        }
    }

    private void BuildLighthouse(Transform parent, Vector3 localPos, int index)
    {
        var lh = new GameObject("CoastalLighthouse").transform;
        lh.SetParent(parent, false);
        lh.localPosition = localPos;

        float beaconHeight = 9.5f;
        if (theme != null && theme.lighthousePrefabs != null && theme.lighthousePrefabs.Length > 0)
        {
            var prefab = theme.lighthousePrefabs[index % theme.lighthousePrefabs.Length];
            if (prefab != null)
            {
                var inst = SpawnNormalizedPrefab(prefab, lh, Vector3.zero, Quaternion.identity, targetExtent: 14.5f, alignBottomY: true);
                if (inst != null)
                {
                    var b = CalculateBounds(inst);
                    beaconHeight = Mathf.Max(6f, b.size.y * 0.82f);
                    AddLighthouseBeacon(lh, beaconHeight);
                    return;
                }
            }
        }

        // Stone base fallback
        MakePrim(lh, "Base", PrimitiveType.Cylinder, new Vector3(0f, 0.6f, 0f), new Vector3(2.8f, 0.7f, 2.8f), Vector3.zero, matCliff);
        for (int r = 0; r < 5; r++)
        {
            float rad = Mathf.Lerp(2.1f, 1.25f, r / 4f);
            MakePrim(lh, "TowerRing", PrimitiveType.Cylinder, new Vector3(0f, 1.8f + r * 1.45f, 0f),
                new Vector3(rad, 0.74f, rad), Vector3.zero, r % 2 == 0 ? matWhite : matRed);
        }
        MakePrim(lh, "Gallery", PrimitiveType.Cylinder, new Vector3(0f, 8.7f, 0f), new Vector3(1.85f, 0.22f, 1.85f), Vector3.zero, matDarkWood);
        MakePrim(lh, "LanternCore", PrimitiveType.Cylinder, new Vector3(0f, 9.5f, 0f), new Vector3(1.1f, 0.65f, 1.1f), Vector3.zero, matGoldGlow);
        MakePrim(lh, "Roof", PrimitiveType.Sphere, new Vector3(0f, 10.25f, 0f), new Vector3(1.45f, 1.0f, 1.45f), Vector3.zero, matRed);
        AddLighthouseBeacon(lh, beaconHeight);
    }

    private void AddLighthouseBeacon(Transform lh, float height)
    {
        var beam = new GameObject("BeaconSpinner").transform;
        beam.SetParent(lh, false);
        beam.localPosition = new Vector3(0f, height, 0f);
        MakePrim(beam, "BeamA", PrimitiveType.Cube, new Vector3(0f, 0f, 3.2f), new Vector3(0.32f, 0.32f, 5.2f), Vector3.zero, matGoldGlow);
        MakePrim(beam, "BeamB", PrimitiveType.Cube, new Vector3(0f, 0f, -3.2f), new Vector3(0.32f, 0.32f, 5.2f), Vector3.zero, matGoldGlow);
        lighthouseBeams.Add(beam);
    }

    private Transform BuildBackgroundShip(Transform parent, Vector3 localPos, float yaw, System.Random rng)
    {
        var root = new GameObject("BackgroundShip").transform;
        root.SetParent(parent, false);
        root.localPosition = localPos;
        root.localRotation = Quaternion.Euler(0f, yaw, 0f);

        if (theme != null && theme.backgroundShipPrefabs != null && theme.backgroundShipPrefabs.Length > 0)
        {
            var prefab = theme.backgroundShipPrefabs[rng.Next(theme.backgroundShipPrefabs.Length)];
            if (prefab != null)
            {
                float targetLen = (6.8f + (float)rng.NextDouble() * 4.5f) * (theme.backgroundShipScale > 0.01f ? theme.backgroundShipScale : 1f);
                SpawnNormalizedPrefab(prefab, root, new Vector3(0f, -0.15f, 0f), Quaternion.identity, targetLen, alignBottomY: true);
                return root;
            }
        }

        // Stylized low-poly moored schooner
        Material hullMat = rng.Next(2) == 0 ? matWood : matRed;
        MakePrim(root, "Hull", PrimitiveType.Cube, new Vector3(0f, 0.35f, 0f), new Vector3(1.6f, 0.75f, 4.2f), Vector3.zero, hullMat);
        MakePrim(root, "Bow", PrimitiveType.Cube, new Vector3(0f, 0.42f, 2.35f), new Vector3(1.0f, 0.65f, 1.1f), new Vector3(0f, 45f, 0f), hullMat);
        MakePrim(root, "Cabin", PrimitiveType.Cube, new Vector3(0f, 0.95f, -0.8f), new Vector3(1.1f, 0.65f, 1.4f), Vector3.zero, matWhite);
        MakePrim(root, "Mast", PrimitiveType.Cylinder, new Vector3(0f, 2.7f, 0.45f), new Vector3(0.14f, 2.3f, 0.14f), Vector3.zero, matDarkWood);
        MakeMeshObj(root, "Sail", sailTriangleMesh, new Vector3(0f, 1.4f, 0.55f), new Vector3(1.0f, 3.3f, 2.3f), Quaternion.identity, matWhite);
        return root;
    }

    private void BuildChannelBuoys()
    {
        int pairs = 10;
        float spacing = ScrollSpan / pairs;
        for (int i = 0; i < pairs; i++)
        {
            float z = 12f + i * spacing;
            for (int side = -1; side <= 1; side += 2)
            {
                var buoy = new GameObject($"ChannelBuoy_{i}_{(side < 0 ? "Port" : "Stbd")}").transform;
                buoy.SetParent(transform, false);
                buoy.position = new Vector3(side * 9.6f, 0.1f, z);

                Material buoyMat = side < 0 ? matRed : matGreen;
                MakePrim(buoy, "Float", PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(0.95f, 0.35f, 0.95f), Vector3.zero, buoyMat);
                MakePrim(buoy, "Tower", PrimitiveType.Cylinder, new Vector3(0f, 0.95f, 0f), new Vector3(0.42f, 0.65f, 0.42f), Vector3.zero, matWhite);
                MakePrim(buoy, "Beacon", PrimitiveType.Sphere, new Vector3(0f, 1.75f, 0f), new Vector3(0.36f, 0.36f, 0.36f), Vector3.zero, matGoldGlow);

                scrollItems.Add(buoy);
                bobbingBuoys.Add(buoy);
            }
        }
    }

    private void BuildBackgroundClouds()
    {
        var rng = new System.Random(5511);
        for (int i = 0; i < 14; i++)
        {
            var cloud = new GameObject($"Cloud_{i}").transform;
            cloud.SetParent(transform, false);

            float x = (float)(rng.NextDouble() * 140.0 - 70.0);
            float y = 24f + (float)rng.NextDouble() * 14f;
            float zOff = (float)(rng.NextDouble() * 210.0 - 20.0);
            cloud.position = new Vector3(x, y, zOff);

            int puffs = 3 + rng.Next(3);
            for (int p = 0; p < puffs; p++)
            {
                float sx = 4.5f + (float)rng.NextDouble() * 4.5f;
                float sy = 2.0f + (float)rng.NextDouble() * 1.8f;
                MakeMeshObj(cloud, "Puff", cloudPuffMesh,
                    new Vector3((p - puffs * 0.5f) * 3.4f, (float)(rng.NextDouble() - 0.5) * 1.2f, (float)(rng.NextDouble() - 0.5) * 2.2f),
                    new Vector3(sx, sy, sx * 0.8f),
                    Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), matCloud);
            }

            clouds.Add(new CloudEntry
            {
                tr = cloud,
                driftSpeed = 0.8f + (float)rng.NextDouble() * 1.3f,
                baseY = y,
                zOffset = zOff
            });
        }
    }

    private void BuildSeagulls()
    {
        for (int i = 0; i < 6; i++)
        {
            var root = new GameObject($"Seagull_{i}").transform;
            root.SetParent(transform, false);

            MakePrim(root, "Body", PrimitiveType.Cube, Vector3.zero, new Vector3(0.22f, 0.18f, 0.65f), Vector3.zero, matWhite);

            var wingL = new GameObject("WingL").transform;
            wingL.SetParent(root, false);
            MakePrim(wingL, "BladeL", PrimitiveType.Cube, new Vector3(-0.48f, 0f, 0f), new Vector3(0.92f, 0.05f, 0.28f), Vector3.zero, matWhite);

            var wingR = new GameObject("WingR").transform;
            wingR.SetParent(root, false);
            MakePrim(wingR, "BladeR", PrimitiveType.Cube, new Vector3(0.48f, 0f, 0f), new Vector3(0.92f, 0.05f, 0.28f), Vector3.zero, matWhite);

            gulls.Add(new GullEntry
            {
                root = root,
                wingL = wingL,
                wingR = wingR,
                angle = i * 1.1f,
                radius = 12f + i * 3.5f,
                angularSpeed = (i % 2 == 0 ? 1f : -1f) * (0.38f + i * 0.05f),
                height = 9.5f + (i % 3) * 2.8f,
                flapOffset = i * 1.7f,
                zOffset = 22f + i * 16f
            });
        }
    }

    /// <summary>
    /// Updates scrolling coastal islands, tide-tracking buoys/ships, lighthouse beams, drifting clouds, and seagulls.
    /// </summary>
    public void Tick(float boatZ, float clock, float dt, float waterBaseY = 0f)
    {
        // Wrap scrolling islands, lighthouses, moored ships, and channel buoys smoothly ahead of the boat
        for (int i = 0; i < scrollItems.Count; i++)
        {
            var tr = scrollItems[i];
            var p = tr.position;
            while (p.z < boatZ - WrapBehind) p.z += ScrollSpan;
            while (p.z > boatZ + ScrollSpan - WrapBehind) p.z -= ScrollSpan;
            tr.position = p;
        }

        // Bob channel buoys on the animated tide water surface
        for (int i = 0; i < bobbingBuoys.Count; i++)
        {
            var b = bobbingBuoys[i];
            var p = b.position;
            float waveY = (rules != null ? rules.Height(p.x, p.z, clock) : 0f) + waterBaseY;
            p.y = waveY;
            b.position = p;
            b.localRotation = Quaternion.Euler(Mathf.Sin(clock * 2.1f + i) * 7f, 0f, Mathf.Cos(clock * 1.7f + i) * 9f);
        }

        // Gentle roll + tide heave on moored background ships
        for (int i = 0; i < bobbingShips.Count; i++)
        {
            var s = bobbingShips[i];
            var lp = s.localPosition;
            lp.y = waterBaseY - 0.05f;
            s.localPosition = lp;
            float roll = Mathf.Sin(clock * 1.4f + i * 1.3f) * 5.5f;
            var e = s.localEulerAngles;
            s.localRotation = Quaternion.Euler(Mathf.Cos(clock * 1.1f + i) * 2.5f, e.y, roll);
        }

        // Rotate lighthouse lantern beams
        for (int i = 0; i < lighthouseBeams.Count; i++)
        {
            lighthouseBeams[i].Rotate(0f, 52f * dt, 0f, Space.Self);
        }

        // Drift clouds smoothly ahead of the player
        for (int i = 0; i < clouds.Count; i++)
        {
            var c = clouds[i];
            var p = c.tr.position;
            p.x += c.driftSpeed * dt;
            if (p.x > 80f) p.x = -80f;
            p.z = boatZ + c.zOffset;
            p.y = c.baseY;
            c.tr.position = p;
        }

        // Animate circling seagulls overhead
        for (int i = 0; i < gulls.Count; i++)
        {
            var g = gulls[i];
            g.angle += g.angularSpeed * dt;
            float gx = Mathf.Cos(g.angle) * g.radius;
            float gz = boatZ + g.zOffset + Mathf.Sin(g.angle) * (g.radius * 0.65f);
            float gy = g.height + Mathf.Sin(clock * 1.5f + g.flapOffset) * 0.7f;
            Vector3 nextPos = new Vector3(gx, gy, gz);
            Vector3 dir = nextPos - g.root.position;
            g.root.position = nextPos;
            if (dir.sqrMagnitude > 0.0001f)
            {
                g.root.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
            float flap = Mathf.Sin(clock * 7.5f + g.flapOffset) * 28f;
            g.wingL.localRotation = Quaternion.Euler(0f, 0f, -flap);
            g.wingR.localRotation = Quaternion.Euler(0f, 0f, flap);
        }
    }

    // --- Procedural Sculpted Mesh & Helper Builders ---

    private GameObject SpawnThemePrefab(GameObject prefab, Transform parent, Vector3 localPos, Quaternion localRot, float scale)
    {
        if (prefab == null) return null;
        var inst = Instantiate(prefab, parent);
        inst.transform.localPosition = localPos;
        inst.transform.localRotation = localRot;
        inst.transform.localScale = Vector3.one * (scale > 0.001f ? scale : 1f);
        foreach (var rb in inst.GetComponentsInChildren<Rigidbody>(true))
        {
            Destroy(rb);
        }
        foreach (var col in inst.GetComponentsInChildren<Collider>(true))
        {
            Destroy(col);
        }
        return inst;
    }

    /// <summary>
    /// Instantiates an Asset Store prefab and auto-normalizes its scale by renderer bounds so assets from
    /// different publishers (0.15m rocks vs 55m islands) always fit the harbor proportions cleanly.
    /// </summary>
    private GameObject SpawnNormalizedPrefab(GameObject prefab, Transform parent, Vector3 localPos, Quaternion localRot, float targetExtent, bool alignBottomY)
    {
        if (prefab == null) return null;
        var wrapper = new GameObject("AS_" + prefab.name);
        wrapper.transform.SetParent(parent, false);
        wrapper.transform.localPosition = localPos;
        wrapper.transform.localRotation = localRot;

        var inst = Instantiate(prefab, wrapper.transform);
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        foreach (var rb in inst.GetComponentsInChildren<Rigidbody>(true))
        {
            Destroy(rb);
        }
        foreach (var col in inst.GetComponentsInChildren<Collider>(true))
        {
            Destroy(col);
        }

        Bounds b = CalculateBounds(inst);
        float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (maxDim > 0.001f)
        {
            float factor = targetExtent / maxDim;
            inst.transform.localScale *= factor;
            b = CalculateBounds(inst);
        }

        // Center horizontal pivot onto wrapper so off-center Asset Store meshes never protrude unexpectedly
        Vector3 pivotFix = new Vector3(wrapper.transform.position.x - b.center.x, 0f, wrapper.transform.position.z - b.center.z);
        if (alignBottomY)
        {
            pivotFix.y = wrapper.transform.position.y - b.min.y;
        }
        inst.transform.position += pivotFix;
        return wrapper;
    }

    private static Bounds CalculateBounds(GameObject root)
    {
        var rends = root.GetComponentsInChildren<Renderer>(true);
        Bounds b = new Bounds(root.transform.position, Vector3.one);
        bool hasAny = false;
        for (int i = 0; i < rends.Length; i++)
        {
            if (!hasAny) { b = rends[i].bounds; hasAny = true; }
            else b.Encapsulate(rends[i].bounds);
        }
        return b;
    }

    private GameObject MakePrim(Transform parent, string label, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = label;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        obj.transform.localRotation = Quaternion.Euler(euler);
        var col = obj.GetComponent<Collider>();
        if (col != null) Destroy(col);
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        return obj;
    }

    private GameObject MakeMeshObj(Transform parent, string label, Mesh mesh, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
    {
        var go = new GameObject(label);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localRotation = rot;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    /// <summary>
    /// Creates a flat-shaded low-poly rocky/hill dome mesh with crisp faceted normals.
    /// </summary>
    private static Mesh CreateFacetedPolyMesh(int radialSegments, float jitter, int seed, bool flatBottom)
    {
        var rng = new System.Random(seed);
        int rings = 4;
        var baseVerts = new List<Vector3>();
        baseVerts.Add(new Vector3(0f, 1.0f, 0f)); // top apex

        for (int r = 1; r <= rings; r++)
        {
            float phi = (r / (float)rings) * (flatBottom ? Mathf.PI * 0.55f : Mathf.PI * 0.88f);
            float y = Mathf.Cos(phi);
            float rad = Mathf.Sin(phi);
            for (int s = 0; s < radialSegments; s++)
            {
                float theta = (s / (float)radialSegments) * Mathf.PI * 2f;
                float n = 1f + ((float)rng.NextDouble() * 2f - 1f) * jitter;
                baseVerts.Add(new Vector3(Mathf.Cos(theta) * rad * n, y * (flatBottom && r == rings ? 0f : 1f), Mathf.Sin(theta) * rad * n));
            }
        }
        baseVerts.Add(new Vector3(0f, flatBottom ? -0.1f : -0.75f, 0f)); // bottom apex

        var triVerts = new List<Vector3>();
        var triIndices = new List<int>();
        void AddTri(int a, int b, int c)
        {
            int idx = triVerts.Count;
            triVerts.Add(baseVerts[a]);
            triVerts.Add(baseVerts[b]);
            triVerts.Add(baseVerts[c]);
            triIndices.Add(idx);
            triIndices.Add(idx + 1);
            triIndices.Add(idx + 2);
        }

        // Top cap
        for (int s = 0; s < radialSegments; s++)
        {
            int next = (s + 1) % radialSegments;
            AddTri(0, 1 + next, 1 + s);
        }
        // Middle bands
        for (int r = 0; r < rings - 1; r++)
        {
            int rowA = 1 + r * radialSegments;
            int rowB = 1 + (r + 1) * radialSegments;
            for (int s = 0; s < radialSegments; s++)
            {
                int next = (s + 1) % radialSegments;
                AddTri(rowA + s, rowA + next, rowB + next);
                AddTri(rowA + s, rowB + next, rowB + s);
            }
        }
        // Bottom cap
        int botIdx = baseVerts.Count - 1;
        int lastRow = 1 + (rings - 1) * radialSegments;
        for (int s = 0; s < radialSegments; s++)
        {
            int next = (s + 1) % radialSegments;
            AddTri(lastRow + s, lastRow + next, botIdx);
        }

        var mesh = new Mesh();
        mesh.SetVertices(triVerts);
        mesh.SetTriangles(triIndices, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Mesh CreateFacetedIslandMesh(int segments, int seed)
    {
        return CreateFacetedPolyMesh(segments, 0.22f, seed, true);
    }

    private static Mesh CreateTriangleSailMesh()
    {
        var verts = new[]
        {
            new Vector3(0f, 0f, 0f), new Vector3(0f, 1f, 0f), new Vector3(0f, 0.08f, -1f),
            new Vector3(0f, 0f, 0f), new Vector3(0f, 0.08f, -1f), new Vector3(0f, 1f, 0f),
        };
        var tris = new[] { 0, 1, 2, 3, 4, 5 };
        var m = new Mesh();
        m.vertices = verts;
        m.triangles = tris;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}
