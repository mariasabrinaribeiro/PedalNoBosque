using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.InputSystem;

public class GameUIController : MonoBehaviour
{
    public static GameUIController Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] private bool forceMobileUI = true; // Enabled by default in Editor for testing
    private bool useSwipeMode = true; // Toggle between swipe/drag and on-screen buttons

    [Header("Candy Palette Colors")]
    public Color candyPink = new Color(1f, 0.482f, 0.773f, 1f); // #ff7bc5 (Bubblegum Pink)
    public Color candyPurple = new Color(0.368f, 0.235f, 0.502f, 1f); // #5e3c80 (Dark Theme Purple)
    public Color candyLightPurple = new Color(0.545f, 0.373f, 0.663f, 1f); // #8b5fa9 (Light Purple)
    public Color shadowColor = new Color(0.2f, 0.118f, 0.294f, 0.5f); // Deep semi-transparent shadow
    public Color candyGreen = new Color(0.4f, 0.9f, 0.6f, 1f); // For score rewards

    private Transform playButton;
    private Transform pauseButton;
    private Transform exitButton;
    private Canvas mainCanvas;
    private DriverPro carDriver;

    // Mobile inputs state (for buttons mode)
    private bool isLeftPressed = false;
    private bool isRightPressed = false;
    private bool isForwardPressed = false;
    private bool isReversePressed = false;

    // UI elements references
    private GameObject menuPanel;
    private GameObject hudPanel;
    private GameObject gameOverPanel;
    private GameObject victoryPanel;
    private Image victoryBackdrop;
    private static readonly Vector2[] DeliveryStops =
    {
        new Vector2(59.3f, 12f),
        new Vector2(49f, 15f),
        new Vector2(59.3f, 26f)
    };
    private GameObject deliveryStop;
    private Collider2D originalDeliveryMat;
    private bool moveDeliveryMat;
    private TextMeshProUGUI deliveryProgressText;
    private int completedDeliveries;
    private int totalDonutsInScene;
    private int deliveredDonutsCount;
    private float deliveryVictoryTime = -1f;
    private GameObject joystickContainer;
    private RectTransform joystickKnob;
    private TextMeshProUGUI warningText;
    private float warningFadeTime = -1f;
    private AudioSource introMusicSource;
    private AudioSource gameplayMusicSource;

    // HUD child references
    private Slider healthSlider;
    private TextMeshProUGUI cargoText;
    private TextMeshProUGUI scoreText;
    private TextMeshProUGUI speedText;
    private TextMeshProUGUI hpLabelText;

    private RawImage vignetteImage;
    private float nextHeartbeatTime = 0f;

    private GameObject missionPanel;
    private TextMeshProUGUI missionDescText;
    private TextMeshProUGUI missionProgressText;

    private GameObject bossHealthPanel;
    private Image bossHealthFillImage;
    private TextMeshProUGUI bossHealthText;

    // Navigation Pointer
    private GameObject navArrow;
    private SpriteRenderer navArrowSR;
    private RectTransform edgeNavArrow;
    private Image edgeNavImage;
    private float lastHapticTime = -1f;
    private float nextTrailTime = 0f;
    private Sprite cachedPuffSprite;
    private bool usedReviveAdThisRun = false;
    private bool usedDoublePointsThisRun = false;
    private GameObject reviveAdBtnObj;
    private GameObject doublePointsAdBtnObj;

    private bool IsDonuts2Scene =>
        mainCanvas != null && mainCanvas.gameObject.scene.path.Contains("Donuts");

    private bool UsesAula2SortingLayers =>
        mainCanvas != null && mainCanvas.gameObject.scene.path == "Assets/Scenes/aula 2.unity";
    private List<GameObject> cachedDeliveryPoints = new List<GameObject>();
    private float lastTargetSearchTime = -1f;
    private float targetSearchInterval = 0.25f;
    private GameObject currentNavigationTarget = null;

    private int lastHealthValue = -1;
    private int lastCargoValue = -1;
    private int lastMaxCargoValue = -1;
    private int lastScoreValue = -1;
    private int lastSpeedValue = -1;

    private List<GameObject> mobileHUDButtons = new List<GameObject>();
    private Vector2 startTouchPos;
    private bool isDraggingJoystick = false;
    private int joystickFingerId = -1; // -1 means not dragging. -2 means mouse drag.

    private GameObject gameplayToggleBtnObj;
    private TextMeshProUGUI gameplayToggleTxt;

    private GameObject debugPanel;
    private TextMeshProUGUI sliderLabel;
    private TextMeshProUGUI logTextArea;
    private List<string> debugLogs = new List<string>();

    private float lastTapTime = 0f;
    private float lastClickTime = 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnSceneLoaded()
    {
        // Subscribe to sceneLoaded event so it runs on every reload/scene change
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoadedCallback;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoadedCallback;

        // Run initially for the active scene
        InitializeControllerForActiveScene();
    }

    private static void OnSceneLoadedCallback(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        InitializeControllerForActiveScene();
    }

    private static void InitializeControllerForActiveScene()
    {
        // Check if there is a player car in the scene. If so, this is a gameplay scene!
        DriverPro player = FindObjectOfType<DriverPro>();
        if (player == null) return;

        GameObject controllerObj = GameObject.Find("GameUIController");
        if (controllerObj == null)
        {
            controllerObj = new GameObject("GameUIController");
            controllerObj.AddComponent<GameUIController>();
            controllerObj.AddComponent<EnemySpawner>(); // Auto-attach spawner to manage enemies
        }

        if (GameAudioController.Instance == null && controllerObj.GetComponent<GameAudioController>() == null)
        {
            controllerObj.AddComponent<GameAudioController>();
        }

        if (AdsManager.Instance == null && controllerObj.GetComponent<AdsManager>() == null)
        {
            controllerObj.AddComponent<AdsManager>();
        }

        if (MissionManager.Instance == null && controllerObj.GetComponent<MissionManager>() == null)
        {
            controllerObj.AddComponent<MissionManager>();
        }

        if (FindObjectOfType<AmbientGlitterManager>() == null && controllerObj.GetComponent<AmbientGlitterManager>() == null)
        {
            controllerObj.AddComponent<AmbientGlitterManager>();
        }

        if (GameCameraController.Instance == null && Camera.main != null &&
            Camera.main.GetComponent<GameCameraController>() == null)
        {
            Camera.main.gameObject.AddComponent<GameCameraController>();
        }
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        // Copy sprites to Resources dynamically in editor
#if UNITY_EDITOR
        string resourcesDir = Application.dataPath + "/Resources";
        if (!System.IO.Directory.Exists(resourcesDir))
        {
            System.IO.Directory.CreateDirectory(resourcesDir);
        }
        // Copy pink house sprite
        string srcHouse = Application.dataPath + "/GameDev.tv - Delivery Dash Assets/Houses/house3frontpink.png";
        string destHouse = resourcesDir + "/house3frontpink.png";
        if (System.IO.File.Exists(srcHouse) && !System.IO.File.Exists(destHouse))
        {
            System.IO.File.Copy(srcHouse, destHouse);
        }
#endif

        if (FindObjectOfType<EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        SetupUI();
    }

    private void Start()
    {
        FindDriver();
        EnsureSpeedPickupsReady();
        if (IsDonuts2Scene) CreateDeliveryRoute();
        else EnhanceDeliveryZone();
        CreateNavigationArrow();
        DisableNonInteractiveRaycasts();

        // Start game in main menu state (paused)
        SetGameState(true);
    }

    private void Update()
    {
        if (carDriver == null) return;

        // 1. Update HUD stats
        if (healthSlider != null) healthSlider.value = carDriver.health;
        
        if (hpLabelText != null && carDriver.health != lastHealthValue)
        {
            lastHealthValue = carDriver.health;
            hpLabelText.text = "VIDA: " + lastHealthValue + "%";
        }
        
        if (cargoText != null && (carDriver.cargo != lastCargoValue || carDriver.maxCargo != lastMaxCargoValue))
        {
            lastCargoValue = carDriver.cargo;
            lastMaxCargoValue = carDriver.maxCargo;
            cargoText.text = (IsDonuts2Scene ? "DONUTS: " : "SORVETES: ") + lastCargoValue + " / " + lastMaxCargoValue;
        }
        
        if (scoreText != null && carDriver.score != lastScoreValue)
        {
            lastScoreValue = carDriver.score;
            scoreText.text = "PONTOS: " + lastScoreValue.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));

            // Vitória ao atingir 10.000.000 (10 Milhões) ou mais pontos!
            if (!IsDonuts2Scene && lastScoreValue >= 10000000)
            {
                ShowVictory();
            }
        }

        if (IsDonuts2Scene && Time.timeScale > 0f && carDriver != null && carDriver.displaySpeed > 1.2f && Time.time >= nextTrailTime)
        {
            nextTrailTime = Time.time + 0.12f;
            SpawnCandyTrailPuff(carDriver.transform.position - carDriver.transform.up * 0.8f);
        }

        if (deliveryVictoryTime > 0f && Time.timeScale > 0f && Time.time >= deliveryVictoryTime)
        {
            deliveryVictoryTime = -1f;
            ShowVictory();
        }

        // 2. Handle Vignette low-health pulse and heartbeat audio
        if (vignetteImage != null)
        {
            if (carDriver.health < 20)
            {
                float pulse = Mathf.PingPong(Time.time * 3f, 1f);
                vignetteImage.color = Color.Lerp(new Color(0f, 0f, 0f, 0.55f), new Color(0.65f, 0f, 0f, 0.45f), pulse);

                if (Time.time > nextHeartbeatTime)
                {
                    nextHeartbeatTime = Time.time + 0.8f;
                    if (GameAudioController.Instance != null)
                    {
                        GameAudioController.Instance.PlayHeartbeat();
                    }
                }
            }
            else
            {
                vignetteImage.color = new Color(0f, 0f, 0f, 0.55f);
            }
        }

        // 3. Handle Warning fadeout
        if (warningText != null && Time.unscaledTime > warningFadeTime)
        {
            warningText.text = "";
        }

        // 4. Handle Navigation Pointer
        UpdateNavigationPointer();

        // 5. Handle Mobile Touch/Swipe controls if enabled
        if (Time.timeScale > 0.01f)
        {
            if (useSwipeMode)
            {
                HandleSwipeControls();
            }
            else
            {
                // Buttons mode logic
                float steer = (isLeftPressed ? 1f : 0f) + (isRightPressed ? -1f : 0f);
                float move = (isForwardPressed ? 1f : 0f) + (isReversePressed ? -1f : 0f);
                carDriver.SetMobileSteer(steer);
                carDriver.SetMobileMove(move);
            }
        }
    }

    private void FindDriver()
    {
        carDriver = DriverPro.Instance;
    }

    private void SetupUI()
    {
        // Dynamically attach GameCameraController to the Main Camera
        Camera mainCam = Camera.main;
        if (mainCam == null) mainCam = FindObjectOfType<Camera>();
        if (mainCam != null)
        {
            if (mainCam.GetComponent<GameCameraController>() == null)
            {
                mainCam.gameObject.AddComponent<GameCameraController>();
            }
        }

        mainCanvas = FindObjectOfType<Canvas>();
        
        // Fix EventSystem StandaloneInputModule crash under New Input System
        UnityEngine.EventSystems.EventSystem eventSystem = FindObjectOfType<UnityEngine.EventSystems.EventSystem>();
        if (eventSystem != null)
        {
            var oldModule = eventSystem.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            if (oldModule != null)
            {
                Destroy(oldModule);
                eventSystem.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
        }

        if (mainCanvas == null) return;

        CanvasScaler scaler = mainCanvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = mainCanvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // Deactivate original scene UI elements (Panel and Pause) to prevent overlap
        Transform originalPanel = mainCanvas.transform.Find("Panel");
        if (originalPanel != null)
        {
            originalPanel.gameObject.SetActive(false);
        }
        Transform originalPause = mainCanvas.transform.Find("Pause");
        if (originalPause != null)
        {
            originalPause.gameObject.SetActive(false);
        }

        // Find standard buttons in scene
        playButton = mainCanvas.transform.Find("Play");
        pauseButton = mainCanvas.transform.Find("Pause");
        exitButton = mainCanvas.transform.Find("Exit");

        // Dynamically create standard buttons if they are missing (e.g. in new scenes like aula 3)
        if (playButton == null)
        {
            GameObject playObj = new GameObject("Play");
            playObj.transform.SetParent(mainCanvas.transform, false);
            playObj.AddComponent<RectTransform>();
            playButton = playObj.transform;
        }
        if (pauseButton == null)
        {
            GameObject pauseObj = new GameObject("Pause");
            pauseObj.transform.SetParent(mainCanvas.transform, false);
            pauseObj.AddComponent<RectTransform>();
            pauseButton = pauseObj.transform;
        }
        if (exitButton == null)
        {
            GameObject exitObj = new GameObject("Exit");
            exitObj.transform.SetParent(mainCanvas.transform, false);
            exitObj.AddComponent<RectTransform>();
            exitButton = exitObj.transform;
        }

        // Style buttons
        StyleButton(playButton, "JOGAR", candyPink);
        StyleButton(pauseButton, "||", candyPink);
        StyleButton(exitButton, "SAIR", candyPink);

        // Remove the buggy "Game over" button parented to tree in the scene if it exists!
        // This stops it from showing in world space. We find it by name.
        GameObject buggyGameOver = GameObject.Find("tree2 (10)/Button");
        if (buggyGameOver != null)
        {
            Destroy(buggyGameOver);
        }
        else
        {
            // Try to find any other world space Button named "Button"
            GameObject worldButton = GameObject.Find("Button");
            if (worldButton != null && worldButton.transform.parent != null && !worldButton.transform.parent.name.Contains("Canvas") && !worldButton.transform.parent.name.Contains("Panel"))
            {
                Destroy(worldButton);
            }
        }

        // Destroy the duplicate Canvas-based "Button" (Game over text) if it exists, to avoid overlapping
        if (mainCanvas != null)
        {
            Transform staticGameOverBtn = mainCanvas.transform.Find("Button");
            if (staticGameOverBtn != null)
            {
                Destroy(staticGameOverBtn.gameObject);
            }
        }

        // Create UI panels
        CreateMenuPanel();
        CreateHUDPanel();
        CreateGameOverPanel();
        CreateVictoryPanel();
        CreateJoystickUI();

        CreateVignetteOverlay();
        CreateMissionPanel();
        CreateBossHealthBarUI();

        // Attach TextJuice dynamically to HUD text counters
        if (cargoText != null && cargoText.GetComponent<TextJuice>() == null) cargoText.gameObject.AddComponent<TextJuice>();
        if (scoreText != null && scoreText.GetComponent<TextJuice>() == null) scoreText.gameObject.AddComponent<TextJuice>();
        if (hpLabelText != null && hpLabelText.GetComponent<TextJuice>() == null) hpLabelText.gameObject.AddComponent<TextJuice>();

        // NOTA (ETAPA 1 - Tiro Triplo): Em cenas Donuts (IsDonuts2Scene), SpawnMobileHUD() não é chamado,
        // então BtnShoot ("ATIRAR") não é criado no mobile; o tiro triplo funciona via teclado (Space)
        // sem conflito com o HUD superior. Em cenas não-Donuts, BtnShoot fica no canto inferior direito.
        if (!IsDonuts2Scene)
        {
            SpawnMobileHUD();
            CreateDebugPanel();
            CreateGameplayControlToggle();
        }
    }

    private void SetupMusicSources()
    {
        if (introMusicSource == null)
            introMusicSource = CreateMusicSource("Audio/intro_menu", 0.65f);

        if (gameplayMusicSource == null)
            gameplayMusicSource = CreateMusicSource("Audio/gameplay_music", 0.55f);
    }

    private AudioSource CreateMusicSource(string resourcePath, float volume)
    {
        AudioClip clip = Resources.Load<AudioClip>(resourcePath);
        if (clip == null) return null;

        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.playOnAwake = false;
        src.ignoreListenerPause = true;
        src.volume = volume;
        return src;
    }

    private void CreateMenuPanel()
    {
        SetupMusicSources();

        menuPanel = new GameObject("MenuPanel");
        menuPanel.transform.SetParent(mainCanvas.transform, false);

        RectTransform panelRect = menuPanel.AddComponent<RectTransform>();
        Image panelImage = menuPanel.AddComponent<Image>();

        Sprite coverSprite = Resources.Load<Sprite>("art/title_screen_cover");

        if (IsDonuts2Scene)
        {
            BuildDonutsStartMenu(panelRect, panelImage, coverSprite);
            return;
        }

        if (coverSprite != null)
        {
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = Vector2.zero; // Fullscreen

            panelImage.sprite = coverSprite;
            panelImage.type = Image.Type.Simple;
        }
        else
        {
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(600, 750);

            panelImage.sprite = CreateRoundedRectSprite(400, 500, 32, new Color(0.368f, 0.235f, 0.502f, 0.85f), candyPink, 4, shadowColor);
            panelImage.type = Image.Type.Sliced;
        }

        // Reparent Play and Exit to this panel
        if (playButton != null)
        {
            playButton.SetParent(menuPanel.transform, false);
            RectTransform playRect = playButton.GetComponent<RectTransform>();
            playRect.anchoredPosition = new Vector2(0, 120);
            playRect.sizeDelta = new Vector2(350, 95);
        }

        if (exitButton != null)
        {
            exitButton.SetParent(menuPanel.transform, false);
            RectTransform exitRect = exitButton.GetComponent<RectTransform>();
            exitRect.anchoredPosition = new Vector2(0, -60);
            exitRect.sizeDelta = new Vector2(350, 95);
        }

        // Add Title Text only when there is no cover artwork
        if (coverSprite == null)
        {
            GameObject titleObj = new GameObject("MenuTitle");
            titleObj.transform.SetParent(menuPanel.transform, false);
            RectTransform titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchoredPosition = new Vector2(0, 260);
            titleRect.sizeDelta = new Vector2(500, 100);

            TextMeshProUGUI titleText = titleObj.AddComponent<TextMeshProUGUI>();
            titleText.text = "GIRL POWER";
            titleText.font = GetTMProFont();
            titleText.fontSize = 36;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = Color.white;
            titleText.outlineColor = candyPurple;
            titleText.outlineWidth = 0.25f;
        }
    }

    private void BuildDonutsStartMenu(RectTransform panelRect, Image panelImage, Sprite coverSprite)
    {
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = Vector2.zero;

        if (coverSprite != null)
        {
            panelImage.sprite = coverSprite;
            panelImage.type = Image.Type.Simple;
            panelImage.preserveAspect = false;
            panelImage.color = Color.white;
        }
        else
        {
            panelImage.color = new Color(0.14f, 0.07f, 0.25f, 0.92f);
        }

        // Botões JOGAR e SAIR com o mesmo tamanho, cor e alinhamento central da tela padrão
        if (playButton != null)
        {
            playButton.SetParent(menuPanel.transform, false);
            RectTransform playRect = playButton.GetComponent<RectTransform>();
            playRect.anchorMin = new Vector2(0.5f, 0.5f);
            playRect.anchorMax = new Vector2(0.5f, 0.5f);
            playRect.pivot = new Vector2(0.5f, 0.5f);
            playRect.anchoredPosition = new Vector2(0, 120);
            playRect.sizeDelta = new Vector2(350, 95);
        }

        if (exitButton != null)
        {
            exitButton.SetParent(menuPanel.transform, false);
            RectTransform exitRect = exitButton.GetComponent<RectTransform>();
            exitRect.anchorMin = new Vector2(0.5f, 0.5f);
            exitRect.anchorMax = new Vector2(0.5f, 0.5f);
            exitRect.pivot = new Vector2(0.5f, 0.5f);
            exitRect.anchoredPosition = new Vector2(0, -60);
            exitRect.sizeDelta = new Vector2(350, 95);
        }

        // Botão discreto "Como Jogar" no canto inferior direito
        GameObject howToPlayPopup = CreateDonutsHowToPlayPopup(menuPanel.transform);
        howToPlayPopup.SetActive(false);

        GameObject helpBtnObj = new GameObject("BtnHowToPlay");
        helpBtnObj.transform.SetParent(menuPanel.transform, false);
        RectTransform helpRect = helpBtnObj.AddComponent<RectTransform>();
        helpRect.anchorMin = new Vector2(1f, 0f);
        helpRect.anchorMax = new Vector2(1f, 0f);
        helpRect.pivot = new Vector2(1f, 0f);
        helpRect.anchoredPosition = new Vector2(-24, 22);
        helpRect.sizeDelta = new Vector2(175, 44);

        StyleButton(helpBtnObj.transform, "? Como Jogar", new Color(0.22f, 0.12f, 0.36f, 0.85f));
        TextMeshProUGUI helpLabel = helpBtnObj.GetComponentInChildren<TextMeshProUGUI>();
        if (helpLabel != null)
        {
            helpLabel.fontSize = 18;
            helpLabel.color = new Color(1f, 0.92f, 0.60f);
        }

        Button helpBtn = helpBtnObj.GetComponent<Button>();
        if (helpBtn != null)
        {
            helpBtn.onClick.AddListener(() =>
            {
                howToPlayPopup.SetActive(true);
                howToPlayPopup.transform.SetAsLastSibling();
            });
        }

        // Botão discreto de escolha de cor/skin do carrinho no canto inferior esquerdo
        CreateCarSkinSelectorButton(menuPanel.transform);
    }

    private static readonly Color[] CarSkinColors =
    {
        Color.white,
        new Color(1f, 0.72f, 0.88f, 1f),
        new Color(0.68f, 0.98f, 0.84f, 1f),
        new Color(1f, 0.88f, 0.45f, 1f)
    };
    private static readonly string[] CarSkinNames = { "Padrão", "Morango", "Menta", "Dourado" };
    private static readonly int[] CarSkinCosts = { 0, 2000000, 5000000, 10000000 };

    private void CreateCarSkinSelectorButton(Transform parent)
    {
        int selectedIdx = Mathf.Clamp(PlayerPrefs.GetInt("SelectedCarSkin", 0), 0, CarSkinColors.Length - 1);
        ApplyCarSkinColor(selectedIdx);

        GameObject skinBtnObj = new GameObject("BtnCarSkin");
        skinBtnObj.transform.SetParent(parent, false);
        RectTransform skinRect = skinBtnObj.AddComponent<RectTransform>();
        skinRect.anchorMin = new Vector2(0f, 0f);
        skinRect.anchorMax = new Vector2(0f, 0f);
        skinRect.pivot = new Vector2(0f, 0f);
        skinRect.anchoredPosition = new Vector2(24, 22);
        skinRect.sizeDelta = new Vector2(195, 44);

        StyleButton(skinBtnObj.transform, $"Cor: {CarSkinNames[selectedIdx]}", new Color(0.22f, 0.12f, 0.36f, 0.85f));
        TextMeshProUGUI skinLabel = skinBtnObj.GetComponentInChildren<TextMeshProUGUI>();
        if (skinLabel != null)
        {
            skinLabel.fontSize = 17;
            skinLabel.color = new Color(1f, 0.92f, 0.60f);
        }

        Button skinBtn = skinBtnObj.GetComponent<Button>();
        if (skinBtn != null)
        {
            skinBtn.onClick.AddListener(() =>
            {
                int totalPts = PlayerPrefs.GetInt("TotalCandyPoints", 0);
                int cur = PlayerPrefs.GetInt("SelectedCarSkin", 0);
                int next = (cur + 1) % CarSkinColors.Length;
                if (totalPts < CarSkinCosts[next])
                {
                    if (skinLabel != null) skinLabel.text = $"{CarSkinNames[next]} ({CarSkinCosts[next] / 1000000}M pts)";
                    return;
                }
                PlayerPrefs.SetInt("SelectedCarSkin", next);
                ApplyCarSkinColor(next);
                if (skinLabel != null) skinLabel.text = $"Cor: {CarSkinNames[next]}";
            });
        }
    }

    private void ApplyCarSkinColor(int index)
    {
        if (carDriver == null) return;
        Transform spriteChild = carDriver.transform.Find("CarroSprite");
        SpriteRenderer sr = spriteChild != null ? spriteChild.GetComponent<SpriteRenderer>() : carDriver.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.color = CarSkinColors[Mathf.Clamp(index, 0, CarSkinColors.Length - 1)];
        }
    }

    private GameObject CreateDonutsHowToPlayPopup(Transform parent)
    {
        GameObject backdrop = new GameObject("HowToPlayPopup");
        backdrop.transform.SetParent(parent, false);
        RectTransform backdropRect = backdrop.AddComponent<RectTransform>();
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.sizeDelta = Vector2.zero;

        Image backdropImg = backdrop.AddComponent<Image>();
        backdropImg.color = new Color(0.05f, 0.02f, 0.12f, 0.72f);

        GameObject cardObj = new GameObject("HowToPlayCard");
        cardObj.transform.SetParent(backdrop.transform, false);
        RectTransform cardRect = cardObj.AddComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(660, 500);

        Image cardImg = cardObj.AddComponent<Image>();
        cardImg.sprite = CreateRoundedRectSprite(400, 500, 32, new Color(0.22f, 0.12f, 0.36f, 0.97f), candyPink, 4, shadowColor);
        cardImg.type = Image.Type.Sliced;

        GameObject titleObj = new GameObject("PopupTitle");
        titleObj.transform.SetParent(cardObj.transform, false);
        RectTransform titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0, 195);
        titleRect.sizeDelta = new Vector2(480, 56);

        TextMeshProUGUI titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = "COMO JOGAR";
        titleText.font = GetTMProFont();
        titleText.fontSize = 34;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(1f, 0.85f, 0.30f);

        CreateInstructionStepCard(
            cardObj.transform,
            "1",
            "DIRIJA",
            "Arraste na tela (PC: WASD ou Setas)",
            new Color(0.25f, 0.78f, 0.92f),
            106f
        );
        CreateInstructionStepCard(
            cardObj.transform,
            "2",
            "COLETE",
            "Passe sobre os donuts para encher o carrinho",
            candyPink,
            14f
        );
        CreateInstructionStepCard(
            cardObj.transform,
            "3",
            "ENTREGUE",
            "Descarregue no tapete rosa. Recolha todos para vencer!",
            new Color(0.98f, 0.74f, 0.20f),
            -78f
        );

        GameObject closeObj = new GameObject("BtnCloseHowToPlay");
        closeObj.transform.SetParent(cardObj.transform, false);
        RectTransform closeRect = closeObj.AddComponent<RectTransform>();
        closeRect.anchoredPosition = new Vector2(0, -182);
        closeRect.sizeDelta = new Vector2(240, 68);

        StyleButton(closeObj.transform, "ENTENDI", candyPink);
        Button closeBtn = closeObj.GetComponent<Button>();
        if (closeBtn != null)
        {
            closeBtn.onClick.AddListener(() => backdrop.SetActive(false));
        }

        return backdrop;
    }

    private void CreateInstructionStepCard(Transform parent, string stepNumber, string title, string description, Color badgeColor, float yPos)
    {
        GameObject rowObj = new GameObject($"Step_{stepNumber}");
        rowObj.transform.SetParent(parent, false);
        RectTransform rowRect = rowObj.AddComponent<RectTransform>();
        rowRect.anchoredPosition = new Vector2(0, yPos);
        rowRect.sizeDelta = new Vector2(580, 76);

        Image rowBg = rowObj.AddComponent<Image>();
        rowBg.sprite = CreateRoundedRectSprite(580, 76, 18, new Color(0.15f, 0.08f, 0.26f, 0.88f), new Color(1f, 1f, 1f, 0.14f), 2, Color.clear);
        rowBg.type = Image.Type.Sliced;

        // Badge numerado colorido
        GameObject badgeObj = new GameObject("Badge");
        badgeObj.transform.SetParent(rowObj.transform, false);
        RectTransform badgeRect = badgeObj.AddComponent<RectTransform>();
        badgeRect.anchorMin = new Vector2(0f, 0.5f);
        badgeRect.anchorMax = new Vector2(0f, 0.5f);
        badgeRect.pivot = new Vector2(0f, 0.5f);
        badgeRect.anchoredPosition = new Vector2(16, 0);
        badgeRect.sizeDelta = new Vector2(46, 46);

        Image badgeImg = badgeObj.AddComponent<Image>();
        badgeImg.sprite = CreateRoundedRectSprite(46, 46, 14, badgeColor, Color.white, 2, Color.clear);

        GameObject numObj = new GameObject("Number");
        numObj.transform.SetParent(badgeObj.transform, false);
        RectTransform numRect = numObj.AddComponent<RectTransform>();
        numRect.anchorMin = Vector2.zero;
        numRect.anchorMax = Vector2.one;
        numRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI numTxt = numObj.AddComponent<TextMeshProUGUI>();
        numTxt.text = stepNumber;
        numTxt.font = GetTMProFont();
        numTxt.fontSize = 24;
        numTxt.fontStyle = FontStyles.Bold;
        numTxt.alignment = TextAlignmentOptions.Center;
        numTxt.color = Color.white;
        numTxt.raycastTarget = false;

        // Texto do passo
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(rowObj.transform, false);
        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0.5f);
        textRect.anchorMax = new Vector2(1f, 0.5f);
        textRect.pivot = new Vector2(0f, 0.5f);
        textRect.anchoredPosition = new Vector2(78, 0);
        textRect.sizeDelta = new Vector2(-94, 62);

        TextMeshProUGUI stepTxt = textObj.AddComponent<TextMeshProUGUI>();
        stepTxt.text = $"<b><color=#FFD94D>{title}:</color></b> {description}";
        stepTxt.font = GetTMProFont();
        stepTxt.fontSize = 21;
        stepTxt.alignment = TextAlignmentOptions.MidlineLeft;
        stepTxt.color = Color.white;
        stepTxt.raycastTarget = false;
    }

    private void CreateHUDPanel()
    {
        bool compactHud = UsesAula2SortingLayers || IsDonuts2Scene;
        hudPanel = new GameObject("HUDPanel");
        hudPanel.transform.SetParent(mainCanvas.transform, false);

        RectTransform rect = hudPanel.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0, -20);
        rect.sizeDelta = new Vector2(950, compactHud ? 91 : 130);

        Image img = hudPanel.AddComponent<Image>();
        Color hudBgColor = IsDonuts2Scene
            ? new Color(0.56f, 0.27f, 0.63f, 0.88f)
            : new Color(0.368f, 0.235f, 0.502f, compactHud ? 0.85f : 0.8f);
        img.sprite = CreateRoundedRectSprite(950, compactHud ? 91 : 130, 24,
            hudBgColor, candyPink, 3,
            compactHud ? Color.clear : shadowColor, compactHud ? new Vector4(24, 24, 24, 24) : Vector4.zero);
        img.type = Image.Type.Sliced;

        // 1. Health slider (Slider de Vida)
        GameObject sliderObj = new GameObject("HealthSlider");
        sliderObj.transform.SetParent(hudPanel.transform, false);
        RectTransform sliderRect = sliderObj.AddComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0f, 0.5f);
        sliderRect.anchorMax = new Vector2(0f, 0.5f);
        sliderRect.pivot = new Vector2(0f, 0.5f);
        sliderRect.anchoredPosition = compactHud ? new Vector2(28, -17) : new Vector2(50, 0);
        sliderRect.sizeDelta = compactHud ? new Vector2(260, 18) : new Vector2(250, 30);

        healthSlider = sliderObj.AddComponent<Slider>();

        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRect = bgObj.AddComponent<RectTransform>();
        bgRect.sizeDelta = Vector2.zero; // Stretch
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        Image bgImg = bgObj.AddComponent<Image>();
        Color trackColor = compactHud ? new Color32(36, 22, 52, 255) : candyPurple;
        bgImg.sprite = CreateRoundedRectSprite(compactHud ? 260 : 250, compactHud ? 18 : 30,
            compactHud ? 6 : 8, trackColor, trackColor, 0, Color.clear);

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.sizeDelta = compactHud ? new Vector2(-4, -4) : Vector2.zero;

        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(fillArea.transform, false);
        RectTransform fillRect = fillObj.AddComponent<RectTransform>();
        fillRect.sizeDelta = Vector2.zero;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.sprite = CreateRoundedRectSprite(compactHud ? 256 : 250, compactHud ? 14 : 30,
            compactHud ? 5 : 8, candyPink, candyPink, 0, Color.clear);

        healthSlider.fillRect = fillRect;
        healthSlider.minValue = 0;
        healthSlider.maxValue = 100;
        healthSlider.value = 100;

        // Health text label
        GameObject hpLabelObj = new GameObject("Label");
        hpLabelObj.transform.SetParent(sliderObj.transform, false);
        RectTransform hpLabelRect = hpLabelObj.AddComponent<RectTransform>();
        if (compactHud)
        {
            hpLabelRect.anchorMin = hpLabelRect.anchorMax = hpLabelRect.pivot = new Vector2(0f, 0.5f);
        }
        hpLabelRect.anchoredPosition = new Vector2(0, compactHud ? 30 : 35);
        hpLabelRect.sizeDelta = compactHud ? new Vector2(260, 26) : new Vector2(250, 40);
        hpLabelText = hpLabelObj.AddComponent<TextMeshProUGUI>();
        hpLabelText.text = "VIDA: 100%";
        hpLabelText.font = GetTMProFont();
        hpLabelText.fontSize = compactHud ? 22 : 20;
        hpLabelText.fontStyle = FontStyles.Bold;
        hpLabelText.alignment = TextAlignmentOptions.Left;
        hpLabelText.color = Color.white;
        hpLabelText.outlineColor = candyPurple;
        hpLabelText.outlineWidth = 0.2f;

        // 2. Cargo Text
        GameObject cargoObj = new GameObject("TxtCargo");
        cargoObj.transform.SetParent(hudPanel.transform, false);
        RectTransform cargoRect = cargoObj.AddComponent<RectTransform>();
        cargoRect.anchorMin = new Vector2(0.5f, 0.5f);
        cargoRect.anchorMax = new Vector2(0.5f, 0.5f);
        cargoRect.pivot = new Vector2(0.5f, 0.5f);
        cargoRect.anchoredPosition = new Vector2(compactHud ? 0 : -60, 0);
        cargoRect.sizeDelta = compactHud ? new Vector2(280, 44) : new Vector2(300, 80);

        cargoText = cargoObj.AddComponent<TextMeshProUGUI>();
        cargoText.text = IsDonuts2Scene ? "DONUTS: 0 / 3" : "SORVETES: 0 / 3";
        cargoText.font = GetTMProFont();
        cargoText.fontSize = 24;
        cargoText.fontStyle = FontStyles.Bold;
        cargoText.alignment = TextAlignmentOptions.Center;
        cargoText.color = Color.white;
        cargoText.outlineColor = candyPurple;
        cargoText.outlineWidth = 0.2f;

        // 3. Score Text
        GameObject scoreObj = new GameObject("TxtScore");
        scoreObj.transform.SetParent(hudPanel.transform, false);
        RectTransform scoreRect = scoreObj.AddComponent<RectTransform>();
        scoreRect.anchorMin = new Vector2(1f, 0.5f);
        scoreRect.anchorMax = new Vector2(1f, 0.5f);
        scoreRect.pivot = new Vector2(1f, 0.5f);
        scoreRect.anchoredPosition = compactHud ? new Vector2(-28, 0) : new Vector2(-50, 0);
        scoreRect.sizeDelta = compactHud ? new Vector2(270, 44) : new Vector2(250, 80);

        scoreText = scoreObj.AddComponent<TextMeshProUGUI>();
        scoreText.text = "PONTOS: 0";
        scoreText.font = GetTMProFont();
        scoreText.fontSize = compactHud ? 26 : 24;
        scoreText.fontStyle = FontStyles.Bold;
        scoreText.alignment = TextAlignmentOptions.Right;
        scoreText.color = Color.white;
        scoreText.outlineColor = candyPurple;
        scoreText.outlineWidth = 0.2f;

        if (IsDonuts2Scene)
        {
            GameObject progressObj = new GameObject("DeliveryProgress");
            progressObj.transform.SetParent(hudPanel.transform, false);
            RectTransform progressRect = progressObj.AddComponent<RectTransform>();
            progressRect.anchorMin = progressRect.anchorMax = new Vector2(0.5f, 0f);
            progressRect.pivot = new Vector2(0.5f, 1f);
            progressRect.anchoredPosition = new Vector2(0, -10);
            progressRect.sizeDelta = new Vector2(340, 48);
            Image progressBg = progressObj.AddComponent<Image>();
            progressBg.sprite = CreateRoundedRectSprite(340, 48, 18,
                new Color(0.68f, 0.28f, 0.64f, 0.92f), new Color(1f, 0.86f, 0.40f), 2, Color.clear);
            progressBg.raycastTarget = false;

            GameObject labelObj = new GameObject("Text");
            labelObj.transform.SetParent(progressObj.transform, false);
            deliveryProgressText = labelObj.AddComponent<TextMeshProUGUI>();
            deliveryProgressText.rectTransform.sizeDelta = new Vector2(330, 50);
            deliveryProgressText.font = GetTMProFont();
            deliveryProgressText.fontSize = 25;
            deliveryProgressText.fontStyle = FontStyles.Bold;
            deliveryProgressText.alignment = TextAlignmentOptions.Center;
            deliveryProgressText.color = Color.white;
            deliveryProgressText.raycastTarget = false;
            deliveryProgressText.text = "ENTREGAS: 0 / 3";
        }

        // 4. Center Screen Warning Text (desativado na Etapa 1 para manter HUD limpo)
        GameObject warnObj = new GameObject("TxtWarning");
        warnObj.transform.SetParent(mainCanvas.transform, false);
        warnObj.SetActive(false);
        warningText = warnObj.AddComponent<TextMeshProUGUI>();
        warningText.text = "";
        warningText.raycastTarget = false;
    }

    private void CreateGameOverPanel()
    {
        gameOverPanel = new GameObject("GameOverPanel");
        gameOverPanel.transform.SetParent(mainCanvas.transform, false);

        RectTransform panelRect = gameOverPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(600, 750);

        Image panelImage = gameOverPanel.AddComponent<Image>();
        panelImage.sprite = CreateRoundedRectSprite(400, 500, 32, new Color(0.368f, 0.235f, 0.502f, 0.95f), candyPink, 4, shadowColor);
        panelImage.type = Image.Type.Sliced;

        // GameOver Title Text
        GameObject titleObj = new GameObject("GameOverTitle");
        titleObj.transform.SetParent(gameOverPanel.transform, false);
        RectTransform titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0, 240);
        titleRect.sizeDelta = new Vector2(500, 100);

        TextMeshProUGUI titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = "FIM DE JOGO";
        titleText.font = GetTMProFont();
        titleText.fontSize = 44;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = candyPink;
        titleText.outlineColor = candyPurple;
        titleText.outlineWidth = 0.25f;

        // Score Text Label
        GameObject scoreLabelObj = new GameObject("GameOverScore");
        scoreLabelObj.transform.SetParent(gameOverPanel.transform, false);
        RectTransform scoreLabelRect = scoreLabelObj.AddComponent<RectTransform>();
        scoreLabelRect.anchoredPosition = new Vector2(0, 110);
        scoreLabelRect.sizeDelta = new Vector2(500, 80);

        TextMeshProUGUI scoreLabel = scoreLabelObj.AddComponent<TextMeshProUGUI>();
        scoreLabel.text = "PONTUAÇÃO: 0";
        scoreLabel.font = GetTMProFont();
        scoreLabel.fontSize = 28;
        scoreLabel.fontStyle = FontStyles.Bold;
        scoreLabel.alignment = TextAlignmentOptions.Center;
        scoreLabel.color = Color.white;
        scoreLabel.outlineColor = candyPurple;
        scoreLabel.outlineWidth = 0.2f;

        // Rewarded Ad button (REVIVER)
        reviveAdBtnObj = new GameObject("BtnReviveAd");
        reviveAdBtnObj.transform.SetParent(gameOverPanel.transform, false);
        RectTransform reviveRect = reviveAdBtnObj.AddComponent<RectTransform>();
        reviveRect.anchoredPosition = new Vector2(0, 15);
        reviveRect.sizeDelta = new Vector2(350, 82);
        StyleButton(reviveAdBtnObj.transform, "REVIVER (ANÚNCIO)", new Color(0.22f, 0.78f, 0.45f));
        Button reviveBtn = reviveAdBtnObj.GetComponent<Button>();
        if (reviveBtn != null)
        {
            reviveBtn.onClick.RemoveAllListeners();
            reviveBtn.onClick.AddListener(OnReviveWithAdClicked);
        }

        // Restart button (RECOMEÇAR)
        GameObject restartBtnObj = new GameObject("BtnRestart");
        restartBtnObj.transform.SetParent(gameOverPanel.transform, false);
        RectTransform restartRect = restartBtnObj.AddComponent<RectTransform>();
        restartRect.anchoredPosition = new Vector2(0, -95);
        restartRect.sizeDelta = new Vector2(350, 88);

        Button restartBtn = restartBtnObj.AddComponent<Button>();
        Image restartImg = restartBtnObj.AddComponent<Image>();
        restartImg.sprite = CreateRoundedRectSprite(350, 95, 20, candyPink, candyPurple, 4, shadowColor);
        restartImg.type = Image.Type.Simple;

        GameObject restartTxtObj = new GameObject("Text");
        restartTxtObj.transform.SetParent(restartBtnObj.transform, false);
        RectTransform restartTxtRect = restartTxtObj.AddComponent<RectTransform>();
        restartTxtRect.sizeDelta = new Vector2(350, 95);
        restartTxtRect.anchoredPosition = Vector2.zero;

        TextMeshProUGUI restartTxt = restartTxtObj.AddComponent<TextMeshProUGUI>();
        restartTxt.text = "RECOMEÇAR";
        restartTxt.font = GetTMProFont();
        restartTxt.fontSize = 24;
        restartTxt.fontStyle = FontStyles.Bold;
        restartTxt.alignment = TextAlignmentOptions.Center;
        restartTxt.color = Color.white;
        restartTxt.outlineColor = candyPurple;
        restartTxt.outlineWidth = 0.2f;

        restartBtn.onClick.AddListener(() => RestartLevel());
        AddJuicyAnimations(restartBtnObj);

        // Exit button (SAIR)
        GameObject exitBtnObj = new GameObject("BtnGameOverExit");
        exitBtnObj.transform.SetParent(gameOverPanel.transform, false);
        RectTransform exitRect = exitBtnObj.AddComponent<RectTransform>();
        exitRect.anchoredPosition = new Vector2(0, -200);
        exitRect.sizeDelta = new Vector2(350, 95);

        Button exitBtn = exitBtnObj.AddComponent<Button>();
        Image exitImg = exitBtnObj.AddComponent<Image>();
        exitImg.sprite = CreateRoundedRectSprite(350, 95, 20, candyLightPurple, candyPurple, 4, shadowColor);
        exitImg.type = Image.Type.Simple;

        GameObject exitTxtObj = new GameObject("Text");
        exitTxtObj.transform.SetParent(exitBtnObj.transform, false);
        RectTransform exitTxtRect = exitTxtObj.AddComponent<RectTransform>();
        exitTxtRect.sizeDelta = new Vector2(350, 95);
        exitTxtRect.anchoredPosition = Vector2.zero;

        TextMeshProUGUI exitTxt = exitTxtObj.AddComponent<TextMeshProUGUI>();
        exitTxt.text = "SAIR";
        exitTxt.font = GetTMProFont();
        exitTxt.fontSize = 24;
        exitTxt.fontStyle = FontStyles.Bold;
        exitTxt.alignment = TextAlignmentOptions.Center;
        exitTxt.color = Color.white;
        exitTxt.outlineColor = candyPurple;
        exitTxt.outlineWidth = 0.2f;

        exitBtn.onClick.AddListener(() => QuitGame());
        AddJuicyAnimations(exitBtnObj);

        gameOverPanel.SetActive(false);
    }

    private void CreateJoystickUI()
    {
        joystickContainer = new GameObject("JoystickContainer");
        joystickContainer.transform.SetParent(mainCanvas.transform, false);

        RectTransform containerRect = joystickContainer.AddComponent<RectTransform>();
        containerRect.anchorMin = Vector2.zero;
        containerRect.anchorMax = Vector2.one;
        containerRect.sizeDelta = Vector2.zero; // Fullscreen touch capture area

        // Visual Joystick Base
        GameObject baseObj = new GameObject("Base");
        baseObj.transform.SetParent(joystickContainer.transform, false);
        RectTransform baseRect = baseObj.AddComponent<RectTransform>();
        baseRect.sizeDelta = new Vector2(180, 180);
        Image baseImg = baseObj.AddComponent<Image>();
        baseImg.sprite = CreateRoundedRectSprite(180, 180, 90, new Color(0.368f, 0.235f, 0.502f, 0.4f), candyPink, 3, new Color(0,0,0,0));

        // Visual Joystick Knob
        GameObject knobObj = new GameObject("Knob");
        knobObj.transform.SetParent(baseObj.transform, false);
        joystickKnob = knobObj.AddComponent<RectTransform>();
        joystickKnob.sizeDelta = new Vector2(80, 80);
        joystickKnob.anchoredPosition = Vector2.zero;
        Image knobImg = knobObj.AddComponent<Image>();
        knobImg.sprite = CreateRoundedRectSprite(80, 80, 40, candyPink, candyPurple, 2, new Color(0,0,0,0));

        joystickContainer.SetActive(false);
    }

    private void StyleButton(Transform btnTrans, string labelText, Color buttonColor)
    {
        if (btnTrans == null) return;
        btnTrans.gameObject.SetActive(true); // Ensure it is active at runtime if disabled in scene editor

        Button button = btnTrans.GetComponent<Button>();
        if (button == null) button = btnTrans.gameObject.AddComponent<Button>();

        Image img = btnTrans.GetComponent<Image>();
        if (img == null) img = btnTrans.gameObject.AddComponent<Image>();

        img.sprite = CreateRoundedRectSprite(300, 90, 20, buttonColor, candyPurple, 4, shadowColor);
        img.type = Image.Type.Simple;

        button.transition = Button.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.selectedColor = Color.white;
        button.colors = colors;

        Text txt = btnTrans.GetComponentInChildren<Text>();
        if (txt != null) Destroy(txt.gameObject); // replace with TMP

        TextMeshProUGUI tmpTxt = btnTrans.GetComponentInChildren<TextMeshProUGUI>();
        if (tmpTxt == null)
        {
            GameObject tObj = new GameObject("TextTMP");
            tObj.transform.SetParent(btnTrans, false);
            RectTransform tr = tObj.AddComponent<RectTransform>();
            tr.sizeDelta = btnTrans.GetComponent<RectTransform>().sizeDelta;
            tr.anchoredPosition = Vector2.zero;

            tmpTxt = tObj.AddComponent<TextMeshProUGUI>();
        }

        tmpTxt.text = labelText;
        tmpTxt.fontSize = 24;
        tmpTxt.color = Color.white;
        tmpTxt.alignment = TextAlignmentOptions.Center;
        tmpTxt.fontStyle = FontStyles.Bold;
        tmpTxt.font = GetTMProFont();
        tmpTxt.outlineColor = candyPurple;
        tmpTxt.outlineWidth = 0.2f;

        // Click listeners
        button.onClick.RemoveAllListeners();
        if (btnTrans.name == "Play")
        {
            button.onClick.AddListener(() => SetGameState(false));
        }
        else if (btnTrans.name == "Pause")
        {
            button.onClick.AddListener(() => SetGameState(true));
        }
        else if (btnTrans.name == "Exit")
        {
            button.onClick.AddListener(() => QuitGame());
        }

        AddJuicyAnimations(btnTrans.gameObject);
    }

    private void AddJuicyAnimations(GameObject btnObj)
    {
        if (btnObj != null && btnObj.GetComponent<ButtonJuice>() == null)
        {
            btnObj.AddComponent<ButtonJuice>();
        }
    }

    private void SetGameState(bool isPaused)
    {
        if (IsDonuts2Scene && !isPaused && completedDeliveries == 0)
        {
            ShowWarning("Passe sobre o donut perto do carro.");
        }

        if (menuPanel != null)
        {
            if (isPaused && IsDonuts2Scene) menuPanel.transform.SetAsLastSibling();
            menuPanel.SetActive(isPaused);
        }

        if (introMusicSource != null && introMusicSource.clip != null)
        {
            if (isPaused && !introMusicSource.isPlaying)
                introMusicSource.Play();
            else if (!isPaused && introMusicSource.isPlaying)
                introMusicSource.Stop();
        }

        if (gameplayMusicSource != null && gameplayMusicSource.clip != null)
        {
            if (isPaused)
            {
                if (gameplayMusicSource.isPlaying) gameplayMusicSource.Pause();
            }
            else if (!gameplayMusicSource.isPlaying)
            {
                if (gameplayMusicSource.time > 0f) gameplayMusicSource.UnPause();
                else gameplayMusicSource.Play();
            }
        }
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (victoryBackdrop != null) victoryBackdrop.gameObject.SetActive(false);
        if (hudPanel != null) hudPanel.SetActive(!isPaused);
        if (gameplayToggleBtnObj != null) gameplayToggleBtnObj.SetActive(!isPaused);

        if (pauseButton != null)
        {
            pauseButton.gameObject.SetActive(!isPaused);
            RectTransform pauseRect = pauseButton.GetComponent<RectTransform>();
            pauseRect.anchorMin = new Vector2(1, 1);
            pauseRect.anchorMax = new Vector2(1, 1);
            pauseRect.pivot = new Vector2(1, 1);
            pauseRect.anchoredPosition = new Vector2(-40, -40);
            pauseRect.sizeDelta = new Vector2(80, 80);
        }

        // Handle mobile HUD visibility
        bool isMobile = Application.isMobilePlatform || forceMobileUI;
        bool showButtonsHUD = isMobile && !useSwipeMode && !isPaused;

        foreach (var hudBtn in mobileHUDButtons)
        {
            if (hudBtn.name == "BtnShoot")
            {
                hudBtn.SetActive(isMobile && !isPaused);
            }
            else if (hudBtn.name == "BtnDebugToggle")
            {
                hudBtn.SetActive(!isPaused);
            }
            else
            {
                hudBtn.SetActive(showButtonsHUD);
            }
        }

        // Hide joystick when paused
        if (joystickContainer != null)
        {
            joystickContainer.SetActive(false);
            isDraggingJoystick = false;
        }

        Time.timeScale = isPaused ? 0f : 1f;
    }

    public void ShowGameOver()
    {
        Time.timeScale = 0f;
        if (gameplayMusicSource != null && gameplayMusicSource.isPlaying) gameplayMusicSource.Stop();

        if (victoryBackdrop != null && missionPanel != null) missionPanel.SetActive(false);

        if (hudPanel != null) hudPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(false);
        if (pauseButton != null) pauseButton.gameObject.SetActive(false);
        if (gameplayToggleBtnObj != null) gameplayToggleBtnObj.SetActive(false);

        foreach (var hudBtn in mobileHUDButtons)
        {
            hudBtn.SetActive(false);
        }

        if (joystickContainer != null) joystickContainer.SetActive(false);

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            if (reviveAdBtnObj != null)
                reviveAdBtnObj.SetActive(!usedReviveAdThisRun && AdsManager.Instance != null);

            TextMeshProUGUI finalScoreText = gameOverPanel.transform.Find("GameOverScore").GetComponent<TextMeshProUGUI>();
            if (finalScoreText != null && carDriver != null)
            {
                finalScoreText.text = "PONTUAÇÃO FINAL: " + carDriver.score;
            }
        }
    }

    private void OnReviveWithAdClicked()
    {
        if (usedReviveAdThisRun || AdsManager.Instance == null) return;
        AdsManager.Instance.ShowRewardedAd(() =>
        {
            usedReviveAdThisRun = true;
            if (carDriver != null)
            {
                carDriver.health = carDriver.maxHealth;
                carDriver.ActivateGirlPower(4f);
            }
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            SetGameState(false);
        });
    }

    private void CreateVictoryPanel()
    {
        bool isDonuts2 = IsDonuts2Scene;
        if (isDonuts2)
        {
            GameObject backdrop = new GameObject("VictoryBackdrop");
            backdrop.transform.SetParent(mainCanvas.transform, false);
            RectTransform backdropRect = backdrop.AddComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;
            victoryBackdrop = backdrop.AddComponent<Image>();
            victoryBackdrop.color = new Color(0f, 0f, 0f, 0.70f);
            victoryBackdrop.raycastTarget = false;
            backdrop.SetActive(false);
        }

        victoryPanel = new GameObject("VictoryPanel");
        victoryPanel.transform.SetParent(mainCanvas.transform, false);

        RectTransform panelRect = victoryPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(600, isDonuts2 ? 620 : 750);

        Image panelImage = victoryPanel.AddComponent<Image>();
        Color goldTheme = new Color(1f, 0.85f, 0f, 0.95f);
        panelImage.sprite = CreateRoundedRectSprite(400, 500, 32, new Color(0.2f, 0.15f, 0.3f, 0.95f), goldTheme, 4, shadowColor);
        panelImage.type = Image.Type.Sliced;

        // Victory Title Text
        GameObject titleObj = new GameObject("VictoryTitle");
        titleObj.transform.SetParent(victoryPanel.transform, false);
        RectTransform titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0, isDonuts2 ? 215 : 240);
        titleRect.sizeDelta = new Vector2(500, 100);

        TextMeshProUGUI titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = "VITÓRIA!";
        titleText.font = GetTMProFont();
        titleText.fontSize = 48;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = goldTheme;
        titleText.outlineColor = candyPurple;
        titleText.outlineWidth = 0.25f;

        // Subtitle Text
        GameObject subObj = new GameObject("VictorySubtitle");
        subObj.transform.SetParent(victoryPanel.transform, false);
        RectTransform subRect = subObj.AddComponent<RectTransform>();
        subRect.anchoredPosition = new Vector2(0, isDonuts2 ? 135 : 170);
        subRect.sizeDelta = new Vector2(500, 60);

        TextMeshProUGUI subText = subObj.AddComponent<TextMeshProUGUI>();
        subText.text = isDonuts2 ? "FASE CONCLU\u00CDDA!" : "VOC\u00CA VENCEU O BAR\u00C3O!";
        subText.font = GetTMProFont();
        subText.fontSize = isDonuts2 ? 26 : 20;
        subText.fontStyle = FontStyles.Bold;
        subText.alignment = TextAlignmentOptions.Center;
        subText.color = Color.white;

        // Score Text Label
        GameObject scoreLabelObj = new GameObject("VictoryScore");
        scoreLabelObj.transform.SetParent(victoryPanel.transform, false);
        RectTransform scoreLabelRect = scoreLabelObj.AddComponent<RectTransform>();
        scoreLabelRect.anchoredPosition = new Vector2(0, isDonuts2 ? 60 : 90);
        scoreLabelRect.sizeDelta = new Vector2(500, 80);

        TextMeshProUGUI scoreLabel = scoreLabelObj.AddComponent<TextMeshProUGUI>();
        scoreLabel.text = "PONTUAÇÃO: 0";
        scoreLabel.font = GetTMProFont();
        scoreLabel.fontSize = 28;
        scoreLabel.fontStyle = FontStyles.Bold;
        scoreLabel.alignment = TextAlignmentOptions.Center;
        scoreLabel.color = Color.white;

        // Rewarded Ad button (DOBRAR PONTOS 2x)
        doublePointsAdBtnObj = new GameObject("BtnDoublePointsAd");
        doublePointsAdBtnObj.transform.SetParent(victoryPanel.transform, false);
        RectTransform dblRect = doublePointsAdBtnObj.AddComponent<RectTransform>();
        dblRect.anchoredPosition = new Vector2(0, -10);
        dblRect.sizeDelta = new Vector2(350, 76);
        StyleButton(doublePointsAdBtnObj.transform, "DOBRAR PONTOS (2x)", new Color(0.98f, 0.74f, 0.18f));
        Button dblBtn = doublePointsAdBtnObj.GetComponent<Button>();
        if (dblBtn != null)
        {
            dblBtn.onClick.RemoveAllListeners();
            dblBtn.onClick.AddListener(OnDoublePointsWithAdClicked);
        }

        // Restart button
        GameObject restartBtnObj = new GameObject("BtnVictoryRestart");
        restartBtnObj.transform.SetParent(victoryPanel.transform, false);
        RectTransform restartRect = restartBtnObj.AddComponent<RectTransform>();
        restartRect.anchoredPosition = new Vector2(0, -105);
        restartRect.sizeDelta = new Vector2(350, 84);

        Button restartBtn = restartBtnObj.AddComponent<Button>();
        Image restartImg = restartBtnObj.AddComponent<Image>();
        restartImg.sprite = CreateRoundedRectSprite(350, 95, 20,
            isDonuts2 ? new Color(1f, 0.78f, 0.91f) : candyPink, candyPurple, 4, shadowColor);
        if (isDonuts2) restartBtn.targetGraphic = restartImg;
        restartImg.type = Image.Type.Simple;

        GameObject restartTxtObj = new GameObject("Text");
        restartTxtObj.transform.SetParent(restartBtnObj.transform, false);
        RectTransform restartTxtRect = restartTxtObj.AddComponent<RectTransform>();
        restartTxtRect.sizeDelta = new Vector2(350, 95);
        restartTxtRect.anchoredPosition = Vector2.zero;

        TextMeshProUGUI restartTxt = restartTxtObj.AddComponent<TextMeshProUGUI>();
        restartTxt.text = "JOGAR DE NOVO";
        restartTxt.font = GetTMProFont();
        restartTxt.fontSize = isDonuts2 ? 28 : 24;
        restartTxt.fontStyle = FontStyles.Bold;
        restartTxt.alignment = TextAlignmentOptions.Center;
        restartTxt.color = isDonuts2 ? new Color(0.19f, 0.11f, 0.27f) : Color.white;

        restartBtn.onClick.AddListener(() => RestartLevel());
        AddJuicyAnimations(restartBtnObj);

        // Exit button
        GameObject exitBtnObj = new GameObject("BtnVictoryExit");
        exitBtnObj.transform.SetParent(victoryPanel.transform, false);
        RectTransform exitRect = exitBtnObj.AddComponent<RectTransform>();
        exitRect.anchoredPosition = new Vector2(0, isDonuts2 ? -205 : -215);
        exitRect.sizeDelta = new Vector2(350, 84);

        Button exitBtn = exitBtnObj.AddComponent<Button>();
        Image exitImg = exitBtnObj.AddComponent<Image>();
        exitImg.sprite = CreateRoundedRectSprite(350, 95, 20,
            isDonuts2 ? new Color(0.31f, 0.20f, 0.43f) : candyLightPurple,
            isDonuts2 ? new Color(0.72f, 0.59f, 0.82f) : candyPurple, 4, shadowColor);
        if (isDonuts2) exitBtn.targetGraphic = exitImg;
        exitImg.type = Image.Type.Simple;

        GameObject exitTxtObj = new GameObject("Text");
        exitTxtObj.transform.SetParent(exitBtnObj.transform, false);
        RectTransform exitTxtRect = exitTxtObj.AddComponent<RectTransform>();
        exitTxtRect.sizeDelta = new Vector2(350, 95);
        exitTxtRect.anchoredPosition = Vector2.zero;

        TextMeshProUGUI exitTxt = exitTxtObj.AddComponent<TextMeshProUGUI>();
        exitTxt.text = "SAIR";
        exitTxt.font = GetTMProFont();
        exitTxt.fontSize = isDonuts2 ? 28 : 24;
        exitTxt.fontStyle = FontStyles.Bold;
        exitTxt.alignment = TextAlignmentOptions.Center;
        exitTxt.color = Color.white;

        exitBtn.onClick.AddListener(() => QuitGame());
        AddJuicyAnimations(exitBtnObj);

        victoryPanel.SetActive(false);
    }

    public void ShowVictory()
    {
        Time.timeScale = 0f;
        if (gameplayMusicSource != null && gameplayMusicSource.isPlaying) gameplayMusicSource.Stop();

        if (victoryBackdrop != null)
        {
            if (missionPanel != null) missionPanel.SetActive(false);
            if (warningText != null) warningText.text = string.Empty;
            victoryBackdrop.transform.SetAsLastSibling();
            victoryBackdrop.gameObject.SetActive(true);
            victoryPanel.transform.SetAsLastSibling();
        }

        if (hudPanel != null) hudPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(false);
        if (pauseButton != null) pauseButton.gameObject.SetActive(false);
        if (gameplayToggleBtnObj != null) gameplayToggleBtnObj.SetActive(false);

        foreach (var hudBtn in mobileHUDButtons)
        {
            hudBtn.SetActive(false);
        }

        if (joystickContainer != null) joystickContainer.SetActive(false);

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
            if (doublePointsAdBtnObj != null)
                doublePointsAdBtnObj.SetActive(!usedDoublePointsThisRun && AdsManager.Instance != null);

            TextMeshProUGUI finalScoreText = victoryPanel.transform.Find("VictoryScore").GetComponent<TextMeshProUGUI>();
            if (finalScoreText != null && carDriver != null)
            {
                float hpRatio = carDriver.maxHealth > 0 ? (float)carDriver.health / carDriver.maxHealth : 1f;
                int stars = hpRatio >= 0.8f ? 3 : (hpRatio >= 0.45f ? 2 : 1);
                string starStr = new string('★', stars) + new string('☆', 3 - stars);
                int prevTotal = PlayerPrefs.GetInt("TotalCandyPoints", 0);
                PlayerPrefs.SetInt("TotalCandyPoints", prevTotal + carDriver.score);
                finalScoreText.text = $"{starStr}\nPONTUAÇÃO: {carDriver.score:N0}";
            }
        }
    }

    private void OnDoublePointsWithAdClicked()
    {
        if (usedDoublePointsThisRun || AdsManager.Instance == null || carDriver == null) return;
        AdsManager.Instance.ShowRewardedAd(() =>
        {
            usedDoublePointsThisRun = true;
            if (doublePointsAdBtnObj != null) doublePointsAdBtnObj.SetActive(false);

            int bonus = carDriver.score;
            carDriver.score += bonus;
            int prevTotal = PlayerPrefs.GetInt("TotalCandyPoints", 0);
            PlayerPrefs.SetInt("TotalCandyPoints", prevTotal + bonus);

            TextMeshProUGUI finalScoreText = victoryPanel.transform.Find("VictoryScore").GetComponent<TextMeshProUGUI>();
            if (finalScoreText != null)
            {
                float hpRatio = carDriver.maxHealth > 0 ? (float)carDriver.health / carDriver.maxHealth : 1f;
                int stars = hpRatio >= 0.8f ? 3 : (hpRatio >= 0.45f ? 2 : 1);
                string starStr = new string('★', stars) + new string('☆', 3 - stars);
                finalScoreText.text = $"{starStr}\nPONTUAÇÃO (2x): {carDriver.score:N0}";
            }
        });
    }

    private void RestartLevel()
    {
        if (AdsManager.Instance != null)
        {
            AdsManager.Instance.ShowInterstitialIfReady(() =>
            {
                Time.timeScale = 1f;
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            });
            return;
        }
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    private void QuitGame()
    {
        Debug.Log("Exiting Game...");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void ShowWarning(string msg)
    {
        // Instruções textuais sobrepostas no centro da tela removidas na Etapa 1.
        if (warningText != null) warningText.text = string.Empty;
    }

    public void ShowDeliveryMessage(string msg)
    {
        // Feedback de entrega padronizado via áudio + micro-animação/vibração no HUD.
        if (warningText != null) warningText.text = string.Empty;
    }

    /// <summary>
    /// Dispara feedback curto padronizado (áudio, pulso no HUD e vibração leve em mobile) na coleta ou entrega.
    /// </summary>
    public void TriggerActionFeedback(bool isDelivery)
    {
        if (GameAudioController.Instance != null)
        {
            if (isDelivery) GameAudioController.Instance.PlayPowerup();
            else GameAudioController.Instance.PlayHit();
        }

        TMP_Text targetLabel = isDelivery
            ? (deliveryProgressText != null ? (TMP_Text)deliveryProgressText : scoreText)
            : cargoText;

        if (targetLabel != null && targetLabel.TryGetComponent(out TextJuice juice))
        {
            juice.TriggerBump();
        }

        if (isDelivery && carDriver != null)
        {
            EmitCandyConfettiBurst(carDriver.transform.position);
        }

#if UNITY_ANDROID || UNITY_IOS
        if (Application.isMobilePlatform && Time.unscaledTime - lastHapticTime > 0.15f)
        {
            Handheld.Vibrate();
            lastHapticTime = Time.unscaledTime;
        }
#endif
    }

    private void SpawnMobileHUD()
    {
        // Spawns Left, Right, Accelerate, Reverse, and Shoot buttons
        GameObject leftBtn = CreateHUDButton("BtnLeft", "◀", new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(80, 80), 120, 120);
        AddHUDEvent(leftBtn, (pressed) => isLeftPressed = pressed);
        mobileHUDButtons.Add(leftBtn);

        GameObject rightBtn = CreateHUDButton("BtnRight", "▶", new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(220, 80), 120, 120);
        AddHUDEvent(rightBtn, (pressed) => isRightPressed = pressed);
        mobileHUDButtons.Add(rightBtn);

        GameObject accelBtn = CreateHUDButton("BtnAccelerate", "▲", new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-220, 80), 120, 120);
        AddHUDEvent(accelBtn, (pressed) => isForwardPressed = pressed);
        mobileHUDButtons.Add(accelBtn);

        GameObject revBtn = CreateHUDButton("BtnReverse", "▼", new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-80, 80), 120, 120);
        AddHUDEvent(revBtn, (pressed) => isReversePressed = pressed);
        mobileHUDButtons.Add(revBtn);

        // ATIRAR (Shoot) button placed on the right side above drive buttons
        GameObject shootBtn = CreateHUDButton("BtnShoot", "ATIRAR", new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-150, 230), 140, 140);
        AddHUDShootEvent(shootBtn);
        mobileHUDButtons.Add(shootBtn);
    }

    private GameObject CreateHUDButton(string name, string text, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, float width, float height)
    {
        // 1. Parent button captures events with a larger touch target hitbox (25% larger)
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(mainCanvas.transform, false);

        RectTransform rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(width * 1.25f, height * 1.25f);

        Image raycastImg = btnObj.AddComponent<Image>();
        raycastImg.color = Color.clear;

        // 2. Visual container holds the actual graphics and animates scale
        GameObject visualContainer = new GameObject("Visuals");
        visualContainer.transform.SetParent(btnObj.transform, false);
        RectTransform visualRect = visualContainer.AddComponent<RectTransform>();
        visualRect.anchoredPosition = Vector2.zero;
        visualRect.sizeDelta = new Vector2(width, height);

        Image visualImg = visualContainer.AddComponent<Image>();
        Color semiTransPink = new Color(candyPink.r, candyPink.g, candyPink.b, 0.65f);
        visualImg.sprite = CreateRoundedRectSprite((int)width, (int)height, 24, semiTransPink, candyPurple, 4, new Color(0,0,0,0));
        visualImg.type = Image.Type.Simple;

        // 3. Text label inside visuals
        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(visualContainer.transform, false);
        RectTransform txtRect = txtObj.AddComponent<RectTransform>();
        txtRect.anchoredPosition = Vector2.zero;
        txtRect.sizeDelta = new Vector2(width, height);

        TextMeshProUGUI txt = txtObj.AddComponent<TextMeshProUGUI>();
        txt.text = text;
        txt.font = GetTMProFont();
        txt.fontSize = text.Length > 2 ? 24 : 40;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;
        txt.outlineColor = candyPurple;
        txt.outlineWidth = 0.2f;

        btnObj.AddComponent<CanvasGroup>();
        
        // Add ButtonJuice to parent (will animate "Visuals" child)
        btnObj.AddComponent<ButtonJuice>();

        return btnObj;
    }

    private void AddHUDEvent(GameObject btnObj, Action<bool> action)
    {
        EventTrigger trigger = btnObj.GetComponent<EventTrigger>();
        if (trigger == null) trigger = btnObj.AddComponent<EventTrigger>();

        EventTrigger.Entry down = new EventTrigger.Entry();
        down.eventID = EventTriggerType.PointerDown;
        down.callback.AddListener((data) => { action(true); });
        trigger.triggers.Add(down);

        EventTrigger.Entry up = new EventTrigger.Entry();
        up.eventID = EventTriggerType.PointerUp;
        up.callback.AddListener((data) => { action(false); });
        trigger.triggers.Add(up);

        EventTrigger.Entry exit = new EventTrigger.Entry();
        exit.eventID = EventTriggerType.PointerExit;
        exit.callback.AddListener((data) => { action(false); });
        trigger.triggers.Add(exit);
    }

    private void AddHUDShootEvent(GameObject btnObj)
    {
        EventTrigger trigger = btnObj.GetComponent<EventTrigger>();
        if (trigger == null) trigger = btnObj.AddComponent<EventTrigger>();

        EventTrigger.Entry down = new EventTrigger.Entry();
        down.eventID = EventTriggerType.PointerDown;
        down.callback.AddListener((data) => { if (carDriver != null) carDriver.SetMobileShoot(true); });
        trigger.triggers.Add(down);

        EventTrigger.Entry up = new EventTrigger.Entry();
        up.eventID = EventTriggerType.PointerUp;
        up.callback.AddListener((data) => { if (carDriver != null) carDriver.SetMobileShoot(false); });
        trigger.triggers.Add(up);

        EventTrigger.Entry exit = new EventTrigger.Entry();
        exit.eventID = EventTriggerType.PointerExit;
        exit.callback.AddListener((data) => { if (carDriver != null) carDriver.SetMobileShoot(false); });
        trigger.triggers.Add(exit);
    }

    private void HandleSwipeControls()
    {
        if (!joystickContainer.activeSelf)
        {
            joystickContainer.SetActive(true);
        }

        RectTransform baseRect = joystickContainer.transform.Find("Base").GetComponent<RectTransform>();

        // Check touches for multi-touch support using new Input System's Touchscreen
        bool processedTouch = false;
        Touchscreen touchscreen = Touchscreen.current;

        if (touchscreen != null)
        {
            // Check if there are any active touches (phase is not None)
            bool hasActiveTouch = false;
            for (int i = 0; i < touchscreen.touches.Count; i++)
            {
                if (touchscreen.touches[i].phase.ReadValue() != UnityEngine.InputSystem.TouchPhase.None)
                {
                    hasActiveTouch = true;
                    break;
                }
            }

            if (hasActiveTouch)
            {
                // 1. If we are already dragging, check if this touch is our joystick touch
                if (isDraggingJoystick && joystickFingerId >= 0)
                {
                    for (int i = 0; i < touchscreen.touches.Count; i++)
                    {
                        var t = touchscreen.touches[i];
                        var phase = t.phase.ReadValue();
                        
                        if (phase == UnityEngine.InputSystem.TouchPhase.None)
                        {
                            continue;
                        }

                        int tid = t.touchId.ReadValue();
                        if (tid == joystickFingerId)
                        {
                            if (phase == UnityEngine.InputSystem.TouchPhase.Ended || phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                            {
                                StopJoystickDrag(baseRect);
                            }
                            else
                            {
                                UpdateJoystickDrag(t.position.ReadValue(), t.delta.ReadValue(), baseRect);
                            }
                            processedTouch = true;
                            break;
                        }
                    }

                    if (!processedTouch)
                    {
                        StopJoystickDrag(baseRect);
                    }
                }
                // 2. If we are NOT dragging, look for a new touch that is not over UI
                else if (!isDraggingJoystick)
                {
                    for (int i = 0; i < touchscreen.touches.Count; i++)
                    {
                        var t = touchscreen.touches[i];
                        var phase = t.phase.ReadValue();
                        
                        if (phase == UnityEngine.InputSystem.TouchPhase.Began || phase == UnityEngine.InputSystem.TouchPhase.Moved || phase == UnityEngine.InputSystem.TouchPhase.Stationary)
                        {
                            Vector2 touchPos = t.position.ReadValue();
                            
                            // Check if touch is over UI buttons
                            if (IsPointerOverUI(touchPos))
                            {
                                continue;
                            }

                            if (phase == UnityEngine.InputSystem.TouchPhase.Began)
                            {
                                if (Time.unscaledTime - lastTapTime < 0.35f)
                                {
                                    if (carDriver != null)
                                    {
                                        carDriver.Shoot();
                                    }
                                }
                                lastTapTime = Time.unscaledTime;
                            }

                            int tid = t.touchId.ReadValue();
                            StartJoystickDrag(touchPos, tid, baseRect);
                            processedTouch = true;
                            break;
                        }
                    }
                }
            }
        }

        // If no touchscreen touch was processed, fall back to Mouse/Trackpad input
        if (!processedTouch)
        {
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                bool leftPressed = mouse.leftButton.isPressed;
                Vector2 mousePos = mouse.position.ReadValue();

                if (isDraggingJoystick && joystickFingerId == -2)
                {
                    if (leftPressed)
                    {
                        UpdateJoystickDrag(mousePos, mouse.delta.ReadValue(), baseRect);
                    }
                    else
                    {
                        StopJoystickDrag(baseRect);
                    }
                }
                else if (!isDraggingJoystick && leftPressed)
                {
                    if (IsPointerOverUI(mousePos))
                    {
                        // Over UI, do nothing
                    }
                    else
                    {
                        if (mouse.leftButton.wasPressedThisFrame)
                        {
                            if (Time.unscaledTime - lastClickTime < 0.35f)
                            {
                                if (carDriver != null)
                                {
                                    carDriver.Shoot();
                                }
                            }
                            lastClickTime = Time.unscaledTime;
                        }

                        StartJoystickDrag(mousePos, -2, baseRect);
                    }
                }
                else if (isDraggingJoystick)
                {
                    StopJoystickDrag(baseRect);
                }
            }
            else if (isDraggingJoystick)
            {
                StopJoystickDrag(baseRect);
            }
        }
    }

    private void StartJoystickDrag(Vector2 pos, int fingerId, RectTransform baseRect)
    {
        isDraggingJoystick = true;
        joystickFingerId = fingerId;
        startTouchPos = pos;
        
        baseRect.position = pos;
        joystickKnob.anchoredPosition = Vector2.zero;
        baseRect.gameObject.SetActive(true);

        if (carDriver != null)
        {
            carDriver.SetDragging(true);
            carDriver.SetDragDisplacement(Vector2.zero);
        }
    }

    private void UpdateJoystickDrag(Vector2 pos, Vector2 delta, RectTransform baseRect)
    {
        Vector2 displacement = pos - startTouchPos;
        
        // Calculate max drag radius based on physical screen DPI for consistency across mobile and desktop
        float dpi = Screen.dpi;
        if (dpi <= 0) dpi = 96f; // Fallback for desktops / undefined DPIs
        float maxDrag = 0.6f * dpi; // Maximum physical drag is 0.6 inches
        if (maxDrag < 50f) maxDrag = 50f; // safety floor
        
        Vector2 clampedDelta = Vector2.ClampMagnitude(displacement, maxDrag);
        joystickKnob.anchoredPosition = clampedDelta;

        if (carDriver != null)
        {
            // Pass the normalized displacement (0 to 1 magnitude) to ensure identical speed on all devices
            carDriver.SetDragDisplacement(clampedDelta / maxDrag);
        }
    }

    private void StopJoystickDrag(RectTransform baseRect)
    {
        isDraggingJoystick = false;
        joystickFingerId = -1;
        
        if (baseRect != null)
        {
            baseRect.gameObject.SetActive(false);
        }
        
        if (carDriver != null)
        {
            carDriver.SetDragging(false);
            carDriver.SetDragDisplacement(Vector2.zero);
            carDriver.SetMobileSteer(0f);
            carDriver.SetMobileMove(0f);
        }
    }

    private bool IsPointerOverUI(Vector2 screenPosition)
    {
        if (EventSystem.current == null) return false;

        PointerEventData eventDataCurrentPosition = new PointerEventData(EventSystem.current);
        eventDataCurrentPosition.position = screenPosition;

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventDataCurrentPosition, results);
        
        foreach (var result in results)
        {
            if (result.gameObject != null)
            {
                if (joystickContainer != null && (result.gameObject == joystickContainer || result.gameObject.transform.IsChildOf(joystickContainer.transform)))
                {
                    continue;
                }

                // Check if the object or any of its parents has a Button or EventTrigger component
                Button btn = result.gameObject.GetComponentInParent<Button>();
                EventTrigger trigger = result.gameObject.GetComponentInParent<EventTrigger>();
                
                if (btn != null || trigger != null)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private void EnsureSpeedPickupsReady()
    {
        foreach (SpriteRenderer sr in FindObjectsOfType<SpriteRenderer>())
        {
            if (!sr.gameObject.name.ToLower().StartsWith("pickupspeed")) continue;

            sr.gameObject.tag = "Boost item";
            Collider2D col = sr.GetComponent<Collider2D>();
            if (col == null)
            {
                BoxCollider2D box = sr.gameObject.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
            }
            else
            {
                col.isTrigger = true;
            }
        }
    }

    private void CreateDeliveryRoute()
    {
        if (carDriver == null) return;

        GameObject firstPackage = FindNearest(GameObject.FindGameObjectsWithTag("package"));
        if (firstPackage != null)
        {
            Vector3 position = carDriver.transform.position;
            firstPackage.transform.position = new Vector3(position.x, position.y - 3.5f,
                firstPackage.transform.position.z);
        }

        GameObject deliveryMat = GameObject.Find("tapeteee descarga");
        if (deliveryMat != null && deliveryMat.scene == carDriver.gameObject.scene)
        {
            originalDeliveryMat = deliveryMat.GetComponent<Collider2D>();
            // Mantém o tapete original fixo no lugar; paradas 2 e 3 usam o marcador "Parada de entrega"
            moveDeliveryMat = false;

            if (originalDeliveryMat is BoxCollider2D box &&
                deliveryMat.TryGetComponent(out SpriteRenderer matRenderer) && matRenderer.sprite != null)
            {
                Bounds spriteBounds = matRenderer.sprite.bounds;
                Vector2 center = spriteBounds.center;
                if (matRenderer.flipX) center.x = -center.x;
                if (matRenderer.flipY) center.y = -center.y;
                box.offset = center;
                box.size = spriteBounds.size;
            }
        }

        GameObject[] allPackages = GameObject.FindGameObjectsWithTag("package");
        totalDonutsInScene = allPackages.Length;
        deliveredDonutsCount = 0;
        if (deliveryProgressText != null)
        {
            deliveryProgressText.text = $"ENTREGUES: 0 / {totalDonutsInScene}";
        }

        ApplyDonutsVisualPolish(allPackages);

        // Desativa o marcador circular "Parada de entrega": toda descarga ocorre apenas no tapete rosa.
        if (originalDeliveryMat != null && originalDeliveryMat.enabled)
        {
            deliveryStop = null;
        }
        else
        {
            originalDeliveryMat = null;
            deliveryStop = new GameObject("Parada de entrega");
            deliveryStop.transform.position = DeliveryStops[0];
            SpriteRenderer marker = deliveryStop.AddComponent<SpriteRenderer>();
            marker.sprite = CreateRoundedRectSprite(240, 240, 112, new Color(0.21f, 0.10f, 0.30f, 0.78f),
                new Color(1f, 0.84f, 0.35f), 12, Color.clear);
            marker.sortingLayerName = "Default";
            marker.sortingOrder = 10;
            CircleCollider2D trigger = deliveryStop.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1.2f;
        }
    }

    private void ApplyDonutsVisualPolish(GameObject[] packages)
    {
        // Desativa colliders sólidos perdidos em tiles de chão/pista (ex: 512dirt) para o carro não travar na rua
        foreach (Collider2D col in FindObjectsOfType<Collider2D>(true))
        {
            if (col == null || col.isTrigger) continue;
            string n = col.gameObject.name.ToLowerInvariant();
            if (n.Contains("512dirt") || n == "rua" || n.StartsWith("rua") || n.Contains("grama"))
            {
                col.enabled = false;
            }
        }

        if (Camera.main != null)
        {
            Camera.main.backgroundColor = new Color(0.62f, 0.90f, 0.78f, 1f);
        }

        // Flutuação leve nos donuts sem custo pesado de partículas
        if (packages != null)
        {
            for (int i = 0; i < packages.Length; i++)
            {
                if (packages[i] != null && packages[i].GetComponent<CandyDonutBob>() == null)
                {
                    CandyDonutBob bob = packages[i].AddComponent<CandyDonutBob>();
                    bob.phaseOffset = i * 0.45f;
                }
            }
        }

        // Sombra suave sob o carrinho para destacar da pista
        if (carDriver != null && carDriver.transform.Find("CarGroundShadow") == null)
        {
            GameObject shadowObj = new GameObject("CarGroundShadow");
            shadowObj.transform.SetParent(carDriver.transform, false);
            shadowObj.transform.localPosition = new Vector3(0.08f, -0.14f, 0f);
            shadowObj.transform.localScale = new Vector3(1.15f, 0.7f, 1f);

            SpriteRenderer shadowSR = shadowObj.AddComponent<SpriteRenderer>();
            shadowSR.sprite = CreateRoundedRectSprite(128, 80, 38, new Color(0.18f, 0.08f, 0.28f, 0.28f), Color.clear, 0, Color.clear);
            shadowSR.sortingLayerName = "Ground";
            shadowSR.sortingOrder = 6;
        }
    }

    public bool HasDeliveryRoute => originalDeliveryMat != null || deliveryStop != null;

    private int RequiredDeliveryCargo => 1;

    public bool CanUnloadAtRouteStop(Collider2D point, int cargo)
    {
        if (deliveryVictoryTime > 0f) return false;

        Collider2D activeMat = originalDeliveryMat;
        if (activeMat != null)
        {
            if (point != activeMat) return false;
        }
        else if (deliveryStop == null || point.gameObject != deliveryStop)
        {
            return false;
        }

        return cargo > 0;
    }

    public void ShowRoutePickup(int cargo)
    {
        lastTargetSearchTime = -targetSearchInterval - 1f;
    }

    public void CompleteRouteStop(int itemsDelivered = 1)
    {
        completedDeliveries++;
        deliveredDonutsCount += Mathf.Max(1, itemsDelivered);
        if (deliveryProgressText != null)
        {
            deliveryProgressText.text = $"ENTREGUES: {deliveredDonutsCount} / {totalDonutsInScene}";
        }

        lastTargetSearchTime = -targetSearchInterval - 1f;

        // Vitória ao recolher e descarregar todos os donuts da fase no tapete rosa
        if (GameObject.FindGameObjectsWithTag("package").Length == 0)
        {
            deliveryVictoryTime = Time.time + 1.3f;
        }
    }

    private void EnhanceDeliveryZone()
    {
        // Find all delivery spots
        cachedDeliveryPoints.Clear();
        cachedDeliveryPoints.AddRange(GameObject.FindGameObjectsWithTag("Customer"));
        cachedDeliveryPoints.AddRange(GameObject.FindGameObjectsWithTag("Pink House"));
        
        // Also look by name for "Descarga de sorvete"
        foreach (GameObject go in FindObjectsOfType<GameObject>())
        {
            if (go.name.Contains("Descarga de sorvete"))
            {
                if (!cachedDeliveryPoints.Contains(go)) cachedDeliveryPoints.Add(go);
            }
        }

        foreach (GameObject cust in cachedDeliveryPoints)
        {
            // Do NOT change the customer sprite/scale to avoid blocking roads.
            // Just spawn a flat, glowing pink candy circle centered on the delivery spot!
            GameObject matObj = new GameObject("CandyDeliveryZoneMat");
            matObj.transform.position = cust.transform.position;
            matObj.transform.localScale = new Vector3(3.0f, 3.0f, 1f);

            SpriteRenderer matSR = matObj.AddComponent<SpriteRenderer>();
            Color semiPink = new Color(candyPink.r, candyPink.g, candyPink.b, 0.55f);
            
            // Create a perfect 128x128 circle by setting cornerRadius to 64
            matSR.sprite = CreateRoundedRectSprite(128, 128, 64, semiPink, candyPurple, 4, new Color(0, 0, 0, 0));
            matSR.sortingOrder = 5; // Render on top of road/grass layer
            if (UsesAula2SortingLayers)
                matSR.sortingLayerName = "Ground";

            // Name and collider: give the mat a delivery-friendly name and trigger collider
            // so delivery detection (by name search or trigger) works when the car drives over it.
            matObj.name = "Descarga de sorvete";
            CircleCollider2D matCollider = matObj.AddComponent<CircleCollider2D>();
            matCollider.isTrigger = true;
            // Set a reasonable radius that roughly matches the visual mat (adjustable)
            matCollider.radius = 1.5f;
        }
    }

    private void CreateNavigationArrow()
    {
        if (carDriver == null) return;

        navArrow = new GameObject("NavPointerArrow");
        navArrow.transform.localScale = Vector3.one * 0.7f;

        navArrowSR = navArrow.AddComponent<SpriteRenderer>();
        // Draw pixel-art arrow pointing UP
        navArrowSR.sprite = CreateArrowSprite(48, 48, candyPink, candyPurple, 4);
        navArrowSR.sortingOrder = 25;
        if (UsesAula2SortingLayers)
            navArrowSR.sortingLayerName = "UI";
        navArrow.SetActive(false);

        if (mainCanvas != null && edgeNavArrow == null)
        {
            GameObject edgeObj = new GameObject("EdgeNavIndicator");
            edgeObj.transform.SetParent(mainCanvas.transform, false);
            edgeNavArrow = edgeObj.AddComponent<RectTransform>();
            edgeNavArrow.anchorMin = new Vector2(0.5f, 0.5f);
            edgeNavArrow.anchorMax = new Vector2(0.5f, 0.5f);
            edgeNavArrow.pivot = new Vector2(0.5f, 0.5f);
            edgeNavArrow.sizeDelta = new Vector2(64, 64);

            edgeNavImage = edgeObj.AddComponent<Image>();
            edgeNavImage.sprite = navArrowSR.sprite;
            edgeNavImage.raycastTarget = false;
            edgeObj.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (navArrow != null)
        {
            Destroy(navArrow);
        }
        if (edgeNavArrow != null)
        {
            Destroy(edgeNavArrow.gameObject);
        }
    }

    private void UpdateNavigationPointer()
    {
        if (carDriver == null || navArrow == null || Time.timeScale < 0.01f)
        {
            if (navArrow != null) navArrow.SetActive(false);
            if (edgeNavArrow != null) edgeNavArrow.gameObject.SetActive(false);
            return;
        }

        // Only update the target selection at a lower frequency to save massive CPU performance
        if (Time.time - lastTargetSearchTime > targetSearchInterval)
        {
            lastTargetSearchTime = Time.time;
            currentNavigationTarget = GetNearestNavigationTarget();
        }

        if (currentNavigationTarget != null)
        {
            navArrow.SetActive(true);

            bool isDeliveryTarget = HasDeliveryRoute
                ? (originalDeliveryMat != null && currentNavigationTarget == originalDeliveryMat.gameObject) ||
                  (deliveryStop != null && currentNavigationTarget == deliveryStop)
                : carDriver.cargo > 0;
            Color arrowColor = isDeliveryTarget ? candyPink : new Color(1f, 0.9f, 0.2f, 1f);
            navArrowSR.color = arrowColor;

            Vector3 direction = currentNavigationTarget.transform.position - carDriver.transform.position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f; // Subtract 90 since arrow sprite points UP

            // Orbit positioning in world space
            navArrow.transform.position = carDriver.transform.position + direction.normalized * 1.5f;
            navArrow.transform.rotation = Quaternion.Euler(0, 0, angle);

            UpdateEdgeNavigationIndicator(currentNavigationTarget.transform.position, arrowColor);
        }
        else
        {
            navArrow.SetActive(false);
            if (edgeNavArrow != null) edgeNavArrow.gameObject.SetActive(false);
        }
    }

    private void UpdateEdgeNavigationIndicator(Vector3 targetWorldPos, Color arrowColor)
    {
        if (edgeNavArrow == null || edgeNavImage == null || mainCanvas == null) return;

        Camera cam = Camera.main;
        if (cam == null)
        {
            edgeNavArrow.gameObject.SetActive(false);
            return;
        }

        Vector3 vp = cam.WorldToViewportPoint(targetWorldPos);
        if (vp.z < 0f)
        {
            vp.x = 1f - vp.x;
            vp.y = 1f - vp.y;
        }

        bool isOnScreen = vp.x >= 0.06f && vp.x <= 0.94f && vp.y >= 0.08f && vp.y <= 0.84f;
        if (isOnScreen)
        {
            edgeNavArrow.gameObject.SetActive(false);
            return;
        }

        RectTransform canvasRect = mainCanvas.GetComponent<RectTransform>();
        Vector2 halfSize = canvasRect.rect.size * 0.5f;
        float marginX = Mathf.Max(48f, halfSize.x - 56f);
        float maxTopY = Mathf.Max(48f, halfSize.y - 140f); // Evita sobrepor o HUD superior
        float minBottomY = Mathf.Max(48f, halfSize.y - 56f);

        Vector2 dirFromCenter = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
        if (dirFromCenter.sqrMagnitude < 0.0001f) dirFromCenter = Vector2.up;
        dirFromCenter.Normalize();

        float scaleX = Mathf.Abs(dirFromCenter.x) > 0.001f ? marginX / Mathf.Abs(dirFromCenter.x) : float.MaxValue;
        float limitY = dirFromCenter.y >= 0f ? maxTopY : minBottomY;
        float scaleY = Mathf.Abs(dirFromCenter.y) > 0.001f ? limitY / Mathf.Abs(dirFromCenter.y) : float.MaxValue;
        float t = Mathf.Min(scaleX, scaleY);

        edgeNavArrow.anchoredPosition = dirFromCenter * t;
        float angle = Mathf.Atan2(dirFromCenter.y, dirFromCenter.x) * Mathf.Rad2Deg - 90f;
        edgeNavArrow.localRotation = Quaternion.Euler(0f, 0f, angle);
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.1f;
        edgeNavArrow.localScale = Vector3.one * pulse;

        edgeNavImage.color = arrowColor;
        edgeNavArrow.gameObject.SetActive(true);
    }

    private GameObject GetNearestNavigationTarget()
    {
        if (HasDeliveryRoute)
        {
            if (deliveryVictoryTime > 0f) return null;

            GameObject[] packages = GameObject.FindGameObjectsWithTag("package");
            if (carDriver.cargo >= carDriver.maxCargo || (packages.Length == 0 && carDriver.cargo > 0))
            {
                return originalDeliveryMat != null ? originalDeliveryMat.gameObject : deliveryStop;
            }
            return FindNearest(packages);
        }

        if (carDriver.cargo > 0)
        {
            // If cached list is empty (e.g., scene reload), repopulate it
            if (cachedDeliveryPoints == null || cachedDeliveryPoints.Count == 0)
            {
                cachedDeliveryPoints = new List<GameObject>();
                cachedDeliveryPoints.AddRange(GameObject.FindGameObjectsWithTag("Customer"));
                cachedDeliveryPoints.AddRange(GameObject.FindGameObjectsWithTag("Pink House"));
                foreach (GameObject go in FindObjectsOfType<GameObject>())
                {
                    if (go.name.Contains("Descarga de sorvete"))
                    {
                        if (!cachedDeliveryPoints.Contains(go)) cachedDeliveryPoints.Add(go);
                    }
                }
            }

            // Clean up any destroyed objects from cache
            cachedDeliveryPoints.RemoveAll(item => item == null);

            return FindNearest(cachedDeliveryPoints.ToArray());
        }
        else
        {
            // Packages are collected and destroyed, so we find them dynamically
            GameObject[] packages = GameObject.FindGameObjectsWithTag("package");
            return FindNearest(packages);
        }
    }

    private GameObject FindNearest(GameObject[] targets)
    {
        if (targets == null || targets.Length == 0) return null;

        GameObject nearest = null;
        float minDist = Mathf.Infinity;
        Vector3 playerPos = carDriver.transform.position;

        foreach (GameObject t in targets)
        {
            if (t == null || t == carDriver.gameObject) continue; // EXCLUDE the player car itself!
            float dist = Vector3.Distance(t.transform.position, playerPos);
            if (dist < minDist)
            {
                minDist = dist;
                nearest = t;
            }
        }
        return nearest;
    }

    // Dynamic sprite generators
    private Sprite CreateRoundedRectSprite(int width, int height, int cornerRadius, Color baseColor, Color borderColor, int borderWidth, Color shadowColor, Vector4 spriteBorder = default)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                tex.SetPixel(x, y, Color.clear);
            }
        }

        int shadowOffset = 6;
        if (shadowColor.a > 0.01f)
        {
            DrawRoundedRect(tex, shadowOffset, -shadowOffset, width, height, cornerRadius, shadowColor, shadowColor, 0);
        }

        DrawRoundedRect(tex, 0, 0, width, height, cornerRadius, baseColor, borderColor, borderWidth);
        tex.Apply();
        if (spriteBorder != Vector4.zero)
        {
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, spriteBorder);
        }

        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
    }

    private void DrawRoundedRect(Texture2D tex, int offsetX, int offsetY, int w, int h, int r, Color fillColor, Color borderColor, int borderWidth)
    {
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int targetX = x + offsetX;
                int targetY = y + offsetY;

                if (targetX < 0 || targetX >= tex.width || targetY < 0 || targetY >= tex.height)
                    continue;

                bool inside = true;
                if (x < r && y < r)
                    inside = (x - r) * (x - r) + (y - r) * (y - r) <= r * r;
                else if (x >= w - r && y < r)
                    inside = (x - (w - r)) * (x - (w - r)) + (y - r) * (y - r) <= r * r;
                else if (x < r && y >= h - r)
                    inside = (x - r) * (x - r) + (y - (h - r)) * (y - (h - r)) <= r * r;
                else if (x >= w - r && y >= h - r)
                    inside = (x - (w - r)) * (x - (w - r)) + (y - (h - r)) * (y - (h - r)) <= r * r;

                if (inside)
                {
                    bool isBorder = false;
                    if (borderWidth > 0)
                    {
                        if (x < borderWidth || x >= w - borderWidth || y < borderWidth || y >= h - borderWidth)
                        {
                            isBorder = true;
                        }
                        else if (x < r || x >= w - r || y < r || y >= h - r)
                        {
                            int innerR = r - borderWidth;
                            bool insideInner = true;
                            if (x < r && y < r)
                                insideInner = (x - r) * (x - r) + (y - r) * (y - r) <= innerR * innerR;
                            else if (x >= w - r && y < r)
                                insideInner = (x - (w - r)) * (x - (w - r)) + (y - r) * (y - r) <= innerR * innerR;
                            else if (x < r && y >= h - r)
                                insideInner = (x - r) * (x - r) + (y - (h - r)) * (y - (h - r)) <= innerR * innerR;
                            else if (x >= w - r && y >= h - r)
                                insideInner = (x - (w - r)) * (x - (w - r)) + (y - (h - r)) * (y - (h - r)) <= innerR * innerR;

                            if (!insideInner) isBorder = true;
                        }
                    }
                    tex.SetPixel(targetX, targetY, isBorder ? borderColor : fillColor);
                }
            }
        }
    }

    private Sprite CreateArrowSprite(int w, int h, Color fillColor, Color borderColor, int borderWidth)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                tex.SetPixel(x, y, Color.clear);
            }
        }

        // Draw pixel arrow pointing UP
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool inside = false;
                // Triangle top head
                if (y >= h / 2)
                {
                    float ratio = (y - h / 2f) / (h / 2f);
                    int halfW = Mathf.RoundToInt((1f - ratio) * (w / 2f));
                    if (Mathf.Abs(x - w / 2) <= halfW)
                    {
                        inside = true;
                    }
                }
                // Rect bottom stem
                else
                {
                    int stemW = w / 6;
                    if (Mathf.Abs(x - w / 2) <= stemW)
                    {
                        inside = true;
                    }
                }

                if (inside)
                {
                    // Basic border outline check
                    bool isBorder = false;
                    if (borderWidth > 0)
                    {
                        if (y < borderWidth || y >= h - borderWidth || x < borderWidth || x >= w - borderWidth)
                        {
                            isBorder = true;
                        }
                        else
                        {
                            // Check stem boundaries
                            int stemW = w / 6;
                            if (y < h / 2 && (Mathf.Abs(x - w / 2) >= stemW - borderWidth))
                            {
                                isBorder = true;
                            }
                            // Check triangle boundaries
                            else if (y >= h / 2)
                            {
                                float ratio = (y - h / 2f) / (h / 2f);
                                int halfW = Mathf.RoundToInt((1f - ratio) * (w / 2f));
                                if (Mathf.Abs(x - w / 2) >= halfW - borderWidth)
                                {
                                    isBorder = true;
                                }
                            }
                        }
                    }
                    tex.SetPixel(x, y, isBorder ? borderColor : fillColor);
                }
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private TMP_FontAsset GetTMProFont()
    {
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font == null)
        {
            font = TMP_Settings.defaultFontAsset;
        }
        return font;
    }

    private void DisableNonInteractiveRaycasts()
    {
        Graphic[] graphics = FindObjectsOfType<Graphic>(true);
        foreach (var graphic in graphics)
        {
            // Determine if the graphic is inside MenuPanel, GameOverPanel, or DebugPanel
            bool isInsideMenuOrGameOver = false;
            Transform parent = graphic.transform;
            while (parent != null)
            {
                if (parent.name == "MenuPanel" || parent.name == "GameOverPanel" || parent.name == "DebugPanel")
                {
                    isInsideMenuOrGameOver = true;
                    break;
                }
                parent = parent.parent;
            }

            if (!isInsideMenuOrGameOver &&
                graphic.GetComponentInParent<Button>(true) == null &&
                graphic.GetComponentInParent<EventTrigger>() == null &&
                graphic.GetComponentInParent<TMP_InputField>() == null &&
                !graphic.name.Contains("Joystick") &&
                !graphic.name.Contains("Knob") &&
                !graphic.name.Contains("Base"))
            {
                graphic.raycastTarget = false;
            }
        }
    }

    private void OnEnable()
    {
        Application.logMessageReceived += HandleLog;
    }

    private void OnDisable()
    {
        Application.logMessageReceived -= HandleLog;
    }

    private void HandleLog(string logString, string stackTrace, LogType type)
    {
        string color = "white";
        if (type == LogType.Error || type == LogType.Exception) color = "#ff5555";
        else if (type == LogType.Warning) color = "#ffcc00";

        debugLogs.Add($"<color={color}>[{type}] {logString}</color>");
        if (debugLogs.Count > 18)
        {
            debugLogs.RemoveAt(0);
        }

        UpdateLogText();
    }

    private void UpdateLogText()
    {
        if (logTextArea != null)
        {
            logTextArea.text = string.Join("\n", debugLogs);
        }
    }

    private void CreateDebugPanel()
    {
        // 1. Create Debug Toggle Button
        GameObject toggleBtnObj = CreateHUDButton("BtnDebugToggle", "DEBUG", new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -180), 120, 60);
        Image toggleImg = toggleBtnObj.GetComponent<Image>();
        toggleImg.sprite = CreateRoundedRectSprite(120, 60, 12, new Color(0.2f, 0.15f, 0.25f, 0.85f), candyPurple, 2, new Color(0,0,0,0));
        
        Button btn = toggleBtnObj.GetComponent<Button>();
        if (btn == null) btn = toggleBtnObj.AddComponent<Button>();
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => {
            if (debugPanel != null)
            {
                debugPanel.SetActive(!debugPanel.activeSelf);
                if (debugPanel.activeSelf && carDriver != null)
                {
                    Slider s = debugPanel.transform.Find("SensitivitySlider").GetComponent<Slider>();
                    s.value = carDriver.GetSwipeSpeedMultiplier();
                    sliderLabel.text = "SENSIBILIDADE: " + s.value.ToString("F1");
                }
            }
        });
        mobileHUDButtons.Add(toggleBtnObj);

        // 2. Create Debug Panel (on the left side of the screen)
        debugPanel = new GameObject("DebugPanel");
        debugPanel.transform.SetParent(mainCanvas.transform, false);

        RectTransform panelRect = debugPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0, 0.5f);
        panelRect.anchorMax = new Vector2(0, 0.5f);
        panelRect.pivot = new Vector2(0, 0.5f);
        panelRect.anchoredPosition = new Vector2(20, 0);
        panelRect.sizeDelta = new Vector2(480, 800);

        Image panelImg = debugPanel.AddComponent<Image>();
        panelImg.sprite = CreateRoundedRectSprite(480, 800, 24, new Color(0.15f, 0.1f, 0.2f, 0.95f), candyPink, 3, shadowColor);
        panelImg.type = Image.Type.Sliced;

        // Title text
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(debugPanel.transform, false);
        RectTransform titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0, 350);
        titleRect.sizeDelta = new Vector2(440, 50);

        TextMeshProUGUI titleTxt = titleObj.AddComponent<TextMeshProUGUI>();
        titleTxt.text = "PAINEL DE DEPURAÇÃO";
        titleTxt.font = GetTMProFont();
        titleTxt.fontSize = 24;
        titleTxt.fontStyle = FontStyles.Bold;
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.color = Color.white;

        // Sensitivity Label
        GameObject labelObj = new GameObject("SensitivityLabel");
        labelObj.transform.SetParent(debugPanel.transform, false);
        RectTransform labelRect = labelObj.AddComponent<RectTransform>();
        labelRect.anchoredPosition = new Vector2(0, 280);
        labelRect.sizeDelta = new Vector2(440, 40);

        sliderLabel = labelObj.AddComponent<TextMeshProUGUI>();
        sliderLabel.text = "SENSIBILIDADE: 1.2";
        sliderLabel.font = GetTMProFont();
        sliderLabel.fontSize = 20;
        sliderLabel.fontStyle = FontStyles.Bold;
        sliderLabel.alignment = TextAlignmentOptions.Center;
        sliderLabel.color = candyPink;

        // Slider
        GameObject sliderObj = new GameObject("SensitivitySlider");
        sliderObj.transform.SetParent(debugPanel.transform, false);
        RectTransform sliderRect = sliderObj.AddComponent<RectTransform>();
        sliderRect.anchoredPosition = new Vector2(0, 230);
        sliderRect.sizeDelta = new Vector2(400, 30);

        Slider slider = sliderObj.AddComponent<Slider>();

        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRect = bgObj.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.sprite = CreateRoundedRectSprite(400, 30, 8, candyPurple, candyPurple, 0, new Color(0,0,0,0));

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.sizeDelta = Vector2.zero;

        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(fillArea.transform, false);
        RectTransform fillRect = fillObj.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.sizeDelta = Vector2.zero;
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.sprite = CreateRoundedRectSprite(400, 30, 8, candyPink, candyPink, 0, new Color(0,0,0,0));

        GameObject handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderObj.transform, false);
        RectTransform handleAreaRect = handleArea.AddComponent<RectTransform>();
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.sizeDelta = Vector2.zero;

        GameObject handleObj = new GameObject("Handle");
        handleObj.transform.SetParent(handleArea.transform, false);
        RectTransform handleRect = handleObj.AddComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(40, 40);
        Image handleImg = handleObj.AddComponent<Image>();
        handleImg.sprite = CreateRoundedRectSprite(40, 40, 20, Color.white, candyPurple, 2, new Color(0,0,0,0));

        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.minValue = 1f;
        slider.maxValue = 30f;
        slider.value = 1.2f;

        slider.onValueChanged.AddListener((val) => {
            if (carDriver != null)
            {
                carDriver.SetSwipeSpeedMultiplier(val);
            }
            sliderLabel.text = "SENSIBILIDADE: " + val.ToString("F1");
        });

        // Console area title
        GameObject consoleTitleObj = new GameObject("ConsoleTitle");
        consoleTitleObj.transform.SetParent(debugPanel.transform, false);
        RectTransform consoleTitleRect = consoleTitleObj.AddComponent<RectTransform>();
        consoleTitleRect.anchoredPosition = new Vector2(0, 160);
        consoleTitleRect.sizeDelta = new Vector2(440, 40);

        TextMeshProUGUI consoleTitleTxt = consoleTitleObj.AddComponent<TextMeshProUGUI>();
        consoleTitleTxt.text = "LOGS DO CONSOLE (ERROS):";
        consoleTitleTxt.font = GetTMProFont();
        consoleTitleTxt.fontSize = 18;
        consoleTitleTxt.fontStyle = FontStyles.Bold;
        consoleTitleTxt.alignment = TextAlignmentOptions.Left;
        consoleTitleTxt.color = Color.white;

        // Console background panel
        GameObject consoleBgObj = new GameObject("ConsoleBackground");
        consoleBgObj.transform.SetParent(debugPanel.transform, false);
        RectTransform consoleBgRect = consoleBgObj.AddComponent<RectTransform>();
        consoleBgRect.anchoredPosition = new Vector2(0, -110);
        consoleBgRect.sizeDelta = new Vector2(440, 460);

        Image consoleBgImg = consoleBgObj.AddComponent<Image>();
        consoleBgImg.sprite = CreateRoundedRectSprite(440, 460, 12, new Color(0.08f, 0.05f, 0.12f, 0.9f), candyPurple, 2, new Color(0,0,0,0));

        // Console Text
        GameObject consoleTxtObj = new GameObject("ConsoleText");
        consoleTxtObj.transform.SetParent(consoleBgObj.transform, false);
        RectTransform consoleTxtRect = consoleTxtObj.AddComponent<RectTransform>();
        consoleTxtRect.anchorMin = Vector2.zero;
        consoleTxtRect.anchorMax = Vector2.one;
        consoleTxtRect.sizeDelta = new Vector2(-20, -20);
        consoleTxtRect.anchoredPosition = Vector2.zero;

        logTextArea = consoleTxtObj.AddComponent<TextMeshProUGUI>();
        logTextArea.font = GetTMProFont();
        logTextArea.fontSize = 14;
        logTextArea.alignment = TextAlignmentOptions.TopLeft;
        logTextArea.color = Color.white;
        logTextArea.overflowMode = TextOverflowModes.Masking;
        logTextArea.enableWordWrapping = true;

        // Initialize logs view
        UpdateLogText();

        // Start closed
        debugPanel.SetActive(false);
    }

    private void CreateGameplayControlToggle()
    {
        // Create subtle Control Toggle Button in the top-right next to Pause button
        gameplayToggleBtnObj = new GameObject("BtnControlToggleGameplay");
        gameplayToggleBtnObj.transform.SetParent(mainCanvas.transform, false);

        RectTransform toggleRect = gameplayToggleBtnObj.AddComponent<RectTransform>();
        toggleRect.anchorMin = new Vector2(1, 1);
        toggleRect.anchorMax = new Vector2(1, 1);
        toggleRect.pivot = new Vector2(1, 1);
        toggleRect.anchoredPosition = new Vector2(-150, -40); // 150px left of top-right corner, Pause is at -40px
        toggleRect.sizeDelta = new Vector2(210, 80);

        Image img = gameplayToggleBtnObj.AddComponent<Image>();
        // Subtle dark color with bubblegum pink border
        img.sprite = CreateRoundedRectSprite(210, 80, 16, new Color(0.2f, 0.15f, 0.25f, 0.85f), candyPink, 3, shadowColor);
        img.type = Image.Type.Simple;

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(gameplayToggleBtnObj.transform, false);
        RectTransform txtRect = txtObj.AddComponent<RectTransform>();
        txtRect.anchoredPosition = Vector2.zero;
        txtRect.sizeDelta = new Vector2(210, 80);

        gameplayToggleTxt = txtObj.AddComponent<TextMeshProUGUI>();
        gameplayToggleTxt.text = useSwipeMode ? "👆 ARRUST" : "🕹️ BOTÕES";
        gameplayToggleTxt.font = GetTMProFont();
        gameplayToggleTxt.fontSize = 20;
        gameplayToggleTxt.fontStyle = FontStyles.Bold;
        gameplayToggleTxt.alignment = TextAlignmentOptions.Center;
        gameplayToggleTxt.color = Color.white;
        gameplayToggleTxt.outlineColor = candyPurple;
        gameplayToggleTxt.outlineWidth = 0.2f;

        Button btn = gameplayToggleBtnObj.AddComponent<Button>();
        btn.onClick.AddListener(() => {
            useSwipeMode = !useSwipeMode;
            gameplayToggleTxt.text = useSwipeMode ? "👆 ARRUST" : "🕹️ BOTÕES";
            SetGameState(false); // Refreshes active UI HUD layout immediately
        });

        AddJuicyAnimations(gameplayToggleBtnObj);
    }

    private void CreateVignetteOverlay()
    {
        GameObject vigObj = new GameObject("FullscreenVignette");
        vigObj.transform.SetParent(mainCanvas.transform, false);
        vigObj.transform.SetAsFirstSibling(); // Draw in background of other UI elements

        RectTransform rect = vigObj.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;

        vignetteImage = vigObj.AddComponent<RawImage>();
        vignetteImage.texture = CreateVignetteTexture(256, 256);
        vignetteImage.color = new Color(0f, 0f, 0f, 0.55f);
        vignetteImage.raycastTarget = false;
    }

    private Texture2D CreateVignetteTexture(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = (x - w / 2f) / (w / 2f);
                float dy = (y - h / 2f) / (h / 2f);
                float dist = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float alpha = Mathf.SmoothStep(0f, 1f, dist);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return tex;
    }

    private void CreateMissionPanel()
    {
        missionPanel = new GameObject("MissionPanel");
        missionPanel.transform.SetParent(mainCanvas.transform, false);
        if (UsesAula2SortingLayers || IsDonuts2Scene)
            missionPanel.SetActive(false);

        RectTransform rect = missionPanel.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(20, -170);
        rect.sizeDelta = new Vector2(300, 100);

        Image bg = missionPanel.AddComponent<Image>();
        bg.sprite = CreateRoundedRectSprite(300, 100, 16, new Color(0.368f, 0.235f, 0.502f, 0.75f), candyPink, 2, new Color(0,0,0,0));

        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(missionPanel.transform, false);
        RectTransform tRect = titleObj.AddComponent<RectTransform>();
        tRect.anchoredPosition = new Vector2(0, 20);
        tRect.sizeDelta = new Vector2(280, 30);
        TextMeshProUGUI title = titleObj.AddComponent<TextMeshProUGUI>();
        title.text = "MISSÃO ATIVA";
        title.font = GetTMProFont();
        title.fontSize = 16;
        title.fontStyle = FontStyles.Bold;
        title.alignment = TextAlignmentOptions.Center;
        title.color = candyPink;

        GameObject descObj = new GameObject("Desc");
        descObj.transform.SetParent(missionPanel.transform, false);
        RectTransform dRect = descObj.AddComponent<RectTransform>();
        dRect.anchoredPosition = new Vector2(0, -5);
        dRect.sizeDelta = new Vector2(280, 25);
        missionDescText = descObj.AddComponent<TextMeshProUGUI>();
        missionDescText.text = "Aguardando Missão...";
        missionDescText.font = GetTMProFont();
        missionDescText.fontSize = 14;
        missionDescText.fontStyle = FontStyles.Bold;
        missionDescText.alignment = TextAlignmentOptions.Center;
        missionDescText.color = Color.white;

        GameObject progObj = new GameObject("Progress");
        progObj.transform.SetParent(missionPanel.transform, false);
        RectTransform pRect = progObj.AddComponent<RectTransform>();
        pRect.anchoredPosition = new Vector2(0, -25);
        pRect.sizeDelta = new Vector2(280, 25);
        missionProgressText = progObj.AddComponent<TextMeshProUGUI>();
        missionProgressText.text = "0 / 0";
        missionProgressText.font = GetTMProFont();
        missionProgressText.fontSize = 14;
        missionProgressText.fontStyle = FontStyles.Bold;
        missionProgressText.alignment = TextAlignmentOptions.Center;
        missionProgressText.color = Color.yellow;
    }

    public void UpdateMissionPanel(string desc, string progress)
    {
        if (missionDescText != null) missionDescText.text = desc;
        if (missionProgressText != null) missionProgressText.text = progress;
    }

    private void CreateBossHealthBarUI()
    {
        bossHealthPanel = new GameObject("BossHealthBarPanel");
        bossHealthPanel.transform.SetParent(mainCanvas.transform, false);

        RectTransform rect = bossHealthPanel.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0, -170);
        rect.sizeDelta = new Vector2(450, 60);

        Image bg = bossHealthPanel.AddComponent<Image>();
        bg.sprite = CreateRoundedRectSprite(450, 60, 12, new Color(0.12f, 0.12f, 0.12f, 0.9f), Color.grey, 2, new Color(0,0,0,0));

        GameObject sliderBg = new GameObject("SliderBg");
        sliderBg.transform.SetParent(bossHealthPanel.transform, false);
        RectTransform sBgRect = sliderBg.AddComponent<RectTransform>();
        sBgRect.anchoredPosition = new Vector2(0, -12);
        sBgRect.sizeDelta = new Vector2(410, 20);
        Image sBgImg = sliderBg.AddComponent<Image>();
        sBgImg.sprite = CreateRoundedRectSprite(410, 20, 6, new Color(0.2f, 0.2f, 0.2f, 1f), new Color(0.2f, 0.2f, 0.2f, 1f), 0, new Color(0,0,0,0));

        GameObject sliderFill = new GameObject("SliderFill");
        sliderFill.transform.SetParent(sliderBg.transform, false);
        RectTransform sFillRect = sliderFill.AddComponent<RectTransform>();
        sFillRect.anchorMin = new Vector2(0f, 0.5f);
        sFillRect.anchorMax = new Vector2(0f, 0.5f);
        sFillRect.pivot = new Vector2(0f, 0.5f);
        sFillRect.anchoredPosition = new Vector2(0f, 0f);
        sFillRect.sizeDelta = new Vector2(410, 20);
        bossHealthFillImage = sliderFill.AddComponent<Image>();
        bossHealthFillImage.sprite = CreateRoundedRectSprite(410, 20, 6, Color.red, Color.red, 0, new Color(0,0,0,0));
        bossHealthFillImage.type = Image.Type.Filled;
        bossHealthFillImage.fillMethod = Image.FillMethod.Horizontal;
        bossHealthFillImage.fillAmount = 1f;

        GameObject labelObj = new GameObject("Label");
        labelObj.transform.SetParent(bossHealthPanel.transform, false);
        RectTransform labelRect = labelObj.AddComponent<RectTransform>();
        labelRect.anchoredPosition = new Vector2(0, 15);
        labelRect.sizeDelta = new Vector2(410, 25);
        bossHealthText = labelObj.AddComponent<TextMeshProUGUI>();
        bossHealthText.text = "BARÃO AMARGO";
        bossHealthText.font = GetTMProFont();
        bossHealthText.fontSize = 16;
        bossHealthText.fontStyle = FontStyles.Bold;
        bossHealthText.alignment = TextAlignmentOptions.Center;
        bossHealthText.color = Color.white;
        bossHealthText.outlineColor = Color.black;
        bossHealthText.outlineWidth = 0.22f;

        bossHealthPanel.SetActive(false);
    }

    private float bossMaxHp = 2500f;
    public void ShowBossHealthBar(float maxHp)
    {
        bossMaxHp = maxHp;
        if (bossHealthPanel != null) bossHealthPanel.SetActive(true);
        if (bossHealthFillImage != null) bossHealthFillImage.fillAmount = 1f;
    }

    public void UpdateBossHealthBar(float currentHp)
    {
        if (bossHealthFillImage != null)
        {
            bossHealthFillImage.fillAmount = Mathf.Clamp01(currentHp / bossMaxHp);
        }
    }

    public void HideBossHealthBar()
    {
        if (bossHealthPanel != null) bossHealthPanel.SetActive(false);
    }

    private void SpawnCandyTrailPuff(Vector3 worldPos)
    {
        if (cachedPuffSprite == null)
            cachedPuffSprite = CreateRoundedRectSprite(24, 24, 12, Color.white, Color.clear, 0, Color.clear);

        GameObject puff = new GameObject("CandyTrailPuff");
        puff.transform.position = worldPos;
        puff.transform.localScale = Vector3.one * 0.35f;
        SpriteRenderer sr = puff.AddComponent<SpriteRenderer>();
        sr.sprite = cachedPuffSprite;
        sr.color = carDriver != null && carDriver.girlPowerTimer > 0f
            ? new Color(1f, 0.85f, 0.25f, 0.65f)
            : new Color(1f, 0.72f, 0.90f, 0.50f);
        sr.sortingLayerName = "Player";
        sr.sortingOrder = 1;

        var anim = puff.AddComponent<CandyParticleFade>();
        anim.velocity = Vector2.zero;
        anim.lifetime = 0.38f;
    }

    private void EmitCandyConfettiBurst(Vector3 worldPos)
    {
        if (cachedPuffSprite == null)
            cachedPuffSprite = CreateRoundedRectSprite(24, 24, 12, Color.white, Color.clear, 0, Color.clear);

        Color[] palette =
        {
            candyPink,
            new Color(1f, 0.85f, 0.25f, 1f),
            new Color(0.45f, 0.92f, 0.85f, 1f),
            new Color(0.82f, 0.58f, 1f, 1f)
        };

        for (int i = 0; i < 12; i++)
        {
            float angle = (i / 12f) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
            float spd = Random.Range(2.5f, 5.2f);
            GameObject c = new GameObject("CandyConfetti");
            c.transform.position = worldPos;
            c.transform.localScale = Vector3.one * Random.Range(0.28f, 0.45f);
            SpriteRenderer sr = c.AddComponent<SpriteRenderer>();
            sr.sprite = cachedPuffSprite;
            sr.color = palette[i % palette.Length];
            sr.sortingLayerName = "Player";
            sr.sortingOrder = 8;

            var anim = c.AddComponent<CandyParticleFade>();
            anim.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spd;
            anim.lifetime = 0.55f;
        }
    }
}

