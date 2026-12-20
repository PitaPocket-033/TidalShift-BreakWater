using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
///Pooled burst particle controller that returns itself to PoolManager once finished.
/// </summary>
public class PooledVfx : MonoBehaviour
{
    public ParticleSystem ps;
    public ParticleSystemRenderer psRenderer;
    private float returnAt;
    private System.Action<PooledVfx> releaseCallback;

    public void Play(Vector3 position, Color color, int count, float speed, float scale, System.Action<PooledVfx> onDone)
    {
        transform.position = position;
        releaseCallback = onDone;

        var main = ps.main;
        main.startColor = color;
        main.startSpeed = speed;
        main.startSize = scale;

        ps.Clear();
        ps.Emit(count);
        returnAt = Time.time + main.startLifetime.constantMax + 0.1f;
    }

    private void Update()
    {
        if (Time.time >= returnAt)
        {
            var cb = releaseCallback;
            releaseCallback = null;
            cb?.Invoke(this);
        }
    }
}

/// <summary>
/// Pooled 3D floating TextMeshPro popup for coins, tide shifts, and hazard feedback.
/// </summary>
public class PooledPopup : MonoBehaviour
{
    public TextMeshPro label;
    private float startTime;
    private float duration;
    private Vector3 startPos;
    private Color baseColor;
    private System.Action<PooledPopup> releaseCallback;

    public void Show(Vector3 pos, string text, Color color, float life, System.Action<PooledPopup> onDone)
    {
        transform.position = pos;
        startPos = pos;
        startTime = Time.time;
        duration = life;
        baseColor = color;
        releaseCallback = onDone;

        label.text = text;
        label.color = color;
        transform.localScale = Vector3.one * 0.20f;
    }

    private void Update()
    {
        float t = (Time.time - startTime) / Mathf.Max(0.05f, duration);
        if (t >= 1f)
        {
            var cb = releaseCallback;
            releaseCallback = null;
            cb?.Invoke(this);
            return;
        }

        transform.position = startPos + Vector3.up * (t * 2.2f);
        if (Camera.main != null)
        {
            transform.rotation = Camera.main.transform.rotation;
        }
        Color c = baseColor;
        c.a = Mathf.Clamp01(1f - t * t);
        label.color = c;
    }
}

/// <summary>
/// Central object pool manager for sea markers, VFX bursts, and floating popups.
/// </summary>
public class PoolManager : MonoBehaviour
{
    private readonly Dictionary<Marker, ObjectPool<HarborMarker>> markerPools = new Dictionary<Marker, ObjectPool<HarborMarker>>();
    private readonly List<HarborMarker> activeMarkers = new List<HarborMarker>();
    private ObjectPool<PooledVfx> vfxPool;
    private ObjectPool<PooledPopup> popupPool;

    private Material markerMatCoin;
    private Material markerMatJumpCrate;
    private Material markerMatBombCrate;
    private Material markerMatRock;
    private Material markerMatWood;
    private Material markerMatReef;
    private Material markerMatBridge;
    private Material markerMatSpeedBase;
    private Material markerMatSpeedGlow;
    private Material markerMatWall;
    private Material markerMatWallStripe;
    private Material markerMatBuffGlow;
    private Material particleMat;

    private Mesh sphereMesh;
    private HarborGame gameRef;
    private Transform markersRoot;
    private Transform vfxRoot;
    private Transform popupRoot;

    public int TotalPooledCount { get; private set; }

