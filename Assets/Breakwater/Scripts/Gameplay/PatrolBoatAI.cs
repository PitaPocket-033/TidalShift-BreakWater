// Ahmed Sajeel - 241976
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Explicit 4-state Finite State Machine (FSM) for Rival Patrol Skiff enemies
/// (Course Topic: AI & State Machines, Week 11-12).
/// States: Patrol -> Telegraph -> Intercept -> Stunned.
/// </summary>
public enum PatrolBoatState
{
    Patrol,
    Telegraph,
    Intercept,
    Stunned
}

public class PatrolBoatUnit : MonoBehaviour
{
    public PatrolBoatState State { get; private set; } = PatrolBoatState.Patrol;
    public float AnchorZ { get; private set; }
    public float PatrolSpeed { get; private set; }
    public float PatrolDir { get; private set; } = 1f;
    public float StateTimer { get; private set; }
    public float LockedTargetX { get; private set; }
    public bool HitPlayer { get; private set; }

    private Renderer beaconRenderer;
    private Material beaconMat;
    private Transform visualRoot;
    private float halfChannel = 5.4f;

    public void Setup(Transform visual, Renderer beacon, float zPos, float speed, float startX)
    {
        visualRoot = visual;
        beaconRenderer = beacon;
        if (beaconRenderer != null)
        {
            beaconMat = new Material(beaconRenderer.sharedMaterial);
            beaconRenderer.sharedMaterial = beaconMat;
        }
        AnchorZ = zPos;
        PatrolSpeed = speed;
        PatrolDir = startX >= 0f ? -1f : 1f;
        State = PatrolBoatState.Patrol;
        StateTimer = 0f;
        HitPlayer = false;
        transform.position = new Vector3(startX, 0.25f, zPos);
        transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        gameObject.SetActive(true);
        UpdateBeaconColor();
    }

    public void TickFSM(HarborGame game, float dt, float waterY)
    {
        if (!gameObject.activeSelf || game == null || game.Hull == null) return;

        StateTimer += dt;
        Vector3 pos = transform.position;
        Vector3 playerPos = game.Hull.position;
        float dz = pos.z - playerPos.z;

        switch (State)
        {
            case PatrolBoatState.Patrol:
                pos.x += PatrolDir * PatrolSpeed * dt;
                if (pos.x > halfChannel) { pos.x = halfChannel; PatrolDir = -1f; }
                else if (pos.x < -halfChannel) { pos.x = -halfChannel; PatrolDir = 1f; }
                pos.y = waterY + 0.30f;

                // Face lateral patrol direction smoothly
                float patrolYaw = PatrolDir > 0f ? 115f : 245f;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, patrolYaw, 0f), dt * 6f);

                // Transition: Patrol -> Telegraph when player approaches within 54m
                if (dz > 12f && dz < 54f)
                {
                    EnterState(PatrolBoatState.Telegraph);
                    LockedTargetX = Mathf.Clamp(playerPos.x, -halfChannel, halfChannel);
                    game.Pool?.SpawnPopup(pos + Vector3.up * 2.8f, "PATROL LOCK!", new Color(1f, 0.35f, 0.2f), 0.95f);
                }
                break;

