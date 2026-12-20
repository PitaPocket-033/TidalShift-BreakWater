using System.Collections.Generic;
using UnityEngine;

public enum NaturalDisasterType
{
    None,
    Waterspout,
    LightningSquall,
    RogueTsunami,
    VolcanicHail,
    Maelstrom
}

/// <summary>
/// Orchestrates 1 to 5 distinct animated 3D maritime natural disasters per level:
/// 1. Waterspout Tornado (sweeping funnel vortex + crosswind pull)
/// 2. Lightning Squall (telegraphed electric rings + 3D sky bolts)
/// 3. Rogue Tsunami Wave (giant charging wave wall — survive via High Tide or Jump)
/// 4. Volcanic Meteor Hail (flaming sky rocks streaking into glowing red splash zones)
/// 5. Maelstrom Whirlpool (spinning abyss vortex exerting lateral suction pull)
/// </summary>
public class NaturalDisasterManager : MonoBehaviour
{
    private HarborGame game;

    public bool IsDisasterActive => activeType != NaturalDisasterType.None;
    public NaturalDisasterType ActiveType => activeType;
    public string ActiveBannerText { get; private set; } = "";
    public float ActiveTimeNormalized { get; private set; }
    public float ExternalWindPullX { get; private set; }
    public int TotalDisastersThisLevel { get; private set; }
    public int CompletedDisasters { get; private set; }

    private struct ScheduledDisaster
    {
        public float triggerZ;
        public NaturalDisasterType type;
        public bool triggered;
    }

    private readonly List<ScheduledDisaster> schedule = new List<ScheduledDisaster>();
    private NaturalDisasterType activeType = NaturalDisasterType.None;
    private float disasterElapsed;
    private float disasterDuration;
    private float hitCooldown;

    // Shared materials
    private Material matFoam;
    private Material matVortex;
    private Material matDarkWater;
    private Material matLightning;
    private Material matWarnYellow;
    private Material matWarnRed;
    private Material matMagma;
    private Material matTsunami;

    // 1. Waterspout Tornado
    private Transform spoutRoot;
    private readonly List<Transform> spoutRings = new List<Transform>();
    private float spoutZ;
    private float spoutX;
    private float spoutDir;

    // 2. Lightning Squall
    private class StrikeZone
    {
        public Transform ring;
        public Transform bolt;
        public float spawnTime;
        public float strikeAt;
        public float clearAt;
        public bool struck;
    }
    private readonly List<StrikeZone> strikes = new List<StrikeZone>();
    private float nextStrikeAt;

    // 3. Rogue Tsunami Wave
    private Transform tsunamiRoot;
    private float tsunamiZ;
    private bool tsunamiHit;

    // 4. Volcanic Hail
    private class FallingMeteor
    {
        public Transform rock;
        public Transform warnRing;
        public Vector3 startPos;
        public Vector3 targetPos;
        public float startTime;
        public float duration;
        public bool impacted;
    }
    private readonly List<FallingMeteor> meteors = new List<FallingMeteor>();
    private float nextMeteorAt;

    // 5. Maelstrom Whirlpool
    private Transform maelstromRoot;
    private readonly List<Transform> maelstromRings = new List<Transform>();
    private float maelstromX;
    private float maelstromZ;

    public void Initialize(HarborGame harborGame)
    {
        game = harborGame;
        CreateMaterials();
        BuildWaterspoutRig();
        BuildTsunamiRig();
        BuildMaelstromRig();
        HideAllVisuals();
    }

