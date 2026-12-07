using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Complete Game State Machine & Screen Architecture for Baía do Avesso:
/// - TitleMenu (Live real-time camera orbiting the bay + Logo + Play/Continue + Chapters + Settings + Credits + Quit)
/// - Playing (Active chapter timer/patience & gameplay HUD)
/// - Paused (60% dim overlay, Time.timeScale = 0, Continue, Restart Chapter, Controls Guide, Settings, Main Menu)
/// - ChapterVictory (Animated confetti, 1-3 stars, coins/deliveries/decoration bonus summary, Next/Replay/Menu)
/// - GameOver (Themed closed-cart fail screen, clear reason, zero-friction Retry Chapter / Menu)
/// </summary>
public sealed class GirlPowerOrla3DGameFlow : MonoBehaviour
{
    public enum GameState
    {
        TitleMenu,
        Playing,
        Paused,
        ChapterVictory,
        GameOver
    }

    public enum TouchControlMode
    {
        Auto = 0,
        AlwaysHide = 1,
        AlwaysShow = 2
    }

    private enum SubModal
    {
        None,
        Chapters,
        Settings,
        ControlsGuide,
        Credits,
        ParentsArea,
        ConfirmAction,
        Customize
    }

    private sealed class ConfettiPiece
    {
        public float x;
        public float y;
        public float vx;
        public float vy;
        public float size;
        public Color color;
    }

    [Header("Connected Systems")]
    public Camera sceneCamera;
    public GirlPowerOrla3DFirstDelivery storyController;
    public GirlPowerOrla3DLifeActivities lifeActivities;
    public GirlPowerOrla3DMegaSystems megaSystems;
    public GirlPowerOrla3DCardapioUI cardapioUI;
    public GirlPowerOrla3DThiefDetective thiefDetective;
    public GirlPowerOrla3DAmbient ambientController;
    public GirlPowerOrla3DAudio audioController;
    public GirlPowerOrla3DDialogue dialogueController;
    public GirlPowerOrla3DPhotoOverlay photoOverlay;
    public GirlPowerOrla3DCharacterAnimator characterAnimator;

    [Header("Chapter Timer Settings")]
    public bool challengeTimerEnabled = true;
    public float chapter1TimeLimit = 150f;
    public float chapter2TimeLimit = 165f;
    public float chapter3TimeLimit = 150f;

    public GameState CurrentState { get; private set; } = GameState.TitleMenu;
    public TouchControlMode ControlMode { get; private set; } = TouchControlMode.Auto;
    public int LanguageIndex { get; private set; } // 0=PT, 1=EN, 2=ES
    public bool IsEnglish => LanguageIndex == 1;
    public bool IsSpanish => LanguageIndex == 2;
    public bool FreePlayKidsMode { get; private set; }
    public int SessionLimitMinutes { get; private set; } // 0=Unlimited, 15, 30, 45
    private float sessionElapsedSeconds;
    private bool sessionBreakShowing;
    public float ChapterTimeRemaining { get; private set; }
    public float ChapterTimeMax { get; private set; }
    public bool HasActiveTimer => !FreePlayKidsMode && challengeTimerEnabled && ChapterTimeMax > 1f && CurrentState == GameState.Playing;

    public bool IsPlaying => CurrentState == GameState.Playing;

    private SubModal activeModal = SubModal.None;
    private GirlPowerOrla3DPlayerCustomizer playerCustomizer;
    private System.Action pendingStartAfterCustomize;
    private float menuOrbitClock;
    private int chapterCoinsStart;
    private int chapterPaintStart;
    private string chapterSaveSnapshot = "";
    private string[] chapterBagSnapshot;

    // Victory / Game Over data
    private int summaryChapter = 1;
    private string summaryTitle = "";
    private string summaryFailReason = "";
    private int summaryStars = 3;
    private bool detectiveVictory;
    private int summaryCoinsEarned;
    private int summaryDeliveries;
    private int summaryDecorBonus;
    private float summaryTimeLeft;
    private readonly List<ConfettiPiece> confetti = new List<ConfettiPiece>(70);
    private Texture2D whitePx;
    private string quitFeedback = "";
    private float quitFeedbackTimer;
    private string pendingConfirmTitle = "";
    private string pendingConfirmBody = "";
    private System.Action pendingConfirmCallback;

    private static Rect GetGuiSafeArea()
    {
        Rect sa = Screen.safeArea;
        if (sa.width < 100f || sa.height < 100f)
            return new Rect(0f, 0f, Screen.width, Screen.height);
        return new Rect(sa.x, Screen.height - (sa.y + sa.height), sa.width, sa.height);
    }

    private bool HasSavedProgress()
    {
        return PlayerPrefs.HasKey("BaiaDoAvesso_v4_Phase") && PlayerPrefs.GetInt("BaiaDoAvesso_v4_Phase", 0) > 0;
    }

    private void RequestConfirmation(string title, string body, System.Action onConfirm)
    {
        pendingConfirmTitle = title;
        pendingConfirmBody = body;
        pendingConfirmCallback = onConfirm;
        activeModal = SubModal.ConfirmAction;
    }

    private const string PrefPrefix = "BaiaFlow_v1_";

    private void Awake()
    {
        LoadUserPreferences();
        // Smooth thermal-friendly 60 FPS cap for Android/iOS mobile play
        if (Application.isMobilePlatform)
            QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }

