using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds and swaps visible 3D boat evolution stages (Timber Raft -> Harbor Sailboat -> Hydro Speedboat)
/// as the player buys upgrades in the Shipyard.
/// </summary>
public class BoatEvolutionVisuals : MonoBehaviour
{
    public int CurrentStage { get; private set; } = -1;
    public string CurrentStageName => StageNames[Mathf.Clamp(CurrentStage, 0, StageNames.Length - 1)];

    private static readonly string[] StageNames = { "Timber Raft", "Harbor Sailboat", "Hydro Speedboat" };

    private Transform animPivot;
    private Animator boatAnimator;
    private Transform stage0Raft;
    private Transform stage1Sailboat;
    private Transform stage2Speedboat;
    private readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
    private float punchTimer;

    private static readonly int HashIsSailing = Animator.StringToHash("IsSailing");
    private static readonly int HashIsJumping = Animator.StringToHash("IsJumping");
    private static readonly int HashIsBoosting = Animator.StringToHash("IsBoosting");
    private static readonly int HashHit = Animator.StringToHash("Hit");

    public Animator AnimatorComponent => boatAnimator;

    public void Build()
    {
        // Dedicated child pivot driven by the 5-state Unity AnimatorController (IdleDock, Sailing, Jumping, TurboBoost, HitRecoil)
        animPivot = new GameObject("BoatAnimPivot").transform;
        animPivot.SetParent(transform, false);
        var ctrl = Resources.Load<RuntimeAnimatorController>("Animations/BoatAnimator");
        boatAnimator = animPivot.gameObject.AddComponent<Animator>();
        if (ctrl != null)
        {
            boatAnimator.runtimeAnimatorController = ctrl;
        }

        var theme = BreakwaterAssetTheme.Load();
        stage0Raft = TryBuildFromPrefab(theme != null ? theme.stage0RaftPrefab : null, "Stage0_TimberRaft",
            theme != null ? theme.stage0PositionOffset : Vector3.zero,
            theme != null ? theme.stage0RotationOffset : Vector3.zero,
            theme != null ? theme.stage0Scale : Vector3.one) ?? BuildRaft();

        stage1Sailboat = TryBuildFromPrefab(theme != null ? theme.stage1SailboatPrefab : null, "Stage1_HarborSailboat",
            theme != null ? theme.stage1PositionOffset : Vector3.zero,
            theme != null ? theme.stage1RotationOffset : Vector3.zero,
            theme != null ? theme.stage1Scale : Vector3.one) ?? BuildSailboat();

        stage2Speedboat = TryBuildFromPrefab(theme != null ? theme.stage2SpeedboatPrefab : null, "Stage2_HydroSpeedboat",
            theme != null ? theme.stage2PositionOffset : Vector3.zero,
            theme != null ? theme.stage2RotationOffset : Vector3.zero,
            theme != null ? theme.stage2Scale : Vector3.one) ?? BuildSpeedboat();

        ApplyEvolution(0, false);
    }

    public void UpdateAnimatorState(bool isSailing, bool isJumping, bool isBoosting)
    {
        if (boatAnimator == null || boatAnimator.runtimeAnimatorController == null) return;
        boatAnimator.SetBool(HashIsSailing, isSailing);
        boatAnimator.SetBool(HashIsJumping, isJumping);
        boatAnimator.SetBool(HashIsBoosting, isBoosting);
    }

    public void TriggerHitAnim()
    {
        if (boatAnimator == null || boatAnimator.runtimeAnimatorController == null) return;
        boatAnimator.SetTrigger(HashHit);
    }