    private void CreateMaterials()
    {
        matFoam = BreakwaterMaterials.CreateLitMaterial(new Color(0.88f, 0.97f, 1.0f), 0.35f, 0f);
        matVortex = BreakwaterMaterials.CreateLitMaterial(new Color(0.42f, 0.68f, 0.78f), 0.35f, 0.05f);
        matDarkWater = BreakwaterMaterials.CreateLitMaterial(new Color(0.03f, 0.16f, 0.28f), 0.7f, 0.1f);
        matLightning = BreakwaterMaterials.CreateLitMaterial(new Color(1.0f, 0.96f, 0.45f), 0.9f, 0.2f);
        matWarnYellow = BreakwaterMaterials.CreateLitMaterial(new Color(1.0f, 0.82f, 0.15f), 0.5f, 0f);
        matWarnRed = BreakwaterMaterials.CreateLitMaterial(new Color(1.0f, 0.22f, 0.14f), 0.5f, 0f);
        matMagma = BreakwaterMaterials.CreateLitMaterial(new Color(1.0f, 0.38f, 0.08f), 0.6f, 0.15f);
        matTsunami = BreakwaterMaterials.CreateLitMaterial(new Color(0.05f, 0.38f, 0.62f), 0.75f, 0.1f);
    }

    public void ResetForLevel(LevelData lvl)
    {
        ClearDynamicHazards();
        HideAllVisuals();
        schedule.Clear();

        activeType = NaturalDisasterType.None;
        ActiveBannerText = "";
        ActiveTimeNormalized = 0f;
        ExternalWindPullX = 0f;
        CompletedDisasters = 0;
        hitCooldown = 0f;

        int levelNum = lvl != null ? lvl.levelNumber : 1;
        int count = lvl != null && lvl.disasterCount > 0 ? Mathf.Clamp(lvl.disasterCount, 1, 5) : Mathf.Clamp(levelNum, 1, 5);
        TotalDisastersThisLevel = count;

        float courseLen = lvl != null ? lvl.length : 1480f;

        // Escalating pool of disaster types unlocked across levels 1..5
        NaturalDisasterType[] pool = new[]
        {
            NaturalDisasterType.Waterspout,
            NaturalDisasterType.LightningSquall,
            NaturalDisasterType.RogueTsunami,
            NaturalDisasterType.VolcanicHail,
            NaturalDisasterType.Maelstrom
        };

        // Distribute the 1..5 disasters evenly across 15%..86% of the level length
        for (int i = 0; i < count; i++)
        {
            float frac = count == 1 ? 0.42f : Mathf.Lerp(0.14f, 0.84f, i / (float)(count - 1));
            float z = Mathf.Round(courseLen * frac);
            // Offset choice slightly per level so each level has a distinct signature sequence
            NaturalDisasterType dtype = pool[i % pool.Length];
            if (levelNum == 2 && i == 1) dtype = NaturalDisasterType.LightningSquall;
            else if (levelNum == 3 && i == 2) dtype = NaturalDisasterType.RogueTsunami;
            else if (levelNum == 4 && i == 3) dtype = NaturalDisasterType.VolcanicHail;
            else if (levelNum == 5) dtype = pool[i];

            schedule.Add(new ScheduledDisaster
            {
                triggerZ = z,
                type = dtype,
                triggered = false
            });
        }
    }

    public void StopAll()
    {
        ClearDynamicHazards();
        HideAllVisuals();
        activeType = NaturalDisasterType.None;
        ActiveBannerText = "";
        ActiveTimeNormalized = 0f;
        ExternalWindPullX = 0f;
    }

    public void Tick(float dt, float clock)
    {
        if (game == null || game.Phase != HarborGame.GamePhase.Sailing || game.Hull == null)
        {
            ExternalWindPullX = 0f;
            return;
        }

        if (hitCooldown > 0f) hitCooldown = Mathf.Max(0f, hitCooldown - dt);

        float boatZ = game.Hull.position.z;
        float boatX = game.Hull.position.x;
        float waterY = game.CurrentWaterBaseY;

        // Check if next scheduled disaster should trigger
        if (activeType == NaturalDisasterType.None)
        {
            ExternalWindPullX = 0f;
            for (int i = 0; i < schedule.Count; i++)
            {
                if (!schedule[i].triggered && boatZ >= schedule[i].triggerZ)
                {
                    var item = schedule[i];
                    item.triggered = true;
                    schedule[i] = item;
                    StartDisaster(item.type, boatZ, waterY);
                    break;
                }
            }
            return;
        }

        disasterElapsed += dt;
        ActiveTimeNormalized = 1f - Mathf.Clamp01(disasterElapsed / Mathf.Max(0.1f, disasterDuration));

        switch (activeType)
        {
            case NaturalDisasterType.Waterspout:
                UpdateWaterspout(dt, clock, boatX, boatZ, waterY);
                break;
            case NaturalDisasterType.LightningSquall:
                UpdateLightningSquall(dt, clock, boatX, boatZ, waterY);
                break;
            case NaturalDisasterType.RogueTsunami:
                UpdateTsunami(dt, clock, boatX, boatZ, waterY);
                break;
            case NaturalDisasterType.VolcanicHail:
                UpdateVolcanicHail(dt, clock, boatX, boatZ, waterY);
                break;
            case NaturalDisasterType.Maelstrom:
                UpdateMaelstrom(dt, clock, boatX, boatZ, waterY);
                break;
        }

        if (disasterElapsed >= disasterDuration)
        {
            CompleteActiveDisaster();
        }
    }