    private void Start()
    {
        if (sceneCamera == null) sceneCamera = Camera.main;
        if (characterAnimator == null) characterAnimator = FindObjectOfType<GirlPowerOrla3DCharacterAnimator>();
        playerCustomizer = FindObjectOfType<GirlPowerOrla3DPlayerCustomizer>();
        if (playerCustomizer == null) playerCustomizer = gameObject.AddComponent<GirlPowerOrla3DPlayerCustomizer>();
        if (sceneCamera != null)
        {
            sceneCamera.fieldOfView = 48f;
            sceneCamera.depthTextureMode |= DepthTextureMode.Depth;
            GirlPowerOrla3DCameraPost cameraPost = sceneCamera.GetComponent<GirlPowerOrla3DCameraPost>();
            if (cameraPost != null)
            {
                cameraPost.contrast = 1.07f;
                cameraPost.saturation = 1.10f;
                cameraPost.vignetteStrength = 0.10f;
            }
        }
        GirlPowerOrla3DOcclusionFader occlusionFader = FindObjectOfType<GirlPowerOrla3DOcclusionFader>();
        if (occlusionFader != null) occlusionFader.cutoutRadius = 1.45f;
        EnterTitleMenu();
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    private void LoadUserPreferences()
    {
        ControlMode = (TouchControlMode)Mathf.Clamp(PlayerPrefs.GetInt(PrefPrefix + "TouchMode", 0), 0, 2);
        challengeTimerEnabled = PlayerPrefs.GetInt(PrefPrefix + "TimerOn", 1) == 1;
        LanguageIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefPrefix + "LangIdx", 0), 0, 2);
        FreePlayKidsMode = PlayerPrefs.GetInt(PrefPrefix + "KidsFreePlay", 0) == 1;
        SessionLimitMinutes = PlayerPrefs.GetInt(PrefPrefix + "SessionLimit", 0);
        GirlPowerOrla3DLocalization.Lang = LanguageIndex;
    }

    private void SaveUserPreferences()
    {
        GirlPowerOrla3DLocalization.Lang = LanguageIndex;
        PlayerPrefs.SetInt(PrefPrefix + "TouchMode", (int)ControlMode);
        PlayerPrefs.SetInt(PrefPrefix + "TimerOn", challengeTimerEnabled ? 1 : 0);
        PlayerPrefs.SetInt(PrefPrefix + "LangIdx", LanguageIndex);
        PlayerPrefs.SetInt(PrefPrefix + "KidsFreePlay", FreePlayKidsMode ? 1 : 0);
        PlayerPrefs.SetInt(PrefPrefix + "SessionLimit", SessionLimitMinutes);
        PlayerPrefs.Save();
    }

    public int GetChapterBestStars(int chapter)
    {
        return PlayerPrefs.GetInt(PrefPrefix + "Stars_Ch" + chapter, 0);
    }

    private void SaveChapterBestStars(int chapter, int stars)
    {
        int prev = GetChapterBestStars(chapter);
        if (stars > prev)
        {
            PlayerPrefs.SetInt(PrefPrefix + "Stars_Ch" + chapter, stars);
            PlayerPrefs.Save();
        }
    }

    public void EnterTitleMenu()
    {
        Time.timeScale = 1f;
        CurrentState = GameState.TitleMenu;
        activeModal = SubModal.None;
        detectiveVictory = false;
        summaryFailReason = "";
        summaryTitle = "";
        summaryChapter = 1;
        summaryStars = 0;
        summaryCoinsEarned = 0;
        summaryDeliveries = 0;
        summaryDecorBonus = 0;
        summaryTimeLeft = 0f;
        confetti.Clear();
        CloseAllBlockingUI();
        if (ambientController != null)
            ambientController.ApplyTimePreset(GirlPowerOrla3DAmbient.TimePreset.FimDeTarde);
    }

    public void StartOrContinueGame()
    {
        activeModal = SubModal.None;
        detectiveVictory = false;
        summaryFailReason = "";
        confetti.Clear();
        CloseAllBlockingUI();
        Time.timeScale = 1f;
        CurrentState = GameState.Playing;
        int chap = storyController != null ? storyController.GetCurrentChapterNumber() : 1;
        BeginChapterTimer(chap);
        if (audioController != null) audioController.PlayChime();
    }

    public void StartChapter(int chapterNumber)
    {
        int clampedChapter = Mathf.Clamp(chapterNumber, 1, 4);
        activeModal = SubModal.None;
        detectiveVictory = false;
        summaryFailReason = "";
        confetti.Clear();
        CloseAllBlockingUI();
        Time.timeScale = 1f;
        if (storyController != null)
            storyController.JumpToChapter(clampedChapter);
        if (thiefDetective != null)
            thiefDetective.ResetSession();
        CurrentState = GameState.Playing;
        BeginChapterTimer(clampedChapter);
        if (audioController != null) audioController.PlayChime();
    }

    public void RestartCurrentChapter()
    {
        int chap = storyController != null ? storyController.GetCurrentChapterNumber() : summaryChapter;
        RestartChapter(chap);
    }

    public void RestartChapter(int chapterNumber)
    {
        // Restore attempt-scoped inventory and progression before rebuilding the chapter state.
        if (megaSystems != null) megaSystems.RestoreChapterAttemptSnapshot(chapterSaveSnapshot);
        if (lifeActivities != null)
        {
            lifeActivities.SetCoinsDirect(chapterCoinsStart);
            lifeActivities.RestoreBagItemsForChapterAttempt(chapterBagSnapshot);
        }
        if (megaSystems != null)
        {
            megaSystems.Data.coins = chapterCoinsStart;
            megaSystems.SaveJson();
        }
        StartChapter(Mathf.Clamp(chapterNumber, 1, 4));
    }

    private void CloseAllBlockingUI()
    {
        if (dialogueController != null) dialogueController.CloseImmediate();
        if (photoOverlay != null) photoOverlay.Close();
        if (cardapioUI != null && cardapioUI.IsOpen) cardapioUI.Close();
        if (megaSystems != null && megaSystems.IsAnyModalOpen) megaSystems.CloseModal();
    }

    public void TogglePause()
    {
        if (CurrentState == GameState.Playing)
        {
            CurrentState = GameState.Paused;
            activeModal = SubModal.None;
            Time.timeScale = 0f;
            if (audioController != null) audioController.PlayChime();
        }
        else if (CurrentState == GameState.Paused)
        {
            ResumeGame();
        }
    }

    public void ResumeGame()
    {
        if (CurrentState != GameState.Paused) return;
        activeModal = SubModal.None;
        Time.timeScale = 1f;
        CurrentState = GameState.Playing;
        if (audioController != null) audioController.PlayChime();
    }

    public void BeginChapterTimer(int chapterNumber)
    {
        chapterCoinsStart = lifeActivities != null ? lifeActivities.Coins : 0;
        chapterBagSnapshot = lifeActivities != null ? lifeActivities.CaptureBagItemsForChapterAttempt() : null;
        chapterSaveSnapshot = megaSystems != null ? megaSystems.CaptureChapterAttemptSnapshot() : "";
        chapterPaintStart = (lifeActivities != null && lifeActivities.paintSystem != null)
            ? lifeActivities.paintSystem.StreetTilesPainted
            : 0;

        switch (chapterNumber)
        {
            case 1: ChapterTimeMax = chapter1TimeLimit; break; // 2:30 para montar, decorar e entregar com calma (Modo Livre desativa o relógio!)
            case 2: ChapterTimeMax = chapter2TimeLimit; break;
            case 3: ChapterTimeMax = chapter3TimeLimit; break;
            default: ChapterTimeMax = 0f; break; // Chapter 4 Finale is free cozy celebration
        }
        ChapterTimeRemaining = ChapterTimeMax;
    }

    public void StartOptionalQuickDeliveryTimer(float seconds = 95f)
    {
        if (FreePlayKidsMode) return;
        ChapterTimeMax = Mathf.Max(20f, seconds);
        ChapterTimeRemaining = ChapterTimeMax;
    }

    public void TriggerChapterVictory(int completedChapter, string chapterTitle, int deliveriesCount, int decorBonus)
    {
        if (CurrentState != GameState.Playing) return;

        Time.timeScale = 1f;
        CurrentState = GameState.ChapterVictory;
        activeModal = SubModal.None;

        summaryChapter = completedChapter;
        summaryTitle = chapterTitle;
        detectiveVictory = false;
        summaryDeliveries = deliveriesCount;

        int currentCoins = lifeActivities != null ? lifeActivities.Coins : 0;
        int currentPaint = (lifeActivities != null && lifeActivities.paintSystem != null)
            ? lifeActivities.paintSystem.StreetTilesPainted
            : 0;
        int paintDiff = Mathf.Max(0, currentPaint - chapterPaintStart);

        summaryDecorBonus = decorBonus + paintDiff * 2;
        int rewardCoins = 20 + completedChapter * 10 + summaryDecorBonus;
        if (lifeActivities != null) lifeActivities.AddCoins(rewardCoins);
        summaryCoinsEarned = Mathf.Max(rewardCoins, (currentCoins + rewardCoins) - chapterCoinsStart);
        summaryTimeLeft = ChapterTimeRemaining;

        // Calculate 1 to 3 stars based on remaining time ratio + decoration bonus
        if (ChapterTimeMax > 1f && challengeTimerEnabled)
        {
            float ratio = ChapterTimeRemaining / ChapterTimeMax;
            if (ratio >= 0.42f || (ratio >= 0.30f && summaryDecorBonus >= 10)) summaryStars = 3;
            else if (ratio >= 0.18f) summaryStars = 2;
            else summaryStars = 1;
        }
        else
        {
            summaryStars = 3;
        }

        SaveChapterBestStars(completedChapter, summaryStars);
        SpawnVictoryConfetti();
        if (characterAnimator != null) characterAnimator.TriggerCelebration();
        if (audioController != null) audioController.PlayVictoryFanfare();
    }

    public void TriggerDetectiveVictory(int detectivePoints, int arrestsPrevented, int coinsEarned)
    {
        if (CurrentState != GameState.Playing) return;

        Time.timeScale = 1f;
        CurrentState = GameState.ChapterVictory;
        activeModal = SubModal.None;

        detectiveVictory = true;
        summaryChapter = storyController != null ? storyController.GetCurrentChapterNumber() : 1;
        summaryTitle = GirlPowerOrla3DLocalization.T(
            "ORLA DAS FADAS EM PAZ! Pipoca & Guardiã da Orla venceram! (" + detectivePoints + " pts)",
            "ORLA DAS FADAS AT PEACE! Pipoca & Bay Guardian won! (" + detectivePoints + " pts)",
            "¡ORLA DAS FADAS EN PAZ! ¡Pipoca y la Guardiana ganaron! (" + detectivePoints + " pts)");
        summaryDeliveries = arrestsPrevented;
        summaryDecorBonus = detectivePoints;
        summaryCoinsEarned = coinsEarned;
        summaryTimeLeft = ChapterTimeRemaining;
        summaryStars = 3;

        SpawnVictoryConfetti();
        if (characterAnimator != null) characterAnimator.TriggerCelebration();
        if (audioController != null) audioController.PlayVictoryFanfare();
    }

    public void TriggerGameOver(string reason)
    {
        if (CurrentState != GameState.Playing) return;

        CurrentState = GameState.GameOver;
        activeModal = SubModal.None;
        summaryChapter = Mathf.Clamp(storyController != null ? storyController.GetCurrentChapterNumber() : 1, 1, 4);
        summaryFailReason = reason;
        Time.timeScale = 0f;

        CloseAllBlockingUI();
        if (audioController != null) audioController.PlayFailChime();
    }

    private void Update()
    {
        if (quitFeedbackTimer > 0f)
            quitFeedbackTimer = Mathf.Max(0f, quitFeedbackTimer - Time.unscaledDeltaTime);

        Keyboard keys = Keyboard.current;
        if (keys != null && keys.escapeKey.wasPressedThisFrame)
        {
            if (activeModal != SubModal.None)
            {
                activeModal = SubModal.None;
            }
            else if (CurrentState == GameState.Playing)
            {
                bool blockingPopup = (dialogueController != null && dialogueController.IsOpen)
                    || (photoOverlay != null && photoOverlay.IsShowing)
                    || (lifeActivities != null && lifeActivities.IsShopMenuOpen)
                    || (cardapioUI != null && cardapioUI.IsOpen)
                    || (megaSystems != null && megaSystems.IsAnyModalOpen)
                    || (storyController != null && storyController.HasChoiceMenuOpen);
                if (!blockingPopup)
                    TogglePause();
            }
            else if (CurrentState == GameState.Paused)
            {
                ResumeGame();
            }
        }

        if (CurrentState == GameState.TitleMenu)
        {
            UpdateTitleOrbitCamera(Time.deltaTime);
        }
        else if (CurrentState == GameState.Playing)
        {
            // GirlPowerOrla3DFirstDelivery.FollowAnimalCrossingCamera is the single SmoothDamp gameplay camera owner (zero dual-camera fighting!)
            UpdateChapterTimer(Time.deltaTime);
            if (SessionLimitMinutes > 0 && !sessionBreakShowing)
            {
                sessionElapsedSeconds += Time.unscaledDeltaTime;
                if (sessionElapsedSeconds >= SessionLimitMinutes * 60f)
                {
                    sessionBreakShowing = true;
                    Time.timeScale = 0f;
                }
            }
        }
        else if (CurrentState == GameState.ChapterVictory)
        {
            UpdateVictoryConfetti(Time.unscaledDeltaTime);
        }
    }

    private void UpdateTitleOrbitCamera(float dt)
    {
        if (sceneCamera == null) return;
        menuOrbitClock += dt * 0.18f;
        // Close, vivid showcase placing Protagonist + Strawberry-Pink Ice Cream Cart + Customer cleanly on the RIGHT HALF of the screen,
        // leaving the LEFT column open for Title + Tagline + Primary Button!
        Vector3 heroMid = new Vector3(0.0f, 0.90f, -2.75f);
        if (storyController != null && storyController.cart != null && storyController.player != null)
        {
            Vector3 mid = (storyController.player.position + storyController.cart.position) * 0.5f;
            heroMid = new Vector3(mid.x, 0.90f, mid.z + 0.10f);
        }
        // Frame Protagonist + Pet + Full Cart on the right with clear right margin and keep foreground heads out of bottom-left!
        Vector3 lookAt = new Vector3(heroMid.x - 1.20f, 1.05f, heroMid.z + 0.35f);
        float cx = lookAt.x + Mathf.Sin(menuOrbitClock) * 0.30f;
        float cz = heroMid.z - 6.35f + Mathf.Cos(menuOrbitClock * 0.7f) * 0.14f;
        float cy = 2.65f + Mathf.Sin(menuOrbitClock * 1.1f) * 0.12f;
        Vector3 targetPos = new Vector3(cx, cy, cz);
        sceneCamera.transform.position = Vector3.Lerp(sceneCamera.transform.position, targetPos, 1f - Mathf.Exp(-2.8f * dt));
        sceneCamera.fieldOfView = Mathf.Lerp(sceneCamera.fieldOfView, 41f, 1f - Mathf.Exp(-3.0f * dt));
        Vector3 toLook = lookAt - sceneCamera.transform.position;
        if (toLook.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(toLook.normalized, Vector3.up);
            sceneCamera.transform.rotation = Quaternion.Slerp(sceneCamera.transform.rotation, targetRot, 1f - Mathf.Exp(-2.8f * dt));
        }
    }

    private void UpdateChapterTimer(float dt)
    {
        if (FreePlayKidsMode || !challengeTimerEnabled || ChapterTimeMax <= 1f) return;
        // Pause timer gently while reading story dialogues, viewing Polaroid, or assembling an order at the cart!
        if (dialogueController != null && dialogueController.IsOpen) return;
        if (photoOverlay != null && photoOverlay.IsShowing) return;
        if (storyController != null && storyController.IsAssemblingOrder) return;

        ChapterTimeRemaining -= dt;
        if (ChapterTimeRemaining <= 0f)
        {
            ChapterTimeRemaining = 0f;
            // If an optional timed delivery expires while carrying an order, let the player remake it at the cart without losing session progress!
            if (storyController != null && storyController.TryResetMeltedDeliveryOrder())
            {
                ChapterTimeMax = 0f;
                if (audioController != null) audioController.PlayFailChime();
                return;
            }

            string reason = storyController != null
                ? storyController.GetMatchingTimeoutFailReason(IsEnglish)
                : (IsEnglish
                    ? "Sunset arrived before you completed the current objective!"
                    : "O expediente acabou antes de você concluir o objetivo atual!");

            TriggerGameOver(reason);
        }
    }

    private void SpawnVictoryConfetti()
    {
        confetti.Clear();
        Color[] cols =
        {
            new Color(1.00f, 0.82f, 0.28f),
            new Color(0.95f, 0.42f, 0.58f),
            new Color(0.32f, 0.82f, 0.74f),
            new Color(0.50f, 0.78f, 0.98f),
            new Color(0.98f, 0.96f, 0.86f)
        };
        for (int i = 0; i < 65; i++)
        {
            confetti.Add(new ConfettiPiece
            {
                x = Random.Range(0f, Screen.width),
                y = Random.Range(-Screen.height * 0.5f, 0f),
                vx = Random.Range(-45f, 45f),
                vy = Random.Range(110f, 240f),
                size = Random.Range(8f, 15f),
                color = cols[i % cols.Length]
            });
        }
    }

    private void UpdateVictoryConfetti(float dt)
    {
        for (int i = 0; i < confetti.Count; i++)
        {
            ConfettiPiece c = confetti[i];
            c.x += c.vx * dt + Mathf.Sin(Time.unscaledTime * 3.5f + i) * 28f * dt;
            c.y += c.vy * dt;
            if (c.y > Screen.height + 20f)
            {
                c.y = -20f;
                c.x = Random.Range(0f, Screen.width);
            }
        }
    }

    private void OnGUI()
    {
        GirlPowerOrla3DUITheme.EnsureInitialized();
        if (whitePx == null)
        {
            whitePx = new Texture2D(2, 2);
            whitePx.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            whitePx.Apply();
        }

        float s = Mathf.Clamp(Mathf.Min(Screen.width / 1600f, Screen.height / 900f), 0.68f, 1.15f);
        GUI.depth = -30;

        switch (CurrentState)
        {
            case GameState.TitleMenu:
                DrawTitleMenu(s);
                break;
            case GameState.Paused:
                DrawPauseOverlay(s);
                break;
            case GameState.ChapterVictory:
                DrawVictoryScreen(s);
                break;
            case GameState.GameOver:
                DrawGameOverScreen(s);
                break;
        }

        if (activeModal != SubModal.None)
            DrawSubModal(s);

        // Gentle cozy session break reminder when parental session limit is reached
        if (sessionBreakShowing)
        {
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), GirlPowerOrla3DUITheme.DimOverlayTex);
            float bw = 480f * s;
            float bh = 240f * s;
            Rect box = new Rect((Screen.width - bw) * 0.5f, (Screen.height - bh) * 0.5f, bw, bh);
            GUI.Box(box, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);
            GUI.Label(new Rect(box.x + 24f * s, box.y + 24f * s, bw - 48f * s, 36f * s),
                GirlPowerOrla3DLocalization.T("Hora de descansar um pouquinho!", "Time for a short break!", "¡Hora de descansar un poco!"),
                GirlPowerOrla3DUITheme.HeadingStyle);
            GUI.Label(new Rect(box.x + 24f * s, box.y + 74f * s, bw - 48f * s, 70f * s),
                GirlPowerOrla3DLocalization.T("O limite de sessão configurado na Área dos Pais foi atingido. Beba água e volte depois!",
                    "The session limit set in the Parents Area was reached. Stretch, drink water, and come back later!",
                    "Se alcanzó el límite configurado en el Área de Padres. ¡Toma agua y vuelve más tarde!"),
                new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle) { alignment = TextAnchor.MiddleCenter, wordWrap = true });
            if (GUI.Button(new Rect(box.x + (bw - 210f * s) * 0.5f, box.yMax - 64f * s, 210f * s, 44f * s),
                GirlPowerOrla3DLocalization.T("Continuar (+15 min)", "Continue (+15 min)", "Continuar (+15 min)"), GirlPowerOrla3DUITheme.BtnPrimaryStyle))
            {
                sessionBreakShowing = false;
                sessionElapsedSeconds = 0f;
                Time.timeScale = 1f;
            }
        }
    }

    // ------------------------------------------------------------------
    // A. TITLE SCREEN / MAIN MENU (Inspired by "Pedal no Bosque" Reference!)
    // ------------------------------------------------------------------
    private GUIStyle pedalGoldBtn;
    private GUIStyle pedalMintBtn;
    private GUIStyle pedalDarkBtn;
    private GUIStyle pedalRoseBtn;
    private GUIStyle titleBackdropStyle;
    private Texture2D leftScrimTex;

    private void EnsurePedalTitleStyles()
    {
        if (pedalGoldBtn != null) return;
        // Pink-Palette Identity: Vivid Strawberry-Pink Hero CTA + Crisp Cream/Blush Secondary + High-Contrast Rose-Plum Menu Pills
        pedalGoldBtn = MakePedalPill(new Color(0.92f, 0.28f, 0.52f, 0.99f), new Color(1.0f, 0.84f, 0.90f, 1f), Color.white, 20);
        pedalMintBtn = MakePedalPill(new Color(0.99f, 0.93f, 0.95f, 0.98f), new Color(0.90f, 0.36f, 0.58f, 0.95f), new Color(0.32f, 0.08f, 0.18f), 19);
        pedalDarkBtn = MakePedalPill(new Color(0.22f, 0.08f, 0.16f, 0.88f), new Color(0.96f, 0.72f, 0.82f, 0.85f), new Color(1.0f, 0.96f, 0.98f), 15);
        pedalRoseBtn = MakePedalPill(new Color(0.50f, 0.14f, 0.26f, 0.90f), new Color(0.96f, 0.60f, 0.72f, 0.85f), new Color(1.0f, 0.96f, 0.98f), 15);
        titleBackdropStyle = MakePedalPill(new Color(0.18f, 0.06f, 0.14f, 0.74f), new Color(0.98f, 0.76f, 0.86f, 0.55f), Color.white, 16);

        // Soft LEFT-ONLY horizontal gradient strictly behind the title & buttons -> right-side 3D Hero & Cart stay 100% vivid & uncovered!
        leftScrimTex = new Texture2D(64, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[128];
        for (int x = 0; x < 64; x++)
        {
            float t = x / 63f; // 0 = left edge, 1 = middle-right (completely transparent!)
            float a = Mathf.Pow(1f - t, 2.2f) * 0.39f;
            Color c = new Color(0.18f, 0.06f, 0.14f, a);
            px[x] = c;
            px[x + 64] = c;
        }
        leftScrimTex.SetPixels(px);
        leftScrimTex.Apply();
    }

    private static GUIStyle MakePedalPill(Color fill, Color border, Color txt, int fontSize)
    {
        Texture2D n = MakePillTex(fill, border);
        Texture2D h = MakePillTex(Color.Lerp(fill, Color.white, 0.15f), Color.white);
        return new GUIStyle(GUI.skin.button)
        {
            normal = { background = n, textColor = txt },
            hover = { background = h, textColor = txt },
            active = { background = n, textColor = txt },
            border = new RectOffset(22, 22, 16, 16),
            fontSize = fontSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
    }

    private static Texture2D MakePillTex(Color fill, Color border)
    {
        int w = 64, h = 44, r = 20;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - w * 0.5f) - (w * 0.5f - r - 1f);
                float qy = Mathf.Abs(y + 0.5f - h * 0.5f) - (h * 0.5f - r - 1f);
                float d = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                        + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                float cov = Mathf.Clamp01(0.5f - d);
                float inCov = Mathf.Clamp01(0.5f - (d + 2f));
                Color c = Color.Lerp(border, fill, inCov);
                c.a *= cov;
                px[y * w + x] = c;
            }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private void DrawTitleMenu(float s)
    {
        EnsurePedalTitleStyles();

        Rect safe = GetGuiSafeArea();
        s = Mathf.Min(s, safe.height / 390f, safe.width / 480f);
        // Soft left-only scrim behind texts ONLY — the right half (Hero + Strawberry-Pink Cart + Sea) stays 100% vivid & clear!
        GUI.DrawTexture(new Rect(0, 0, Screen.width * 0.56f, Screen.height), leftScrimTex);

        // TOP-RIGHT QUICK BAR: Settings only (language selector lives inside Settings to keep the title screen clean)
        if (activeModal == SubModal.None)
        {
            float topBtnH = 38f * s;
            float topYBar = safe.y + 14f * s;
            float cfgW = Mathf.Clamp(152f * s, 120f, 178f);
            string cfgLbl = IsEnglish ? "Settings" : (IsSpanish ? "Ajustes" : "Configurações");

            Rect cfgRect = new Rect(safe.xMax - cfgW - 16f * s, topYBar, cfgW, topBtnH);
            if (GUI.Button(cfgRect, cfgLbl, pedalDarkBtn))
                activeModal = SubModal.Settings;
        }

        // LEFT COLUMN: Contrast Title Card + Uniform Primary & Secondary Buttons
        float lx = safe.x + Mathf.Clamp(safe.width * 0.04f, 20f * s, 50f * s);
        float colW = Mathf.Clamp(safe.width * 0.34f, 300f * s, 392f * s);
        float topY = safe.y + Mathf.Clamp(safe.height * 0.10f, 22f * s, 88f * s);
        float cardPad = 16f * s;

        string tagline = IsEnglish
            ? "Craft ice cream with garden herbs, serve neighbors, and restore the Orla das Fadas Festival."
            : (IsSpanish
                ? "Prepara helados con hierbas, atiende a tus vecinas y restaura la Fiesta de Orla das Fadas."
                : "Prepare sorvetes com ervas da horta, atenda as moradoras e restaure a Festa da Orla das Fadas.");

        // Backdrop panel behind Title & Subtitle so text never clashes with the "PRAIA" sign or ocean horizon
        Rect titlePanel = new Rect(lx, topY, colW, 126f * s);
        GUI.Box(titlePanel, GUIContent.none, titleBackdropStyle);

        GUIStyle bigTitle = new GUIStyle(GirlPowerOrla3DUITheme.TitleLogoStyle)
        {
            fontSize = Mathf.RoundToInt(Mathf.Clamp(48f * s, 34f, 52f)),
            alignment = TextAnchor.MiddleLeft
        };
        GirlPowerOrla3DUITheme.DrawShadowedLabel(
            new Rect(lx + cardPad, topY + 12f * s, colW - cardPad * 2f, 52f * s),
            "Orla das Fadas",
            bigTitle,
            new Color(1f, 0.98f, 0.99f),
            new Color(0.32f, 0.05f, 0.18f, 0.96f),
            2.8f * s);

        GUIStyle subSt = new GUIStyle(GirlPowerOrla3DUITheme.SubtitleStyle)
        {
            fontSize = Mathf.RoundToInt(Mathf.Clamp(16.5f * s, 13f, 18.5f)),
            fontStyle = FontStyle.Bold,
            wordWrap = true,
            alignment = TextAnchor.UpperLeft
        };
        GirlPowerOrla3DUITheme.DrawShadowedLabel(
            new Rect(lx + cardPad, topY + 68f * s, colW - cardPad * 2f, 48f * s),
            tagline,
            subSt,
            new Color(1f, 0.96f, 0.97f),
            new Color(0.20f, 0.04f, 0.12f, 0.94f),
            1.6f * s);

        if (activeModal != SubModal.None) return;

        bool hasSave = HasSavedProgress();
        float bw = Mathf.Clamp(colW - 12f * s, 268f * s, 360f * s);
        float btnH = 52f * s;
        float by = titlePanel.yMax + 16f * s;

        // Primary Pink CTA: "Continuar" (when saved) or "Jogar" (when new) -> opens quick Character & Pet choice on start!
        string primaryLbl = hasSave
            ? GirlPowerOrla3DLocalization.T("Continuar", "Continue", "Continuar")
            : GirlPowerOrla3DLocalization.T("Jogar", "Play", "Jugar");
        if (GUI.Button(new Rect(lx, by, bw, btnH), primaryLbl, pedalGoldBtn))
        {
            pendingStartAfterCustomize = () =>
            {
                if (hasSave) StartOrContinueGame();
                else StartChapter(1);
            };
            activeModal = SubModal.Customize;
        }
        by += btnH + 12f * s;

        // Uniform "Novo jogo" secondary pill when saved progress exists (with confirmation!)
        if (hasSave)
        {
            string newGameLbl = GirlPowerOrla3DLocalization.T("Novo jogo", "New game", "Nueva partida");
            if (GUI.Button(new Rect(lx, by, bw, btnH), newGameLbl, pedalMintBtn))
            {
                RequestConfirmation(
                    GirlPowerOrla3DLocalization.T("INICIAR NOVO JOGO?", "START NEW GAME?", "¿INICIAR NUEVA PARTIDA?"),
                    GirlPowerOrla3DLocalization.T(
                        "Iniciar um novo jogo vai reiniciar o seu progresso salvo a partir do Capítulo 1. Deseja continuar?",
                        "Starting a new game will reset your saved progress back to Chapter 1. Continue?",
                        "Iniciar una nueva partida reiniciará tu progreso guardado al Capítulo 1. ¿Continuar?"),
                    () =>
                    {
                        pendingStartAfterCustomize = () => StartChapter(1);
                        activeModal = SubModal.Customize;
                    });
            }
            by += btnH + 12f * s;
        }

        // Direct Character & Pet selector on the Title Screen
        string curGender = playerCustomizer != null ? playerCustomizer.GetGenderLabel() : "Mulher";
        string curPet = playerCustomizer != null
            ? GirlPowerOrla3DPlayerCustomizer.GetCompanionLabel(playerCustomizer.CurrentCompanion)
            : "Cachorro";
        string custBtnLbl = GirlPowerOrla3DLocalization.T("Personagem & Pet: ", "Hero & Pet: ", "Personaje y Pet: ") + curGender + " • " + curPet;
        if (GUI.Button(new Rect(lx, by, bw, 42f * s), custBtnLbl, pedalDarkBtn))
        {
            pendingStartAfterCustomize = null;
            activeModal = SubModal.Customize;
        }

        // ORGANIZED BOTTOM-LEFT SECONDARY MENU (uniform readable pills, consistent spacing; Quit omitted on mobile!)
        float barH = 42f * s;
        float barY = safe.yMax - barH - 20f * s;
        float gap = 10f * s;
        bool showQuit = !Application.isMobilePlatform;
        int itemCount = showQuit ? 4 : 3;
        float maxBarW = Mathf.Min(safe.width - (lx - safe.x) - 24f * s, 540f * s);
        float secW = Mathf.Clamp((maxBarW - gap * (itemCount - 1)) / itemCount, 98f * s, 128f * s);

        string chapLbl = GirlPowerOrla3DLocalization.T("Capítulos", "Chapters", "Capítulos");
        string parentsLbl = GirlPowerOrla3DLocalization.T("Área dos Pais", "Parents Area", "Área de Padres");
        string credLbl = GirlPowerOrla3DLocalization.T("Créditos", "Credits", "Créditos");
        string quitLbl = IsEnglish ? "Quit" : (IsSpanish ? "Salir" : "Sair");

        float sx = lx;
        if (GUI.Button(new Rect(sx, barY, secW, barH), chapLbl, pedalDarkBtn))
            activeModal = SubModal.Chapters;
        sx += secW + gap;

        if (GUI.Button(new Rect(sx, barY, secW, barH), parentsLbl, pedalDarkBtn))
            activeModal = SubModal.ParentsArea;
        sx += secW + gap;

        if (GUI.Button(new Rect(sx, barY, secW, barH), credLbl, pedalDarkBtn))
            activeModal = SubModal.Credits;
        sx += secW + gap;

        if (showQuit && GUI.Button(new Rect(sx, barY, secW, barH), quitLbl, pedalRoseBtn))
        {
            Application.Quit();
            quitFeedback = IsEnglish ? "Close the browser tab or stop Play Mode to exit." : "Feche a aba do navegador ou pare o Play Mode para sair.";
            quitFeedbackTimer = 3.5f;
        }

        if (quitFeedbackTimer > 0f && !string.IsNullOrEmpty(quitFeedback))
        {
            float fbw = Mathf.Min(420f * s, safe.width - 32f * s);
            Rect fb = new Rect(lx, barY - 44f * s, fbw, 36f * s);
            GUI.Box(fb, GUIContent.none, GirlPowerOrla3DUITheme.CardGlassStyle);
            GUI.Label(fb, quitFeedback, GirlPowerOrla3DUITheme.BodyLightStyle);
        }
    }

    // ------------------------------------------------------------------
    // C. PAUSE OVERLAY (60% Dim + Time.timeScale = 0)
    // ------------------------------------------------------------------
    private void DrawPauseOverlay(float s)
    {
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), GirlPowerOrla3DUITheme.DimOverlayTex);
        if (activeModal != SubModal.None) return;

        Rect safe = GetGuiSafeArea();
        float w = Mathf.Min(430f * s, safe.width - 28f * s);
        float h = Mathf.Min(490f * s, safe.height - 44f * s);
        Rect card = new Rect(safe.x + (safe.width - w) * 0.5f, safe.y + (safe.height - h) * 0.5f, w, h);
        GUI.Box(card, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);

        Rect header = new Rect(card.x + 48f * s, card.y - 20f * s, w - 96f * s, 44f * s);
        GUI.Box(header, GUIContent.none, GirlPowerOrla3DUITheme.PillTealStyle);
        GUI.Label(header, GirlPowerOrla3DLocalization.T("PAUSA", "PAUSED", "PAUSA"), GirlPowerOrla3DUITheme.BadgeTextStyle);

        float bx = card.x + 30f * s;
        float bw = w - 60f * s;
        float by = card.y + 42f * s;

        if (GUI.Button(new Rect(bx, by, bw, 50f * s), GirlPowerOrla3DLocalization.T("▶  VOLTAR AO JOGO", "▶  RESUME GAME", "▶  VOLVER AL JUEGO"), GirlPowerOrla3DUITheme.BtnPrimaryStyle))
            ResumeGame();
        by += 60f * s;

        if (GUI.Button(new Rect(bx, by, bw, 44f * s), GirlPowerOrla3DLocalization.T("PERSONAGEM & PET", "HERO & PET", "PERSONAJE Y PET"), GirlPowerOrla3DUITheme.BtnSecondaryStyle))
        {
            pendingStartAfterCustomize = null;
            activeModal = SubModal.Customize;
        }
        by += 54f * s;

        if (GUI.Button(new Rect(bx, by, bw, 46f * s), GirlPowerOrla3DLocalization.T("REINICIAR CAPÍTULO", "RESTART CHAPTER", "REINICIAR CAPÍTULO"), GirlPowerOrla3DUITheme.BtnSecondaryStyle))
        {
            RequestConfirmation(
                GirlPowerOrla3DLocalization.T("REINICIAR CAPÍTULO?", "RESTART CHAPTER?", "¿REINICIAR CAPÍTULO?"),
                GirlPowerOrla3DLocalization.T(
                    "O progresso atual deste capítulo será reiniciado. Deseja confirmar?",
                    "Your current progress in this chapter will be reset. Confirm?",
                    "El progreso actual de este capítulo se reiniciará. ¿Confirmar?"),
                RestartCurrentChapter);
        }
        by += 58f * s;

        if (GUI.Button(new Rect(bx, by, bw, 46f * s), GirlPowerOrla3DLocalization.T("GUIA DE CONTROLES", "CONTROLS GUIDE", "GUÍA DE CONTROLES"), GirlPowerOrla3DUITheme.BtnSecondaryStyle))
            activeModal = SubModal.ControlsGuide;
        by += 58f * s;

        if (GUI.Button(new Rect(bx, by, bw, 46f * s), GirlPowerOrla3DLocalization.T("ÁUDIO E CONFIGURAÇÕES", "AUDIO & SETTINGS", "AUDIO Y AJUSTES"), GirlPowerOrla3DUITheme.BtnSecondaryStyle))
            activeModal = SubModal.Settings;
        by += 62f * s;

        if (GUI.Button(new Rect(bx, by, bw, 44f * s), GirlPowerOrla3DLocalization.T("MENU PRINCIPAL", "MAIN MENU", "MENÚ PRINCIPAL"), GirlPowerOrla3DUITheme.BtnDangerStyle))
        {
            RequestConfirmation(
                GirlPowerOrla3DLocalization.T("VOLTAR AO MENU?", "RETURN TO MENU?", "¿VOLVER AL MENÚ?"),
                GirlPowerOrla3DLocalization.T(
                    "Seu progresso salvo será mantido. Deseja voltar ao Menu Principal?",
                    "Your saved progress will be kept. Return to the Main Menu?",
                    "Tu progreso guardado se conservará. ¿Volver al Menú Principal?"),
                EnterTitleMenu);
        }
    }

    // ------------------------------------------------------------------
    // D. VICTORY / CHAPTER SUMMARY SCREEN (Joyful Pastel Celebration!)
    // ------------------------------------------------------------------
    private void DrawVictoryScreen(float s)
    {
        Rect safe = GetGuiSafeArea();
        Color prevC = GUI.color;
        GUI.color = new Color(0.98f, 0.72f, 0.84f, 0.42f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whitePx);
        GUI.color = prevC;

        // Animated celebratory confetti particles
        for (int i = 0; i < confetti.Count; i++)
        {
            ConfettiPiece c = confetti[i];
            GUI.color = c.color;
            GUI.DrawTexture(new Rect(c.x, c.y, c.size * s, c.size * 0.65f * s), whitePx);
        }
        GUI.color = Color.white;

        float w = Mathf.Min(560f * s, safe.width - 28f * s);
        float h = Mathf.Min(485f * s, safe.height - 28f * s);
        Rect card = new Rect(safe.x + (safe.width - w) * 0.5f, safe.y + (safe.height - h) * 0.5f, w, h);
        GUI.Box(card, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);

        Rect ribbon = new Rect(card.x + 54f * s, card.y - 22f * s, w - 108f * s, 48f * s);
        GUI.Box(ribbon, GUIContent.none, GirlPowerOrla3DUITheme.PillGoldStyle);
        string vHead = detectiveVictory
            ? GirlPowerOrla3DLocalization.T("★ VITÓRIA DETETIVE — ORLA SEGURA! ★", "★ DETECTIVE VICTORY! ★", "★ ¡VICTORIA DETECTIVE! ★")
            : (summaryChapter >= 4
                ? GirlPowerOrla3DLocalization.T("★ VITÓRIA — FESTA DA ORLA DAS FADAS! ★", "★ ORLA DAS FADAS FESTIVAL COMPLETE! ★", "★ ¡VICTORIA — FIESTA DE ORLA DAS FADAS! ★")
                : GirlPowerOrla3DLocalization.T("★ VITÓRIA — CAPÍTULO " + summaryChapter + "! ★", "★ CHAPTER " + summaryChapter + " VICTORY! ★", "★ ¡VICTORIA — CAPÍTULO " + summaryChapter + "! ★"));
        GirlPowerOrla3DUITheme.DrawShadowedLabel(ribbon, vHead, GirlPowerOrla3DUITheme.BadgeTextStyle, Color.white, new Color(0.45f, 0.24f, 0.04f, 0.9f), 1.6f);

        GUIStyle headDark = new GUIStyle(GirlPowerOrla3DUITheme.HeadingStyle)
        {
            fontSize = Mathf.RoundToInt(20f * s),
            alignment = TextAnchor.MiddleCenter
        };
        headDark.normal.textColor = new Color(0.24f, 0.08f, 0.14f, 1f);
        GUI.Label(new Rect(card.x + 24f * s, card.y + 38f * s, w - 48f * s, 32f * s), summaryTitle, headDark);
        string winRule = GirlPowerOrla3DLocalization.T(
            "Critério: objetivo concluído no prazo • Estrelas por agilidade e bônus",
            "Goal met in time • Stars awarded for speed & fair bonus",
            "¡Objetivo cumplido! • Estrellas por rapidez y bono");
        GUI.Label(new Rect(card.x + 24f * s, card.y + 62f * s, w - 48f * s, 20f * s), winRule, new GUIStyle(GirlPowerOrla3DUITheme.SmallMutedStyle) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(11.5f * s) });

        // 1 to 3 Golden Stars!
        float starSz = 64f * s;
        float totalStarW = starSz * 3f + 24f * s;
        float sx = card.x + (w - totalStarW) * 0.5f;
        float sy = card.y + 80f * s;
        for (int i = 0; i < 3; i++)
        {
            Texture2D icon = i < summaryStars ? GirlPowerOrla3DUITheme.IconStarFilled : GirlPowerOrla3DUITheme.IconStarEmpty;
            float lift = (i == 1) ? -8f * s : 0f;
            GUI.DrawTexture(new Rect(sx + i * (starSz + 12f * s), sy + lift, starSz, starSz), icon);
        }

        // Numeric summary rows inside cozy recessed panel (high contrast!)
        Rect statsBox = new Rect(card.x + 34f * s, card.y + 160f * s, w - 68f * s, 166f * s);
        GUI.Box(statsBox, GUIContent.none, GirlPowerOrla3DUITheme.CardGlassStyle);

        DrawStatRow(statsBox, 0, s, IsEnglish ? "Coins Earned" : "Moedas Ganhas", "+" + summaryCoinsEarned, new Color(0.84f, 0.52f, 0.06f));
        DrawStatRow(statsBox, 1, s, detectiveVictory
            ? GirlPowerOrla3DLocalization.T("Ladrões presos", "Thieves arrested", "Ladrones arrestados")
            : (IsEnglish ? "Deliveries" : "Entregas"), summaryDeliveries.ToString(), new Color(0.12f, 0.54f, 0.52f));
        DrawStatRow(statsBox, 2, s, IsEnglish ? "Decoration & Fair Bonus" : "Bônus de Decoração / Feira", "+" + summaryDecorBonus, new Color(0.76f, 0.18f, 0.44f));
        bool timerWasActive = !FreePlayKidsMode && challengeTimerEnabled && ChapterTimeMax > 1f;
        string timeVal = timerWasActive
            ? FormatSeconds(summaryTimeLeft)
            : GirlPowerOrla3DLocalization.T("Modo Livre", "Free Play", "Modo Libre");
        DrawStatRow(statsBox, 3, s, GirlPowerOrla3DLocalization.T("Tempo Restante", "Time Remaining", "Tiempo Restante"), timeVal, new Color(0.24f, 0.12f, 0.18f));

        // Action Buttons: Next Chapter (highlight), Replay, Menu
        float btnY = card.yMax - 122f * s;
        float bx = card.x + 34f * s;
        float bw = w - 68f * s;

        string nextTxt = detectiveVictory
            ? GirlPowerOrla3DLocalization.T("▶  CONTINUAR NA ORLA", "▶  RETURN TO THE COAST", "▶  VOLVER A LA COSTA")
            : summaryChapter < 4
            ? (IsEnglish ? ("▶  NEXT CHAPTER (CH. " + (summaryChapter + 1) + ")") : ("▶  PRÓXIMO CAPÍTULO (CAP. " + (summaryChapter + 1) + ")"))
            : (IsEnglish ? "▶  EXPLORE FESTIVAL" : "▶  EXPLORAR A FESTA");

        if (GUI.Button(new Rect(bx, btnY, bw, 52f * s), nextTxt, GirlPowerOrla3DUITheme.BtnPrimaryStyle))
        {
            ContinueAfterVictory();
        }

        float half = (bw - 14f * s) * 0.5f;
        if (GUI.Button(new Rect(bx, btnY + 62f * s, half, 42f * s), GirlPowerOrla3DLocalization.T("REPETIR", "REPLAY", "REPETIR"), GirlPowerOrla3DUITheme.BtnSecondaryStyle))
            RestartChapter(summaryChapter);

        if (GUI.Button(new Rect(bx + half + 14f * s, btnY + 62f * s, half, 42f * s), GirlPowerOrla3DLocalization.T("MENU PRINCIPAL", "MAIN MENU", "MENÚ PRINCIPAL"), GirlPowerOrla3DUITheme.BtnTileStyle))
            EnterTitleMenu();
    }

    private void ContinueAfterVictory()
    {
        confetti.Clear();
        activeModal = SubModal.None;
        Time.timeScale = 1f;

        if (detectiveVictory)
        {
            detectiveVictory = false;
            if (thiefDetective != null) thiefDetective.ResetSession();
            CurrentState = GameState.Playing;
            return;
        }

        if (summaryChapter < 4)
        {
            StartChapter(summaryChapter + 1);
            return;
        }

        CurrentState = GameState.Playing;
        BeginChapterTimer(4);
    }

    // ------------------------------------------------------------------
    // E. GAME OVER / FAIL STATE SCREEN (Cozy Encouraging Pastel Coral/Cream!)
    // ------------------------------------------------------------------
    private void DrawGameOverScreen(float s)
    {
        Rect safe = GetGuiSafeArea();
        s = Mathf.Min(s, safe.width / 560f, safe.height / 500f);
        Color prevC = GUI.color;
        GUI.color = new Color(0.24f, 0.10f, 0.18f, 0.52f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), whitePx);
        GUI.color = Color.white;

        float w = 540f * s;
        float h = 480f * s;
        Rect card = new Rect(safe.x + (safe.width - w) * 0.5f, safe.y + (safe.height - h) * 0.5f, w, h);
        GUI.Box(card, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);

        Rect ribbon = new Rect(card.x + 56f * s, card.y - 22f * s, w - 112f * s, 48f * s);
        GUI.Box(ribbon, GUIContent.none, GirlPowerOrla3DUITheme.PillCoralStyle);
        GirlPowerOrla3DUITheme.DrawShadowedLabel(ribbon, IsEnglish ? "GAME OVER — TRY AGAIN!" : "GAME OVER — TENTE DE NOVO!", GirlPowerOrla3DUITheme.BadgeTextStyle, Color.white, new Color(0.36f, 0.06f, 0.14f, 0.9f), 1.4f);

        // Closed cart twilight illustration
        float illuSz = 94f * s;
        GUI.DrawTexture(new Rect(card.x + (w - illuSz) * 0.5f, card.y + 36f * s, illuSz, illuSz), GirlPowerOrla3DUITheme.IconCartClosedFail);

        // Always non-empty, high-contrast failure reason inside dedicated glass panel
        string safeReason = string.IsNullOrEmpty(summaryFailReason)
            ? GirlPowerOrla3DLocalization.T(
                "O turno terminou antes de concluir o objetivo da Orla das Fadas! Tente novamente.",
                "Time ran out before completing the Orla das Fadas objective! Try again.",
                "¡Se acabó el tiempo antes de completar el objetivo de Orla das Fadas! Inténtalo de nuevo.")
            : summaryFailReason;
        Rect reasonBox = new Rect(card.x + 28f * s, card.y + 138f * s, w - 56f * s, 96f * s);
        GUI.Box(reasonBox, GUIContent.none, GirlPowerOrla3DUITheme.CardGlassStyle);
        GUIStyle centerBody = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(16f * s),
            normal = { textColor = new Color(0.22f, 0.09f, 0.14f, 1f) }
        };
        GUI.Label(new Rect(reasonBox.x + 14f * s, reasonBox.y + 6f * s, reasonBox.width - 28f * s, reasonBox.height - 12f * s), safeReason, centerBody);

        float bx = card.x + 36f * s;
        float bw = w - 72f * s;
        float by = card.yMax - 186f * s;
        if (GUI.Button(new Rect(bx, by, bw, 54f * s), GirlPowerOrla3DLocalization.T("↻  TENTAR NOVAMENTE", "↻  TRY AGAIN NOW", "↻  INTENTAR DE NUEVO"), GirlPowerOrla3DUITheme.BtnPrimaryStyle))
            RestartChapter(summaryChapter);

        if (GUI.Button(new Rect(bx, by + 64f * s, bw, 46f * s), GirlPowerOrla3DLocalization.T("★  MODO LIVRE (SEM TEMPO)", "★  FREE PLAY (NO TIMER)", "★  MODO LIBRE (SIN TIEMPO)"), GirlPowerOrla3DUITheme.BtnSecondaryStyle))
        {
            FreePlayKidsMode = true;
            SaveUserPreferences();
            RestartChapter(summaryChapter);
        }

        if (GUI.Button(new Rect(bx, by + 118f * s, bw, 44f * s), IsEnglish ? "BACK TO MAIN MENU" : "VOLTAR AO MENU PRINCIPAL", GirlPowerOrla3DUITheme.BtnTileStyle))
            EnterTitleMenu();
    }

    // ------------------------------------------------------------------
    // SUB-MODALS (Chapters, Settings, Controls Guide, Credits)
    // ------------------------------------------------------------------
    private void DrawSubModal(float s)
    {
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), GirlPowerOrla3DUITheme.DimOverlayTex);

        if (activeModal == SubModal.ConfirmAction)
        {
            Rect safe = GetGuiSafeArea();
            float cw = Mathf.Min(480f * s, safe.width - 28f * s);
            float ch = 254f * s;
            Rect cCard = new Rect(safe.x + (safe.width - cw) * 0.5f, safe.y + (safe.height - ch) * 0.5f, cw, ch);
            GUI.Box(cCard, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);

            Rect cHead = new Rect(cCard.x + 36f * s, cCard.y - 20f * s, cw - 72f * s, 42f * s);
            GUI.Box(cHead, GUIContent.none, GirlPowerOrla3DUITheme.PillCoralStyle);
            GUI.Label(cHead, pendingConfirmTitle, GirlPowerOrla3DUITheme.BadgeTextStyle);

            GUIStyle bodySt = new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle)
            {
                fontSize = Mathf.RoundToInt(16.5f * s),
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter
            };
            GUI.Label(new Rect(cCard.x + 24f * s, cCard.y + 42f * s, cw - 48f * s, 118f * s), pendingConfirmBody, bodySt);

            float halfBtn = (cw - 60f * s) * 0.5f;
            float btnY = cCard.yMax - 64f * s;
            if (GUI.Button(new Rect(cCard.x + 24f * s, btnY, halfBtn, 46f * s), GirlPowerOrla3DLocalization.T("CANCELAR", "CANCEL", "CANCELAR"), GirlPowerOrla3DUITheme.BtnSecondaryStyle))
            {
                activeModal = SubModal.None;
                pendingConfirmCallback = null;
            }
            if (GUI.Button(new Rect(cCard.x + 36f * s + halfBtn, btnY, halfBtn, 46f * s), GirlPowerOrla3DLocalization.T("CONFIRMAR", "CONFIRM", "CONFIRMAR"), GirlPowerOrla3DUITheme.BtnPrimaryStyle))
            {
                System.Action cb = pendingConfirmCallback;
                activeModal = SubModal.None;
                pendingConfirmCallback = null;
                cb?.Invoke();
            }
            return;
        }

        float w = Mathf.Min(560f * s, Screen.safeArea.width - 24f * s);
        float h = Mathf.Min(470f * s, Screen.safeArea.height - 40f * s);
        Rect card = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        GUI.Box(card, GUIContent.none, GirlPowerOrla3DUITheme.CardCreamStyle);

        string title = "";
        switch (activeModal)
        {
            case SubModal.Chapters: title = GirlPowerOrla3DLocalization.T("SELEÇÃO DE CAPÍTULOS", "CHAPTER SELECT", "SELECCIÓN DE CAPÍTULOS"); break;
            case SubModal.Settings: title = GirlPowerOrla3DLocalization.T("CONFIGURAÇÕES", "SETTINGS", "AJUSTES"); break;
            case SubModal.ControlsGuide: title = GirlPowerOrla3DLocalization.T("GUIA DE CONTROLES", "CONTROLS GUIDE", "GUÍA DE CONTROLES"); break;
            case SubModal.Credits: title = GirlPowerOrla3DLocalization.T("CRÉDITOS", "CREDITS", "CRÉDITOS"); break;
            case SubModal.ParentsArea: title = GirlPowerOrla3DLocalization.T("ÁREA DOS PAIS", "PARENTS AREA", "ÁREA DE PADRES"); break;
            case SubModal.Customize: title = GirlPowerOrla3DLocalization.T("PERSONAGEM & PET", "HERO & PET", "PERSONAJE Y PET"); break;
        }

        Rect head = new Rect(card.x + 68f * s, card.y - 20f * s, w - 136f * s, 44f * s);
        GUI.Box(head, GUIContent.none, GirlPowerOrla3DUITheme.PillTealStyle);
        GUI.Label(head, title, GirlPowerOrla3DUITheme.BadgeTextStyle);

        if (activeModal == SubModal.Chapters)
            DrawChaptersModalContent(card, s);
        else if (activeModal == SubModal.Settings)
            DrawSettingsModalContent(card, s);
        else if (activeModal == SubModal.ControlsGuide)
            DrawControlsModalContent(card, s);
        else if (activeModal == SubModal.Credits)
            DrawCreditsModalContent(card, s);
        else if (activeModal == SubModal.ParentsArea)
            DrawParentsAreaModalContent(card, s);
        else if (activeModal == SubModal.Customize)
            DrawCustomizeModalContent(card, s);

        if (activeModal == SubModal.Customize && pendingStartAfterCustomize != null)
        {
            float half = (w - 64f * s) * 0.5f;
            if (GUI.Button(new Rect(card.x + 24f * s, card.yMax - 58f * s, half, 44f * s), GirlPowerOrla3DLocalization.T("VOLTAR", "BACK", "VOLVER"), GirlPowerOrla3DUITheme.BtnSecondaryStyle))
            {
                pendingStartAfterCustomize = null;
                activeModal = SubModal.None;
            }
            if (GUI.Button(new Rect(card.x + 40f * s + half, card.yMax - 58f * s, half, 44f * s), GirlPowerOrla3DLocalization.T("▶  COMEÇAR!", "▶  START!", "▶  ¡EMPEZAR!"), GirlPowerOrla3DUITheme.BtnPrimaryStyle))
            {
                System.Action go = pendingStartAfterCustomize;
                pendingStartAfterCustomize = null;
                activeModal = SubModal.None;
                go?.Invoke();
            }
        }
        else if (GUI.Button(new Rect(card.x + (w - 190f * s) * 0.5f, card.yMax - 58f * s, 190f * s, 42f * s), GirlPowerOrla3DLocalization.T("VOLTAR", "BACK", "VOLVER"), GirlPowerOrla3DUITheme.BtnSecondaryStyle))
        {
            pendingStartAfterCustomize = null;
            activeModal = SubModal.None;
        }
    }

    private void DrawCustomizeModalContent(Rect card, float s)
    {
        float x = card.x + 30f * s;
        float w = card.width - 60f * s;
        float y = card.y + 42f * s;

        GUI.Label(new Rect(x, y, w, 28f * s),
            GirlPowerOrla3DLocalization.T("Escolha com quem jogar:", "Choose your hero:", "Elige con quién jugar:"),
            GirlPowerOrla3DUITheme.BodyDarkStyle);
        y += 32f * s;

        float half = (w - 14f * s) * 0.5f;
        bool isWoman = playerCustomizer == null || playerCustomizer.CurrentGender == GirlPowerOrla3DPlayerCustomizer.PlayerGender.Mulher;
        if (GUI.Button(new Rect(x, y, half, 44f * s), GirlPowerOrla3DLocalization.T("Mulher", "Woman", "Mujer"),
            isWoman ? GirlPowerOrla3DUITheme.BtnPrimaryStyle : GirlPowerOrla3DUITheme.BtnTileStyle))
        {
            if (playerCustomizer != null) playerCustomizer.SetGender(GirlPowerOrla3DPlayerCustomizer.PlayerGender.Mulher);
            if (audioController != null) audioController.PlayChime();
        }
        if (GUI.Button(new Rect(x + half + 14f * s, y, half, 44f * s), GirlPowerOrla3DLocalization.T("Homem", "Man", "Hombre"),
            !isWoman ? GirlPowerOrla3DUITheme.BtnPrimaryStyle : GirlPowerOrla3DUITheme.BtnTileStyle))
        {
            if (playerCustomizer != null) playerCustomizer.SetGender(GirlPowerOrla3DPlayerCustomizer.PlayerGender.Homem);
            if (audioController != null) audioController.PlayChime();
        }
        y += 62f * s;

        GUI.Label(new Rect(x, y, w, 28f * s),
            GirlPowerOrla3DLocalization.T("Escolha 1 animal para acompanhar você:", "Choose 1 companion animal:", "Elige 1 animal compañero:"),
            GirlPowerOrla3DUITheme.BodyDarkStyle);
        y += 34f * s;

        GirlPowerOrla3DPlayerCustomizer.CompanionKind[] kinds =
        {
            GirlPowerOrla3DPlayerCustomizer.CompanionKind.Cachorro,
            GirlPowerOrla3DPlayerCustomizer.CompanionKind.Gato,
            GirlPowerOrla3DPlayerCustomizer.CompanionKind.Dinossauro,
            GirlPowerOrla3DPlayerCustomizer.CompanionKind.Sapo,
            GirlPowerOrla3DPlayerCustomizer.CompanionKind.Arara,
            GirlPowerOrla3DPlayerCustomizer.CompanionKind.Calopsita
        };

        float colGap = 10f * s;
        float rowGap = 12f * s;
        float cellW = (w - colGap * 2f) / 3f;
        float cellH = 54f * s;
        for (int i = 0; i < kinds.Length; i++)
        {
            int col = i % 3;
            int row = i / 3;
            Rect r = new Rect(x + col * (cellW + colGap), y + row * (cellH + rowGap), cellW, cellH);
            bool sel = playerCustomizer != null && playerCustomizer.CurrentCompanion == kinds[i];
            string lbl = GirlPowerOrla3DPlayerCustomizer.GetCompanionLabel(kinds[i]);
            if (GUI.Button(r, lbl, sel ? GirlPowerOrla3DUITheme.BtnPrimaryStyle : GirlPowerOrla3DUITheme.BtnTileStyle))
            {
                if (playerCustomizer != null) playerCustomizer.SetCompanion(kinds[i]);
                if (audioController != null) audioController.PlayChime();
            }
        }
    }

    private void DrawParentsAreaModalContent(Rect card, float s)
    {
        float x = card.x + 36f * s;
        float w = card.width - 72f * s;
        float y = card.y + 44f * s;

        GUIStyle descSt = new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = Mathf.RoundToInt(14f * s),
            wordWrap = true
        };
        GUI.Label(new Rect(x, y, w, 54f * s), GirlPowerOrla3DLocalization.T(
            "Configure uma experiência tranquila para crianças: desative o cronômetro de derrota ou defina um lembrete de pausa da sessão.",
            "Configure a calm experience for younger kids: disable defeat timers or set a gentle session break reminder.",
            "Configura una experiencia tranquila para niños: desactiva el temporizador o define un aviso de descanso."), descSt);
        y += 66f * s;

        string freeLbl = GirlPowerOrla3DLocalization.T("Modo Livre Infantil (Sem Derrota): ", "Kids Free-Play Mode (No Defeat): ", "Modo Libre Infantil (Sin Derrota): ")
            + (FreePlayKidsMode ? "ON" : "OFF");
        if (GUI.Button(new Rect(x, y, w, 46f * s), freeLbl, FreePlayKidsMode ? GirlPowerOrla3DUITheme.BtnPrimaryStyle : GirlPowerOrla3DUITheme.BtnTileStyle))
        {
            FreePlayKidsMode = !FreePlayKidsMode;
            SaveUserPreferences();
        }
        y += 62f * s;

        GUI.Label(new Rect(x, y, w, 28f * s), GirlPowerOrla3DLocalization.T("Limite de Tempo da Sessão:", "Session Time Limit:", "Límite de Tiempo de Sesión:"), GirlPowerOrla3DUITheme.BodyDarkStyle);
        y += 32f * s;

        int[] limits = { 0, 15, 30, 45 };
        float lw = (w - 24f * s) / 4f;
        for (int i = 0; i < limits.Length; i++)
        {
            string lbl = limits[i] == 0 ? GirlPowerOrla3DLocalization.T("Livre", "None", "Libre") : (limits[i] + " min");
            bool sel = SessionLimitMinutes == limits[i];
            if (GUI.Button(new Rect(x + i * (lw + 8f * s), y, lw, 40f * s), lbl, sel ? GirlPowerOrla3DUITheme.BtnPrimaryStyle : GirlPowerOrla3DUITheme.BtnTileStyle))
            {
                SessionLimitMinutes = limits[i];
                sessionElapsedSeconds = 0f;
                sessionBreakShowing = false;
                SaveUserPreferences();
            }
        }
        y += 60f * s;

        int minsUsed = Mathf.FloorToInt(sessionElapsedSeconds / 60f);
        string status = GirlPowerOrla3DLocalization.T(
            "Tempo jogado nesta sessão: " + minsUsed + " min",
            "Time played this session: " + minsUsed + " min",
            "Tiempo jugado en esta sesión: " + minsUsed + " min");
        GUI.Label(new Rect(x, y, w, 30f * s), status, GirlPowerOrla3DUITheme.SmallMutedStyle);
    }

    private void DrawChaptersModalContent(Rect card, float s)
    {
        string[] names = IsEnglish
            ? new[] { "Chapter 1 • The Florist's Order", "Chapter 2 • The Postcard Gust", "Chapter 3 • The Orla Pavilion", "Chapter 4 • Orla das Fadas Festival" }
            : new[] { "Capítulo 1 • A Encomenda da Florista", "Capítulo 2 • A Ventania dos Cartões", "Capítulo 3 • O Pavilhão da Orla", "Capítulo 4 • A Festa da Orla das Fadas" };
        string[] descs = IsEnglish
            ? new[]
            {
                "Goal (2:30): Craft 3 Lemon ice creams for Luna and upgrade your kiosk.",
                "Goal (2:45): Harvest basil, rescue 4 windblown cards, and reunite the sisters.",
                "Goal (2:30): Prepare the Festival Trio and light the Pavilion at low tide.",
                "Free Celebration: Enjoy the restored Orla das Fadas with no timer!"
            }
            : new[]
            {
                "Meta (2:30): Entregue 3 sorvetes de Limão à Luna e escolha uma melhoria.",
                "Meta (2:45): Colha manjericão, resgate 4 cartões e reúna as irmãs.",
                "Meta (2:30): Prepare o Trio da Festa e acenda o Pavilhão na maré baixa.",
                "Festa Livre: Aproveite a Orla das Fadas restaurada sem limite de tempo!"
            };

        float y = card.y + 40f * s;
        for (int i = 0; i < 4; i++)
        {
            int chapNum = i + 1;
            Rect row = new Rect(card.x + 26f * s, y, card.width - 52f * s, 82f * s);
            GUI.Box(row, GUIContent.none, GirlPowerOrla3DUITheme.CardGlassStyle);

            GUI.Label(new Rect(row.x + 14f * s, row.y + 8f * s, row.width - 150f * s, 26f * s), names[i], new GUIStyle(GirlPowerOrla3DUITheme.BodyLightStyle) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(15f * s) });
            GUI.Label(new Rect(row.x + 14f * s, row.y + 34f * s, row.width - 150f * s, 40f * s), descs[i], new GUIStyle(GirlPowerOrla3DUITheme.SmallMutedStyle) { normal = { textColor = new Color(0.88f, 0.92f, 0.95f) }, fontSize = Mathf.RoundToInt(12f * s) });

            // Saved stars display
            int stars = GetChapterBestStars(chapNum);
            for (int st = 0; st < 3; st++)
                GUI.DrawTexture(new Rect(row.xMax - 122f * s + st * 22f * s, row.y + 10f * s, 20f * s, 20f * s),
                    st < stars ? GirlPowerOrla3DUITheme.IconStarFilled : GirlPowerOrla3DUITheme.IconStarEmpty);

            if (GUI.Button(new Rect(row.xMax - 124f * s, row.y + 38f * s, 110f * s, 34f * s), IsEnglish ? "PLAY" : "JOGAR", GirlPowerOrla3DUITheme.BtnPrimaryStyle))
                StartChapter(chapNum);

            y += 90f * s;
        }
    }

    private void DrawSettingsModalContent(Rect card, float s)
    {
        float x = card.x + 36f * s;
        float w = card.width - 72f * s;
        float y = card.y + 46f * s;

        // Volume sliders
        float musicVol = audioController != null ? audioController.musicVolume : 0.14f;
        float sfxVol = audioController != null ? audioController.sfxVolume : 0.45f;
        float oceanVol = audioController != null ? audioController.oceanVolume : 0.22f;

        GUI.Label(new Rect(x, y, 220f * s, 28f * s), (IsEnglish ? "Music Volume: " : "Volume da Música: ") + Mathf.RoundToInt(musicVol * 100f) + "%", GirlPowerOrla3DUITheme.BodyDarkStyle);
        float newMusic = GUI.HorizontalSlider(new Rect(x + 230f * s, y + 8f * s, w - 230f * s, 22f * s), musicVol, 0f, 0.6f);
        if (Mathf.Abs(newMusic - musicVol) > 0.005f && audioController != null) audioController.SetMusicVolume(newMusic);
        y += 42f * s;

        GUI.Label(new Rect(x, y, 220f * s, 28f * s), (IsEnglish ? "SFX Volume: " : "Efeitos Sonoros: ") + Mathf.RoundToInt(sfxVol * 100f) + "%", GirlPowerOrla3DUITheme.BodyDarkStyle);
        float newSfx = GUI.HorizontalSlider(new Rect(x + 230f * s, y + 8f * s, w - 230f * s, 22f * s), sfxVol, 0f, 1f);
        if (Mathf.Abs(newSfx - sfxVol) > 0.005f && audioController != null) audioController.SetSfxVolume(newSfx);
        y += 42f * s;

        GUI.Label(new Rect(x, y, 220f * s, 28f * s), (IsEnglish ? "Ocean Ambience: " : "Som do Mar: ") + Mathf.RoundToInt(oceanVol * 100f) + "%", GirlPowerOrla3DUITheme.BodyDarkStyle);
        float newOcean = GUI.HorizontalSlider(new Rect(x + 230f * s, y + 8f * s, w - 230f * s, 22f * s), oceanVol, 0f, 0.7f);
        if (Mathf.Abs(newOcean - oceanVol) > 0.005f && audioController != null) audioController.SetOceanVolume(newOcean);
        y += 50f * s;

        // Quality selector
        GUI.Label(new Rect(x, y, 200f * s, 36f * s), IsEnglish ? "Graphics Quality" : "Qualidade Gráfica", GirlPowerOrla3DUITheme.BodyDarkStyle);
        string[] qNames = IsEnglish ? new[] { "Low", "Medium", "High" } : new[] { "Baixa", "Média", "Alta" };
        int[] qIndices = { 1, 2, Mathf.Min(4, QualitySettings.names.Length - 1) };
        float qw = (w - 205f * s) / 3f - 6f * s;
        for (int i = 0; i < 3; i++)
        {
            bool sel = QualitySettings.GetQualityLevel() == qIndices[i];
            if (GUI.Button(new Rect(x + 205f * s + i * (qw + 8f * s), y, qw, 36f * s), qNames[i], sel ? GirlPowerOrla3DUITheme.BtnPrimaryStyle : GirlPowerOrla3DUITheme.BtnTileStyle))
                QualitySettings.SetQualityLevel(qIndices[i], true);
        }
        y += 50f * s;

        // Touch Joystick mode
        GUI.Label(new Rect(x, y, 200f * s, 36f * s), IsEnglish ? "On-Screen Joystick" : "Joystick Virtual", GirlPowerOrla3DUITheme.BodyDarkStyle);
        string[] mNames = IsEnglish ? new[] { "Auto", "Off", "On" } : new[] { "Auto", "Oculto", "Visível" };
        for (int i = 0; i < 3; i++)
        {
            bool sel = (int)ControlMode == i;
            if (GUI.Button(new Rect(x + 205f * s + i * (qw + 8f * s), y, qw, 36f * s), mNames[i], sel ? GirlPowerOrla3DUITheme.BtnPrimaryStyle : GirlPowerOrla3DUITheme.BtnTileStyle))
            {
                ControlMode = (TouchControlMode)i;
                SaveUserPreferences();
            }
        }
        y += 50f * s;

        // Challenge Timer toggle + Language toggle
        string timerLbl = (IsEnglish ? "Chapter Timer: " : "Tempo de Desafio: ") + (challengeTimerEnabled ? "ON" : "OFF");
        if (GUI.Button(new Rect(x, y, (w - 14f * s) * 0.5f, 40f * s), timerLbl, challengeTimerEnabled ? GirlPowerOrla3DUITheme.BtnPrimaryStyle : GirlPowerOrla3DUITheme.BtnTileStyle))
        {
            challengeTimerEnabled = !challengeTimerEnabled;
            SaveUserPreferences();
        }

        string langLbl = LanguageIndex == 1 ? "Language: EN" : (LanguageIndex == 2 ? "Idioma: ES" : "Idioma: PT-BR");
        if (GUI.Button(new Rect(x + (w + 14f * s) * 0.5f, y, (w - 14f * s) * 0.5f, 40f * s), langLbl, GirlPowerOrla3DUITheme.BtnTileStyle))
        {
            LanguageIndex = (LanguageIndex + 1) % 3;
            SaveUserPreferences();
        }
    }

    private void DrawControlsModalContent(Rect card, float s)
    {
        float x = card.x + 34f * s;
        float w = card.width - 68f * s;
        float y = card.y + 44f * s;

        var rows = IsEnglish
            ? new (string key, string desc)[]
            {
                ("W A S D / Arrows", "Walk around the promenade, fair & sunny beach"),
                ("SHIFT", "Sprint faster along the coast"),
                ("E / Click", "Interact with cart, shops, basil pot & neighbors"),
                ("P  /  C", "Paint houses or street art  /  Change paint color"),
                ("B  /  G", "Call pets (Pipoca & Mingau)  /  Gift & befriend"),
                ("T  /  R", "Switch Time of Day  /  Switch High & Low Tide"),
                ("Scroll / ESC", "Camera Zoom  /  Pause Menu")
            }
            : new (string key, string desc)[]
            {
                ("W A S D / Setas", "Caminhar pela orla, feira e praia"),
                ("SHIFT", "Correr mais rápido pelo calçadão"),
                ("E / Clique", "Interagir com carrinho, lojas, manjericão e vizinhos"),
                ("P  /  C", "Pintar casas (rolo manual)  /  Trocar cor da tinta"),
                ("B  /  K  /  L", "Chamar/Farejar Pipoca  /  Truques  /  Chamar Polícia (190)"),
                ("V  /  TAB", "Skate, Patinete, Patins  /  Abrir Cardápio"),
                ("T  /  R  /  ESC", "Horário  /  Maré Alta e Baixa  /  Pausa")
            };

        for (int i = 0; i < rows.Length; i++)
        {
            Rect r = new Rect(x, y, w, 42f * s);
            GUI.Box(r, GUIContent.none, GirlPowerOrla3DUITheme.CardGlassStyle);

            Rect keyBadge = new Rect(r.x + 8f * s, r.y + 6f * s, 148f * s, 30f * s);
            GUI.Box(keyBadge, GUIContent.none, GirlPowerOrla3DUITheme.PillGoldStyle);
            GUI.Label(keyBadge, rows[i].key, new GUIStyle(GirlPowerOrla3DUITheme.BadgeTextStyle) { normal = { textColor = new Color(0.28f, 0.18f, 0.10f) }, fontSize = Mathf.RoundToInt(12f * s) });

            GUI.Label(new Rect(r.x + 168f * s, r.y + 4f * s, r.width - 178f * s, 34f * s), rows[i].desc, new GUIStyle(GirlPowerOrla3DUITheme.BodyLightStyle) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(13f * s) });
            y += 48f * s;
        }
    }

    private void DrawCreditsModalContent(Rect card, float s)
    {
        float y = card.y + 56f * s;
        GUI.DrawTexture(new Rect(card.x + (card.width - 84f * s) * 0.5f, y, 84f * s, 84f * s), GirlPowerOrla3DUITheme.IconLogoEmblem);
        y += 98f * s;

        GUIStyle center = new GUIStyle(GirlPowerOrla3DUITheme.BodyDarkStyle)
        {
            alignment = TextAnchor.UpperCenter,
            fontSize = Mathf.RoundToInt(16f * s)
        };
        string text = IsEnglish
            ? "Orla das Fadas\n\nA cozy coastal adventure about ice cream, friendship,\ncreative neighborhood painting, and restoring the coast.\n\nProcedural 3D art, custom stylized shaders,\nand coastal synthesizer audio crafted in Unity."
            : "Orla das Fadas\n\nUma aventura costeira aconchegante sobre sorvetes,\namizade, pintura criativa e a restauração da orla.\n\nArte 3D estilizada, shaders customizados\ne trilha costeira procedural criados na Unity.";
        GUI.Label(new Rect(card.x + 42f * s, y, card.width - 84f * s, 210f * s), text, center);
    }

    private void DrawStatRow(Rect box, int row, float s, string label, string val, Color valCol)
    {
        float ry = box.y + 12f * s + row * 36f * s;
        GUIStyle leftSt = new GUIStyle(GirlPowerOrla3DUITheme.BodyLightStyle) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(15f * s) };
        GUIStyle rightSt = new GUIStyle(GirlPowerOrla3DUITheme.BodyLightStyle) { alignment = TextAnchor.MiddleRight, fontSize = Mathf.RoundToInt(17f * s), normal = { textColor = valCol } };
        GUI.Label(new Rect(box.x + 18f * s, ry, box.width * 0.65f, 30f * s), label, leftSt);
        GUI.Label(new Rect(box.x + box.width * 0.65f, ry, box.width * 0.35f - 18f * s, 30f * s), val, rightSt);
    }

    public static string FormatSeconds(float sec)
    {
        int total = Mathf.Max(0, Mathf.CeilToInt(sec));
        return (total / 60).ToString("0") + ":" + (total % 60).ToString("00");
    }
}
