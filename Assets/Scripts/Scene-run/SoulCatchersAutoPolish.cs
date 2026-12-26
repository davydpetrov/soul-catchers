using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SoulCatchersAutoPolish : MonoBehaviour
{
    public static void EnsureApplied(GameManager gm)
    {
        if (gm == null) return;
        if (Object.FindAnyObjectByType<SoulCatchersAutoPolish>() != null) return;

        GameObject host = new GameObject("SoulCatchers_PromoPolish");
        SoulCatchersAutoPolish polish = host.AddComponent<SoulCatchersAutoPolish>();
        polish.ApplyPolish(gm);
    }

    private Transform horizonBackdrop;
    private Transform cameraTransform;
    private GameManager gameManager;

    private GameObject upgradesSubPanel;
    private GameObject controlsSubPanel;
    private GameObject settingsSubPanel;
    private TextMeshProUGUI menuSoulBankText;
    private TextMeshProUGUI magnetBtnLabel;
    private TextMeshProUGUI boostBtnLabel;
    private TextMeshProUGUI shieldBtnLabel;

    private void ApplyPolish(GameManager gm)
    {
        gameManager = gm;
        SetupWatcherRigAndLantern();
        SetupAtmosphereAndURPVolume();
        SetupAudio(gm);
        SetupInfiniteTrackAndSpawners();
        SetupPromoUI(gm);

        gm.OnEconomyChanged += RefreshMenuEconomyUI;
    }

    private void OnDestroy()
    {
        if (gameManager != null)
        {
            gameManager.OnEconomyChanged -= RefreshMenuEconomyUI;
        }
    }

    private void LateUpdate()
    {
        if (horizonBackdrop != null && cameraTransform != null)
        {
            Vector3 p = horizonBackdrop.position;
            p.z = cameraTransform.position.z + 125f;
            horizonBackdrop.position = p;
        }
    }

    private void SetupWatcherRigAndLantern()
    {
        LaneMovement player = Object.FindAnyObjectByType<LaneMovement>();
        if (player == null) return;

        RuntimeAnimatorController promoCtrl = Resources.Load<RuntimeAnimatorController>("PromoFix/Promo_AC_The_Watcher");
        Animator anim = player.GetComponentInChildren<Animator>();
        if (anim != null && promoCtrl != null)
        {
            anim.runtimeAnimatorController = promoCtrl;
            player.RefreshAnimatorParams();
        }

        if (player.GetComponentInChildren<Light>() == null)
        {
            Transform lanternBone = FindDeepChild(player.transform, "Lantern");
            GameObject lightObj = new GameObject("LanternGlowLight");
            if (lanternBone != null)
            {
                lightObj.transform.SetParent(lanternBone, false);
                lightObj.transform.localPosition = Vector3.zero;
            }
            else
            {
                lightObj.transform.SetParent(player.transform, false);
                lightObj.transform.localPosition = new Vector3(0.45f, 1.25f, 0.55f);
            }

            Light lantern = lightObj.AddComponent<Light>();
            lantern.type = LightType.Point;
            lantern.color = new Color(1.0f, 0.64f, 0.20f, 1f);
            lantern.intensity = 4.8f;
            lantern.range = 12f;

            // Forward lantern SpotLight beam down the 3 lanes so incoming obstacles step out sharply against the dark cobblestones!
            GameObject beamObj = new GameObject("LanternForwardBeam");
            beamObj.transform.SetParent(player.transform, false);
            beamObj.transform.localPosition = new Vector3(0.35f, 1.45f, 0.50f);
            beamObj.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
            Light spot = beamObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1.0f, 0.78f, 0.42f, 1f);
            spot.intensity = 6.5f;
            spot.range = 28f;
            spot.spotAngle = 62f;
            spot.innerSpotAngle = 36f;
        }
    }

    private static Transform FindDeepChild(Transform parent, string partialName)
    {
        foreach (Transform child in parent)
        {
            if (child.name.Contains(partialName)) return child;
            Transform found = FindDeepChild(child, partialName);
            if (found != null) return found;
        }
        return null;
    }

    private void SetupAtmosphereAndURPVolume()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cameraTransform = cam.transform;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.05f, 0.14f, 1f);
            cam.farClipPlane = 250f;

            var urpCam = cam.GetComponent<UniversalAdditionalCameraData>();
            if (urpCam != null)
            {
                urpCam.renderPostProcessing = true;
            }

            // Close, personal behind-the-shoulder framing so The Watcher is large and clear while keeping all 3 lanes visible ahead!
            if (cam.TryGetComponent<CameraFollow>(out var camFollow))
            {
                camFollow.ConfigureChaseSightline(new Vector3(0f, 3.45f, -5.2f), 14f);
            }
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.05f, 0.08f, 0.20f, 1f);
        RenderSettings.fogDensity = 0.0115f;
        RenderSettings.ambientLight = new Color(0.24f, 0.30f, 0.48f, 1f);

        if (Object.FindAnyObjectByType<Volume>() == null)
        {
            GameObject volObj = new GameObject("SoulCatchers_PostProcessVolume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;

            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.88f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.58f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.62f;

            Vignette vig = profile.Add<Vignette>(true);
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.25f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.45f;

            Tonemapping tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            ColorAdjustments ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.overrideState = true;
            ca.postExposure.value = 0.28f;
            ca.contrast.overrideState = true;
            ca.contrast.value = 12f;
            ca.saturation.overrideState = true;
            ca.saturation.value = 10f;

            vol.profile = profile;
        }

        BuildMoonAndCathedralBackdrop();
    }

    private void BuildMoonAndCathedralBackdrop()
    {
        GameObject backdrop = new GameObject("NightCemetery_HorizonBackdrop");
        horizonBackdrop = backdrop.transform;
        horizonBackdrop.position = new Vector3(0f, 0f, 150f);

        // Soft glowing pale-cyan Full Moon sprite + subtle atmospheric halo (NO harsh 3D ball!)
        GameObject moonCoreObj = new GameObject("FullMoonDisc");
        moonCoreObj.transform.SetParent(horizonBackdrop, false);
        moonCoreObj.transform.localPosition = new Vector3(-20f, 34f, 35f);
        moonCoreObj.transform.localScale = Vector3.one * 22f;
        SpriteRenderer moonCore = moonCoreObj.AddComponent<SpriteRenderer>();
        moonCore.sprite = SoulCatchersUITheme.SoftGlowCircleSprite;
        moonCore.color = new Color(0.86f, 0.95f, 1.0f, 0.95f);

        GameObject moonHaloObj = new GameObject("FullMoonHalo");
        moonHaloObj.transform.SetParent(horizonBackdrop, false);
        moonHaloObj.transform.localPosition = new Vector3(-20f, 34f, 36f);
        moonHaloObj.transform.localScale = Vector3.one * 54f;
        SpriteRenderer moonHalo = moonHaloObj.AddComponent<SpriteRenderer>();
        moonHalo.sprite = SoulCatchersUITheme.SoftGlowCircleSprite;
        moonHalo.color = new Color(0.35f, 0.65f, 1.0f, 0.28f);

        // Real 3D Kenney Graveyard Gothic Cathedral silhouette (NO ugly primitive cubes!)
        GameObject cathedralPrefab = Resources.Load<GameObject>("PromoFix/Decor/HorizonCathedral");
        if (cathedralPrefab != null)
        {
            GameObject cathedral = Instantiate(cathedralPrefab, horizonBackdrop);
            cathedral.transform.localPosition = new Vector3(-4f, -1f, 8f);
        }

        // Soft glowing starlight dots using clean SpriteRenderers
        for (int i = 0; i < 28; i++)
        {
            GameObject star = new GameObject($"Star_{i}");
            star.transform.SetParent(horizonBackdrop, false);
            star.transform.localPosition = new Vector3(Random.Range(-85f, 85f), Random.Range(22f, 64f), 45f);
            star.transform.localScale = Vector3.one * Random.Range(0.75f, 1.65f);
            SpriteRenderer sr = star.AddComponent<SpriteRenderer>();
            sr.sprite = SoulCatchersUITheme.SoftGlowCircleSprite;
            sr.color = new Color(0.82f, 0.92f, 1.0f, Random.Range(0.35f, 0.85f));
        }
    }

    private void BuildAmbientSpiritMotes()
    {
        LaneMovement player = Object.FindAnyObjectByType<LaneMovement>();
        if (player == null) return;

        GameObject motesObj = new GameObject("GraveyardSpiritMotes");
        motesObj.transform.position = player.transform.position + new Vector3(0f, 2f, 16f);

        ParticleSystem ps = motesObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 5.0f;
        main.startSpeed = 0.25f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.28f, 0.90f, 1.0f, 0.65f),
            new Color(0.55f, 0.96f, 1.0f, 0.25f));
        main.maxParticles = 70;

        var emission = ps.emission;
        emission.rateOverTime = 14f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(18f, 4.5f, 44f);

        // ALL THREE velocity axes explicitly set to TwoConstants so Unity logs ZERO warnings!
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        vel.y = new ParticleSystem.MinMaxCurve(0.18f, 0.48f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);

        var pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = SoulCatchersUITheme.UrpSoftParticleMaterial;
    }

    private void SetupAudio(GameManager gm)
    {
        AudioSource sfx = gm.GetComponent<AudioSource>();
        if (sfx == null)
        {
            sfx = gm.gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
            sfx.volume = 0.80f;
        }

        GameObject ambObj = new GameObject("NightAmbienceSource");
        ambObj.transform.SetParent(gm.transform, false);
        AudioSource amb = ambObj.AddComponent<AudioSource>();
        amb.playOnAwake = false;
        amb.spatialBlend = 0f;
        amb.loop = true;

        gm.BindRuntimeAudio(
            sfx, amb,
            SoulCatchersAudioSynth.CreateMidnightBellClip(),
            SoulCatchersAudioSynth.CreateSoulPickupClip(),
            SoulCatchersAudioSynth.CreateGameOverClip(),
            SoulCatchersAudioSynth.CreateWhooshClip(upward: false),
            SoulCatchersAudioSynth.CreateWhooshClip(upward: true),
            SoulCatchersAudioSynth.CreateUiHoverClip(),
            SoulCatchersAudioSynth.CreateUiClickClip(),
            SoulCatchersAudioSynth.CreateShieldBreakClip(),
            SoulCatchersAudioSynth.CreateNightWindAmbienceClip(),
            SoulCatchersAudioSynth.CreateRockBashClip());
    }

    private void SetupInfiniteTrackAndSpawners()
    {
        WorldScroller scroller = Object.FindAnyObjectByType<WorldScroller>();
        if (scroller == null) return;

        LaneMovement player = Object.FindAnyObjectByType<LaneMovement>();
        float playerZ = player != null ? player.transform.position.z : 30f;

        // Start slow and comfortable (6.0 m/s) and smoothly ramp up to 20 m/s (with 1:1 sprint animation speedup!)
        scroller.ConfigureRunnerPacing(
            startSpeed: 6.0f,
            accelPerSec: 0.13f,
            minuteStep: 1.5f,
            maxSpeed: 20.0f,
            wrapDespawnZ: playerZ - 65f);

        // 7 seamless 30m tiles starting 60m behind player (-30..+180) so road NEVER vanishes behind or ahead
        scroller.EnsureTileCount(7, firstTileStartZ: playerZ - 60f);

        if (scroller.Tiles != null)
        {
            for (int i = 0; i < scroller.Tiles.Count; i++)
            {
                Transform tile = scroller.Tiles[i];
                if (tile != null && tile.GetComponent<TrackSpawner>() == null)
                {
                    tile.gameObject.AddComponent<TrackSpawner>();
                }
            }
        }
    }

    private void SetupPromoUI(GameManager gm)
    {
        Canvas existingCanvas = Object.FindAnyObjectByType<Canvas>();
        if (existingCanvas != null)
        {
            foreach (Transform child in existingCanvas.transform)
            {
                child.gameObject.SetActive(false);
            }
        }

        GameObject canvasObj = new GameObject("PromoHUD_Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        Color goldColor = new Color(1.0f, 0.78f, 0.25f, 1f);
        Color cyanColor = new Color(0.35f, 0.92f, 1.0f, 1f);
        Color mutedLight = new Color(0.76f, 0.82f, 0.92f, 1f);
        Color darkText = new Color(0.06f, 0.08f, 0.14f, 1f);

        // ============================================================
        // 1. IN-GAME HUD (Exact Dec 16 Minimalist Mockup)
        // ============================================================
        GameObject hudRoot = new GameObject("HUD_Root");
        hudRoot.transform.SetParent(canvasObj.transform, false);
        StretchFull(hudRoot.AddComponent<RectTransform>());

        // Full-screen radial Speed Lines overlay (fades in & flickers automatically during Speed Boost!)
        GameObject speedLinesObj = new GameObject("BoostSpeedLinesOverlay");
        speedLinesObj.transform.SetParent(hudRoot.transform, false);
        StretchFull(speedLinesObj.AddComponent<RectTransform>());
        speedLinesObj.AddComponent<Image>();
        speedLinesObj.AddComponent<SpeedLinesOverlay>();

        RectTransform distPill = CreateSlicedPanel(hudRoot.transform, "DistancePill", SoulCatchersUITheme.DarkPillSprite,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(36f, -30f), new Vector2(248f, 74f));
        CreateIcon(distPill, "FootprintsIcon", SoulCatchersUITheme.FootprintsIconSprite, new Vector2(-82f, 0f), new Vector2(44f, 44f));
        TextMeshProUGUI liveDistText = CreateText(distPill, "LiveDistanceText", "0 m", 34, Color.white, TextAlignmentOptions.MidlineRight,
            new Vector2(24f, 0f), new Vector2(148f, 60f));

        RectTransform pauseBtnRect = CreateSlicedPanel(hudRoot.transform, "PauseButton", SoulCatchersUITheme.DarkPillSprite,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-36f, -30f), new Vector2(74f, 74f));
        Button pauseBtn = pauseBtnRect.gameObject.AddComponent<Button>();
        pauseBtn.onClick.AddListener(gm.TogglePause);
        pauseBtnRect.gameObject.AddComponent<MenuButtonAnimator>().Configure(enableSlide: false);
        CreateText(pauseBtnRect, "PauseIcon", "||", 30, Color.white, TextAlignmentOptions.Center);

        RectTransform soulsPill = CreateSlicedPanel(hudRoot.transform, "SoulsPill", SoulCatchersUITheme.DarkPillSprite,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-124f, -30f), new Vector2(198f, 74f));
        CreateIcon(soulsPill, "GhostIcon", SoulCatchersUITheme.GhostIconSprite, new Vector2(-58f, 0f), new Vector2(44f, 44f));
        TextMeshProUGUI liveSoulsText = CreateText(soulsPill, "LiveSoulsText", "0", 34, Color.white, TextAlignmentOptions.MidlineRight,
            new Vector2(24f, 0f), new Vector2(104f, 60f));

        RectTransform bonusPill = CreateSlicedPanel(hudRoot.transform, "BonusPill", SoulCatchersUITheme.DarkPillSprite,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -30f), new Vector2(390f, 58f));
        TextMeshProUGUI bonusText = CreateText(bonusPill, "BonusText", "", 24, cyanColor, TextAlignmentOptions.Center);

        RectTransform toastBanner = CreateSlicedPanel(hudRoot.transform, "ToastBanner", SoulCatchersUITheme.DarkPillSprite,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -104f), new Vector2(540f, 58f));
        TextMeshProUGUI toastText = CreateText(toastBanner, "ToastText", "", 26, goldColor, TextAlignmentOptions.Center);

        // ============================================================
        // 2. HERO 3D LEFT-ALIGNED ANIMATED MAIN MENU (Uniform Left Rail!)
        // ============================================================
        GameObject mainMenuRoot = new GameObject("MainMenu_HeroRoot");
        mainMenuRoot.transform.SetParent(canvasObj.transform, false);
        StretchFull(mainMenuRoot.AddComponent<RectTransform>());

        GameObject vigObj = new GameObject("LeftGradientVignette");
        vigObj.transform.SetParent(mainMenuRoot.transform, false);
        StretchFull(vigObj.AddComponent<RectTransform>());
        Image vigImg = vigObj.AddComponent<Image>();
        vigImg.sprite = SoulCatchersUITheme.LeftVignetteSprite;
        vigImg.raycastTarget = false;

        // Every single left-menu element uses left-center anchor (0, 0.5) & pivot (0, 0.5) at x = 80!
        const float leftX = 80f;

        CreateLeftAnchoredText(mainMenuRoot.transform, "LogoTitle", "SOUL\nCATCHERS", 68, goldColor,
            new Vector2(leftX, 345f), new Vector2(520f, 170f));
        CreateLeftAnchoredText(mainMenuRoot.transform, "LogoSub", "НІЧНА ЗМІНА  •  00:00", 23, cyanColor,
            new Vector2(leftX + 4f, 232f), new Vector2(460f, 38f));

        RectTransform statsRow = CreateSlicedPanel(mainMenuRoot.transform, "MenuStatsPill", SoulCatchersUITheme.DarkPillSprite,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(leftX, 152f), new Vector2(410f, 66f));
        CreateIcon(statsRow, "MenuGhostIcon", SoulCatchersUITheme.GhostIconSprite, new Vector2(-166f, 0f), new Vector2(36f, 36f));
        menuSoulBankText = CreateText(statsRow, "MenuSoulBankText", "", 22, Color.white, TextAlignmentOptions.MidlineLeft,
            new Vector2(24f, 0f), new Vector2(320f, 50f));

        CreateHeroMenuButton(mainMenuRoot.transform, "Btn_Play", "ГРАТИ", SoulCatchersUITheme.GoldButtonSprite, darkText, goldColor,
            new Vector2(leftX, 38f), new Vector2(410f, 78f), gm.StartRunFromMenu);
        CreateHeroMenuButton(mainMenuRoot.transform, "Btn_Upgrades", "ПОКРАЩЕННЯ", SoulCatchersUITheme.SlateButtonSprite, Color.white, cyanColor,
            new Vector2(leftX, -56f), new Vector2(410f, 68f), () => ToggleSubPanel(upgradesSubPanel));
        CreateHeroMenuButton(mainMenuRoot.transform, "Btn_Controls", "КЕРУВАННЯ", SoulCatchersUITheme.SlateButtonSprite, Color.white, cyanColor,
            new Vector2(leftX, -140f), new Vector2(410f, 68f), () => ToggleSubPanel(controlsSubPanel));
        CreateHeroMenuButton(mainMenuRoot.transform, "Btn_Settings", "НАЛАШТУВАННЯ", SoulCatchersUITheme.SlateButtonSprite, Color.white, cyanColor,
            new Vector2(leftX, -224f), new Vector2(410f, 68f), () => ToggleSubPanel(settingsSubPanel));
        CreateHeroMenuButton(mainMenuRoot.transform, "Btn_Quit", "ВИХІД", SoulCatchersUITheme.SlateButtonSprite, mutedLight, goldColor,
            new Vector2(leftX, -308f), new Vector2(410f, 62f), gm.QuitGame);

        upgradesSubPanel = BuildUpgradesSubPanel(mainMenuRoot.transform, gm, goldColor, darkText);
        controlsSubPanel = BuildControlsSubPanel(mainMenuRoot.transform, goldColor, cyanColor, mutedLight);
        settingsSubPanel = BuildSettingsSubPanel(mainMenuRoot.transform, gm, goldColor);
        RefreshMenuEconomyUI();

        // ============================================================
        // 3. PAUSE OVERLAY
        // ============================================================
        RectTransform pauseOverlay = CreateSolidOverlay(canvasObj.transform, "PausePanel", new Color(0.02f, 0.04f, 0.10f, 0.70f));
        RectTransform pauseCard = CreateSlicedPanel(pauseOverlay, "PauseCard", SoulCatchersUITheme.DarkPillSprite,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(480f, 415f));
        CreateText(pauseCard, "PauseTitle", "ПАУЗА", 42, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 138f), new Vector2(400f, 56f));
        CreateAnimatedButton(pauseCard, "ResumeBtn", "ПРОДОВЖИТИ", SoulCatchersUITheme.GoldButtonSprite, darkText, new Vector2(0f, 42f), new Vector2(320f, 68f), gm.ResumeGame);
        CreateAnimatedButton(pauseCard, "PauseRestartBtn", "ЩЕ РАЗ", SoulCatchersUITheme.SlateButtonSprite, Color.white, new Vector2(0f, -44f), new Vector2(320f, 64f), gm.RestartGame);
        CreateAnimatedButton(pauseCard, "PauseMenuBtn", "МЕНЮ", SoulCatchersUITheme.SlateButtonSprite, Color.white, new Vector2(0f, -126f), new Vector2(320f, 64f), gm.ReturnToMainMenu);

        // ============================================================
        // 4. SHIFT SUMMARY ("ПІДСУМКИ ЗМІНИ" — Exact Dec 16 Mockup)
        // ============================================================
        RectTransform gameOverOverlay = CreateSolidOverlay(canvasObj.transform, "GameOverPanel", new Color(0.02f, 0.04f, 0.10f, 0.58f));
        RectTransform summaryCard = CreateSlicedPanel(gameOverOverlay, "SummaryCard", SoulCatchersUITheme.DarkPillSprite,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(560f, 480f));

        CreateText(summaryCard, "SummaryTitle", "ПІДСУМКИ ЗМІНИ", 38, Color.white, TextAlignmentOptions.Center, new Vector2(0f, 180f), new Vector2(500f, 54f));
        TextMeshProUGUI beatText = CreateText(summaryCard, "BeatText", "", 22, goldColor, TextAlignmentOptions.Center, new Vector2(0f, 132f), new Vector2(480f, 34f));

        RectTransform distBar = CreateSlicedPanel(summaryCard, "FinalDistBar", SoulCatchersUITheme.InsetBarSprite,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 58f), new Vector2(464f, 76f));
        CreateIcon(distBar, "FinalFootIcon", SoulCatchersUITheme.FootprintsIconSprite, new Vector2(-182f, 0f), new Vector2(46f, 46f));
        TextMeshProUGUI finalDistText = CreateText(distBar, "FinalDist", "0 m", 36, Color.white, TextAlignmentOptions.MidlineRight, new Vector2(18f, 0f), new Vector2(360f, 60f));

        RectTransform soulsBar = CreateSlicedPanel(summaryCard, "FinalSoulsBar", SoulCatchersUITheme.InsetBarSprite,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -34f), new Vector2(464f, 76f));
        CreateIcon(soulsBar, "FinalGhostIcon", SoulCatchersUITheme.GhostIconSprite, new Vector2(-182f, 0f), new Vector2(46f, 46f));
        TextMeshProUGUI finalSoulsText = CreateText(soulsBar, "FinalSouls", "+0", 36, Color.white, TextAlignmentOptions.MidlineRight, new Vector2(18f, 0f), new Vector2(360f, 60f));

        TextMeshProUGUI bestDistText = CreateText(summaryCard, "BestDist", "", 20, mutedLight, TextAlignmentOptions.Left, new Vector2(-115f, -96f), new Vector2(225f, 30f));
        TextMeshProUGUI bestSoulsText = CreateText(summaryCard, "BestSouls", "", 20, cyanColor, TextAlignmentOptions.Right, new Vector2(115f, -96f), new Vector2(225f, 30f));

        CreateAnimatedButton(summaryCard, "RestartBtn", "ЩЕ РАЗ", SoulCatchersUITheme.GoldButtonSprite, darkText, new Vector2(-120f, -172f), new Vector2(222f, 74f), gm.RestartGame);
        CreateAnimatedButton(summaryCard, "MenuBtn", "МЕНЮ", SoulCatchersUITheme.SlateButtonSprite, Color.white, new Vector2(120f, -172f), new Vector2(222f, 74f), gm.ReturnToMainMenu);

        gm.BindRuntimeUI(
            mainMenuRoot,
            hudRoot,
            liveDistText,
            liveSoulsText,
            gameOverOverlay.gameObject,
            pauseOverlay.gameObject,
            finalDistText,
            bestDistText,
            finalSoulsText,
            bestSoulsText,
            beatText,
            bonusPill.gameObject,
            bonusText,
            toastBanner.gameObject,
            toastText);
    }

    private GameObject BuildUpgradesSubPanel(Transform parent, GameManager gm, Color gold, Color darkText)
    {
        RectTransform panel = CreateSlicedPanel(parent, "UpgradesSubPanel", SoulCatchersUITheme.DarkPillSprite,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(530f, -85f), new Vector2(470f, 430f));

        CreateText(panel, "UpTitle", "ПОКРАЩЕННЯ ЗА ДУШІ", 28, gold, TextAlignmentOptions.Center, new Vector2(0f, 165f), new Vector2(420f, 46f));

        magnetBtnLabel = CreateAnimatedButton(panel, "UpgradeMagnetBtn", "", SoulCatchersUITheme.SlateButtonSprite, Color.white,
            new Vector2(0f, 72f), new Vector2(405f, 76f), () => { gm.TryUpgradeMagnet(); RefreshMenuEconomyUI(); });

        boostBtnLabel = CreateAnimatedButton(panel, "UpgradeBoostBtn", "", SoulCatchersUITheme.SlateButtonSprite, Color.white,
            new Vector2(0f, -20f), new Vector2(405f, 76f), () => { gm.TryUpgradeBoost(); RefreshMenuEconomyUI(); });

        shieldBtnLabel = CreateAnimatedButton(panel, "BuyShieldBtn", "", SoulCatchersUITheme.GoldButtonSprite, darkText,
            new Vector2(0f, -112f), new Vector2(405f, 76f), () => { gm.TryBuyStartShield(); RefreshMenuEconomyUI(); });

        panel.gameObject.SetActive(false);
        return panel.gameObject;
    }

    private GameObject BuildControlsSubPanel(Transform parent, Color gold, Color cyan, Color muted)
    {
        RectTransform panel = CreateSlicedPanel(parent, "ControlsSubPanel", SoulCatchersUITheme.DarkPillSprite,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(530f, -85f), new Vector2(470f, 430f));

        CreateText(panel, "CtrlTitle", "КЕРУВАННЯ", 30, gold, TextAlignmentOptions.Center, new Vector2(0f, 165f), new Vector2(400f, 46f));
        CreateControlCard(panel, "A / D  або  ← / →", "Миттєва зміна смуги", cyan, muted, new Vector2(0f, 82f));
        CreateControlCard(panel, "SPACE  або  W / ↑", "Стрибок через труни та ями", cyan, muted, new Vector2(0f, -4f));
        CreateControlCard(panel, "S  або  ↓", "Швидкий підкат під арками", cyan, muted, new Vector2(0f, -90f));
        CreateControlCard(panel, "ESC", "Пауза нічної зміни", cyan, muted, new Vector2(0f, -168f));

        panel.gameObject.SetActive(false);
        return panel.gameObject;
    }

    private static void CreateControlCard(Transform parent, string keys, string desc, Color keyColor, Color descColor, Vector2 pos)
    {
        RectTransform bar = CreateSlicedPanel(parent, "Ctrl_" + keys, SoulCatchersUITheme.InsetBarSprite,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(410f, 70f));
        CreateText(bar, "Key", keys, 22, keyColor, TextAlignmentOptions.Center, new Vector2(0f, 14f), new Vector2(380f, 28f));
        CreateText(bar, "Desc", desc, 18, descColor, TextAlignmentOptions.Center, new Vector2(0f, -15f), new Vector2(380f, 26f));
    }

    private GameObject BuildSettingsSubPanel(Transform parent, GameManager gm, Color gold)
    {
        RectTransform panel = CreateSlicedPanel(parent, "SettingsSubPanel", SoulCatchersUITheme.DarkPillSprite,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(530f, -85f), new Vector2(470f, 300f));

        CreateText(panel, "SetTitle", "НАЛАШТУВАННЯ", 30, gold, TextAlignmentOptions.Center, new Vector2(0f, 100f), new Vector2(400f, 46f));
        TextMeshProUGUI volLabel = CreateText(panel, "VolLabel", $"Гучність: {Mathf.RoundToInt(gm.MasterVolume * 100)}%", 24, Color.white,
            TextAlignmentOptions.Center, new Vector2(0f, 30f), new Vector2(380f, 36f));

        CreateAnimatedButton(panel, "VolDown", "- 20%", SoulCatchersUITheme.SlateButtonSprite, Color.white, new Vector2(-100f, -48f), new Vector2(170f, 64f), () =>
        {
            gm.SetMasterVolume(gm.MasterVolume - 0.2f);
            volLabel.text = $"Гучність: {Mathf.RoundToInt(gm.MasterVolume * 100)}%";
            gm.PlayUiClickSfx();
        });
        CreateAnimatedButton(panel, "VolUp", "+ 20%", SoulCatchersUITheme.SlateButtonSprite, Color.white, new Vector2(100f, -48f), new Vector2(170f, 64f), () =>
        {
            gm.SetMasterVolume(gm.MasterVolume + 0.2f);
            volLabel.text = $"Гучність: {Mathf.RoundToInt(gm.MasterVolume * 100)}%";
            gm.PlayUiClickSfx();
        });

        panel.gameObject.SetActive(false);
        return panel.gameObject;
    }

    private void ToggleSubPanel(GameObject target)
    {
        gameManager?.PlayUiClickSfx();
        bool show = target != null && !target.activeSelf;
        if (upgradesSubPanel != null) upgradesSubPanel.SetActive(false);
        if (controlsSubPanel != null) controlsSubPanel.SetActive(false);
        if (settingsSubPanel != null) settingsSubPanel.SetActive(false);
        if (target != null && show)
        {
            target.SetActive(true);
            RefreshMenuEconomyUI();
        }
    }

    private void RefreshMenuEconomyUI()
    {
        if (gameManager == null) return;
        int souls = gameManager.TotalSavedSouls;
        int bestM = PlayerPrefs.GetInt(GameManager.HighScoreKey, 0);

        if (menuSoulBankText != null)
        {
            menuSoulBankText.text = $"{souls} душ   •   Рекорд: {bestM} m";
        }

        if (magnetBtnLabel != null)
        {
            int lvl = gameManager.MagnetLevel;
            magnetBtnLabel.text = lvl >= 4
                ? "МАГНІТ  [МАКС • 19с]"
                : $"МАГНІТ Рів.{lvl} → {lvl + 1}   ({lvl * 25} душ)";
        }

        if (boostBtnLabel != null)
        {
            int lvl = gameManager.BoostLevel;
            boostBtnLabel.text = lvl >= 4
                ? "ПРИСКОРЕННЯ  [МАКС • 9.5с]"
                : $"ПРИСКОРЕННЯ Рів.{lvl} → {lvl + 1}   ({lvl * 25} душ)";
        }

        if (shieldBtnLabel != null)
        {
            shieldBtnLabel.text = gameManager.HasPurchasedStartShield
                ? "СТАРТОВИЙ ЩИТ:  ГОТОВИЙ ✓"
                : "СТАРТОВИЙ ЩИТ   (20 душ)";
        }
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static RectTransform CreateSolidOverlay(Transform parent, string name, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        StretchFull(rt);
        Image img = obj.AddComponent<Image>();
        img.color = color;
        return rt;
    }

    private static RectTransform CreateSlicedPanel(
        Transform parent, string name, Sprite sprite,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPos, Vector2 sizeDelta)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        return rt;
    }

    private static void CreateIcon(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
    }

    private static TextMeshProUGUI CreateLeftAnchoredText(
        Transform parent, string name, string content, float fontSize, Color color,
        Vector2 pos, Vector2 size)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        if (SoulCatchersUITheme.CyrillicFont != null) tmp.font = SoulCatchersUITheme.CyrillicFont;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.fontStyle = FontStyles.Bold;
        return tmp;
    }

    private static TextMeshProUGUI CreateText(
        Transform parent, string name, string content, float fontSize, Color color,
        TextAlignmentOptions align, Vector2? pos = null, Vector2? size = null)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        if (pos.HasValue && size.HasValue)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos.Value;
            rt.sizeDelta = size.Value;
        }
        else
        {
            StretchFull(rt);
        }

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        if (SoulCatchersUITheme.CyrillicFont != null) tmp.font = SoulCatchersUITheme.CyrillicFont;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = align;
        tmp.fontStyle = FontStyles.Bold;
        return tmp;
    }

    private static TextMeshProUGUI CreateHeroMenuButton(
        Transform parent, string name, string label, Sprite sprite, Color textColor, Color accentColor,
        Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rt = CreateSlicedPanel(parent, name, sprite,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), pos, size);

        GameObject barObj = new GameObject("HoverAccentBar");
        barObj.transform.SetParent(rt, false);
        RectTransform barRt = barObj.AddComponent<RectTransform>();
        barRt.anchorMin = new Vector2(0f, 0.18f);
        barRt.anchorMax = new Vector2(0f, 0.82f);
        barRt.pivot = new Vector2(0f, 0.5f);
        barRt.anchoredPosition = new Vector2(10f, 0f);
        barRt.sizeDelta = new Vector2(7f, 0f);
        barObj.AddComponent<Image>().color = accentColor;

        Button btn = rt.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        rt.gameObject.AddComponent<MenuButtonAnimator>().Configure(enableSlide: true, glowBar: barObj);

        return CreateText(rt, "Label", label, 28, textColor, TextAlignmentOptions.MidlineLeft,
            new Vector2(14f, 0f), new Vector2(size.x - 52f, size.y));
    }

    private static TextMeshProUGUI CreateAnimatedButton(
        Transform parent, string name, string label, Sprite sprite, Color textColor,
        Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rt = CreateSlicedPanel(parent, name, sprite,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        Button btn = rt.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        rt.gameObject.AddComponent<MenuButtonAnimator>().Configure(enableSlide: false);
        return CreateText(rt, "Label", label, 23, textColor, TextAlignmentOptions.Center);
    }
}