    private void StartDisaster(NaturalDisasterType type, float boatZ, float waterY)
    {
        activeType = type;
        disasterElapsed = 0f;
        ExternalWindPullX = 0f;
        ClearDynamicHazards();
        HideAllVisuals();

        game.Audio?.PlayTide(true);
        game.TriggerDisasterWarningFlash(new Color(1f, 0.35f, 0.15f), 0.20f);

        switch (type)
        {
            case NaturalDisasterType.Waterspout:
                disasterDuration = 13f;
                spoutZ = boatZ + 34f;
                spoutX = -4.5f;
                spoutDir = 1f;
                spoutRoot.gameObject.SetActive(true);
                spoutRoot.position = new Vector3(spoutX, waterY, spoutZ);
                ActiveBannerText = "WATERSPOUT TORNADO! Steer clear of the funnel!";
                break;

            case NaturalDisasterType.LightningSquall:
                disasterDuration = 14f;
                nextStrikeAt = 1.4f;
                ActiveBannerText = "LIGHTNING SQUALL! Dodge the glowing strike rings!";
                break;

            case NaturalDisasterType.RogueTsunami:
                disasterDuration = 9.5f;
                tsunamiZ = boatZ + 92f;
                tsunamiHit = false;
                tsunamiRoot.gameObject.SetActive(true);
                tsunamiRoot.position = new Vector3(0f, waterY, tsunamiZ);
                ActiveBannerText = "ROGUE TSUNAMI WAVE! Use HIGH TIDE or JUMP [E]!";
                break;

            case NaturalDisasterType.VolcanicHail:
                disasterDuration = 14f;
                nextMeteorAt = 1.3f;
                ActiveBannerText = "VOLCANIC HAIL! Avoid the red impact zones!";
                break;

            case NaturalDisasterType.Maelstrom:
                disasterDuration = 12f;
                maelstromX = (Random.value < 0.5f ? -1f : 1f) * 2.2f;
                maelstromZ = boatZ + 48f;
                maelstromRoot.gameObject.SetActive(true);
                maelstromRoot.position = new Vector3(maelstromX, waterY + 0.12f, maelstromZ);
                ActiveBannerText = "MAELSTROM WHIRLPOOL! Fight the pull or JUMP!";
                break;
        }
    }

    private void CompleteActiveDisaster()
    {
        NaturalDisasterType finished = activeType;
        activeType = NaturalDisasterType.None;
        ActiveBannerText = "";
        ActiveTimeNormalized = 0f;
        ExternalWindPullX = 0f;
        CompletedDisasters++;
        ClearDynamicHazards();
        HideAllVisuals();
        game.OnDisasterSurvived(finished);
    }

    // --- 1. WATERSPOUT TORNADO ---

