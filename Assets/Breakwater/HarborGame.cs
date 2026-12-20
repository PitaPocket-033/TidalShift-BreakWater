// Ahmed Sajeel - 241976
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

[RequireComponent(typeof(HarborRules))]
public class HarborGame : MonoBehaviour
{
    public enum GamePhase { Splash, Menu, LevelSelect, Shop, Settings, Credits, Dock, Sailing, Paused, Result, MockAd }

    public static HarborGame Instance { get; private set; }

    public GamePhase Phase { get; private set; } = GamePhase.Splash;
    public Rigidbody Hull { get; private set; }

    public SaveData Save { get; private set; }
    public EconomyManager Economy { get; private set; }
    public LevelManager Levels { get; private set; }
    public AudioManager Audio { get; private set; }
    public PoolManager Pool { get; private set; }
    public BoatEvolutionVisuals BoatVisuals { get; private set; }
    public NaturalDisasterManager Disasters { get; private set; }
    public PatrolBoatManager Patrols { get; private set; }
    public DailyTideChallengeService OnlineTide { get; private set; }
    public UIManager UI { get; private set; }

    // Live run state properties for UIManager
    public LevelData ActiveLevel => Levels.CurrentLevel;
    public int RunCoins { get; private set; }
    public int RunHull { get; private set; }
    public int MaxHull => Economy != null ? Economy.MaxHull : 1;
    public float TideCooldownDuration { get; private set; } = 4.0f;
    public float TideCooldownRemaining { get; private set; }
    public bool IsTideReady => TideCooldownRemaining <= 0.001f;
    public float TideCooldownProgress => TideCooldownDuration > 0.01f ? 1f - Mathf.Clamp01(TideCooldownRemaining / TideCooldownDuration) : 1f;
    public int TideCharges => IsTideReady ? 1 : 0;
    public bool IsHighTide { get; private set; }
    public float TideHeightBlend { get; private set; }
    public float CurrentWaterBaseY => rules != null ? Mathf.Lerp(rules.lowTideWaterY, rules.highTideWaterY, TideHeightBlend) : 0f;

    // Dual independent item slots (Jump + Bomb) so picking up one NEVER blocks the other
    public int JumpCharges { get; private set; }
    public int BombCharges { get; private set; }
    public bool HasInvulnBuff { get; private set; }
    public bool IsInvulnerable => Phase == GamePhase.Sailing && RunElapsed < invulnEnd;
    public float InvulnRemaining => IsInvulnerable ? Mathf.Max(0f, invulnEnd - RunElapsed) : 0f;
    public float InvulnProgress => IsInvulnerable ? Mathf.Clamp01(InvulnRemaining / InvulnDuration) : 0f;
    private const float InvulnDuration = 8.0f;
    public bool IsJumping => Phase == GamePhase.Sailing && RunElapsed < hopEnd;
    public float JumpCooldownProgress => rules != null && RunElapsed < jumpReadyAt
        ? 1f - Mathf.Clamp01((jumpReadyAt - RunElapsed) / Mathf.Max(0.1f, rules.hopRecovery))
        : 1f;
    public string ActiveItem => JumpCharges > 0 ? "Jump" : (BombCharges > 0 ? "Bomb" : "");
    public int ItemUses => JumpCharges + BombCharges;
    public float RunElapsed { get; private set; }
    public float CourseLength => rules != null ? rules.length : 220f;
    public float LaunchPullNormalized => rules != null ? Mathf.Clamp01(pull / rules.fullPull) : 0f;
    public bool IsDraggingLaunch => dragging;
    public string ContextCue { get; private set; } = "";

    // Last result state
    public bool LastWon { get; private set; }
    public string LastOutcome { get; private set; } = "";
    public int LastPayout { get; private set; }
    public int LastStars { get; private set; }
    public int LastScore { get; private set; }
    public bool LastNewRecord { get; private set; }
    public bool AdBonusClaimed { get; private set; }

    public event Action<GamePhase> OnPhaseChanged;
    public event Action OnRunDataUpdated;
    public event Action<Color, float> OnScreenFlash;

    private HarborRules rules;
    private Camera chase;
    private CinemachineCamera cmCamera;
    private CinemachineFollow cmFollow;
    private CinemachineImpulseSource cmImpulse;
    private Transform cmFollowTarget;
    private Transform cmLookTarget;
    private HarborEnvironmentBuilder envBuilder;
    private Mesh sea;
    private Vector3[] vertices;
    private const int SeaRows = 62;
    private const int SeaCols = 17;

    private Material seaMat;
    private Material coastMat;
    private readonly Dictionary<Color, Material> staticPaints = new Dictionary<Color, Material>();
    private readonly List<Transform> beaconTransforms = new List<Transform>();
    private readonly List<Transform> chevronTransforms = new List<Transform>();
    private Transform finishArch;

    private GamePhase phaseBeforePause = GamePhase.Sailing;
    private float clock, pull, stick, touchSteerButton, hopStart, hopEnd, jumpReadyAt, speedBoostEnd, invulnEnd, noticeUntil;
    private float wakeTimer, shakeTrauma, scalePunch, seaMeshTimer;
    private float tideAnimStart, tideAnimFrom, tideAnimTo, tideSurgePulse;
    private bool wasJumpingLastFrame;
    private Transform jumpShadowTransform;
    private Transform invulnShieldTransform;

    // Visible flying 3D bomb projectile when firing Bomb [F]
    private class FlyingBomb
    {
        public GameObject obj;
        public HarborMarker target;
        public PatrolBoatUnit patrolTarget;
        public Vector3 startPos;
        public Vector3 endPos;
        public float startTime;
        public float duration;
        public bool firedWhileJumping;
    }
    private readonly List<FlyingBomb> activeBombs = new List<FlyingBomb>();
    private readonly Stack<GameObject> pooledBombVisuals = new Stack<GameObject>();
    private Vector3[] seaNormals;
    private Bounds seaBounds;
    private bool dragging;
    private Vector2 origin;
    private int finger = -1;
    private Vector3 pausedVelocity;
    private string noticeText = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (!FindAnyObjectByType<HarborGame>())
        {
            new GameObject("Harbor Mouth").AddComponent<HarborGame>();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        rules = GetComponent<HarborRules>();

        Screen.orientation = ScreenOrientation.Portrait;
#if UNITY_STANDALONE && !UNITY_EDITOR
        Screen.SetResolution(540, 960, FullScreenMode.Windowed);
#endif
        Time.timeScale = 1f;

        Save = SaveSystem.Load();
        Economy = new EconomyManager();
        Economy.Initialize(Save);

        Levels = new LevelManager();
        Levels.Initialize(Save);

        Audio = gameObject.AddComponent<AudioManager>();
        Audio.Initialize(Save);

        SetupLighting();
        SetupCamera();
        SetupBoat();

        Pool = gameObject.AddComponent<PoolManager>();
        Pool.Initialize(this);

        Disasters = gameObject.AddComponent<NaturalDisasterManager>();
        Disasters.Initialize(this);

        Patrols = gameObject.AddComponent<PatrolBoatManager>();
        Patrols.Initialize(this);

        OnlineTide = DailyTideChallengeService.Instance != null
            ? DailyTideChallengeService.Instance
            : gameObject.AddComponent<DailyTideChallengeService>();

        BuildStaticHarbor();
        envBuilder = gameObject.AddComponent<HarborEnvironmentBuilder>();
        envBuilder.Initialize(rules);
        MakeSea();

        BoatVisuals.ApplyEvolution(Economy.TotalUpgradeLevels, false);

        UI = gameObject.AddComponent<UIManager>();
        UI.Initialize(this);

        ApplyLevelAtmosphere(Levels.CurrentLevel);
        SetPhase(GamePhase.Splash);
    }

    private int lastSyncedIapCoins = -1;

    private void Start()
    {
        if (IAPManager.Instance == null)
        {
            new GameObject("IAP").AddComponent<IAPManager>();
        }
        if (GameAds.Instance == null)
        {
            new GameObject("GameAds").AddComponent<GameAds>();
        }

        if (IAPManager.Instance != null && IAPManager.Instance.Wallet != null)
        {
            lastSyncedIapCoins = IAPManager.Instance.Wallet.Coins;
            IAPManager.Instance.Wallet.OnChanged += OnMonetizationWalletChanged;
            IAPManager.Instance.OnStoreReady += HandleStoreReady;
        }
    }

    private void HandleStoreReady() => OnRunDataUpdated?.Invoke();

    private void OnDestroy()
    {
        if (IAPManager.Instance != null)
        {
            IAPManager.Instance.OnStoreReady -= HandleStoreReady;
            if (IAPManager.Instance.Wallet != null)
                IAPManager.Instance.Wallet.OnChanged -= OnMonetizationWalletChanged;
        }
    }

    private void OnMonetizationWalletChanged()
    {
        if (IAPManager.Instance == null || IAPManager.Instance.Wallet == null) return;
        int current = IAPManager.Instance.Wallet.Coins;
        if (lastSyncedIapCoins >= 0 && current > lastSyncedIapCoins)
        {
            int delta = current - lastSyncedIapCoins;
            Economy.AddCoins(delta);
            Audio?.PlayUpgrade();
            Pool?.SpawnBurst(Hull.position + Vector3.up * 1.4f, new Color(1f, 0.82f, 0.18f), 20, 5f, 0.28f);
        }
        lastSyncedIapCoins = current;
        OnRunDataUpdated?.Invoke();
    }

