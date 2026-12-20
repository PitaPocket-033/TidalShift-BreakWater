using UnityEngine;

/// <summary>
/// Central registry for Unity Asset Store prefabs, skyboxes, UI sprites, and audio tracks.
/// Place at Assets/Breakwater/Resources/BreakwaterAssetTheme.asset.
/// Any assigned Asset Store asset automatically overrides the built-in stylized low-poly fallback.
/// </summary>
[CreateAssetMenu(fileName = "BreakwaterAssetTheme", menuName = "Breakwater/Asset Store Theme")]
public class BreakwaterAssetTheme : ScriptableObject
{
    private static BreakwaterAssetTheme cached;
    public static BreakwaterAssetTheme Load()
    {
        if (cached == null)
        {
            cached = Resources.Load<BreakwaterAssetTheme>("BreakwaterAssetTheme");
        }
        return cached;
    }

    public static void ClearCache()
    {
        cached = null;
    }

    [Header("Vessel Prefabs (e.g., 25 Boats And Ships / Boats - PolyPack)")]
    public GameObject stage0RaftPrefab;
    public Vector3 stage0Scale = Vector3.one;
    public Vector3 stage0RotationOffset = Vector3.zero;
    public Vector3 stage0PositionOffset = Vector3.zero;

    public GameObject stage1SailboatPrefab;
    public Vector3 stage1Scale = Vector3.one;
    public Vector3 stage1RotationOffset = Vector3.zero;
    public Vector3 stage1PositionOffset = Vector3.zero;

    public GameObject stage2SpeedboatPrefab;
    public Vector3 stage2Scale = Vector3.one;
    public Vector3 stage2RotationOffset = Vector3.zero;
    public Vector3 stage2PositionOffset = Vector3.zero;

    [Header("Background Skyboxes (e.g., Fantasy Skybox FREE / AllSky Free)")]
    [Tooltip("Optional per-level skybox materials (Index 0 = Level 1 ... Index 4 = Level 5).")]
    public Material[] levelSkyboxes = new Material[5];

    [Header("Background Environment Prefabs (Unity Asset Store)")]
    public GameObject[] islandPrefabs;
    public float islandScale = 1f;
    public GameObject[] lighthousePrefabs;
    public GameObject[] palmTreePrefabs;
    public float palmTreeScale = 1f;
    public GameObject[] coastalRockPrefabs;
    public float coastalRockScale = 1f;
    public GameObject pierPrefab;
    public GameObject lifebuoyPrefab;
    public GameObject[] harborPropPrefabs;
    public float harborPropScale = 1f;
    public GameObject[] backgroundShipPrefabs;
    public float backgroundShipScale = 1f;

    [Header("Obstacle & Pickup Prefabs (Asset Store Props)")]
    public GameObject coinPrefab;
    public GameObject jumpPrefab;
    public GameObject bombPrefab;
    public GameObject invulnShieldPrefab;
    public GameObject rockPrefab;
    public GameObject logPrefab;
    public GameObject reefPropPrefab;
    public GameObject bridgePropPrefab;
    public GameObject cratePrefab;
    public GameObject coastalPropPrefab;

    [Header("Water Material (Optional Asset Store Water Shader)")]
    public Material customWaterMaterial;

    [Header("UI Sprites (Optional Asset Store GUI Pack)")]
    public Sprite panelBackgroundSprite;
    public Sprite cardSprite;
    public Sprite buttonSprite;
    public Sprite progressFillSprite;

    [Header("Music Clips (Optional Asset Store BGM)")]
    public AudioClip menuMusicClip;
    public AudioClip sailingMusicClip;
    public AudioClip[] levelMusicClips = new AudioClip[5];
}