    private Transform TryBuildFromPrefab(GameObject prefab, string rootName, Vector3 posOffset, Vector3 rotOffset, Vector3 scale)
    {
        if (prefab == null) return null;
        var root = new GameObject(rootName).transform;
        root.SetParent(animPivot != null ? animPivot : transform, false);

        var inst = Instantiate(prefab, root);
        inst.transform.localPosition = posOffset;
        inst.transform.localRotation = Quaternion.Euler(rotOffset);
        inst.transform.localScale = scale == Vector3.zero ? Vector3.one : scale;

        // Strip physics components from decorative Asset Store meshes so they don't interfere with Hull physics
        foreach (var rb in inst.GetComponentsInChildren<Rigidbody>(true))
        {
            Destroy(rb);
        }
        foreach (var col in inst.GetComponentsInChildren<Collider>(true))
        {
            Destroy(col);
        }
        return root;
    }

    public bool ApplyEvolution(int totalUpgradeLevels, bool playPunch)
    {
        int targetStage = totalUpgradeLevels >= 10 ? 2 : totalUpgradeLevels >= 4 ? 1 : 0;
        bool changed = CurrentStage != -1 && CurrentStage != targetStage;
        CurrentStage = targetStage;

        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (stage0Raft != null) stage0Raft.gameObject.SetActive(targetStage == 0);
        if (stage1Sailboat != null) stage1Sailboat.gameObject.SetActive(targetStage == 1);
        if (stage2Speedboat != null) stage2Speedboat.gameObject.SetActive(targetStage == 2);

        if (playPunch && changed)
        {
            punchTimer = 0.45f;
        }
        else if (!playPunch)
        {
            punchTimer = 0f;
            transform.localScale = Vector3.one;
        }
        return changed;
    }

    public static int NextEvolutionThreshold(int totalUpgradeLevels)
    {
        if (totalUpgradeLevels < 4) return 4;
        if (totalUpgradeLevels < 10) return 10;
        return -1;
    }

    private void Update()
    {
        if (punchTimer > 0f)
        {
            punchTimer = Mathf.Max(0f, punchTimer - Time.deltaTime);
            float s = 1f + Mathf.Sin(punchTimer / 0.45f * Mathf.PI) * 0.25f;
            transform.localScale = Vector3.one * s;
        }
        else if (transform.localScale != Vector3.one)
        {
            transform.localScale = Vector3.one;
        }
    }

    private Transform BuildRaft()
    {
        var root = new GameObject("Stage0_TimberRaft").transform;
        root.SetParent(animPivot != null ? animPivot : transform, false);

        Color wood = new Color(0.58f, 0.38f, 0.20f);
        Color darkWood = new Color(0.38f, 0.24f, 0.12f);
        Color cloth = new Color(0.95f, 0.90f, 0.78f);

        // Twin log floats + wooden planks
        MakePart(root, "LeftLog", PrimitiveType.Cylinder, new Vector3(-0.55f, 0f, 0f), new Vector3(0.45f, 1.35f, 0.45f), new Vector3(90f, 0f, 0f), darkWood);
        MakePart(root, "RightLog", PrimitiveType.Cylinder, new Vector3(0.55f, 0f, 0f), new Vector3(0.45f, 1.35f, 0.45f), new Vector3(90f, 0f, 0f), darkWood);
        MakePart(root, "Deck", PrimitiveType.Cube, new Vector3(0f, 0.16f, 0f), new Vector3(1.35f, 0.14f, 2.4f), Vector3.zero, wood);
        MakePart(root, "Mast", PrimitiveType.Cylinder, new Vector3(0f, 0.95f, 0.15f), new Vector3(0.10f, 0.85f, 0.10f), Vector3.zero, darkWood);
        MakePart(root, "ClothSail", PrimitiveType.Cube, new Vector3(0f, 1.15f, 0.22f), new Vector3(1.05f, 0.85f, 0.06f), Vector3.zero, cloth);
        return root;
    }