            case PatrolBoatState.Telegraph:
                // Hold & turn bow directly toward player while flashing red-gold warning beacon
                pos.x = Mathf.MoveTowards(pos.x, LockedTargetX, PatrolSpeed * 0.45f * dt);
                pos.y = waterY + 0.32f;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, 180f, 0f), dt * 10f);

                if (beaconMat != null)
                {
                    float flash = Mathf.PingPong(StateTimer * 14f, 1f);
                    beaconMat.color = Color.Lerp(new Color(1f, 0.2f, 0.15f), new Color(1f, 0.92f, 0.18f), flash);
                }

                // Transition: Telegraph -> Intercept after 0.65s lock-on
                if (StateTimer >= 0.65f)
                {
                    EnterState(PatrolBoatState.Intercept);
                }
                break;

            case PatrolBoatState.Intercept:
                // Surge straight down the locked lane toward the player
                pos.x = Mathf.MoveTowards(pos.x, LockedTargetX, PatrolSpeed * 1.45f * dt);
                pos.z -= (PatrolSpeed * 1.35f + 2.2f) * dt;
                pos.y = waterY + 0.30f;
                transform.rotation = Quaternion.Euler(0f, 180f, Mathf.Sin(StateTimer * 14f) * 4f);

                // Collision check with player vessel
                if (!HitPlayer && Mathf.Abs(pos.z - playerPos.z) < 2.25f && Mathf.Abs(pos.x - playerPos.x) < 1.55f)
                {
                    if (game.IsJumping)
                    {
                        // Player vaulted right over the patrol skiff!
                        HitPlayer = true;
                        game.AddBonusCoins(2);
                        game.Audio?.PlayCoin(4);
                        game.Pool?.SpawnPopup(playerPos + Vector3.up * 3.5f, "SKIFF VAULT! +2", new Color(0.55f, 1f, 0.45f), 1.05f);
                    }
                    else if (game.IsInvulnerable)
                    {
                        Stun(game, true);
                    }
                    else
                    {
                        HitPlayer = true;
                        game.ApplyDisasterDamage("Intercepted by Rival Patrol Skiff!", pos);
                        Stun(game, false);
                    }
                }
                break;

            case PatrolBoatState.Stunned:
                // Spin out and sink smoothly after being blasted or shielded
                pos.y -= 1.8f * dt;
                transform.Rotate(0f, 420f * dt, 90f * dt, Space.Self);
                if (StateTimer >= 1.15f)
                {
                    gameObject.SetActive(false);
                    return;
                }
                break;
        }

        transform.position = pos;

        // Deactivate once far behind the player
        if (State != PatrolBoatState.Stunned && dz < -22f)
        {
            gameObject.SetActive(false);
        }
    }

    public void Stun(HarborGame game, bool awardCoins)
    {
        if (State == PatrolBoatState.Stunned) return;
        EnterState(PatrolBoatState.Stunned);
        game.Pool?.SpawnBurst(transform.position + Vector3.up * 1.1f, new Color(1f, 0.52f, 0.14f), 26, 6.8f, 0.34f);
        if (awardCoins)
        {
            game.AddBonusCoins(3);
            game.Audio?.PlayBomb();
            game.Pool?.SpawnPopup(transform.position + Vector3.up * 2.6f, "PATROL SUNK! +3", new Color(1f, 0.85f, 0.2f), 1.15f);
        }
    }

    private void EnterState(PatrolBoatState next)
    {
        State = next;
        StateTimer = 0f;
        UpdateBeaconColor();
    }

    private void UpdateBeaconColor()
    {
        if (beaconMat == null) return;
        switch (State)
        {
            case PatrolBoatState.Patrol:
                beaconMat.color = new Color(0.18f, 0.85f, 1f);
                break;
            case PatrolBoatState.Telegraph:
                beaconMat.color = new Color(1f, 0.85f, 0.12f);
                break;
            case PatrolBoatState.Intercept:
                beaconMat.color = new Color(1f, 0.18f, 0.15f);
                break;
            case PatrolBoatState.Stunned:
                beaconMat.color = new Color(0.45f, 0.45f, 0.50f);
                break;
        }
    }
}

/// <summary>
/// Spawns and updates pooled Rival Patrol Skiff FSM enemies across each crossing.
/// </summary>
public class PatrolBoatManager : MonoBehaviour
{
    private HarborGame game;
    private readonly List<PatrolBoatUnit> pool = new List<PatrolBoatUnit>();
    public IReadOnlyList<PatrolBoatUnit> ActiveUnits => pool;

    public void Initialize(HarborGame harborGame)
    {
        game = harborGame;
        for (int i = 0; i < 6; i++)
        {
            pool.Add(CreateUnit(i));
        }
    }

