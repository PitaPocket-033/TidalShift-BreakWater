#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor-only utility that captures real full-screen Game View screenshots (for Store Page, GDD & Technical Report)
/// and a deterministic 24-fps real gameplay trailer sequence with zero Editor UI chrome.
/// </summary>
public class BreakwaterShowcaseCapture : MonoBehaviour
{
    public static bool IsRunning { get; private set; }
    public static string LastStatus { get; private set; } = "Idle";

    private string shotDir;
    private string frameDir;

    public static void StartPortraitScreenshotsOnly(string screenshotDir)
    {
        if (!Application.isPlaying) return;
        var existing = FindAnyObjectByType<BreakwaterShowcaseCapture>();
        if (existing != null) Destroy(existing.gameObject);

        var go = new GameObject("BreakwaterShowcaseCapture");
        DontDestroyOnLoad(go);
        var cap = go.AddComponent<BreakwaterShowcaseCapture>();
        cap.shotDir = screenshotDir;
        cap.StartCoroutine(cap.RunPortraitShotsRoutine());
    }

    private IEnumerator RunPortraitShotsRoutine()
    {
        IsRunning = true;
        Application.runInBackground = true;
        Directory.CreateDirectory(shotDir);

        float wait = 0f;
        while ((HarborGame.Instance == null || HarborGame.Instance.Phase == HarborGame.GamePhase.Splash) && wait < 6f)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }
        yield return new WaitForSecondsRealtime(1.5f);

        var g = HarborGame.Instance;
        var origUnlocked = g.Save.unlockedLevel;
        g.Save.unlockedLevel = 10;

        // Shot 1 (Store & GDD): Main Menu + Live Marine REST Forecast
        g.OpenMenu();
        yield return WaitFrames(5);
        yield return CapturePng(Path.Combine(shotDir, "01_main_menu_online.png"));

        // Shot 2 (GDD/Tech): 10-Level Scrollable Crossing Select
        g.OpenLevelSelect();
        yield return WaitFrames(5);
        yield return CapturePng(Path.Combine(shotDir, "02_level_select_10.png"));

        // Shot 3 (Store & GDD): Shipyard Upgrades & Vessel Evolution
        g.OpenShop();
        yield return WaitFrames(5);
        yield return CapturePng(Path.Combine(shotDir, "03_shipyard_shop.png"));

        // Shot 4 (GDD/Tech): Credits & Asset Licenses Screen
        g.OpenCredits();
        yield return WaitFrames(5);
        yield return CapturePng(Path.Combine(shotDir, "04_credits_screen.png"));

        // Shot 5 (Store Shot 2): Active Gameplay — Easy vs Hard Split-Path Fork + Full Sharp HUD
        var pullField = typeof(HarborGame).GetField("pull", BindingFlags.NonPublic | BindingFlags.Instance);
        var launchMethod = typeof(HarborGame).GetMethod("Launch", BindingFlags.NonPublic | BindingFlags.Instance);
        var jumpProp = typeof(HarborGame).GetProperty("JumpCharges");
        var bombProp = typeof(HarborGame).GetProperty("BombCharges");
        var invProp = typeof(HarborGame).GetProperty("HasInvulnBuff");
        var hullProp = typeof(HarborGame).GetProperty("RunHull");

        g.StartLevel(0);
        yield return WaitFrames(3);
        pullField.SetValue(g, 0.25f);
        launchMethod.Invoke(g, null);
        hullProp.SetValue(g, 9);
        jumpProp.SetValue(g, 4);
        bombProp.SetValue(g, 3);
        g.Hull.position = new Vector3(0f, g.CurrentWaterBaseY + 0.35f, 70f);
        yield return WaitFrames(18);
        yield return CapturePng(Path.Combine(shotDir, "store_shot2_splitpath.png"));