    private void BuildWaterspoutRig()
    {
        spoutRoot = new GameObject("Disaster_Waterspout").transform;
        spoutRoot.SetParent(transform, false);
        spoutRings.Clear();

        // Churning foam base ring
        MakePart(spoutRoot, "FoamBase", PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(5.2f, 0.35f, 5.2f), matFoam);

        // 8 stacked expanding spinning vortex tiers rising 18m into the sky
        for (int i = 0; i < 8; i++)
        {
            float t = i / 7f;
            float r = Mathf.Lerp(1.6f, 6.2f, t * t);
            var ring = MakePart(spoutRoot, "FunnelRing_" + i, PrimitiveType.Cylinder,
                new Vector3(0f, 1.4f + i * 2.15f, 0f), new Vector3(r, 1.15f, r),
                i % 2 == 0 ? matVortex : matFoam).transform;
            spoutRings.Add(ring);
        }
    }

    private void UpdateWaterspout(float dt, float clock, float boatX, float boatZ, float waterY)
    {
        // Keep waterspout pacing ahead of the boat while sweeping left <-> right across the channel
        float desiredZ = boatZ + Mathf.Lerp(32f, 6f, disasterElapsed / disasterDuration);
        if (disasterElapsed > disasterDuration * 0.72f)
        {
            // Sweeps past the boat near the end of the storm
            spoutZ -= 3.5f * dt;
        }
        else
        {
            spoutZ = Mathf.Lerp(spoutZ, desiredZ, dt * 1.4f);
        }

        spoutX += spoutDir * 4.4f * dt;
        if (spoutX > 5.8f) { spoutX = 5.8f; spoutDir = -1f; }
        if (spoutX < -5.8f) { spoutX = -5.8f; spoutDir = 1f; }

        spoutRoot.position = new Vector3(spoutX, waterY, spoutZ);

        // Animate twisting vortex rings
        for (int i = 0; i < spoutRings.Count; i++)
        {
            float wobble = Mathf.Sin(clock * 6.5f + i * 0.8f) * (0.25f + i * 0.14f);
            spoutRings[i].localPosition = new Vector3(wobble, 1.4f + i * 2.15f, Mathf.Cos(clock * 5.2f + i) * 0.25f);
            spoutRings[i].Rotate(0f, (260f + i * 35f) * dt, 0f);
        }

        if (Random.value < dt * 10f)
        {
            game.Pool?.SpawnBurst(new Vector3(spoutX, waterY + 0.6f, spoutZ), new Color(0.8f, 0.96f, 1f), 4, 4.5f, 0.25f);
        }

        // Crosswind pull toward the funnel when within 28m
        float dz = Mathf.Abs(spoutZ - boatZ);
        float dx = spoutX - boatX;
        if (dz < 26f)
        {
            ExternalWindPullX = Mathf.Sign(dx) * Mathf.Lerp(2.4f, 0.6f, dz / 26f);
        }
        else
        {
            ExternalWindPullX = 0f;
        }

        // Core impact check
        if (dz < 2.6f && Mathf.Abs(dx) < 2.4f && hitCooldown <= 0f)
        {
            hitCooldown = 2.0f;
            game.ApplyDisasterDamage("Tossed by Waterspout Tornado!", new Vector3(spoutX, waterY + 1f, spoutZ));
        }
    }

    // --- 2. LIGHTNING SQUALL ---

