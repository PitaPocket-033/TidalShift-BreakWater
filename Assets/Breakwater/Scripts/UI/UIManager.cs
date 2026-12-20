// Ahmed Sajeel - 241976
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Pointer-hold helper for touch steering buttons on the Gameplay HUD.
/// </summary>
public class HoldSteerButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public float direction;
    public HarborGame game;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (game != null) game.SetTouchSteer(direction);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (game != null) game.SetTouchSteer(0f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (game != null) game.SetTouchSteer(0f);
    }
}

/// <summary>
/// Tactile candy-arcade button press squish/bounce for sharp 2.5D bevel buttons.
/// </summary>
public class SharpButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private Vector3 targetScale = Vector3.one;

    public void OnPointerDown(PointerEventData eventData) => targetScale = new Vector3(0.95f, 0.92f, 1f);
    public void OnPointerUp(PointerEventData eventData) => targetScale = Vector3.one;
    public void OnPointerExit(PointerEventData eventData) => targetScale = Vector3.one;

    private void OnEnable()
    {
        targetScale = Vector3.one;
        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        if ((transform.localScale - targetScale).sqrMagnitude > 0.00001f)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * 22f);
        }
    }
}

/// <summary>
/// Builds and manages the full Canvas + TextMeshPro UI flow (1080x1920 portrait ScaleWithScreenSize)
/// in a vibrant "Sharp Glossy Candy-Arcade" style:
/// - Plump glossy top specular highlights, chunky extruded 3D bottom bevels, bright rim strokes, and bold outlined text
/// - Distinguished by razor-sharp 45-degree chamfered octagonal corners & diamond accents instead of soft circles/pills
/// - Consistent Top Currency Bar & 4-Tab Pop-Up Bottom Navigation Dock across Menu, Levels, Shop, and Settings.
/// </summary>
public class UIManager : MonoBehaviour
{
    private HarborGame game;
    private Canvas canvas;
    private Image flashOverlay;
    private float flashAlpha;
    private Color flashColor;

    // Panels
    private GameObject splashPanel;
    private GameObject menuPanel;
    private GameObject levelSelectPanel;
    private GameObject shopPanel;
    private GameObject settingsPanel;
    private GameObject creditsPanel;
    private GameObject hudPanel;
    private GameObject pausePanel;
    private GameObject resultPanel;
    private GameObject mockAdPanel;

    // Online Daily Tide Forecast (Main Menu)
    private TMP_Text onlineStatusBadgeTxt;
    private Image onlineStatusBadgeBg;
    private TMP_Text onlineForecastTxt;

    // Shared Chrome (Top Currency Bar + Bottom 4-Tab Nav Dock across Menu/Levels/Shop/Settings)
    private GameObject sharedTopChrome;
    private TMP_Text topCoinsTxt;
    private TMP_Text topStarsTxt;
    private TMP_Text topVesselTxt;
    private GameObject sharedBottomDock;
    private Button navHomeBtn, navLevelsBtn, navShopBtn, navSettingsBtn;
    private RectTransform navHomeRt, navLevelsRt, navShopRt, navSettingsRt;

    private HarborGame.GamePhase settingsReturnPhase = HarborGame.GamePhase.Menu;

    // Splash
    private Image splashFill;
    private float splashTimer;
    private const float SplashDuration = 1.35f;

    // Level Select
    private class LevelCardRefs
    {
        public TMP_Text titleTxt;
        public TMP_Text metaTxt;
        public TMP_Text starsTxt;
        public TMP_Text btnTxt;
        public Button playBtn;
        public Image cardBg;
    }
    private readonly List<LevelCardRefs> levelCards = new List<LevelCardRefs>();

    // Shop
    private TMP_Text shopEvolutionTxt;
    private Image shopEvolutionFill;
    private Button iapCoins100Btn, iapCoins500Btn, iapRemoveAdsBtn, shopWatchAdBtn;
    private TMP_Text iapCoins100Txt, iapCoins500Txt, iapRemoveAdsTxt, shopWatchAdTxt;
    private Button settingsPrivacyBtn;
    private class ShopCardRefs
    {
        public UpgradeData data;
        public TMP_Text nameTxt;
        public TMP_Text descTxt;
        public TMP_Text levelTxt;
        public TMP_Text costTxt;
        public Button buyBtn;
    }
    private readonly List<ShopCardRefs> shopCards = new List<ShopCardRefs>();

    // Settings
    private Slider masterSlider, musicSlider, sfxSlider;
    private TMP_Text masterValTxt, musicValTxt, sfxValTxt;
    private TMP_Text resetBtnTxt;
    private bool confirmReset;

    // HUD
    private TMP_Text hudLevelTxt, hudTimeTxt, hudDistTxt, hudSpeedTxt, hudCoinsTxt, hudTideTxt, hudHullTxt, hudCueTxt;
    private Image hudProgressFill;
    private GameObject hudDisasterBox;
    private TMP_Text hudDisasterTxt;
    private Image hudDisasterFill;
    private GameObject hudDockBox;
    private TMP_Text hudPowerTxt;
    private Image hudPowerFill;
    private GameObject hudSailingControls;
    private TMP_Text hudShiftBtnTxt, hudJumpBtnTxt, hudBombBtnTxt, hudBuffBtnTxt;
    private Button hudShiftBtn, hudJumpBtn, hudBombBtn, hudBuffBtn;
    private Image hudShiftCooldownFill, hudJumpFill, hudBombFill, hudBuffFill;

    // Result
    private TMP_Text resultHeaderTxt, resultReasonTxt, resultStarsTxt, resultStatsTxt, resultRecordTxt, resultAdBtnTxt;
    private Button resultAdBtn, resultNextBtn;
    private Image resultBannerBg;

    // Mock Ad
    private TMP_Text mockAdTimerTxt;
    private Image mockAdFill;
    private float mockAdRemaining;
    private const float MockAdDuration = 3.0f;

    // Vibrant Candy-Arcade Indigo / Gold / Emerald / Cyan / Magenta Palette
    private static readonly Color ColBackdrop = new Color(0.05f, 0.06f, 0.22f, 0.94f);
    private static readonly Color ColDeepIndigo = new Color(0.07f, 0.08f, 0.28f, 0.96f);
    private static readonly Color ColPanelViolet = new Color(0.14f, 0.12f, 0.42f, 0.96f);
    private static readonly Color ColCardPurple = new Color(0.24f, 0.16f, 0.56f, 0.97f);
    private static readonly Color ColCardBlue = new Color(0.10f, 0.26f, 0.54f, 0.97f);
    private static readonly Color ColRecess = new Color(0.04f, 0.05f, 0.16f, 0.96f);
    private static readonly Color ColGold = new Color(1.00f, 0.76f, 0.10f, 1f);
    private static readonly Color ColEmerald = new Color(0.16f, 0.84f, 0.34f, 1f);
    private static readonly Color ColCyan = new Color(0.08f, 0.74f, 0.96f, 1f);
    private static readonly Color ColMagenta = new Color(0.78f, 0.20f, 0.88f, 1f);
    private static readonly Color ColCoral = new Color(0.96f, 0.26f, 0.24f, 1f);
    private static readonly Color ColOrange = new Color(0.98f, 0.46f, 0.10f, 1f);
    private static readonly Color ColNavIdle = new Color(0.16f, 0.20f, 0.46f, 1f);
    private static readonly Color ColMuted = new Color(0.78f, 0.86f, 1.00f, 1f);
    private static readonly Color ColDarkInk = new Color(0.14f, 0.07f, 0.02f, 1f);

    // Sharp Chamfered 9-Sliced Glossy Sprites
    private Sprite whiteSprite;
    private Sprite sharpCardSprite;
    private Sprite sharpButtonSprite;
    private Sprite sharpBarSprite;
    private Sprite sharpDiamondSprite;
    private Sprite iconShieldSprite;
    private Sprite iconBombSprite;
    private Sprite iconJumpSprite;

    public void Initialize(HarborGame harborGame)
    {
        game = harborGame;
        LoadOrBuildSprites();
        EnsureEventSystem();
        CreateCanvas();

        BuildSplashPanel();
        BuildMainMenuPanel();
        BuildLevelSelectPanel();
        BuildShopPanel();
        BuildSettingsPanel();
        BuildCreditsPanel();
        BuildSharedChrome();
        BuildGameplayHudPanel();
        BuildPausePanel();
        BuildResultPanel();
        BuildMockAdPanel();
        BuildFlashOverlay();

        game.OnPhaseChanged += HandlePhaseChanged;
        game.OnRunDataUpdated += RefreshVisiblePanels;
        game.OnScreenFlash += TriggerFlash;
        if (game.OnlineTide != null) game.OnlineTide.OnForecastUpdated += RefreshOnlineBanner;

        HandlePhaseChanged(game.Phase);
    }

    private void OnDestroy()
    {
        if (game != null)
        {
            game.OnPhaseChanged -= HandlePhaseChanged;
            game.OnRunDataUpdated -= RefreshVisiblePanels;
            game.OnScreenFlash -= TriggerFlash;
            if (game.OnlineTide != null) game.OnlineTide.OnForecastUpdated -= RefreshOnlineBanner;
        }
    }

    private void LoadOrBuildSprites()
    {
        whiteSprite = CreateWhiteSprite();
        var theme = BreakwaterAssetTheme.Load();

        // Sharp 45-degree chamfered octagonal glossy candy-arcade sprites
        sharpCardSprite = (theme != null && theme.cardSprite != null)
            ? theme.cardSprite
            : CreateSharpGlossySprite(96, 96, chamfer: 18, bevelBottom: 9, borderWidth: 3, strongGloss: false);

        sharpButtonSprite = (theme != null && theme.buttonSprite != null)
            ? theme.buttonSprite
            : CreateSharpGlossySprite(96, 96, chamfer: 14, bevelBottom: 13, borderWidth: 3, strongGloss: true);

        sharpBarSprite = (theme != null && theme.progressFillSprite != null)
            ? theme.progressFillSprite
            : CreateSharpGlossySprite(64, 40, chamfer: 8, bevelBottom: 4, borderWidth: 2, strongGloss: true);

        sharpDiamondSprite = CreateDiamondSprite(56);
        iconShieldSprite = CreateSharpShieldIcon(64);
        iconBombSprite = CreateSharpBombIcon(64);
        iconJumpSprite = CreateSharpJumpIcon(64);
    }

