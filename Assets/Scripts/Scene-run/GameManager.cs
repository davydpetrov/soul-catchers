using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public static bool ShowMainMenuOnLoad = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticStateOnPlay()
    {
        Instance = null;
        ShowMainMenuOnLoad = true;
    }

    [Header("Distance & Score")]
    [SerializeField] private float scoreMultiplier = 10f;
    [SerializeField] private WorldScroller worldScroller;
    [SerializeField] private TextMeshProUGUI liveScoreText;
    [SerializeField] private TextMeshProUGUI finalScoreText;
    [SerializeField] private TextMeshProUGUI bestScoreText;
    [SerializeField] private TextMeshProUGUI scoreBeatText;

    [Header("Souls (Persistent Currency)")]
    [SerializeField] private TextMeshProUGUI liveSoulsText;
    [SerializeField] private TextMeshProUGUI finalSoulsText;
    [SerializeField] private TextMeshProUGUI bestSoulsText;

    [Header("UI Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject hudRoot;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private TextMeshProUGUI bonusStatusText;
    [SerializeField] private GameObject bonusStatusPill;
    [SerializeField] private TextMeshProUGUI toastText;
    [SerializeField] private GameObject toastBanner;

    [Header("Day/Night Cycle (Night to Dawn on Game Over)")]
    [SerializeField] private Light directionalLight;
    [SerializeField] private bool shiftToDawnOnGameOver = true;
    [SerializeField] private float dawnTransitionDuration = 2.6f;
    [SerializeField] private Color nightLightColor = new Color(0.24f, 0.34f, 0.62f);
    [SerializeField] private Color dawnLightColor = new Color(1.0f, 0.62f, 0.36f);
    [SerializeField] private float nightLightIntensity = 0.62f;
    [SerializeField] private float dawnLightIntensity = 1.50f;

    [Header("Fog Settings")]
    [SerializeField] private Color nightFogColor = new Color(0.05f, 0.08f, 0.20f);
    [SerializeField] private Color dawnFogColor = new Color(0.84f, 0.52f, 0.40f);
    [SerializeField] private float nightFogDensity = 0.0115f;
    [SerializeField] private float dawnFogDensity = 0.008f;

    [Header("Audio (Constant 1.0x Pitch — Wind Howl Only)")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource ambienceSource;
    [SerializeField] private AudioClip midnightBellClip;
    [SerializeField] private AudioClip soulPickupClip;
    [SerializeField] private AudioClip gameOverClip;
    [SerializeField] private AudioClip dodgeClip;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioClip shieldBreakClip;
    [SerializeField] private AudioClip rockBashClip;

    [Header("References")]
    [SerializeField] private LaneMovement playerMovement;
    [SerializeField] private PlayerCollision playerCollision;
    [SerializeField] private CameraFollow cameraFollow;

    private float currentDistance;
    private int runSouls;
    private float gameOverDawnProgress;
    private float gameOverUiDelayRemaining;
    private bool gameOverPanelShown;
    private float magnetRemaining;
    private float toastRemaining;
    private bool isInMainMenu;
    private bool isGameOver;
    private bool isPaused;

    public const string HighScoreKey = "SoulCatchers_HighScore";
    public const string HighSoulsKey = "SoulCatchers_HighSouls";
    public const string TotalSoulsKey = "SoulCatchers_TotalSouls";
    public const string MagnetLevelKey = "SoulCatchers_MagnetLevel";
    public const string BoostLevelKey = "SoulCatchers_BoostLevel";
    public const string StartShieldKey = "SoulCatchers_StartShield";
    public const string MasterVolumeKey = "SoulCatchers_Volume";

    public event Action OnEconomyChanged;

    public int CurrentDistanceMeters => Mathf.FloorToInt(currentDistance);
    public int CurrentSouls => runSouls;
    public int TotalSavedSouls => PlayerPrefs.GetInt(TotalSoulsKey, 0);
    public int MagnetLevel => PlayerPrefs.GetInt(MagnetLevelKey, 1);
    public int BoostLevel => PlayerPrefs.GetInt(BoostLevelKey, 1);
    public bool HasPurchasedStartShield => PlayerPrefs.GetInt(StartShieldKey, 0) == 1;
    public float MasterVolume => PlayerPrefs.GetFloat(MasterVolumeKey, 0.8f);

    public bool IsGameOver => isGameOver;
    public bool IsPaused => isPaused;
    public bool IsInMainMenu => isInMainMenu;
    public bool IsRunning => !isInMainMenu && !isGameOver && !isPaused;
    public bool IsMagnetActive => magnetRemaining > 0f;
    public bool IsSpeedBoostActive => worldScroller != null && worldScroller.IsSpeedBoostActive;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;
        AudioListener.volume = MasterVolume;

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);

        if (worldScroller == null) worldScroller = FindAnyObjectByType<WorldScroller>();
        if (playerMovement == null) playerMovement = FindAnyObjectByType<LaneMovement>();
        if (playerCollision == null) playerCollision = FindAnyObjectByType<PlayerCollision>();
        if (cameraFollow == null) cameraFollow = FindAnyObjectByType<CameraFollow>();
        if (sfxSource == null) sfxSource = GetComponent<AudioSource>();

        if (worldScroller != null)
        {
            worldScroller.OnMinuteSpeedUp += HandleMinuteSpeedUp;
        }

        RenderSettings.fog = true;
        ApplyLighting(0f);
        UpdateHud();
    }

    private void Start()
    {
        SoulCatchersAutoPolish.EnsureApplied(this);
    }

    private void OnDestroy()
    {
        if (worldScroller != null)
        {
            worldScroller.OnMinuteSpeedUp -= HandleMinuteSpeedUp;
        }
    }

    private void Update()
    {
        if (isGameOver)
        {
            if (shiftToDawnOnGameOver && dawnTransitionDuration > 0f && gameOverDawnProgress < 1f)
            {
                gameOverDawnProgress = Mathf.Min(1f, gameOverDawnProgress + Time.unscaledDeltaTime / dawnTransitionDuration);
                ApplyLighting(gameOverDawnProgress);
            }

            // Let the Watchman's trip/head-bonk tumble finish before showing the Shift Summary modal!
            if (!gameOverPanelShown)
            {
                gameOverUiDelayRemaining -= Time.unscaledDeltaTime;
                if (gameOverUiDelayRemaining <= 0f)
                {
                    gameOverPanelShown = true;
                    if (gameOverPanel != null) gameOverPanel.SetActive(true);
                }
            }
            return;
        }

        if (isInMainMenu)
        {
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
        }

        if (isPaused)
        {
            return;
        }

        float rate = worldScroller != null ? worldScroller.CurrentSpeed : scoreMultiplier;
        currentDistance += Time.deltaTime * rate;

        if (magnetRemaining > 0f)
        {
            magnetRemaining = Mathf.Max(0f, magnetRemaining - Time.deltaTime);
        }

        if (toastRemaining > 0f)
        {
            toastRemaining -= Time.deltaTime;
            if (toastRemaining <= 0f && toastBanner != null)
            {
                toastBanner.SetActive(false);
            }
        }

        UpdateHud();
        UpdateBonusIndicator();
    }

    public void EnterMainMenu()
    {
        isInMainMenu = true;
        isGameOver = false;
        isPaused = false;
        Time.timeScale = 1f;

        if (playerMovement != null)
        {
            playerMovement.SetMenuIdleMode(true);
            playerMovement.enabled = false;
        }

        if (cameraFollow != null) cameraFollow.SetMenuMode(true, snapImmediate: true);

        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (hudRoot != null) hudRoot.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void StartRunFromMenu()
    {
        bool comingFromMenu = isInMainMenu;
        isInMainMenu = false;
        isGameOver = false;
        isPaused = false;
        Time.timeScale = 1f;

        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (hudRoot != null) hudRoot.SetActive(true);

        if (playerMovement != null)
        {
            playerMovement.enabled = true;
            playerMovement.SetMenuIdleMode(false);
        }

        if (cameraFollow != null)
        {
            cameraFollow.SetMenuMode(false, snapImmediate: !comingFromMenu);
        }

        if (HasPurchasedStartShield)
        {
            PlayerPrefs.SetInt(StartShieldKey, 0);
            PlayerPrefs.Save();
            if (playerCollision != null) playerCollision.GrantGhostlyShield();
            OnEconomyChanged?.Invoke();
        }

        PlaySfx(midnightBellClip, 0.85f);
        ShowToast("00:00 — НІЧНА ЗМІНА ПОЧАЛАСЬ!", 2.5f);
    }

    public bool TryUpgradeMagnet()
    {
        int lvl = MagnetLevel;
        if (lvl >= 4) return false;
        int cost = lvl * 25;
        if (TotalSavedSouls < cost) return false;

        SpendSouls(cost);
        PlayerPrefs.SetInt(MagnetLevelKey, lvl + 1);
        PlayerPrefs.Save();
        PlayUiClickSfx();
        OnEconomyChanged?.Invoke();
        return true;
    }

    public bool TryUpgradeBoost()
    {
        int lvl = BoostLevel;
        if (lvl >= 4) return false;
        int cost = lvl * 25;
        if (TotalSavedSouls < cost) return false;

        SpendSouls(cost);
        PlayerPrefs.SetInt(BoostLevelKey, lvl + 1);
        PlayerPrefs.Save();
        PlayUiClickSfx();
        OnEconomyChanged?.Invoke();
        return true;
    }

    public bool TryBuyStartShield()
    {
        if (HasPurchasedStartShield) return false;
        const int cost = 20;
        if (TotalSavedSouls < cost) return false;

        SpendSouls(cost);
        PlayerPrefs.SetInt(StartShieldKey, 1);
        PlayerPrefs.Save();
        PlayUiClickSfx();
        OnEconomyChanged?.Invoke();
        return true;
    }

    private void SpendSouls(int amount)
    {
        int current = Mathf.Max(0, TotalSavedSouls - amount);
        PlayerPrefs.SetInt(TotalSoulsKey, current);
    }

    public void SetMasterVolume(float vol)
    {
        vol = Mathf.Clamp01(vol);
        PlayerPrefs.SetFloat(MasterVolumeKey, vol);
        PlayerPrefs.Save();
        AudioListener.volume = vol;
    }

    private void HandleMinuteSpeedUp(int minute)
    {
        PlaySfx(midnightBellClip, 0.7f);
        ShowToast($"ШВИДШЕ!  ХВИЛИНА {minute}", 2.6f);
    }

    public void ActivateSoulMagnet()
    {
        float duration = 7f + MagnetLevel * 3f;
        magnetRemaining = Mathf.Max(magnetRemaining, duration);
        PlaySfx(soulPickupClip, 0.9f);
        ShowToast($"МАГНІТ ДЛЯ ДУШ ({Mathf.RoundToInt(duration)}с)!", 2.0f);
    }

    public void ActivateSpeedBoost()
    {
        float duration = 3.5f + BoostLevel * 1.5f;
        if (worldScroller != null)
        {
            worldScroller.ApplySpeedBoost(1.45f, duration);
        }
        PlaySfx(soulPickupClip, 0.9f);
        ShowToast($"ПРИСКОРЕННЯ ({duration:0.#}с)!", 2.0f);
    }

    public void ActivateGhostlyShield()
    {
        if (playerCollision != null)
        {
            playerCollision.GrantGhostlyShield();
        }
        PlaySfx(soulPickupClip, 0.9f);
        ShowToast("ПРИМАРНИЙ ЩИТ АКТИВОВАНО!", 2.0f);
    }

    public void ShowToast(string message, float duration = 2.0f)
    {
        if (toastBanner == null || toastText == null) return;
        toastText.text = message;
        toastBanner.SetActive(true);
        toastRemaining = duration;
    }

    private void UpdateBonusIndicator()
    {
        if (bonusStatusPill == null || bonusStatusText == null) return;

        string status = "";
        if (playerCollision != null && playerCollision.HasGhostlyShield) status += "ЩИТ   ";
        if (magnetRemaining > 0f) status += $"МАГНІТ {Mathf.CeilToInt(magnetRemaining)}с   ";
        if (worldScroller != null && worldScroller.IsSpeedBoostActive) status += $"БУСТ {Mathf.CeilToInt(worldScroller.SpeedBoostRemaining)}с";

        bool hasAny = !string.IsNullOrEmpty(status);
        bonusStatusPill.SetActive(hasAny);
        if (hasAny) bonusStatusText.text = status.Trim();
    }

    private void UpdateHud()
    {
        if (liveScoreText != null) liveScoreText.text = $"{Mathf.FloorToInt(currentDistance)} m";
        if (liveSoulsText != null) liveSoulsText.text = runSouls.ToString();
    }

    public void AddSoul(int amount = 1)
    {
        if (!IsRunning) return;

        int added = Mathf.Max(1, amount);
        runSouls += added;
        PlayerPrefs.SetInt(TotalSoulsKey, TotalSavedSouls + added);

        // Strictly natural 1.0x pitch — no pitch shifting!
        PlaySfx(soulPickupClip, 0.80f);
        UpdateHud();
    }

    public void TogglePause()
    {
        if (isGameOver || isInMainMenu) return;
        if (isPaused) ResumeGame();
        else PauseGame();
    }

    public void PauseGame()
    {
        if (isGameOver || isPaused || isInMainMenu) return;
        isPaused = true;
        Time.timeScale = 0f;
        playerMovement?.SetPausedPose(true);
        PlayUiClickSfx();
        if (pausePanel != null) pausePanel.SetActive(true);
    }

    public void ResumeGame()
    {
        if (!isPaused) return;
        isPaused = false;
        Time.timeScale = 1f;
        playerMovement?.SetPausedPose(false);
        PlayUiClickSfx();
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    private void ApplyLighting(float t)
    {
        if (directionalLight != null)
        {
            directionalLight.color = Color.Lerp(nightLightColor, dawnLightColor, t);
            directionalLight.intensity = Mathf.Lerp(nightLightIntensity, dawnLightIntensity, t);
            directionalLight.transform.rotation = Quaternion.Euler(Mathf.Lerp(20f, 34f, t), -28f, 0f);
        }

        RenderSettings.fogColor = Color.Lerp(nightFogColor, dawnFogColor, t);
        RenderSettings.fogDensity = Mathf.Lerp(nightFogDensity, dawnFogDensity, t);
    }

    public void PlaySfx(AudioClip clip, float volume = 0.75f)
    {
        if (sfxSource == null || clip == null) return;
        sfxSource.pitch = 1f;
        sfxSource.PlayOneShot(clip, volume);
    }

    public void PlayDodgeSfx() => PlaySfx(dodgeClip, 0.45f);
    public void PlayJumpSfx() => PlaySfx(jumpClip, 0.50f);
    public void PlayUiHoverSfx() => PlaySfx(hoverClip, 0.35f);
    public void PlayUiClickSfx() => PlaySfx(clickClip, 0.55f);
    public void PlayShieldBreakSfx() => PlaySfx(shieldBreakClip, 0.75f);

    public void PlayRockBashSmash()
    {
        PlaySfx(rockBashClip, 0.92f);
        cameraFollow?.TriggerImpactShake(0.18f, 0.16f);
    }

    public void TriggerGameOver()
    {
        TriggerGameOver(CrashKind.TrippedForward);
    }

    public void TriggerGameOver(CrashKind crashKind)
    {
        if (isGameOver || isInMainMenu) return;

        isGameOver = true;
        isPaused = false;
        gameOverDawnProgress = 0f;
        gameOverPanelShown = false;
        gameOverUiDelayRemaining = 0.90f;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (toastBanner != null) toastBanner.SetActive(false);
        if (bonusStatusPill != null) bonusStatusPill.SetActive(false);

        if (playerMovement != null)
        {
            float floorY = playerMovement.GroundY;
            playerMovement.enabled = false;

            PlayerCrashSequence crash = playerMovement.GetComponent<PlayerCrashSequence>();
            if (crash == null) crash = playerMovement.gameObject.AddComponent<PlayerCrashSequence>();
            crash.PlayCrash(crashKind, floorY);
        }

        cameraFollow?.TriggerImpactShake(0.32f, 0.24f);
        PlaySfx(gameOverClip, 0.85f);

        int finalScore = Mathf.FloorToInt(currentDistance);
        int savedBest = PlayerPrefs.GetInt(HighScoreKey, 0);
        bool isNewRecord = finalScore > savedBest;

        if (finalScore > savedBest)
        {
            savedBest = finalScore;
            PlayerPrefs.SetInt(HighScoreKey, savedBest);
        }

        int savedBestSouls = PlayerPrefs.GetInt(HighSoulsKey, 0);
        if (runSouls > savedBestSouls)
        {
            savedBestSouls = runSouls;
            PlayerPrefs.SetInt(HighSoulsKey, savedBestSouls);
        }

        PlayerPrefs.Save();

        if (finalScoreText != null) finalScoreText.text = $"{finalScore} m";
        if (bestScoreText != null) bestScoreText.text = $"Рекорд: {savedBest} m";
        if (finalSoulsText != null) finalSoulsText.text = $"+{runSouls}";
        if (bestSoulsText != null) bestSoulsText.text = $"Банк душ: {TotalSavedSouls}";

        if (scoreBeatText != null)
        {
            scoreBeatText.text = isNewRecord ? "НОВИЙ РЕКОРД ЗМІНИ!" : $"Найкращий забіг: {savedBest} m";
            scoreBeatText.color = isNewRecord ? new Color(1.0f, 0.80f, 0.28f) : new Color(0.70f, 0.78f, 0.90f);
        }
    }

    public void BindRuntimeUI(
        GameObject menuPanel,
        GameObject hudContainer,
        TextMeshProUGUI liveDist,
        TextMeshProUGUI liveSouls,
        GameObject newGameOverPanel,
        GameObject newPausePanel,
        TextMeshProUGUI finalDist,
        TextMeshProUGUI bestDist,
        TextMeshProUGUI finalSouls,
        TextMeshProUGUI bestSouls,
        TextMeshProUGUI beatText,
        GameObject bonusPill,
        TextMeshProUGUI bonusText,
        GameObject toastObj,
        TextMeshProUGUI toastLabel)
    {
        if (gameOverPanel != null && gameOverPanel != newGameOverPanel)
        {
            gameOverPanel.SetActive(false);
        }

        mainMenuPanel = menuPanel;
        hudRoot = hudContainer;
        liveScoreText = liveDist;
        liveSoulsText = liveSouls;
        gameOverPanel = newGameOverPanel;
        pausePanel = newPausePanel;
        finalScoreText = finalDist;
        bestScoreText = bestDist;
        finalSoulsText = finalSouls;
        bestSoulsText = bestSouls;
        scoreBeatText = beatText;
        bonusStatusPill = bonusPill;
        bonusStatusText = bonusText;
        toastBanner = toastObj;
        toastText = toastLabel;

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (bonusStatusPill != null) bonusStatusPill.SetActive(false);
        if (toastBanner != null) toastBanner.SetActive(false);

        UpdateHud();

        if (ShowMainMenuOnLoad) EnterMainMenu();
        else StartRunFromMenu();
    }

    public void BindRuntimeAudio(
        AudioSource sfx, AudioSource ambience,
        AudioClip bell, AudioClip pickup, AudioClip gameOver,
        AudioClip dodge, AudioClip jump, AudioClip hover, AudioClip click, AudioClip shieldBreak,
        AudioClip windLoop, AudioClip rockBash = null)
    {
        if (sfxSource == null) sfxSource = sfx;
        if (ambienceSource == null) ambienceSource = ambience;
        if (midnightBellClip == null) midnightBellClip = bell;
        if (soulPickupClip == null) soulPickupClip = pickup;
        if (gameOverClip == null) gameOverClip = gameOver;
        if (dodgeClip == null) dodgeClip = dodge;
        if (jumpClip == null) jumpClip = jump;
        if (hoverClip == null) hoverClip = hover;
        if (clickClip == null) clickClip = click;
        if (shieldBreakClip == null) shieldBreakClip = shieldBreak;
        if (rockBashClip == null) rockBashClip = rockBash;

        if (ambienceSource != null && windLoop != null && !ambienceSource.isPlaying)
        {
            ambienceSource.clip = windLoop;
            ambienceSource.loop = true;
            ambienceSource.volume = 0.42f;
            ambienceSource.Play();
        }
    }

    public void RestartGame()
    {
        PlayUiClickSfx();
        ShowMainMenuOnLoad = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        PlayUiClickSfx();
        ShowMainMenuOnLoad = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        PlayUiClickSfx();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