    private void UpdateLightningSquall(float dt, float clock, float boatX, float boatZ, float waterY)
    {
        ExternalWindPullX = Mathf.Sin(clock * 2.2f) * 1.1f;

        if (disasterElapsed >= nextStrikeAt && disasterElapsed < disasterDuration - 2.2f)
        {
            nextStrikeAt = disasterElapsed + 1.85f;
            // Place a telegraphed strike ring ahead of the boat
            float sx = Mathf.Clamp(boatX + Random.Range(-4.5f, 4.5f), -6.5f, 6.5f);
            float sz = boatZ + Random.Range(18f, 30f);
            SpawnLightningZone(sx, sz, waterY);
        }

        for (int i = strikes.Count - 1; i >= 0; i--)
        {
            var s = strikes[i];
            if (s.ring != null)
            {
                var rp = s.ring.position;
                rp.y = waterY + 0.18f;
                s.ring.position = rp;
                float pulse = 1f + Mathf.Sin(clock * 18f) * 0.14f;
                s.ring.localScale = new Vector3(4.6f * pulse, 0.12f, 4.6f * pulse);
            }

            if (!s.struck && disasterElapsed >= s.strikeAt)
            {
                s.struck = true;
                if (s.bolt != null) s.bolt.gameObject.SetActive(true);
                game.Audio?.PlayBomb();
                game.TriggerDisasterWarningFlash(new Color(1f, 0.98f, 0.72f), 0.24f);
                if (s.ring != null)
                {
                    Vector3 sp = s.ring.position;
                    game.Pool?.SpawnBurst(sp + Vector3.up * 0.5f, new Color(1f, 0.95f, 0.4f), 24, 6.5f, 0.30f);
                    if (Mathf.Abs(sp.x - boatX) < 2.6f && Mathf.Abs(sp.z - boatZ) < 2.8f && hitCooldown <= 0f)
                    {
                        hitCooldown = 1.6f;
                        game.ApplyDisasterDamage("Struck by Lightning Bolt!", sp);
                    }
                }
            }

            if (disasterElapsed >= s.clearAt)
            {
                if (s.ring != null) Destroy(s.ring.gameObject);
                if (s.bolt != null) Destroy(s.bolt.gameObject);
                strikes.RemoveAt(i);
            }
        }
    }

    private void SpawnLightningZone(float x, float z, float waterY)
    {
        var ring = MakePart(transform, "LightningWarnRing", PrimitiveType.Cylinder,
            new Vector3(x, waterY + 0.18f, z), new Vector3(4.6f, 0.12f, 4.6f), matWarnYellow).transform;

        var boltRoot = new GameObject("LightningBolt").transform;
        boltRoot.SetParent(transform, false);
        boltRoot.position = new Vector3(x, waterY, z);

        // Jagged 5-segment sky-to-sea bolt
        float bx = 0f;
        for (int s = 0; s < 5; s++)
        {
            float nx = (s % 2 == 0 ? 0.65f : -0.65f);
            MakePart(boltRoot, "Seg_" + s, PrimitiveType.Cube,
                new Vector3((bx + nx) * 0.5f, 2.2f + s * 4.2f, 0f),
                new Vector3(0.55f, 4.6f, 0.55f), matLightning, new Vector3(0f, 0f, (nx - bx) * 10f));
            bx = nx;
        }
        boltRoot.gameObject.SetActive(false);

        strikes.Add(new StrikeZone
        {
            ring = ring,
            bolt = boltRoot,
            spawnTime = disasterElapsed,
            strikeAt = disasterElapsed + 1.55f,
            clearAt = disasterElapsed + 2.05f,
            struck = false
        });
    }

    // --- 3. ROGUE TSUNAMI WAVE ---

    private void BuildTsunamiRig()
    {
        tsunamiRoot = new GameObject("Disaster_Tsunami").transform;
        tsunamiRoot.SetParent(transform, false);

        // Giant curved wall of dark ocean water + foaming white crest spanning the entire channel!
        MakePart(tsunamiRoot, "WaveBody", PrimitiveType.Cube, new Vector3(0f, 1.45f, 0f), new Vector3(22f, 3.2f, 3.4f), matTsunami, new Vector3(-16f, 0f, 0f));
        MakePart(tsunamiRoot, "WaveLip", PrimitiveType.Cylinder, new Vector3(0f, 3.05f, -1.25f), new Vector3(1.55f, 11.2f, 1.55f), matFoam, new Vector3(0f, 0f, 90f));
        MakePart(tsunamiRoot, "WaveFoamBase", PrimitiveType.Cube, new Vector3(0f, 0.25f, -2.1f), new Vector3(22f, 0.65f, 2.2f), matFoam);
    }