    private static Sprite CreateSharpShieldIcon(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        var px = new Color[s * s];
        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            float ny = (y - c) / c; // -1 bottom .. +1 top
            for (int x = 0; x < s; x++)
            {
                float nx = Mathf.Abs(x - c) / c;
                // Sharp heraldic shield silhouette: angled roof, straight upper sides, crisp V-point base
                float maxW = ny > 0.1f ? 0.78f : Mathf.Lerp(0.0f, 0.78f, (ny + 0.88f) / 0.98f);
                float maxY = 0.86f - nx * 0.22f;
                bool inside = ny >= -0.88f && ny <= maxY && nx <= maxW;
                if (!inside) { px[y * s + x] = Color.clear; continue; }
                bool border = (maxW - nx) < 0.12f || (maxY - ny) < 0.12f;
                bool cross = nx < 0.12f || (ny > -0.10f && ny < 0.16f && nx < 0.45f);
                if (border) px[y * s + x] = new Color(1f, 0.84f, 0.18f, 1f);
                else if (cross) px[y * s + x] = Color.white;
                else px[y * s + x] = new Color(0.28f, 0.88f, 1f, 1f);
            }
        }
        tex.SetPixels(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    private static Sprite CreateSharpBombIcon(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        var px = new Color[s * s];
        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            float ny = (y - c) / c;
            for (int x = 0; x < s; x++)
            {
                float nx = (x - c) / c;
                // Sharp faceted octagonal bomb body + fuse cap + glowing spark star
                float ax = Mathf.Abs(nx);
                float ay = Mathf.Abs(ny + 0.16f);
                bool body = Mathf.Max(Mathf.Max(ax, ay), (ax + ay) * 0.72f) < 0.58f;
                bool cap = ax < 0.22f && ny > 0.34f && ny < 0.56f;
                bool spark = (Mathf.Abs(nx - 0.28f) + Mathf.Abs(ny - 0.72f)) < 0.24f;
                if (spark) px[y * s + x] = new Color(1f, 0.90f, 0.18f, 1f);
                else if (cap) px[y * s + x] = new Color(0.72f, 0.76f, 0.84f, 1f);
                else if (body)
                {
                    bool sheen = nx < -0.12f && ny > -0.05f;
                    px[y * s + x] = sheen ? new Color(0.45f, 0.48f, 0.58f, 1f) : new Color(0.14f, 0.16f, 0.24f, 1f);
                }
                else px[y * s + x] = Color.clear;
            }
        }
        tex.SetPixels(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    private static Sprite CreateSharpJumpIcon(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        var px = new Color[s * s];
        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            float ny = (y - c) / c;
            for (int x = 0; x < s; x++)
            {
                float nx = Mathf.Abs(x - c) / c;
                // Crisp sharp double upward chevron arrow
                bool topHead = ny > 0.05f && ny < 0.84f && nx < (0.84f - ny) * 0.95f && nx > (0.50f - ny) * 0.95f;
                bool botHead = ny > -0.68f && ny < 0.12f && nx < (0.12f - ny) * 0.95f && nx > (-0.22f - ny) * 0.95f;
                px[y * s + x] = (topHead || botHead) ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    private static Sprite CreateWhiteSprite()
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
    }

    /// <summary>
    /// Generates a razor-sharp 45-degree chamfered octagonal 9-sliced sprite combining:
    /// - Crisp angular chamfered silhouette (zero soft round pill curves)
    /// - Chunky 3D extruded lower bevel lip (tactile candy-arcade depth)
    /// - Bright glossy upper specular sheen band (bubbly juicy finish)
    /// - Crisp bright inner rim highlight & dark outer border for maximum arcade pop.
    /// </summary>
    private static Sprite CreateSharpGlossySprite(int w, int h, int chamfer, int bevelBottom, int borderWidth, bool strongGloss)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        var pixels = new Color[w * h];
        float c = chamfer;

        for (int y = 0; y < h; y++)
        {
            float vNorm = y / (float)(h - 1); // 0 = bottom, 1 = top
            for (int x = 0; x < w; x++)
            {
                // Exact Manhattan distance to the 4 sharp 45-degree corner cuts
                float dL = x;
                float dR = (w - 1) - x;
                float dB = y;
                float dT = (h - 1) - y;

                float cornerCut = Mathf.Min(
                    Mathf.Min(dL + dB, dR + dB),
                    Mathf.Min(dL + dT, dR + dT)
                );

                // Signed distance inside the sharp chamfered octagon (positive inside)
                float edgeDist = Mathf.Min(Mathf.Min(dL, dR), Mathf.Min(dB, dT));
                float diagDist = (cornerCut - c) * 0.7071f;
                float sdf = Mathf.Min(edgeDist, diagDist);

                float alpha = Mathf.Clamp01(sdf + 0.65f);
                if (alpha <= 0.001f)
                {
                    pixels[y * w + x] = new Color(0f, 0f, 0f, 0f);
                    continue;
                }

                // Base juicy vertical gradient (calibrated so top specular gloss pops dramatically!)
                float shade = Mathf.Lerp(0.72f, 0.87f, vNorm);

                // Chunky extruded 3D bottom lip (classic bubbly-arcade pushable depth, razor-sharp cut!)
                if (y < bevelBottom)
                {
                    shade = Mathf.Lerp(0.42f, 0.56f, y / (float)Mathf.Max(1, bevelBottom));
                }
                else if (y == bevelBottom || y == bevelBottom + 1)
                {
                    // Sharp horizontal bevel crease highlight
                    shade = 0.96f;
                }

                // Glossy upper candy-arcade specular shine band (sharp crisp horizontal band!)
                if (strongGloss && y > bevelBottom + 2 && vNorm > 0.58f && vNorm < 0.91f && sdf > borderWidth + 2f)
                {
                    shade = Mathf.Lerp(0.92f, 1.0f, (vNorm - 0.58f) / 0.33f);
                }
                else if (!strongGloss && vNorm > 0.76f && sdf > borderWidth + 2f)
                {
                    shade = 0.95f;
                }

                // Crisp dark outer arcade stroke + bright inner facet rim
                if (sdf < borderWidth)
                {
                    shade = 0.22f;
                }
                else if (sdf < borderWidth + 2.6f && y >= bevelBottom)
                {
                    shade = 1.0f;
                }

                pixels[y * w + x] = new Color(shade, shade, shade, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        int pad = chamfer + 4;
        int padBottom = Mathf.Max(pad, bevelBottom + 4);
        Vector4 border = new Vector4(pad, padBottom, pad, pad);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    private static Sprite CreateDiamondSprite(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Abs(x - half) + Mathf.Abs(y - half);
                float sdf = half - 1.5f - d;
                float a = Mathf.Clamp01(sdf + 0.6f);
                if (a <= 0.001f) { pixels[y * size + x] = Color.clear; continue; }

                float shade = y > half ? 1.0f : 0.72f;
                if (sdf < 3.0f) shade *= 0.42f;
                else if (sdf < 5.5f && y > half) shade = 1.0f;
                pixels[y * size + x] = new Color(shade, shade, shade, a);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    private void CreateCanvas()
    {
        var go = new GameObject("BreakwaterCanvas");
        go.transform.SetParent(transform, false);
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();
    }

    // --- Shared Top Currency Bar & Bottom 4-Tab Arcade Nav Dock (Inspired by reference, rendered SHARP!) ---

    private void BuildSharedChrome()
    {
        // Top Currency & Vessel Header Bar
        sharedTopChrome = new GameObject("SharedTopChrome");
        sharedTopChrome.transform.SetParent(canvas.transform, false);
        var topRt = sharedTopChrome.AddComponent<RectTransform>();
        topRt.anchorMin = Vector2.zero;
        topRt.anchorMax = Vector2.one;
        topRt.offsetMin = Vector2.zero;
        topRt.offsetMax = Vector2.zero;

        var barBg = CreateCard(sharedTopChrome.transform, "TopCurrencyBar", new Vector2(1010f, 126f), new Vector2(0f, 868f), ColDeepIndigo);

        // Left: Coins counter + bright emerald "+" button (jumps to Shop!)
        var coinSlot = CreateSharpBox(barBg.transform, "CoinSlot", new Vector2(325f, 74f), new Vector2(-315f, 0f), ColRecess);
        topCoinsTxt = CreateArcadeText(coinSlot.transform, "0", 30, FontStyles.Bold, ColGold, new Vector2(-28f, 2f), new Vector2(210f, 54f), TextAlignmentOptions.Center);
        var plusBtn = CreateButton(coinSlot.transform, "+", new Vector2(68f, 68f), new Vector2(126f, 0f), ColEmerald, () => game.OpenShop(), 36, Color.white);
        plusBtn.name = "Btn_AddCoins";

        // Center: Sharp Vessel Crest (breaks the top bar slightly for focal pop!)
        var crest = CreateCard(barBg.transform, "VesselCrest", new Vector2(300f, 108f), new Vector2(0f, -6f), ColCardPurple);
        CreateSharpBox(crest.transform, "CrestTopGloss", new Vector2(246f, 14f), new Vector2(0f, 34f), new Color(1f, 1f, 1f, 0.24f), sharpBar: true);
        CreateArcadeText(crest.transform, "VESSEL", 17, FontStyles.Bold, ColCyan, new Vector2(0f, 24f), new Vector2(260f, 26f));
        topVesselTxt = CreateArcadeText(crest.transform, "TIMBER RAFT", 23, FontStyles.Bold, Color.white, new Vector2(0f, -10f), new Vector2(270f, 44f));

        // Right: Stars counter
        var starSlot = CreateSharpBox(barBg.transform, "StarSlot", new Vector2(315f, 74f), new Vector2(320f, 0f), ColRecess);
        topStarsTxt = CreateArcadeText(starSlot.transform, "STARS 0/15", 26, FontStyles.Bold, ColGold, new Vector2(0f, 2f), new Vector2(285f, 54f));

        // Bottom 4-Tab Arcade Navigation Dock (Active tab pops upward in bright Gold!)
        sharedBottomDock = new GameObject("SharedBottomDock");
        sharedBottomDock.transform.SetParent(canvas.transform, false);
        var dockRt = sharedBottomDock.AddComponent<RectTransform>();
        dockRt.anchorMin = Vector2.zero;
        dockRt.anchorMax = Vector2.one;
        dockRt.offsetMin = Vector2.zero;
        dockRt.offsetMax = Vector2.zero;

        var dockBg = CreateCard(sharedBottomDock.transform, "NavDockBar", new Vector2(1020f, 148f), new Vector2(0f, -860f), ColDeepIndigo);

        navHomeBtn = CreateButton(dockBg.transform, "HOME", new Vector2(226f, 104f), new Vector2(-366f, 4f), ColNavIdle, () => { game.Audio.PlayClick(); game.OpenMenu(); }, 26);
        navHomeRt = navHomeBtn.GetComponent<RectTransform>();

        navLevelsBtn = CreateButton(dockBg.transform, "LEVELS", new Vector2(226f, 104f), new Vector2(-122f, 4f), ColNavIdle, () => game.OpenLevelSelect(), 26);
        navLevelsRt = navLevelsBtn.GetComponent<RectTransform>();

        navShopBtn = CreateButton(dockBg.transform, "SHOP", new Vector2(226f, 104f), new Vector2(122f, 4f), ColNavIdle, () => game.OpenShop(), 26);
        navShopRt = navShopBtn.GetComponent<RectTransform>();

        navSettingsBtn = CreateButton(dockBg.transform, "SETTINGS", new Vector2(226f, 104f), new Vector2(366f, 4f), ColNavIdle, () =>
        {
            settingsReturnPhase = HarborGame.GamePhase.Menu;
            game.OpenSettings();
        }, 24);
        navSettingsRt = navSettingsBtn.GetComponent<RectTransform>();
    }

    private void StyleNavTab(Button btn, RectTransform rt, bool active)
    {
        if (btn == null || rt == null) return;
        btn.image.color = active ? ColGold : ColNavIdle;
        rt.sizeDelta = active ? new Vector2(236f, 126f) : new Vector2(222f, 98f);
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, active ? 18f : 2f);
        var txt = btn.GetComponentInChildren<TMP_Text>();
        if (txt != null)
        {
            txt.color = active ? ColDarkInk : Color.white;
        }
    }

    // --- Panel Builders ---

    private void BuildSplashPanel()
    {
        splashPanel = CreateFullPanel("SplashPanel", new Color(0.05f, 0.06f, 0.22f, 1f));
        var card = CreateCard(splashPanel.transform, "SplashCard", new Vector2(900f, 620f), Vector2.zero, ColPanelViolet);

        var ribbon = CreateSharpBox(card.transform, "Ribbon", new Vector2(460f, 54f), new Vector2(0f, 232f), ColMagenta, sharpBar: true);
        CreateArcadeText(ribbon.transform, "MARITIME ARCADE EDITION", 24, FontStyles.Bold, Color.white, Vector2.zero, new Vector2(430f, 40f));

        CreateArcadeText(card.transform, "TIDAL SHIFT", 80, FontStyles.Bold, ColGold, new Vector2(0, 126), new Vector2(820, 96));
        CreateArcadeText(card.transform, "BREAKWATER", 54, FontStyles.Bold, Color.white, new Vector2(0, 44), new Vector2(820, 72));
        CreateArcadeText(card.transform, "Launch  •  Shift Tides  •  Survive Disasters", 27, FontStyles.Bold, ColCyan, new Vector2(0, -32), new Vector2(820, 48));

        var barBg = CreateSharpBox(card.transform, "LoadBg", new Vector2(680f, 34f), new Vector2(0, -112), ColRecess, sharpBar: true);
        splashFill = CreateFillBar(barBg.transform, "LoadFill", ColGold);

        CreateButton(card.transform, "SET SAIL!", new Vector2(440f, 96f), new Vector2(0, -214), ColEmerald, () =>
        {
            splashTimer = SplashDuration;
            game.OpenMenu();
        }, 34);
    }

    private void BuildMainMenuPanel()
    {
        menuPanel = CreateFullPanel("MainMenuPanel", new Color(0f, 0f, 0f, 0f));

        // Bold Arcade Title Crest right under the Top Currency Bar (leaves center 3D harbor wide open!)
        var titleCard = CreateCard(menuPanel.transform, "TitleCrest", new Vector2(940f, 196f), new Vector2(0f, 672f), ColPanelViolet);
        CreateArcadeText(titleCard.transform, "TIDAL SHIFT", 62, FontStyles.Bold, ColGold, new Vector2(0, 36), new Vector2(880, 74));
        CreateArcadeText(titleCard.transform, "BREAKWATER  •  10 CROSSINGS  •  NO CHECKPOINTS", 23, FontStyles.Bold, ColCyan, new Vector2(0, -38), new Vector2(860, 38));

        // Live Online REST API Daily Tide Forecast Card (Section 5.3 Online Feature)
        var onlineCard = CreateCard(menuPanel.transform, "OnlineTideCard", new Vector2(940f, 136f), new Vector2(0f, 492f), ColDeepIndigo);
        var badgeBox = CreateSharpBox(onlineCard.transform, "OnlineBadge", new Vector2(246f, 42f), new Vector2(-320f, 34f), ColEmerald, sharpBar: true);
        onlineStatusBadgeBg = badgeBox.GetComponent<Image>();
        onlineStatusBadgeTxt = CreateArcadeText(badgeBox.transform, "SYNCING...", 19, FontStyles.Bold, Color.white, Vector2.zero, new Vector2(236f, 34f));

        CreateArcadeText(onlineCard.transform, "LIVE MARINE REST FORECAST", 21, FontStyles.Bold, ColGold, new Vector2(28f, 34f), new Vector2(420f, 34f), TextAlignmentOptions.Left);
        onlineForecastTxt = CreateArcadeText(onlineCard.transform, "Fetching live harbor tide forecast...", 20, FontStyles.Bold, ColMuted, new Vector2(-88f, -24f), new Vector2(720f, 48f), TextAlignmentOptions.Left);
        CreateButton(onlineCard.transform, "SYNC", new Vector2(142f, 66f), new Vector2(376f, -14f), ColCyan, () =>
        {
            game.Audio.PlayClick();
            game.OnlineTide?.RefreshForecast();
        }, 22);

        // Compact Credits & Quit shortcut badges below forecast card
        CreateButton(menuPanel.transform, "CREDITS", new Vector2(210f, 74f), new Vector2(-362f, 372f), ColMagenta, () => game.OpenCredits(), 24);
        CreateButton(menuPanel.transform, "QUIT", new Vector2(168f, 74f), new Vector2(384f, 372f), ColCoral, QuitGame, 24);

        // Big, Chunky Golden Glossy-Sharp PLAY button right above the bottom nav dock!
        CreateButton(menuPanel.transform, "PLAY", new Vector2(560f, 134f), new Vector2(0f, -660f), ColGold, () => game.OpenLevelSelect(), 50, ColDarkInk);
        CreateArcadeText(menuPanel.transform, "A/D: Steer  •  Space: Tide  •  E: Jump  •  F: Bomb  •  G: Invuln", 21, FontStyles.Bold, Color.white, new Vector2(0f, -752f), new Vector2(920f, 36f));
    }

    private void RefreshOnlineBanner()
    {
        if (game == null || game.OnlineTide == null || onlineStatusBadgeTxt == null) return;
        onlineStatusBadgeTxt.text = game.OnlineTide.StatusBadge;
        if (onlineStatusBadgeBg != null)
        {
            onlineStatusBadgeBg.color = game.OnlineTide.IsOnlineSuccess
                ? ColEmerald
                : (game.OnlineTide.IsFetching ? ColCyan : ColOrange);
        }
        if (onlineForecastTxt != null)
        {
            onlineForecastTxt.text = game.OnlineTide.ForecastSummary;
        }
    }

    private void BuildLevelSelectPanel()
    {
        levelSelectPanel = CreateFullPanel("LevelSelectPanel", ColBackdrop);

        var hdr = CreateSharpBox(levelSelectPanel.transform, "LevelsHeader", new Vector2(990f, 74f), new Vector2(0f, 742f), ColCardPurple, sharpBar: true);
        CreateArcadeText(hdr.transform, "SELECT CROSSING  (10 ZONES • SCROLL ↓)", 30, FontStyles.Bold, ColGold, Vector2.zero, new Vector2(940f, 54f));

        // Scrollable Viewport for all 10 playable crossings
        var scrollGo = new GameObject("LevelsScrollView");
        scrollGo.transform.SetParent(levelSelectPanel.transform, false);
        var scrollRt = scrollGo.AddComponent<RectTransform>();
        scrollRt.anchorMin = new Vector2(0.5f, 0.5f);
        scrollRt.anchorMax = new Vector2(0.5f, 0.5f);
        scrollRt.pivot = new Vector2(0.5f, 0.5f);
        scrollRt.anchoredPosition = new Vector2(0f, -26f);
        scrollRt.sizeDelta = new Vector2(1020f, 1410f);
        scrollGo.AddComponent<RectMask2D>();
        var sr = scrollGo.AddComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.scrollSensitivity = 48f;
        sr.movementType = ScrollRect.MovementType.Elastic;

        levelCards.Clear();
        var levels = game.Levels.Levels;
        float cardH = 224f;
        float gap = 22f;
        float contentH = Mathf.Max(1410f, levels.Count * (cardH + gap) + 40f);

        var contentGo = new GameObject("Content");
        contentGo.transform.SetParent(scrollGo.transform, false);
        var contentRt = contentGo.AddComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0.5f, 1f);
        contentRt.anchorMax = new Vector2(0.5f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = new Vector2(1000f, contentH);
        sr.content = contentRt;

        Color[] rowPalette = {
            ColCardBlue,
            ColCardPurple,
            new Color(0.14f, 0.34f, 0.44f, 0.97f),
            new Color(0.32f, 0.14f, 0.44f, 0.97f),
            new Color(0.38f, 0.14f, 0.24f, 0.97f)
        };

        for (int i = 0; i < levels.Count; i++)
        {
            int idx = i;
            float y = -20f - cardH * 0.5f - i * (cardH + gap);
            var card = CreateCard(contentGo.transform, "LevelCard_" + (i + 1), new Vector2(980f, cardH), new Vector2(0f, y), rowPalette[i % rowPalette.Length]);
            var cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 1f);
            cardRt.anchorMax = new Vector2(0.5f, 1f);
            cardRt.anchoredPosition = new Vector2(0f, y);

            // Sharp overlapping number tile at left
            var numTile = CreateSharpBox(card.transform, "NumTile", new Vector2(88f, 88f), new Vector2(-416f, 0f), ColGold, sharpBar: true);
            CreateArcadeText(numTile.transform, levels[i].levelNumber.ToString(), 40, FontStyles.Bold, ColDarkInk, Vector2.zero, new Vector2(82f, 82f));

            var title = CreateArcadeText(card.transform, levels[i].levelName.ToUpper(), 31, FontStyles.Bold, Color.white, new Vector2(-50, 62), new Vector2(560, 40), TextAlignmentOptions.Left);
            float estMin = levels[i].length / 7.8f / 60f;
            int dCount = levels[i].disasterCount > 0 ? levels[i].disasterCount : Mathf.Clamp((levels[i].levelNumber + 1) / 2, 1, 5);
            string dLabel = dCount == 1 ? "1 Disaster" : $"{dCount} Disasters";
            var meta = CreateArcadeText(card.transform, $"{levels[i].length:0}m (~{estMin:0.0} min)  •  {dLabel}\n{levels[i].subtitle}", 19, FontStyles.Bold, ColMuted, new Vector2(-50, 4), new Vector2(560, 56), TextAlignmentOptions.Left);
            var stars = CreateArcadeText(card.transform, "Stars: 0/3  •  Best: 0", 23, FontStyles.Bold, ColGold, new Vector2(-50, -60), new Vector2(560, 34), TextAlignmentOptions.Left);

            var playBtn = CreateButton(card.transform, "SAIL!", new Vector2(226f, 110f), new Vector2(342, 0), ColEmerald, () => game.StartLevel(idx), 32);
            var btnTxt = playBtn.GetComponentInChildren<TMP_Text>();

            levelCards.Add(new LevelCardRefs
            {
                titleTxt = title,
                metaTxt = meta,
                starsTxt = stars,
                btnTxt = btnTxt,
                playBtn = playBtn,
                cardBg = card.GetComponent<Image>()
            });
        }
    }

    private void BuildShopPanel()
    {
        shopPanel = CreateFullPanel("ShopPanel", ColBackdrop);

        // Evolution Status Banner
        var evoCard = CreateCard(shopPanel.transform, "EvolutionCard", new Vector2(990f, 134f), new Vector2(0f, 708f), ColCardPurple);
        shopEvolutionTxt = CreateArcadeText(evoCard.transform, "Vessel: Timber Raft", 26, FontStyles.Bold, ColGold, new Vector2(0, 26), new Vector2(920, 56));
        var evoBg = CreateSharpBox(evoCard.transform, "EvoBarBg", new Vector2(880f, 26f), new Vector2(0, -30), ColRecess, sharpBar: true);
        shopEvolutionFill = CreateFillBar(evoBg.transform, "EvoBarFill", ColEmerald);

        // 4 Colorful Candy-Arcade Upgrade Rows (multi-colored glossy sharp cards like the reference Inventory!)
        shopCards.Clear();
        var ups = game.Economy.Upgrades;
        Color[] cardTints = {
            new Color(0.46f, 0.20f, 0.14f, 0.97f),
            new Color(0.36f, 0.14f, 0.48f, 0.97f),
            new Color(0.10f, 0.30f, 0.52f, 0.97f),
            new Color(0.10f, 0.36f, 0.32f, 0.97f)
        };
        float startY = 515f;
        float stepY = 228f;
        for (int i = 0; i < ups.Count; i++)
        {
            UpgradeData up = ups[i];
            var card = CreateCard(shopPanel.transform, "Upgrade_" + up.upgradeId, new Vector2(990f, 206f), new Vector2(0f, startY - i * stepY), cardTints[i % cardTints.Length]);

            // Sharp left accent stripe
            CreateSharpBox(card.transform, "Accent", new Vector2(18f, 152f), new Vector2(-462, 0), up.accentColor, sharpBar: true);

            var nameTxt = CreateArcadeText(card.transform, up.upgradeName.ToUpper(), 32, FontStyles.Bold, ColGold, new Vector2(-130, 58), new Vector2(610, 42), TextAlignmentOptions.Left);
            var descTxt = CreateArcadeText(card.transform, up.description, 21, FontStyles.Bold, Color.white, new Vector2(-130, 10), new Vector2(610, 46), TextAlignmentOptions.Left);
            var levelTxt = CreateArcadeText(card.transform, "Lv 0 / 8", 25, FontStyles.Bold, ColCyan, new Vector2(-130, -50), new Vector2(610, 38), TextAlignmentOptions.Left);

            var buyBtn = CreateButton(card.transform, "BUY\n60", new Vector2(248f, 126f), new Vector2(335, 0), ColEmerald, () => game.TryBuyUpgrade(up), 27, Color.white);
            var costTxt = buyBtn.GetComponentInChildren<TMP_Text>();

            shopCards.Add(new ShopCardRefs
            {
                data = up,
                nameTxt = nameTxt,
                descTxt = descTxt,
                levelTxt = levelTxt,
                costTxt = costTxt,
                buyBtn = buyBtn
            });
        }

        // 3-Column Coin Store & Rewarded Ad Grid (Directly inspired by reference Shop screen, rendered SHARP!)
        var storeCard = CreateCard(shopPanel.transform, "StoreIapCard", new Vector2(990f, 342f), new Vector2(0f, -562f), ColPanelViolet);
        var storeHdr = CreateSharpBox(storeCard.transform, "StoreBanner", new Vector2(920f, 48f), new Vector2(0f, 134f), ColRecess, sharpBar: true);
        CreateArcadeText(storeHdr.transform, "COIN STORE & FREE REWARDS", 24, FontStyles.Bold, ColGold, Vector2.zero, new Vector2(880f, 38f));

        iapCoins100Btn = CreateButton(storeCard.transform, "100 COINS\n...", new Vector2(296f, 126f), new Vector2(-318, 28), ColGold, () =>
        {
            game.Audio.PlayClick();
            IAPManager.Instance?.Buy(ShopIds.Coins100);
        }, 24, ColDarkInk);
        iapCoins100Txt = iapCoins100Btn.GetComponentInChildren<TMP_Text>();

        iapCoins500Btn = CreateButton(storeCard.transform, "500 COINS\n...", new Vector2(296f, 126f), new Vector2(0, 28), ColMagenta, () =>
        {
            game.Audio.PlayClick();
            IAPManager.Instance?.Buy(ShopIds.Coins500);
        }, 24, Color.white);
        iapCoins500Txt = iapCoins500Btn.GetComponentInChildren<TMP_Text>();

        iapRemoveAdsBtn = CreateButton(storeCard.transform, "REMOVE ADS\n...", new Vector2(296f, 126f), new Vector2(318, 28), ColCyan, () =>
        {
            game.Audio.PlayClick();
            IAPManager.Instance?.Buy(ShopIds.RemoveAds);
        }, 23, Color.white);
        iapRemoveAdsTxt = iapRemoveAdsBtn.GetComponentInChildren<TMP_Text>();

        shopWatchAdBtn = CreateButton(storeCard.transform, "WATCH AD: +50 FREE COINS", new Vector2(932f, 88f), new Vector2(0, -104), ColEmerald, () =>
        {
            game.Audio.PlayClick();
            GameAds.Instance?.OnWatchAdButton(RefreshVisiblePanels);
        }, 28, Color.white);
        shopWatchAdTxt = shopWatchAdBtn.GetComponentInChildren<TMP_Text>();
    }

    private void BuildSettingsPanel()
    {
        settingsPanel = CreateFullPanel("SettingsPanel", ColBackdrop);
        var card = CreateCard(settingsPanel.transform, "SettingsCard", new Vector2(940f, 1140f), new Vector2(0f, 20f), ColPanelViolet);

        var titleTab = CreateSharpBox(card.transform, "SettingsTab", new Vector2(540f, 78f), new Vector2(0, 505), ColCardPurple, sharpBar: true);
        CreateArcadeText(titleTab.transform, "SOUND / SETTINGS", 36, FontStyles.Bold, ColGold, Vector2.zero, new Vector2(500, 58));

        (masterSlider, masterValTxt) = CreateLabeledSlider(card.transform, "MASTER VOLUME", new Vector2(0, 315), val =>
        {
            game.UpdateVolumes(val, musicSlider.value, sfxSlider.value);
            masterValTxt.text = Mathf.RoundToInt(val * 100f) + "%";
        });

        (musicSlider, musicValTxt) = CreateLabeledSlider(card.transform, "MUSIC VOLUME", new Vector2(0, 125), val =>
        {
            game.UpdateVolumes(masterSlider.value, val, sfxSlider.value);
            musicValTxt.text = Mathf.RoundToInt(val * 100f) + "%";
        });

        (sfxSlider, sfxValTxt) = CreateLabeledSlider(card.transform, "SFX VOLUME", new Vector2(0, -65), val =>
        {
            game.UpdateVolumes(masterSlider.value, musicSlider.value, val);
            sfxValTxt.text = Mathf.RoundToInt(val * 100f) + "%";
        });

        // Side-by-side sharp bright cyan & coral buttons (matching the reference's bottom Settings action row)
        settingsPrivacyBtn = CreateButton(card.transform, "PRIVACY\nOPTIONS", new Vector2(400f, 106f), new Vector2(-215, -245), ColCyan, () =>
        {
            game.Audio.PlayClick();
            GameAds.Instance?.OnPrivacyButton();
        }, 25);

        var resetBtn = CreateButton(card.transform, "RESET SAVE\nPROGRESS", new Vector2(400f, 106f), new Vector2(215, -245), ColCoral, OnResetSaveClicked, 25);
        resetBtnTxt = resetBtn.GetComponentInChildren<TMP_Text>();

        CreateButton(card.transform, "CREDITS", new Vector2(400f, 100f), new Vector2(-215, -420), ColMagenta, () => game.OpenCredits(), 30);
        CreateButton(card.transform, "BACK", new Vector2(400f, 100f), new Vector2(215, -420), ColGold, () =>
        {
            confirmReset = false;
            game.Audio.PlayClick();
            if (settingsReturnPhase == HarborGame.GamePhase.Paused)
            {
                game.SetPhase(HarborGame.GamePhase.Paused);
            }
            else if (settingsReturnPhase == HarborGame.GamePhase.Shop)
            {
                game.OpenShop();
            }
            else
            {
                game.OpenMenu();
            }
        }, 32, ColDarkInk);
    }

    private void BuildCreditsPanel()
    {
        creditsPanel = CreateFullPanel("CreditsPanel", ColBackdrop);
        var card = CreateCard(creditsPanel.transform, "CreditsCard", new Vector2(960f, 1340f), new Vector2(0f, -10f), ColPanelViolet);

        var tab = CreateSharpBox(card.transform, "CreditsTab", new Vector2(620f, 78f), new Vector2(0f, 608f), ColCardPurple, sharpBar: true);
        CreateArcadeText(tab.transform, "CREDITS & ASSET LICENSES", 34, FontStyles.Bold, ColGold, Vector2.zero, new Vector2(580f, 58f));

        var box = CreateSharpBox(card.transform, "CreditsBodyBox", new Vector2(880f, 1030f), new Vector2(0f, 24f), ColRecess);
        string creditsBody =
            "<color=#FFC21A><b>TIDAL SHIFT: BREAKWATER</b></color>\n" +
            "Created by Ahmed Sajeel Dar (Roll #241976 • Section 5A)\n" +
            "Air University, Islamabad — CG223 Game Programming (Fall 2026)\n\n" +
            "<color=#14BDF5><b>FREE UNITY ASSET STORE 3D MODELS</b></color>  (Standard Unity Asset Store EULA)\n" +
            "• <b>25 Boats And Ships</b> — Low-poly rafts, fishing boats & cruisers\n" +
            "• <b>Sailing Ships</b> — Harbor sailboat & naval vessel prefabs\n" +
            "• <b>Palmov Island</b> — Tropical islands, sandy beaches & piers\n" +
            "• <b>LowPoly Nature Pack & AssetHunts!</b> — Coastal palms, trees & foliage\n" +
            "• <b>Low-Poly Objects Pack & Bonuses</b> — Bomb projectile, shields & pickups\n" +
            "• <b>Low Poly Casual Action - Starter Kit</b> — Spring jumper & arcade props\n" +
            "• <b>Low-Poly Medieval Defense & BrokenVector</b> — Shields, rocks & props\n" +
            "• <b>HQP Studios / Mid Moon Studio / PolyAnarchy / Tiny Teacup / WoodsLifestyle / L_FG Assets</b> — Lighthouses, buoys, coastal cliffs & harbor scenery\n\n" +
            "<color=#14BDF5><b>UNITY PACKAGES & ONLINE API</b></color>\n" +
            "• Unity 6 (6000.3.23f1), Cinemachine 3.1.8, Input System, TextMeshPro\n" +
            "• Unity In-App Purchasing 5.6.0 & Google Mobile Ads 11.0.0\n" +
            "• Open-Meteo Public Marine Weather REST API (CC BY 4.0)\n\n" +
            "<color=#14BDF5><b>AUDIO & UI</b></color>\n" +
            "• 10 Per-Level Stereo Soundtracks, Harbor Theme & 10 SFX — Original procedural synthesis by Ahmed Sajeel Dar\n" +
            "• Sharp Glossy 9-Sliced Arcade UI Sprites — Original procedural textures";

        var txt = CreateArcadeText(box.transform, creditsBody, 21, FontStyles.Normal, Color.white, Vector2.zero, new Vector2(830f, 990f), TextAlignmentOptions.TopLeft);
        txt.textWrappingMode = TextWrappingModes.Normal;

        CreateButton(card.transform, "BACK TO HARBOR", new Vector2(540f, 100f), new Vector2(0f, -578f), ColGold, () => game.OpenMenu(), 32, ColDarkInk);
    }

    private void BuildGameplayHudPanel()
    {
        hudPanel = CreateFullPanel("GameplayHUD", new Color(0f, 0f, 0f, 0f));

        // Sharp Glossy Candy-Arcade Top HUD Bar
        var top = CreateCard(hudPanel.transform, "HudTop", new Vector2(1016f, 232f), new Vector2(0f, 806f), ColDeepIndigo);
        hudLevelTxt = CreateArcadeText(top.transform, "1 • HARBOR MOUTH", 31, FontStyles.Bold, ColGold, new Vector2(-215, 74), new Vector2(520, 44), TextAlignmentOptions.Left);
        hudTimeTxt = CreateArcadeText(top.transform, "00:00", 30, FontStyles.Bold, Color.white, new Vector2(158, 74), new Vector2(165, 44), TextAlignmentOptions.Right);

        // Pause button works BOTH before launching (Dock) AND while Sailing!
        CreateButton(top.transform, "II  PAUSE", new Vector2(204f, 68f), new Vector2(374, 72), ColCyan, () => game.TogglePause(), 24);

        var progBg = CreateSharpBox(top.transform, "ProgressBg", new Vector2(948f, 26f), new Vector2(0, 20), ColRecess, sharpBar: true);
        hudProgressFill = CreateFillBar(progBg.transform, "ProgressFill", ColGold);

        hudDistTxt = CreateArcadeText(top.transform, "0 / 1480 m", 26, FontStyles.Bold, Color.white, new Vector2(-295, -28), new Vector2(350, 38), TextAlignmentOptions.Left);
        hudSpeedTxt = CreateArcadeText(top.transform, "0 km/h", 27, FontStyles.Bold, ColCyan, new Vector2(0, -28), new Vector2(220, 38), TextAlignmentOptions.Center);
        hudCoinsTxt = CreateArcadeText(top.transform, "COINS: 0", 26, FontStyles.Bold, ColGold, new Vector2(320, -28), new Vector2(300, 38), TextAlignmentOptions.Right);

        var tidePill = CreateSharpBox(top.transform, "TidePill", new Vector2(544f, 48f), new Vector2(-202, -78), ColRecess, sharpBar: true);
        hudTideTxt = CreateArcadeText(tidePill.transform, "LOW TIDE  •  READY", 23, FontStyles.Bold, ColCyan, Vector2.zero, new Vector2(510, 38));

        var hullPill = CreateSharpBox(top.transform, "HullPill", new Vector2(364f, 48f), new Vector2(292, -78), ColRecess, sharpBar: true);
        hudHullTxt = CreateArcadeText(hullPill.transform, "HULL: 1 / 1", 23, FontStyles.Bold, ColCoral, Vector2.zero, new Vector2(330, 38));

        // Contextual cue banner
        hudCueTxt = CreateArcadeText(hudPanel.transform, "", 32, FontStyles.Bold, ColGold, new Vector2(0, 646), new Vector2(920, 56));

        // Active Natural Disaster Alert Banner (sharp fiery red-gold arcade warning!)
        hudDisasterBox = CreateCard(hudPanel.transform, "DisasterBanner", new Vector2(970f, 102f), new Vector2(0, 570f), ColCoral);
        hudDisasterTxt = CreateArcadeText(hudDisasterBox.transform, "NATURAL DISASTER WARNING!", 26, FontStyles.Bold, Color.white, new Vector2(0, 16f), new Vector2(910f, 44f));
        var dBg = CreateSharpBox(hudDisasterBox.transform, "DisasterTimeBg", new Vector2(884f, 18f), new Vector2(0, -24f), ColRecess, sharpBar: true);
        hudDisasterFill = CreateFillBar(dBg.transform, "DisasterTimeFill", ColGold);
        hudDisasterBox.SetActive(false);

        // Dock Launch Box (sharp indigo-gold card at lower center)
        hudDockBox = CreateCard(hudPanel.transform, "DockBox", new Vector2(900f, 244f), new Vector2(0f, -565f), ColDeepIndigo);
        CreateArcadeText(hudDockBox.transform, "PULL DOWN ON WATER & RELEASE!", 31, FontStyles.Bold, ColGold, new Vector2(0, 68), new Vector2(840, 46));
        CreateArcadeText(hudDockBox.transform, "A/D: Steer  •  Space: Tide Shift  •  E: Jump  •  F: Bomb", 22, FontStyles.Bold, ColMuted, new Vector2(0, 22), new Vector2(840, 36));
        var powBg = CreateSharpBox(hudDockBox.transform, "PowerBg", new Vector2(750f, 36f), new Vector2(0, -34), ColRecess, sharpBar: true);
        hudPowerFill = CreateFillBar(powBg.transform, "PowerFill", ColEmerald);
        hudPowerTxt = CreateArcadeText(hudDockBox.transform, "SLING POWER: 0%", 26, FontStyles.Bold, Color.white, new Vector2(0, -84), new Vector2(600, 38));

        // Sailing Controls (Sharp Chunky 3D Glossy Arcade Buttons)
        hudSailingControls = new GameObject("SailingControls");
        hudSailingControls.transform.SetParent(hudPanel.transform, false);
        var scRt = hudSailingControls.AddComponent<RectTransform>();
        scRt.anchorMin = Vector2.zero;
        scRt.anchorMax = Vector2.one;
        scRt.offsetMin = Vector2.zero;
        scRt.offsetMax = Vector2.zero;

        var leftBtn = CreateButton(hudSailingControls.transform, "<", new Vector2(192f, 184f), new Vector2(-395f, -792f), ColCardBlue, null, 68);
        var holdL = leftBtn.gameObject.AddComponent<HoldSteerButton>();
        holdL.direction = -1f;
        holdL.game = game;

        var rightBtn = CreateButton(hudSailingControls.transform, ">", new Vector2(192f, 184f), new Vector2(-180f, -792f), ColCardBlue, null, 68);
        var holdR = rightBtn.gameObject.AddComponent<HoldSteerButton>();
        holdR.direction = 1f;
        holdR.game = game;

        // 1. Tidal Shift Cooldown Bar (Electric Cyan Sharp 3D)
        hudShiftBtn = CreateButton(hudSailingControls.transform, "TIDE UP ▲ (HIGH)", new Vector2(404f, 118f), new Vector2(298f, -606f), ColCyan, () => game.TriggerShift(), 25);
        hudShiftBtnTxt = hudShiftBtn.GetComponentInChildren<TMP_Text>();
        var cdBarBg = CreateSharpBox(hudShiftBtn.transform, "CooldownBarBg", new Vector2(342f, 18f), new Vector2(0, -36), ColRecess, sharpBar: true);
        hudShiftCooldownFill = CreateFillBar(cdBarBg.transform, "CooldownFill", ColGold);
        hudShiftCooldownFill.fillAmount = 1f;
        hudShiftBtnTxt.rectTransform.anchoredPosition = new Vector2(0, 14f);

        // 2. Dedicated JUMP Item Bar (Bright Emerald Sharp 3D + Sharp Jump Icon)
        hudJumpBtn = CreateButton(hudSailingControls.transform, "JUMP [E]  (1)", new Vector2(404f, 108f), new Vector2(298f, -730f), ColEmerald, () => game.TriggerJump(), 25);
        hudJumpBtnTxt = hudJumpBtn.GetComponentInChildren<TMP_Text>();
        AttachButtonIcon(hudJumpBtn.transform, iconJumpSprite, new Vector2(-150f, 12f), 50f);
        var jumpBarBg = CreateSharpBox(hudJumpBtn.transform, "JumpBarBg", new Vector2(342f, 16f), new Vector2(0, -32), ColRecess, sharpBar: true);
        hudJumpFill = CreateFillBar(jumpBarBg.transform, "JumpFill", ColGold);
        hudJumpFill.fillAmount = 0.2f;
        hudJumpBtnTxt.rectTransform.anchoredPosition = new Vector2(22f, 12f);

        // 3. Dedicated BOMB Item Bar (Vibrant Orange Sharp 3D + Sharp Bomb Icon)
        hudBombBtn = CreateButton(hudSailingControls.transform, "BOMB [F]  (0)", new Vector2(404f, 108f), new Vector2(298f, -848f), ColOrange, () => game.TriggerBomb(), 25);
        hudBombBtnTxt = hudBombBtn.GetComponentInChildren<TMP_Text>();
        AttachButtonIcon(hudBombBtn.transform, iconBombSprite, new Vector2(-150f, 12f), 52f);
        var bombBarBg = CreateSharpBox(hudBombBtn.transform, "BombBarBg", new Vector2(342f, 16f), new Vector2(0, -32), ColRecess, sharpBar: true);
        hudBombFill = CreateFillBar(bombBarBg.transform, "BombFill", ColGold);
        hudBombFill.fillAmount = 0f;
        hudBombBtnTxt.rectTransform.anchoredPosition = new Vector2(22f, 12f);

        // 4. Conditional INVULNERABILITY BUFF Button (Sharp Shield Icon!) — ONLY appears after jumping & exploding the Hard Path Buff Rock!
        hudBuffBtn = CreateButton(hudSailingControls.transform, "INVULN [G]", new Vector2(408f, 122f), new Vector2(-288f, -616f), ColMagenta, () => game.TriggerInvulnBuff(), 25, Color.white);
        hudBuffBtnTxt = hudBuffBtn.GetComponentInChildren<TMP_Text>();
        AttachButtonIcon(hudBuffBtn.transform, iconShieldSprite, new Vector2(-148f, 14f), 58f);
        var buffBarBg = CreateSharpBox(hudBuffBtn.transform, "BuffBarBg", new Vector2(344f, 18f), new Vector2(0, -37), ColRecess, sharpBar: true);
        hudBuffFill = CreateFillBar(buffBarBg.transform, "BuffFill", ColGold);
        hudBuffFill.fillAmount = 1f;
        hudBuffBtnTxt.rectTransform.anchoredPosition = new Vector2(26f, 14f);
        hudBuffBtn.gameObject.SetActive(false);
    }

    private void BuildPausePanel()
    {
        pausePanel = CreateFullPanel("PausePanel", ColBackdrop);
        var card = CreateCard(pausePanel.transform, "PauseCard", new Vector2(820f, 790f), Vector2.zero, ColPanelViolet);

        var tab = CreateSharpBox(card.transform, "PauseTab", new Vector2(560f, 82f), new Vector2(0, 326), ColCardPurple, sharpBar: true);
        CreateArcadeText(tab.transform, "CROSSING PAUSED", 40, FontStyles.Bold, ColGold, Vector2.zero, new Vector2(520, 60));

        CreateButton(card.transform, "RESUME", new Vector2(600f, 108f), new Vector2(0, 160), ColEmerald, () => game.TogglePause(), 34);
        CreateButton(card.transform, "RESTART LEVEL", new Vector2(600f, 102f), new Vector2(0, 32), ColCyan, () => game.RetryLevel(), 32);
        CreateButton(card.transform, "SETTINGS", new Vector2(600f, 102f), new Vector2(0, -96), ColMagenta, () =>
        {
            settingsReturnPhase = HarborGame.GamePhase.Paused;
            game.OpenSettings();
        }, 32);
        CreateButton(card.transform, "MAIN MENU", new Vector2(600f, 102f), new Vector2(0, -224), ColCoral, () =>
        {
            game.Audio.PlayClick();
            game.OpenMenu();
        }, 32);
    }

    private void BuildResultPanel()
    {
        resultPanel = CreateFullPanel("ResultPanel", ColBackdrop);
        var card = CreateCard(resultPanel.transform, "ResultCard", new Vector2(900f, 1080f), Vector2.zero, ColPanelViolet);

        var banner = CreateSharpBox(card.transform, "ResultBanner", new Vector2(824f, 122f), new Vector2(0, 442), ColEmerald, sharpBar: true);
        resultBannerBg = banner.GetComponent<Image>();
        resultHeaderTxt = CreateArcadeText(banner.transform, "HARBOR REACHED!", 46, FontStyles.Bold, Color.white, Vector2.zero, new Vector2(780, 76));

        resultReasonTxt = CreateArcadeText(card.transform, "Crossing complete", 27, FontStyles.Bold, ColMuted, new Vector2(0, 332), new Vector2(780, 44));
        resultStarsTxt = CreateArcadeText(card.transform, "*  *  *", 64, FontStyles.Bold, ColGold, new Vector2(0, 240), new Vector2(760, 86));
        resultRecordTxt = CreateArcadeText(card.transform, "NEW BEST SCORE!", 29, FontStyles.Bold, ColEmerald, new Vector2(0, 160), new Vector2(760, 42));

        var statsBox = CreateSharpBox(card.transform, "StatsBox", new Vector2(780f, 200f), new Vector2(0, 30), ColRecess);
        resultStatsTxt = CreateArcadeText(statsBox.transform, "Time: 00:00\nScore: 0\nEarned: +0 Coins", 31, FontStyles.Bold, Color.white, Vector2.zero, new Vector2(740, 180));

        resultAdBtn = CreateButton(card.transform, "WATCH AD FOR 2× COINS (+0)", new Vector2(760f, 108f), new Vector2(0, -148), ColGold, () => game.OpenMockAd(), 29, ColDarkInk);
        resultAdBtnTxt = resultAdBtn.GetComponentInChildren<TMP_Text>();

        CreateButton(card.transform, "RETRY", new Vector2(364f, 102f), new Vector2(-194, -284), ColCyan, () => game.RetryLevel(), 31);
        resultNextBtn = CreateButton(card.transform, "NEXT LEVEL", new Vector2(364f, 102f), new Vector2(194, -284), ColEmerald, () => game.NextLevel(), 31);
        CreateButton(card.transform, "SHOP", new Vector2(364f, 96f), new Vector2(-194, -408), ColMagenta, () => game.OpenShop(), 30);
        CreateButton(card.transform, "HOME", new Vector2(364f, 96f), new Vector2(194, -408), ColCoral, () =>
        {
            game.Audio.PlayClick();
            game.OpenMenu();
        }, 30);
    }

    private void BuildMockAdPanel()
    {
        mockAdPanel = CreateFullPanel("MockAdPanel", ColBackdrop);
        var card = CreateCard(mockAdPanel.transform, "MockAdCard", new Vector2(880f, 840f), Vector2.zero, ColPanelViolet);

        CreateArcadeText(card.transform, "SPONSORED PREVIEW (MOCK AD)", 28, FontStyles.Bold, ColMuted, new Vector2(0, 340), new Vector2(800, 45));

        var poster = CreateCard(card.transform, "SponsorPoster", new Vector2(760f, 340f), new Vector2(0, 90), ColCardPurple);
        CreateArcadeText(poster.transform, "HARBOR MARINE CO.\nPremium Sails & Lifejackets", 42, FontStyles.Bold, ColGold, Vector2.zero, new Vector2(700, 220));

        mockAdTimerTxt = CreateArcadeText(card.transform, "Reward in 3s...", 36, FontStyles.Bold, ColGold, new Vector2(0, -142), new Vector2(740, 55));

        var barBg = CreateSharpBox(card.transform, "AdBarBg", new Vector2(700f, 34f), new Vector2(0, -210), ColRecess, sharpBar: true);
        mockAdFill = CreateFillBar(barBg.transform, "AdBarFill", ColEmerald);

        CreateButton(card.transform, "CLOSE AD (NO REWARD)", new Vector2(500f, 92f), new Vector2(0, -322), ColCoral, () =>
        {
            game.Audio.PlayClick();
            game.CompleteMockAd(false);
        }, 28);
    }

    private void BuildFlashOverlay()
    {
        var go = new GameObject("FlashOverlay");
        go.transform.SetParent(canvas.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        flashOverlay = go.AddComponent<Image>();
        flashOverlay.sprite = whiteSprite;
        flashOverlay.color = new Color(1f, 1f, 1f, 0f);
        flashOverlay.raycastTarget = false;
    }

    // --- State & Updates ---

    private void HandlePhaseChanged(HarborGame.GamePhase phase)
    {
        splashPanel.SetActive(phase == HarborGame.GamePhase.Splash);
        menuPanel.SetActive(phase == HarborGame.GamePhase.Menu);
        levelSelectPanel.SetActive(phase == HarborGame.GamePhase.LevelSelect);
        shopPanel.SetActive(phase == HarborGame.GamePhase.Shop);
        settingsPanel.SetActive(phase == HarborGame.GamePhase.Settings);
        if (creditsPanel != null) creditsPanel.SetActive(phase == HarborGame.GamePhase.Credits);
        hudPanel.SetActive(phase == HarborGame.GamePhase.Dock || phase == HarborGame.GamePhase.Sailing);
        pausePanel.SetActive(phase == HarborGame.GamePhase.Paused);
        resultPanel.SetActive(phase == HarborGame.GamePhase.Result);
        mockAdPanel.SetActive(phase == HarborGame.GamePhase.MockAd);

        bool showSharedChrome = phase == HarborGame.GamePhase.Menu
            || phase == HarborGame.GamePhase.LevelSelect
            || phase == HarborGame.GamePhase.Shop
            || (phase == HarborGame.GamePhase.Settings && settingsReturnPhase != HarborGame.GamePhase.Paused);

        if (sharedTopChrome != null) sharedTopChrome.SetActive(showSharedChrome);
        if (sharedBottomDock != null) sharedBottomDock.SetActive(showSharedChrome);

        if (showSharedChrome)
        {
            StyleNavTab(navHomeBtn, navHomeRt, phase == HarborGame.GamePhase.Menu);
            StyleNavTab(navLevelsBtn, navLevelsRt, phase == HarborGame.GamePhase.LevelSelect);
            StyleNavTab(navShopBtn, navShopRt, phase == HarborGame.GamePhase.Shop);
            StyleNavTab(navSettingsBtn, navSettingsRt, phase == HarborGame.GamePhase.Settings);
        }

        if (phase == HarborGame.GamePhase.Splash)
        {
            splashTimer = 0f;
        }
        else if (phase == HarborGame.GamePhase.MockAd)
        {
            mockAdRemaining = MockAdDuration;
        }

        RefreshVisiblePanels();
    }

    private void RefreshVisiblePanels()
    {
        if (game == null) return;

        // Shared Top Currency & Vessel Chrome
        if (sharedTopChrome != null && sharedTopChrome.activeSelf)
        {
            topCoinsTxt.text = $"{game.Economy.Wallet}";
            topStarsTxt.text = $"STARS {game.Levels.TotalStars}/{game.Levels.Levels.Count * 3}";
            topVesselTxt.text = game.BoatVisuals.CurrentStageName.ToUpper();
        }
        RefreshOnlineBanner();

        // Level Select
        if (levelSelectPanel.activeSelf)
        {
            var levels = game.Levels.Levels;
            for (int i = 0; i < levelCards.Count && i < levels.Count; i++)
            {
                bool unlocked = game.Levels.IsUnlocked(i);
                int stars = game.Levels.GetStars(i);
                int bestScore = game.Levels.GetBestScore(i);

                var c = levelCards[i];
                c.playBtn.interactable = unlocked;
                c.btnTxt.text = unlocked ? "SAIL!" : "LOCKED";
                c.playBtn.image.color = unlocked ? ColEmerald : new Color(0.24f, 0.28f, 0.38f, 0.90f);
                c.starsTxt.text = $"Stars: {FormatStars(stars)} ({stars}/3)   •   Best: {bestScore}";
            }
        }

        // Shop
        if (shopPanel.activeSelf)
        {
            int totalLv = game.Economy.TotalUpgradeLevels;
            int nextThreshold = BoatEvolutionVisuals.NextEvolutionThreshold(totalLv);
            string evoNext = nextThreshold > 0
                ? $"Next Evolution: {totalLv}/{nextThreshold} upgrades"
                : "Max Vessel Evolution Reached!";
            shopEvolutionTxt.text = $"{game.BoatVisuals.CurrentStageName.ToUpper()}  •  {evoNext}";
            if (shopEvolutionFill != null)
            {
                shopEvolutionFill.fillAmount = nextThreshold > 0 ? Mathf.Clamp01(totalLv / (float)nextThreshold) : 1f;
            }

            for (int i = 0; i < shopCards.Count; i++)
            {
                var sc = shopCards[i];
                int lv = game.Economy.GetLevel(sc.data.upgradeId);
                int cost = game.Economy.GetCost(sc.data);
                bool maxed = lv >= sc.data.maxLevel;
                bool canAfford = game.Economy.CanAfford(sc.data);

                float bonusVal = sc.data.upgradeId == "sling"
                    ? sc.data.BonusAt(lv) * 100f
                    : sc.data.BonusAt(lv);
                string bonusStr = string.Format(sc.data.statFormat, bonusVal);

                sc.levelTxt.text = $"Level {lv} / {sc.data.maxLevel}   ({bonusStr})";
                sc.buyBtn.interactable = !maxed && canAfford;
                sc.buyBtn.image.color = maxed ? ColCyan : (canAfford ? ColEmerald : new Color(0.28f, 0.30f, 0.40f, 0.90f));
                sc.costTxt.color = Color.white;
                sc.costTxt.text = maxed ? "MAX" : $"BUY\n{cost}";
            }

            // IAP & Rewarded Ad buttons
            var iap = IAPManager.Instance;
            bool iapReady = iap != null && iap.IsReady;
            bool adsRemoved = iap != null && iap.Wallet != null && iap.Wallet.AdsRemoved;
            if (iapCoins100Txt != null)
                iapCoins100Txt.text = iapReady ? $"100 COINS\n{iap.PriceOf(ShopIds.Coins100)}" : "100 COINS\n...";
            if (iapCoins500Txt != null)
                iapCoins500Txt.text = iapReady ? $"500 COINS\n{iap.PriceOf(ShopIds.Coins500)}" : "500 COINS\n...";
            if (iapRemoveAdsBtn != null && iapRemoveAdsTxt != null)
            {
                iapRemoveAdsBtn.interactable = !adsRemoved;
                iapRemoveAdsBtn.image.color = adsRemoved ? ColEmerald : ColCyan;
                iapRemoveAdsTxt.text = adsRemoved ? "ADS REMOVED" : (iapReady ? $"REMOVE ADS\n{iap.PriceOf(ShopIds.RemoveAds)}" : "REMOVE ADS\n...");
            }
            if (shopWatchAdBtn != null && shopWatchAdTxt != null)
            {
                bool rewardedReady = GameAds.Instance != null && GameAds.Instance.IsRewardedReady;
                shopWatchAdBtn.interactable = rewardedReady;
                shopWatchAdTxt.text = rewardedReady ? "WATCH AD: +50 FREE COINS" : "AD LOADING...";
            }
        }

        // Settings
        if (settingsPanel.activeSelf)
        {
            masterSlider.SetValueWithoutNotify(game.Save.masterVolume);
            musicSlider.SetValueWithoutNotify(game.Save.musicVolume);
            sfxSlider.SetValueWithoutNotify(game.Save.sfxVolume);
            masterValTxt.text = Mathf.RoundToInt(game.Save.masterVolume * 100f) + "%";
            musicValTxt.text = Mathf.RoundToInt(game.Save.musicVolume * 100f) + "%";
            sfxValTxt.text = Mathf.RoundToInt(game.Save.sfxVolume * 100f) + "%";
            resetBtnTxt.text = confirmReset ? "TAP AGAIN\nTO CONFIRM" : "RESET SAVE\nPROGRESS";
        }

        // Result
        if (resultPanel.activeSelf)
        {
            resultHeaderTxt.text = game.LastWon ? "HARBOR REACHED!" : "CROSSING FAILED";
            resultBannerBg.color = game.LastWon ? ColEmerald : ColCoral;
            resultReasonTxt.text = game.LastOutcome;
            resultStarsTxt.text = $"{FormatStars(game.LastStars)}   ({game.LastStars}/3)";
            resultRecordTxt.gameObject.SetActive(game.LastNewRecord);
            resultStatsTxt.text = $"Time: {FormatTime(game.RunElapsed)}   •   Score: {game.LastScore}\nEarned: +{game.LastPayout} Coins\nWallet: {game.Economy.Wallet} Coins";

            bool canWatchAd = !game.AdBonusClaimed && game.LastPayout > 0;
            resultAdBtn.gameObject.SetActive(canWatchAd);
            resultAdBtnTxt.text = $"WATCH AD FOR 2× COINS (+{game.LastPayout})";

            bool canNext = game.LastWon && game.Levels.CurrentLevelIndex < game.Levels.Levels.Count - 1;
            resultNextBtn.gameObject.SetActive(canNext);
        }
    }

    private void Update()
    {
        if (game == null) return;

        if (game.Phase == HarborGame.GamePhase.Splash)
        {
            splashTimer += Time.unscaledDeltaTime;
            splashFill.fillAmount = Mathf.Clamp01(splashTimer / SplashDuration);
            if (splashTimer >= SplashDuration)
            {
                game.OpenMenu();
            }
        }
        else if (game.Phase == HarborGame.GamePhase.MockAd)
        {
            mockAdRemaining -= Time.unscaledDeltaTime;
            float elapsed = MockAdDuration - Mathf.Max(0f, mockAdRemaining);
            mockAdFill.fillAmount = Mathf.Clamp01(elapsed / MockAdDuration);
            int secsLeft = Mathf.CeilToInt(Mathf.Max(0f, mockAdRemaining));
            mockAdTimerTxt.text = secsLeft > 0 ? $"Reward in {secsLeft}s..." : "Reward Granted!";
            if (mockAdRemaining <= 0f)
            {
                game.CompleteMockAd(true);
            }
        }
        else if (game.Phase == HarborGame.GamePhase.Dock || game.Phase == HarborGame.GamePhase.Sailing)
        {
            UpdateHud();
        }

        if (flashAlpha > 0f)
        {
            flashAlpha = Mathf.Max(0f, flashAlpha - Time.unscaledDeltaTime * 1.8f);
            Color c = flashColor;
            c.a = flashAlpha;
            flashOverlay.color = c;
        }
    }

    // Cached HUD state
    private int lastHudLevelNum = -1;
    private int lastHudSeconds = -1;
    private int lastHudDist = -1;
    private int lastHudCourseLen = -1;
    private int lastHudSpeed = -1;
    private int lastHudCoins = -1;
    private bool lastHudHighTide;
    private int lastHudCdTenths = -1;
    private int lastHudHull = -1;
    private int lastHudMaxHull = -1;
    private string lastHudCue = null;
    private int lastHudPowerPct = -1;
    private int lastHudJumpCharges = -1;
    private int lastHudBombCharges = -1;
    private bool lastHudJumping;
    private bool lastHudIsDockInitialized;
    private bool lastHudIsDock;

    private void UpdateHud()
    {
        LevelData lvl = game.ActiveLevel;
        int lvlNum = lvl != null ? lvl.levelNumber : -1;
        if (lvlNum != lastHudLevelNum)
        {
            lastHudLevelNum = lvlNum;
            hudLevelTxt.text = lvl != null ? $"{lvl.levelNumber} • {lvl.levelName.ToUpper()}" : "HARBOR";
        }

        int secs = Mathf.FloorToInt(game.RunElapsed);
        if (secs != lastHudSeconds)
        {
            lastHudSeconds = secs;
            hudTimeTxt.text = FormatTime(game.RunElapsed);
        }

        float dist = Mathf.Clamp(game.Hull.position.z, 0f, game.CourseLength);
        float pct = Mathf.Clamp01(dist / Mathf.Max(1f, game.CourseLength));
        hudProgressFill.fillAmount = pct;

        int distInt = Mathf.FloorToInt(dist);
        int courseLenInt = Mathf.RoundToInt(game.CourseLength);
        if (distInt != lastHudDist || courseLenInt != lastHudCourseLen)
        {
            lastHudDist = distInt;
            lastHudCourseLen = courseLenInt;
            hudDistTxt.text = $"{distInt} / {courseLenInt} m";
        }

        int speedKmh = Mathf.RoundToInt(Mathf.Max(0f, game.Hull.linearVelocity.z * 3.6f));
        if (speedKmh != lastHudSpeed)
        {
            lastHudSpeed = speedKmh;
            hudSpeedTxt.text = $"{speedKmh} km/h";
        }

        if (game.RunCoins != lastHudCoins)
        {
            lastHudCoins = game.RunCoins;
            hudCoinsTxt.text = $"COINS: {lastHudCoins}";
        }

        if (hudShiftCooldownFill != null)
        {
            hudShiftCooldownFill.fillAmount = game.TideCooldownProgress;
            hudShiftCooldownFill.color = game.IsTideReady ? ColGold : ColMagenta;
        }

        int cdTenths = Mathf.CeilToInt(game.TideCooldownRemaining * 10f);
        if (game.IsHighTide != lastHudHighTide || cdTenths != lastHudCdTenths)
        {
            lastHudHighTide = game.IsHighTide;
            lastHudCdTenths = cdTenths;
            bool ready = cdTenths <= 0;
            string tideLabel = lastHudHighTide ? "HIGH TIDE" : "LOW TIDE";

            hudTideTxt.text = ready
                ? $"{tideLabel}  •  READY"
                : $"{tideLabel}  •  {cdTenths / 10f:0.0}s";
            hudTideTxt.color = ready ? ColCyan : ColGold;

            hudShiftBtn.interactable = ready;
            hudShiftBtn.image.color = ready ? ColCyan : new Color(0.18f, 0.22f, 0.36f, 0.92f);
            hudShiftBtnTxt.text = ready
                ? (lastHudHighTide ? "TIDE DOWN ▼ (LOW)" : "TIDE UP ▲ (HIGH)")
                : $"RECHARGING ({cdTenths / 10f:0.0}s)";
        }

        if (game.RunHull != lastHudHull || game.MaxHull != lastHudMaxHull)
        {
            lastHudHull = game.RunHull;
            lastHudMaxHull = game.MaxHull;
            hudHullTxt.text = $"HULL: {lastHudHull} / {lastHudMaxHull}";
        }

        if (game.ContextCue != lastHudCue)
        {
            lastHudCue = game.ContextCue;
            hudCueTxt.text = lastHudCue;
        }

        // Natural Disaster Alert Banner
        if (hudDisasterBox != null && game.Disasters != null)
        {
            bool dActive = game.Disasters.IsDisasterActive && game.Phase == HarborGame.GamePhase.Sailing;
            if (hudDisasterBox.activeSelf != dActive)
            {
                hudDisasterBox.SetActive(dActive);
            }
            if (dActive)
            {
                hudDisasterTxt.text = game.Disasters.ActiveBannerText;
                hudDisasterFill.fillAmount = game.Disasters.ActiveTimeNormalized;
            }
        }

        bool isDock = game.Phase == HarborGame.GamePhase.Dock;
        if (!lastHudIsDockInitialized || isDock != lastHudIsDock)
        {
            lastHudIsDockInitialized = true;
            lastHudIsDock = isDock;
            hudDockBox.SetActive(isDock);
            hudSailingControls.SetActive(!isDock);
        }

        if (isDock)
        {
            float p = game.LaunchPullNormalized;
            hudPowerFill.fillAmount = p;
            int powerPct = Mathf.RoundToInt(p * 100f);
            if (powerPct != lastHudPowerPct)
            {
                lastHudPowerPct = powerPct;
                hudPowerTxt.text = $"SLING POWER: {powerPct}%";
            }
        }
        else
        {
            if (hudJumpFill != null)
            {
                hudJumpFill.fillAmount = game.IsJumping
                    ? game.JumpCooldownProgress
                    : Mathf.Clamp01(game.JumpCharges / 5f);
            }
            if (game.JumpCharges != lastHudJumpCharges || game.IsJumping != lastHudJumping)
            {
                lastHudJumpCharges = game.JumpCharges;
                lastHudJumping = game.IsJumping;
                bool hasJump = lastHudJumpCharges > 0;
                hudJumpBtn.interactable = hasJump && !lastHudJumping;
                hudJumpBtn.image.color = hasJump ? ColEmerald : new Color(0.16f, 0.24f, 0.24f, 0.88f);
                hudJumpBtnTxt.text = lastHudJumping
                    ? "AIRBORNE!"
                    : $"JUMP [E]  ({lastHudJumpCharges})";
            }

            if (hudBombFill != null)
            {
                hudBombFill.fillAmount = Mathf.Clamp01(game.BombCharges / 5f);
            }
            if (game.BombCharges != lastHudBombCharges)
            {
                lastHudBombCharges = game.BombCharges;
                bool hasBomb = lastHudBombCharges > 0;
                hudBombBtn.interactable = hasBomb;
                hudBombBtn.image.color = hasBomb ? ColOrange : new Color(0.26f, 0.18f, 0.20f, 0.88f);
                hudBombBtnTxt.text = $"BOMB [F]  ({lastHudBombCharges})";
            }

            // Conditional INVULNERABILITY BUFF Button (visible ONLY when unlocked via Jump+Bomb side rock OR while active!)
            if (hudBuffBtn != null)
            {
                bool showBuff = game.HasInvulnBuff || game.IsInvulnerable;
                if (hudBuffBtn.gameObject.activeSelf != showBuff)
                {
                    hudBuffBtn.gameObject.SetActive(showBuff);
                }
                if (showBuff)
                {
                    if (game.IsInvulnerable)
                    {
                        hudBuffBtn.interactable = false;
                        hudBuffBtn.image.color = ColGold;
                        hudBuffBtnTxt.color = ColDarkInk;
                        hudBuffBtnTxt.text = $"INVULNERABLE! {game.InvulnRemaining:0.0}s";
                        hudBuffFill.fillAmount = game.InvulnProgress;
                        hudBuffFill.color = ColMagenta;
                    }
                    else
                    {
                        hudBuffBtn.interactable = true;
                        hudBuffBtn.image.color = ColMagenta;
                        hudBuffBtnTxt.color = Color.white;
                        hudBuffBtnTxt.text = "INVULN BUFF [G]";
                        hudBuffFill.fillAmount = 1f;
                        hudBuffFill.color = ColGold;
                    }
                }
            }
        }
    }

    private void TriggerFlash(Color color, float alpha)
    {
        flashColor = color;
        flashAlpha = alpha;
    }

    private void OnResetSaveClicked()
    {
        if (!confirmReset)
        {
            confirmReset = true;
            game.Audio.PlayClick();
            RefreshVisiblePanels();
            return;
        }
        confirmReset = false;
        game.ResetSaveProgress();
        RefreshVisiblePanels();
    }

    private void QuitGame()
    {
        game.Audio.PlayClick();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static string FormatTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return $"{total / 60:00}:{total % 60:00}";
    }

    private static string FormatStars(int count)
    {
        string s = "";
        for (int i = 0; i < 3; i++)
        {
            s += i < count ? "<color=#FFC21A>*</color> " : "<color=#586085>-</color> ";
        }
        return s.TrimEnd();
    }

    // --- Sharp Glossy Candy-Arcade UI Construction Helpers ---

    private GameObject CreateFullPanel(string name, Color bg)
    {
        var go = new GameObject(name);
        go.transform.SetParent(canvas.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        var theme = BreakwaterAssetTheme.Load();
        img.sprite = (bg.a > 0.01f && theme != null && theme.panelBackgroundSprite != null)
            ? theme.panelBackgroundSprite
            : whiteSprite;
        img.color = bg;
        img.raycastTarget = bg.a > 0.01f;
        return go;
    }

    private GameObject CreateCard(Transform parent, string name, Vector2 size, Vector2 pos, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        var img = go.AddComponent<Image>();
        img.sprite = sharpCardSprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;

        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.01f, 0.01f, 0.06f, 0.58f);
        shadow.effectDistance = new Vector2(0f, -8f);
        return go;
    }

    private GameObject CreateSharpBox(Transform parent, string name, Vector2 size, Vector2 pos, Color color, bool raycastTarget = false, bool sharpBar = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        var img = go.AddComponent<Image>();
        img.sprite = sharpBar ? sharpBarSprite : sharpCardSprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = raycastTarget;
        return go;
    }

    private Image CreateFillBar(Transform parent, string name, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(5f, 5f);
        rt.offsetMax = new Vector2(-5f, -5f);
        var img = go.AddComponent<Image>();
        img.sprite = sharpBarSprite;
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillAmount = 0f;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>
    /// Crisp candy-arcade text with bold punchy drop shadow for sticker-like legibility over glossy colors.
    /// </summary>
    private TMP_Text CreateArcadeText(Transform parent, string text, float fontSize, FontStyles style, Color color,
        Vector2 pos, Vector2 size, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;

        // Subtle crisp dark drop shadow on light text so arcade labels pop sharply!
        if (color.r + color.g + color.b > 0.7f)
        {
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.03f, 0.02f, 0.12f, 0.85f);
            sh.effectDistance = new Vector2(2f, -3f);
        }
        return tmp;
    }

    private Button CreateButton(Transform parent, string label, Vector2 size, Vector2 pos, Color bgColor,
        UnityEngine.Events.UnityAction onClick, float fontSize = 30f, Color? textColor = null)
    {
        var go = new GameObject("Btn_" + label);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        var img = go.AddComponent<Image>();
        img.sprite = sharpButtonSprite;
        img.type = Image.Type.Sliced;
        img.color = bgColor;
        img.raycastTarget = true;

        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.02f, 0.01f, 0.08f, 0.55f);
        shadow.effectDistance = new Vector2(0f, -6f);

        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.10f, 1.10f, 1.10f, 1f);
        colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
        colors.disabledColor = new Color(0.55f, 0.56f, 0.65f, 0.78f);
        btn.colors = colors;

        go.AddComponent<SharpButtonJuice>();

        // True white specular candy-gloss reflection bar across upper face (sharp-edged, never soft!)
        var gloss = new GameObject("TopSpecularGloss");
        gloss.transform.SetParent(go.transform, false);
        var gRt = gloss.AddComponent<RectTransform>();
        gRt.anchorMin = new Vector2(0f, 0.56f);
        gRt.anchorMax = new Vector2(1f, 0.92f);
        gRt.offsetMin = new Vector2(14f, 0f);
        gRt.offsetMax = new Vector2(-14f, -4f);
        var gImg = gloss.AddComponent<Image>();
        gImg.sprite = sharpBarSprite;
        gImg.type = Image.Type.Sliced;
        gImg.color = new Color(1f, 1f, 1f, 0.26f);
        gImg.raycastTarget = false;

        if (onClick != null) btn.onClick.AddListener(onClick);

        // Offset label slightly upward so it sits centered on the glossy upper face above the 3D bevel lip
        CreateArcadeText(go.transform, label, fontSize, FontStyles.Bold, textColor ?? Color.white, new Vector2(0f, 4f), size - new Vector2(20f, 16f));
        return btn;
    }

    private void AttachButtonIcon(Transform parent, Sprite icon, Vector2 pos, float size)
    {
        if (icon == null) return;
        var go = new GameObject("BtnIcon");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = pos;
        var img = go.AddComponent<Image>();
        img.sprite = icon;
        img.preserveAspect = true;
        img.raycastTarget = false;
    }

    private (Slider slider, TMP_Text valText) CreateLabeledSlider(Transform parent, string title, Vector2 pos, UnityEngine.Events.UnityAction<float> onChanged)
    {
        CreateArcadeText(parent, title, 30, FontStyles.Bold, Color.white, pos + new Vector2(-120, 52), new Vector2(520, 44), TextAlignmentOptions.Left);
        var valTxt = CreateArcadeText(parent, "90%", 32, FontStyles.Bold, ColGold, pos + new Vector2(270, 52), new Vector2(200, 44), TextAlignmentOptions.Right);

        var sliderGo = new GameObject("Slider_" + title);
        sliderGo.transform.SetParent(parent, false);
        var rt = sliderGo.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(760f, 54f);
        rt.anchoredPosition = pos - new Vector2(0, 8);

        var bg = CreateSharpBox(sliderGo.transform, "Background", new Vector2(760f, 30f), Vector2.zero, ColRecess, sharpBar: true);
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0, 0.20f);
        bgRt.anchorMax = new Vector2(1, 0.80f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        var fillArea = new GameObject("FillArea");
        fillArea.transform.SetParent(sliderGo.transform, false);
        var faRt = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0, 0.20f);
        faRt.anchorMax = new Vector2(1, 0.80f);
        faRt.offsetMin = new Vector2(6, 0);
        faRt.offsetMax = new Vector2(-6, 0);

        var fill = CreateSharpBox(fillArea.transform, "Fill", Vector2.zero, Vector2.zero, ColGold, sharpBar: true);
        var fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        var handleArea = new GameObject("HandleSlideArea");
        handleArea.transform.SetParent(sliderGo.transform, false);
        var haRt = handleArea.AddComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(24, 0);
        haRt.offsetMax = new Vector2(-24, 0);

        // Razor-sharp glowing diamond slider handle!
        var handle = new GameObject("Handle");
        handle.transform.SetParent(handleArea.transform, false);
        var hRt = handle.AddComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(54f, 54f);
        var hImg = handle.AddComponent<Image>();
        hImg.sprite = sharpDiamondSprite;
        hImg.color = ColGold;
        hImg.raycastTarget = true;

        var slider = sliderGo.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.fillRect = fillRt;
        slider.handleRect = hRt;
        slider.targetGraphic = hImg;
        slider.onValueChanged.AddListener(onChanged);

        return (slider, valTxt);
    }
}