    private PatrolBoatUnit CreateUnit(int index)
    {
        var root = new GameObject("RivalPatrolSkiff_" + index);
        root.transform.SetParent(transform, false);

        var visRoot = new GameObject("Visual").transform;
        visRoot.SetParent(root.transform, false);

        var theme = BreakwaterAssetTheme.Load();
        GameObject shipPrefab = null;
        if (theme != null && theme.backgroundShipPrefabs != null && theme.backgroundShipPrefabs.Length > 0)
        {
            shipPrefab = theme.backgroundShipPrefabs[index % theme.backgroundShipPrefabs.Length];
        }

        if (shipPrefab != null)
        {
            var inst = Instantiate(shipPrefab, visRoot);
            foreach (var rb in inst.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
            foreach (var col in inst.GetComponentsInChildren<Collider>(true)) Destroy(col);
            var rends = inst.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxDim > 0.001f) inst.transform.localScale *= (3.2f / maxDim);
            }
            inst.transform.localPosition = Vector3.zero;
        }
        else
        {
            var hull = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hull.transform.SetParent(visRoot, false);
            hull.transform.localScale = new Vector3(1.5f, 0.7f, 3.0f);
            Destroy(hull.GetComponent<Collider>());
            hull.GetComponent<Renderer>().sharedMaterial = BreakwaterMaterials.CreateLitMaterial(new Color(0.85f, 0.22f, 0.18f));
        }

        // Prominent FSM State Beacon mast on top of the patrol skiff (Cyan=Patrol, Gold=Telegraph, Red=Intercept)
        var mast = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        mast.name = "StateMast";
        mast.transform.SetParent(visRoot, false);
        mast.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        mast.transform.localScale = new Vector3(0.14f, 0.9f, 0.14f);
        Destroy(mast.GetComponent<Collider>());
        mast.GetComponent<Renderer>().sharedMaterial = BreakwaterMaterials.CreateLitMaterial(new Color(0.22f, 0.24f, 0.30f));

        var beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        beacon.name = "FSMBeacon";
        beacon.transform.SetParent(visRoot, false);
        beacon.transform.localPosition = new Vector3(0f, 2.35f, 0f);
        beacon.transform.localScale = Vector3.one * 0.65f;
        Destroy(beacon.GetComponent<Collider>());
        var beaconRend = beacon.GetComponent<Renderer>();
        beaconRend.sharedMaterial = BreakwaterMaterials.CreateLitMaterial(new Color(0.18f, 0.85f, 1f), 0.75f, 0.1f);

        var unit = root.AddComponent<PatrolBoatUnit>();
        root.SetActive(false);
        return unit;
    }

    public void ResetForLevel(LevelData lvl)
    {
        StopAll();
        if (lvl == null) return;

        int count = Mathf.Clamp(1 + (lvl.levelNumber / 2), 2, pool.Count);
        float spanStart = 260f;
        float spanEnd = Mathf.Max(spanStart + 200f, lvl.length - 180f);
        float step = (spanEnd - spanStart) / Mathf.Max(1, count);
        float baseSpeed = 2.5f + lvl.levelNumber * 0.28f;

        for (int i = 0; i < count; i++)
        {
            float z = spanStart + i * step + step * 0.45f;
            float startX = (i % 2 == 0) ? -4.2f : 4.2f;
            pool[i].Setup(pool[i].transform.Find("Visual"),
                pool[i].transform.Find("Visual/FSMBeacon")?.GetComponent<Renderer>(),
                z, baseSpeed, startX);
        }
    }

    public void StopAll()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null) pool[i].gameObject.SetActive(false);
        }
    }

    public void Tick(float dt, float waterY)
    {
        if (game == null || game.Phase != HarborGame.GamePhase.Sailing) return;
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null && pool[i].gameObject.activeSelf)
            {
                pool[i].TickFSM(game, dt, waterY);
            }
        }
    }

    public PatrolBoatUnit FindBlastableInRange(Vector3 playerPos, float maxRange, float maxLane)
    {
        PatrolBoatUnit best = null;
        float bestDz = float.MaxValue;
        for (int i = 0; i < pool.Count; i++)
        {
            var u = pool[i];
            if (u == null || !u.gameObject.activeSelf || u.State == PatrolBoatState.Stunned) continue;
            float dz = u.transform.position.z - playerPos.z;
            if (dz > -1f && dz <= maxRange && Mathf.Abs(u.transform.position.x - playerPos.x) <= maxLane)
            {
                if (dz < bestDz)
                {
                    bestDz = dz;
                    best = u;
                }
            }
        }
        return best;
    }
}