        // Shot 6 (Store Shot 3): Airborne Jump + Orbiting 3D Invulnerability Shields + Buff Button!
        invProp.SetValue(g, true);
        g.TriggerInvulnBuff();
        g.TriggerJump();
        yield return WaitFrames(10);
        yield return CapturePng(Path.Combine(shotDir, "store_shot3_invuln_action.png"));

        // Shot 7 (Store Shot 4): Level 8 Volcanic Caldera Run + Tidal Shift High Tide + Speed Boost!
        g.StartLevel(7);
        yield return WaitFrames(3);
        pullField.SetValue(g, 0.25f);
        launchMethod.Invoke(g, null);
        hullProp.SetValue(g, 9);
        jumpProp.SetValue(g, 3);
        bombProp.SetValue(g, 4);
        invProp.SetValue(g, true);
        g.Hull.position = new Vector3(0f, g.CurrentWaterBaseY + 0.35f, 120f);
        g.TriggerShift();
        yield return WaitFrames(24);
        yield return CapturePng(Path.Combine(shotDir, "store_shot4_storm_disaster.png"));

        g.Save.unlockedLevel = origUnlocked;
        g.OpenMenu();
        LastStatus = "DONE: Portrait 1080x1920 screenshots captured!";
        Debug.Log("[ShowcaseCapture] " + LastStatus);
        IsRunning = false;
    }

    public static void StartFullCapture(string screenshotDir, string trailerFrameDir)
    {
        if (!Application.isPlaying)
        {
            Debug.LogError("[ShowcaseCapture] Must be in Play Mode to capture.");
            return;
        }
        var existing = FindAnyObjectByType<BreakwaterShowcaseCapture>();
        if (existing != null) Destroy(existing.gameObject);

        var go = new GameObject("BreakwaterShowcaseCapture");
        DontDestroyOnLoad(go);
        var cap = go.AddComponent<BreakwaterShowcaseCapture>();
        cap.shotDir = screenshotDir;
        cap.frameDir = trailerFrameDir;
        cap.StartCoroutine(cap.RunCaptureRoutine());
    }

    private IEnumerator RunCaptureRoutine()
    {
        IsRunning = true;
        LastStatus = "Preparing directories";
        Directory.CreateDirectory(shotDir);
        Directory.CreateDirectory(frameDir);

        // Clean previous frames
        foreach (var f in Directory.GetFiles(frameDir, "frame_*.png"))
        {
            File.Delete(f);
        }

        // Wait for HarborGame to finish splash & reach Menu
        float wait = 0f;
        while ((HarborGame.Instance == null || HarborGame.Instance.Phase == HarborGame.GamePhase.Splash) && wait < 6f)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }

        var g = HarborGame.Instance;
        if (g == null)
        {
            LastStatus = "ERROR: HarborGame.Instance null";
            IsRunning = false;
            yield break;
        }

        // Give live REST API 1.2s to populate
        yield return new WaitForSecondsRealtime(1.2f);

        // Give player enough coins & unlocked levels temporarily in memory (without permanently breaking save) for showcase
        var origUnlocked = g.Save.unlockedLevel;
        g.Save.unlockedLevel = 10;

        // 1. Capture Main Menu (with Live Marine REST Forecast)
        LastStatus = "Capturing Menu";
        g.OpenMenu();
        yield return WaitFrames(4);
        yield return CapturePng(Path.Combine(shotDir, "01_main_menu_online.png"));

        // 2. Capture 10-Level Scrollable Level Select
        LastStatus = "Capturing Level Select";
        g.OpenLevelSelect();
        yield return WaitFrames(4);
        yield return CapturePng(Path.Combine(shotDir, "02_level_select_10.png"));

        // 3. Capture Shipyard Shop (with Vessel Evolution)
        LastStatus = "Capturing Shipyard";
        g.OpenShop();
        yield return WaitFrames(4);
        yield return CapturePng(Path.Combine(shotDir, "03_shipyard_shop.png"));

        // 4. Capture Credits Screen
        LastStatus = "Capturing Credits";
        g.OpenCredits();
        yield return WaitFrames(4);
        yield return CapturePng(Path.Combine(shotDir, "04_credits_screen.png"));

        // 5. Record 36 seconds (864 frames @ 24 fps) of PURE REAL GAMEPLAY + capture action screenshots mid-run!
        LastStatus = "Recording Gameplay Trailer";
        Time.captureFramerate = 24;
        int frameIdx = 0;

        // --- ACT 1 (Level 1: Harbor Mouth, ~14s = 336 frames): Launch, Speed Pad, Hard Path Jump+Bomb -> Invuln Buff! ---
        g.StartLevel(0);
        yield return WaitFrames(2);
        // Show 1.2s of slingshot pull-back at dock then launch!
        var pullField = typeof(HarborGame).GetField("pull", BindingFlags.NonPublic | BindingFlags.Instance);
        var dragField = typeof(HarborGame).GetField("dragging", BindingFlags.NonPublic | BindingFlags.Instance);
        var launchMethod = typeof(HarborGame).GetMethod("Launch", BindingFlags.NonPublic | BindingFlags.Instance);
        var jumpChargesProp = typeof(HarborGame).GetProperty("JumpCharges");
        var bombChargesProp = typeof(HarborGame).GetProperty("BombCharges");
        var hasInvulnProp = typeof(HarborGame).GetProperty("HasInvulnBuff");
        var runHullProp = typeof(HarborGame).GetProperty("RunHull");

        dragField.SetValue(g, true);
        for (int i = 0; i < 24; i++)
        {
            pullField.SetValue(g, Mathf.Lerp(0.02f, 0.25f, i / 23f));
            yield return CaptureTrailerFrame(frameIdx++);
        }
        launchMethod.Invoke(g, null);

        // Give plenty of hull & items for smooth showcase gameplay
        runHullProp.SetValue(g, 9);
        jumpChargesProp.SetValue(g, 5);
        bombChargesProp.SetValue(g, 5);

        bool capturedSplitShot = false;
        bool capturedInvulnShot = false;
        bool triggeredHardJump = false;
        bool triggeredHardBomb = false;
        bool triggeredInvuln = false;
        bool triggeredTide1 = false;

        for (int f = 0; f < 360; f++)
        {
            if (g.Phase != HarborGame.GamePhase.Sailing) break;
            float z = g.Hull.position.z;

            // Smart auto-pilot steering toward Hard Path (+4.6) at first fork (z=98..190) then center
            float targetX = (z >= 82f && z <= 185f) ? 4.6f : 0f;
            float dx = targetX - g.Hull.position.x;
            g.SetTouchSteer(Mathf.Clamp(dx * 0.85f, -1f, 1f));

            // Capture Store Screenshot 2: Approaching Easy vs Hard Split-Path Fork!
            if (!capturedSplitShot && z >= 76f)
            {
                capturedSplitShot = true;
                yield return CapturePng(Path.Combine(shotDir, "store_shot2_splitpath.png"));
            }

            // Vault HalfLog on Hard Path (z ~ 124)
            if (!triggeredHardJump && z >= 114f)
            {
                triggeredHardJump = true;
                g.TriggerJump();
            }

            // Jump + Bomb the BuffRock on Hard Path (z ~ 148)
            if (!triggeredHardBomb && z >= 131f)
            {
                triggeredHardBomb = true;
                if (!g.IsJumping) g.TriggerJump();
                g.TriggerBomb();
            }

            // Activate Invulnerability Shield as soon as unlocked (or at z >= 152)
            if (!triggeredInvuln && (g.HasInvulnBuff || z >= 158f))
            {
                triggeredInvuln = true;
                if (!g.HasInvulnBuff) hasInvulnProp.SetValue(g, true);
                g.TriggerInvulnBuff();
            }

            // Capture Store Screenshot 3: Orbiting 3D Invulnerability Shields + High-Speed Action!
            if (!capturedInvulnShot && g.IsInvulnerable && z >= 166f)
            {
                capturedInvulnShot = true;
                yield return CapturePng(Path.Combine(shotDir, "store_shot3_invuln_action.png"));
            }

            // Demonstrate Tidal Shift rising water over Reef
            if (!triggeredTide1 && z >= 200f && g.IsTideReady)
            {
                triggeredTide1 = true;
                g.TriggerShift();
            }

            yield return CaptureTrailerFrame(frameIdx++);
        }

        // --- ACT 2 (Level 3: Storm Gate, ~11s = 264 frames): Natural Disaster + Tidal Shift + Rival Patrol Skiff! ---
        g.StartLevel(2);
        yield return WaitFrames(2);
        pullField.SetValue(g, 0.25f);
        launchMethod.Invoke(g, null);
        runHullProp.SetValue(g, 9);
        jumpChargesProp.SetValue(g, 5);
        bombChargesProp.SetValue(g, 5);

        // Teleport near first Rival Patrol Skiff & trigger dramatic wave/tornado disaster!
        g.Hull.position = new Vector3(0f, g.CurrentWaterBaseY + 0.35f, 255f);
        bool shotDisaster = false;
        bool shiftedStormTide = false;
        bool bombedPatrol = false;

        for (int f = 0; f < 264; f++)
        {
            if (g.Phase != HarborGame.GamePhase.Sailing) break;
            float z = g.Hull.position.z;
            g.SetTouchSteer(Mathf.Sin(f * 0.05f) * 0.55f);

            if (!shiftedStormTide && f == 55 && g.IsTideReady)
            {
                shiftedStormTide = true;
                g.TriggerShift();
            }
            if (f == 105)
            {
                g.TriggerJump();
            }
            if (!bombedPatrol && f >= 120 && f % 25 == 0)
            {
                g.TriggerBomb();
            }
            if (!shotDisaster && f == 95)
            {
                shotDisaster = true;
                yield return CapturePng(Path.Combine(shotDir, "store_shot4_storm_disaster.png"));
            }

            yield return CaptureTrailerFrame(frameIdx++);
        }

        // --- ACT 3 (Level 8: Caldera Run / Volcanic Crossing, ~9s = 216 frames): Intense volcanic biome finale! ---
        g.StartLevel(7);
        yield return WaitFrames(2);
        pullField.SetValue(g, 0.25f);
        launchMethod.Invoke(g, null);
        runHullProp.SetValue(g, 9);
        jumpChargesProp.SetValue(g, 5);
        bombChargesProp.SetValue(g, 5);
        hasInvulnProp.SetValue(g, true);
        g.TriggerInvulnBuff();

        for (int f = 0; f < 216; f++)
        {
            if (g.Phase != HarborGame.GamePhase.Sailing) break;
            g.SetTouchSteer(Mathf.Sin(f * 0.06f) * 0.65f);
            if (f == 45) g.TriggerJump();
            if (f == 90 && g.IsTideReady) g.TriggerShift();
            if (f == 135) g.TriggerBomb();
            if (f == 170) g.TriggerJump();
            yield return CaptureTrailerFrame(frameIdx++);
        }

        g.SetTouchSteer(0f);
        Time.captureFramerate = 0;
        g.Save.unlockedLevel = origUnlocked;
        g.OpenMenu();

        LastStatus = $"DONE: Captured {frameIdx} trailer frames + screenshots";
        Debug.Log($"[ShowcaseCapture] {LastStatus}");
        IsRunning = false;
    }

    private IEnumerator WaitFrames(int count)
    {
        for (int i = 0; i < count; i++) yield return new WaitForEndOfFrame();
    }

    private IEnumerator CapturePng(string path)
    {
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        if (tex != null)
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
        }
    }

    private IEnumerator CaptureTrailerFrame(int idx)
    {
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        if (tex != null)
        {
            string p = Path.Combine(frameDir, $"frame_{idx:0000}.png");
            File.WriteAllBytes(p, tex.EncodeToPNG());
            Destroy(tex);
        }
    }
}
#endif