public class CandyDonutBob : MonoBehaviour
{
    public float phaseOffset = 0f;
    private Vector3 baseLocalPos;
    private Vector3 baseLocalScale;

    private void Start()
    {
        baseLocalPos = transform.localPosition;
        baseLocalScale = transform.localScale;
    }

    private void Update()
    {
        float t = Time.time * 3.2f + phaseOffset;
        transform.localPosition = baseLocalPos + new Vector3(0f, Mathf.Sin(t) * 0.08f, 0f);
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.4f) * 8f);
        float pulse = 1f + Mathf.Sin(t * 1.3f) * 0.05f;
        transform.localScale = baseLocalScale * pulse;
    }
}

public class CandyParticleFade : MonoBehaviour
{
    public Vector2 velocity;
    public float lifetime = 0.45f;
    private float elapsed;
    private SpriteRenderer sr;
    private Color startColor;
    private Vector3 startScale;

    private void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) startColor = sr.color;
        startScale = transform.localScale;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / lifetime);
        transform.position += (Vector3)(velocity * Time.deltaTime);
        transform.localScale = Vector3.Lerp(startScale, startScale * 0.2f, t);
        if (sr != null)
        {
            Color c = startColor;
            c.a = Mathf.Lerp(startColor.a, 0f, t);
            sr.color = c;
        }
        if (t >= 1f) Destroy(gameObject);
    }
}