    private void UpdateTsunami(float dt, float clock, float boatX, float boatZ, float waterY)
    {
        // Charges rapidly toward the boat down the channel
        tsunamiZ -= 11.5f * dt;
        tsunamiRoot.position = new Vector3(0f, waterY - 0.1f, tsunamiZ);

        if (Random.value < dt * 12f)
        {
            game.Pool?.SpawnBurst(new Vector3(Random.Range(-8f, 8f), waterY + 2.6f, tsunamiZ - 1.5f),
                new Color(0.85f, 0.97f, 1f), 5, 4.2f, 0.28f);
        }

        // Check crossing with player boat
        if (!tsunamiHit && Mathf.Abs(tsunamiZ - boatZ) < 2.2f)
        {
            tsunamiHit = true;
            if (game.IsHighTide || game.IsJumping)
            {
                // Player rode the tsunami on High Tide or jumped cleanly over the crest!
                game.Pool?.SpawnPopup(game.Hull.position + Vector3.up * 3.0f, "TSUNAMI RIDDEN! +2", new Color(0.35f, 0.96f, 1f), 1.15f);
                game.AddBonusCoins(2);
                game.Audio?.PlayCoin(6);
            }
            else if (hitCooldown <= 0f)
            {
                hitCooldown = 2.0f;
                game.ApplyDisasterDamage("Swamped by Rogue Tsunami! (Use High Tide or Jump)", new Vector3(boatX, waterY + 1.5f, tsunamiZ));
            }
        }
    }

    // --- 4. VOLCANIC METEOR HAIL ---

    private void UpdateVolcanicHail(float dt, float clock, float boatX, float boatZ, float waterY)
    {
        if (disasterElapsed >= nextMeteorAt && disasterElapsed < disasterDuration - 2.0f)
        {
            nextMeteorAt = disasterElapsed + 1.45f;
            float mx = Mathf.Clamp(boatX + Random.Range(-5.5f, 5.5f), -6.8f, 6.8f);
            float mz = boatZ + Random.Range(20f, 34f);
            SpawnMeteor(mx, mz, waterY);
        }

        for (int i = meteors.Count - 1; i >= 0; i--)
        {
            var m = meteors[i];
            float t = Mathf.Clamp01((disasterElapsed - m.startTime) / m.duration);
            if (m.warnRing != null)
            {
                var wp = m.warnRing.position;
                wp.y = waterY + 0.16f;
                m.warnRing.position = wp;
                float s = Mathf.Lerp(1.8f, 4.6f, t);
                m.warnRing.localScale = new Vector3(s, 0.12f, s);
            }
            if (m.rock != null)
            {
                Vector3 pos = Vector3.Lerp(m.startPos, new Vector3(m.targetPos.x, waterY, m.targetPos.z), t * t);
                m.rock.position = pos;
                m.rock.Rotate(240f * dt, 310f * dt, 0f);
                if (Random.value < dt * 16f)
                {
                    game.Pool?.SpawnBurst(pos, new Color(1f, 0.45f, 0.12f), 2, 2.0f, 0.22f);
                }
            }

            if (t >= 1f)
            {
                Vector3 hitP = new Vector3(m.targetPos.x, waterY + 0.4f, m.targetPos.z);
                game.Audio?.PlayBomb();
                game.Pool?.SpawnBurst(hitP, new Color(1f, 0.35f, 0.1f), 22, 6.5f, 0.32f);
                if (Mathf.Abs(hitP.x - boatX) < 2.6f && Mathf.Abs(hitP.z - boatZ) < 2.8f && !game.IsJumping && hitCooldown <= 0f)
                {
                    hitCooldown = 1.6f;
                    game.ApplyDisasterDamage("Hit by Volcanic Meteor!", hitP);
                }
                if (m.rock != null) Destroy(m.rock.gameObject);
                if (m.warnRing != null) Destroy(m.warnRing.gameObject);
                meteors.RemoveAt(i);
            }
        }
    }

    private void SpawnMeteor(float x, float z, float waterY)
    {
        var warn = MakePart(transform, "MeteorWarnRing", PrimitiveType.Cylinder,
            new Vector3(x, waterY + 0.16f, z), new Vector3(2.2f, 0.12f, 2.2f), matWarnRed).transform;

        var rock = MakePart(transform, "VolcanicMeteor", PrimitiveType.Sphere,
            new Vector3(x + Random.Range(-8f, 8f), waterY + 26f, z + 10f),
            new Vector3(1.85f, 1.65f, 1.95f), matMagma).transform;

        meteors.Add(new FallingMeteor
        {
            rock = rock,
            warnRing = warn,
            startPos = rock.position,
            targetPos = new Vector3(x, waterY, z),
            startTime = disasterElapsed,
            duration = 1.55f
        });
    }