    public void Initialize(HarborGame game)
    {
        gameRef = game;

        markersRoot = new GameObject("PooledMarkers").transform;
        markersRoot.SetParent(transform, false);

        vfxRoot = new GameObject("PooledVFX").transform;
        vfxRoot.SetParent(transform, false);

        popupRoot = new GameObject("PooledPopups").transform;
        popupRoot.SetParent(transform, false);

        markerMatCoin = BreakwaterMaterials.CreateLitMaterial(new Color(1f, 0.78f, 0.14f), 0.72f, 0.25f);
        markerMatJumpCrate = BreakwaterMaterials.CreateLitMaterial(new Color(0.18f, 0.80f, 0.44f), 0.4f, 0.05f);
        markerMatBombCrate = BreakwaterMaterials.CreateLitMaterial(new Color(0.96f, 0.42f, 0.14f), 0.4f, 0.05f);
        markerMatRock = BreakwaterMaterials.CreateLitMaterial(new Color(0.88f, 0.30f, 0.20f));
        markerMatWood = BreakwaterMaterials.CreateLitMaterial(new Color(0.46f, 0.28f, 0.15f), 0.2f, 0f);
        markerMatReef = BreakwaterMaterials.CreateLitMaterial(new Color(0.22f, 0.46f, 0.38f), 0.2f, 0f);
        markerMatBridge = BreakwaterMaterials.CreateLitMaterial(new Color(0.45f, 0.39f, 0.34f), 0.25f, 0.05f);
        markerMatSpeedBase = BreakwaterMaterials.CreateLitMaterial(new Color(0.05f, 0.32f, 0.52f), 0.65f, 0.2f);
        markerMatSpeedGlow = BreakwaterMaterials.CreateLitMaterial(new Color(0.18f, 0.96f, 1.0f), 0.85f, 0.1f);
        markerMatWall = BreakwaterMaterials.CreateLitMaterial(new Color(0.36f, 0.37f, 0.40f), 0.18f, 0.05f);
        markerMatWallStripe = BreakwaterMaterials.CreateLitMaterial(new Color(0.95f, 0.32f, 0.16f), 0.35f, 0.05f);
        markerMatBuffGlow = BreakwaterMaterials.CreateLitMaterial(new Color(0.92f, 0.24f, 0.98f), 0.85f, 0.25f);

        particleMat = BreakwaterMaterials.CreateLitMaterial(Color.white);
        sphereMesh = CreatePrimitiveMesh(PrimitiveType.Sphere);

        CreateMarkerPool(Marker.Coin, 80);
        CreateMarkerPool(Marker.Jump, 14);
        CreateMarkerPool(Marker.Bomb, 14);
        CreateMarkerPool(Marker.Reef, 18);
        CreateMarkerPool(Marker.Bridge, 18);
        CreateMarkerPool(Marker.Log, 22);
        CreateMarkerPool(Marker.Rock, 24);
        CreateMarkerPool(Marker.SpeedPad, 16);
        CreateMarkerPool(Marker.CanyonWall, 28);
        CreateMarkerPool(Marker.GateRock, 8);
        CreateMarkerPool(Marker.BuffRock, 8);
        CreateMarkerPool(Marker.DividerWall, 20);
        CreateMarkerPool(Marker.EasyArch, 8);
        CreateMarkerPool(Marker.HardArch, 8);
        CreateMarkerPool(Marker.HalfLog, 12);

        vfxPool = new ObjectPool<PooledVfx>(CreateVfxInstance, vfxRoot, 20);
        popupPool = new ObjectPool<PooledPopup>(CreatePopupInstance, popupRoot, 14);
        TotalPooledCount = 298 + 20 + 14;
    }

    private void CreateMarkerPool(Marker kind, int prewarm)
    {
        markerPools[kind] = new ObjectPool<HarborMarker>(
            () => CreateMarkerInstance(kind),
            markersRoot,
            prewarm,
            onGet: m => m.ResetMarkerState(),
            onRelease: null
        );
    }