    private void SetupLighting()
    {
        if (FindAnyObjectByType<Light>() == null)
        {
            var sunGo = new GameObject("SunLight");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.96f, 0.88f);
            sun.intensity = 1.25f;
            sunGo.transform.rotation = Quaternion.Euler(46f, -32f, 0f);
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.56f, 0.76f, 0.88f);
        RenderSettings.ambientEquatorColor = new Color(0.38f, 0.54f, 0.62f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.28f, 0.34f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 68f;
        RenderSettings.fogEndDistance = 175f;
    }

    private void SetupCamera()
    {
        chase = Camera.main;
        if (!chase) chase = new GameObject("Chase camera").AddComponent<Camera>();
        chase.clearFlags = CameraClearFlags.SolidColor;
        chase.backgroundColor = new Color(0.64f, 0.85f, 0.90f);
        chase.fieldOfView = 57f;

        // Wire Cinemachine 3.x Brain, Follow Camera, Rotation Composer & Impulse Shake (Course Topic: Controllers & Camera)
        if (chase.GetComponent<CinemachineBrain>() == null)
        {
            chase.gameObject.AddComponent<CinemachineBrain>();
        }

        cmFollowTarget = new GameObject("CinemachineFollowTarget").transform;
        cmFollowTarget.SetParent(transform, false);
        cmLookTarget = new GameObject("CinemachineLookTarget").transform;
        cmLookTarget.SetParent(transform, false);

        var cmObj = new GameObject("TidalCinemachineCamera");
        cmObj.transform.SetParent(transform, false);
        cmCamera = cmObj.AddComponent<CinemachineCamera>();
        cmCamera.Priority = 20;
        cmCamera.Target.TrackingTarget = cmFollowTarget;
        cmCamera.Target.CustomLookAtTarget = true;
        cmCamera.Target.LookAtTarget = cmLookTarget;
        cmCamera.Lens.FieldOfView = 57f;
        cmCamera.Lens.NearClipPlane = 0.25f;
        cmCamera.Lens.FarClipPlane = 300f;

        cmFollow = cmObj.AddComponent<CinemachineFollow>();
        cmFollow.FollowOffset = new Vector3(0f, 5.4f, -10.2f);
        cmFollow.TrackerSettings.PositionDamping = new Vector3(0.18f, 0.14f, 0.08f);

        var composer = cmObj.AddComponent<CinemachineRotationComposer>();
        composer.Damping = new Vector2(0.10f, 0.10f);

        cmObj.AddComponent<CinemachineImpulseListener>();

        cmImpulse = gameObject.AddComponent<CinemachineImpulseSource>();
        cmImpulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
        cmImpulse.ImpulseDefinition.ImpulseDuration = 0.26f;
    }

    private void FireCameraImpulse(float strength)
    {
        shakeTrauma = Mathf.Min(1f, shakeTrauma + strength);
        if (cmImpulse != null)
        {
            cmImpulse.GenerateImpulse(new Vector3(0.42f, 0.34f, 0f) * strength);
        }
    }

    private void SetupBoat()
    {
        var body = new GameObject("Pilot boat");
        Hull = body.AddComponent<Rigidbody>();
        Hull.useGravity = false;
        Hull.constraints = RigidbodyConstraints.FreezeRotation;
        Hull.interpolation = RigidbodyInterpolation.Interpolate;
        body.AddComponent<BoxCollider>().size = new Vector3(0.95f, 0.8f, 2.0f);

        var modelObj = new GameObject("BoatVisuals");
        modelObj.transform.SetParent(body.transform, false);
        BoatVisuals = modelObj.AddComponent<BoatEvolutionVisuals>();
        BoatVisuals.Build();

        // Water-surface drop shadow disc that makes airborne jump height unmistakably clear
        var shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        shadow.name = "JumpWaterShadow";
        shadow.transform.SetParent(body.transform, false);
        shadow.transform.localPosition = new Vector3(0f, -0.05f, 0f);
        shadow.transform.localScale = new Vector3(1.6f, 0.02f, 2.8f);
        var sc = shadow.GetComponent<Collider>();
        if (sc != null) Destroy(sc);
        shadow.GetComponent<Renderer>().sharedMaterial = BreakwaterMaterials.CreateLitMaterial(new Color(0.02f, 0.14f, 0.22f), 0.1f, 0f);
        shadow.SetActive(false);
        jumpShadowTransform = shadow.transform;

        // Orbiting 3D Unity Asset Store Invulnerability Shields protecting the boat while Invulnerability is active!
        var shieldRoot = new GameObject("InvulnShieldAura").transform;
        shieldRoot.SetParent(modelObj.transform, false);
        shieldRoot.localPosition = new Vector3(0f, 1.05f, 0f);
        var theme = BreakwaterAssetTheme.Load();
        if (theme != null && theme.invulnShieldPrefab != null)
        {
            for (int r = 0; r < 4; r++)
            {
                float ang = r * 90f * Mathf.Deg2Rad;
                var sh = Instantiate(theme.invulnShieldPrefab, shieldRoot);
                sh.name = "OrbitShield_" + r;
                foreach (var rb in sh.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
                foreach (var c in sh.GetComponentsInChildren<Collider>(true)) Destroy(c);
                sh.transform.localPosition = new Vector3(Mathf.Sin(ang) * 2.15f, 0f, Mathf.Cos(ang) * 2.55f);
                sh.transform.localRotation = Quaternion.Euler(0f, r * 90f, 0f);
                var sRends = sh.GetComponentsInChildren<Renderer>(true);
                if (sRends.Length > 0)
                {
                    Bounds sb = sRends[0].bounds;
                    for (int i = 1; i < sRends.Length; i++) sb.Encapsulate(sRends[i].bounds);
                    float smax = Mathf.Max(sb.size.x, Mathf.Max(sb.size.y, sb.size.z));
                    if (smax > 0.001f) sh.transform.localScale *= (1.45f / smax);
                }
            }
        }
        else
        {
            var goldMat = BreakwaterMaterials.CreateLitMaterial(new Color(1f, 0.84f, 0.16f), 0.9f, 0.3f);
            var magMat = BreakwaterMaterials.CreateLitMaterial(new Color(0.95f, 0.26f, 1f), 0.9f, 0.25f);
            for (int r = 0; r < 2; r++)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "ShieldRing_" + r;
                ring.transform.SetParent(shieldRoot, false);
                ring.transform.localPosition = Vector3.zero;
                ring.transform.localRotation = Quaternion.Euler(r == 0 ? 18f : -18f, 0f, r == 0 ? 22f : -22f);
                ring.transform.localScale = new Vector3(3.15f, 0.08f, 3.85f);
                var rc = ring.GetComponent<Collider>();
                if (rc != null) Destroy(rc);
                ring.GetComponent<Renderer>().sharedMaterial = r == 0 ? goldMat : magMat;
            }
        }
        shieldRoot.gameObject.SetActive(false);
        invulnShieldTransform = shieldRoot;
    }

    private Material GetStaticMaterial(Color color, bool storeCoast = false)
    {
        if (storeCoast && coastMat != null) return coastMat;
        if (!staticPaints.TryGetValue(color, out var mat))
        {
            mat = BreakwaterMaterials.CreateLitMaterial(color);
            staticPaints[color] = mat;
        }
        if (storeCoast) coastMat = mat;
        return mat;
    }

    private GameObject MakeStaticShape(string label, PrimitiveType type, Vector3 pos, Vector3 scale, Color color, Transform parent = null, bool isCoast = false)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = label;
        obj.transform.SetParent(parent ? parent : transform, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        var col = obj.GetComponent<Collider>();
        if (col != null) col.enabled = false;
        obj.GetComponent<Renderer>().sharedMaterial = GetStaticMaterial(color, isCoast);
        return obj;
    }