    private Transform BuildSailboat()
    {
        var root = new GameObject("Stage1_HarborSailboat").transform;
        root.SetParent(animPivot != null ? animPivot : transform, false);

        Color coral = new Color(0.98f, 0.28f, 0.15f);
        Color teal = new Color(0.05f, 0.49f, 0.57f);
        Color gold = new Color(1f, 0.72f, 0.15f);

        MakePart(root, "Hull", PrimitiveType.Sphere, Vector3.zero, new Vector3(1.45f, 0.72f, 2.95f), Vector3.zero, coral);
        MakePart(root, "Cabin", PrimitiveType.Cube, new Vector3(0f, 0.42f, -0.35f), new Vector3(0.85f, 0.52f, 1.0f), Vector3.zero, Color.white);
        MakePart(root, "CabinRoof", PrimitiveType.Cube, new Vector3(0f, 0.72f, -0.35f), new Vector3(0.98f, 0.10f, 1.12f), Vector3.zero, teal);
        MakePart(root, "Mast", PrimitiveType.Cylinder, new Vector3(0f, 1.25f, 0.35f), new Vector3(0.10f, 1.1f, 0.10f), Vector3.zero, gold);
        MakePart(root, "MainSail", PrimitiveType.Cube, new Vector3(0f, 1.45f, 0.10f), new Vector3(0.08f, 1.35f, 1.05f), new Vector3(0f, 18f, 0f), Color.white);
        MakePart(root, "Pennant", PrimitiveType.Cube, new Vector3(0f, 2.25f, 0.25f), new Vector3(0.06f, 0.18f, 0.42f), Vector3.zero, gold);
        return root;
    }

    private Transform BuildSpeedboat()
    {
        var root = new GameObject("Stage2_HydroSpeedboat").transform;
        root.SetParent(animPivot != null ? animPivot : transform, false);

        Color navy = new Color(0.09f, 0.19f, 0.35f);
        Color coral = new Color(0.98f, 0.30f, 0.16f);
        Color cyanGlow = new Color(0.22f, 0.88f, 0.98f);
        Color gold = new Color(1f, 0.75f, 0.18f);

        MakePart(root, "MainHull", PrimitiveType.Sphere, Vector3.zero, new Vector3(1.55f, 0.68f, 3.35f), Vector3.zero, navy);
        MakePart(root, "TrimStripe", PrimitiveType.Cube, new Vector3(0f, 0.25f, 0.15f), new Vector3(0.95f, 0.20f, 2.75f), Vector3.zero, coral);
        MakePart(root, "Canopy", PrimitiveType.Sphere, new Vector3(0f, 0.46f, 0.05f), new Vector3(0.88f, 0.48f, 1.45f), Vector3.zero, cyanGlow);
        MakePart(root, "Spoiler", PrimitiveType.Cube, new Vector3(0f, 0.68f, -1.20f), new Vector3(1.50f, 0.10f, 0.35f), new Vector3(-8f, 0f, 0f), gold);

        // Twin hydro-jet engines
        MakePart(root, "EngineL", PrimitiveType.Cylinder, new Vector3(-0.46f, 0.22f, -1.45f), new Vector3(0.32f, 0.38f, 0.32f), new Vector3(90f, 0f, 0f), Color.white);
        MakePart(root, "EngineR", PrimitiveType.Cylinder, new Vector3(0.46f, 0.22f, -1.45f), new Vector3(0.32f, 0.38f, 0.32f), new Vector3(90f, 0f, 0f), Color.white);
        MakePart(root, "JetL", PrimitiveType.Sphere, new Vector3(-0.46f, 0.22f, -1.78f), new Vector3(0.24f, 0.24f, 0.28f), Vector3.zero, cyanGlow);
        MakePart(root, "JetR", PrimitiveType.Sphere, new Vector3(0.46f, 0.22f, -1.78f), new Vector3(0.24f, 0.24f, 0.28f), Vector3.zero, cyanGlow);
        return root;
    }

    private void MakePart(Transform parent, string label, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Color color)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = label;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        obj.transform.localRotation = Quaternion.Euler(euler);

        var col = obj.GetComponent<Collider>();
        if (col != null) Destroy(col);

        if (!materials.TryGetValue(color, out var mat))
        {
            mat = BreakwaterMaterials.CreateLitMaterial(color);
            materials[color] = mat;
        }
        obj.GetComponent<Renderer>().sharedMaterial = mat;
    }
}