    private HarborMarker CreateMarkerInstance(Marker kind)
    {
        bool isCoin = kind == Marker.Coin;
        bool isCrate = kind == Marker.Jump || kind == Marker.Bomb;
        bool isFullChannelTideBarrier = kind == Marker.Reef || kind == Marker.Bridge;
        bool isSpecialProcedural = isFullChannelTideBarrier
            || kind == Marker.SpeedPad
            || kind == Marker.CanyonWall
            || kind == Marker.DividerWall
            || kind == Marker.EasyArch
            || kind == Marker.HardArch
            || kind == Marker.HalfLog;

        var theme = BreakwaterAssetTheme.Load();
        GameObject customPrefab = null;
        if (theme != null && !isSpecialProcedural)
        {
            switch (kind)
            {
                case Marker.Coin: customPrefab = theme.coinPrefab; break;
                case Marker.Jump: customPrefab = theme.jumpPrefab != null ? theme.jumpPrefab : theme.cratePrefab; break;
                case Marker.Bomb: customPrefab = theme.bombPrefab != null ? theme.bombPrefab : theme.cratePrefab; break;
                case Marker.Rock:
                case Marker.GateRock:
                case Marker.BuffRock: customPrefab = theme.rockPrefab; break;
                case Marker.Log: customPrefab = theme.logPrefab; break;
            }
        }

        // Full-channel tide barriers (Reef & Bridge) span 20 units (-10 to +10) so the player
        // CANNOT bypass them from the left or right sides of the 16-unit channel (-8 to +8).
        GameObject obj;
        if (customPrefab != null && !isSpecialProcedural)
        {
            obj = new GameObject("Marker_" + kind);
            var visual = Instantiate(customPrefab, obj.transform);
            visual.name = "Visual";
            visual.transform.localPosition = Vector3.zero;
            foreach (var rb in visual.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
            foreach (var c in visual.GetComponentsInChildren<Collider>(true)) Destroy(c);

            // Auto-normalize Asset Store obstacle/pickup prefab to gameplay size & center pivot
            var rends = visual.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                float targetDim = kind == Marker.GateRock ? 5.6f
                    : (kind == Marker.BuffRock ? 5.2f
                    : (kind == Marker.Rock ? 2.6f
                    : (kind == Marker.Log ? 3.4f
                    : (kind == Marker.Jump ? 2.0f
                    : (kind == Marker.Bomb ? 2.15f : 1.15f)))));
                if (maxDim > 0.001f)
                {
                    visual.transform.localScale *= (targetDim / maxDim);
                }
                // Re-measure after scaling and place base nicely above y = 0 so it's never submerged!
                b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                visual.transform.localPosition = new Vector3(
                    -b.center.x,
                    -b.min.y + (isCrate ? 0.25f : 0f),
                    -b.center.z);
            }

            // Add vivid floating pickup halo ring underneath Bomb & Jump pickups so they pop unmistakably on water!
            if (kind == Marker.Bomb || kind == Marker.Jump)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "PickupHalo";
                ring.transform.SetParent(obj.transform, false);
                ring.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                ring.transform.localScale = new Vector3(2.35f, 0.08f, 2.35f);
                var rc = ring.GetComponent<Collider>();
                if (rc != null) Destroy(rc);
                ring.GetComponent<Renderer>().sharedMaterial = kind == Marker.Bomb ? markerMatBombCrate : markerMatJumpCrate;
            }
            else if (kind == Marker.BuffRock)
            {
                // Tall glowing magenta-gold Hard-Path sealing boulder! Blocks the Hard Path lane (~6.4m wide x 4.8m tall)
                visual.transform.localScale = new Vector3(
                    visual.transform.localScale.x * 1.25f,
                    visual.transform.localScale.y * 1.25f,
                    visual.transform.localScale.z * 1.15f);

                var aura = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                aura.name = "BuffRockAura";
                aura.transform.SetParent(obj.transform, false);
                aura.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                aura.transform.localScale = new Vector3(6.2f, 0.20f, 3.8f);
                var ac = aura.GetComponent<Collider>();
                if (ac != null) Destroy(ac);
                aura.GetComponent<Renderer>().sharedMaterial = markerMatBuffGlow;

                if (theme != null && theme.invulnShieldPrefab != null)
                {
                    var shieldInst = Instantiate(theme.invulnShieldPrefab, obj.transform);
                    shieldInst.name = "BuffShieldAsset";
                    shieldInst.transform.localPosition = new Vector3(0f, 3.85f, 0f);
                    foreach (var rb in shieldInst.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
                    foreach (var c in shieldInst.GetComponentsInChildren<Collider>(true)) Destroy(c);
                    var sRends = shieldInst.GetComponentsInChildren<Renderer>(true);
                    if (sRends.Length > 0)
                    {
                        Bounds sb = sRends[0].bounds;
                        for (int i = 1; i < sRends.Length; i++) sb.Encapsulate(sRends[i].bounds);
                        float smax = Mathf.Max(sb.size.x, Mathf.Max(sb.size.y, sb.size.z));
                        if (smax > 0.001f) shieldInst.transform.localScale *= (2.35f / smax);
                    }
                }
                else
                {
                    var gem = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    gem.name = "BuffCrystal";
                    gem.transform.SetParent(obj.transform, false);
                    gem.transform.localPosition = new Vector3(0f, 3.7f, 0f);
                    gem.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
                    gem.transform.localScale = new Vector3(1.15f, 1.15f, 1.15f);
                    var gc = gem.GetComponent<Collider>();
                    if (gc != null) Destroy(gc);
                    gem.GetComponent<Renderer>().sharedMaterial = markerMatCoin;
                }
            }
            else if (kind == Marker.GateRock)
            {
                // Make GateRock unmistakably tall & cracked-orange so players know they MUST Bomb [F] it!
                visual.transform.localScale = new Vector3(
                    visual.transform.localScale.x * 1.15f,
                    visual.transform.localScale.y * 1.35f,
                    visual.transform.localScale.z * 1.15f);
                var band = GameObject.CreatePrimitive(PrimitiveType.Cube);
                band.name = "CrackTargetBand";
                band.transform.SetParent(obj.transform, false);
                band.transform.localPosition = new Vector3(0f, 2.1f, -0.9f);
                band.transform.localScale = new Vector3(3.8f, 0.55f, 0.45f);
                var bc = band.GetComponent<Collider>();
                if (bc != null) Destroy(bc);
                band.GetComponent<Renderer>().sharedMaterial = markerMatBombCrate;
            }
        }
        else
        {
            PrimitiveType shape = isCoin
                ? PrimitiveType.Cylinder
                : (kind == Marker.Rock || kind == Marker.GateRock) ? PrimitiveType.Sphere : PrimitiveType.Cube;

            obj = GameObject.CreatePrimitive(shape);
            obj.name = "Marker_" + kind;

            Vector3 size;
            Material mat;
            switch (kind)
            {
                case Marker.Coin:
                    size = new Vector3(0.95f, 0.22f, 0.95f);
                    mat = markerMatCoin;
                    obj.transform.rotation = Quaternion.Euler(70f, 0f, 0f);
                    break;
                case Marker.Jump:
                    size = new Vector3(1.35f, 1.35f, 1.35f);
                    mat = markerMatJumpCrate;
                    break;
                case Marker.Bomb:
                    size = new Vector3(1.35f, 1.35f, 1.35f);
                    mat = markerMatBombCrate;
                    break;
                case Marker.Reef:
                    size = new Vector3(20.5f, 1.75f, 2.4f);
                    mat = markerMatReef;
                    break;
                case Marker.Bridge:
                    size = new Vector3(20.5f, 1.15f, 2.0f);
                    mat = markerMatBridge;
                    break;
                case Marker.Log:
                    size = new Vector3(11.5f, 0.95f, 1.4f);
                    mat = markerMatWood;
                    break;
                case Marker.SpeedPad:
                    size = new Vector3(3.4f, 0.16f, 6.8f);
                    mat = markerMatSpeedBase;
                    break;
                case Marker.CanyonWall:
                    // Solid 7.2m wide x 6.5m tall x 16m long sea-wall that forces players into a tight 1-way corridor!
                    size = new Vector3(7.2f, 6.5f, 16.0f);
                    mat = markerMatWall;
                    break;
                case Marker.DividerWall:
                    // Tall central stone breakwater splitting the channel cleanly into Easy Path (left) & Hard Path (right)!
                    size = new Vector3(2.4f, 6.2f, 16.0f);
                    mat = markerMatWall;
                    break;
                case Marker.EasyArch:
                    // Overhead green entry banner spanning one half-channel (~7.0m wide)
                    size = new Vector3(7.0f, 0.72f, 0.72f);
                    mat = markerMatJumpCrate;
                    break;
                case Marker.HardArch:
                    // Overhead magenta/gold entry banner spanning the Hard Path (~7.0m wide)
                    size = new Vector3(7.0f, 0.72f, 0.72f);
                    mat = markerMatBuffGlow;
                    break;
                case Marker.HalfLog:
                    // Half-channel floating timber boom (6.8m wide) sealing ONLY the Hard Path lane so you MUST jump it!
                    size = new Vector3(6.8f, 0.95f, 1.4f);
                    mat = markerMatWood;
                    break;
                case Marker.GateRock:
                    size = new Vector3(5.6f, 5.4f, 2.8f);
                    mat = markerMatRock;
                    break;
                case Marker.BuffRock:
                    size = new Vector3(6.4f, 4.8f, 3.0f);
                    mat = markerMatBuffGlow;
                    break;
                default: // Rock
                    size = new Vector3(2.4f, 1.45f, 1.85f);
                    mat = markerMatRock;
                    break;
            }

            obj.transform.localScale = size;

            var defaultCol = obj.GetComponent<Collider>();
            if (defaultCol != null) Destroy(defaultCol);

            var renderer = obj.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = mat;

            if (kind == Marker.Bridge)
            {
                AddBridgeDetails(obj.transform, markerMatWood, markerMatCoin);
            }
            else if (kind == Marker.Reef)
            {
                AddReefDetails(obj.transform, markerMatRock);
            }
            else if (kind == Marker.Log || kind == Marker.HalfLog)
            {
                AddLogBoomDetails(obj.transform, markerMatBombCrate, markerMatCoin);
            }
            else if (kind == Marker.SpeedPad)
            {
                AddSpeedPadDetails(obj.transform, markerMatSpeedGlow, markerMatCoin);
            }
            else if (kind == Marker.CanyonWall || kind == Marker.DividerWall)
            {
                AddCanyonWallDetails(obj.transform, markerMatWallStripe, markerMatCoin);
            }
            else if (kind == Marker.EasyArch || kind == Marker.HardArch)
            {
                AddPathArchDetails(obj.transform, kind == Marker.HardArch, markerMatWall, markerMatCoin);
            }
        }

        if (kind != Marker.EasyArch && kind != Marker.HardArch)
        {
            var trigger = obj.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            if (customPrefab != null && !isSpecialProcedural)
            {
                trigger.size = isCoin ? new Vector3(1.4f, 1.4f, 1.4f)
                    : (kind == Marker.GateRock ? new Vector3(5.6f, 5.8f, 2.8f)
                    : (kind == Marker.BuffRock ? new Vector3(6.2f, 4.8f, 3.0f)
                    : (kind == Marker.Rock ? new Vector3(2.5f, 1.8f, 2.0f)
                    : new Vector3(2.3f, 2.4f, 2.3f))));
                if (isCrate) trigger.center = new Vector3(0f, 1.0f, 0f);
                else if (kind == Marker.GateRock) trigger.center = new Vector3(0f, 2.4f, 0f);
                else if (kind == Marker.BuffRock) trigger.center = new Vector3(0f, 2.2f, 0f);
            }
            else
            {
                trigger.size = isCoin ? Vector3.one * 1.35f
                    : (kind == Marker.SpeedPad ? new Vector3(1.1f, 8.0f, 1.05f)
                    : (isFullChannelTideBarrier ? new Vector3(1.04f, 1.15f, 1.05f) : Vector3.one));
            }
        }

        var marker = obj.AddComponent<HarborMarker>();
        marker.kind = kind;
        marker.game = gameRef;

        if (isCrate || kind == Marker.Rock || kind == Marker.GateRock || kind == Marker.BuffRock)
        {
            var signObj = new GameObject("Sign");
            signObj.transform.SetParent(obj.transform, false);
            float signY = kind == Marker.GateRock ? 4.8f
                : (kind == Marker.BuffRock ? 4.9f
                : (customPrefab != null ? 2.65f : 0.95f));
            signObj.transform.localPosition = new Vector3(0f, signY, -0.35f);
            var tmp = signObj.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = kind == Marker.GateRock ? 9.0f : (kind == Marker.BuffRock ? 8.2f : 7.5f);
            tmp.fontStyle = FontStyles.Bold;
            tmp.text = kind == Marker.Jump ? "JUMP"
                : (kind == Marker.Bomb ? "BOMB"
                : (kind == Marker.GateRock ? "BOMB [F]"
                : (kind == Marker.BuffRock ? "JUMP + BOMB\nINVULN BUFF!" : "X")));
            tmp.color = kind == Marker.Jump ? new Color(0.55f, 1f, 0.45f)
                : (kind == Marker.BuffRock ? new Color(1f, 0.45f, 1f)
                : ((kind == Marker.Bomb || kind == Marker.GateRock) ? new Color(1f, 0.72f, 0.18f) : Color.white));
        }

        return marker;
    }