    private void BuildStaticHarbor()
    {
        Color gold = new Color(1f, 0.70f, 0.13f);
        Color coral = new Color(0.98f, 0.28f, 0.15f);

        for (int i = -1; i <= 1; i += 2)
        {
            var beacon = MakeStaticShape("HarborBeacon", PrimitiveType.Cylinder, new Vector3(i * 7.5f, 1.8f, 220f), new Vector3(1.3f, 3.2f, 1.3f), coral);
            beaconTransforms.Add(beacon.transform);
        }

        // Harbor finish banner bar
        var archObj = MakeStaticShape("FinishArch", PrimitiveType.Cube, new Vector3(0f, 4.4f, 220f), new Vector3(15.5f, 0.65f, 0.65f), gold);
        finishArch = archObj.transform;

        // Reusable current chevrons
        for (int idx = 0; idx < 24; idx++)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var ch = MakeStaticShape("CurrentChevron", PrimitiveType.Cube, new Vector3(-2f, 0.22f, -50f), new Vector3(1.3f, 0.06f, 0.13f), Color.white);
                ch.transform.rotation = Quaternion.Euler(0f, s * 30f, 0f);
                chevronTransforms.Add(ch.transform);
            }
        }
    }

    private void MakeSea()
    {
        seaMat = BreakwaterMaterials.CreateWaterMaterial(new Color(0.05f, 0.49f, 0.57f));

        var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
        water.name = "WaveSurface";
        water.transform.SetParent(transform, false);
        var col = water.GetComponent<Collider>();
        if (col != null) col.enabled = false;
        water.GetComponent<Renderer>().sharedMaterial = seaMat;

        sea = new Mesh();
        water.GetComponent<MeshFilter>().mesh = sea;
        vertices = new Vector3[SeaRows * SeaCols];
        int[] indices = new int[(SeaRows - 1) * (SeaCols - 1) * 6];
        for (int z = 0; z < SeaRows; z++)
        {
            for (int x = 0; x < SeaCols; x++)
            {
                int n = z * SeaCols + x;
                vertices[n] = new Vector3((x - 4) * 5f, 0f, z * 2f - 20f);
                if (z == SeaRows - 1 || x == SeaCols - 1) continue;
                int k = (z * (SeaCols - 1) + x) * 6;
                indices[k] = n;
                indices[k + 1] = n + SeaCols;
                indices[k + 2] = n + 1;
                indices[k + 3] = n + 1;
                indices[k + 4] = n + SeaCols;
                indices[k + 5] = n + SeaCols + 1;
            }
        }
        sea.MarkDynamic();
        sea.vertices = vertices;
        sea.triangles = indices;
        seaNormals = new Vector3[vertices.Length];
        for (int i = 0; i < seaNormals.Length; i++) seaNormals[i] = Vector3.up;
        sea.SetNormals(seaNormals);
        seaBounds = new Bounds(Vector3.zero, new Vector3(260f, 30f, 320f));
        sea.bounds = seaBounds;
    }

    // --- Navigation & Public Commands ---

    public void SetPhase(GamePhase next)
    {
        Phase = next;
        OnPhaseChanged?.Invoke(next);
    }

    public void OpenMenu()
    {
        Time.timeScale = 1f;
        IsHighTide = false;
        TideHeightBlend = 0f;
        tideAnimFrom = 0f;
        tideAnimTo = 0f;
        tideAnimStart = -10f;
        tideSurgePulse = 0f;
        TideCooldownRemaining = 0f;
        Hull.isKinematic = false;
        Hull.linearVelocity = Vector3.zero;
        float startY = CurrentWaterBaseY + 0.35f;
        Hull.position = new Vector3(0f, startY, 0f);
        Hull.transform.position = new Vector3(0f, startY, 0f);
        Hull.transform.localScale = Vector3.one;
        if (jumpShadowTransform != null) jumpShadowTransform.gameObject.SetActive(false);
        if (invulnShieldTransform != null) invulnShieldTransform.gameObject.SetActive(false);
        HasInvulnBuff = false;
        invulnEnd = -10f;
        ClearActiveBombs();
        Disasters?.StopAll();
        Patrols?.StopAll();
        Pool.ReleaseAllMarkers();
        BoatVisuals.ApplyEvolution(Economy.TotalUpgradeLevels, false);
        ApplyLevelAtmosphere(Levels.CurrentLevel);
        UpdateSeaMesh();
        UpdateCoastalScenery();
        Audio?.SetSailingMode(false);
        SetPhase(GamePhase.Menu);
        GameAds.Instance?.OnMenuOpened();
    }

    public void OpenLevelSelect()
    {
        Audio.PlayClick();
        SetPhase(GamePhase.LevelSelect);
    }

    public void OpenShop()
    {
        Audio.PlayClick();
        SetPhase(GamePhase.Shop);
    }

    public void OpenSettings()
    {
        Audio.PlayClick();
        SetPhase(GamePhase.Settings);
    }

    public void OpenCredits()
    {
        Audio.PlayClick();
        SetPhase(GamePhase.Credits);
    }

    public void StartLevel(int index)
    {
        if (!Levels.IsUnlocked(index)) return;
        Audio.PlayClick();
        GameAds.Instance?.HideBanner();
        Levels.CurrentLevelIndex = index;
        ResetRun();
    }

    public void RetryLevel()
    {
        Audio.PlayClick();
        GameAds.Instance?.HideBanner();
        ResetRun();
    }

    public void NextLevel()
    {
        Audio.PlayClick();
        System.Action proceed = () =>
        {
            GameAds.Instance?.HideBanner();
            int nextIdx = Mathf.Min(Levels.Levels.Count - 1, Levels.CurrentLevelIndex + 1);
            if (Levels.IsUnlocked(nextIdx))
            {
                Levels.CurrentLevelIndex = nextIdx;
            }
            ResetRun();
        };

        if (GameAds.Instance != null) GameAds.Instance.OnLevelComplete(proceed);
        else proceed();
    }

    public bool TryBuyUpgrade(UpgradeData upgrade)
    {
        if (Economy.TryPurchase(upgrade))
        {
            Audio.PlayUpgrade();
            bool evolved = BoatVisuals.ApplyEvolution(Economy.TotalUpgradeLevels, true);
            if (evolved)
            {
                Pool.SpawnBurst(Hull.position + Vector3.up * 1.2f, new Color(1f, 0.8f, 0.2f), 26, 6f, 0.35f);
                Pool.SpawnPopup(Hull.position + Vector3.up * 2.5f, "EVOLVED: " + BoatVisuals.CurrentStageName.ToUpper(), Color.yellow, 1.5f);
                Audio.PlayWin();
            }
            else
            {
                Pool.SpawnBurst(Hull.position + Vector3.up * 0.8f, upgrade.accentColor, 12, 4f, 0.22f);
            }
            OnRunDataUpdated?.Invoke();
            return true;
        }
        return false;
    }

    public void UpdateVolumes(float master, float music, float sfx)
    {
        Save.masterVolume = master;
        Save.musicVolume = music;
        Save.sfxVolume = sfx;
        Audio.ApplyVolumes(master, music, sfx);
        SaveSystem.Save(Save);
    }

    public void ResetSaveProgress()
    {
        Audio.PlayClick();
        Save = SaveSystem.ResetAll();
        Economy.Initialize(Save);
        Levels.Initialize(Save);
        Audio.ApplyVolumes(Save.masterVolume, Save.musicVolume, Save.sfxVolume);
        BoatVisuals.ApplyEvolution(0, false);
        OnRunDataUpdated?.Invoke();
    }

    public void OpenMockAd()
    {
        if (AdBonusClaimed || LastPayout <= 0) return;
        Audio.PlayClick();
        SetPhase(GamePhase.MockAd);
    }

    public void CompleteMockAd(bool watchedFull)
    {
        if (watchedFull && !AdBonusClaimed && LastPayout > 0)
        {
            AdBonusClaimed = true;
            Economy.AddCoins(LastPayout);
            LastPayout *= 2;
            Audio.PlayUpgrade();
            Pool.SpawnBurst(Hull.position + Vector3.up * 1.5f, new Color(1f, 0.82f, 0.18f), 22, 5.5f, 0.3f);
            OnScreenFlash?.Invoke(new Color(1f, 0.85f, 0.2f), 0.25f);
        }
        SetPhase(GamePhase.Result);
        OnRunDataUpdated?.Invoke();
    }

    public void TogglePause()
    {
        if (Phase == GamePhase.Sailing || Phase == GamePhase.Dock)
        {
            Audio.PlayClick();
            phaseBeforePause = Phase;
            pausedVelocity = Phase == GamePhase.Sailing ? Hull.linearVelocity : Vector3.zero;
            Hull.isKinematic = true;
            dragging = false;
            pull = 0f;
            finger = -1;
            stick = 0f;
            touchSteerButton = 0f;
            Time.timeScale = 0f;
            SetPhase(GamePhase.Paused);
        }
        else if (Phase == GamePhase.Paused)
        {
            Audio.PlayClick();
            Time.timeScale = 1f;
            Hull.isKinematic = false;
            Hull.linearVelocity = phaseBeforePause == GamePhase.Sailing ? pausedVelocity : Vector3.zero;
            SetPhase(phaseBeforePause);
        }
    }

    public void SetTouchSteer(float dir)
    {
        touchSteerButton = Mathf.Clamp(dir, -1f, 1f);
    }

    public void TriggerShift()
    {
        if (Phase != GamePhase.Sailing) return;
        if (!IsTideReady)
        {
            ShowNotice($"Tide recharging ({TideCooldownRemaining:0.0}s)", new Color(1f, 0.65f, 0.3f));
            return;
        }
        IsHighTide = !IsHighTide;
        TideCooldownRemaining = TideCooldownDuration;
        tideAnimFrom = TideHeightBlend;
        tideAnimTo = IsHighTide ? 1f : 0f;
        tideAnimStart = clock;
        tideSurgePulse = 1.0f;

        Audio.PlayTide(IsHighTide);
        Pool.SpawnBurst(Hull.position + Vector3.up * 0.2f, new Color(0.45f, 0.92f, 1f), 26, 6.2f, 0.32f);
        Pool.SpawnPopup(Hull.position + Vector3.up * 2.4f, IsHighTide ? "TIDE RISING!" : "TIDE DROPPING!", new Color(0.55f, 0.95f, 1f), 1.05f);
        OnScreenFlash?.Invoke(new Color(0.2f, 0.78f, 1f), 0.18f);
        ShowNotice(IsHighTide ? "High Tide • Water Rising Over Reefs" : "Low Tide • Water Dropping Under Bridges", Color.cyan);
        OnRunDataUpdated?.Invoke();
    }

    public void TriggerJump()
    {
        if (Phase != GamePhase.Sailing) return;
        if (JumpCharges <= 0)
        {
            ShowNotice("No Jump charges — collect UP crates!", new Color(1f, 0.65f, 0.3f));
            return;
        }
        if (RunElapsed < jumpReadyAt)
        {
            return;
        }

        JumpCharges--;
        hopStart = RunElapsed;
        hopEnd = RunElapsed + rules.hopTime;
        jumpReadyAt = RunElapsed + rules.hopRecovery;
        wasJumpingLastFrame = true;
        Audio.PlayJump();
        scalePunch = 0.26f;
        shakeTrauma = Mathf.Min(1f, shakeTrauma + 0.16f);
        Pool.SpawnBurst(Hull.position + Vector3.down * 0.1f, new Color(0.88f, 0.98f, 1f), 24, 6.2f, 0.30f);
        Pool.SpawnPopup(Hull.position + Vector3.up * 2.4f, "BIG JUMP!", new Color(0.65f, 1f, 0.42f), 0.95f);
        ShowNotice("Airborne! Vaulting hazards!", Color.green);
        OnRunDataUpdated?.Invoke();
    }

    public void TriggerBomb()
    {
        if (Phase != GamePhase.Sailing) return;
        if (BombCharges <= 0)
        {
            ShowNotice("No Bombs — collect BOMB crates!", new Color(1f, 0.65f, 0.3f));
            return;
        }

        HarborMarker target = null;
        float bestDist = float.MaxValue;
        var active = Pool.ActiveMarkers;
        for (int i = 0; i < active.Count; i++)
        {
            var m = active[i];
            bool isBlastable = m.kind == Marker.BuffRock || m.kind == Marker.GateRock || m.kind == Marker.Rock || m.kind == Marker.Log || m.kind == Marker.HalfLog;
            if (!isBlastable || !m.gameObject.activeSelf) continue;
            float dz = m.transform.position.z - Hull.position.z;
            float range = (m.kind == Marker.GateRock || m.kind == Marker.BuffRock) ? 38f : rules.bombRange + 6f;
            float lane = (m.kind == Marker.GateRock || m.kind == Marker.BuffRock) ? 7.5f : rules.bombLane + 3.2f;
            if (dz > -1f && dz <= range && Mathf.Abs(m.transform.position.x - Hull.position.x) <= lane)
            {
                // Prioritize BuffRock when mid-jump!
                float weightedDist = (IsJumping && m.kind == Marker.BuffRock) ? dz * 0.55f : dz;
                if (weightedDist < bestDist)
                {
                    bestDist = weightedDist;
                    target = m;
                }
            }
        }
        PatrolBoatUnit patrolTarget = target == null && Patrols != null
            ? Patrols.FindBlastableInRange(Hull.position, 42f, 7.5f)
            : null;

        if (target == null && patrolTarget == null)
        {
            ShowNotice("Steer closer to a boulder, rock, or patrol skiff to blast!", new Color(1f, 0.65f, 0.25f));
            return;
        }

        BombCharges--;
        Audio.PlayLaunch();
        SpawnFlyingBomb(target, patrolTarget, IsJumping);
        ShowNotice(patrolTarget != null ? "Bomb locked onto Patrol Skiff!" : (IsJumping ? "Airborne Bomb away!" : "Bomb away!"), Color.yellow);
        OnRunDataUpdated?.Invoke();
    }

    public void TriggerInvulnBuff()
    {
        if (Phase != GamePhase.Sailing || !HasInvulnBuff) return;
        HasInvulnBuff = false;
        invulnEnd = RunElapsed + InvulnDuration;
        Audio.PlayWin();
        scalePunch = 0.28f;
        shakeTrauma = Mathf.Min(1f, shakeTrauma + 0.18f);
        Pool.SpawnBurst(Hull.position + Vector3.up * 0.8f, new Color(1f, 0.84f, 0.15f), 32, 6.8f, 0.34f);
        Pool.SpawnBurst(Hull.position + Vector3.up * 1.1f, new Color(0.95f, 0.28f, 1f), 24, 5.8f, 0.28f);
        Pool.SpawnPopup(Hull.position + Vector3.up * 2.8f, "INVULNERABLE! 8s", new Color(1f, 0.86f, 0.2f), 1.25f);
        OnScreenFlash?.Invoke(new Color(1f, 0.82f, 0.18f), 0.24f);
        ShowNotice("INVULNERABILITY SHIELD ACTIVE!", Color.yellow);
        OnRunDataUpdated?.Invoke();
    }

    private GameObject AcquireBombVisual()
    {
        if (pooledBombVisuals.Count > 0)
        {
            var reused = pooledBombVisuals.Pop();
            if (reused != null)
            {
                reused.SetActive(true);
                return reused;
            }
        }

        var theme = BreakwaterAssetTheme.Load();
        GameObject proj;
        if (theme != null && theme.bombPrefab != null)
        {
            proj = Instantiate(theme.bombPrefab);
            foreach (var rb in proj.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
            foreach (var c in proj.GetComponentsInChildren<Collider>(true)) Destroy(c);
            var rends = proj.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxDim > 0.001f) proj.transform.localScale *= (1.7f / maxDim);
            }
        }
        else
        {
            proj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            proj.transform.localScale = Vector3.one * 1.15f;
            var c = proj.GetComponent<Collider>();
            if (c != null) Destroy(c);
            proj.GetComponent<Renderer>().sharedMaterial = BreakwaterMaterials.CreateLitMaterial(new Color(1f, 0.42f, 0.12f), 0.5f, 0.2f);
        }
        return proj;
    }

    private void ReleaseBombVisual(GameObject proj)
    {
        if (proj == null) return;
        proj.SetActive(false);
        pooledBombVisuals.Push(proj);
    }

    private void SpawnFlyingBomb(HarborMarker target, PatrolBoatUnit patrolTarget, bool firedWhileJumping)
    {
        GameObject proj = AcquireBombVisual();

        Vector3 startPos = Hull.position + new Vector3(0f, 1.4f, 1.5f);
        Vector3 endPos = target != null
            ? target.transform.position + Vector3.up * 1.6f
            : (patrolTarget != null ? patrolTarget.transform.position + Vector3.up * 1.4f : startPos + Vector3.forward * 18f);
        proj.transform.position = startPos;

        activeBombs.Add(new FlyingBomb
        {
            obj = proj,
            target = target,
            patrolTarget = patrolTarget,
            startPos = startPos,
            endPos = endPos,
            startTime = clock,
            duration = 0.24f,
            firedWhileJumping = firedWhileJumping
        });
    }

    private void ClearActiveBombs()
    {
        for (int i = 0; i < activeBombs.Count; i++)
        {
            ReleaseBombVisual(activeBombs[i].obj);
        }
        activeBombs.Clear();
    }

    public void TriggerUseItem()
    {
        if (JumpCharges > 0) TriggerJump();
        else if (BombCharges > 0) TriggerBomb();
    }

    // --- Run Lifecycle ---

    private void ResetRun()
    {
        Time.timeScale = 1f;
        LevelData lvl = Levels.CurrentLevel;
        ApplyLevelAtmosphere(lvl);

        IsHighTide = false;
        TideHeightBlend = 0f;
        tideAnimFrom = 0f;
        tideAnimTo = 0f;
        tideAnimStart = -10f;
        tideSurgePulse = 0f;
        TideCooldownDuration = (lvl != null && lvl.tideCooldown > 0.5f) ? lvl.tideCooldown : rules.tideCooldown;
        TideCooldownRemaining = 0f;
        RunCoins = 0;
        JumpCharges = 1; // Start with 1 Jump ready so player can immediately vault log booms & rocks
        BombCharges = 0;
        HasInvulnBuff = false;
        invulnEnd = -10f;
        noticeText = "";
        ContextCue = "";
        RunHull = Economy.MaxHull;
        AdBonusClaimed = false;

        if (lvl != null)
        {
            rules.length = lvl.length;
            rules.deceleration = lvl.deceleration * Economy.DragReductionFactor;
            rules.amplitude = lvl.waveAmplitude;
            rules.waveFrequency = lvl.waveFrequency;
            rules.currentStart = lvl.currentStart;
            rules.currentEnd = lvl.currentEnd;
            rules.lowCurrent = lvl.lowCurrent;
            rules.highCurrent = lvl.highCurrent;
            rules.starTime = lvl.starTime;
            rules.finishBonus = lvl.finishBonus;
            rules.distanceRate = lvl.distanceRate;
        }
        rules.fullLaunch = Economy.MaxLaunchSpeed;
        rules.steering = Economy.SteeringSpeed;

        ClearActiveBombs();
        dragging = false;
        finger = -1;
        stick = 0f;
        touchSteerButton = 0f;
        pull = 0f;
        RunElapsed = 0f;
        hopStart = -10f;
        hopEnd = -10f;
        jumpReadyAt = 0f;
        speedBoostEnd = -10f;
        wasJumpingLastFrame = false;
        shakeTrauma = 0f;
        scalePunch = 0f;

        Hull.isKinematic = false;
        Vector3 startPos = new Vector3(0f, CurrentWaterBaseY + 0.35f, 0f);
        Hull.position = startPos;
        Hull.transform.position = startPos;
        Hull.transform.localScale = Vector3.one;
        Hull.linearVelocity = Vector3.zero;
        if (jumpShadowTransform != null) jumpShadowTransform.gameObject.SetActive(false);
        if (invulnShieldTransform != null) invulnShieldTransform.gameObject.SetActive(false);
        HasInvulnBuff = false;
        invulnEnd = -10f;
        BoatVisuals.gameObject.SetActive(true);
        BoatVisuals.ApplyEvolution(Economy.TotalUpgradeLevels, false);
        BoatVisuals.transform.localPosition = Vector3.zero;
        BoatVisuals.transform.localRotation = Quaternion.identity;

        // Immediately sync sea mesh and coastline around z = 0 so the vessel is always visible on frame 1
        UpdateSeaMesh();
        UpdateCoastalScenery();
        int lvlNum = lvl != null ? lvl.levelNumber : 1;
        Audio?.SetLevelMusic(lvlNum);
        Audio?.SetSailingMode(false, lvlNum);

        // Reposition Harbor Beacons & Finish Arch
        for (int i = 0; i < beaconTransforms.Count; i++)
        {
            var bp = beaconTransforms[i].position;
            bp.z = rules.length;
            beaconTransforms[i].position = bp;
        }
        if (finishArch != null)
        {
            var ap = finishArch.position;
            ap.z = rules.length;
            finishArch.position = ap;
        }

        // Reposition Current Chevrons along LevelData current zone
        int chevronPairs = chevronTransforms.Count / 2;
        float step = Mathf.Max(6f, (rules.currentEnd - rules.currentStart) / Mathf.Max(1, chevronPairs));
        for (int idx = 0; idx < chevronPairs; idx++)
        {
            float z = rules.currentStart + idx * step;
            bool visible = z < rules.currentEnd;
            for (int s = 0; s < 2; s++)
            {
                var tr = chevronTransforms[idx * 2 + s];
                tr.gameObject.SetActive(visible);
                if (visible)
                {
                    float side = s == 0 ? -1f : 1f;
                    tr.position = new Vector3(-2f, 0.22f, z + side * 0.32f);
                }
            }
        }

        // Spawn Level markers from Object Pool
        ClearActiveBombs();
        Disasters?.StopAll();
        Patrols?.StopAll();
        Pool.ReleaseAllMarkers();
        if (lvl != null)
        {
            for (int i = 0; i < lvl.placements.Count; i++)
            {
                var p = lvl.placements[i];
                Pool.SpawnMarker(p.kind, new Vector3(p.x, 0.4f, p.z));
                // Spawn an airborne jump-bonus coin high above each floating log boom so jumping feels rewarding!
                if (p.kind == Marker.Log || p.kind == Marker.HalfLog)
                {
                    var airCoin = Pool.SpawnMarker(Marker.Coin, new Vector3(p.x, CurrentWaterBaseY + 3.1f, p.z));
                    if (airCoin != null) airCoin.isAirborneCoin = true;
                }
            }
        }
        TideVisuals();
        Disasters?.ResetForLevel(lvl);
        Patrols?.ResetForLevel(lvl);

        SetPhase(GamePhase.Dock);
        OnRunDataUpdated?.Invoke();
    }

    private void ApplyLevelAtmosphere(LevelData lvl)
    {
        if (lvl == null) return;
        if (envBuilder != null)
        {
            envBuilder.ApplyAtmosphere(lvl, chase);
        }
        else
        {
            if (chase != null) chase.backgroundColor = lvl.skyColor;
            RenderSettings.fogColor = lvl.skyColor;
        }
        if (seaMat != null) seaMat.color = IsHighTide ? lvl.highTideColor : lvl.lowTideColor;
        if (coastMat != null) coastMat.color = lvl.coastColor;
    }

    private void TideVisuals()
    {
        float waterY = CurrentWaterBaseY;
        var active = Pool.ActiveMarkers;
        for (int i = 0; i < active.Count; i++)
        {
            var m = active[i];
            if (!m.gameObject.activeSelf) continue;
            var p = m.transform.position;
            if (m.kind == Marker.Reef)
            {
                // Reef stays anchored to the seabed: exposed out of water at Low Tide (-0.65), submerged under water at High Tide (+1.45)!
                p.y = 0.08f;
            }
            else if (m.kind == Marker.Bridge)
            {
                // Bridge stays fixed overhead: boat passes underneath at Low Tide, collides with deck at High Tide!
                p.y = 2.65f;
            }
            else if (m.kind == Marker.Log || m.kind == Marker.HalfLog)
            {
                // Floating timber log boom rises & falls WITH the ocean surface — jump over it!
                p.y = waterY + 0.38f;
            }
            else if (m.kind == Marker.Coin)
            {
                p.y = m.isAirborneCoin ? (waterY + 3.25f) : (waterY + 0.72f);
            }
            else if (m.kind == Marker.Jump || m.kind == Marker.Bomb)
            {
                p.y = waterY + 0.25f;
            }
            else if (m.kind == Marker.SpeedPad)
            {
                p.y = waterY + 0.14f;
            }
            else if (m.kind == Marker.CanyonWall || m.kind == Marker.DividerWall)
            {
                p.y = 1.25f;
            }
            else if (m.kind == Marker.EasyArch || m.kind == Marker.HardArch)
            {
                p.y = 4.65f;
            }
            else if (m.kind == Marker.GateRock || m.kind == Marker.BuffRock)
            {
                p.y = -0.30f;
            }
            else if (m.kind == Marker.Rock)
            {
                p.y = waterY + 0.35f;
            }
            m.transform.position = p;
        }
        LevelData lvl = Levels.CurrentLevel;
        if (seaMat != null && lvl != null)
        {
            seaMat.color = Color.Lerp(lvl.lowTideColor, lvl.highTideColor, TideHeightBlend);
        }
    }

    private void ShowNotice(string msg, Color flashColor)
    {
        noticeText = msg;
        noticeUntil = clock + 1.6f;
    }

    public void Contact(HarborMarker m)
    {
        if (Phase != GamePhase.Sailing) return;

        switch (m.kind)
        {
            case Marker.Coin:
                if (m.isAirborneCoin && !IsJumping) return; // High airborne coin requires jumping to grab!
                RunCoins += m.isAirborneCoin ? 2 : 1;
                Audio.PlayCoin(RunCoins);
                scalePunch = 0.16f;
                Pool.SpawnBurst(m.transform.position + Vector3.up * 0.4f, new Color(1f, 0.8f, 0.15f), 14, 4.5f, 0.25f);
                Pool.SpawnPopup(m.transform.position + Vector3.up * 1.4f, m.isAirborneCoin ? "+2 AIR COIN!" : "+1 COIN", new Color(1f, 0.88f, 0.22f), 0.85f);
                Pool.ReleaseMarker(m);
                OnRunDataUpdated?.Invoke();
                break;

            case Marker.Jump:
                JumpCharges = Mathf.Min(5, JumpCharges + 2);
                Audio.PlayUpgrade();
                Pool.SpawnBurst(m.transform.position + Vector3.up * 0.4f, new Color(0.32f, 0.95f, 0.45f), 16, 4.5f, 0.25f);
                Pool.SpawnPopup(m.transform.position + Vector3.up * 1.6f, "+2 JUMP!", new Color(0.55f, 1f, 0.55f), 1.0f);
                Pool.ReleaseMarker(m);
                ShowNotice($"Jump ready ({JumpCharges})!", Color.green);
                OnRunDataUpdated?.Invoke();
                break;

            case Marker.Bomb:
                BombCharges = Mathf.Min(5, BombCharges + 1);
                Audio.PlayUpgrade();
                Pool.SpawnBurst(m.transform.position + Vector3.up * 0.4f, new Color(1f, 0.55f, 0.18f), 16, 4.5f, 0.25f);
                Pool.SpawnPopup(m.transform.position + Vector3.up * 1.6f, "+1 BOMB!", new Color(1f, 0.72f, 0.28f), 1.0f);
                Pool.ReleaseMarker(m);
                ShowNotice($"Bomb ready ({BombCharges})!", Color.yellow);
                OnRunDataUpdated?.Invoke();
                break;

            case Marker.Log:
            case Marker.HalfLog:
                if (IsJumping)
                {
                    if (m.TryMarkJumpCleared())
                    {
                        RunCoins++;
                        Audio.PlayCoin(RunCoins);
                        Pool.SpawnPopup(Hull.position + Vector3.up * 3.8f, "LOG VAULT! +1", new Color(0.65f, 1f, 0.45f), 0.95f);
                        OnRunDataUpdated?.Invoke();
                    }
                    return;
                }
                Damage("Struck floating timber boom", m.transform.position);
                break;

            case Marker.Reef:
                if (IsHighTide) return;
                if (IsJumping)
                {
                    if (m.TryMarkJumpCleared())
                    {
                        RunCoins++;
                        Audio.PlayCoin(RunCoins);
                        Pool.SpawnPopup(Hull.position + Vector3.up * 3.8f, "REEF VAULT! +1", new Color(0.65f, 1f, 0.45f), 0.95f);
                        OnRunDataUpdated?.Invoke();
                    }
                    return;
                }
                Damage("Struck submerged reef", m.transform.position);
                break;

            case Marker.Bridge:
                if (!IsHighTide && !IsJumping) return;
                Damage(IsJumping ? "Jumped into bridge deck!" : "Struck low bridge", m.transform.position);
                break;

            case Marker.SpeedPad:
                speedBoostEnd = RunElapsed + 3.2f;
                RunCoins++;
                Audio.PlayLaunch();
                scalePunch = 0.24f;
                shakeTrauma = Mathf.Min(1f, shakeTrauma + 0.18f);
                Hull.linearVelocity = new Vector3(Hull.linearVelocity.x, Hull.linearVelocity.y, Economy.CruiseSpeed + 5.2f);
                Pool.SpawnBurst(m.transform.position + Vector3.up * 0.4f, new Color(0.18f, 0.96f, 1f), 26, 6.8f, 0.32f);
                Pool.SpawnPopup(Hull.position + Vector3.up * 2.4f, "TURBO BOOST! +1", new Color(0.25f, 0.96f, 1f), 1.0f);
                OnScreenFlash?.Invoke(new Color(0.15f, 0.90f, 1f), 0.18f);
                ShowNotice("TURBO SPEED BOOST!", Color.cyan);
                OnRunDataUpdated?.Invoke();
                break;

            case Marker.CanyonWall:
            case Marker.DividerWall:
                Damage("Struck breakwater divider wall", m.transform.position);
                break;

            case Marker.EasyArch:
            case Marker.HardArch:
                return;

            case Marker.GateRock:
                Damage("Too tall to jump — Bomb [F] the gate boulder!", m.transform.position);
                break;

            case Marker.BuffRock:
                Damage("Hard Path sealed — Jump [E] + Bomb [F] to blast through & get Invuln Buff!", m.transform.position);
                break;

            case Marker.Rock:
                if (IsJumping)
                {
                    if (m.TryMarkJumpCleared())
                    {
                        RunCoins++;
                        Audio.PlayCoin(RunCoins);
                        Pool.SpawnPopup(Hull.position + Vector3.up * 3.8f, "ROCK JUMP! +1", new Color(0.65f, 1f, 0.45f), 0.95f);
                        OnRunDataUpdated?.Invoke();
                    }
                    return;
                }
                Damage("Hull struck sea rock", m.transform.position);
                break;

            default:
                Damage("Hull struck " + m.kind.ToString().ToLower(), m.transform.position);
                break;
        }
    }

    public void TriggerDisasterWarningFlash(Color color, float alpha)
    {
        OnScreenFlash?.Invoke(color, alpha);
    }

    public void AddBonusCoins(int amount)
    {
        if (amount <= 0) return;
        RunCoins += amount;
        OnRunDataUpdated?.Invoke();
    }

    public void ApplyDisasterDamage(string reason, Vector3 hitPos)
    {
        if (Phase != GamePhase.Sailing) return;
        Damage(reason, hitPos);
    }

    public void OnDisasterSurvived(NaturalDisasterType type)
    {
        if (Phase != GamePhase.Sailing) return;
        RunCoins += 3;
        Audio?.PlayCoin(RunCoins);
        Pool?.SpawnBurst(Hull.position + Vector3.up * 1.4f, new Color(1f, 0.85f, 0.22f), 20, 5.5f, 0.28f);
        Pool?.SpawnPopup(Hull.position + Vector3.up * 2.8f, "DISASTER SURVIVED! +3", new Color(0.42f, 1f, 0.65f), 1.25f);
        ShowNotice($"Survived {type}! +3 Coins", Color.green);
        OnRunDataUpdated?.Invoke();
    }

    private void Damage(string reason, Vector3 hitPos)
    {
        if (IsInvulnerable)
        {
            Audio.PlayCoin(6);
            Pool.SpawnBurst(Hull.position + Vector3.up * 0.9f, new Color(1f, 0.85f, 0.18f), 18, 6.2f, 0.28f);
            Pool.SpawnPopup(Hull.position + Vector3.up * 2.5f, "SHIELDED!", new Color(1f, 0.88f, 0.22f), 0.85f);
            return;
        }

        RunHull--;
        Audio.PlayImpact();
        BoatVisuals?.TriggerHitAnim();
        FireCameraImpulse(0.65f);
        OnScreenFlash?.Invoke(new Color(1f, 0.22f, 0.15f), 0.30f);
        Pool.SpawnBurst(hitPos + Vector3.up * 0.4f, new Color(1f, 0.35f, 0.2f), 18, 5.5f, 0.28f);
        Pool.SpawnPopup(Hull.position + Vector3.up * 2f, "HULL -1!", new Color(1f, 0.32f, 0.25f), 0.9f);
        ShowNotice("Impact! Hull " + RunHull + "/" + MaxHull, Color.red);

        if (RunHull <= 0)
        {
            EndRun(false, reason);
        }
        else
        {
            Hull.linearVelocity *= 0.58f;
        }
        OnRunDataUpdated?.Invoke();
    }

    private void EndRun(bool success, string reason)
    {
        if (Phase != GamePhase.Sailing) return;

        LastWon = success;
        LastOutcome = reason;
        Hull.linearVelocity = Vector3.zero;

        LevelData lvl = Levels.CurrentLevel;
        float dist = Mathf.Clamp(Hull.position.z, 0f, rules.length);
        int targetCoins = lvl != null ? lvl.targetCoins : 3;

        int basePayout = Mathf.Max(5,
            Mathf.FloorToInt(dist * rules.distanceRate) +
            RunCoins * rules.pickupReward +
            (success ? rules.finishBonus : 0));
        float liveMult = OnlineTide != null ? OnlineTide.CoinBonusMultiplier : 1f;
        LastPayout = Mathf.RoundToInt(basePayout * liveMult);

        LastStars = success
            ? 1 + (RunElapsed <= rules.starTime ? 1 : 0) + (RunCoins >= targetCoins ? 1 : 0)
            : 0;

        LastScore = Mathf.RoundToInt(
            dist * 2f +
            RunCoins * 50f +
            (success ? rules.finishBonus * 2f + Mathf.Max(0f, rules.starTime - RunElapsed) * 5f : 0f));

        LastNewRecord = Levels.RecordRun(Levels.CurrentLevelIndex, success, dist, LastStars, LastScore);
        Economy.AddCoins(LastPayout);

        if (success)
        {
            Audio.PlayWin();
            Pool.SpawnBurst(Hull.position + Vector3.up * 1.5f, new Color(1f, 0.85f, 0.2f), 32, 7f, 0.32f);
            Pool.SpawnBurst(Hull.position + Vector3.up * 2.0f, new Color(0.3f, 0.9f, 1f), 26, 6.5f, 0.28f);
            OnScreenFlash?.Invoke(new Color(0.3f, 1f, 0.6f), 0.22f);
        }
        else
        {
            Audio.PlayLose();
            OnScreenFlash?.Invoke(new Color(0.95f, 0.2f, 0.2f), 0.26f);
        }

        ClearActiveBombs();
        Disasters?.StopAll();
        Patrols?.StopAll();
        Audio?.SetSailingMode(false);
        SetPhase(GamePhase.Result);
        OnRunDataUpdated?.Invoke();
    }

    private void Launch()
    {
        dragging = false;
        if (pull < rules.minimumPull)
        {
            pull = 0f;
            return;
        }
        float pullNorm = Mathf.InverseLerp(rules.minimumPull, rules.fullPull, pull);
        float cruise = Economy.CruiseSpeed;
        float speed = Mathf.Lerp(cruise * 0.85f, cruise * Mathf.Min(1.38f, 1.15f + (Economy.SlingMultiplier - 1f) * 0.25f), pullNorm);
        Hull.linearVelocity = Vector3.zero;
        Hull.AddForce(Vector3.forward * speed, ForceMode.VelocityChange);
        FireCameraImpulse(0.24f);
        pull = 0f;
        Audio.PlayLaunch();
        int lvlNum = Levels.CurrentLevel != null ? Levels.CurrentLevel.levelNumber : 1;
        Audio.SetSailingMode(true, lvlNum);
        scalePunch = 0.20f;
        Pool.SpawnBurst(Hull.position, Color.white, 20, 5f, 0.28f);
        SetPhase(GamePhase.Sailing);
        OnRunDataUpdated?.Invoke();
    }

    // --- Input & Simulation ---

    private void Pointer(int id, Vector2 pos, bool down, bool up)
    {
        if (down && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(id))
        {
            return;
        }

        if (down && finger == -1 &&
            ((Phase == GamePhase.Dock && pos.y < Screen.height * 0.82f && pos.y > Screen.height * 0.12f) ||
             (Phase == GamePhase.Sailing && pos.x < Screen.width * 0.52f && pos.y < Screen.height * 0.40f)))
        {
            finger = id;
            origin = pos;
            dragging = Phase == GamePhase.Dock;
        }

        if (id != finger) return;

        if (dragging)
        {
            pull = Mathf.Max(0f, (origin.y - pos.y) / Screen.height);
        }
        else
        {
            stick = Mathf.Clamp((pos.x - origin.x) / (Screen.height * 0.09f), -1f, 1f);
        }

        if (up)
        {
            if (dragging && Phase == GamePhase.Dock) Launch();
            finger = -1;
            stick = 0f;
        }
    }

    private void Update()
    {
        if (Phase != GamePhase.Paused)
        {
            clock += Time.deltaTime;
        }

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.escapeKey.wasPressedThisFrame && (Phase == GamePhase.Dock || Phase == GamePhase.Sailing || Phase == GamePhase.Paused))
            {
                TogglePause();
            }
            if (kb.spaceKey.wasPressedThisFrame && Phase == GamePhase.Sailing)
            {
                TriggerShift();
            }
            if ((kb.eKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame) && Phase == GamePhase.Sailing)
            {
                TriggerJump();
            }
            if ((kb.fKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame) && Phase == GamePhase.Sailing)
            {
                TriggerBomb();
            }
            if (kb.gKey.wasPressedThisFrame && Phase == GamePhase.Sailing && HasInvulnBuff)
            {
                TriggerInvulnBuff();
            }
        }

        if (Phase == GamePhase.Dock || Phase == GamePhase.Sailing)
        {
            bool touchHandled = false;
            var ts = Touchscreen.current;
            if (ts != null)
            {
                var touches = ts.touches;
                int tCount = touches.Count;
                for (int ti = 0; ti < tCount; ti++)
                {
                    var t = touches[ti];
                    if (!t.press.isPressed && !t.press.wasReleasedThisFrame) continue;
                    touchHandled = true;
                    Pointer(t.touchId.ReadValue(), t.position.ReadValue(), t.press.wasPressedThisFrame, t.press.wasReleasedThisFrame);
                }
            }
            if (!touchHandled && Mouse.current != null)
            {
                var m = Mouse.current;
                Pointer(-1, m.position.ReadValue(), m.leftButton.wasPressedThisFrame, m.leftButton.wasReleasedThisFrame);
            }
        }

        if (Phase == GamePhase.Paused) return;

        if (Phase == GamePhase.Sailing && TideCooldownRemaining > 0f)
        {
            TideCooldownRemaining = Mathf.Max(0f, TideCooldownRemaining - Time.deltaTime);
        }

        // Update visible flying 3D bomb projectiles & detonate on impact!
        for (int i = activeBombs.Count - 1; i >= 0; i--)
        {
            var fb = activeBombs[i];
            float t = Mathf.Clamp01((clock - fb.startTime) / fb.duration);
            if (fb.obj != null)
            {
                Vector3 pos = Vector3.Lerp(fb.startPos, fb.endPos, t);
                pos.y += Mathf.Sin(Mathf.PI * t) * 3.2f;
                fb.obj.transform.position = pos;
                fb.obj.transform.Rotate(360f * Time.deltaTime, 540f * Time.deltaTime, 0f);
                if (UnityEngine.Random.value < 0.65f)
                {
                    Pool.SpawnBurst(pos, new Color(1f, 0.55f, 0.15f), 2, 2.2f, 0.16f);
                }
            }
            if (t >= 1f)
            {
                ReleaseBombVisual(fb.obj);
                if (fb.patrolTarget != null && fb.patrolTarget.gameObject.activeSelf)
                {
                    fb.patrolTarget.Stun(this, true);
                    FireCameraImpulse(0.55f);
                    OnScreenFlash?.Invoke(new Color(1f, 0.62f, 0.18f), 0.22f);
                    OnRunDataUpdated?.Invoke();
                }
                else if (fb.target != null && fb.target.gameObject.activeSelf)
                {
                    Marker targetKind = fb.target.kind;
                    bool wasGate = targetKind == Marker.GateRock;
                    Vector3 hitPos = fb.target.transform.position;
                    bool isSideBuffTarget = targetKind == Marker.BuffRock || (targetKind == Marker.Rock && Mathf.Abs(hitPos.x) >= 3.0f);
                    bool jumpedCombo = fb.firedWhileJumping || IsJumping;

                    Pool.ReleaseMarker(fb.target);
                    Audio.PlayBomb();
                    FireCameraImpulse(0.62f);
                    Pool.SpawnBurst(hitPos + Vector3.up * 1.2f, new Color(1f, 0.45f, 0.12f), 36, 8.2f, 0.42f);
                    Pool.SpawnBurst(hitPos + Vector3.up * 1.8f, new Color(1f, 0.85f, 0.22f), 20, 6.0f, 0.30f);

                    if (isSideBuffTarget && jumpedCombo)
                    {
                        HasInvulnBuff = true;
                        Audio.PlayUpgrade();
                        Pool.SpawnBurst(hitPos + Vector3.up * 1.5f, new Color(0.95f, 0.26f, 1f), 28, 7.5f, 0.36f);
                        Pool.SpawnPopup(hitPos + Vector3.up * 3.0f, "INVULN BUFF UNLOCKED!", new Color(1f, 0.45f, 1f), 1.35f);
                        OnScreenFlash?.Invoke(new Color(0.92f, 0.25f, 1f), 0.24f);
                        ShowNotice("INVULNERABILITY BUFF READY! Tap BUFF [G]!", Color.magenta);
                    }
                    else if (targetKind == Marker.BuffRock && !jumpedCombo)
                    {
                        Pool.SpawnPopup(hitPos + Vector3.up * 2.6f, "JUMP FIRST FOR BUFF!", new Color(1f, 0.72f, 0.22f), 1.25f);
                        ShowNotice("Jump [E] THEN Bomb [F] side rocks for Invuln Buff!", Color.yellow);
                    }
                    else if (wasGate)
                    {
                        RunCoins += 2;
                        Pool.SpawnPopup(hitPos + Vector3.up * 2.8f, "GATE BLASTED! +2", new Color(1f, 0.72f, 0.18f), 1.15f);
                        ShowNotice("One-Way Gate cleared!", Color.yellow);
                    }
                    else
                    {
                        Pool.SpawnPopup(hitPos + Vector3.up * 2.2f, "BLASTED!", new Color(1f, 0.65f, 0.2f), 1.0f);
                        ShowNotice("Hazard blasted!", Color.yellow);
                    }
                    OnScreenFlash?.Invoke(new Color(1f, 0.62f, 0.18f), 0.24f);
                    OnRunDataUpdated?.Invoke();
                }
                activeBombs.RemoveAt(i);
            }
        }

        // Smooth animated water rise/fall transition on Tidal Shift!
        float prevBlend = TideHeightBlend;
        float targetBlend = IsHighTide ? 1f : 0f;
        if (!Mathf.Approximately(TideHeightBlend, targetBlend))
        {
            float elapsed = (clock - tideAnimStart) / Mathf.Max(0.15f, rules.tideTransitionTime);
            float t = Mathf.Clamp01(elapsed);
            // Smooth ease-in-out cubic curve
            float smooth = t * t * (3f - 2f * t);
            TideHeightBlend = Mathf.Lerp(tideAnimFrom, tideAnimTo, smooth);
        }
        if (tideSurgePulse > 0f)
        {
            tideSurgePulse = Mathf.Max(0f, tideSurgePulse - Time.deltaTime * 1.45f);
            // Spawn rushing foam spray on both sides of the hull while the tide physically rises or drops
            if (Hull != null && UnityEngine.Random.value < Time.deltaTime * 14f)
            {
                float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
                Pool.SpawnBurst(Hull.position + new Vector3(side * 2.2f, 0.1f, UnityEngine.Random.Range(-1f, 4f)),
                    new Color(0.75f, 0.96f, 1f), 5, 3.4f, 0.22f);
            }
        }
        if (!Mathf.Approximately(prevBlend, TideHeightBlend) || tideSurgePulse > 0f)
        {
            TideVisuals();
        }

        // Throttle sliding sea mesh vertex + normal recalculation to 30 Hz (or every frame during active tide animation!)
        seaMeshTimer -= Time.deltaTime;
        if (seaMeshTimer <= 0f || !Mathf.Approximately(prevBlend, TideHeightBlend))
        {
            seaMeshTimer = 0.033f;
            UpdateSeaMesh();
        }
        if (envBuilder != null && Hull != null)
        {
            envBuilder.Tick(Hull.transform.position.z, clock, Time.deltaTime, CurrentWaterBaseY);
        }
        if (Disasters != null)
        {
            Disasters.Tick(Time.deltaTime, clock);
        }
        if (Patrols != null)
        {
            Patrols.Tick(Time.deltaTime, CurrentWaterBaseY);
        }
        if (BoatVisuals != null)
        {
            bool boosting = Phase == GamePhase.Sailing && RunElapsed < speedBoostEnd;
            BoatVisuals.UpdateAnimatorState(Phase == GamePhase.Sailing, IsJumping, boosting);
        }

        // Dramatic parabolic boat jump animation with nose-up launch, hang time, nose-down splashdown & water shadow!
        bool jumpingNow = IsJumping;
        float hop = 0f;
        float jumpPitch = 0f;
        if (jumpingNow)
        {
            float jNorm = Mathf.Clamp01((RunElapsed - hopStart) / Mathf.Max(0.05f, rules.hopTime));
            // Asymmetric high-arc curve: fast explosive lift, floaty apex, crisp splashdown
            float arc = Mathf.Pow(Mathf.Sin(Mathf.PI * jNorm), 0.85f);
            hop = arc * rules.hopHeight;
            jumpPitch = Mathf.Lerp(-36f, 22f, jNorm);

            // Collect high airborne bonus coins along the jump arc reliably
            Vector3 airPos = Hull.position + Vector3.up * hop;
            var active = Pool.ActiveMarkers;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var m = active[i];
                if (m == null || !m.gameObject.activeSelf || m.kind != Marker.Coin || !m.isAirborneCoin) continue;
                Vector3 mp = m.transform.position;
                if (Mathf.Abs(mp.z - airPos.z) < 2.4f && Mathf.Abs(mp.x - airPos.x) < 2.2f && Mathf.Abs(mp.y - airPos.y) < 2.5f)
                {
                    Contact(m);
                }
            }
        }
        else if (wasJumpingLastFrame)
        {
            // Big splashdown juice when touching back down on the waves!
            wasJumpingLastFrame = false;
            scalePunch = 0.24f;
            shakeTrauma = Mathf.Min(1f, shakeTrauma + 0.22f);
            Pool.SpawnBurst(Hull.position + Vector3.down * 0.1f, new Color(0.86f, 0.97f, 1f), 26, 5.8f, 0.32f);
            Audio.PlayTide(false);
        }
        BoatVisuals.transform.localPosition = Vector3.up * hop;

        if (jumpShadowTransform != null)
        {
            jumpShadowTransform.gameObject.SetActive(jumpingNow);
            if (jumpingNow)
            {
                float s = Mathf.Lerp(1.0f, 0.52f, Mathf.Clamp01(hop / Mathf.Max(0.1f, rules.hopHeight)));
                jumpShadowTransform.localPosition = new Vector3(0f, -0.10f, 0f);
                jumpShadowTransform.localScale = new Vector3(1.65f * s, 0.02f, 2.85f * s);
            }
        }

        float targetRoll = Phase == GamePhase.Sailing ? -Hull.linearVelocity.x * 3.8f : Mathf.Sin(clock * 1.8f) * 2.5f;
        float targetPitch = Phase == GamePhase.Sailing
            ? (jumpingNow ? jumpPitch : -Mathf.Clamp(Hull.linearVelocity.z * 0.9f, 0f, 8f))
            : Mathf.Cos(clock * 1.4f) * 2f;
        BoatVisuals.transform.localRotation = Quaternion.Lerp(
            BoatVisuals.transform.localRotation,
            Quaternion.Euler(targetPitch, 0f, targetRoll),
            Time.deltaTime * (jumpingNow ? 14f : 10f));

        if (scalePunch > 0f)
        {
            scalePunch = Mathf.Max(0f, scalePunch - Time.deltaTime);
            float p = 1f + Mathf.Sin(scalePunch / 0.22f * Mathf.PI) * 0.16f;
            Hull.transform.localScale = new Vector3(p, p, p);
        }
        else if (Hull.transform.localScale != Vector3.one)
        {
            Hull.transform.localScale = Vector3.one;
        }

        if (invulnShieldTransform != null)
        {
            bool shieldOn = IsInvulnerable;
            if (invulnShieldTransform.gameObject.activeSelf != shieldOn)
            {
                invulnShieldTransform.gameObject.SetActive(shieldOn);
            }
            if (shieldOn)
            {
                invulnShieldTransform.Rotate(0f, 220f * Time.deltaTime, 0f, Space.Self);
                float pulse = 1f + Mathf.Sin(clock * 12f) * 0.08f;
                invulnShieldTransform.localScale = Vector3.one * pulse;
                if (UnityEngine.Random.value < Time.deltaTime * 14f)
                {
                    Pool.SpawnBurst(Hull.position + Vector3.up * 0.8f, new Color(1f, 0.84f, 0.22f), 2, 2.8f, 0.18f);
                }
            }
        }

        // Wake spray particles while sailing
        if (Phase == GamePhase.Sailing && Hull.linearVelocity.z > 2.2f)
        {
            wakeTimer -= Time.deltaTime;
            if (wakeTimer <= 0f)
            {
                wakeTimer = 0.08f;
                Pool.SpawnBurst(Hull.position + new Vector3(0f, 0.08f, -1.65f), new Color(0.88f, 0.97f, 1f, 0.85f), 3, 1.8f, 0.14f);
            }
        }

        // Contextual cue for HUD
        if (Phase == GamePhase.Sailing)
        {
            string cue = "";
            if (clock < noticeUntil)
            {
                cue = noticeText;
            }
            else
            {
                var active = Pool.ActiveMarkers;
                for (int i = 0; i < active.Count; i++)
                {
                    var m = active[i];
                    if (!m.gameObject.activeSelf) continue;
                    float dz = m.transform.position.z - Hull.position.z;
                    if (dz > 4f && dz < 36f)
                    {
                        if (m.kind == Marker.HardArch) { cue = "FORK AHEAD! EASY (Safe) vs HARD (Invuln Buff!)"; break; }
                        if (m.kind == Marker.BuffRock) { cue = "HARD PATH GATE! JUMP [E] + BOMB [F] FOR BUFF!"; break; }
                        if (m.kind == Marker.GateRock) { cue = "ONE-WAY GATE • BOMB [F] NOW!"; break; }
                        if (m.kind == Marker.Reef && !IsHighTide) { cue = "Reef ahead • Shift TIDE UP!"; break; }
                        if (m.kind == Marker.Bridge && IsHighTide) { cue = "Bridge ahead • Shift TIDE DOWN!"; break; }
                        if (m.kind == Marker.Log || m.kind == Marker.HalfLog) { cue = JumpCharges > 0 ? "Timber Boom ahead • JUMP [E]!" : "Timber Boom ahead!"; break; }
                        if (m.kind == Marker.SpeedPad) { cue = "SPEED PAD AHEAD!"; break; }
                    }
                }
                if (string.IsNullOrEmpty(cue) && Hull.position.z >= rules.currentStart && Hull.position.z <= rules.currentEnd)
                {
                    cue = "Cross-Current →";
                }
            }
            ContextCue = cue;
        }
    }

    private void FixedUpdate()
    {
        if (Phase == GamePhase.Result || Phase == GamePhase.Paused || Phase == GamePhase.MockAd) return;

        Vector3 p = Hull.position;
        Vector3 v = Hull.linearVelocity;
        float targetWaterY = CurrentWaterBaseY + rules.Height(p.x, p.z, clock) + 0.28f;
        v.y += ((targetWaterY - p.y) * rules.spring - v.y * rules.damping) * Time.fixedDeltaTime;

        if (Phase == GamePhase.Sailing)
        {
            RunElapsed += Time.fixedDeltaTime;
            var k = Keyboard.current;
            float input = Mathf.Clamp(stick + touchSteerButton, -1f, 1f);
            if (k != null)
            {
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) input = -1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) input = 1f;
            }

            float drift = (p.z >= rules.currentStart && p.z <= rules.currentEnd)
                ? (IsHighTide ? rules.highCurrent : rules.lowCurrent)
                : 0f;
            if (Disasters != null)
            {
                drift += Disasters.ExternalWindPullX;
            }

            v.x = Mathf.MoveTowards(v.x, input * rules.steering + drift, rules.response * Time.fixedDeltaTime);
            v.x = Mathf.Clamp(v.x, (-rules.halfWidth - p.x) / Time.fixedDeltaTime, (rules.halfWidth - p.x) / Time.fixedDeltaTime);

            // Smoothly ease launch burst / speed pad boost / impact recovery toward vessel cruising speed
            bool isBoosted = RunElapsed < speedBoostEnd;
            float targetCruise = Economy.CruiseSpeed + (isBoosted ? 5.2f : 0f);
            float accelRate = isBoosted ? 9.0f : (v.z > targetCruise ? 1.55f : 2.35f);
            v.z = Mathf.MoveTowards(v.z, targetCruise, accelRate * Time.fixedDeltaTime);

            if (p.z >= rules.length)
            {
                EndRun(true, "Harbor reached!");
                return;
            }
        }
        else if (Phase == GamePhase.Dock)
        {
            // Keep boat bobbing cleanly at the launch dock
            v.x = 0f;
            v.z = 0f;
        }
        else
        {
            // Keep boat bobbing at dock while in Menu / Shop / Level Select
            v.x = 0f;
            v.z = 0f;
        }

        Hull.linearVelocity = v;
    }

    private void UpdateSeaMesh()
    {
        if (sea == null || vertices == null || Hull == null) return;
        float baseY = CurrentWaterBaseY;
        float surge = tideSurgePulse * 0.42f;
        float zOrigin = Mathf.Floor(Hull.transform.position.z * 0.25f) * 4f - 28f;
        for (int z = 0; z < SeaRows; z++)
        {
            float wz = zOrigin + z * 3.6f;
            float surgeWave = surge > 0.001f ? Mathf.Sin((wz - Hull.transform.position.z) * 0.22f - clock * 8.5f) * surge : 0f;
            for (int x = 0; x < SeaCols; x++)
            {
                // Dense near the navigable channel, wider out to the horizon so ocean fills entire background
                float dx = x - (SeaCols - 1) * 0.5f;
                float wx = dx * 3.2f + Mathf.Sign(dx) * dx * dx * 1.45f;
                int idx = z * SeaCols + x;
                vertices[idx].x = wx;
                vertices[idx].z = wz;
                vertices[idx].y = baseY + rules.Height(wx, wz, clock) + surgeWave;
            }
        }
        sea.SetVertices(vertices);
        // Profiler-guided optimization: avoid expensive per-frame Mesh.RecalculateNormals() & RecalculateBounds()
        // by translating pre-allocated world bounds around the player's Z position.
        seaBounds.center = new Vector3(0f, baseY, Hull.transform.position.z + 55f);
        sea.bounds = seaBounds;
    }

    private void UpdateCoastalScenery()
    {
        if (envBuilder != null && Hull != null)
        {
            envBuilder.Tick(Hull.transform.position.z, clock, 0f, CurrentWaterBaseY);
        }
    }

    private void LateUpdate()
    {
        if (chase == null || Hull == null) return;
        Vector3 p = Hull.transform.position;

        // Subtle orbit in Menu/Shop; crisp close-up framing in Dock; wide chase in Sailing
        Vector3 camOffset;
        Vector3 lookTarget;
        if (Phase == GamePhase.Menu || Phase == GamePhase.Shop || Phase == GamePhase.LevelSelect || Phase == GamePhase.Credits)
        {
            camOffset = new Vector3(Mathf.Sin(clock * 0.35f) * 3.2f, 4.4f, -7.8f);
            lookTarget = new Vector3(p.x, 1.3f, p.z + 5.5f);
        }
        else if (Phase == GamePhase.Dock)
        {
            camOffset = new Vector3(0f, 5.4f, -10.2f);
            lookTarget = new Vector3(p.x, 1.8f, p.z + 15.0f);
        }
        else
        {
            camOffset = new Vector3(p.x * 0.62f - p.x, 8.6f, -12.0f);
            lookTarget = new Vector3(p.x * 0.62f, 1.4f, p.z + 14.0f);
        }

        if (shakeTrauma > 0f)
        {
            shakeTrauma = Mathf.Max(0f, shakeTrauma - Time.deltaTime * 2.4f);
        }

        bool isBoostedFov = Phase == GamePhase.Sailing && RunElapsed < speedBoostEnd;
        float targetFov = Phase == GamePhase.Sailing
            ? Mathf.Lerp(57f, 66f, Mathf.InverseLerp(2f, 12f, Hull.linearVelocity.z)) + (IsJumping ? 5.5f : 0f) + (isBoostedFov ? 6.5f : 0f)
            : 55f;

        if (cmCamera != null && cmFollow != null && cmFollowTarget != null && cmLookTarget != null)
        {
            cmFollowTarget.position = new Vector3(p.x, 0f, p.z);
            cmFollow.FollowOffset = camOffset;
            cmLookTarget.position = lookTarget;
            cmCamera.Lens.FieldOfView = Mathf.Lerp(cmCamera.Lens.FieldOfView, targetFov, Time.deltaTime * 6f);
        }
        else
        {
            chase.transform.position = new Vector3(p.x, 0f, p.z) + camOffset;
            chase.transform.LookAt(lookTarget);
            chase.fieldOfView = Mathf.Lerp(chase.fieldOfView, targetFov, Time.deltaTime * 6f);
        }
    }

    // Save on mobile pause / focus loss / quit so progress is never lost
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && Save != null) SaveSystem.Save(Save);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && Save != null) SaveSystem.Save(Save);
    }

    private void OnApplicationQuit()
    {
        if (Save != null) SaveSystem.Save(Save);
    }
}