    // --- 5. MAELSTROM WHIRLPOOL ---

    private void BuildMaelstromRig()
    {
        maelstromRoot = new GameObject("Disaster_Maelstrom").transform;
        maelstromRoot.SetParent(transform, false);
        maelstromRings.Clear();

        // Abyssal dark core + 4 swirling foam rings
        MakePart(maelstromRoot, "AbyssCore", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(4.2f, 0.12f, 4.2f), matDarkWater);
        for (int i = 0; i < 4; i++)
        {
            float r = 5.4f + i * 1.9f;
            var ring = MakePart(maelstromRoot, "SwirlRing_" + i, PrimitiveType.Cylinder,
                new Vector3(0f, 0.08f + i * 0.05f, 0f), new Vector3(r, 0.06f, r),
                i % 2 == 0 ? matFoam : matVortex).transform;
            maelstromRings.Add(ring);
        }
    }

    private void UpdateMaelstrom(float dt, float clock, float boatX, float boatZ, float waterY)
    {
        maelstromRoot.position = new Vector3(maelstromX, waterY + 0.10f, maelstromZ);
        for (int i = 0; i < maelstromRings.Count; i++)
        {
            float pulse = 1f + Mathf.Sin(clock * 5f + i) * 0.06f;
            float r = (5.4f + i * 1.9f) * pulse;
            maelstromRings[i].localScale = new Vector3(r, 0.06f, r);
            maelstromRings[i].Rotate(0f, (180f + i * 50f) * dt, 0f);
        }

        if (Random.value < dt * 10f)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            game.Pool?.SpawnBurst(new Vector3(maelstromX + Mathf.Cos(ang) * 4.2f, waterY + 0.4f, maelstromZ + Mathf.Sin(ang) * 4.2f),
                new Color(0.75f, 0.95f, 1f), 4, 3.2f, 0.22f);
        }

        float dz = Mathf.Abs(maelstromZ - boatZ);
        float dx = maelstromX - boatX;
        if (dz < 24f)
        {
            // Strong suction pull toward the whirlpool core!
            ExternalWindPullX = Mathf.Sign(dx) * Mathf.Lerp(3.6f, 0.8f, dz / 24f);
        }
        else
        {
            ExternalWindPullX = 0f;
        }

        // Core collision unless jumping over it
        if (dz < 3.0f && Mathf.Abs(dx) < 3.0f && !game.IsJumping && hitCooldown <= 0f)
        {
            hitCooldown = 2.0f;
            game.ApplyDisasterDamage("Pulled into Maelstrom Whirlpool!", new Vector3(maelstromX, waterY + 0.5f, maelstromZ));
        }
    }

    // --- Helpers ---

    private void HideAllVisuals()
    {
        if (spoutRoot != null) spoutRoot.gameObject.SetActive(false);
        if (tsunamiRoot != null) tsunamiRoot.gameObject.SetActive(false);
        if (maelstromRoot != null) maelstromRoot.gameObject.SetActive(false);
    }

    private void ClearDynamicHazards()
    {
        for (int i = 0; i < strikes.Count; i++)
        {
            if (strikes[i].ring != null) Destroy(strikes[i].ring.gameObject);
            if (strikes[i].bolt != null) Destroy(strikes[i].bolt.gameObject);
        }
        strikes.Clear();

        for (int i = 0; i < meteors.Count; i++)
        {
            if (meteors[i].rock != null) Destroy(meteors[i].rock.gameObject);
            if (meteors[i].warnRing != null) Destroy(meteors[i].warnRing.gameObject);
        }
        meteors.Clear();
    }

    private static GameObject MakePart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localRotation = Quaternion.Euler(euler);
        var c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }
}