    private void AddBridgeDetails(Transform bridgeRoot, Material pillarMat, Material stripeMat)
    {
        // Side stone/timber support pillars reaching deep below low tide so rising/falling water reads clearly
        for (int s = -1; s <= 1; s += 2)
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = "BridgePillar";
            pillar.transform.SetParent(bridgeRoot, false);
            pillar.transform.localPosition = new Vector3(s * 0.43f, -2.2f, 0f);
            pillar.transform.localScale = new Vector3(0.08f, 4.6f, 1.1f);
            var c = pillar.GetComponent<Collider>();
            if (c != null) Destroy(c);
            pillar.GetComponent<Renderer>().sharedMaterial = pillarMat;
        }

        // Top warning railing bar across the full span
        var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rail.name = "BridgeRail";
        rail.transform.SetParent(bridgeRoot, false);
        rail.transform.localPosition = new Vector3(0f, 0.62f, -0.45f);
        rail.transform.localScale = new Vector3(1.0f, 0.22f, 0.12f);
        var rc = rail.GetComponent<Collider>();
        if (rc != null) Destroy(rc);
        rail.GetComponent<Renderer>().sharedMaterial = stripeMat;
    }

    private void AddLogBoomDetails(Transform logRoot, Material buoyMat, Material bandMat)
    {
        // Orange float drums on both ends + gold timber bands so wide jumpable log booms stand out clearly
        for (int s = -1; s <= 1; s += 2)
        {
            var drum = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            drum.name = "BoomFloat";
            drum.transform.SetParent(logRoot, false);
            drum.transform.localPosition = new Vector3(s * 0.48f, 0.25f, 0f);
            drum.transform.localScale = new Vector3(0.08f, 0.9f, 1.1f);
            var c = drum.GetComponent<Collider>();
            if (c != null) Destroy(c);
            drum.GetComponent<Renderer>().sharedMaterial = buoyMat;
        }
        float[] bands = { -0.25f, 0f, 0.25f };
        for (int i = 0; i < bands.Length; i++)
        {
            var band = GameObject.CreatePrimitive(PrimitiveType.Cube);
            band.name = "TimberBand";
            band.transform.SetParent(logRoot, false);
            band.transform.localPosition = new Vector3(bands[i], 0.05f, 0f);
            band.transform.localScale = new Vector3(0.04f, 1.12f, 1.08f);
            var c = band.GetComponent<Collider>();
            if (c != null) Destroy(c);
            band.GetComponent<Renderer>().sharedMaterial = bandMat;
        }
    }

    private void AddSpeedPadDetails(Transform padRoot, Material cyanMat, Material goldMat)
    {
        // Glowing side rails
        for (int s = -1; s <= 1; s += 2)
        {
            var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = "SpeedRail";
            rail.transform.SetParent(padRoot, false);
            rail.transform.localPosition = new Vector3(s * 0.46f, 0.55f, 0f);
            rail.transform.localScale = new Vector3(0.08f, 1.1f, 1.0f);
            var c = rail.GetComponent<Collider>();
            if (c != null) Destroy(c);
            rail.GetComponent<Renderer>().sharedMaterial = cyanMat;
        }

        // 3 forward-pointing glowing turbo chevrons (>>>)
        float[] zOffsets = { -0.28f, 0.0f, 0.28f };
        for (int i = 0; i < zOffsets.Length; i++)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name = "SpeedChevron";
                bar.transform.SetParent(padRoot, false);
                bar.transform.localPosition = new Vector3(s * 0.16f, 0.75f, zOffsets[i]);
                bar.transform.localRotation = Quaternion.Euler(0f, s * 32f, 0f);
                bar.transform.localScale = new Vector3(0.36f, 0.85f, 0.07f);
                var c = bar.GetComponent<Collider>();
                if (c != null) Destroy(c);
                bar.GetComponent<Renderer>().sharedMaterial = i == 2 ? goldMat : cyanMat;
            }
        }
    }

    private void AddCanyonWallDetails(Transform wallRoot, Material stripeMat, Material capMat)
    {
        // High-visibility warning cap along the top edge of the One-Way Canyon sea wall
        var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cap.name = "WallWarningCap";
        cap.transform.SetParent(wallRoot, false);
        cap.transform.localPosition = new Vector3(0f, 0.52f, 0f);
        cap.transform.localScale = new Vector3(1.04f, 0.08f, 1.01f);
        var cc = cap.GetComponent<Collider>();
        if (cc != null) Destroy(cc);
        cap.GetComponent<Renderer>().sharedMaterial = stripeMat;

        // Harbor warning beacons on both ends of the sea wall
        for (int s = -1; s <= 1; s += 2)
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "WallBeacon";
            post.transform.SetParent(wallRoot, false);
            post.transform.localPosition = new Vector3(0f, 0.62f, s * 0.44f);
            post.transform.localScale = new Vector3(0.18f, 0.14f, 0.08f);
            var pc = post.GetComponent<Collider>();
            if (pc != null) Destroy(pc);
            post.GetComponent<Renderer>().sharedMaterial = capMat;
        }
    }

    private void AddPathArchDetails(Transform archRoot, bool isHard, Material postMat, Material goldMat)
    {
        // Tall decorative gate posts on the left & right edges of the half-channel entry arch
        for (int s = -1; s <= 1; s += 2)
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "ArchPost";
            pillar.transform.SetParent(archRoot, false);
            pillar.transform.localPosition = new Vector3(s * 0.47f, -4.5f, 0f);
            pillar.transform.localScale = new Vector3(0.06f, 5.2f, 0.65f);
            var pc = pillar.GetComponent<Collider>();
            if (pc != null) Destroy(pc);
            pillar.GetComponent<Renderer>().sharedMaterial = postMat;
        }

        // Bold overhead floating route banner text
        var txtObj = new GameObject("PathLabel");
        txtObj.transform.SetParent(archRoot, false);
        txtObj.transform.localPosition = new Vector3(0f, 1.35f, -0.6f);
        // Counter-scale parent's non-uniform localScale (7.0, 0.72, 0.72) so text renders crisp and unstretched!
        txtObj.transform.localScale = new Vector3(1f / 7.0f, 1f / 0.72f, 1f / 0.72f);
        var tmp = txtObj.AddComponent<TextMeshPro>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 8.2f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.text = isHard ? "HARD PATH\nINVULN BUFF!" : "EASY PATH\nSAFE";
        tmp.color = isHard ? new Color(1f, 0.85f, 0.18f) : new Color(0.55f, 1f, 0.55f);
    }

    private void AddReefDetails(Transform reefRoot, Material coralMat)
    {
        // Jagged coral spires across the full reef width so it visually reads as an impassable reef wall
        float[] offsets = { -0.42f, -0.26f, -0.10f, 0.08f, 0.25f, 0.41f };
        for (int i = 0; i < offsets.Length; i++)
        {
            var spire = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spire.name = "ReefSpire";
            spire.transform.SetParent(reefRoot, false);
            spire.transform.localPosition = new Vector3(offsets[i], 0.35f + (i % 2) * 0.18f, (i % 2 == 0 ? 0.12f : -0.12f));
            spire.transform.localScale = new Vector3(0.14f, 0.85f, 0.68f);
            var c = spire.GetComponent<Collider>();
            if (c != null) Destroy(c);
            spire.GetComponent<Renderer>().sharedMaterial = coralMat;
        }
    }

    public HarborMarker SpawnMarker(Marker kind, Vector3 pos)
    {
        if (!markerPools.TryGetValue(kind, out var pool)) return null;
        var m = pool.Get();
        // Always center full-channel tide barriers so players can never slip around the sides
        if (kind == Marker.Reef || kind == Marker.Bridge)
        {
            pos.x = 0f;
        }
        m.transform.position = pos;
        if (kind == Marker.Coin)
        {
            m.transform.rotation = Quaternion.Euler(70f, 0f, 0f);
        }
        else
        {
            m.transform.rotation = Quaternion.identity;
        }
        activeMarkers.Add(m);
        return m;
    }

    public void ReleaseMarker(HarborMarker m)
    {
        if (m == null) return;
        activeMarkers.Remove(m);
        if (markerPools.TryGetValue(m.kind, out var pool))
        {
            pool.Release(m);
        }
    }

    public void ReleaseAllMarkers()
    {
        for (int i = activeMarkers.Count - 1; i >= 0; i--)
        {
            var m = activeMarkers[i];
            if (m != null && markerPools.TryGetValue(m.kind, out var pool))
            {
                pool.Release(m);
            }
        }
        activeMarkers.Clear();
    }

    public IReadOnlyList<HarborMarker> ActiveMarkers => activeMarkers;

    private PooledVfx CreateVfxInstance()
    {
        var go = new GameObject("PooledVfxBurst");
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
        main.gravityModifier = 0.85f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.45f;

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Mesh;
        rend.mesh = sphereMesh;
        rend.sharedMaterial = particleMat;

        var vfx = go.AddComponent<PooledVfx>();
        vfx.ps = ps;
        vfx.psRenderer = rend;
        return vfx;
    }

    public void SpawnBurst(Vector3 pos, Color color, int count = 14, float speed = 4.5f, float scale = 0.25f)
    {
        if (vfxPool == null) return;
        var vfx = vfxPool.Get();
        vfx.Play(pos, color, count, speed, scale, item => vfxPool.Release(item));
    }

    private PooledPopup CreatePopupInstance()
    {
        var go = new GameObject("PooledPopup");
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 6.5f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;

        var popup = go.AddComponent<PooledPopup>();
        popup.label = tmp;
        return popup;
    }

    private static Mesh CreatePrimitiveMesh(PrimitiveType type)
    {
        var temp = GameObject.CreatePrimitive(type);
        var mesh = temp.GetComponent<MeshFilter>().sharedMesh;
        Destroy(temp);
        return mesh;
    }

    public void SpawnPopup(Vector3 pos, string text, Color color, float duration = 0.9f)
    {
        if (popupPool == null) return;
        var p = popupPool.Get();
        p.Show(pos, text, color, duration, item => popupPool.Release(item));
    }
}
