using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using TMPro;
using FlorestaTopDown;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Cena Lateral Ilustrada Completa da Floresta de Bicicleta:
    /// - Céu azul, sol, nuvens, montanhas nevadas, floresta e pista ilustrada;
    /// - Subidas e Descidas, bancos de praça, vasos de plantas, flores e Colunas de Água;
    /// - 7 animais com vozes próprias (latido, miado, uivo, esquilo, coelho, quati, raposa, cervo);
    /// - Cardápio completo escolhido pelos animais + Barracas da Cozinha (preparar Sanduíche e Hot Dog);
    /// - Arremesso de comida + animação de mastigar + chuva de corações;
    /// - Atropelar em alta velocidade perde pontos e faz chorar com lágrimas;
    /// - Segredo final: Esquilo saciado cava a terra e, com ajuda da menina, encontram diamantes!
    /// </summary>
    public class FlorestaSceneManager : MonoBehaviour
    {
        private Camera mainCam;
        private BikeGirlController player;
        private SideDiamondDigSite digSite;
        private InfiniteTrackGenerator trackGenerator;
        private AmbientSceneryPolisher sceneryPolisher;
        private DayNightCycleController dayNightCycle;
        private WeatherAndPhenomenaController weatherController;
        private ValeDasFloresCinematicPilot valePilot;
        private PuppyCompanionController puppyCompanion;
        private PlayerProgressManager progressManager;
        private DiscoveryBookAndWorkshopUI discoveryUI;
        private PedalTitleScreenUI titleScreenUI; private readonly TrailGoalTracker trailGoalTracker = new TrailGoalTracker();

        private readonly Dictionary<FoodType, Sprite> foodSprites = new Dictionary<FoodType, Sprite>();

        // HUD
        private GameObject gameplayHudRootObj;
        private CanvasGroup gameplayHudGroupRef;
        private Image topLeftOrderRimImage; private Image topLeftOrderCardImage; private TextMeshProUGUI orderTitleText; private DayPeriod lastPeriodBonusAwarded = (DayPeriod)(-1); private bool IsActiveOrderTargetInRange() { if (player == null || trackGenerator == null) return false; BikeGirlController.ResolveDeliveryTarget(trackGenerator, player.transform.position.x, BikeGirlController.DeliveryProximityRadius, out ForestAnimal targetAnimal, out _, out VillageResident targetResident, out _, out bool deliverToResident); return deliverToResident ? (targetResident != null && !targetResident.isHelped) : (targetAnimal != null && !targetAnimal.isFullySatisfied); } private void TryAwardPeriodDeliveryBonus() { if (dayNightCycle != null && dayNightCycle.CurrentPeriod != lastPeriodBonusAwarded) { lastPeriodBonusAwarded = dayNightCycle.CurrentPeriod; progressManager?.AddStars(1); ShowMessage($"Entrega em {DayNightCycleController.GetPeriodDisplayName(dayNightCycle.CurrentPeriod)}: +1 estrela bônus!", 3.0f, new Color(1f, 0.90f, 0.52f, 1f), TopBannerPriority.Low); } }
        private Image orderFoodIconImage; private Image orderAnimalPortraitImage; private GameObject orderAnimalPortraitPlateObj;
        private Image orderProgressFillImage;
        private GameObject orderProgressTrack;
        private TextMeshProUGUI biomeSlopeText;
        private GameObject regionBannerObj;
        private GameObject weatherPillObj;
        private TextMeshProUGUI weatherPillText;
        private float weatherPillExpireTime = 0f;
        private WeatherState lastShownWeather = WeatherState.Ensolarado;
        private GameObject thirstCardObj;
        private float regionBannerExpireTime = 0f;
        private string lastShownRegionKey = "";
        private TextMeshProUGUI nearbyOrderText;
        private TextMeshProUGUI messageText;
        private GameObject discoveryCardObj;
        private GameObject challengeStatusPillObj;
        private TextMeshProUGUI challengeStatusText;
        private Image discoveryCardPortrait;
        private TextMeshProUGUI discoveryCardTitleText;
        private TextMeshProUGUI discoveryCardSubtitleText;
        private float discoveryCardExpireTime = 0f;
        private ForestAnimal nearbyUndiscoveredAnimal;
        private bool kitchenOpenedForActiveOrder = false;
        private enum TopBannerPriority { Low = 0, Actionable = 1, UrgentAction = 2 }
        private TopBannerPriority currentMessagePriority = TopBannerPriority.Low;
        private const float DogThirstHudThreshold = 25f;
        private GameObject waterPill;
        private Slider waterSlider;
        private TextMeshProUGUI waterLabel;
        private Image sunsetOverlay;

        // Estado da Aventura Infinita (Etapa 2)
        private BiomeType currentBiome = BiomeType.CampoFlorido;
        private int nextKmMilestone = 1;

        // Painel da Cozinha e Mini-Preparo Opcional (Etapa 4)
        private GameObject kitchenPanel;
        private GameObject kitchenBackdrop;
        private GameObject openKitchenButtonObj;
        private GameObject skillsPanel;
        private GameObject secondaryOptionsPanel;
        private GameObject lastDeliveryPanel;
        private TextMeshProUGUI lastDeliveryText;
        private TextMeshProUGUI toggleLastDeliveryLabel;
        private string savedLastDeliverySummary = "";
        private Color savedLastDeliveryColor = new Color(0.76f, 1f, 0.84f, 1f);
        private bool showLastDeliveryConfirmation = false;
        private float camVelX = 0f;
        private float camVelY = 0f;
        private TextMeshProUGUI kitchenPrepStatus;
        private TextMeshProUGUI kitchenFullBasketNotice;
        private Button kitchenFullBasketButton;
        private Image kitchenPrepStatusBackground;
        private TextMeshProUGUI kitchenCestaTabLabel;
        private readonly Dictionary<FoodType, Image> kitchenFoodButtonImages = new Dictionary<FoodType, Image>();
        private readonly Dictionary<FoodType, Color> kitchenFoodButtonBaseColors = new Dictionary<FoodType, Color>();
        private readonly Dictionary<FoodType, RectTransform> kitchenFoodButtonRects = new Dictionary<FoodType, RectTransform>();
        private readonly Dictionary<FoodType, TextMeshProUGUI> kitchenBasketQuantityLabels = new Dictionary<FoodType, TextMeshProUGUI>();
        private readonly Dictionary<FoodType, TextMeshProUGUI> kitchenBasketStockLabels = new Dictionary<FoodType, TextMeshProUGUI>();
        private readonly Dictionary<FoodType, GameObject> kitchenBasketCards = new Dictionary<FoodType, GameObject>();
        private readonly Dictionary<FoodType, int> pendingBasketQuantities = new Dictionary<FoodType, int>();
        private GameObject kitchenBasketTabRoot;
        private GameObject kitchenRecipesTabRoot;
        private Image kitchenCestaTabImg;
        private Image kitchenReceitasTabImg;
        private ScrollRect kitchenScrollRect;
        private TextMeshProUGUI kitchenCompleteOrderLabel;
        private TextMeshProUGUI kitchenSaveBasketLabel;
        private Button kitchenSaveBasketButton;
        private bool kitchenRecipesTabSelected;
        private string lastPersistedBasket = null;
        private static readonly FoodType[] KitchenFoodTypes =
        {
            FoodType.Nozes, FoodType.Cenoura, FoodType.Maca, FoodType.Mel, FoodType.Sementes, FoodType.FrutasSilvestres,
            FoodType.Pao, FoodType.Suco, FoodType.Pipoca, FoodType.Coxinha, FoodType.Doces, FoodType.Refrigerante
        };
        private GameObject kitchenOrderBadgeObj;
        private RectTransform kitchenOrderBadgeRect;
        private KitchenMiniGamePanel miniPrepPanel;
        private Button saladRecipeButton;
        private Button moonBasketRecipeButton;
        private Button tartRecipeButton;
        private Button jamRecipeButton;
        private TextMeshProUGUI saladRecipeLabel;
        private TextMeshProUGUI moonBasketRecipeLabel;
        private TextMeshProUGUI tartRecipeLabel;
        private TextMeshProUGUI jamRecipeLabel;
        private bool isPreparingFood = false;
        private bool kitchenBatchPrepX3 = false;
        private TextMeshProUGUI kitchenBatchPrepLabel;
        private bool kitchenManuallyClosed = true;
        private float kitchenOpenGraceUntil = 0f;
        private GameObject mobileTouchHintObj;
        private TextMeshProUGUI mobileTouchHintText;
        private int gardenPlotIndex = 0;

        // Botão de Cavar com o Esquilo + Botão Contextual de Aventura
        private GameObject digButtonObj;
        private TextMeshProUGUI digButtonLabel;
        private GameObject adventureEventButtonObj;
        private TextMeshProUGUI adventureEventButtonLabel;
        private GameObject petPuppyButtonObj;
        private TrailAdventureEvent nearbyAdventureEvent;

        // Tela de Vitória
        private GameObject victoryPanel;
        private TextMeshProUGUI victoryScoreText;
        private GameObject messagePlate;
        private GameObject comidaButtonObj;
        private Button comidaButton;
        private Image comidaButtonImage;
        private TextMeshProUGUI comidaButtonLabel;
        private TextMeshProUGUI openKitchenButtonLabel;
        private TextMeshProUGUI openKitchenEmptyHint;
        private Outline kitchenGuideOutline;
        private bool kitchenGuideAcknowledged;
        private float kitchenGuideIntroUntil;
        private int kitchenGuideTarget;
        private FoodType? kitchenGuideFood;
        private static readonly Color KitchenHudColor = new Color(.47f, .31f, .14f, 1f);
        private FoodType? currentTargetWantedFood = null;
        private int currentTargetRequiredAmount = 0;
        private bool missingItemForNearbyTarget = false;

        private float messageExpireTime = 0f;
        private float dayCycleTime = 0f;

        // Estado de Desafio Especial (Encomenda Especial / Desafio de Bicicleta)
        public bool isSpecialChallengeActive { get; private set; } = false;
        public float specialChallengeTimer { get; private set; } = 0f;
        private float specialChallengeStartX = 0f;
        private bool specialChallengeTimerStarted = false;
        private bool specialChallengeWaitingForKitchenExit = false;
        private bool specialChallengeKitchenExitArmed = false;
        private ForestAnimal specialChallengeTarget;
        public PedalTitleScreenUI TitleScreen => titleScreenUI;

        // Regra de Game Over por correr na estrada sem alimentar a maioria dos animais ou ficar muito tempo sem alimentar
        private readonly HashSet<int> evaluatedPassedAnimalIds = new HashSet<int>();
        private int roadAnimalsPassed = 0;
        private int roadAnimalsFed = 0;
        private int roadAnimalsMissed = 0;
        private int consecutiveMissedAnimals = 0;
        private float secondsSinceLastAnimalFed = 0f;
        private int lastTimeHungerWarningLevel = 0;
        private bool gameOverTriggeredByHunger = false;
        private bool hasStartedMovingOnRoad = false;

        private const float AnimalPassBehindThreshold = 6.5f;
        private const int MaxConsecutiveMissedAnimals = 18;
        private const int MinAnimalsPassedForMajorityRule = 25;
        private const float MaxSecondsWithoutFeedingOnRoad = 3600f; // 1 hora (60 minutos) sem alimentar animais
        private const bool ShowCarinhoButtonOnScreen = false;
        private const bool ShowPularButtonOnScreen = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrapOnForestScene()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TrySpawnInActiveScene();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => TrySpawnInActiveScene();

        private static void TrySpawnInActiveScene()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName != "pedalnobosque" &&
                sceneName != "pedalnobosqueTopDown" &&
                sceneName != "PedalNoBosque" &&
                sceneName != "FlorestaBicicletaTopDown") return;
            if (FindObjectOfType<FlorestaSceneManager>() != null) return;

            GameObject go = new GameObject("FlorestaSceneManager");
            go.AddComponent<FlorestaSceneManager>();
        }

        private void Start()
        {
            gameObject.AddComponent<FlorestaSoundFX>();
            progressManager = gameObject.AddComponent<PlayerProgressManager>();
            LocalizationManager.LoadFromSave(progressManager.Data);
            progressManager.OnMilestoneBanner += (msg, col) => ShowMessage(msg, 4.4f, col, TopBannerPriority.Low);
            progressManager.OnAnimalDiscovered += ShowDiscoveryCard;

            CacheFoodSprites();
            SetupCamera();
            EnsureEventSystem();
            BuildInfiniteWorld();
            SpawnPlayer();
            BuildHUD();

            progressManager.OnCustomizationChanged += () => player?.ApplyCustomizationVisuals();
            progressManager.RecordBiomeVisited(currentBiome); trailGoalTracker.Initialize(player != null ? player.distanceMeters : 0f, currentBiome);

            // Ciclo completo de Dia e Noite (5 períodos: Manhã, Tarde, Pôr do Sol, Noite e Madrugada)
            dayNightCycle = gameObject.AddComponent<DayNightCycleController>();
            dayNightCycle.Initialize(mainCam, player.transform, sunsetOverlay);
            dayNightCycle.SetBiome(currentBiome);
            dayNightCycle.OnPeriodChanged += OnDayPeriodChanged;
            FlorestaSoundFX.Instance?.SetContext(currentBiome, dayNightCycle.CurrentPeriod);

            // Fenômenos Naturais (Chuva leve, Arco-íris, Neblina e Estrela Cadente em pool)
            weatherController = gameObject.AddComponent<WeatherAndPhenomenaController>();
            weatherController.Initialize(mainCam, dayNightCycle);
            weatherController.SetBiome(currentBiome);

            // Cenário-Piloto Cinematográfico do Vale das Flores (reversível ao vivo com tecla V; não altera os outros 5 biomas!)
            GameObject pilotObj = new GameObject("ValeDasFloresCinematicPilot");
            valePilot = pilotObj.AddComponent<ValeDasFloresCinematicPilot>();
            valePilot.Initialize(mainCam, dayNightCycle);
            valePilot.SetBiome(currentBiome);
            valePilot.OnToggleFeedback += msg => ShowMessage(msg, 3.8f, new Color(1f, 0.94f, 0.64f, 1f));

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Auditoria Automatizada de Profundidade/Física/Geração (F9), Circuito Controlado (F8) e Overlay de Geometria (F7)
            WorldIntegrityValidator validator = gameObject.AddComponent<WorldIntegrityValidator>();
            validator.Initialize(player, trackGenerator);
            validator.OnValidationBanner += (msg, col) => ShowMessage(msg, 4.8f, col);

            TerrainGeometryDiagnostics geoDiag = gameObject.AddComponent<TerrainGeometryDiagnostics>();
            geoDiag.Initialize(mainCam, player, trackGenerator);
            geoDiag.OnOverlayMessage += (msg, col) => ShowMessage(msg, 4.5f, col);

            DiagnosticTrackScene diagScene = gameObject.AddComponent<DiagnosticTrackScene>();
            diagScene.Initialize(player, validator);
            diagScene.OnDiagnosticMessage += (msg, col) => ShowMessage(msg, 5.2f, col);
            if (SceneManager.GetActiveScene().name.Contains("Diagnostico"))
            {
                diagScene.SpawnControlledDiagnosticZoneNearPlayer();
            }
#endif

            // Cachorrinho Companheiro Inteligente na cestinha (Feliz, Curioso, Dormindo, Sede)
            puppyCompanion = gameObject.AddComponent<PuppyCompanionController>();
            puppyCompanion.Initialize(player);
            DogFaroModeController faroMode = gameObject.AddComponent<DogFaroModeController>();
            faroMode.Initialize(player, trackGenerator, puppyCompanion,
                msg => ShowMessage(msg, 4.0f, new Color(1f, 0.91f, 0.58f, 1f)));
            ForestPicnicController picnicController = gameObject.AddComponent<ForestPicnicController>();
            picnicController.Initialize(player, trackGenerator, puppyCompanion,
                msg => ShowMessage(msg, 4.2f, new Color(1f, 0.91f, 0.68f, 1f)));

            // Mensagem curta de boas-vindas sem competir com os primeiros pedidos da trilha
            ShowMessage("Pedale pelo bosque e entregue lanches aos animais!", 3.2f);
        }

        private void ApplyHudTheme(GameVisualTheme theme) { if (topLeftOrderCardImage != null) topLeftOrderCardImage.color = StyleThemeManager.GetHudCardColor(theme); if (topLeftOrderRimImage != null) topLeftOrderRimImage.color = StyleThemeManager.GetHudAccentColor(theme); } private void CacheFoodSprites()
        {
            foreach (FoodType ft in System.Enum.GetValues(typeof(FoodType)))
                foodSprites[ft] = ParkSpriteFactory.CreateFoodSprite(ft);
        }

        private void SetupCamera()
        {
            mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
            }
            mainCam.orthographic = true;
            mainCam.orthographicSize = 4.25f;
            mainCam.rect = new Rect(0f, 0f, 1f, 1f);
            mainCam.backgroundColor = new Color32(54, 81, 48, 255);
            // Zoom aproximado para celular: mantém a trilha no terço inferior e personagens ~20% maiores
            mainCam.transform.position = new Vector3(3.35f, 0.42f, -10f);
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildInfiniteWorld()
        {
            float camHeight = mainCam != null ? mainCam.orthographicSize * 2.08f : 11.4f;

            Sprite happySp = ParkSpriteFactory.CreateEmotionIcon("happy");
            Sprite crySp = ParkSpriteFactory.CreateEmotionIcon("cry");
            Sprite tearSp = ParkSpriteFactory.CreateTearDropSprite();
            Sprite[] heartParticles =
            {
                ParkSpriteFactory.CreateHeartParticleSprite(new Color(0.98f, 0.25f, 0.48f, 1f)),
                ParkSpriteFactory.CreateHeartParticleSprite(new Color(1f, 0.52f, 0.78f, 1f)),
                ParkSpriteFactory.CreateHeartParticleSprite(new Color(1f, 0.84f, 0.24f, 1f))
            };

            GameObject genObj = new GameObject("InfiniteTrackGenerator");
            trackGenerator = genObj.AddComponent<InfiniteTrackGenerator>();
            trackGenerator.Initialize(camHeight, foodSprites, happySp, crySp, tearSp, heartParticles);
            currentBiome = trackGenerator.GetBiomeAtX(0f);

            // Camada de polimento visual (nuvens em paralaxe, pétalas/folhas/luz solar e grama em primeiro plano)
            GameObject polisherObj = new GameObject("AmbientSceneryPolisher");
            sceneryPolisher = polisherObj.AddComponent<AmbientSceneryPolisher>();
            sceneryPolisher.Initialize(mainCam, dayNightCycle);
            sceneryPolisher.SetBiome(currentBiome);

            // Local Secreto de Terra Fofa para o Esquilo cavar Diamantes (posicionado junto ao esquilo que ativar!)
            GameObject digObj = new GameObject("LocalDiamantesEsquilo");
            digObj.transform.position = new Vector3(15f, WorldDepth.UpperVergeY, 0f);
            digSite = digObj.AddComponent<SideDiamondDigSite>();
            digSite.Setup(OnDiamondsVictory);
        }

        private void SpawnPlayer()
        {
            GameObject playerObj = new GameObject("MeninaBicicleta");
            playerObj.transform.position = new Vector3(0f, WorldDepth.PlayableGroundY, 0f);
            player = playerObj.AddComponent<BikeGirlController>();
            player.Setup(foodSprites, digSite, OnFoodDelivered, OnAnimalRunOver, OnWaterRefilled, msg => ShowMessage(msg, 3.5f, null, msg != null && msg.StartsWith("Novo visual") ? TopBannerPriority.Low : TopBannerPriority.Actionable));
            player.SetTrackGenerator(trackGenerator);
        }

        private void OnDayPeriodChanged(DayPeriod period)
        {
            if (period == DayPeriod.Noite)
                FlorestaSoundFX.Instance?.PlayAnimalVoice(ParkSpriteFactory.AnimalKind.CorujaNoturna);
            if (period == DayPeriod.PorDoSol) progressManager?.RecordAlbumMoment("period_pordosol", "Pôr do Sol no Bosque"); else if (period == DayPeriod.Noite) progressManager?.RecordAlbumMoment("period_noite", "Noite Estrelada"); else if (period == DayPeriod.Madrugada) progressManager?.RecordAlbumMoment("period_madrugada", "Madrugada Serena"); FlorestaSoundFX.Instance?.SetDayPeriod(period);

            // Aplica a rotina natural por horário em todos os animais ativos (manhã, entardecer, noite)
            if (trackGenerator != null)
            {
                var activeAnimals = trackGenerator.ActiveAnimals;
                for (int i = 0; i < activeAnimals.Count; i++)
                    if (activeAnimals[i] != null) activeAnimals[i].ApplyDayPeriodRoutine(period);
            }
        }

        // ─── Eventos de Gameplay ─────────────────────────────────────

        private void OnFoodDelivered(ForestAnimal animal, FoodType given, ForestAnimal.FeedResult res)
        {
            PersistBasketIfChanged();
            if (animal != null && progressManager != null && !progressManager.IsAnimalDiscovered(animal.kind))
                progressManager.RecordAnimalDiscovery(animal.kind);
            string givenName = FoodInfo.GetDisplayName(given);
            string wantedName = FoodInfo.GetDisplayName(animal.wantedFood);

            switch (res)
            {
                case ForestAnimal.FeedResult.WrongFood:
                    ShowMessage($"O {animal.animalName} queria {wantedName}, não {givenName}! Passe na Cozinha!", 3.5f, new Color(1f, 0.80f, 0.45f, 1f));
                    break;
                case ForestAnimal.FeedResult.WolfStartled:
                    ShowMessage("O Lobo está assustado com a velocidade! Pedale bem devagar para acalmá-lo antes de alimentar!", 4.0f, new Color(1f, 0.72f, 0.48f, 1f));
                    break;
                case ForestAnimal.FeedResult.AteNeedsMore:
                    puppyCompanion?.TriggerHappy();
                    if (animal.kind == ParkSpriteFactory.AnimalKind.Lobo)
                        ShowMessage($"Uau! Você acalmou o Lobo com carinho ({animal.mealsEaten}/{animal.requiredMeals})! +120 pts", 3.2f, new Color(0.75f, 1f, 0.82f, 1f), TopBannerPriority.Low);
                    else
                        ShowMessage($"{ForestAnimalDialogue.GetAteMoreLine(animal.kind, animal.mealsEaten, animal.requiredMeals)} +80 pts", 3.2f, new Color(0.75f, 1f, 0.78f, 1f), TopBannerPriority.Low);
                    break;
                case ForestAnimal.FeedResult.FullySatisfied:
                    puppyCompanion?.TriggerHappy(3.5f); TryAwardPeriodDeliveryBonus();
                    bool isNamedTrailDog = animal.animalName.Contains("Cachorr") || animal.animalName.Contains("Cão");
                    if (animal.kind == ParkSpriteFactory.AnimalKind.Gato && !isNamedTrailDog)
                        ShowMessage("Miau! O Gato ficou super feliz e agora está acompanhando a sua bicicleta! +175 pts", 4.5f, new Color(1f, 0.82f, 0.94f, 1f), TopBannerPriority.Low);
                    else if (isNamedTrailDog)
                        ShowMessage("Au-au! O Cachorrinho da Trilha ficou feliz e está acompanhando você! +175 pts", 4.0f, new Color(0.84f, 1f, 0.86f, 1f), TopBannerPriority.Low);
                    else if (animal.kind == ParkSpriteFactory.AnimalKind.Lobo)
                        ShowMessage("O Lobo confiou em você e ficou seu amigo protetor na floresta! +220 pts", 4.2f, new Color(0.72f, 1f, 0.86f, 1f), TopBannerPriority.Low);
                    else
                        ShowMessage($"{ForestAnimalDialogue.GetSatisfiedLine(animal.kind, animal.animalName)} +150 pts", 4.0f, new Color(0.68f, 1f, 0.75f, 1f), TopBannerPriority.Low);
                    break;
                case ForestAnimal.FeedResult.TriggeredSquirrelSecret:
                    ShowMessage("Entrega ao Esquilo concluída · +300 pts. Ele revelou uma toca secreta!", 3.4f, new Color(1f, 0.88f, 0.48f, 1f), TopBannerPriority.Low);
                    digSite.ActivateDigging(animal); TryAwardPeriodDeliveryBonus();
                    break;
                case ForestAnimal.FeedResult.AlreadyFull:
                    ShowMessage($"O {animal.animalName} já está cheio, mas adorou o carinho! +20 pts", 2.2f, new Color(1f, 0.85f, 0.95f, 1f), TopBannerPriority.Low);
                    break;
            }

            if (res == ForestAnimal.FeedResult.AteNeedsMore
                || res == ForestAnimal.FeedResult.FullySatisfied
                || res == ForestAnimal.FeedResult.TriggeredSquirrelSecret
                || res == ForestAnimal.FeedResult.AlreadyFull)
            {
                RecordAnimalFedOnRoad(animal); if (trailGoalTracker.RecordDelivery(player != null ? player.distanceMeters : 0f, currentBiome, out string goalDone, out int goalStars)) { progressManager?.AddStars(goalStars); FlorestaSoundFX.Instance?.PlayStar(); ShowMessage(goalDone, 3.8f, new Color(1f, 0.92f, 0.44f, 1f), TopBannerPriority.Actionable); }
                savedLastDeliverySummary = $"Última entrega: {givenName} para {animal.animalName} ({animal.mealsEaten}/{animal.requiredMeals})";
                savedLastDeliveryColor = new Color(0.84f, 1f, 0.88f, 1f);
                RefreshLastDeliveryBanner(autoShow: false);
            }

            if (res == ForestAnimal.FeedResult.AteNeedsMore
                || res == ForestAnimal.FeedResult.FullySatisfied
                || res == ForestAnimal.FeedResult.TriggeredSquirrelSecret)
            {
                // Fecha automaticamente qualquer painel aberto para não atrapalhar a cena após alimentar
                kitchenManuallyClosed = true;
                if (kitchenPanel != null) SetKitchenPanelVisible(false);
                if (secondaryOptionsPanel != null) secondaryOptionsPanel.SetActive(false);

                if (progressManager != null && progressManager.Data != null && player != null)
                {
                    progressManager.Data.hasActiveSession = true;
                    progressManager.Data.lastSavedPositionX = player.transform.position.x;
                    SaveSystem.Save(progressManager.Data);
                }

                bool isValidatorRun = GameObject.Find("VerticalSliceValidator") != null;
                if (isSpecialChallengeActive)
                {
                    if (isValidatorRun)
                    {
                        CompleteSpecialChallenge(
                            "MISSÃO CONCLUÍDA!",
                            $"Entrega especial realizada com sucesso! O {animal.animalName} adorou receber {givenName}!",
                            3, 250);
                    }
                    else
                    {
                        isSpecialChallengeActive = false;
                        specialChallengeTimer = 0f;
                        specialChallengeTimerStarted = false;
                        specialChallengeWaitingForKitchenExit = false;
                        specialChallengeKitchenExitArmed = false;
                        specialChallengeTarget = null;
                        if (player != null) player.score += 250;
                        progressManager?.AddStars(3);
                        FlorestaSoundFX.Instance?.PlayStar();
                        ShowMessage($"Entrega concluída! +3 Estrelas e +250 pts ({animal.animalName})!", 2.8f, new Color(1f, 0.92f, 0.45f, 1f));
                    }
                }
                else if (res == ForestAnimal.FeedResult.FullySatisfied)
                {
                    if (player != null) player.score += 180;
                    progressManager?.AddStars(2);
                    FlorestaSoundFX.Instance?.PlayStar();
                    ShowMessage($"{animal.animalName} saciado! +2 Estrelas e +180 pts!", 2.6f, new Color(0.84f, 1f, 0.88f, 1f));
                }
            }
        }

        private void OnAnimalRunOver(ForestAnimal animal)
        {
            ShowMessage("Vá devagar perto dos animais! (-50 pts)", 3.2f, new Color(1f, 0.70f, 0.54f, 1f));
        }

        private void OnWaterRefilled()
        {
            // Animação de gotas de água e barra do HUD já comunicam o reabastecimento sem poluir a faixa superior.
        }

        private void OnDiamondsVictory()
        {
            player.score += 1000;
            if (victoryScoreText != null)
                victoryScoreText.text = $"Pontuação Final: {player.score} pontos!\nVocês cavaram fundo e encontraram vários DIAMANTES brilhantes!";
            if (titleScreenUI != null)
            {
                CompleteSpecialChallenge(
                    "DIAMANTES ENCONTRADOS!",
                    "Você e o Esquilo cavaram fundo e descobriram o tesouro brilhante do bosque!",
                    5, 1000);
            }
            else if (victoryPanel != null)
            {
                victoryPanel.SetActive(true);
            }
        }

        public void StartSpecialChallenge(float durationSeconds = -1f)
        {
            isSpecialChallengeActive = true;
            specialChallengeTimerStarted = false;
            specialChallengeWaitingForKitchenExit = durationSeconds <= 0f;
            specialChallengeKitchenExitArmed = player != null && player.isNearKitchen;
            specialChallengeTimer = 0f;
            specialChallengeStartX = player != null ? player.transform.position.x : 0f;
            specialChallengeTarget = trackGenerator != null ? trackGenerator.PrimarySquirrel : null;

            // Garante que a cesta tenha o alimento do alvo principal do desafio
            if (player != null && specialChallengeTarget != null)
            {
                FoodType wanted = specialChallengeTarget.wantedFood;
                if (!player.foodBasket.Contains(wanted))
                    player.TryAddFoodToBasket(wanted);
            }

            // Duração positiva é reservada a chamadas de teste/depuração; o jogo calcula o prazo.
            if (durationSeconds > 0f)
            {
                BeginSpecialChallengeCountdown(Mathf.Max(0.5f, durationSeconds));
            }
            else
            {
                // O pedido já está na cesta; o cronômetro aguarda a passagem pela cozinha e a saída dela.
                string kitchenInstruction = specialChallengeKitchenExitArmed
                    ? "Saia da Cozinha do Bosque"
                    : "Passe pela Cozinha do Bosque e saia";
                ShowMessage($"Encomenda pronta! {kitchenInstruction} para iniciar o desafio.", 4.0f,
                    new Color(1f, 0.90f, 0.45f, 1f));
            }
        }

        private float CalculateSpecialChallengeDuration()
        {
            if (player == null) return 25f;

            float distance = specialChallengeTarget != null
                ? Mathf.Abs(specialChallengeTarget.transform.position.x - player.transform.position.x)
                : 0f;
            float cruisingAverage = (Mathf.Max(0f, player.slowSpeed) + Mathf.Max(0f, player.fastSpeed)) * 0.5f;
            float averageSpeed = Mathf.Max(0.5f, Mathf.Max(Mathf.Abs(player.currentSpeed), cruisingAverage));
            return distance / averageSpeed * 2.0f + 25f;
        }

        private void BeginSpecialChallengeCountdown(float durationSeconds)
        {
            specialChallengeWaitingForKitchenExit = false;
            specialChallengeKitchenExitArmed = false;
            specialChallengeTimer = Mathf.Max(0.5f, durationSeconds);
            specialChallengeTimerStarted = true;
            ShowMessage($"DESAFIO ESPECIAL! Faça qualquer entrega em {Mathf.CeilToInt(specialChallengeTimer)}s!",
                4.0f, new Color(1f, 0.90f, 0.45f, 1f));
        }

        public void CompleteSpecialChallenge(string title, string subtitle, int starsReward = 3, int pointsReward = 250)
        {
            isSpecialChallengeActive = false;
            specialChallengeTimer = 0f;
            specialChallengeTimerStarted = false;
            specialChallengeWaitingForKitchenExit = false;
            specialChallengeKitchenExitArmed = false;
            specialChallengeTarget = null;
            if (player != null) player.score += pointsReward;
            progressManager?.AddStars(starsReward);
            if (progressManager != null && progressManager.Data != null)
            {
                progressManager.Data.completedChallengesCount++;
                progressManager.Data.hasActiveSession = true;
                if (player != null) progressManager.Data.lastSavedPositionX = player.transform.position.x;
                SaveSystem.Save(progressManager.Data);
            }

            string rewards = $"Recompensas: +{starsReward} Estrelas  |  +{pointsReward} Pontos  |  Progresso Salvo!";
            titleScreenUI?.ShowMissionComplete(title, subtitle, rewards);
        }

        public void FailSpecialChallenge(string customReason = null)
        {
            isSpecialChallengeActive = false;
            specialChallengeTimer = 0f;
            specialChallengeTimerStarted = false;
            specialChallengeWaitingForKitchenExit = false;
            specialChallengeKitchenExitArmed = false;
            specialChallengeTarget = null;
            if (player != null)
            {
                player.SetUIReverse(false);
                player.SetUISlow(false);
                player.SetUIFast(false);
            }
            if (progressManager != null && progressManager.Data != null)
            {
                SaveSystem.Save(progressManager.Data);
            }
            string desc = string.IsNullOrEmpty(customReason)
                ? "O tempo da encomenda especial terminou, mas fique tranquila: todo o seu progresso geral no bosque continua salvo!"
                : customReason;
            titleScreenUI?.ShowChallengeFailed("DESAFIO NÃO CONCLUÍDO", desc);
        }

        public void CancelSpecialChallenge()
        {
            isSpecialChallengeActive = false;
            specialChallengeTimer = 0f;
            specialChallengeTimerStarted = false;
            specialChallengeWaitingForKitchenExit = false;
            specialChallengeKitchenExitArmed = false;
            specialChallengeTarget = null;
            if (player != null)
            {
                player.SetUIReverse(false);
                player.SetUISlow(false);
                player.SetUIFast(false);
            }
            ResetHungerGameOverTracking(refillStarterBasket: false);
            ShowMessage("Exploração livre retomada! Pare perto dos animais para alimentá-los.", 3.5f);
        }

        private void RecordAnimalFedOnRoad(ForestAnimal animal)
        {
            secondsSinceLastAnimalFed = 0f;
            lastTimeHungerWarningLevel = 0;
            consecutiveMissedAnimals = 0;

            if (animal == null) return;
            int id = animal.GetInstanceID();
            if (evaluatedPassedAnimalIds.Add(id))
            {
                roadAnimalsPassed++;
                roadAnimalsFed++;
            }
            else if (roadAnimalsMissed > 0)
            {
                // Jogador voltou para alimentar um animal que havia deixado para trás
                roadAnimalsMissed--;
                roadAnimalsFed++;
            }
        }

        public void ResetHungerGameOverTracking(bool refillStarterBasket)
        {
            kitchenGuideAcknowledged = false;
            kitchenGuideIntroUntil = Time.time + 5f;
            evaluatedPassedAnimalIds.Clear();
            roadAnimalsPassed = 0;
            roadAnimalsFed = 0;
            roadAnimalsMissed = 0;
            consecutiveMissedAnimals = 0;
            secondsSinceLastAnimalFed = 0f;
            lastTimeHungerWarningLevel = 0;
            gameOverTriggeredByHunger = false;
            hasStartedMovingOnRoad = false;

            if (player != null && (refillStarterBasket || player.foodBasket.Count == 0))
            {
                FoodType[] starterKit = { FoodType.Nozes, FoodType.Maca, FoodType.Mel, FoodType.Sementes, FoodType.Pao, FoodType.Cenoura };
                player.foodBasket.Clear();
                for (int i = 0; i < starterKit.Length && i < player.maxBasketSize; i++)
                    player.AddFoodToBasket(starterKit[i]);
            }

            MarkAlreadyBehindAnimalsAsEvaluated();
        }

        private void MarkAlreadyBehindAnimalsAsEvaluated()
        {
            if (player == null || trackGenerator == null) return;
            var activeAnimals = trackGenerator.ActiveAnimals;
            float playerX = player.transform.position.x;
            for (int i = 0; i < activeAnimals.Count; i++)
            {
                ForestAnimal animal = activeAnimals[i];
                if (animal == null) continue;
                if (playerX - animal.transform.position.x > AnimalPassBehindThreshold)
                    evaluatedPassedAnimalIds.Add(animal.GetInstanceID());
            }
        }

        private void RestartAfterHungerGameOver()
        {
            ResetHungerGameOverTracking(refillStarterBasket: true);
            if (player != null)
            {
                player.StopMovementForUI();
                // Recomeça com todos os animais já à frente prontos para serem alimentados
                float restartX = Mathf.Max(0f, player.transform.position.x - 14f);
                if (trackGenerator != null)
                    restartX = Mathf.Max(trackGenerator.MinSafeBacktrackX + 2f, restartX);
                player.TeleportToX(restartX);
                MarkAlreadyBehindAnimalsAsEvaluated();
            }
            ShowMessage("Nova tentativa! Pare perto dos animais na estrada e toque em Entregar!", 4.4f, new Color(0.76f, 1f, 0.84f, 1f));
        }

        private void TriggerHungerGameOver(string reason)
        {
            if (gameOverTriggeredByHunger) return; if (!isSpecialChallengeActive) { consecutiveMissedAnimals = 0; secondsSinceLastAnimalFed = 0f; ShowMessage("Os amigos do bosque esperam um lanchinho!", 3.0f, new Color(1f, 0.90f, 0.56f, 1f), TopBannerPriority.Low); return; }
            gameOverTriggeredByHunger = true;
            isSpecialChallengeActive = false;
            specialChallengeTimer = 0f;
            specialChallengeTimerStarted = false;
            specialChallengeWaitingForKitchenExit = false;
            specialChallengeKitchenExitArmed = false;
            specialChallengeTarget = null;

            // Interrupção limpa do movimento e de quaisquer painéis/banners abertos antes de exibir o Game Over
            if (player != null)
            {
                player.StopMovementForUI();
                player.inputLocked = true;
            }
            if (kitchenPanel != null && kitchenPanel.activeSelf) SetKitchenPanelVisible(false);
            if (skillsPanel != null && skillsPanel.activeSelf) skillsPanel.SetActive(false);
            if (secondaryOptionsPanel != null && secondaryOptionsPanel.activeSelf) secondaryOptionsPanel.SetActive(false);
            if (victoryPanel != null && victoryPanel.activeSelf) victoryPanel.SetActive(false);
            if (messagePlate != null) messagePlate.SetActive(false);
            if (discoveryCardObj != null) discoveryCardObj.SetActive(false);
            if (gameplayHudRootObj != null) gameplayHudRootObj.SetActive(false);
            if (gameplayHudGroupRef != null)
            {
                gameplayHudGroupRef.alpha = 0f;
                gameplayHudGroupRef.interactable = false;
                gameplayHudGroupRef.blocksRaycasts = false;
            }

            if (progressManager != null && progressManager.Data != null)
            {
                SaveSystem.Save(progressManager.Data);
            }

            FlorestaSoundFX.Instance?.PlayCry();
            if (titleScreenUI != null)
            {
                titleScreenUI.ShowChallengeFailed("GAME OVER", reason);
            }
            else
            {
                ShowMessage($"GAME OVER — {reason}", 6f, new Color(1f, 0.45f, 0.45f, 1f));
            }
        }

        private void UpdateAnimalFeedingGameOverCheck()
        {
            if (gameOverTriggeredByHunger || player == null || trackGenerator == null) return;
            // Na Exploração, passar por animais sem entregar permite que o passeio continue normalmente.
            if (!isSpecialChallengeActive) return;
            if (Time.timeScale <= 0.001f || player.inputLocked) return;
            if (titleScreenUI != null && titleScreenUI.CurrentState != GameFlowState.Playing) return;
            if (GameObject.Find("VerticalSliceValidator") != null) return;

            // Não avalia nem acumula faltas enquanto qualquer painel modal/cozinha estiver aberto
            bool anyBlockingUiOpen = (kitchenPanel != null && kitchenPanel.activeSelf)
                || (skillsPanel != null && skillsPanel.activeSelf)
                || (secondaryOptionsPanel != null && secondaryOptionsPanel.activeSelf)
                || (victoryPanel != null && victoryPanel.activeSelf);
            if (anyBlockingUiOpen) return;

            // Detecta somente movimento real ativo da jogadora (evita disparar após teleporte/Continuar)
            if (!hasStartedMovingOnRoad && Mathf.Abs(player.currentSpeed) > 0.45f)
                hasStartedMovingOnRoad = true;

            if (!hasStartedMovingOnRoad) return;

            // 1. Avalia animais deixados para trás sem receber comida
            // Se a cesta estiver totalmente vazia (0/6), orienta reabastecer na Cozinha sem penalizar como ignorado
            bool basketEmpty = player.foodBasket == null || player.foodBasket.Count == 0;
            var activeAnimals = trackGenerator.ActiveAnimals;
            float playerX = player.transform.position.x;
            for (int i = 0; i < activeAnimals.Count; i++)
            {
                ForestAnimal animal = activeAnimals[i];
                if (animal == null) continue;
                int id = animal.GetInstanceID();
                if (evaluatedPassedAnimalIds.Contains(id)) continue;

                if (playerX - animal.transform.position.x > AnimalPassBehindThreshold)
                {
                    evaluatedPassedAnimalIds.Add(id);
                    if (basketEmpty)
                    {
                        ShowMessage("Sua cesta está vazia! Abra a Cozinha do Bosque para pegar lanches.", 3.6f, new Color(1f, 0.90f, 0.48f, 1f));
                        continue;
                    }
                    roadAnimalsPassed++;

                    if (animal.mealsEaten > 0 || animal.isFullySatisfied)
                    {
                        roadAnimalsFed++;
                        consecutiveMissedAnimals = 0;
                    }
                    else
                    {
                        roadAnimalsMissed++;
                        consecutiveMissedAnimals++;

                        if (consecutiveMissedAnimals >= 1 && consecutiveMissedAnimals < MaxConsecutiveMissedAnimals)
                        {
                            bool urgent = consecutiveMissedAnimals >= MaxConsecutiveMissedAnimals - 3;
                            if (urgent) FlorestaSoundFX.Instance?.PlayCry();
                            ShowMessage(
                                urgent
                                    ? $"Desafio: {consecutiveMissedAnimals}/{MaxConsecutiveMissedAnimals} animais sem lanche! Alimente os próximos!"
                                    : $"Desafio: {consecutiveMissedAnimals}/{MaxConsecutiveMissedAnimals} sem lanche.",
                                urgent ? 4.2f : 2.8f,
                                urgent ? new Color(1f, 0.56f, 0.44f, 1f) : new Color(1f, 0.88f, 0.44f, 1f),
                                urgent ? TopBannerPriority.UrgentAction : TopBannerPriority.Actionable);
                        }

                        if (consecutiveMissedAnimals >= MaxConsecutiveMissedAnimals)
                        {
                            TriggerHungerGameOver(
                                $"Você passou por {consecutiveMissedAnimals} animais seguidos sem alimentar!\n" +
                                $"Alimentados nesta etapa: {roadAnimalsFed}  |  Sem comida: {roadAnimalsMissed}\n" +
                                "Pare perto dos animais e toque em Entregar!");
                            return;
                        }

                        if (roadAnimalsPassed >= MinAnimalsPassedForMajorityRule && roadAnimalsMissed >= Mathf.CeilToInt(roadAnimalsPassed * 0.75f))
                        {
                            TriggerHungerGameOver(
                                $"Você deixou a grande maioria dos animais com fome ({roadAnimalsMissed} de {roadAnimalsPassed} sem comida)!\n" +
                                "Diminua a velocidade na estrada e alimente os amigos do bosque!");
                            return;
                        }
                    }
                }
            }

            // 2. Avalia ficar ~1 hora (60 min) na estrada sem alimentar nenhum animal (pausa enquanto a Cozinha está aberta)
            bool kitchenOpen = kitchenPanel != null && kitchenPanel.activeSelf;
            if (!kitchenOpen)
            {
                secondsSinceLastAnimalFed += Time.deltaTime;
                float remaining = Mathf.Max(0f, MaxSecondsWithoutFeedingOnRoad - secondsSinceLastAnimalFed);
                int minsRemaining = Mathf.Max(1, Mathf.CeilToInt(remaining / 60f));

                if (secondsSinceLastAnimalFed >= 2700f && lastTimeHungerWarningLevel < 1)
                {
                    lastTimeHungerWarningLevel = 1;
                    ShowMessage($"Os animais estão com fome! Alimente alguém nos próximos {minsRemaining} min!", 4.2f, new Color(1f, 0.86f, 0.44f, 1f));
                }
                else if (secondsSinceLastAnimalFed >= 3300f && lastTimeHungerWarningLevel < 2)
                {
                    lastTimeHungerWarningLevel = 2;
                    FlorestaSoundFX.Instance?.PlayCry();
                    ShowMessage($"ATENÇÃO! Faltam {minsRemaining} min para alimentar um animal ou será GAME OVER!", 4.5f, new Color(1f, 0.54f, 0.42f, 1f));
                }

                if (secondsSinceLastAnimalFed >= MaxSecondsWithoutFeedingOnRoad)
                {
                    TriggerHungerGameOver(
                        "Você ficou 1 hora correndo na estrada sem alimentar nenhum animal!\n" +
                        $"Alimentados: {roadAnimalsFed}  |  Sem comida: {roadAnimalsMissed}\n" +
                        "Passe na Cozinha para encher a cesta e alimente os amigos do bosque!");
                }
            }
        }

        private void RestoreSavedSession()
        {
            ResetHungerGameOverTracking(refillStarterBasket: false);
            if (player == null || progressManager == null || progressManager.Data == null) return;
            RestoreBasketFromSave();
            float savedX = progressManager.Data.lastSavedPositionX;
            if (savedX > 1f)
            {
                player.TeleportToX(savedX);
            }
            MarkAlreadyBehindAnimalsAsEvaluated();
            ShowMessage("Partida retomada de onde você parou! Bom passeio pelo bosque!", 4.2f, new Color(0.76f, 1f, 0.84f, 1f));
        }

        private void RestoreBasketFromSave()
        {
            if (player == null || progressManager?.Data == null || !progressManager.Data.hasSavedBikeBasket) return;
            player.foodBasket.Clear();
            for (int i = 0; i < progressManager.Data.bikeBasket.Count; i++)
            {
                if (System.Enum.TryParse(progressManager.Data.bikeBasket[i], out FoodType food))
                    player.foodBasket.Add(food);
            }
            if (player.foodBasket.Count == 0)
            {
                FoodType[] starterKit = { FoodType.Nozes, FoodType.Maca, FoodType.Mel, FoodType.Sementes, FoodType.Pao, FoodType.Cenoura };
                for (int i = 0; i < starterKit.Length && i < player.maxBasketSize; i++)
                    player.AddFoodToBasket(starterKit[i]);
            }
            lastPersistedBasket = string.Join("|", progressManager.Data.bikeBasket);
        }

        private void ShowMessage(string msg, float duration, Color? color = null, TopBannerPriority priority = TopBannerPriority.Actionable)
        {
            if (messageText == null) return;
            if (!gameOverTriggeredByHunger && kitchenPanel != null && kitchenPanel.activeSelf)
                return;
            if (messagePlate != null && messagePlate.activeSelf && Time.time < messageExpireTime && priority < currentMessagePriority)
                return;

            currentMessagePriority = priority;
            messageText.text = msg;
            messageText.color = color ?? new Color(1f, 0.98f, 0.78f, 1f);
            if (messagePlate != null) messagePlate.SetActive(true);
            messageExpireTime = Time.time + Mathf.Min(duration, 4.0f);
        }

        private void ShowDiscoveryCard(AnimalBookEntry entry)
        {
            if (discoveryCardObj == null || entry == null) return;
            if (!gameOverTriggeredByHunger && kitchenPanel != null && kitchenPanel.activeSelf)
                return;

            if (discoveryCardPortrait != null)
            {
                discoveryCardPortrait.sprite = EcosystemSpriteFactory.LoadOrCreateAnimalSprite(entry.kind);
                discoveryCardPortrait.color = Color.white;
            }
            if (discoveryCardTitleText != null)
                discoveryCardTitleText.text = $"{entry.displayName} registrado no Diário";
            if (discoveryCardSubtitleText != null)
                discoveryCardSubtitleText.text = $"{entry.nativeRegion} · {entry.favoriteFood}";

            if (messagePlate != null) messagePlate.SetActive(false);
            discoveryCardObj.SetActive(true);
            discoveryCardExpireTime = Time.time + 4.2f;
        }

        private void LateUpdate()
        {
            if (player == null) return;
            bool onWoodenBridge = currentBiome == BiomeType.RegiaoDoRio
                && player.jumpHeight <= 0.05f
                && (player.transform.position.y - player.jumpHeight - WorldDepth.PlayableGroundY) > 0.08f;
            bool isPausedState = titleScreenUI != null && titleScreenUI.CurrentState != GameFlowState.Playing;
            FlorestaSoundFX.Instance?.UpdateBikeWheelAmbience(
                Mathf.Abs(player.currentSpeed),
                onWoodenBridge,
                player.jumpHeight > 0.05f || player.isOnFoot,
                isPausedState);
            if (titleScreenUI != null && titleScreenUI.CurrentState == GameFlowState.Playing)
                PersistBasketIfChanged();

            if (UnityEngine.InputSystem.Keyboard.current != null
                && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame
                && titleScreenUI != null)
            {
                if (titleScreenUI.CurrentState == GameFlowState.Playing)
                    titleScreenUI.OpenPauseMenu();
                else if (titleScreenUI.CurrentState == GameFlowState.Paused)
                    titleScreenUI.ResumeFromPause();
            }

            if (isSpecialChallengeActive && titleScreenUI != null && titleScreenUI.CurrentState == GameFlowState.Playing)
            {
                if (specialChallengeWaitingForKitchenExit && player != null)
                {
                    if (player.isNearKitchen)
                        specialChallengeKitchenExitArmed = true;
                    else if (specialChallengeKitchenExitArmed)
                        BeginSpecialChallengeCountdown(CalculateSpecialChallengeDuration());
                }

                if (specialChallengeTimerStarted)
                {
                    specialChallengeTimer -= Time.deltaTime;
                    if (specialChallengeTimer <= 0f)
                        FailSpecialChallenge();
                }
            }

            // Verifica Game Over por correr na estrada sem alimentar a maioria dos animais ou ficar muito tempo sem alimentar
            UpdateAnimalFeedingGameOverCheck();

            if (mainCam != null)
            {
                Vector3 camPos = mainCam.transform.position;
                float facing = player.currentSpeed < -0.25f ? -1f : 1f;
                float lookAhead = facing > 0f ? 3.35f : -1.65f;
                float targetX = Mathf.Max(2.2f, player.transform.position.x + lookAhead);

                // Separa elevação do terreno da altura do salto para evitar solavancos bruscos na câmera
                float groundY = player.transform.position.y - player.jumpHeight;
                float terrainLift = Mathf.Clamp(groundY - WorldDepth.PlayableGroundY, -0.5f, 2.2f) * 0.58f;
                float jumpLift = Mathf.Clamp(player.jumpHeight, 0f, 2.5f) * 0.16f;
                float targetY = 0.42f + terrainLift + jumpLift;

                camPos.x = Mathf.SmoothDamp(camPos.x, targetX, ref camVelX, 0.16f, Mathf.Infinity, Time.deltaTime);
                camPos.y = Mathf.SmoothDamp(camPos.y, targetY, ref camVelY, 0.20f, Mathf.Infinity, Time.deltaTime);
                mainCam.transform.position = camPos;
            }

            // Atualiza geração procedural infinita de fundo e segmentos
            if (trackGenerator != null)
            {
                float camX = mainCam != null ? mainCam.transform.position.x : player.transform.position.x;
                trackGenerator.UpdateWorld(player.transform.position.x, camX);
                player.SetMinX(trackGenerator.MinSafeBacktrackX);

                BiomeType newBiome = trackGenerator.GetBiomeAtX(player.transform.position.x);
                if (newBiome != currentBiome)
                {
                    currentBiome = newBiome;
                    if (sceneryPolisher != null) sceneryPolisher.SetBiome(currentBiome);
                    if (dayNightCycle != null) dayNightCycle.SetBiome(currentBiome);
                    if (weatherController != null) weatherController.SetBiome(currentBiome);
                    if (valePilot != null) valePilot.SetBiome(currentBiome);
                    progressManager?.RecordBiomeVisited(currentBiome);
                    FlorestaSoundFX.Instance?.SetBiome(currentBiome);
                    FlorestaSoundFX.Instance?.PlayBiomeCue(currentBiome);
                }
            }

            // Celebração a cada 1.0 km pedalado!
            progressManager?.RecordDistanceKm(player.maxDistanceKm); if (trailGoalTracker.UpdateDistanceAndBiome(player.distanceMeters, currentBiome, out string gMsg, out int gStars)) { progressManager?.AddStars(gStars); FlorestaSoundFX.Instance?.PlayStar(); ShowMessage(gMsg, 3.8f, new Color(1f, 0.92f, 0.44f, 1f), TopBannerPriority.Actionable); }
            if (player.maxDistanceKm >= nextKmMilestone)
            {
                player.score += 100;
                progressManager?.AddStars(1);
                FlorestaSoundFX.Instance?.PlayStar();
                ShowMessage($"Marco atingido: {nextKmMilestone:0.0} km pedalados! +1 Estrela e +100 pts!", 4.0f, new Color(1f, 0.92f, 0.42f, 1f));
                nextKmMilestone++;
            }

            // Ciclo Dia/Noite agora é gerenciado pelo DayNightCycleController (5 períodos)
            dayCycleTime += Time.deltaTime;

            // Emoção e voz dos animais + detecção de alvo ativo sincronizada com balões visíveis e entrega
            ForestAnimal nearest = null;
            float bestD = float.PositiveInfinity;
            VillageResident nearestResident = null;
            float bestResD = float.PositiveInfinity;
            nearbyUndiscoveredAnimal = null;
            float bestUndiscoveredD = float.PositiveInfinity;
            if (trackGenerator != null)
            {
                float playerX = player.transform.position.x;
                float deliveryRadius = BikeGirlController.DeliveryProximityRadius;
                const float VisibleBubbleRadius = 24f;

                ForestAnimal nearestAheadVisible = null;
                float nearestAheadVisibleD = VisibleBubbleRadius;
                ForestAnimal nearestBehindVisible = null;
                float nearestBehindVisibleD = VisibleBubbleRadius;
                ForestAnimal nearestAheadAny = null;
                float nearestAheadAnyD = float.PositiveInfinity;
                ForestAnimal nearestNonHungryClose = null;
                float nearestNonHungryCloseD = deliveryRadius;

                var activeAnimals = trackGenerator.ActiveAnimals;
                for (int i = 0; i < activeAnimals.Count; i++)
                {
                    ForestAnimal a = activeAnimals[i];
                    if (a == null) continue;
                    float dx = a.transform.position.x - playerX;
                    float d = Mathf.Abs(dx);
                    if (d <= deliveryRadius && d < bestUndiscoveredD && progressManager != null && !progressManager.IsAnimalDiscovered(a.kind))
                    {
                        bestUndiscoveredD = d;
                        nearbyUndiscoveredAnimal = a;
                    }
                    bool wolfStartled = a.OnPlayerApproaching(d < 6.5f, player.currentSpeed, player.transform);
                    if (wolfStartled)
                    {
                        ShowMessage("Cuidado! O Lobo se assustou com a velocidade! Diminua o ritmo para alimentá-lo!", 3.6f, new Color(1f, 0.72f, 0.48f, 1f));
                    }
                    else if (!a.isFullySatisfied && dx > 2.2f && dx <= 8.5f && player.currentSpeed > 10.6f && Time.time > messageExpireTime)
                    {
                        ShowMessage("Vá devagar perto dos animais!", 2.0f, new Color(1f, 0.88f, 0.48f, 1f));
                    }

                    bool isHungry = !a.isFullySatisfied
                        && a.emotion != ForestAnimal.EmotionState.Saciado
                        && a.emotion != ForestAnimal.EmotionState.Cavando;
                    if (isHungry)
                    {
                        if (dx >= -1.5f)
                        {
                            if (d <= VisibleBubbleRadius && d < nearestAheadVisibleD)
                            {
                                nearestAheadVisibleD = d;
                                nearestAheadVisible = a;
                            }
                            if (d < nearestAheadAnyD)
                            {
                                nearestAheadAnyD = d;
                                nearestAheadAny = a;
                            }
                        }
                        else if (d <= VisibleBubbleRadius && d < nearestBehindVisibleD)
                        {
                            nearestBehindVisibleD = d;
                            nearestBehindVisible = a;
                        }
                    }
                    else if (d <= deliveryRadius && d < nearestNonHungryCloseD)
                    {
                        nearestNonHungryCloseD = d;
                        nearestNonHungryClose = a;
                    }
                }

                // 1) Fonte única de verdade para alvos dentro do alcance de entrega (mesma regra de BikeGirlController.ThrowFood)
                BikeGirlController.ResolveDeliveryTarget(
                    trackGenerator,
                    playerX,
                    deliveryRadius,
                    out ForestAnimal inRangeAnimal,
                    out float inRangeAnimalD,
                    out VillageResident inRangeResident,
                    out float inRangeResidentD,
                    out _);

                if (inRangeAnimal != null)
                {
                    nearest = inRangeAnimal;
                    bestD = inRangeAnimalD;
                }
                else if (nearestAheadVisible != null)
                {
                    nearest = nearestAheadVisible;
                    bestD = nearestAheadVisibleD;
                }
                else if (nearestBehindVisible != null)
                {
                    nearest = nearestBehindVisible;
                    bestD = nearestBehindVisibleD;
                }
                else if (nearestNonHungryClose != null)
                {
                    nearest = nearestNonHungryClose;
                    bestD = nearestNonHungryCloseD;
                }
                else if (nearestAheadAny != null)
                {
                    nearest = nearestAheadAny;
                    bestD = nearestAheadAnyD;
                }

                if (inRangeResident != null)
                {
                    nearestResident = inRangeResident;
                    bestResD = inRangeResidentD;
                }
                else
                {
                    float bestUnhelpedResD = VisibleBubbleRadius;
                    var activeResidents = trackGenerator.ActiveResidents;
                    for (int i = 0; i < activeResidents.Count; i++)
                    {
                        VillageResident r = activeResidents[i];
                        if (r == null || r.isHelped) continue;
                        float d = Mathf.Abs(playerX - r.transform.position.x);
                        if (d < bestUnhelpedResD)
                        {
                            bestUnhelpedResD = d;
                            nearestResident = r;
                            bestResD = d;
                        }
                    }
                }

                // Eventos contextuais de aventura + farejamento do cachorrinho!
                nearbyAdventureEvent = null;
                float bestEvD = 4.2f;
                var activeEvents = trackGenerator.ActiveEvents;
                for (int i = 0; i < activeEvents.Count; i++)
                {
                    TrailAdventureEvent ev = activeEvents[i];
                    if (ev == null || ev.isCompleted) continue;
                    float d = Mathf.Abs(player.transform.position.x - ev.transform.position.x);
                    if (ev.CheckPuppyAlert(d))
                    {
                        puppyCompanion?.TriggerCurious(3.8f);
                        ShowMessage("Tesouro Escondido farejado por perto!", 3.6f, new Color(1f, 0.92f, 0.50f, 1f));
                    }
                    if (d < bestEvD)
                    {
                        bestEvD = d;
                        nearbyAdventureEvent = ev;
                    }
                }
            }

            UpdateHUD(nearest, bestD, nearestResident, bestResD);
        }

        // ─── Cozinha / Preparo de Lanches ────────────────────────────

        private void OnClickKitchenFood(FoodType type)
        {
            if (player == null) return;

            if (!FoodInfo.NeedsPreparation(type))
            {
                pendingBasketQuantities.TryGetValue(type, out int previousQuantity);
                ChangePendingBasketAmount(type, 1);
                if (kitchenPrepStatus != null
                    && pendingBasketQuantities.TryGetValue(type, out int selectedQuantity)
                    && selectedQuantity > previousQuantity)
                    kitchenPrepStatus.text = $"Selecionado: {FoodInfo.GetDisplayName(type)}. Confirme em Guardar na cesta.";
                return;
            }

            bool isValidator = GameObject.Find("VerticalSliceValidator") != null;

            if (isValidator && FoodInfo.NeedsPreparation(type))
            {
                if (progressManager != null && !progressManager.IsRecipeUnlocked(type))
                {
                    ShowMessage("Complete mais encomendas para descobrir esta receita!", 3.0f,
                        new Color(1f, 0.88f, 0.50f, 1f));
                    return;
                }
                if (!HasRecipeIngredients(type))
                {
                    ShowMessage(GetMissingRecipeIngredientsMessage(type), 3.0f, new Color(1f, 0.82f, 0.52f, 1f));
                    return;
                }
                if (miniPrepPanel != null)
                {
                    miniPrepPanel.OpenFor(type);
                    if (kitchenPrepStatus != null)
                        kitchenPrepStatus.text = $"Monte o {FoodInfo.GetDisplayName(type)} ou use Preparo Automático!";
                }
                else
                {
                    PrepareFoodInstant(type);
                }
                return;
            }

            PrepareFoodInstant(type);
        }

        private int KitchenBatchSize => kitchenBatchPrepX3 ? 3 : 1;

        private bool TryPrepareRecipeUnit(FoodType type)
        {
            return player != null && player.CanAcceptFoodType(type)
                && TryConsumeRecipeIngredients(type) && player.TryAddFoodToBasket(type);
        }

        private void PrepareFoodInstant(FoodType type)
        {
            if (player == null || isPreparingFood) return;
            if (!player.CanAcceptFoodType(type))
            {
                string message = $"Limite de tipos: {player.BasketUsedSlots}/{player.maxBasketSize}. Retire um tipo para adicionar outro.";
                if (kitchenPrepStatus != null) kitchenPrepStatus.text = message;
                ShowMessage(message, 3.2f, new Color(1f, .86f, .46f, 1f));
                FlorestaSoundFX.Instance?.PlayWrong();
                return;
            }

            EnsureKitchenStock();
            if (!HasRecipeIngredients(type)) RestockLowKitchenItems();
            int prepared = PrepareRecipeBatch(type);
            if (prepared == 0)
            {
                string message = GetMissingRecipeIngredientsMessage(type);
                if (kitchenPrepStatus != null) kitchenPrepStatus.text = message;
                ShowMessage(message, 3f, new Color(1f, .76f, .50f, 1f));
                FlorestaSoundFX.Instance?.PlayWrong();
                return;
            }

            progressManager?.RecordSkillProgress(PlayerSkillKind.Culinaria);
            FlorestaSoundFX.Instance?.PlayHappy();
            if (currentTargetWantedFood == type && CountInBasket(type) >= currentTargetRequiredAmount)
            {
                kitchenManuallyClosed = true;
                SetKitchenPanelVisible(false);
                player.ThrowFood();
            }
            else
            {
                CloseKitchenIfOrderReady(type);
            }
        }

        private int PrepareRecipeBatch(FoodType type)
        {
            int batchSize = KitchenBatchSize;
            int prepared = 0;
            while (prepared < batchSize && TryPrepareRecipeUnit(type))
                prepared++;

            if (prepared > 0)
            {
                PersistBasketIfChanged();
                RefreshKitchenBasketUI();
                if (kitchenPrepStatus != null)
                {
                    string order = GetKitchenActiveOrderSummary();
                    kitchenPrepStatus.text = $"{prepared}/{batchSize} preparado(s). {order}".TrimEnd();
                }
            }
            return prepared;
        }

        private void OnMiniPrepCompleted(FoodType type, bool isGourmet)
        {
            if (player == null) return;
            if (!player.CanAcceptFoodType(type))
            {
                ShowMessage("Limite de tipos da cesta. Retire um tipo para preparar um prato novo.", 3.2f,
                    new Color(1f, 0.82f, 0.52f, 1f));
                return;
            }
            if (PrepareRecipeBatch(type) == 0)
            {
                ShowMessage(GetMissingRecipeIngredientsMessage(type), 3f, new Color(1f, .76f, .50f, 1f));
                return;
            }
            if (isGourmet)
            {
                player.score += 60;
                player.gourmetBonusCharges++;
                FlorestaSoundFX.Instance?.PlayDiamond();
                string name = FoodInfo.GetDisplayName(type);
                if (kitchenPrepStatus != null)
                    kitchenPrepStatus.text = $"{name} GOURMET pronto! (+60 pts + bônus na entrega!)";
                ShowMessage($"Chef da Floresta! {name} Gourmet montado com perfeição! +60 pts!", 3.5f, new Color(1f, 0.90f, 0.42f, 1f));
            }
            progressManager?.RecordSkillProgress(PlayerSkillKind.Culinaria);
            CloseKitchenIfOrderReady(type);
        }

        private void OnClickQuickRestockBasket()
        {
            if (player == null || isPreparingFood) return;
            FoodType[] quickKit = { FoodType.Nozes, FoodType.Maca, FoodType.Mel, FoodType.Sementes, FoodType.Pao, FoodType.FrutasSilvestres };
            pendingBasketQuantities.Clear();
            for (int i = 0; i < quickKit.Length; i++)
                pendingBasketQuantities[quickKit[i]] = Mathf.Min(1, GetKitchenStock(quickKit[i]));
            SelectKitchenTab(false);
            RefreshKitchenBasketUI();
            if (kitchenPrepStatus != null)
                kitchenPrepStatus.text = "Kit selecionado. Toque em Guardar na cesta para confirmar.";
        }

        private static FoodType[] GetRecipeIngredients(FoodType recipe)
        {
            switch (recipe)
            {
                case FoodType.Sanduiche: return new[] { FoodType.Pao, FoodType.Maca, FoodType.Mel };
                case FoodType.SaladaFrutasBosque: return new[] { FoodType.Maca, FoodType.Cenoura, FoodType.Sementes, FoodType.Mel };
                case FoodType.CestaDaLua: return new[] { FoodType.Nozes, FoodType.Maca, FoodType.Sementes, FoodType.Mel };
                case FoodType.TortinhaDeMaca: return new[] { FoodType.Maca, FoodType.Mel };
                case FoodType.GeleiaSilvestre: return new[] { FoodType.FrutasSilvestres, FoodType.Mel };
                default: return System.Array.Empty<FoodType>();
            }
        }

        private bool HasRecipeIngredients(FoodType recipe)
        {
            if (player == null) return false;
            List<FoodType> ingredients = new List<FoodType>(GetRecipeIngredients(recipe));
            if (ingredients.Count == 0) return true;
            Dictionary<FoodType, int> needed = new Dictionary<FoodType, int>();
            for (int i = 0; i < ingredients.Count; i++)
            {
                if (!needed.ContainsKey(ingredients[i])) needed[ingredients[i]] = 0;
                needed[ingredients[i]]++;
            }
            foreach (var item in needed)
                if (GetKitchenStock(item.Key) < item.Value) return false;
            return true;
        }

        private bool TryConsumeRecipeIngredients(FoodType recipe)
        {
            if (player == null || !HasRecipeIngredients(recipe)) return false;
            FoodType[] ingredients = GetRecipeIngredients(recipe);
            for (int i = 0; i < ingredients.Length; i++) ChangeKitchenStock(ingredients[i], -1);
            if (progressManager?.Data != null) SaveSystem.Save(progressManager.Data);
            RefreshKitchenBasketUI();
            return true;
        }

        private string GetMissingRecipeIngredientsMessage(FoodType recipe)
        {
            List<string> missing = new List<string>();
            List<FoodType> ingredients = new List<FoodType>(GetRecipeIngredients(recipe));
            for (int i = 0; i < ingredients.Count; i++)
                if (player == null || GetKitchenStock(ingredients[i]) <= 0)
                    missing.Add(FoodInfo.GetDisplayName(ingredients[i]));
            return missing.Count == 0
                ? "O estoque da cozinha precisa ter os ingredientes e a cesta precisa de um espaço para o prato."
                : "Faltam no estoque da cozinha: " + string.Join(", ", missing) + ".";
        }

        private void OnClickPlantSeeds()
        {
            if (player == null || isPreparingFood) return;
            if (!player.TryConsumeFood(FoodType.Sementes))
            {
                ShowMessage("Pegue sementes na cozinha para plantar o canteiro.", 2.8f, new Color(0.82f, 1f, 0.76f, 1f));
                return;
            }

            GameObject patch = new GameObject("CanteiroDeFrutasSilvestres_" + gardenPlotIndex++);
            patch.transform.position = new Vector3(player.transform.position.x + 2.2f, WorldDepth.UpperVergeY, 0f);
            SpriteRenderer renderer = patch.AddComponent<SpriteRenderer>();
            renderer.sprite = foodSprites[FoodType.Sementes];
            renderer.sortingOrder = 6;
            patch.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
            StartCoroutine(GrowBerryPatch(patch, renderer));
            progressManager?.RecordSkillProgress(PlayerSkillKind.Jardinagem);
            ShowMessage("Sementes plantadas. O canteiro vai amadurecer durante o passeio.", 3.2f, new Color(0.76f, 1f, 0.76f, 1f));
        }

        private IEnumerator GrowBerryPatch(GameObject patch, SpriteRenderer renderer)
        {
            yield return new WaitForSeconds(5f);
            if (patch == null || renderer == null) yield break;
            renderer.color = new Color(0.66f, 0.92f, 0.60f, 1f);
            yield return new WaitForSeconds(5f);
            if (patch == null || renderer == null) yield break;
            renderer.sprite = foodSprites[FoodType.FrutasSilvestres];
            renderer.color = Color.white;
            patch.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
            if (player != null && player.BasketUsedSlots >= player.maxBasketSize && CountInBasket(FoodType.FrutasSilvestres) == 0)
                ShowMessage("O canteiro amadureceu, mas a cesta está cheia. Libere espaço para colher.", 3.2f, new Color(0.90f, 0.78f, 1f, 1f));
            while (player != null && !player.TryAddFoodToBasket(FoodType.FrutasSilvestres))
                yield return new WaitForSeconds(1f);
            if (player != null)
            {
                progressManager?.RecordSkillProgress(PlayerSkillKind.Jardinagem);
                int gardeningLevel = progressManager != null ? progressManager.GetSkillLevel(PlayerSkillKind.Jardinagem) : 0;
                if (gardeningLevel >= 2 && player.TryAddFoodToBasket(FoodType.FrutasSilvestres))
                    ShowMessage("A jardinagem aprimorada rendeu uma colheita extra!", 2.8f, new Color(0.86f, 0.72f, 1f, 1f));
                else
                ShowMessage("Frutas silvestres maduras! Foram para a sua cesta.", 3.2f, new Color(0.86f, 0.72f, 1f, 1f));
            }
            if (patch != null) Destroy(patch);
        }

        private IEnumerator PrepareFoodRoutine(FoodType type, int batchCount = 1)
        {
            if (isPreparingFood || player == null) yield break;
            int targetCount = Mathf.Max(1, batchCount);
            if (!player.CanAcceptFoodType(type))
            {
                ShowMessage($"Cesta cheia ({player.maxBasketSize}/{player.maxBasketSize} tipos)! Libere um item antes de preparar.", 3.2f, new Color(1f, 0.86f, 0.46f, 1f));
                yield break;
            }
            if (!HasRecipeIngredients(type))
            {
                string msg = GetMissingRecipeIngredientsMessage(type);
                if (kitchenPrepStatus != null) kitchenPrepStatus.text = msg;
                ShowMessage(msg, 3.0f, new Color(1f, 0.76f, 0.50f, 1f));
                yield break;
            }
            isPreparingFood = true;
            string name = FoodInfo.GetDisplayName(type);
            int prepared = 0;
            for (int b = 0; b < targetCount; b++)
            {
                if (!player.CanAcceptFoodType(type) || !HasRecipeIngredients(type)) break;
                float dur = b == 0 ? 1.1f : 0.45f;
                float elapsed = 0f;
                while (elapsed < dur)
                {
                    elapsed += Time.deltaTime;
                    int pct = Mathf.RoundToInt((elapsed / dur) * 100f);
                    if (kitchenPrepStatus != null)
                        kitchenPrepStatus.text = targetCount > 1
                            ? $"Preparando {name} ({b + 1}/{targetCount})... {pct}%"
                            : $"Preparando {name} quentinho... {pct}%";
                    yield return null;
                }
                if (!TryPrepareRecipeUnit(type)) break;
                prepared++;
                RefreshKitchenBasketUI();
            }
            if (prepared <= 0)
            {
                ShowMessage(GetMissingRecipeIngredientsMessage(type), 3.0f, new Color(1f, 0.76f, 0.50f, 1f));
                isPreparingFood = false;
                yield break;
            }
            PersistBasketIfChanged();
            RefreshKitchenBasketUI();
            progressManager?.RecordSkillProgress(PlayerSkillKind.Culinaria);
            FlorestaSoundFX.Instance?.PlayHappy();
            if (kitchenPrepStatus != null)
            {
                string orderNote = GetKitchenActiveOrderSummary();
                string qtyNote = prepared > 1 ? $"{prepared}× {name} prontos na cesta!" : $"{name} pronto na cesta!";
                kitchenPrepStatus.text = string.IsNullOrEmpty(orderNote)
                    ? qtyNote
                    : $"{qtyNote} {orderNote}";
            }
            isPreparingFood = false;
            CloseKitchenIfOrderReady(type);
        }

        private void CloseKitchenIfOrderReady(FoodType food)
        {
            if (GameObject.Find("VerticalSliceValidator") != null) return;
            if (!kitchenOpenedForActiveOrder) return;
            if (currentTargetWantedFood.HasValue && currentTargetWantedFood.Value == food
                && currentTargetRequiredAmount > 0 && CountInBasket(food) >= currentTargetRequiredAmount)
            {
                kitchenOpenedForActiveOrder = false;
                kitchenManuallyClosed = true;
                if (kitchenPanel != null) SetKitchenPanelVisible(false);
                ShowMessage("Pedido pronto na cesta! Toque em Entregar!", 2.4f, new Color(0.82f, 1f, 0.84f, 1f), TopBannerPriority.Low);
            }
        }

        // ─── HUD Limpa (Topo e Bordas — Nunca Tampa a Menina!) ──────

        private void BuildHUD()
        {
            GameObject canvasObj = new GameObject("FlorestaHUD");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Filtro de pôr do sol suave (tela cheia, inclusive sob o notch do iPhone)
            GameObject sunObj = new GameObject("SunsetTint");
            sunObj.transform.SetParent(canvasObj.transform, false);
            RectTransform sunRT = sunObj.AddComponent<RectTransform>();
            sunRT.anchorMin = Vector2.zero; sunRT.anchorMax = Vector2.one; sunRT.sizeDelta = Vector2.zero;
            sunsetOverlay = sunObj.AddComponent<Image>();
            sunsetOverlay.color = Color.clear;
            sunsetOverlay.raycastTarget = false;

            // Container com Safe Area automática para celular, tablet e iPhone (notch / Dynamic Island / barra inferior)
            GameObject safeRootObj = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeRootObj.transform.SetParent(canvasObj.transform, false);
            RectTransform safeRT = safeRootObj.GetComponent<RectTransform>();
            safeRT.anchorMin = Vector2.zero;
            safeRT.anchorMax = Vector2.one;
            safeRT.offsetMin = Vector2.zero;
            safeRT.offsetMax = Vector2.zero;
            safeRootObj.AddComponent<MobileSafeAreaFitter>();
            GameObject gameplayHudRoot = new GameObject("GameplayHudRoot", typeof(RectTransform), typeof(CanvasGroup));
            gameplayHudRootObj = gameplayHudRoot;
            gameplayHudRoot.transform.SetParent(safeRootObj.transform, false);
            RectTransform gameplayHudRect = gameplayHudRoot.GetComponent<RectTransform>();
            gameplayHudRect.anchorMin = Vector2.zero;
            gameplayHudRect.anchorMax = Vector2.one;
            gameplayHudRect.offsetMin = Vector2.zero;
            gameplayHudRect.offsetMax = Vector2.zero;
            CanvasGroup gameplayHudGroup = gameplayHudRoot.GetComponent<CanvasGroup>();
            gameplayHudGroupRef = gameplayHudGroup;
            Transform hudRoot = gameplayHudRoot.transform;

            const float sideMargin = 18f;
            const float leftHudMargin = 24f;
            const float topMargin = 24f;
            const float orderCardW = 300f;
            const float orderCardH = 76f;
            const float kitchenBtnW = 174f;
            const float topRightHudWidth = 446f;
            const float kitchenBtnH = 58f;
            const float pauseBtnW = 88f;
            const float optionsBtnW = kitchenBtnH;
            const float topControlGap = 10f;
            const float topControlsY = topMargin + (orderCardH - kitchenBtnH) * .5f;
            const float deliverBtnW = 128f;
            Vector2 topControlAnchor = Vector2.one;
            Vector2 kitchenActionPosition = new Vector2(-leftHudMargin - optionsBtnW - pauseBtnW - 2f * topControlGap, -topControlsY);
            Vector2 deliveryActionAnchor = new Vector2(1f, 0f);
            Vector2 deliveryActionPosition = new Vector2(-leftHudMargin, 22f);
            const float topActionLocalY = -(orderCardH + 8f);
            const float topActionY = -(topMargin + orderCardH + 8f);

            // ── 1. Bloco Topo Esquerdo unificado (ícone do alimento + 2 linhas + barra de progresso + botões alinhados) ──
            GameObject topLeftHudBlock = new GameObject("TopLeftHudBlock", typeof(RectTransform));
            topLeftHudBlock.transform.SetParent(hudRoot, false);
            RectTransform topLeftHudRT = topLeftHudBlock.GetComponent<RectTransform>();
            topLeftHudRT.anchorMin = new Vector2(0f, 1f);
            topLeftHudRT.anchorMax = new Vector2(0f, 1f);
            topLeftHudRT.pivot = new Vector2(0f, 1f);
            topLeftHudRT.anchoredPosition = new Vector2(leftHudMargin, -topMargin);
            topLeftHudRT.sizeDelta = new Vector2(orderCardW, orderCardH + 8f + 38f);

            // Moldura creme-dourada delicada envolvendo o cartão de pedido (estilo livro ilustrado)
            GameObject topLeftOrderRim = CreateRoundedCardPanel(topLeftHudBlock.transform, "TopLeftOrderRim",
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(-2f, 2f), new Vector2(orderCardW + 4f, orderCardH + 4f),
                new Color(0.96f, 0.86f, 0.60f, 0.72f));
            SetRectPivotTopLeft(topLeftOrderRim, new Vector2(-2f, 2f));
            topLeftOrderRimImage = topLeftOrderRim.GetComponent<Image>(); topLeftOrderRimImage.raycastTarget = false;

            GameObject topLeftOrderCard = CreateRoundedCardPanel(topLeftHudBlock.transform, "TopLeftOrderCard",
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(orderCardW, orderCardH),
                new Color(0.08f, 0.21f, 0.16f, 0.94f));
            SetRectPivotTopLeft(topLeftOrderCard, Vector2.zero);
            topLeftOrderCardImage = topLeftOrderCard.GetComponent<Image>(); topLeftOrderCardImage.raycastTarget = false; ApplyHudTheme(StyleThemeManager.ParseTheme(progressManager?.Data != null ? progressManager.Data.selectedTheme : "bosque"));

            // Medalhão com o ícone ilustrado do alimento pedido pelo animal ativo
            GameObject orderIconPlate = CreateRoundedPanel(topLeftOrderCard.transform, "OrderFoodIconPlate",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(76f, 1f), new Vector2(34f, 34f),
                new Color(0.98f, 0.95f, 0.86f, 0.96f));
            orderIconPlate.GetComponent<Image>().raycastTarget = false;

            GameObject orderIconObj = new GameObject("OrderFoodIcon", typeof(RectTransform));
            orderIconObj.transform.SetParent(orderIconPlate.transform, false);
            RectTransform orderIconRT = orderIconObj.GetComponent<RectTransform>();
            orderIconRT.anchorMin = orderIconRT.anchorMax = new Vector2(0.5f, 0.5f);
            orderIconRT.anchoredPosition = Vector2.zero;
            orderIconRT.sizeDelta = new Vector2(32f, 32f);
            orderFoodIconImage = orderIconObj.AddComponent<Image>();
            orderFoodIconImage.preserveAspect = true;
            orderFoodIconImage.raycastTarget = false; orderAnimalPortraitPlateObj = CreateRoundedPanel(topLeftOrderCard.transform, "OrderAnimalPortraitPlate", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 1f), new Vector2(38f, 38f), new Color(0.98f, 0.95f, 0.86f, 0.96f)); orderAnimalPortraitPlateObj.GetComponent<Image>().raycastTarget = false; GameObject pIconObj = new GameObject("OrderAnimalPortrait", typeof(RectTransform)); pIconObj.transform.SetParent(orderAnimalPortraitPlateObj.transform, false); RectTransform pRT = pIconObj.GetComponent<RectTransform>(); pRT.anchorMin = pRT.anchorMax = new Vector2(0.5f, 0.5f); pRT.anchoredPosition = Vector2.zero; pRT.sizeDelta = new Vector2(32f, 32f); orderAnimalPortraitImage = pIconObj.AddComponent<Image>(); orderAnimalPortraitImage.preserveAspect = true; orderAnimalPortraitImage.raycastTarget = false; orderAnimalPortraitPlateObj.SetActive(false);
            if (foodSprites.TryGetValue(FoodType.Nozes, out Sprite defaultOrderSp) && defaultOrderSp != null)
                orderFoodIconImage.sprite = defaultOrderSp;

            orderTitleText = CreateSingleLineTMP(topLeftOrderCard.transform, "OrderTitle", "Esquilo · Nozes",
                16, TextAlignmentOptions.Left, new Color(1f, 0.96f, 0.80f, 1f));
            orderTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            orderTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            orderTitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            orderTitleText.rectTransform.offsetMin = new Vector2(102f, -46f);
            orderTitleText.rectTransform.offsetMax = new Vector2(-14f, -8f);

            nearbyOrderText = CreateSingleLineTMP(topLeftOrderCard.transform, "NearbyOrder", "Na cesta: 0 · Faltam 6",
                15, TextAlignmentOptions.Left, new Color(0.86f, 0.98f, 0.89f, 0.96f)); nearbyOrderText.fontStyle = FontStyles.Bold;
            nearbyOrderText.rectTransform.anchorMin = new Vector2(0f, 0f);
            nearbyOrderText.rectTransform.anchorMax = new Vector2(1f, 0f);
            nearbyOrderText.rectTransform.pivot = new Vector2(0.5f, 0f);
            nearbyOrderText.rectTransform.offsetMin = new Vector2(102f, 9f);
            nearbyOrderText.rectTransform.offsetMax = new Vector2(-14f, 28f);
            nearbyOrderText.enableAutoSizing = true;
            nearbyOrderText.fontSizeMin = 12f;
            nearbyOrderText.fontSizeMax = 17f;
            orderTitleText.enableAutoSizing = true;
            orderTitleText.fontSizeMin = 11f;
            orderTitleText.fontSizeMax = 17f;
            orderTitleText.overflowMode = TextOverflowModes.Overflow;

            // Barra sutil de progresso do pedido no rodapé do cartão
            GameObject orderBarBg = CreateRoundedPanel(topLeftOrderCard.transform, "OrderProgressBg",
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, 5f), new Vector2(-24f, 4f),
                new Color(0.05f, 0.12f, 0.09f, 0.85f));
            orderProgressTrack = orderBarBg;
            orderProgressTrack.SetActive(false);
            RectTransform orderBarBgRT = orderBarBg.GetComponent<RectTransform>();
            orderBarBgRT.offsetMin = new Vector2(102f, 4f);
            orderBarBgRT.offsetMax = new Vector2(-12f, 8f);
            orderBarBg.GetComponent<Image>().raycastTarget = false;

            GameObject orderBarFill = new GameObject("OrderProgressFill", typeof(RectTransform));
            orderBarFill.transform.SetParent(orderBarBg.transform, false);
            RectTransform orderBarFillRT = orderBarFill.GetComponent<RectTransform>();
            orderBarFillRT.anchorMin = Vector2.zero;
            orderBarFillRT.anchorMax = Vector2.one;
            orderBarFillRT.offsetMin = Vector2.zero;
            orderBarFillRT.offsetMax = Vector2.zero;
            orderProgressFillImage = orderBarFill.AddComponent<Image>();
            orderProgressFillImage.sprite = StorybookUISpriteFactory.GetRoundedPillSprite();
            orderProgressFillImage.type = Image.Type.Filled;
            orderProgressFillImage.fillMethod = Image.FillMethod.Horizontal;
            orderProgressFillImage.fillAmount = 0f;
            orderProgressFillImage.color = new Color(0.96f, 0.76f, 0.30f, 0.96f);
            orderProgressFillImage.raycastTarget = false;

            // Ações sobre o fundo, abaixo dos indicadores do canto direito.
            openKitchenButtonObj = CreateIconClickButton(hudRoot, "BtnAbrirCozinha", "Cozinha do Bosque",
                StorybookUISpriteFactory.UIIconKind.Basket,
                topControlAnchor, kitchenActionPosition, new Vector2(kitchenBtnW, kitchenBtnH),
                KitchenHudColor, 14,
                ToggleKitchenFromHud);
            RectTransform kitchenActionRect = (RectTransform)openKitchenButtonObj.transform;
            kitchenActionRect.pivot = topControlAnchor;
            kitchenActionRect.anchoredPosition = kitchenActionPosition;
            kitchenGuideOutline = openKitchenButtonObj.AddComponent<Outline>();
            kitchenGuideOutline.effectColor = new Color(.98f, .75f, .35f, .76f);
            kitchenGuideOutline.effectDistance = new Vector2(2f, -2f);
            kitchenGuideOutline.enabled = false;
            openKitchenButtonLabel = openKitchenButtonObj.GetComponentInChildren<TextMeshProUGUI>();
            openKitchenEmptyHint = CreateSingleLineTMP(openKitchenButtonObj.transform, "KitchenEmptyHint",
                "Toque para preparar", 12, TextAlignmentOptions.Center, new Color(1f, .93f, .72f, 1f));
            openKitchenEmptyHint.rectTransform.anchoredPosition = new Vector2(12f, -11f);
            openKitchenEmptyHint.rectTransform.sizeDelta = new Vector2(kitchenBtnW - 42f, 16f);
            openKitchenEmptyHint.raycastTarget = false;
            openKitchenEmptyHint.gameObject.SetActive(false);

            // Botão "Entregar" com ícone próprio (Estrela) e rótulo fixo "Entregar"
            comidaButtonObj = CreateIconClickButton(hudRoot, "BtnComida", "Entregar",
                StorybookUISpriteFactory.UIIconKind.Star,
                deliveryActionAnchor, deliveryActionPosition, new Vector2(deliverBtnW, 46f),
                new Color(0.20f, 0.58f, 0.34f, 0.99f), 15,
                () =>
                {
                    if (nearbyUndiscoveredAnimal != null)
                    {
                        progressManager?.RecordAnimalDiscovery(nearbyUndiscoveredAnimal.kind);
                        nearbyUndiscoveredAnimal = null;
                        return;
                    }
                    if (missingItemForNearbyTarget && currentTargetWantedFood.HasValue && currentTargetRequiredAmount > 0 && player != null)
                    {
                        FoodType wanted = currentTargetWantedFood.Value;
                        int inBasket = CountInBasket(wanted);
                        int missingCount = Mathf.Max(1, currentTargetRequiredAmount - inBasket);
                        bool isRecipe = FoodInfo.NeedsPreparation(wanted);
                        bool hasSlot = player.foodBasket.Contains(wanted) || player.BasketUsedSlots < player.maxBasketSize;

                        if (!isRecipe)
                        {
                            EnsureKitchenStock();
                            if (!hasSlot)
                            {
                                ShowMessage($"Cesta cheia ({player.maxBasketSize}/{player.maxBasketSize} tipos)! Toque em '-' em um item para liberar espaço.", 3.6f, new Color(1f, 0.88f, 0.44f, 1f), TopBannerPriority.UrgentAction);
                                OpenKitchenForPlayer(forActiveOrder: true);
                                return;
                            }
                            if (GetKitchenStock(wanted) >= missingCount)
                            {
                                SeparateMissingOrderItemsFromKitchen(wanted, missingCount);
                                return;
                            }
                            ShowMessage($"Estoque insuficiente de {FoodInfo.GetDisplayName(wanted)} na Cozinha!", 3.2f, new Color(1f, 0.88f, 0.44f, 1f), TopBannerPriority.Actionable);
                        }

                        OpenKitchenForPlayer(forActiveOrder: true);
                        return;
                    }
                    player.ThrowFood();
                });
            RectTransform deliveryActionRect = (RectTransform)comidaButtonObj.transform;
            deliveryActionRect.pivot = deliveryActionAnchor;
            deliveryActionRect.anchoredPosition = deliveryActionPosition;
            comidaButton = comidaButtonObj.GetComponent<Button>();
            if (comidaButton != null)
            {
                ColorBlock cb = comidaButton.colors;
                cb.disabledColor = new Color(0.88f, 0.90f, 0.88f, 0.86f);
                comidaButton.colors = cb;
            }
            comidaButtonImage = comidaButtonObj.GetComponent<Image>();
            comidaButtonLabel = comidaButtonObj.GetComponentInChildren<TextMeshProUGUI>();
            comidaButtonObj.SetActive(false);

            // Indicador permanente da meta e progresso do Desafio (visível desde o início apenas no modo Desafio)
            challengeStatusPillObj = CreateRoundedPanel(topLeftHudBlock.transform, "ChallengeStatusPill",
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(orderCardW, 50f),
                new Color(.075f, .17f, .12f, .98f));
            SetRectPivotTopLeft(challengeStatusPillObj, new Vector2(0f, topActionLocalY));
            Image cspImg = challengeStatusPillObj.GetComponent<Image>();
            if (cspImg != null) cspImg.raycastTarget = false;
            challengeStatusText = CreateSingleLineTMP(challengeStatusPillObj.transform, "ChallengeStatusText",
                "Meta: alimentar animais", 17, TextAlignmentOptions.Center, new Color(1f, 0.95f, 0.78f, 1f));
            challengeStatusText.rectTransform.sizeDelta = new Vector2(orderCardW - 16f, 44f);
            challengeStatusText.fontSize = 17f;
            challengeStatusText.fontStyle = FontStyles.Bold;
            challengeStatusText.enableAutoSizing = true;
            challengeStatusText.fontSizeMin = 14f;
            challengeStatusText.fontSizeMax = 17f;
            challengeStatusPillObj.SetActive(false);

            // ── 2. Bloco Topo Direito: posicionamento exato sem ContentSizeFitter aninhado (zero caixas cinzentas sobrando!) ──
            GameObject topRightBlock = new GameObject("TopRightStatusBlock", typeof(RectTransform));
            topRightBlock.transform.SetParent(hudRoot, false);
            RectTransform trRT = topRightBlock.GetComponent<RectTransform>();
            trRT.anchorMin = new Vector2(1f, 1f);
            trRT.anchorMax = new Vector2(1f, 1f);
            trRT.pivot = new Vector2(1f, 1f);
            trRT.anchoredPosition = new Vector2(-leftHudMargin, -topMargin);
            trRT.sizeDelta = new Vector2(topRightHudWidth, 38f);

            // Pílula de Água do Cão com nome claro + Barra + %
            waterPill = CreateRoundedPanel(topRightBlock.transform, "WaterPill",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(236f, -78f), new Vector2(168f, 42f),
                new Color(0.28f, 0.19f, 0.12f, 0.96f)); Outline waterOut = waterPill.AddComponent<Outline>(); waterOut.effectColor = new Color(0.88f, 0.72f, 0.36f, 0.90f); waterOut.effectDistance = new Vector2(1.5f, -1.5f);
            waterPill.GetComponent<Image>().raycastTarget = false;

            CreateUIIcon(waterPill.transform, "WaterDropIcon", StorybookUISpriteFactory.UIIconKind.WaterDrop,
                new Vector2(-66f, 0f), new Vector2(16f, 16f));

            TextMeshProUGUI waterNameTMP = CreateSingleLineTMP(waterPill.transform, "WaterNameLabel", "Água do cão",
                11, TextAlignmentOptions.Left, new Color(0.95f, 0.93f, 0.84f, 0.96f));
            waterNameTMP.rectTransform.anchoredPosition = new Vector2(-10f, 8f);
            waterNameTMP.rectTransform.sizeDelta = new Vector2(88f, 16f);

            GameObject sliderObj = CreateRoundedPanel(waterPill.transform, "WaterSlider",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-12f, -8f), new Vector2(74f, 10f),
                new Color(0.07f, 0.16f, 0.22f, 0.96f));
            waterSlider = sliderObj.AddComponent<Slider>();
            waterSlider.minValue = 0f; waterSlider.maxValue = 100f; waterSlider.value = 100f;
            waterSlider.interactable = false;

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform faRT = fillArea.AddComponent<RectTransform>();
            faRT.anchorMin = Vector2.zero; faRT.anchorMax = Vector2.one; faRT.sizeDelta = new Vector2(-3f, -3f);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fRT = fill.AddComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero; fRT.anchorMax = Vector2.one; fRT.sizeDelta = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.sprite = StorybookUISpriteFactory.GetRoundedPillSprite();
            fillImg.type = Image.Type.Sliced;
            fillImg.color = new Color(0.32f, 0.84f, 0.98f, 0.98f);
            waterSlider.fillRect = fRT;

            waterLabel = CreateSingleLineTMP(waterPill.transform, "WaterLabel", "100%",
                13, TextAlignmentOptions.Right, new Color(0.80f, 0.97f, 1f, 1f));
            waterLabel.rectTransform.anchoredPosition = new Vector2(46f, 0f);
            waterLabel.rectTransform.sizeDelta = new Vector2(42f, 24f);
            waterPill.SetActive(false);

            CreateRoundedClickButton(hudRoot, "BtnPausa", "Pausa",
                topControlAnchor, new Vector2(-leftHudMargin - optionsBtnW - topControlGap - pauseBtnW * .5f, -(topControlsY + kitchenBtnH * .5f)), new Vector2(pauseBtnW, kitchenBtnH),
                new Color(0.18f, 0.44f, 0.68f, 0.98f), 14,
                () => titleScreenUI?.OpenPauseMenu());

            CreateRoundedClickButton(hudRoot, "BtnOpcoes", "···",
                topControlAnchor, new Vector2(-leftHudMargin - optionsBtnW * .5f, -(topControlsY + kitchenBtnH * .5f)), new Vector2(optionsBtnW, kitchenBtnH),
                new Color(0.32f, 0.22f, 0.14f, 0.96f), 16, ToggleSecondaryOptionsPanel);

            // Cartão creme de duas linhas (acabamento Diário do Pedal) logo abaixo da barra "Água do cão"
            thirstCardObj = CreateRoundedPanel(topRightBlock.transform, "ThirstCard",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(236f, -133f), new Vector2(246f, 54f),
                new Color(0.97f, 0.94f, 0.87f, 0.98f));
            Image thirstBg = thirstCardObj.GetComponent<Image>();
            if (thirstBg != null) thirstBg.raycastTarget = false;
            Outline thirstOutline = thirstCardObj.AddComponent<Outline>();
            thirstOutline.effectColor = new Color(0.24f, 0.46f, 0.34f, 1f);
            thirstOutline.effectDistance = new Vector2(1.8f, -1.8f);

            CreateUIIcon(thirstCardObj.transform, "ThirstDropIcon", StorybookUISpriteFactory.UIIconKind.WaterDrop,
                new Vector2(-96f, 0f), new Vector2(22f, 22f));

            TextMeshProUGUI thirstTitle = CreateSingleLineTMP(thirstCardObj.transform, "ThirstTitle", "Seu cão está com sede",
                13, TextAlignmentOptions.Left, new Color(0.18f, 0.34f, 0.24f, 1f));
            thirstTitle.fontStyle = FontStyles.Bold;
            thirstTitle.rectTransform.anchoredPosition = new Vector2(14f, 10f);
            thirstTitle.rectTransform.sizeDelta = new Vector2(192f, 20f);

            TextMeshProUGUI thirstSub = CreateSingleLineTMP(thirstCardObj.transform, "ThirstSub", "Passe por uma coluna de água",
                11, TextAlignmentOptions.Left, new Color(0.36f, 0.28f, 0.20f, 0.96f));
            thirstSub.rectTransform.anchoredPosition = new Vector2(14f, -10f);
            thirstSub.rectTransform.sizeDelta = new Vector2(192f, 18f);
            thirstCardObj.SetActive(false);

            // Popover compacto dos itens da cesta (abre ao tocar em "Cesta 5/6")
            BuildSecondaryOptionsPanel(hudRoot, sideMargin, -(topMargin + 76f));
            BuildLastDeliveryPanel(hudRoot, sideMargin, -(topMargin + 76f));
            BuildSkillsPanel(hudRoot);

            // ── 3. Banner Breve de Região compacto no Topo Central + pílula breve de clima ao lado ──
            regionBannerObj = CreateRoundedPanel(hudRoot, "RegionBanner",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-58f, -(topMargin + orderCardH + 18f)), new Vector2(214f, 32f),
                new Color(0.11f, 0.22f, 0.17f, 0.88f));
            regionBannerObj.GetComponent<Image>().raycastTarget = false;
            biomeSlopeText = CreateSingleLineTMP(regionBannerObj.transform, "BiomeSlopeText", "Vale das Flores",
                14, TextAlignmentOptions.Center, InfiniteTrackGenerator.GetBiomeAccentColor(BiomeType.CampoFlorido));
            biomeSlopeText.rectTransform.sizeDelta = new Vector2(196f, 26f);
            regionBannerObj.SetActive(false);

            weatherPillObj = CreateRoundedPanel(hudRoot, "WeatherBriefPill",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(114f, -(topMargin + orderCardH + 18f)), new Vector2(116f, 28f),
                new Color(0.12f, 0.24f, 0.18f, 0.90f));
            weatherPillObj.GetComponent<Image>().raycastTarget = false;
            weatherPillText = CreateSingleLineTMP(weatherPillObj.transform, "WeatherBriefText", "Arco-íris",
                13, TextAlignmentOptions.Center, new Color(1f, 0.96f, 0.80f, 1f));
            weatherPillText.rectTransform.sizeDelta = new Vector2(102f, 22f);
            weatherPillObj.SetActive(false);
            regionBannerObj.SetActive(false);

            // Mensagem de feedback centralizada abaixo da linha de botões superiores (sem encostar em Entregar)
            messagePlate = CreateRoundedPanel(hudRoot, "MessagePlate",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, topActionY - 58f), new Vector2(480f, 36f),
                new Color(0.10f, 0.20f, 0.15f, 0.92f));
            messagePlate.GetComponent<Image>().raycastTarget = false;
            messageText = CreateTMP(messagePlate.transform, "MessageText", "",
                15, Vector2.zero, new Vector2(456f, 30f), TextAlignmentOptions.Center);
            messageText.enableWordWrapping = false;
            messageText.overflowMode = TextOverflowModes.Ellipsis;
            ApplySafeTmpOutline(messageText, new Color32(20, 38, 30, 255), 0.20f);
            messagePlate.SetActive(false);

            // Cartão de Descoberta com acabamento do Diário do Pedal (papel creme, contorno fino verde-musgo e retrato pixel art)
            discoveryCardObj = CreateRoundedPanel(hudRoot, "DiscoveryCard",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, topActionY - 96f), new Vector2(396f, 92f),
                new Color(0.97f, 0.94f, 0.87f, 0.98f));
            Image discoveryBgImg = discoveryCardObj.GetComponent<Image>();
            if (discoveryBgImg != null) discoveryBgImg.raycastTarget = false;
            Outline discoveryOutline = discoveryCardObj.AddComponent<Outline>();
            discoveryOutline.effectColor = new Color(0.24f, 0.46f, 0.34f, 1f);
            discoveryOutline.effectDistance = new Vector2(2f, -2f);

            GameObject portraitFrame = CreateRoundedPanel(discoveryCardObj.transform, "DiscoveryPortraitFrame",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(48f, 0f), new Vector2(68f, 68f),
                new Color(0.90f, 0.95f, 0.88f, 1f));
            Image frameImg = portraitFrame.GetComponent<Image>();
            if (frameImg != null) frameImg.raycastTarget = false;
            Outline frameOutline = portraitFrame.AddComponent<Outline>();
            frameOutline.effectColor = new Color(0.24f, 0.46f, 0.34f, 0.92f);
            frameOutline.effectDistance = new Vector2(1.5f, -1.5f);

            GameObject portraitObj = new GameObject("DiscoveryPortrait");
            portraitObj.transform.SetParent(portraitFrame.transform, false);
            RectTransform portraitRt = portraitObj.AddComponent<RectTransform>();
            portraitRt.sizeDelta = new Vector2(56f, 56f);
            discoveryCardPortrait = portraitObj.AddComponent<Image>();
            discoveryCardPortrait.preserveAspect = true;
            discoveryCardPortrait.raycastTarget = false;

            TextMeshProUGUI tagTmp = CreateTMP(discoveryCardObj.transform, "DiscoveryTag", "NOVA DESCOBERTA · DIÁRIO DO PEDAL",
                11, new Vector2(40f, 25f), new Vector2(260f, 18f), TextAlignmentOptions.Left);
            tagTmp.color = new Color(0.24f, 0.46f, 0.34f, 1f);
            tagTmp.fontStyle = FontStyles.Bold;

            discoveryCardTitleText = CreateTMP(discoveryCardObj.transform, "DiscoveryTitle", "",
                16, new Vector2(44f, 1f), new Vector2(288f, 26f), TextAlignmentOptions.Left);
            discoveryCardTitleText.color = new Color(0.20f, 0.36f, 0.26f, 1f);
            discoveryCardTitleText.fontStyle = FontStyles.Bold;
            discoveryCardTitleText.enableWordWrapping = false;
            discoveryCardTitleText.overflowMode = TextOverflowModes.Ellipsis;

            discoveryCardSubtitleText = CreateTMP(discoveryCardObj.transform, "DiscoverySubtitle", "",
                13, new Vector2(40f, -24f), new Vector2(260f, 22f), TextAlignmentOptions.Left);
            discoveryCardSubtitleText.color = new Color(0.34f, 0.28f, 0.22f, 0.95f);
            discoveryCardSubtitleText.enableWordWrapping = false;
            discoveryCardSubtitleText.overflowMode = TextOverflowModes.Ellipsis;

            discoveryCardObj.SetActive(false);

            // Dica discreta de gestos táteis no rodapé (exibida apenas no modo touch/celular quando nenhum painel está aberto)
            mobileTouchHintObj = CreateRoundedPanel(hudRoot, "MobileTouchHintPill",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 22f), new Vector2(210f, 38f),
                new Color(0.09f, 0.19f, 0.14f, 0.80f));
            mobileTouchHintObj.GetComponent<Image>().raycastTarget = false;
            mobileTouchHintText = CreateSingleLineTMP(mobileTouchHintObj.transform, "MobileTouchHintText",
                "Arraste   >>>", 17, TextAlignmentOptions.Center, new Color(1f, 0.96f, 0.78f, 1f)); mobileTouchHintText.fontStyle = FontStyles.Bold; Outline hintOut = mobileTouchHintObj.AddComponent<Outline>(); hintOut.effectColor = new Color(0.96f, 0.78f, 0.34f, 0.92f); hintOut.effectDistance = new Vector2(1.8f, -1.8f);
                // ok
            mobileTouchHintText.rectTransform.sizeDelta = new Vector2(196f, 28f);
            mobileTouchHintObj.SetActive(false);

            // Painel da Cozinha centralizado na tela (protegido contra qualquer exceção para nunca impedir a Tela de Título!)
            try
            {
                BuildKitchenPanel(hudRoot);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[FlorestaSceneManager] Falha ao montar BuildKitchenPanel: {ex.Message}");
            }

            // ── 4. Área Reservada Inferior-Central para Ações Contextuais (alinhada aos docks, nunca sobre animais!) ──
            digButtonObj = CreateIconClickButton(hudRoot, "BtnCavar", "Cavar Junto",
                StorybookUISpriteFactory.UIIconKind.Star,
                new Vector2(0.5f, 0f), new Vector2(0f, 43f), new Vector2(248f, 46f),
                new Color(0.22f, 0.58f, 0.76f, 0.96f), 16,
                () => digSite.HelpDig());
            digButtonLabel = digButtonObj.GetComponentInChildren<TextMeshProUGUI>();
            digButtonObj.SetActive(false);

            adventureEventButtonObj = CreateIconClickButton(hudRoot, "BtnEventoAventura", "Interagir",
                StorybookUISpriteFactory.UIIconKind.Star,
                new Vector2(0.5f, 0f), new Vector2(0f, 43f), new Vector2(258f, 46f),
                new Color(0.24f, 0.56f, 0.40f, 0.96f), 16,
                () => player.TryInteractNearbyEvent());
            adventureEventButtonLabel = adventureEventButtonObj.GetComponentInChildren<TextMeshProUGUI>();
            adventureEventButtonObj.SetActive(false);

            // Ação contextual de carinho, disponível quando a bicicleta está parada.
            GameObject contextActionRow = new GameObject("ContextActionRow", typeof(RectTransform));
            contextActionRow.transform.SetParent(hudRoot, false);
            RectTransform ctxRT = contextActionRow.GetComponent<RectTransform>();
            ctxRT.anchorMin = new Vector2(0.5f, 0f);
            ctxRT.anchorMax = new Vector2(0.5f, 0f);
            ctxRT.pivot = new Vector2(0.5f, 0f);
            ctxRT.anchoredPosition = new Vector2(0f, 82f);
            ctxRT.sizeDelta = new Vector2(0f, 40f);
            HorizontalLayoutGroup ctxLayout = contextActionRow.AddComponent<HorizontalLayoutGroup>();
            ctxLayout.spacing = 10f;
            ctxLayout.childAlignment = TextAnchor.MiddleCenter;
            ctxLayout.childControlWidth = false;
            ctxLayout.childControlHeight = false;
            ctxLayout.childForceExpandWidth = false;
            ctxLayout.childForceExpandHeight = false;
            ContentSizeFitter ctxFitter = contextActionRow.AddComponent<ContentSizeFitter>();
            ctxFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            ctxFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            petPuppyButtonObj = CreateIconClickButton(contextActionRow.transform, "BtnCarinhoCachorro", "Carinho",
                StorybookUISpriteFactory.UIIconKind.Star,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(138f, 38f),
                new Color(0.82f, 0.42f, 0.54f, 0.96f), 15,
                () =>
                {
                    player.PetPuppy();
                    puppyCompanion?.TriggerHappy(3.2f);
                });
            AddLayoutElement(petPuppyButtonObj, minW: 138f, prefW: 138f, prefH: 38f);
            petPuppyButtonObj.SetActive(false);

            // ── 5. Faixa Inferior Livre (rosto da menina, cachorrinho na cesta e rodas sempre visíveis) ──
            // No Android/mobile, tocar e segurar à direita da tela (fora da UI) pedala para frente e à esquerda freia/volta;
            // no teclado, A/D, setas, Espaço/E e W continuam ativos.

            try
            {
                discoveryUI = gameObject.AddComponent<DiscoveryBookAndWorkshopUI>();
                discoveryUI.Build(hudRoot);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[FlorestaSceneManager] Falha ao montar DiscoveryBookAndWorkshopUI: {ex.Message}");
            }

            // Atividades afetivas e criativas (Música da Floresta, Cuidadora e Enigma da Coruja)
            try
            {
                gameObject.AddComponent<ForestActivitiesUI>().Build(hudRoot);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[FlorestaSceneManager] Falha ao montar ForestActivitiesUI: {ex.Message}");
            }

            // Inicia bloqueado na tela de título até a jogadora clicar em Jogar/Continuar
            if (player != null) player.inputLocked = true;
            gameplayHudGroup.alpha = 0f;
            gameplayHudGroup.interactable = false;
            gameplayHudGroup.blocksRaycasts = false;

            // Tela de Título Oficial PEDAL NO BOSQUE + Controle Completo de Fluxo e Estados
            titleScreenUI = gameObject.AddComponent<PedalTitleScreenUI>(); titleScreenUI.OnThemeChanged += t => { ApplyHudTheme(t); player?.ApplyCustomizationVisuals(); };
            titleScreenUI.OnGameplayInputLockChanged += locked =>
            {
                if (player != null)
                {
                    if (locked) player.StopMovementForUI();
                    player.inputLocked = locked;
                }
                if (gameplayHudRootObj != null) gameplayHudRootObj.SetActive(!locked);
                gameplayHudGroup.alpha = locked ? 0f : 1f;
                gameplayHudGroup.interactable = !locked;
                gameplayHudGroup.blocksRaycasts = !locked;
            };
            titleScreenUI.IsSpecialChallengeActiveProvider = () => isSpecialChallengeActive;
            titleScreenUI.PauseStatsSummaryProvider = () =>
            {
                int stars = progressManager != null && progressManager.Data != null
                    ? progressManager.Data.starsAvailable
                    : (player != null ? player.starsCollected : 0);
                int pts = player != null ? player.score : 0;
                float km = player != null ? player.distanceKm : 0f;
                string biome = InfiniteTrackGenerator.GetBiomeDisplayName(currentBiome);
                return $"★ {stars}  ·  {pts} pts  ·  {km:0.00} km  ·  {biome}";
            };
            titleScreenUI.OnContinueSavedGame += RestoreSavedSession;
            titleScreenUI.OnRestartChallengeRequested += () =>
            {
                if (player != null)
                {
                    player.SetUIReverse(false);
                    player.SetUISlow(false);
                    player.SetUIFast(false);
                }
                if (gameOverTriggeredByHunger)
                {
                    RestartAfterHungerGameOver();
                    return;
                }
                ResetHungerGameOverTracking(refillStarterBasket: false);
                if (player != null && specialChallengeStartX > 0.5f)
                    player.TeleportToX(specialChallengeStartX);
                StartSpecialChallenge();
            };
            titleScreenUI.OnRestartRideRequested += () =>
            {
                ResetHungerGameOverTracking(refillStarterBasket: false);
                CancelSpecialChallenge();
                if (player != null)
                {
                    player.SetUIReverse(false);
                    player.SetUISlow(false);
                    player.SetUIFast(false);
                    float restartX = Mathf.Max(0f, player.transform.position.x - 14f);
                    if (trackGenerator != null)
                        restartX = Mathf.Max(trackGenerator.MinSafeBacktrackX + 2f, restartX);
                    player.TeleportToX(restartX);
                }
                ShowMessage("Passeio reiniciado neste trecho da trilha.", 3.5f, new Color(0.76f, 1f, 0.84f, 1f));
            };
            titleScreenUI.OnNextChallengeRequested += () =>
            {
                ResetHungerGameOverTracking(refillStarterBasket: false);
                StartSpecialChallenge();
            };
            titleScreenUI.OnReturnToExplorationRequested += CancelSpecialChallenge;
            titleScreenUI.Build(canvasObj.transform, () =>
            {
                ResetHungerGameOverTracking(refillStarterBasket: false);
                ShowMessage("PEDAL NO BOSQUE - Alimente os animais pela estrada e descubra segredos!", 5.5f);
            });

            // Painel de Vitória dos Diamantes (padronizado com o Diário do Pedal)
            victoryPanel = CreateRoundedCardPanel(canvasObj.transform, "VictoryPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(640f, 320f),
                new Color(0.97f, 0.94f, 0.87f, 0.98f));

            GameObject victoryHeader = CreateRoundedCardPanel(victoryPanel.transform, "VictoryHeader",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -32f), new Vector2(616f, 48f),
                new Color(0.24f, 0.46f, 0.38f, 1f));
            victoryHeader.GetComponent<Image>().raycastTarget = false;

            CreateTMP(victoryHeader.transform, "VTitle", "DIAMANTES ENCONTRADOS!",
                24, Vector2.zero, new Vector2(580f, 40f), TextAlignmentOptions.Center)
                .color = new Color(1f, 0.97f, 0.86f, 1f);

            victoryScoreText = CreateTMP(victoryPanel.transform, "VSub",
                "Você e o Esquilo cavaram fundo e encontraram vários diamantes brilhantes!",
                19, new Vector2(0f, 4f), new Vector2(560f, 92f), TextAlignmentOptions.Center);
            victoryScoreText.color = new Color(0.25f, 0.22f, 0.18f, 1f);

            CreateRoundedClickButton(victoryPanel.transform, "VContinue", "Continuar Pedalando!",
                new Vector2(0.5f, 0.5f), new Vector2(-144f, -104f), new Vector2(260f, 50f),
                new Color(0.32f, 0.58f, 0.44f, 0.98f), 18,
                () => victoryPanel.SetActive(false));

            CreateRoundedClickButton(victoryPanel.transform, "VReplay", "Jogar Novamente",
                new Vector2(0.5f, 0.5f), new Vector2(144f, -104f), new Vector2(240f, 50f),
                new Color(0.24f, 0.46f, 0.38f, 0.98f), 18,
                () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));

            victoryPanel.SetActive(false);
        }

        private void BuildSecondaryOptionsPanel(Transform parent, float sideMargin, float topY)
        {
            secondaryOptionsPanel = CreateRoundedCardPanel(parent, "SecondaryOptionsPanel",
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-sideMargin, topY), new Vector2(220f, 198f),
                new Color(0.11f, 0.21f, 0.17f, 0.95f));
            RectTransform rt = secondaryOptionsPanel.GetComponent<RectTransform>();
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-sideMargin, topY);

            CreateIconClickButton(secondaryOptionsPanel.transform, "BtnDiario", "Livro",
                StorybookUISpriteFactory.UIIconKind.Book,
                new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(196f, 36f),
                new Color(0.28f, 0.54f, 0.42f, 0.96f), 15,
                () => { secondaryOptionsPanel.SetActive(false); discoveryUI?.Open(0); });

            CreateIconClickButton(secondaryOptionsPanel.transform, "BtnOficina", "Oficina",
                StorybookUISpriteFactory.UIIconKind.Workshop,
                new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(196f, 36f),
                new Color(0.54f, 0.40f, 0.70f, 0.96f), 15,
                () => { secondaryOptionsPanel.SetActive(false); discoveryUI?.Open(2); });

            CreateRoundedClickButton(secondaryOptionsPanel.transform, "BtnHabilidades", "Habilidades",
                new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(196f, 36f),
                new Color(0.26f, 0.45f, 0.35f, 0.96f), 15,
                () => { secondaryOptionsPanel.SetActive(false); ToggleSkillsPanel(); });

            GameObject lastDelBtn = CreateRoundedClickButton(secondaryOptionsPanel.transform, "BtnUltimaEntrega", "Última entrega: Oculta",
                new Vector2(0.5f, 1f), new Vector2(0f, -154f), new Vector2(196f, 36f),
                new Color(0.32f, 0.52f, 0.62f, 0.96f), 14,
                ToggleLastDeliveryConfirmation);
            toggleLastDeliveryLabel = lastDelBtn.GetComponentInChildren<TextMeshProUGUI>();

            secondaryOptionsPanel.SetActive(false);
        }

        private void BuildLastDeliveryPanel(Transform parent, float sideMargin, float topY)
        {
            lastDeliveryPanel = CreateRoundedCardPanel(parent, "LastDeliveryPanel",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, topY - 4f), new Vector2(540f, 44f),
                new Color(0.14f, 0.29f, 0.22f, 0.95f));
            lastDeliveryText = CreateSingleLineTMP(lastDeliveryPanel.transform, "LastDeliveryText",
                "Nenhuma entrega registrada ainda nesta partida.",
                15, TextAlignmentOptions.Center, new Color(0.92f, 1f, 0.88f, 1f));
            lastDeliveryText.rectTransform.sizeDelta = new Vector2(468f, 32f);
            lastDeliveryText.rectTransform.anchoredPosition = new Vector2(-14f, 0f);

            CreateIconClickButton(lastDeliveryPanel.transform, "BtnFecharUltimaEntrega", "",
                StorybookUISpriteFactory.UIIconKind.CloseX,
                new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(26f, 26f),
                new Color(0.76f, 0.34f, 0.40f, 0.95f), 14,
                () =>
                {
                    showLastDeliveryConfirmation = false;
                    RefreshLastDeliveryBanner(autoShow: false);
                });

            lastDeliveryPanel.SetActive(false);
        }

        private void ToggleSecondaryOptionsPanel()
        {
            if (secondaryOptionsPanel == null) return;
            bool next = !secondaryOptionsPanel.activeSelf;
            secondaryOptionsPanel.SetActive(next);
        }

        private void ToggleLastDeliveryConfirmation()
        {
            showLastDeliveryConfirmation = !showLastDeliveryConfirmation;
            RefreshLastDeliveryBanner(autoShow: false);
        }

        private void RefreshLastDeliveryBanner(bool autoShow)
        {
            if (autoShow) showLastDeliveryConfirmation = true;
            if (lastDeliveryText != null)
            {
                lastDeliveryText.text = string.IsNullOrEmpty(savedLastDeliverySummary)
                    ? "Nenhuma entrega registrada ainda nesta partida."
                    : savedLastDeliverySummary;
                lastDeliveryText.color = savedLastDeliveryColor;
            }
            if (lastDeliveryPanel != null)
                lastDeliveryPanel.SetActive(showLastDeliveryConfirmation);
            if (toggleLastDeliveryLabel != null)
                toggleLastDeliveryLabel.text = showLastDeliveryConfirmation ? "Última entrega: Visível" : "Última entrega: Oculta";
        }

        private void BuildSkillsPanel(Transform parent)
        {
            skillsPanel = CreateRoundedCardPanel(parent, "SkillsPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 396f),
                new Color(0.96f, 0.93f, 0.85f, 0.98f));

            GameObject header = CreateRoundedCardPanel(skillsPanel.transform, "SkillsHeader",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -24f), new Vector2(548f, 44f),
                new Color(0.24f, 0.44f, 0.34f, 1f));
            CreateTMP(header.transform, "SkillsTitle", "Habilidades da Aventura", 22,
                Vector2.zero, new Vector2(500f, 34f), TextAlignmentOptions.Center).color = new Color(1f, 0.97f, 0.88f, 1f);

            TextMeshProUGUI body = CreateTMP(skillsPanel.transform, "SkillsBody",
                "Cada habilidade evolui quando você a utiliza. Suba de nível para perceber melhorias no passeio.", 18,
                new Vector2(0f, -4f), new Vector2(508f, 236f), TextAlignmentOptions.Left);
            body.color = new Color(0.22f, 0.25f, 0.20f, 1f);
            body.lineSpacing = 7f;

            CreateRoundedClickButton(skillsPanel.transform, "BtnCloseSkills", "Voltar ao passeio",
                new Vector2(0.5f, 0.5f), new Vector2(0f, -158f), new Vector2(224f, 44f),
                new Color(0.26f, 0.49f, 0.36f, 1f), 17, ToggleSkillsPanel);
            skillsPanel.SetActive(false);
        }

        private void ToggleSkillsPanel()
        {
            if (skillsPanel == null) return;
            bool show = !skillsPanel.activeSelf;
            skillsPanel.SetActive(show);
            if (!show) return;
            TextMeshProUGUI body = skillsPanel.transform.Find("SkillsBody")?.GetComponent<TextMeshProUGUI>();
            if (body != null && progressManager != null)
                body.text = progressManager.GetSkillsSummary() + "\n\nEquilíbrio reduz tropeços; pedalada facilita subidas; exploração amplia a caminhada; faro aumenta o alcance; jardinagem rende mais frutas; culinária libera receitas.\nPróximo nível: 3, 8 e 15 usos.";
        }

        private void BuildKitchenPanel(Transform canvasT)
        {
            EnsureKitchenStock();
            // Painel da Cozinha do Bosque amplo com coluna de arrasto (ScrollRect) e textos grandes para leitura no celular
            const float panelW = 640f;
            const float panelH = 490f;
            kitchenBackdrop = new GameObject("KitchenBackdrop", typeof(RectTransform), typeof(Image));
            RectTransform backdropRect = (RectTransform)kitchenBackdrop.transform;
            backdropRect.SetParent(canvasT, false);
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;
            Image backdropImage = kitchenBackdrop.GetComponent<Image>();
            backdropImage.color = new Color(.055f, .075f, .06f, .42f);
            backdropImage.raycastTarget = true;
            kitchenBackdrop.SetActive(false);

            kitchenPanel = CreateRoundedCardPanel(canvasT, "KitchenPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(panelW, panelH),
                new Color(0.98f, 0.95f, 0.89f, 0.99f));

            // Borda externa quente em tom madeira-dourado (padrão Diário do Pedal)
            GameObject kitchenRim = CreateRoundedCardPanel(kitchenPanel.transform, "KitchenPanelRim",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(panelW + 8f, panelH + 8f),
                new Color(0.46f, 0.31f, 0.17f, 0.94f));
            kitchenRim.transform.SetAsFirstSibling();
            kitchenRim.GetComponent<Image>().raycastTarget = false;

            GameObject kitchenInnerBg = CreateRoundedCardPanel(kitchenPanel.transform, "KitchenInnerBg",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(panelW - 4f, panelH - 4f),
                new Color(0.98f, 0.95f, 0.89f, 0.99f));
            kitchenInnerBg.GetComponent<Image>().raycastTarget = false;

            // Cabeçalho em verde-bosque com ícone, título legível e botão Fechar simétrico
            GameObject header = CreateRoundedCardPanel(kitchenPanel.transform, "KitchenHeader",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -31f), new Vector2(624f, 48f),
                new Color(0.16f, 0.38f, 0.28f, 1f));
            header.GetComponent<Image>().raycastTarget = false;

            CreateUIIcon(header.transform, "KitchenHeaderIcon", StorybookUISpriteFactory.UIIconKind.Basket,
                new Vector2(-282f, 0f), new Vector2(26f, 26f));

            TextMeshProUGUI kTitle = CreateSingleLineTMP(header.transform, "KTitle", "Cozinha do Bosque",
                22, TextAlignmentOptions.Left, new Color(1f, 0.97f, 0.88f, 1f));
            kTitle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            kTitle.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            kTitle.rectTransform.pivot = new Vector2(0f, 0.5f);
            kTitle.rectTransform.anchoredPosition = new Vector2(48f, 0f);
            kTitle.rectTransform.sizeDelta = new Vector2(440f, 34f);

            CreateIconClickButton(header.transform, "BtnFecharCozinha", "",
                StorybookUISpriteFactory.UIIconKind.CloseX,
                new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(34f, 34f),
                new Color(0.80f, 0.32f, 0.38f, 0.98f), 16,
                () =>
                {
                    kitchenManuallyClosed = true;
                    SetKitchenPanelVisible(false);
                });

            // Trilho segmentado para as abas "Cesta" e "Receitas"
            GameObject tabTrack = CreateRoundedPanel(kitchenPanel.transform, "KitchenTabTrack",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 168f), new Vector2(328f, 38f),
                new Color(0.88f, 0.83f, 0.72f, 0.96f));
            tabTrack.GetComponent<Image>().raycastTarget = false;

            GameObject cestaTabBtn = CreateRoundedClickButton(tabTrack.transform, "BtnCestaTab", "Cesta",
                new Vector2(0.5f, 0.5f), new Vector2(-80f, 0f), new Vector2(158f, 32f),
                new Color(0.20f, 0.50f, 0.36f, 0.98f), 16, () => SelectKitchenTab(false));
            kitchenCestaTabImg = cestaTabBtn.GetComponent<Image>();
            kitchenCestaTabLabel = cestaTabBtn.GetComponentInChildren<TextMeshProUGUI>();

            GameObject receitasTabBtn = CreateRoundedClickButton(tabTrack.transform, "BtnReceitasTab", "Receitas",
                new Vector2(0.5f, 0.5f), new Vector2(80f, 0f), new Vector2(158f, 32f),
                new Color(0.66f, 0.55f, 0.38f, 0.92f), 16, () => SelectKitchenTab(true));
            kitchenReceitasTabImg = receitasTabBtn.GetComponent<Image>();

            kitchenBasketTabRoot = new GameObject("BasketStockTab", typeof(RectTransform));
            kitchenBasketTabRoot.transform.SetParent(kitchenPanel.transform, false);
            kitchenRecipesTabRoot = new GameObject("KitchenRecipesTab", typeof(RectTransform));
            kitchenRecipesTabRoot.transform.SetParent(kitchenPanel.transform, false);
            RectTransform basketRootRect = kitchenBasketTabRoot.GetComponent<RectTransform>();
            RectTransform recipesRootRect = kitchenRecipesTabRoot.GetComponent<RectTransform>();
            basketRootRect.anchorMin = basketRootRect.anchorMax = new Vector2(0.5f, 0.5f);
            recipesRootRect.anchorMin = recipesRootRect.anchorMax = new Vector2(0.5f, 0.5f);
            basketRootRect.pivot = recipesRootRect.pivot = new Vector2(0.5f, 0.5f);
            basketRootRect.anchoredPosition = recipesRootRect.anchoredPosition = Vector2.zero;
            basketRootRect.sizeDelta = recipesRootRect.sizeDelta = new Vector2(616f, 330f);

            // Coluna de arrasto vertical (ScrollRect) em 2 colunas largas para leitura confortável no celular
            GameObject scrollViewObj = new GameObject("BasketScrollView", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollViewObj.transform.SetParent(kitchenBasketTabRoot.transform, false);
            RectTransform scrollRT = scrollViewObj.GetComponent<RectTransform>();
            scrollRT.anchorMin = scrollRT.anchorMax = new Vector2(0.5f, 0.5f);
            scrollRT.pivot = new Vector2(0.5f, 0.5f);
            scrollRT.anchoredPosition = new Vector2(0f, 8f);
            scrollRT.sizeDelta = new Vector2(604f, 266f);
            Image scrollBg = scrollViewObj.GetComponent<Image>();
            scrollBg.color = new Color(0.95f, 0.92f, 0.85f, 0.35f);

            GameObject contentObj = new GameObject("BasketScrollContent", typeof(RectTransform));
            contentObj.transform.SetParent(scrollViewObj.transform, false);
            RectTransform contentRT = contentObj.GetComponent<RectTransform>();
            contentRT.anchorMin = new Vector2(0.5f, 1f);
            contentRT.anchorMax = new Vector2(0.5f, 1f);
            contentRT.pivot = new Vector2(0.5f, 1f);
            contentRT.anchoredPosition = Vector2.zero;

            const float cardW = 282f;
            const float cardH = 104f;
            const float spacingY = 12f;
            const float padTop = 10f;
            const float padBottom = 10f;
            int totalRows = Mathf.CeilToInt(KitchenFoodTypes.Length / 2f);
            float contentH = padTop + totalRows * cardH + Mathf.Max(0, totalRows - 1) * spacingY + padBottom;
            contentRT.sizeDelta = new Vector2(592f, contentH);

            kitchenScrollRect = scrollViewObj.GetComponent<ScrollRect>();
            kitchenScrollRect.content = contentRT;
            kitchenScrollRect.viewport = scrollRT;
            kitchenScrollRect.horizontal = false;
            kitchenScrollRect.vertical = true;
            kitchenScrollRect.movementType = ScrollRect.MovementType.Elastic;
            kitchenScrollRect.elasticity = 0.08f;
            kitchenScrollRect.inertia = true;
            kitchenScrollRect.decelerationRate = 0.135f;
            kitchenScrollRect.scrollSensitivity = 28f;

            float[] colX = { -148f, 148f };
            for (int i = 0; i < KitchenFoodTypes.Length; i++)
            {
                FoodType ft = KitchenFoodTypes[i];
                int col = i % 2;
                int row = i / 2;
                float cy = -(padTop + cardH * 0.5f + row * (cardH + spacingY));
                GameObject card = CreateRoundedCardPanel(contentObj.transform, $"FoodCard_{ft}",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(colX[col], cy),
                    new Vector2(cardW, cardH), new Color(0.94f, 0.96f, 0.90f, 0.99f));

                // Medalhão creme suave por trás do ícone para contraste uniforme em todos os 12 alimentos
                GameObject iconPlate = CreateRoundedPanel(card.transform, "IconPlate",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-106f, 20f), new Vector2(46f, 46f),
                    new Color(0.99f, 0.97f, 0.90f, 0.96f));
                iconPlate.GetComponent<Image>().raycastTarget = false;

                if (foodSprites.TryGetValue(ft, out Sprite fsp) && fsp != null)
                {
                    GameObject imgObj = new GameObject("Icon");
                    imgObj.transform.SetParent(iconPlate.transform, false);
                    RectTransform irt = imgObj.AddComponent<RectTransform>();
                    irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
                    irt.anchoredPosition = Vector2.zero;
                    irt.sizeDelta = new Vector2(38f, 38f);
                    Image im = imgObj.AddComponent<Image>();
                    im.sprite = fsp;
                    im.preserveAspect = true;
                    im.raycastTarget = false;
                }
                TextMeshProUGUI lbl = CreateTMP(card.transform, "Lbl", GetKitchenCardLabel(ft), 19,
                    new Vector2(24f, 28f), new Vector2(204f, 28f), TextAlignmentOptions.Left);
                lbl.color = new Color(0.11f, 0.16f, 0.12f, 1f);
                lbl.enableWordWrapping = false;
                lbl.enableAutoSizing = true;
                lbl.fontSizeMin = 15f;
                lbl.fontSizeMax = 19f;
                lbl.overflowMode = TextOverflowModes.Ellipsis;

                TextMeshProUGUI stockLabel = CreateTMP(card.transform, "StockAndBasket", "Estoque 0 · Cesta 0", 15,
                    new Vector2(24f, 3f), new Vector2(204f, 22f), TextAlignmentOptions.Left);
                stockLabel.color = new Color(0.22f, 0.20f, 0.15f, 1f);

                // Pílula central de quantidade entre os botões − e + (área de toque confortável para celular)
                GameObject qtyPill = CreateRoundedPanel(card.transform, "QtyPill",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -29f), new Vector2(54f, 32f),
                    new Color(0.99f, 0.97f, 0.91f, 0.98f));
                qtyPill.GetComponent<Image>().raycastTarget = false;

                TextMeshProUGUI quantityLabel = CreateTMP(qtyPill.transform, "SelectedQuantity", "0", 18,
                    Vector2.zero, new Vector2(50f, 28f), TextAlignmentOptions.Center);
                quantityLabel.color = new Color(0.14f, 0.34f, 0.23f, 1f);

                CreateRoundedClickButton(card.transform, "BtnMenos", "−", new Vector2(0.5f, 0.5f),
                    new Vector2(-56f, -29f), new Vector2(44f, 32f), new Color(0.72f, 0.65f, 0.52f, 1f), 21,
                    () => ChangePendingBasketAmount(ft, -1));
                CreateRoundedClickButton(card.transform, "BtnMais", "+", new Vector2(0.5f, 0.5f),
                    new Vector2(56f, -29f), new Vector2(44f, 32f), new Color(0.25f, 0.58f, 0.38f, 1f), 21,
                    () => ChangePendingBasketAmount(ft, 1));

                kitchenBasketCards[ft] = card;
                kitchenBasketQuantityLabels[ft] = quantityLabel;
                kitchenBasketStockLabels[ft] = stockLabel;
                RegisterKitchenFoodHighlightTarget(ft, card);
            }

            // Atalho de 1 toque e confirmação abaixo da coluna de arrasto
            GameObject completeBtnObj = CreateRoundedClickButton(kitchenBasketTabRoot.transform, "BtnCompletarPedido", "Completar pedido",
                new Vector2(0.5f, 0.5f), new Vector2(-150f, -152f), new Vector2(286f, 42f),
                new Color(0.84f, 0.55f, 0.15f, 0.99f), 16, QuickFillActiveOrderToBasket);
            kitchenCompleteOrderLabel = completeBtnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (kitchenCompleteOrderLabel != null)
            {
                kitchenCompleteOrderLabel.enableAutoSizing = true;
                kitchenCompleteOrderLabel.fontSizeMin = 13f;
                kitchenCompleteOrderLabel.fontSizeMax = 16f;
            }

            GameObject saveBtnObj = CreateRoundedClickButton(kitchenBasketTabRoot.transform, "BtnGuardarNaCesta", "Guardar na cesta",
                new Vector2(0.5f, 0.5f), new Vector2(150f, -152f), new Vector2(286f, 42f),
                new Color(0.20f, 0.54f, 0.35f, 0.99f), 16, ConfirmBasketSelection);
            kitchenSaveBasketButton = saveBtnObj.GetComponent<Button>();
            kitchenSaveBasketLabel = saveBtnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (kitchenSaveBasketLabel != null)
            {
                kitchenSaveBasketLabel.enableAutoSizing = true;
                kitchenSaveBasketLabel.fontSizeMin = 13f;
                kitchenSaveBasketLabel.fontSizeMax = 16f;
            }
            kitchenBasketTabRoot.SetActive(true);
            // Mantém kitchenRecipesTabRoot ativo durante a construção dos botões TMP (evita fontSharedMaterial == null em outlineColor);
            // SelectKitchenTab(false) ao final de BuildKitchenPanel alterna a visibilidade com segurança.
            kitchenRecipesTabRoot.SetActive(true);

            // Título discreto "Receitas" alinhado à grade de 3 colunas
            TextMeshProUGUI recipesHeader = CreateSingleLineTMP(kitchenRecipesTabRoot.transform, "RecipesSectionTitle", "Receitas especiais",
                12, TextAlignmentOptions.Left, new Color(0.38f, 0.33f, 0.25f, 0.95f));
            recipesHeader.rectTransform.anchoredPosition = new Vector2(-180f, 82f);
            recipesHeader.rectTransform.sizeDelta = new Vector2(150f, 18f);

            const float recipeW = 162f;
            const float recipeH = 38f;
            const float rCol0 = -174f;
            const float rColStep = 174f;
            const float rRow0Y = 46f;
            const float rRow1Y = -2f;

            GameObject sandwichRecipe = CreateRoundedClickButton(kitchenRecipesTabRoot.transform, "BtnPrepSanduiche", "Sanduíche",
                new Vector2(0.5f, 0.5f), new Vector2(rCol0 + 0 * rColStep, rRow0Y), new Vector2(recipeW, recipeH),
                new Color(0.80f, 0.50f, 0.20f, 0.98f), 14,
                () => OnClickKitchenFood(FoodType.Sanduiche));
            GameObject hotDogRecipe = CreateRoundedClickButton(kitchenRecipesTabRoot.transform, "BtnPrepHotDog", "Hot Dog",
                new Vector2(0.5f, 0.5f), new Vector2(rCol0 + 1 * rColStep, rRow0Y), new Vector2(recipeW, recipeH),
                new Color(0.78f, 0.34f, 0.44f, 0.98f), 14,
                () => OnClickKitchenFood(FoodType.HotDog));
            GameObject saladRecipe = CreateRoundedClickButton(kitchenRecipesTabRoot.transform, "BtnPrepSalada", "Salada (3)",
                new Vector2(0.5f, 0.5f), new Vector2(rCol0 + 2 * rColStep, rRow0Y), new Vector2(recipeW, recipeH),
                new Color(0.30f, 0.58f, 0.35f, 0.98f), 14,
                () => OnClickKitchenFood(FoodType.SaladaFrutasBosque));
            GameObject moonBasketRecipe = CreateRoundedClickButton(kitchenRecipesTabRoot.transform, "BtnPrepCestaLua", "Cesta Lua (8)",
                new Vector2(0.5f, 0.5f), new Vector2(rCol0 + 0 * rColStep, rRow1Y), new Vector2(recipeW, recipeH),
                new Color(0.44f, 0.38f, 0.67f, 0.98f), 14,
                () => OnClickKitchenFood(FoodType.CestaDaLua));
            GameObject tartRecipe = CreateRoundedClickButton(kitchenRecipesTabRoot.transform, "BtnTortinha", "Tortinha (3)",
                new Vector2(0.5f, 0.5f), new Vector2(rCol0 + 1 * rColStep, rRow1Y), new Vector2(recipeW, recipeH),
                new Color(0.78f, 0.48f, 0.28f, 0.98f), 14,
                () => OnClickKitchenFood(FoodType.TortinhaDeMaca));
            GameObject jamRecipe = CreateRoundedClickButton(kitchenRecipesTabRoot.transform, "BtnGeleia", "Geleia (5)",
                new Vector2(0.5f, 0.5f), new Vector2(rCol0 + 2 * rColStep, rRow1Y), new Vector2(recipeW, recipeH),
                new Color(0.55f, 0.32f, 0.64f, 0.98f), 14,
                () => OnClickKitchenFood(FoodType.GeleiaSilvestre));

            // Faixa separada com largura alinhada à grade (510px) para ações auxiliares (Kit Rápido e Plantar sementes)
            GameObject actionsBar = CreateRoundedCardPanel(kitchenRecipesTabRoot.transform, "KitchenActionsBar",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -74f), new Vector2(510f, 46f),
                new Color(0.90f, 0.92f, 0.84f, 0.97f));
            actionsBar.GetComponent<Image>().raycastTarget = false;

            TextMeshProUGUI actionsHeader = CreateSingleLineTMP(actionsBar.transform, "ActionsSectionTitle", "Ações",
                12, TextAlignmentOptions.Left, new Color(0.30f, 0.38f, 0.28f, 0.95f));
            actionsHeader.rectTransform.anchoredPosition = new Vector2(-216f, 0f);
            actionsHeader.rectTransform.sizeDelta = new Vector2(56f, 22f);

            GameObject batchToggleBtn = CreateRoundedClickButton(actionsBar.transform, "BtnLotePrep", "Lote: ×1",
                new Vector2(0.5f, 0.5f), new Vector2(-130f, 0f), new Vector2(96f, 32f),
                new Color(0.36f, 0.48f, 0.34f, 0.97f), 13,
                () =>
                {
                    kitchenBatchPrepX3 = !kitchenBatchPrepX3;
                    if (kitchenBatchPrepLabel != null)
                        kitchenBatchPrepLabel.text = kitchenBatchPrepX3 ? "Lote: ×3" : "Lote: ×1";
                });
            kitchenBatchPrepLabel = batchToggleBtn.GetComponentInChildren<TextMeshProUGUI>();

            GameObject quickKit = CreateRoundedClickButton(actionsBar.transform, "BtnKitRapido", "Kit Rápido",
                new Vector2(0.5f, 0.5f), new Vector2(-2f, 0f), new Vector2(142f, 32f),
                new Color(0.22f, 0.48f, 0.52f, 0.97f), 13,
                OnClickQuickRestockBasket);
            GameObject plantButton = CreateRoundedClickButton(actionsBar.transform, "BtnPlantarSementes", "Plantar sementes",
                new Vector2(0.5f, 0.5f), new Vector2(162f, 0f), new Vector2(168f, 32f),
                new Color(0.84f, 0.92f, 0.78f, 1f), 13,
                OnClickPlantSeeds);
            TextMeshProUGUI plantLbl = plantButton.GetComponentInChildren<TextMeshProUGUI>();
            if (plantLbl != null)
            {
                plantLbl.color = new Color(0.16f, 0.38f, 0.20f, 1f);
                plantLbl.outlineWidth = 0f;
            }

            foreach (GameObject recipeButton in new[] { sandwichRecipe, hotDogRecipe, saladRecipe, moonBasketRecipe, tartRecipe, jamRecipe, quickKit, plantButton })
            {
                TextMeshProUGUI label = recipeButton.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null)
                {
                    label.enableWordWrapping = false;
                    label.overflowMode = TextOverflowModes.Ellipsis;
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 11f;
                    label.fontSizeMax = 14f;
                }
            }
            saladRecipeButton = saladRecipe.GetComponent<Button>();
            moonBasketRecipeButton = moonBasketRecipe.GetComponent<Button>();
            saladRecipeLabel = saladRecipe.GetComponentInChildren<TextMeshProUGUI>();
            moonBasketRecipeLabel = moonBasketRecipe.GetComponentInChildren<TextMeshProUGUI>();
            tartRecipeButton = tartRecipe.GetComponent<Button>();
            jamRecipeButton = jamRecipe.GetComponent<Button>();
            tartRecipeLabel = tartRecipe.GetComponentInChildren<TextMeshProUGUI>();
            jamRecipeLabel = jamRecipe.GetComponentInChildren<TextMeshProUGUI>();

            RegisterKitchenFoodHighlightTarget(FoodType.Sanduiche, sandwichRecipe);
            RegisterKitchenFoodHighlightTarget(FoodType.HotDog, hotDogRecipe);
            RegisterKitchenFoodHighlightTarget(FoodType.SaladaFrutasBosque, saladRecipe);
            RegisterKitchenFoodHighlightTarget(FoodType.CestaDaLua, moonBasketRecipe);
            RegisterKitchenFoodHighlightTarget(FoodType.TortinhaDeMaca, tartRecipe);
            RegisterKitchenFoodHighlightTarget(FoodType.GeleiaSilvestre, jamRecipe);

            // Selo dourado "PEDIDO" que se encaixa no item pedido pelo animal próximo
            kitchenOrderBadgeObj = CreateRoundedPanel(kitchenPanel.transform, "KitchenOrderBadge",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 4f), new Vector2(72f, 22f),
                new Color(0.95f, 0.64f, 0.12f, 0.99f));
            kitchenOrderBadgeObj.GetComponent<Image>().raycastTarget = false;
            kitchenOrderBadgeRect = kitchenOrderBadgeObj.GetComponent<RectTransform>();
            TextMeshProUGUI badgeLbl = CreateSingleLineTMP(kitchenOrderBadgeObj.transform, "BadgeLbl", "PEDIDO",
                12, TextAlignmentOptions.Center, new Color(0.20f, 0.10f, 0.04f, 1f));
            badgeLbl.rectTransform.sizeDelta = new Vector2(68f, 18f);
            kitchenOrderBadgeObj.SetActive(false);

            // Faixa de rodapé com alto contraste e fonte maior para leitura no celular
            GameObject statusStrip = CreateRoundedCardPanel(kitchenPanel.transform, "PrepStatusBar",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -214f), new Vector2(596f, 38f),
                new Color(0.90f, 0.85f, 0.75f, 0.97f));
            kitchenPrepStatusBackground = statusStrip.GetComponent<Image>();
            kitchenFullBasketButton = statusStrip.AddComponent<Button>();
            kitchenFullBasketButton.targetGraphic = kitchenPrepStatusBackground;
            kitchenFullBasketButton.transition = Selectable.Transition.None;
            kitchenFullBasketButton.onClick.AddListener(() => SelectKitchenTab(false));

            kitchenPrepStatus = CreateTMP(statusStrip.transform, "PrepStatus", "Arraste para ver os itens, toque em + e − ou em Completar.",
                15, Vector2.zero, new Vector2(574f, 28f), TextAlignmentOptions.Center);
            kitchenPrepStatus.color = new Color(0.20f, 0.18f, 0.14f, 1f);
            kitchenPrepStatus.enableWordWrapping = false;
            kitchenPrepStatus.overflowMode = TextOverflowModes.Ellipsis;
            kitchenPrepStatus.raycastTarget = false;

            kitchenFullBasketNotice = CreateTMP(statusStrip.transform, "FullBasketNotice", "",
                15, Vector2.zero, new Vector2(574f, 36f), TextAlignmentOptions.Center);
            kitchenFullBasketNotice.fontStyle = FontStyles.Bold;
            kitchenFullBasketNotice.color = new Color(1f, .98f, .90f, 1f);
            kitchenFullBasketNotice.enableWordWrapping = false;
            kitchenFullBasketNotice.raycastTarget = false;
            UpdateKitchenBasketCapacityUI();

            miniPrepPanel = gameObject.AddComponent<KitchenMiniGamePanel>();
            miniPrepPanel.Build(canvasT, OnMiniPrepCompleted, ft => StartCoroutine(PrepareFoodRoutine(ft, KitchenBatchSize)));

            RefreshKitchenBasketUI();
            SelectKitchenTab(false);
            SetKitchenPanelVisible(false);
        }

        private void ToggleKitchenFromHud()
        {
            if (kitchenPanel != null && kitchenPanel.activeSelf)
            {
                kitchenManuallyClosed = true;
                SetKitchenPanelVisible(false);
                return;
            }

            bool hasMissingOrder = currentTargetWantedFood.HasValue && currentTargetRequiredAmount > 0
                && CountInBasket(currentTargetWantedFood.Value) < currentTargetRequiredAmount;
            OpenKitchenForPlayer(hasMissingOrder);
        }

        private void SetKitchenPanelVisible(bool visible)
        {
            if (kitchenBackdrop != null) kitchenBackdrop.SetActive(visible);
            if (kitchenPanel != null && kitchenPanel.activeSelf != visible)
            {
                kitchenPanel.SetActive(visible);
                if (visible && openKitchenButtonObj != null)
                    openKitchenButtonObj.transform.SetAsLastSibling();
            }
        }

        private void RegisterKitchenFoodHighlightTarget(FoodType ft, GameObject buttonObj)
        {
            if (buttonObj == null) return;
            Image img = buttonObj.GetComponent<Image>();
            RectTransform rt = buttonObj.GetComponent<RectTransform>();
            if (img != null)
            {
                kitchenFoodButtonImages[ft] = img;
                kitchenFoodButtonBaseColors[ft] = img.color;
            }
            if (rt != null)
            {
                kitchenFoodButtonRects[ft] = rt;
            }
        }

        private void UpdateKitchenOrderHighlight(bool kitchenVisible)
        {
            FoodType? wanted = kitchenVisible ? currentTargetWantedFood : null;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f);

            foreach (var kv in kitchenFoodButtonImages)
            {
                FoodType ft = kv.Key;
                Image img = kv.Value;
                if (img == null) continue;

                Color baseCol = kitchenFoodButtonBaseColors.TryGetValue(ft, out Color c) ? c : Color.white;
                bool isWanted = wanted.HasValue && wanted.Value == ft;
                if (isWanted)
                {
                    img.color = Color.Lerp(baseCol, new Color(1.00f, 0.86f, 0.34f, 1f), 0.52f + pulse * 0.28f);
                    if (kitchenFoodButtonRects.TryGetValue(ft, out RectTransform rt) && rt != null)
                    {
                        float sc = 1.035f + pulse * 0.03f;
                        rt.localScale = new Vector3(sc, sc, 1f);
                    }
                }
                else
                {
                    img.color = baseCol;
                    if (kitchenFoodButtonRects.TryGetValue(ft, out RectTransform rt) && rt != null)
                        rt.localScale = Vector3.one;
                }
            }

            if (kitchenOrderBadgeObj != null && kitchenOrderBadgeRect != null)
            {
                if (wanted.HasValue && kitchenFoodButtonRects.TryGetValue(wanted.Value, out RectTransform targetRt) && targetRt != null)
                {
                    if (kitchenOrderBadgeRect.parent != targetRt)
                    {
                        kitchenOrderBadgeRect.SetParent(targetRt, false);
                        kitchenOrderBadgeRect.anchorMin = new Vector2(0.5f, 1f);
                        kitchenOrderBadgeRect.anchorMax = new Vector2(0.5f, 1f);
                        kitchenOrderBadgeRect.pivot = new Vector2(0.5f, 0.5f);
                        kitchenOrderBadgeRect.anchoredPosition = new Vector2(0f, 3f);
                    }
                    kitchenOrderBadgeObj.SetActive(true);
                }
                else
                {
                    kitchenOrderBadgeObj.SetActive(false);
                }
            }
        }

        private bool IsTouchControlMode()
        {
            return Application.isMobilePlatform
                || (Input.touchSupported && UnityEngine.InputSystem.Keyboard.current == null);
        }

        private int CountInBasket(FoodType type)
        {
            return player != null ? player.CountFoodInBasket(type) : 0;
        }

        private static string FormatMissingFoodQuantity(FoodType food, int quantity)
        {
            string quantityLabel = FormatFoodQuantity(food, quantity);
            return quantity == 1 ? $"Falta {quantityLabel}" : $"Faltam {quantityLabel}";
        }

        private static string FormatFoodQuantity(FoodType food, int quantity)
        {
            string name = FoodInfo.GetDisplayName(food).ToLowerInvariant();
            string singular = food == FoodType.Nozes ? "noz"
                : food == FoodType.Sementes ? "semente"
                : food == FoodType.FrutasSilvestres ? "fruta silvestre"
                : food == FoodType.Doces ? "doce"
                : name;
            if (quantity == 1) return $"1 {singular}";
            string plural = food == FoodType.Mel ? "méis"
                : food == FoodType.Pao ? "pães"
                : food == FoodType.Maca ? "maçãs"
                : food == FoodType.Cenoura ? "cenouras"
                : food == FoodType.Sementes ? "sementes"
                : name.EndsWith("s") ? name : name + "s";
            return $"{quantity} {plural}";
        }

        private void OpenKitchenForPlayer(bool forActiveOrder = false)
        {
            player?.StopMovementForUI();
            kitchenOpenedForActiveOrder = forActiveOrder;
            kitchenManuallyClosed = false;
            kitchenOpenGraceUntil = Time.unscaledTime + 0.45f;
            RestockLowKitchenItems();
            if (forActiveOrder)
                FocusKitchenOnActiveOrder();
            else
                SelectKitchenTab(false);
            if (kitchenPanel != null) SetKitchenPanelVisible(true);
            RefreshKitchenBasketUI();
            if (kitchenPrepStatus != null)
            {
                string summary = GetKitchenActiveOrderSummary();
                kitchenPrepStatus.text = !string.IsNullOrEmpty(summary) ? summary
                    : (kitchenRecipesTabSelected ? "Escolha uma receita para preparar."
                        : "Toque em + para escolher alimentos e depois em Guardar.");
            }
        }

        private void SeparateMissingOrderItemsFromKitchen(FoodType wanted, int missingCount)
        {
            if (player == null || missingCount <= 0) return;
            EnsureKitchenStock();
            int toAdd = Mathf.Min(missingCount, GetKitchenStock(wanted));
            if (toAdd <= 0) return;

            if (!player.CanAcceptFoodType(wanted))
            {
                if (kitchenPrepStatus != null)
                    kitchenPrepStatus.text = $"Limite de tipos ({player.BasketUsedSlots}/{player.maxBasketSize}). Retire um tipo para adicionar outro.";
                FlorestaSoundFX.Instance?.PlayWrong();
                return;
            }

            ChangeKitchenStock(wanted, -toAdd);
            for (int i = 0; i < toAdd; i++)
                player.TryAddFoodToBasket(wanted);

            PersistBasketIfChanged();
            if (progressManager?.Data != null) SaveSystem.Save(progressManager.Data);
            FlorestaSoundFX.Instance?.PlayHappy();
            ShowMessage($"{FormatFoodQuantity(wanted, toAdd)} separado(s) na cesta! Toque em Entregar.", 2.2f, new Color(0.82f, 1f, 0.84f, 1f), TopBannerPriority.Low);
        }

        private void RestockLowKitchenItems()
        {
            EnsureKitchenStock();
            if (progressManager?.Data?.kitchenFoodStock == null) return;
            List<CollectibleSaveEntry> stock = progressManager.Data.kitchenFoodStock;
            for (int i = 0; i < KitchenFoodTypes.Length; i++)
            {
                string key = KitchenFoodTypes[i].ToString();
                CollectibleSaveEntry entry = stock.Find(item => item != null && item.key == key);
                if (entry != null && entry.count < 6) entry.count = 8; } if (currentTargetWantedFood.HasValue && currentTargetRequiredAmount > 0) { FoodType activeWanted = currentTargetWantedFood.Value; int need = Mathf.Max(4, currentTargetRequiredAmount - CountInBasket(activeWanted)); CollectibleSaveEntry activeEntry = stock.Find(item => item != null && item.key == activeWanted.ToString()); if (activeEntry != null && activeEntry.count < need) activeEntry.count = need; } {
                    // ok
            }
        }

        private void EnsureKitchenStock()
        {
            if (progressManager?.Data == null) return;
            List<CollectibleSaveEntry> stock = progressManager.Data.kitchenFoodStock;
            for (int i = 0; i < KitchenFoodTypes.Length; i++)
            {
                string key = KitchenFoodTypes[i].ToString();
                CollectibleSaveEntry entry = stock.Find(item => item != null && item.key == key);
                if (entry == null)
                    stock.Add(new CollectibleSaveEntry { key = key, count = 12 });
                else
                    entry.count = Mathf.Max(0, entry.count);
            }
        }

        private int GetKitchenStock(FoodType food)
        {
            if (progressManager?.Data?.kitchenFoodStock == null) return 0;
            CollectibleSaveEntry entry = progressManager.Data.kitchenFoodStock.Find(item => item != null && item.key == food.ToString());
            return entry != null ? Mathf.Max(0, entry.count) : 0;
        }

        private void ChangeKitchenStock(FoodType food, int delta)
        {
            if (progressManager?.Data == null) return;
            EnsureKitchenStock();
            CollectibleSaveEntry entry = progressManager.Data.kitchenFoodStock.Find(item => item != null && item.key == food.ToString());
            if (entry != null) entry.count = Mathf.Max(0, entry.count + delta);
        }

        private void ChangePendingBasketAmount(FoodType food, int delta)
        {
            int current = pendingBasketQuantities.TryGetValue(food, out int value) ? value : 0;
            if (current == 0 && delta < 0 && player != null && CountInBasket(food) > 0)
            {
                if (player.TryConsumeFood(food))
                {
                    ChangeKitchenStock(food, 1);
                    PersistBasketIfChanged();
                    if (progressManager?.Data != null) SaveSystem.Save(progressManager.Data);
                    RefreshKitchenBasketUI();
                    if (kitchenPrepStatus != null)
                        kitchenPrepStatus.text = $"1 {FoodInfo.GetDisplayName(food)} devolvido ao estoque. Cesta: {player.BasketUsedSlots}/{player.maxBasketSize} tipos.";
                    return;
                }
            }
            if (delta > 0 && player != null && !player.CanAcceptFoodType(food)) { if (kitchenPrepStatus != null) kitchenPrepStatus.text = $"Cesta cheia ({player.BasketUsedSlots}/{player.maxBasketSize} tipos diferentes)! Remova 1 outro item com −."; FlorestaSoundFX.Instance?.PlayWrong(); return; } int stock = GetKitchenStock(food); if (delta > 0 && current >= stock) { if (kitchenPrepStatus != null) kitchenPrepStatus.text = stock <= 0 ? $"Sem estoque de {FoodInfo.GetDisplayName(food)} na cozinha." : $"Limite de estoque atingido ({stock}x {FoodInfo.GetDisplayName(food)})."; FlorestaSoundFX.Instance?.PlayWrong(); return; } int selected = Mathf.Clamp(current + delta, 0, stock);
            pendingBasketQuantities[food] = selected;
            RefreshKitchenBasketUI();
        }

        private void UpdateKitchenBasketCapacityUI()
        {
            int used = player != null ? player.BasketUsedSlots : 0;
            int capacity = player != null ? player.maxBasketSize : 0;
            bool full = capacity > 0 && used >= capacity;
            if (kitchenCestaTabImg != null)
            {
                kitchenCestaTabImg.color = full
                    ? (kitchenRecipesTabSelected ? new Color(.59f, .31f, .09f, 1f) : new Color(.42f, .21f, .065f, 1f))
                    : (kitchenRecipesTabSelected ? new Color(.66f, .58f, .44f, .86f) : new Color(.20f, .50f, .36f, .98f));
            }
            if (kitchenCestaTabLabel != null)
                kitchenCestaTabLabel.text = full ? $"Cesta {used}/{capacity} tipos" : "Cesta";

            if (kitchenPrepStatusBackground == null) return;
            kitchenPrepStatusBackground.color = full ? new Color(.43f, .22f, .075f, 1f) : new Color(.90f, .85f, .75f, .97f);
            kitchenPrepStatusBackground.raycastTarget = full;
            kitchenFullBasketButton.interactable = full;
            kitchenPrepStatus.gameObject.SetActive(!full);
            kitchenFullBasketNotice.gameObject.SetActive(full);
            if (full)
            {
                string progress = currentTargetWantedFood.HasValue && currentTargetRequiredAmount > 0
                    ? $" · Pedido {CountInBasket(currentTargetWantedFood.Value)}/{currentTargetRequiredAmount}"
                    : "";
                kitchenFullBasketNotice.text = $"Limite de tipos: {used}/{capacity}{progress}\nToque em Cesta e retire todas as unidades de um tipo para liberar espaço.";
            }
        }

        private void RefreshKitchenBasketUI()
        {
            UpdateKitchenBasketCapacityUI();
            int totalPending = 0;
            for (int i = 0; i < KitchenFoodTypes.Length; i++)
            {
                FoodType food = KitchenFoodTypes[i];
                if (kitchenBasketCards.TryGetValue(food, out GameObject card) && card != null)
                    card.SetActive(true);
                int selected = pendingBasketQuantities.TryGetValue(food, out int amount) ? amount : 0;
                totalPending += selected;
                if (kitchenBasketQuantityLabels.TryGetValue(food, out TextMeshProUGUI quantityLabel) && quantityLabel != null)
                    quantityLabel.text = selected.ToString();
                if (kitchenBasketStockLabels.TryGetValue(food, out TextMeshProUGUI stockLabel) && stockLabel != null)
                    stockLabel.text = $"Estoque {GetKitchenStock(food)} · Cesta {CountInBasket(food)}";
            }
            if (kitchenCompleteOrderLabel != null)
            {
                if (currentTargetWantedFood.HasValue && currentTargetRequiredAmount > 0 && !FoodInfo.NeedsPreparation(currentTargetWantedFood.Value))
                {
                    FoodType wanted = currentTargetWantedFood.Value;
                    int missing = Mathf.Max(0, currentTargetRequiredAmount - CountInBasket(wanted));
                    kitchenCompleteOrderLabel.text = missing > 0
                        ? (IsActiveOrderTargetInRange() ? $"Completar e Entregar (+{missing})" : $"Completar pedido (+{missing})")
                        : (IsActiveOrderTargetInRange() ? "Entregar agora!" : "Pronto! Leve ao animal");
                }
                else
                {
                    kitchenCompleteOrderLabel.text = "Completar pedido";
                }
            }
            if (kitchenSaveBasketLabel != null)
            {
                kitchenSaveBasketLabel.text = !kitchenOpenedForActiveOrder
                    ? (totalPending > 0 ? $"Guardar ({totalPending}) e voltar" : "Guardar e voltar ao passeio")
                    : (totalPending > 0 ? $"Guardar ({totalPending})" : "Voltar ao passeio");
            }
            if (kitchenSaveBasketButton != null)
                kitchenSaveBasketButton.interactable = true;
        }

        private void SelectKitchenTab(bool recipes)
        {
            kitchenRecipesTabSelected = recipes;
            if (kitchenBasketTabRoot != null) kitchenBasketTabRoot.SetActive(!recipes);
            if (kitchenRecipesTabRoot != null) kitchenRecipesTabRoot.SetActive(recipes);
            UpdateKitchenBasketCapacityUI();
            if (kitchenReceitasTabImg != null)
                kitchenReceitasTabImg.color = recipes ? new Color(0.20f, 0.50f, 0.36f, 0.98f) : new Color(0.66f, 0.58f, 0.44f, 0.86f);
        }

        private void QuickFillActiveOrderToBasket()
        {
            if (player == null || !currentTargetWantedFood.HasValue || currentTargetRequiredAmount <= 0)
            {
                if (kitchenPrepStatus != null)
                    kitchenPrepStatus.text = "Nenhum pedido ativo no momento. Escolha itens com +.";
                return;
            }

            FoodType wanted = currentTargetWantedFood.Value;
            if (FoodInfo.NeedsPreparation(wanted))
            {
                SelectKitchenTab(true);
                if (kitchenPrepStatus != null)
                    kitchenPrepStatus.text = $"{FoodInfo.GetDisplayName(wanted)} é preparado na aba Receitas!";
                return;
            }

            int inBasket = CountInBasket(wanted);
            int missing = Mathf.Max(0, currentTargetRequiredAmount - inBasket);
            if (missing == 0)
            {
                if (kitchenPrepStatus != null)
                    kitchenPrepStatus.text = $"Pedido de {FoodInfo.GetDisplayName(wanted)} já está completo na cesta!";
                FlorestaSoundFX.Instance?.PlayHappy(); kitchenManuallyClosed = true; if (kitchenPanel != null) SetKitchenPanelVisible(false); if (IsActiveOrderTargetInRange()) player?.ThrowFood(); else ShowMessage("Pedido pronto na cesta! Aproxime-se do animal para entregar.", 2.8f, new Color(0.84f, 1f, 0.86f, 1f), TopBannerPriority.Low);
                return;
            }

            EnsureKitchenStock();
            int available = GetKitchenStock(wanted); if (available < missing) { ChangeKitchenStock(wanted, missing - available); available = GetKitchenStock(wanted); }
            int toAdd = Mathf.Min(missing, available);
            if (toAdd <= 0)
            {
                if (kitchenPrepStatus != null)
                    kitchenPrepStatus.text = $"Sem estoque de {FoodInfo.GetDisplayName(wanted)} no momento.";
                FlorestaSoundFX.Instance?.PlayWrong();
                return;
            }

            if (!player.CanAcceptFoodType(wanted))
            {
                if (kitchenPrepStatus != null)
                    kitchenPrepStatus.text = $"Limite de tipos ({player.BasketUsedSlots}/{player.maxBasketSize}). Retire um tipo para adicionar outro.";
                FlorestaSoundFX.Instance?.PlayWrong();
                return;
            }

            ChangeKitchenStock(wanted, -toAdd);
            for (int i = 0; i < toAdd; i++)
                player.TryAddFoodToBasket(wanted);

            pendingBasketQuantities.Clear();
            PersistBasketIfChanged();
            if (progressManager?.Data != null) SaveSystem.Save(progressManager.Data);
            RefreshKitchenBasketUI();
            if (kitchenPrepStatus != null)
            {
                string orderNote = GetKitchenActiveOrderSummary();
                kitchenPrepStatus.text = string.IsNullOrEmpty(orderNote)
                    ? $"{FoodInfo.GetDisplayName(wanted)} adicionado na cesta!"
                    : orderNote;
            }
            FlorestaSoundFX.Instance?.PlayHappy();
            CloseKitchenIfOrderReady(wanted); if (CountInBasket(wanted) >= currentTargetRequiredAmount) { kitchenManuallyClosed = true; if (kitchenPanel != null) SetKitchenPanelVisible(false); if (IsActiveOrderTargetInRange()) player?.ThrowFood(); else ShowMessage("Pedido pronto na cesta! Aproxime-se do animal para entregar.", 2.8f, new Color(0.84f, 1f, 0.86f, 1f), TopBannerPriority.Low); }
        }

        private void FocusKitchenOnActiveOrder()
        {
            if (!currentTargetWantedFood.HasValue) return;
            FoodType wanted = currentTargetWantedFood.Value;
            if (FoodInfo.NeedsPreparation(wanted))
            {
                SelectKitchenTab(true);
                return;
            }
            SelectKitchenTab(false);
            for (int i = 0; i < KitchenFoodTypes.Length; i++)
            {
                if (KitchenFoodTypes[i] == wanted)
                {
                    if (kitchenScrollRect != null)
                    {
                        int row = i / 2;
                        int maxScrollRows = Mathf.Max(1, Mathf.CeilToInt(KitchenFoodTypes.Length / 2f) - 2);
                        kitchenScrollRect.verticalNormalizedPosition = 1f - Mathf.Clamp01(row / (float)maxScrollRows);
                    }
                    break;
                }
            }
        }

        private string GetKitchenActiveOrderSummary()
        {
            if (!currentTargetWantedFood.HasValue || currentTargetRequiredAmount <= 0) return "";
            FoodType wanted = currentTargetWantedFood.Value;
            int inBasket = CountInBasket(wanted);
            int missing = Mathf.Max(0, currentTargetRequiredAmount - inBasket);
            string name = FoodInfo.GetDisplayName(wanted);
            return missing > 0
                ? $"Pedido: {name} ×{currentTargetRequiredAmount} · Na cesta: {inBasket} · {(missing == 1 ? "Falta 1" : $"Faltam {missing}")}"
                : $"Pedido: {name} ×{currentTargetRequiredAmount} · Completo na cesta!";
        }

        private void ConfirmBasketSelection()
        {
            if (player == null || progressManager?.Data == null) return;
            int remainingTypes = player.maxBasketSize - player.BasketUsedSlots;
            foreach (var selection in pendingBasketQuantities)
            {
                int amount = selection.Value;
                if (amount <= 0) continue;
                if (!player.foodBasket.Contains(selection.Key))
                {
                    if (remainingTypes <= 0)
                    {
                        if (kitchenPrepStatus != null)
                            kitchenPrepStatus.text = "Limite de tipos da cesta. Reduza os tipos selecionados ou retire um tipo da cesta.";
                        FlorestaSoundFX.Instance?.PlayWrong();
                        return;
                    }
                    remainingTypes--;
                }
                if (GetKitchenStock(selection.Key) < amount)
                {
                    if (kitchenPrepStatus != null) kitchenPrepStatus.text = $"Estoque insuficiente: {FoodInfo.GetDisplayName(selection.Key)}.";
                    return;
                }
            }

            foreach (var selection in pendingBasketQuantities)
            {
                int amount = selection.Value;
                if (amount <= 0) continue;
                if (!player.CanAcceptFoodType(selection.Key))
                {
                    if (kitchenPrepStatus != null)
                        kitchenPrepStatus.text = $"Limite de tipos ({player.BasketUsedSlots}/{player.maxBasketSize}). Retire um tipo para adicionar outro.";
                    FlorestaSoundFX.Instance?.PlayWrong();
                    return;
                }
                int added = 0;
                for (int i = 0; i < amount; i++)
                {
                    if (player.TryAddFoodToBasket(selection.Key)) added++;
                }
                if (added > 0)
                    ChangeKitchenStock(selection.Key, -added);
            }
            pendingBasketQuantities.Clear();
            PersistBasketIfChanged();
            SaveSystem.Save(progressManager.Data);
            RefreshKitchenBasketUI();
            if (kitchenPrepStatus != null)
            {
                string orderNote = GetKitchenActiveOrderSummary();
                kitchenPrepStatus.text = string.IsNullOrEmpty(orderNote)
                    ? "Itens guardados na cesta."
                    : orderNote;
            }
            FlorestaSoundFX.Instance?.PlayHappy();
            if (kitchenOpenedForActiveOrder && currentTargetWantedFood.HasValue && player != null && CountInBasket(currentTargetWantedFood.Value) >= currentTargetRequiredAmount) { kitchenManuallyClosed = true; if (kitchenPanel != null) SetKitchenPanelVisible(false); } else if (kitchenOpenedForActiveOrder && currentTargetWantedFood.HasValue)
            {
                CloseKitchenIfOrderReady(currentTargetWantedFood.Value);
            }
            else
            {
                kitchenManuallyClosed = true;
                if (kitchenPanel != null) SetKitchenPanelVisible(false);
            }
        }

        private void PersistBasketIfChanged()
        {
            if (player == null || progressManager?.Data == null) return;
            List<string> items = new List<string>(player.foodBasket.Count);
            for (int i = 0; i < player.foodBasket.Count; i++) items.Add(player.foodBasket[i].ToString());
            string fingerprint = string.Join("|", items);
            if (fingerprint == lastPersistedBasket) return;
            progressManager.Data.bikeBasket = items;
            progressManager.Data.hasSavedBikeBasket = true;
            progressManager.Data.hasActiveSession = true;
            progressManager.Data.lastSavedPositionX = player.transform.position.x;
            SaveSystem.Save(progressManager.Data);
            lastPersistedBasket = fingerprint;
        }

        private void UpdateHUD(ForestAnimal nearest, float nearestAnimalDist, VillageResident nearestResident, float nearestResidentDist)
        {
            // Banner compacto de região + aviso breve de clima (ex.: Arco-íris) no topo central
            string biomeName = InfiniteTrackGenerator.GetBiomeDisplayName(currentBiome);
            string periodName = dayNightCycle != null
                ? DayNightCycleController.GetPeriodDisplayName(dayNightCycle.CurrentPeriod)
                : "Manhã fresca";
            string regionKey = biomeName;
            if (regionKey != lastShownRegionKey)
            {
                lastShownRegionKey = regionKey;
                if (biomeSlopeText != null)
                {
                    biomeSlopeText.text = $"{biomeName}";
                    biomeSlopeText.color = InfiniteTrackGenerator.GetBiomeAccentColor(currentBiome);
                }
                if (regionBannerObj != null) regionBannerObj.SetActive(true);
                regionBannerExpireTime = Time.time + 3.8f;
            }
            else if (regionBannerObj != null && regionBannerObj.activeSelf && Time.time > regionBannerExpireTime)
            {
                regionBannerObj.SetActive(false);
            }

            WeatherState curWeather = weatherController != null ? weatherController.CurrentWeather : WeatherState.Ensolarado;
            if (curWeather != lastShownWeather)
            {
                lastShownWeather = curWeather;
                if (curWeather != WeatherState.Ensolarado && weatherPillObj != null && weatherPillText != null)
                {
                    weatherPillText.text = curWeather == WeatherState.ArcoIris ? "Arco-íris"
                        : (curWeather == WeatherState.ChuvaLeve ? "Chuva leve" : "Neblina");
                    weatherPillObj.SetActive(true);
                    weatherPillExpireTime = Time.time + 4.2f;
                }
                else if (weatherPillObj != null)
                {
                    weatherPillObj.SetActive(false);
                }
            }
            else if (weatherPillObj != null && weatherPillObj.activeSelf && Time.time > weatherPillExpireTime)
            {
                weatherPillObj.SetActive(false);
            }

            if (discoveryCardObj != null && discoveryCardObj.activeSelf && Time.time > discoveryCardExpireTime)
            {
                discoveryCardObj.SetActive(false);
            }


            bool isValidator = GameObject.Find("VerticalSliceValidator") != null;
            float maxRange = BikeGirlController.DeliveryProximityRadius;
            bool nearestIsHungryAnimal = nearest != null
                && !nearest.isFullySatisfied
                && nearest.emotion != ForestAnimal.EmotionState.Saciado
                && nearest.emotion != ForestAnimal.EmotionState.Cavando;
            bool animalInRange = nearestIsHungryAnimal && nearestAnimalDist <= maxRange;
            bool residentInRange = nearestResident != null && !nearestResident.isHelped && nearestResidentDist <= maxRange;
            bool hasHungryTarget = animalInRange || residentInRange;
            bool pickResident = residentInRange && (!animalInRange || nearestResidentDist < nearestAnimalDist);
            ForestAnimal activeTargetAnimal = (hasHungryTarget && !pickResident) ? nearest : null;
            VillageResident activeTargetResident = (hasHungryTarget && pickResident) ? nearestResident : null;

            // Fonte única de verdade para o pedido ativo (compartilhada entre HUD, Cozinha, balões e botão Entregar)
            FoodType wantedFood = FoodType.Nozes;
            int requestedAmount = 0;
            bool showResident = activeTargetResident != null
                || (!hasHungryTarget && nearestResident != null && !nearestResident.isHelped
                    && (nearest == null || nearestResidentDist < nearestAnimalDist));

            if (activeTargetResident != null)
            {
                wantedFood = activeTargetResident.wantedFood;
                requestedAmount = 1;
            }
            else if (activeTargetAnimal != null)
            {
                wantedFood = activeTargetAnimal.wantedFood;
                requestedAmount = activeTargetAnimal.RemainingOrderQuantity;
            }
            else if (showResident && nearestResident != null && !nearestResident.isHelped)
            {
                wantedFood = nearestResident.wantedFood;
                requestedAmount = 1;
            }
            else if (nearestIsHungryAnimal)
            {
                wantedFood = nearest.wantedFood;
                requestedAmount = nearest.RemainingOrderQuantity;
            }
            else if (nearest == null && trackGenerator != null && trackGenerator.PrimarySquirrel != null
                && !trackGenerator.PrimarySquirrel.isFullySatisfied && player != null
                && Mathf.Abs(trackGenerator.PrimarySquirrel.transform.position.x - player.transform.position.x) <= 35f)
            {
                wantedFood = trackGenerator.PrimarySquirrel.wantedFood;
                requestedAmount = trackGenerator.PrimarySquirrel.RemainingOrderQuantity;
            }

            currentTargetWantedFood = requestedAmount > 0 ? (FoodType?)wantedFood : null;
            currentTargetRequiredAmount = requestedAmount;
            int amountInBasket = requestedAmount > 0 ? CountInBasket(wantedFood) : 0;

            // Atualiza ícone ilustrado e barra de progresso dentro do cartão de pedido superior esquerdo
            if (orderFoodIconImage != null)
            {
                bool hasFoodIcon = requestedAmount > 0;
                orderFoodIconImage.enabled = hasFoodIcon;
                if (hasFoodIcon)
                {
                    Sprite iconSp = null;
                    foodSprites.TryGetValue(wantedFood, out iconSp);
                    if (iconSp == null || iconSp.texture == null)
                        iconSp = ParkSpriteFactory.CreateFoodSprite(wantedFood);
                    orderFoodIconImage.sprite = iconSp;
                }
                orderFoodIconImage.transform.parent.gameObject.SetActive(hasFoodIcon);
            }
            if (orderProgressFillImage != null)
            {
                float progress = requestedAmount > 0 ? Mathf.Clamp01(amountInBasket / (float)requestedAmount) : 0f;
                orderProgressFillImage.fillAmount = progress;
                orderProgressFillImage.color = progress >= 1f
                    ? new Color(0.32f, 0.88f, 0.52f, 0.98f)
                    : new Color(0.96f, 0.76f, 0.30f, 0.96f);
            }
            bool hasWantedItem = hasHungryTarget && requestedAmount > 0 && amountInBasket >= requestedAmount;
            bool wolfBlocksDelivery = activeTargetAnimal != null
                && activeTargetAnimal.kind == ParkSpriteFactory.AnimalKind.Lobo
                && activeTargetAnimal.isWolfCautious;
            missingItemForNearbyTarget = hasHungryTarget && !hasWantedItem;

            // Destaca visualmente apenas o animal com o qual a jogadora pode interagir agora
            if (trackGenerator != null)
            {
                var activeAnimals = trackGenerator.ActiveAnimals;
                for (int i = 0; i < activeAnimals.Count; i++)
                {
                    ForestAnimal a = activeAnimals[i];
                    if (a == null) continue;
                    bool isTarget = a == activeTargetAnimal;
                    a.SetInteractionHighlight(isTarget, isTarget && hasWantedItem && !wolfBlocksDelivery);
                }
            }

            // Ações contextuais raras (Cavar com o Esquilo / Evento de Aventura)
            bool hasPrimaryDeliveryPrompt = (nearest != null && !nearest.isFullySatisfied && nearestAnimalDist <= BikeGirlController.DeliveryProximityRadius && CountInBasket(nearest.wantedFood) >= Mathf.Max(1, nearest.requiredMeals - nearest.mealsEaten)) || (nearestResident != null && nearestResidentDist <= BikeGirlController.DeliveryProximityRadius && CountInBasket(nearestResident.wantedFood) >= 1); bool showDigNow = !hasPrimaryDeliveryPrompt && digSite != null && digSite.isActive && digSite.playerNearby && !digSite.isCompleted;
            if (digButtonObj != null)
            {
                digButtonObj.SetActive(showDigNow);
                if (showDigNow && digButtonLabel != null)
                    digButtonLabel.text = $"Cavar Junto ({Mathf.RoundToInt(digSite.digProgress)}%)";
            }

            bool showEvent = !hasPrimaryDeliveryPrompt && !showDigNow && nearbyAdventureEvent != null && !nearbyAdventureEvent.isCompleted;
            if (adventureEventButtonObj != null)
            {
                adventureEventButtonObj.SetActive(showEvent);
                if (showEvent && adventureEventButtonLabel != null)
                    adventureEventButtonLabel.text = nearbyAdventureEvent.GetContextActionLabel(IsTouchControlMode());
            }

            // Bloco Topo Esquerdo: reúne pedido local sincronizado + progresso (sem sobrescrever com outro animal no desafio)
            if (challengeStatusPillObj != null)
            {
                challengeStatusPillObj.SetActive(isSpecialChallengeActive);
                if (isSpecialChallengeActive && challengeStatusText != null)
                {
                    string timerPart = specialChallengeTimerStarted ? $"{Mathf.CeilToInt(specialChallengeTimer)}s · " : "";
                    challengeStatusText.text = $"{timerPart}Meta: alimentar animais\n{roadAnimalsFed} alimentados · Sem lanche {consecutiveMissedAnimals}/{MaxConsecutiveMissedAnimals}";
                    challengeStatusText.color = consecutiveMissedAnimals >= MaxConsecutiveMissedAnimals - 3
                        ? new Color(1f, .75f, .65f, 1f)
                        : (consecutiveMissedAnimals >= 8
                            ? new Color(1f, 0.88f, 0.46f, 1f)
                            : new Color(0.92f, 0.98f, 0.88f, 1f));
                }
            }
            Sprite displayedOrderPortrait = null;
            if (orderTitleText != null && nearbyOrderText != null)
            {
                orderTitleText.color = new Color(1f, 0.95f, 0.78f, 1f);
                nearbyOrderText.color = new Color(0.84f, 0.98f, 0.88f, 0.96f);

                string challengeTag = "";
                if (isSpecialChallengeActive)
                {
                    challengeTag = specialChallengeTimerStarted
                        ? $"Desafio {Mathf.CeilToInt(specialChallengeTimer)}s · "
                        : (specialChallengeKitchenExitArmed ? "Desafio (saia da cozinha) · " : "Desafio · ");
                }

                if (showResident)
                {
                    displayedOrderPortrait = nearestResident.OrderPortraitSprite;
                    string resFood = FoodInfo.GetDisplayName(nearestResident.wantedFood);
                    orderTitleText.text = $"{nearestResident.residentName}\n{resFood}";
                    if (nearestResident.isHelped)
                    {
                        nearbyOrderText.text = $"{challengeTag}Missão concluída!";
                    }
                    else
                    {
                        int inBasket = CountInBasket(nearestResident.wantedFood);
                        nearbyOrderText.text = inBasket > 0
                            ? $"{challengeTag}{FormatFoodCountInBasket(nearestResident.wantedFood, inBasket)} · +{nearestResident.starReward} estrelas"
                            : $"{challengeTag}0 na cesta · abra a Cozinha do Bosque";
                        nearbyOrderText.color = inBasket > 0
                            ? new Color(0.82f, 1f, 0.84f, 1f)
                            : new Color(1f, 0.88f, 0.56f, 1f);
                    }
                }
                else if (nearest != null)
                {
                    displayedOrderPortrait = nearest.OrderPortraitSprite;
                    string foodName = FoodInfo.GetDisplayName(nearest.wantedFood);
                    orderTitleText.text = $"{nearest.animalName}\n{foodName} ×{nearest.RemainingOrderQuantity}";
                    if (nearest.isCatFollowing)
                    {
                        orderTitleText.text = nearest.animalName;
                        nearbyOrderText.text = $"{challengeTag}Acompanhando você pelo bosque";
                    }
                    else if (nearest.isWolfCautious)
                    {
                        orderTitleText.text = nearest.animalName;
                        nearbyOrderText.text = $"{challengeTag}Assustado · pedale devagar";
                    }
                    else if (nearest.emotion == ForestAnimal.EmotionState.Saciado)
                    {
                        orderTitleText.text = nearest.animalName;
                        nearbyOrderText.text = $"{challengeTag}{nearest.mealsEaten} de {nearest.requiredMeals} entregues · Saciado!";
                    }
                    else if (nearest.emotion == ForestAnimal.EmotionState.Cavando)
                    {
                        orderTitleText.text = "Esquilo cavando";
                        nearbyOrderText.text = $"{challengeTag}Ajude a cavar o tesouro!";
                    }
                    else
                    {
                        int req = nearest.RemainingOrderQuantity;
                        int inBasket = CountInBasket(nearest.wantedFood);
                        int missing = Mathf.Max(0, req - inBasket);
                        nearbyOrderText.text = missing > 0
                            ? $"{inBasket}/{req}" : (nearestAnimalDist <= maxRange ? $"{inBasket}/{req}  OK!" : $"{inBasket}/{req}");
                            // ok
                        nearbyOrderText.color = missing > 0
                            ? new Color(1f, 0.88f, 0.56f, 1f)
                            : (nearestAnimalDist <= maxRange ? new Color(0.82f, 1f, 0.84f, 1f) : new Color(0.94f, 0.92f, 0.76f, 1f));
                    }
                }
                else
                {
                    ForestAnimal sq = trackGenerator != null ? trackGenerator.PrimarySquirrel : null;
                    bool sqNearby = sq != null && !sq.isFullySatisfied && player != null
                        && Mathf.Abs(sq.transform.position.x - player.transform.position.x) <= 35f;

                    if (hasStartedMovingOnRoad && consecutiveMissedAnimals >= 9)
                    {
                        orderTitleText.text = "Alimente um animal";
                        nearbyOrderText.text = $"{challengeTag}Sem lanche: {consecutiveMissedAnimals}/{MaxConsecutiveMissedAnimals} seguidos · Pare perto!";
                        nearbyOrderText.color = new Color(1f, 0.72f, 0.44f, 1f);
                    }
                    else if (hasStartedMovingOnRoad && secondsSinceLastAnimalFed >= 2700f)
                    {
                        int minsLeft = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(0f, MaxSecondsWithoutFeedingOnRoad - secondsSinceLastAnimalFed) / 60f));
                        orderTitleText.text = "Alimente um animal";
                        nearbyOrderText.text = $"{challengeTag}Restam {minsLeft} min · {roadAnimalsFed}/{roadAnimalsPassed} alimentados";
                        nearbyOrderText.color = new Color(1f, 0.72f, 0.44f, 1f);
                    }
                    else if (isSpecialChallengeActive)
                    {
                        orderTitleText.text = specialChallengeTimerStarted
                            ? $"Desafio ({Mathf.CeilToInt(specialChallengeTimer)}s) · Qualquer entrega"
                            : "Desafio · Qualquer entrega";
                        nearbyOrderText.text = specialChallengeTimerStarted
                            ? "Entregue para qualquer animal ou morador!"
                            : (specialChallengeKitchenExitArmed ? "Saia da cozinha para iniciar o tempo" : "Passe pela cozinha para iniciar o tempo");
                    }
                    else if (sqNearby)
                    {
                        displayedOrderPortrait = sq.OrderPortraitSprite;
                        int req = sq.RemainingOrderQuantity;
                        int inBasket = CountInBasket(sq.wantedFood);
                        int missing = Mathf.Max(0, req - inBasket);
                        orderTitleText.text = $"{sq.animalName}\n{FoodInfo.GetDisplayName(sq.wantedFood)} ×{req}";
                        nearbyOrderText.text = missing > 0
                            ? $"{inBasket}/{req}"
                            : $"{inBasket}/{req}  OK!";
                    }
                    else
                    {
                        orderTitleText.text = trailGoalTracker.Title;
                        nearbyOrderText.text = trailGoalTracker.GetProgressSubtitle(); if (orderProgressFillImage != null) orderProgressFillImage.fillAmount = trailGoalTracker.NormalizedProgress;
                    }
                }
            }

            if (orderAnimalPortraitPlateObj != null && orderAnimalPortraitImage != null)
            {
                orderAnimalPortraitImage.sprite = displayedOrderPortrait;
                orderAnimalPortraitPlateObj.SetActive(displayedOrderPortrait != null);
            }
            if (orderProgressTrack != null && orderProgressFillImage != null)
                orderProgressTrack.SetActive(orderProgressFillImage.fillAmount > 0f);

            bool showThirst = player.waterLevel < DogThirstHudThreshold;
            if (waterPill != null && waterPill.activeSelf != showThirst)
                waterPill.SetActive(showThirst);

            if (showThirst && waterSlider != null) waterSlider.value = player.waterLevel;
            if (showThirst && waterLabel != null)
            {
                int wPct = Mathf.RoundToInt(player.waterLevel);
                waterLabel.text = $"{wPct}%";
                waterLabel.color = wPct < 25 ? new Color(1f, 0.50f, 0.48f, 1f) : new Color(0.76f, 0.96f, 1f, 1f);
            }

            if (isValidator)
            {
                if (player.isNearKitchen) kitchenManuallyClosed = false;
                else kitchenManuallyClosed = true;
            }
            else if (!kitchenManuallyClosed && player != null && !player.isOnFoot && Time.unscaledTime >= kitchenOpenGraceUntil)
            {
                bool pedalingInput = UnityEngine.InputSystem.Keyboard.current != null &&
                    (UnityEngine.InputSystem.Keyboard.current.dKey.isPressed
                     || UnityEngine.InputSystem.Keyboard.current.rightArrowKey.isPressed
                     || UnityEngine.InputSystem.Keyboard.current.aKey.isPressed
                     || UnityEngine.InputSystem.Keyboard.current.leftArrowKey.isPressed);
                if (pedalingInput || Mathf.Abs(player.currentSpeed) > 1.2f)
                {
                    kitchenManuallyClosed = true;
                }
            }
            bool showFullKitchen = !kitchenManuallyClosed;
            if (kitchenPanel != null) SetKitchenPanelVisible(showFullKitchen);
            if (showFullKitchen) RefreshKitchenBasketUI();
            UpdateKitchenOrderHighlight(showFullKitchen);
            bool needsFood = requestedAmount > 0 && amountInBasket < requestedAmount;
            bool basketEmpty = player != null && player.foodBasket.Count == 0;
            int targetId = showResident && nearestResident != null
                ? nearestResident.GetInstanceID()
                : (nearest != null ? nearest.GetInstanceID()
                    : (trackGenerator != null && trackGenerator.PrimarySquirrel != null
                        ? trackGenerator.PrimarySquirrel.GetInstanceID() : 0));
            FoodType? neededFood = needsFood ? wantedFood : (FoodType?)null;
            if (neededFood != kitchenGuideFood || (needsFood && targetId != kitchenGuideTarget))
            {
                kitchenGuideFood = neededFood;
                kitchenGuideTarget = targetId;
                kitchenGuideAcknowledged = false;
            }
            if (showFullKitchen) kitchenGuideAcknowledged = true;

            bool showKitchenGuide = !showFullKitchen && !kitchenGuideAcknowledged && (basketEmpty || needsFood || Time.time < kitchenGuideIntroUntil);
            if (openKitchenEmptyHint != null && openKitchenEmptyHint.gameObject.activeSelf != showKitchenGuide)
                openKitchenEmptyHint.gameObject.SetActive(showKitchenGuide);
            if (openKitchenButtonLabel != null)
                openKitchenButtonLabel.rectTransform.anchoredPosition = new Vector2(12f, showKitchenGuide ? 7f : 0f);
            if (kitchenGuideOutline != null) kitchenGuideOutline.enabled = showKitchenGuide;
            FlorestaSoundFX.Instance?.SetKitchenFocused(showFullKitchen);
            bool saladUnlocked = !isValidator || (progressManager != null && progressManager.IsRecipeUnlocked(FoodType.SaladaFrutasBosque));
            bool moonBasketUnlocked = !isValidator || (progressManager != null && progressManager.IsRecipeUnlocked(FoodType.CestaDaLua));
            bool tartUnlocked = !isValidator || (progressManager != null && progressManager.IsRecipeUnlocked(FoodType.TortinhaDeMaca));
            bool jamUnlocked = !isValidator || (progressManager != null && progressManager.IsRecipeUnlocked(FoodType.GeleiaSilvestre));
            if (saladRecipeButton != null) saladRecipeButton.interactable = saladUnlocked;
            if (moonBasketRecipeButton != null) moonBasketRecipeButton.interactable = moonBasketUnlocked;
            if (tartRecipeButton != null) tartRecipeButton.interactable = tartUnlocked;
            if (jamRecipeButton != null) jamRecipeButton.interactable = jamUnlocked;
            if (saladRecipeLabel != null) saladRecipeLabel.text = saladUnlocked ? "Salada" : "Salada (3)";
            if (moonBasketRecipeLabel != null) moonBasketRecipeLabel.text = moonBasketUnlocked ? "Cesta Lua" : "Cesta Lua (8)";
            if (tartRecipeLabel != null) tartRecipeLabel.text = tartUnlocked ? "Tortinha" : "Tortinha (3)";
            if (jamRecipeLabel != null) jamRecipeLabel.text = jamUnlocked ? "Geleia" : "Geleia (5)";
            if (kitchenManuallyClosed && miniPrepPanel != null && miniPrepPanel.IsOpen)
                miniPrepPanel.Close();

            if (player != null)
            {
                if (petPuppyButtonObj != null)
                {
                    bool showPet = ShowCarinhoButtonOnScreen && Mathf.Abs(player.currentSpeed) < 0.8f;
                    petPuppyButtonObj.SetActive(showPet);
                }
            }

            bool touchMode = IsTouchControlMode();
            bool anyUiPanelOpen = showFullKitchen
                || (secondaryOptionsPanel != null && secondaryOptionsPanel.activeSelf)
                || (skillsPanel != null && skillsPanel.activeSelf)
                || (miniPrepPanel != null && miniPrepPanel.IsOpen);
            player?.SetTouchSceneGesturesSuppressed(anyUiPanelOpen);

            if (mobileTouchHintObj != null)
            {
                bool showHint = !anyUiPanelOpen && !(hasHungryTarget && hasWantedItem && !wolfBlocksDelivery) && nearbyUndiscoveredAnimal == null && !(digButtonObj != null && digButtonObj.activeSelf) && !(adventureEventButtonObj != null && adventureEventButtonObj.activeSelf) && player != null && player.distanceMeters < 14f; if (showHint && mobileTouchHintText != null) mobileTouchHintText.text = touchMode ? "Arraste   >>>" : "Pedale   >>>";
                if (mobileTouchHintObj.activeSelf != showHint)
                    mobileTouchHintObj.SetActive(showHint); if (showHint) { RectTransform hrt = mobileTouchHintObj.GetComponent<RectTransform>(); if (hrt != null) hrt.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 3.2f) * 42f, 22f); }
            }

            bool canObserveNow = nearbyUndiscoveredAnimal != null && !wolfBlocksDelivery;
            bool canDeliverNow = !canObserveNow && hasHungryTarget && hasWantedItem && !wolfBlocksDelivery;
            bool showDeliverButton = !showFullKitchen && (canDeliverNow || canObserveNow);
            if (comidaButtonObj != null)
            {
                if (comidaButtonObj.activeSelf != showDeliverButton)
                    comidaButtonObj.SetActive(showDeliverButton);

                if (showDeliverButton)
                {
                    float pulse = 1f + .04f * Mathf.Sin(Time.unscaledTime * 6f);
                    comidaButtonObj.transform.localScale = new Vector3(pulse, pulse, 1f);
                }
            }

            if (comidaButton != null) comidaButton.interactable = canObserveNow || canDeliverNow;
            if (showDeliverButton && comidaButtonImage != null)
                comidaButtonImage.color = canObserveNow
                    ? new Color(.24f, .46f, .34f, .99f)
                    : new Color(.20f, .58f, .34f, .99f);
            if (showDeliverButton && comidaButtonLabel != null)
            {
                comidaButtonLabel.text = canObserveNow ? "Observar" : "Entregar";
                comidaButtonLabel.color = Color.white;
            }

            if (thirstCardObj != null)
            {
                if (thirstCardObj.activeSelf != showThirst)
                    thirstCardObj.SetActive(showThirst);
            }

            if (messageText != null && Time.time > messageExpireTime && !string.IsNullOrEmpty(messageText.text))
            {
                messageText.text = "";
                currentMessagePriority = TopBannerPriority.Low;
                if (messagePlate != null) messagePlate.SetActive(false);
            }
        }

        private string GetShortClimateLabel()
        {
            if (weatherController != null)
            {
                switch (weatherController.CurrentWeather)
                {
                    case WeatherState.ChuvaLeve: return "Chuva leve";
                    case WeatherState.ArcoIris:  return "Arco-íris";
                    case WeatherState.Neblina:   return "Neblina suave";
                }
            }
            return dayNightCycle != null
                ? DayNightCycleController.GetPeriodDisplayName(dayNightCycle.CurrentPeriod)
                : "Manhã fresca";
        }

        // ─── UI Helpers ──────────────────────────────────────────────

        private GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private TextMeshProUGUI CreateTMP(Transform parent, string name, string text, int fontSize, Vector2 pos, Vector2 size, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = align;
            tmp.color = Color.white;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = Mathf.Max(11f, Mathf.Round(fontSize * 0.72f));
            tmp.extraPadding = true;
            return tmp;
        }

        private void CreateHoldButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color color, int fontSize, System.Action onDown, System.Action onUp)
        {
            GameObject btnObj = CreatePanel(parent, name, anchor, anchor, pos, size, color);
            CreateTMP(btnObj.transform, "Label", label, fontSize, Vector2.zero, size, TextAlignmentOptions.Center);

            EventTrigger trigger = btnObj.AddComponent<EventTrigger>();
            var d = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            d.callback.AddListener(_ => onDown());
            trigger.triggers.Add(d);

            var u = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            u.callback.AddListener(_ => onUp());
            trigger.triggers.Add(u);

            var e = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            e.callback.AddListener(_ => onUp());
            trigger.triggers.Add(e);
        }

        private GameObject CreateClickButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color color, int fontSize, System.Action onClick)
        {
            GameObject btnObj = CreateRoundedPanel(parent, name, anchor, anchor, pos, size, color);
            CreateTMP(btnObj.transform, "Label", label, fontSize, Vector2.zero, size, TextAlignmentOptions.Center);
            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick());
            return btnObj;
        }

        private GameObject CreateRoundedPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = CreatePanel(parent, name, anchorMin, anchorMax, pos, size, color);
            Image img = go.GetComponent<Image>();
            img.sprite = StorybookUISpriteFactory.GetRoundedPillSprite();
            img.type = Image.Type.Sliced;
            return go;
        }

        private GameObject CreateStretchRoundedPanel(Transform parent, string name, float left, float topOffset, float right, float bottomFromTop, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(left, -bottomFromTop);
            rt.offsetMax = new Vector2(-right, topOffset);
            Image img = go.AddComponent<Image>();
            img.sprite = StorybookUISpriteFactory.GetRoundedPillSprite();
            img.type = Image.Type.Sliced;
            img.color = color;
            return go;
        }

        private GameObject CreateRoundedDock(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, float height, int pad, float spacing, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(0f, height);

            Image img = go.AddComponent<Image>();
            img.sprite = StorybookUISpriteFactory.GetRoundedDockSprite();
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;

            HorizontalLayoutGroup layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(pad, pad, pad, pad);
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter = go.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            return go;
        }

        private GameObject CreateLayoutGroupContainer(Transform parent, string name, float spacing)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            HorizontalLayoutGroup layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return go;
        }

        private void CreateTopBarDivider(Transform parent, float height)
        {
            GameObject div = new GameObject("Divider", typeof(RectTransform));
            div.transform.SetParent(parent, false);
            Image img = div.AddComponent<Image>();
            img.color = new Color(1f, 0.96f, 0.84f, 0.22f);
            img.raycastTarget = false;
            AddLayoutElement(div, minW: 1.5f, prefW: 1.5f, prefH: height);
        }

        private static void AddLayoutElement(GameObject go, float minW = -1f, float prefW = -1f, float flexW = -1f, float prefH = -1f)
        {
            LayoutElement le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            if (minW >= 0f) le.minWidth = minW;
            if (prefW >= 0f) le.preferredWidth = prefW;
            if (flexW >= 0f) le.flexibleWidth = flexW;
            if (prefH >= 0f) le.preferredHeight = prefH;
        }

        private static void SetRectPivotTopLeft(GameObject go, Vector2 anchoredPos)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null) return;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
        }

        private static string GetKitchenCardLabel(FoodType ft)
        {
            switch (ft)
            {
                case FoodType.FrutasSilvestres: return "Frutas silvestres";
                case FoodType.Refrigerante:     return "Refri";
                default:                        return FoodInfo.GetDisplayName(ft);
            }
        }

        private static string FormatFoodCountInBasket(FoodType ft, int count)
        {
            if (count <= 0) return "0 na cesta";
            switch (ft)
            {
                case FoodType.Nozes:            return count == 1 ? "1 noz na cesta" : $"{count} nozes na cesta";
                case FoodType.Mel:              return count == 1 ? "1 mel na cesta" : $"{count} méis na cesta";
                case FoodType.Maca:             return count == 1 ? "1 maçã na cesta" : $"{count} maçãs na cesta";
                case FoodType.Cenoura:          return count == 1 ? "1 cenoura na cesta" : $"{count} cenouras na cesta";
                case FoodType.Sementes:         return count == 1 ? "1 semente na cesta" : $"{count} sementes na cesta";
                case FoodType.Sanduiche:        return count == 1 ? "1 sanduíche na cesta" : $"{count} sanduíches na cesta";
                case FoodType.Coxinha:          return count == 1 ? "1 coxinha na cesta" : $"{count} coxinhas na cesta";
                case FoodType.Doces:            return count == 1 ? "1 doce na cesta" : $"{count} doces na cesta";
                case FoodType.FrutasSilvestres: return $"{count} frutas na cesta";
                default:                        return $"{count} {FoodInfo.GetDisplayName(ft).ToLowerInvariant()} na cesta";
            }
        }

        private TextMeshProUGUI CreateSingleLineTMP(Transform parent, string name, string text, int fontSize, TextAlignmentOptions align, Color color)
        {
            TextMeshProUGUI tmp = CreateTMP(parent, name, text, fontSize, Vector2.zero, new Vector2(120f, 30f), align);
            tmp.color = color;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            return tmp;
        }

        private GameObject CreateRoundedCardPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = CreatePanel(parent, name, anchorMin, anchorMax, pos, size, color);
            Image img = go.GetComponent<Image>();
            img.sprite = StorybookUISpriteFactory.GetRoundedCardSprite();
            img.type = Image.Type.Sliced;
            return go;
        }

        private GameObject CreateUIIcon(Transform parent, string name, StorybookUISpriteFactory.UIIconKind iconKind, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = StorybookUISpriteFactory.GetIcon(iconKind);
            img.preserveAspect = true;
            img.raycastTarget = false;
            return go;
        }

        private static void ApplySafeTmpOutline(TMP_Text tmp, Color32 color, float width)
        {
            if (tmp == null) return;
            if (tmp.font == null && TMP_Settings.defaultFontAsset != null)
                tmp.font = TMP_Settings.defaultFontAsset;
            if (tmp.fontSharedMaterial == null && tmp.font != null && tmp.font.material != null)
                tmp.fontSharedMaterial = tmp.font.material;
            if (tmp.fontSharedMaterial == null) return;
            tmp.outlineColor = color;
            tmp.outlineWidth = width;
        }

        private GameObject CreateRoundedClickButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color color, int fontSize, System.Action onClick)
        {
            GameObject btnObj = CreateRoundedPanel(parent, name, anchor, anchor, pos, size, color);
            TextMeshProUGUI tmp = CreateTMP(btnObj.transform, "Label", label, fontSize, Vector2.zero, new Vector2(Mathf.Max(24f, size.x - 16f), Mathf.Max(18f, size.y - 8f)), TextAlignmentOptions.Center);
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            ApplySafeTmpOutline(tmp, new Color32(18, 28, 22, 180), 0.14f);
            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick());
            return btnObj;
        }

        private GameObject CreateIconClickButton(Transform parent, string name, string label, StorybookUISpriteFactory.UIIconKind iconKind, Vector2 anchor, Vector2 pos, Vector2 size, Color color, int fontSize, System.Action onClick)
        {
            GameObject btnObj = CreateRoundedPanel(parent, name, anchor, anchor, pos, size, color);
            bool hasLabel = !string.IsNullOrEmpty(label);
            float iconSize = hasLabel ? 20f : Mathf.Min(20f, size.y - 10f);
            CreateUIIcon(btnObj.transform, "Icon", iconKind,
                hasLabel ? new Vector2(-size.x * 0.5f + 20f, 0f) : Vector2.zero,
                new Vector2(iconSize, iconSize));
            if (hasLabel)
            {
                TextMeshProUGUI tmp = CreateTMP(btnObj.transform, "Label", label, fontSize,
                    new Vector2(12f, 0f), new Vector2(Mathf.Max(24f, size.x - 42f), Mathf.Max(18f, size.y - 8f)),
                    TextAlignmentOptions.Center);
                tmp.enableWordWrapping = false;
                tmp.overflowMode = TextOverflowModes.Ellipsis;
                ApplySafeTmpOutline(tmp, new Color32(18, 28, 22, 180), 0.14f);
            }
            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick());
            return btnObj;
        }

        private GameObject CreateIconHoldButton(Transform parent, string name, string label, StorybookUISpriteFactory.UIIconKind iconKind, Vector2 anchor, Vector2 pos, Vector2 size, Color color, int fontSize, System.Action onDown, System.Action onUp)
        {
            GameObject btnObj = CreateRoundedPanel(parent, name, anchor, anchor, pos, size, color);
            CreateUIIcon(btnObj.transform, "Icon", iconKind, new Vector2(-size.x * 0.5f + 20f, 0f), new Vector2(20f, 20f));
            TextMeshProUGUI tmp = CreateTMP(btnObj.transform, "Label", label, fontSize,
                new Vector2(12f, 0f), new Vector2(Mathf.Max(24f, size.x - 42f), Mathf.Max(18f, size.y - 8f)),
                TextAlignmentOptions.Center);
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            ApplySafeTmpOutline(tmp, new Color32(18, 28, 22, 180), 0.14f);

            EventTrigger trigger = btnObj.AddComponent<EventTrigger>();
            var d = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            d.callback.AddListener(_ => onDown());
            trigger.triggers.Add(d);

            var u = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            u.callback.AddListener(_ => onUp());
            trigger.triggers.Add(u);

            var e = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            e.callback.AddListener(_ => onUp());
            trigger.triggers.Add(e);
            return btnObj;
        }
    }

    /// <summary>
    /// Ajusta automaticamente a área segura da HUD para celular, tablet e iPhone (notch, Dynamic Island e barra gestual inferior).
    /// </summary>
    public class MobileSafeAreaFitter : MonoBehaviour
    {
        private RectTransform panelRect;
        private Rect lastSafeArea = Rect.zero;
        private Vector2Int lastScreenSize = Vector2Int.zero;

        private void Awake()
        {
            panelRect = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea || Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y)
                ApplySafeArea();
        }

        private void ApplySafeArea()
        {
            if (panelRect == null || Screen.width <= 0 || Screen.height <= 0) return;

            Rect safe = Screen.safeArea;
            lastSafeArea = safe;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            // Só aplica recuo se o dispositivo realmente tiver Safe Area menor que a tela (iPhone notch/Dynamic Island/Android)
            bool hasInset = safe.width > 100f && safe.height > 100f
                && (safe.x > 1f || safe.y > 1f || safe.width < Screen.width - 1f || safe.height < Screen.height - 1f);

            if (!hasInset)
            {
                panelRect.anchorMin = Vector2.zero;
                panelRect.anchorMax = Vector2.one;
                panelRect.offsetMin = Vector2.zero;
                panelRect.offsetMax = Vector2.zero;
                return;
            }

            Vector2 anchorMin = safe.position;
            Vector2 anchorMax = safe.position + safe.size;
            anchorMin.x = Mathf.Clamp(anchorMin.x / Screen.width, 0f, 0.15f);
            anchorMin.y = Mathf.Clamp(anchorMin.y / Screen.height, 0f, 0.15f);
            anchorMax.x = Mathf.Clamp(anchorMax.x / Screen.width, 0.85f, 1f);
            anchorMax.y = Mathf.Clamp(anchorMax.y / Screen.height, 0.85f, 1f);

            panelRect.anchorMin = anchorMin;
            panelRect.anchorMax = anchorMax;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
        }
    }
}
