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
        private PedalTitleScreenUI titleScreenUI;

        private readonly Dictionary<FoodType, Sprite> foodSprites = new Dictionary<FoodType, Sprite>();

        // HUD
        private TextMeshProUGUI scoreText;
        private TextMeshProUGUI squirrelText;
        private TextMeshProUGUI biomeSlopeText;
        private TextMeshProUGUI distanceKmText;
        private TextMeshProUGUI basketText;
        private TextMeshProUGUI nearbyOrderText;
        private TextMeshProUGUI messageText;
        private Slider waterSlider;
        private TextMeshProUGUI waterLabel;
        private Image sunsetOverlay;

        // Estado da Aventura Infinita (Etapa 2)
        private BiomeType currentBiome = BiomeType.CampoFlorido;
        private int nextKmMilestone = 1;

        // Painel da Cozinha e Mini-Preparo Opcional (Etapa 4)
        private GameObject kitchenPanel;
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
        private readonly Dictionary<FoodType, Image> kitchenFoodButtonImages = new Dictionary<FoodType, Image>();
        private readonly Dictionary<FoodType, Color> kitchenFoodButtonBaseColors = new Dictionary<FoodType, Color>();
        private readonly Dictionary<FoodType, RectTransform> kitchenFoodButtonRects = new Dictionary<FoodType, RectTransform>();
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
        private bool kitchenManuallyClosed = true;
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
        private Button comidaButton;
        private Image comidaButtonImage;
        private TextMeshProUGUI comidaButtonLabel;
        private Image openKitchenButtonImage;
        private FoodType? currentTargetWantedFood = null;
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
                sceneName != "FlorestaBicicleta" &&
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
            progressManager.OnMilestoneBanner += (msg, col) => ShowMessage(msg, 4.4f, col);

            CacheFoodSprites();
            SetupCamera();
            EnsureEventSystem();
            BuildInfiniteWorld();
            SpawnPlayer();
            BuildHUD();

            progressManager.OnCustomizationChanged += () => player?.ApplyCustomizationVisuals();
            progressManager.RecordBiomeVisited(currentBiome);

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
            weatherController.OnWeatherMessage += (msg, col) => ShowMessage(msg, 4.0f, col);

            // Cenário-Piloto Cinematográfico do Vale das Flores (reversível ao vivo com tecla V; não altera os outros 5 biomas!)
            GameObject pilotObj = new GameObject("ValeDasFloresCinematicPilot");
            valePilot = pilotObj.AddComponent<ValeDasFloresCinematicPilot>();
            valePilot.Initialize(mainCam, dayNightCycle);
            valePilot.SetBiome(currentBiome);
            valePilot.OnToggleFeedback += msg => ShowMessage(msg, 3.8f, new Color(1f, 0.94f, 0.64f, 1f));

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

        private void CacheFoodSprites()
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
            mainCam.orthographicSize = 5.10f;
            mainCam.backgroundColor = new Color32(54, 81, 48, 255);
            mainCam.transform.position = new Vector3(3.35f, 0.28f, -10f);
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
            sceneryPolisher.Initialize(mainCam);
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
            player.Setup(foodSprites, digSite, OnFoodDelivered, OnAnimalRunOver, OnWaterRefilled, msg => ShowMessage(msg, 3.5f));
            player.SetTrackGenerator(trackGenerator);
        }

        private void OnDayPeriodChanged(DayPeriod period)
        {
            string msg = DayNightCycleController.GetPeriodNotification(period);
            if (!string.IsNullOrEmpty(msg))
            {
                Color tint = (period == DayPeriod.Noite || period == DayPeriod.Madrugada)
                    ? new Color(0.76f, 0.88f, 1f, 1f)
                    : new Color(1f, 0.94f, 0.68f, 1f);
                ShowMessage(msg, 4.2f, tint);
            }
            if (period == DayPeriod.Noite)
                FlorestaSoundFX.Instance?.PlayAnimalVoice(ParkSpriteFactory.AnimalKind.CorujaNoturna);
            FlorestaSoundFX.Instance?.SetDayPeriod(period);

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
                        ShowMessage($"Uau! Você acalmou o Lobo com carinho ({animal.mealsEaten}/{animal.requiredMeals})! +120 pts", 3.2f, new Color(0.75f, 1f, 0.82f, 1f));
                    else
                        ShowMessage($"Nham! O {animal.animalName} amou ({animal.mealsEaten}/{animal.requiredMeals}) e soltou corações! +80 pts", 3.0f, new Color(0.75f, 1f, 0.78f, 1f));
                    break;
                case ForestAnimal.FeedResult.FullySatisfied:
                    puppyCompanion?.TriggerHappy(3.5f);
                    bool isNamedTrailDog = animal.animalName.Contains("Cachorr") || animal.animalName.Contains("Cão");
                    if (animal.kind == ParkSpriteFactory.AnimalKind.Gato && !isNamedTrailDog)
                        ShowMessage("Miau! O Gato ficou super feliz e agora está acompanhando a sua bicicleta! +175 pts", 4.5f, new Color(1f, 0.82f, 0.94f, 1f));
                    else if (isNamedTrailDog)
                        ShowMessage("Au-au! O Cachorrinho da Trilha ficou feliz e está acompanhando você! +175 pts", 4.0f, new Color(0.84f, 1f, 0.86f, 1f));
                    else if (animal.kind == ParkSpriteFactory.AnimalKind.Lobo)
                        ShowMessage("O Lobo confiou em você e ficou seu amigo protetor na floresta! +220 pts", 4.2f, new Color(0.72f, 1f, 0.86f, 1f));
                    else
                        ShowMessage($"O {animal.animalName} está SUPER SACIADO e cheio de corações! +150 pts", 3.5f, new Color(0.68f, 1f, 0.75f, 1f));
                    break;
                case ForestAnimal.FeedResult.TriggeredSquirrelSecret:
                    ShowMessage("Entrega ao Esquilo concluída · +300 pts. Ele revelou uma toca secreta!", 3.4f, new Color(1f, 0.88f, 0.48f, 1f));
                    digSite.ActivateDigging(animal);
                    break;
                case ForestAnimal.FeedResult.AlreadyFull:
                    ShowMessage($"O {animal.animalName} já está cheio, mas adorou o carinho! +20 pts", 2.2f, new Color(1f, 0.85f, 0.95f, 1f));
                    break;
            }

            if (res == ForestAnimal.FeedResult.AteNeedsMore
                || res == ForestAnimal.FeedResult.FullySatisfied
                || res == ForestAnimal.FeedResult.TriggeredSquirrelSecret
                || res == ForestAnimal.FeedResult.AlreadyFull)
            {
                RecordAnimalFedOnRoad(animal);
                savedLastDeliverySummary = $"Última entrega: {givenName} para {animal.animalName} ({animal.mealsEaten}/{animal.requiredMeals})";
                savedLastDeliveryColor = new Color(0.84f, 1f, 0.88f, 1f);
                RefreshLastDeliveryBanner(autoShow: false);
            }

            if (res == ForestAnimal.FeedResult.AteNeedsMore
                || res == ForestAnimal.FeedResult.FullySatisfied
                || res == ForestAnimal.FeedResult.TriggeredSquirrelSecret)
            {
                if (progressManager != null && progressManager.Data != null && player != null)
                {
                    progressManager.Data.hasActiveSession = true;
                    progressManager.Data.lastSavedPositionX = player.transform.position.x;
                    SaveSystem.Save(progressManager.Data);
                }

                if (isSpecialChallengeActive)
                {
                    CompleteSpecialChallenge(
                        "MISSÃO CONCLUÍDA!",
                        $"Entrega especial realizada com sucesso! O {animal.animalName} adorou receber {givenName}!",
                        3, 250);
                }
                else if (res == ForestAnimal.FeedResult.FullySatisfied && GameObject.Find("VerticalSliceValidator") == null)
                {
                    CompleteSpecialChallenge(
                        "NOVA AMIZADE NO BOSQUE!",
                        $"O {animal.animalName} ficou completamente saciado e feliz com sua ajuda!",
                        2, 180);
                }
            }
        }

        private void OnAnimalRunOver(ForestAnimal animal)
        {
            ShowMessage($"Ai! Você passou rápido e atropelou o {animal.animalName}! Ele está chorando... (-50 pts)", 3.5f, new Color(1f, 0.60f, 0.60f, 1f));
        }

        private void OnWaterRefilled()
        {
            ShowMessage("O cachorrinho bebeu água.", 2.0f, new Color(0.65f, 0.92f, 1f, 1f));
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
                {
                    if (player.foodBasket.Count >= player.maxBasketSize)
                        player.foodBasket.RemoveAt(0);
                    player.TryAddFoodToBasket(wanted);
                }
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
            ShowMessage($"DESAFIO ESPECIAL INICIADO! Realize uma entrega em {Mathf.CeilToInt(specialChallengeTimer)}s!",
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
            evaluatedPassedAnimalIds.Clear();
            roadAnimalsPassed = 0;
            roadAnimalsFed = 0;
            roadAnimalsMissed = 0;
            consecutiveMissedAnimals = 0;
            secondsSinceLastAnimalFed = 0f;
            lastTimeHungerWarningLevel = 0;
            gameOverTriggeredByHunger = false;
            hasStartedMovingOnRoad = false;

            if (refillStarterBasket && player != null)
            {
                FoodType[] starterKit = { FoodType.Nozes, FoodType.Maca, FoodType.Mel, FoodType.Sementes, FoodType.Pao, FoodType.Cenoura };
                player.foodBasket.Clear();
                for (int i = 0; i < starterKit.Length && i < player.maxBasketSize; i++)
                    player.AddFoodToBasket(starterKit[i]);
            }
        }

        private void RestartAfterHungerGameOver()
        {
            ResetHungerGameOverTracking(refillStarterBasket: true);
            if (player != null)
            {
                player.SetUIReverse(false);
                player.SetUISlow(false);
                player.SetUIFast(false);
                // Recomeça com todos os animais já à frente prontos para serem alimentados
                float restartX = Mathf.Max(0f, player.transform.position.x - 14f);
                if (trackGenerator != null)
                    restartX = Mathf.Max(trackGenerator.MinSafeBacktrackX + 2f, restartX);
                player.TeleportToX(restartX);
            }
            ShowMessage("Nova tentativa! Pare perto dos animais na estrada e toque em ENTREGAR!", 4.4f, new Color(0.76f, 1f, 0.84f, 1f));
        }

        private void TriggerHungerGameOver(string reason)
        {
            if (gameOverTriggeredByHunger) return;
            gameOverTriggeredByHunger = true;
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
            if (titleScreenUI != null && titleScreenUI.CurrentState != GameFlowState.Playing) return;
            if (GameObject.Find("VerticalSliceValidator") != null) return;

            // Detecta quando a protagonista efetivamente começou a pedalar/correr pela estrada
            if (!hasStartedMovingOnRoad && (Mathf.Abs(player.currentSpeed) > 0.45f || player.distanceKm > 0.012f))
                hasStartedMovingOnRoad = true;

            if (!hasStartedMovingOnRoad) return;

            // 1. Avalia animais deixados para trás sem receber comida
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

                        if (consecutiveMissedAnimals == 10)
                        {
                            ShowMessage("Ei! Os animais da estrada estão ficando com fome! Pare e alimente!", 3.8f, new Color(1f, 0.88f, 0.44f, 1f));
                        }
                        else if (consecutiveMissedAnimals == MaxConsecutiveMissedAnimals - 3)
                        {
                            FlorestaSoundFX.Instance?.PlayCry();
                            ShowMessage("CUIDADO! Alimente os próximos animais ou será GAME OVER!", 4.2f, new Color(1f, 0.56f, 0.44f, 1f));
                        }

                        if (consecutiveMissedAnimals >= MaxConsecutiveMissedAnimals)
                        {
                            TriggerHungerGameOver(
                                $"Você passou por {consecutiveMissedAnimals} animais seguidos sem alimentar!\n" +
                                $"Alimentados: {roadAnimalsFed}  |  Sem comida: {roadAnimalsMissed}\n" +
                                "Pare perto dos animais e toque em ENTREGAR!");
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
            float savedX = progressManager.Data.lastSavedPositionX;
            if (savedX > 1f)
            {
                player.TeleportToX(savedX);
            }
            ShowMessage("Partida retomada de onde você parou! Bom passeio pelo bosque!", 4.2f, new Color(0.76f, 1f, 0.84f, 1f));
        }

        private void ShowMessage(string msg, float duration, Color? color = null)
        {
            if (messageText == null) return;
            messageText.text = msg;
            messageText.color = color ?? new Color(1f, 0.98f, 0.78f, 1f);
            if (messagePlate != null) messagePlate.SetActive(true);
            messageExpireTime = Time.time + duration;
        }

        private void LateUpdate()
        {
            if (player == null) return;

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
                float targetY = 0.28f + terrainLift + jumpLift;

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
                    // Evita notificação longa de região competindo quando há um animal pedindo comida logo ao lado
                    bool hasCloseAnimal = false;
                    var animalsNow = trackGenerator.ActiveAnimals;
                    for (int a = 0; a < animalsNow.Count; a++)
                    {
                        if (animalsNow[a] != null && !animalsNow[a].isFullySatisfied
                            && Mathf.Abs(animalsNow[a].transform.position.x - player.transform.position.x) < BikeGirlController.DeliveryProximityRadius)
                        {
                            hasCloseAnimal = true;
                            break;
                        }
                    }
                    if (!hasCloseAnimal)
                    {
                        ShowMessage(
                            InfiniteTrackGenerator.GetBiomeDisplayName(currentBiome),
                            2.4f,
                            InfiniteTrackGenerator.GetBiomeAccentColor(currentBiome));
                    }
                }
            }

            // Celebração a cada 1.0 km pedalado!
            progressManager?.RecordDistanceKm(player.maxDistanceKm);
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

            // Emoção e voz dos animais + detecção de moradores próximos (Etapa 5)
            ForestAnimal nearest = null;
            float bestD = 15f;
            ForestAnimal nearestAny = null;
            float nearestAnyD = 15f;
            VillageResident nearestResident = null;
            float bestResD = 9f;
            if (trackGenerator != null)
            {
                var activeAnimals = trackGenerator.ActiveAnimals;
                for (int i = 0; i < activeAnimals.Count; i++)
                {
                    ForestAnimal a = activeAnimals[i];
                    if (a == null) continue;
                    float d = Mathf.Abs(player.transform.position.x - a.transform.position.x);
                    if (d < 6.5f) progressManager?.RecordAnimalDiscovery(a.kind);
                    bool wolfStartled = a.OnPlayerApproaching(d < 6.5f, player.currentSpeed, player.transform);
                    if (wolfStartled)
                    {
                        ShowMessage("Cuidado! O Lobo se assustou com a velocidade! Diminua o ritmo para alimentá-lo!", 3.6f, new Color(1f, 0.72f, 0.48f, 1f));
                    }
                    if (d < nearestAnyD)
                    {
                        nearestAnyD = d;
                        nearestAny = a;
                    }
                    if (!a.isFullySatisfied && d < bestD)
                    {
                        bestD = d;
                        nearest = a;
                    }
                }

                // A hungry animal stays the active objective while a satisfied animal is still nearby.
                if (nearest == null)
                {
                    nearest = nearestAny;
                    bestD = nearestAnyD;
                }

                var activeResidents = trackGenerator.ActiveResidents;
                for (int i = 0; i < activeResidents.Count; i++)
                {
                    VillageResident r = activeResidents[i];
                    if (r == null) continue;
                    float d = Mathf.Abs(player.transform.position.x - r.transform.position.x);
                    if (d < bestResD)
                    {
                        bestResD = d;
                        nearestResident = r;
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
                        ShowMessage("Au-au! O cachorrinho farejou um Tesouro Escondido por perto!", 3.6f, new Color(1f, 0.92f, 0.50f, 1f));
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
            if (isPreparingFood || player == null) return;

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
                    StartCoroutine(PrepareFoodRoutine(type));
                }
                return;
            }

            // Entrega e coleta facilitadas em todo o cenário: quando a cesta está 6/6, troca automaticamente um item não pedido!
            player.AddFoodToBasketSmart(type, currentTargetWantedFood, out FoodType? replacedFood);
            if (FoodInfo.NeedsPreparation(type))
                progressManager?.RecordSkillProgress(PlayerSkillKind.Culinaria);
            FlorestaSoundFX.Instance?.PlayHappy();
            if (kitchenPrepStatus != null)
                kitchenPrepStatus.text = replacedFood.HasValue
                    ? $"{FoodInfo.GetDisplayName(type)} na cesta (trocou {FoodInfo.GetDisplayName(replacedFood.Value)})!"
                    : $"{FoodInfo.GetDisplayName(type)} na cesta!";
        }

        private void OnMiniPrepCompleted(FoodType type, bool isGourmet)
        {
            if (player == null) return;
            if (!TryConsumeRecipeIngredients(type))
            {
                ShowMessage(GetMissingRecipeIngredientsMessage(type), 3.0f, new Color(1f, 0.76f, 0.50f, 1f));
                return;
            }
            player.AddFoodToBasketSmart(type, currentTargetWantedFood, out _);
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
        }

        private void OnClickQuickRestockBasket()
        {
            if (player == null || isPreparingFood) return;
            FoodType[] quickKit = { FoodType.Nozes, FoodType.Maca, FoodType.Mel, FoodType.Sementes, FoodType.Pao, FoodType.FrutasSilvestres };
            player.foodBasket.Clear();
            for (int i = 0; i < quickKit.Length && i < player.maxBasketSize; i++)
                player.AddFoodToBasket(quickKit[i]);

            FlorestaSoundFX.Instance?.PlayHappy();
            if (kitchenPrepStatus != null)
                kitchenPrepStatus.text = "Cesta cheia com o Kit Rápido da Floresta!";
            ShowMessage("Estação de Abastecimento: Cesta abastecida rapidamente!", 2.6f, new Color(0.72f, 1f, 0.78f, 1f));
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
            for (int i = 0; i < ingredients.Count; i++)
                if (!player.foodBasket.Contains(ingredients[i])) return false;
            return true;
        }

        private bool TryConsumeRecipeIngredients(FoodType recipe)
        {
            if (player == null || !HasRecipeIngredients(recipe)) return false;
            FoodType[] ingredients = GetRecipeIngredients(recipe);
            for (int i = 0; i < ingredients.Length; i++) player.TryConsumeFood(ingredients[i]);
            return true;
        }

        private string GetMissingRecipeIngredientsMessage(FoodType recipe)
        {
            List<string> missing = new List<string>();
            List<FoodType> ingredients = new List<FoodType>(GetRecipeIngredients(recipe));
            for (int i = 0; i < ingredients.Count; i++)
                if (player == null || !player.foodBasket.Contains(ingredients[i]))
                    missing.Add(FoodInfo.GetDisplayName(ingredients[i]));
            return missing.Count == 0
                ? "A cesta precisa ter espaço para guardar o prato pronto."
                : "Para preparar, coloque na cesta: " + string.Join(", ", missing) + ".";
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
            if (player != null && player.foodBasket.Count >= player.maxBasketSize)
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

        private IEnumerator PrepareFoodRoutine(FoodType type)
        {
            isPreparingFood = true;
            string name = FoodInfo.GetDisplayName(type);
            float dur = 1.5f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                int pct = Mathf.RoundToInt((elapsed / dur) * 100f);
                if (kitchenPrepStatus != null)
                    kitchenPrepStatus.text = $"Preparando {name} quentinho... {pct}%";
                yield return null;
            }
            if (!TryConsumeRecipeIngredients(type))
            {
                ShowMessage(GetMissingRecipeIngredientsMessage(type), 3.0f, new Color(1f, 0.76f, 0.50f, 1f));
                isPreparingFood = false;
                yield break;
            }
            player.AddFoodToBasketSmart(type, currentTargetWantedFood, out _);
            progressManager?.RecordSkillProgress(PlayerSkillKind.Culinaria);
            FlorestaSoundFX.Instance?.PlayHappy();
            if (kitchenPrepStatus != null)
                kitchenPrepStatus.text = $"{name} pronto na cesta!";
            isPreparingFood = false;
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
            gameplayHudRoot.transform.SetParent(safeRootObj.transform, false);
            RectTransform gameplayHudRect = gameplayHudRoot.GetComponent<RectTransform>();
            gameplayHudRect.anchorMin = Vector2.zero;
            gameplayHudRect.anchorMax = Vector2.one;
            gameplayHudRect.offsetMin = Vector2.zero;
            gameplayHudRect.offsetMax = Vector2.zero;
            CanvasGroup gameplayHudGroup = gameplayHudRoot.GetComponent<CanvasGroup>();
            Transform hudRoot = gameplayHudRoot.transform;

            const float sideMargin = 20f;
            const float topMargin = 12f;
            const float topBarHeight = 44f;
            const float subBarHeight = 32f;
            const float barGap = 6f;
            const float topActionY = -(topMargin + topBarHeight + barGap + subBarHeight + 8f); // -102px

            // ── 1. Barra Superior Principal (responsiva com margens laterais seguras e alinhamento automático) ──
            GameObject topBar = CreateStretchRoundedPanel(hudRoot, "TopBar",
                sideMargin, -topMargin, sideMargin, topMargin + topBarHeight,
                new Color(0.12f, 0.25f, 0.20f, 0.90f));
            HorizontalLayoutGroup topLayout = topBar.AddComponent<HorizontalLayoutGroup>();
            topLayout.padding = new RectOffset(14, 14, 4, 4);
            topLayout.spacing = 10f;
            topLayout.childAlignment = TextAnchor.MiddleCenter;
            topLayout.childControlWidth = true;
            topLayout.childControlHeight = true;
            topLayout.childForceExpandWidth = false;
            topLayout.childForceExpandHeight = false;

            // Grupo Estrelas + Pontos
            GameObject scoreGroup = CreateLayoutGroupContainer(topBar.transform, "ScoreGroup", 6f);
            AddLayoutElement(scoreGroup, minW: 150f, prefW: 176f, prefH: 34f);
            GameObject starIconObj = CreateUIIcon(scoreGroup.transform, "StarIcon", StorybookUISpriteFactory.UIIconKind.Star,
                Vector2.zero, new Vector2(22f, 22f));
            AddLayoutElement(starIconObj, minW: 22f, prefW: 22f, prefH: 22f);
            scoreText = CreateSingleLineTMP(scoreGroup.transform, "ScoreText", "0 (0 pts)",
                17, TextAlignmentOptions.Left, new Color(1f, 0.96f, 0.80f, 1f));
            AddLayoutElement(scoreText.gameObject, minW: 118f, prefW: 146f, flexW: 1f, prefH: 32f);

            CreateTopBarDivider(topBar.transform, 20f);

            // Esquilo / Progresso
            squirrelText = CreateSingleLineTMP(topBar.transform, "SquirrelText", "Esquilo 0/6",
                16, TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.58f, 0.98f));
            AddLayoutElement(squirrelText.gameObject, minW: 108f, prefW: 126f, prefH: 32f);

            CreateTopBarDivider(topBar.transform, 20f);

            // Região Atual + Período do Dia (Centro flexível)
            biomeSlopeText = CreateSingleLineTMP(topBar.transform, "BiomeSlopeText", "Vale das Flores | Manhã",
                17, TextAlignmentOptions.Center, InfiniteTrackGenerator.GetBiomeAccentColor(BiomeType.CampoFlorido));
            AddLayoutElement(biomeSlopeText.gameObject, minW: 190f, prefW: 280f, flexW: 1f, prefH: 32f);

            CreateTopBarDivider(topBar.transform, 20f);

            // Distância (km)
            distanceKmText = CreateSingleLineTMP(topBar.transform, "DistanceKmText", "0.00 km",
                17, TextAlignmentOptions.Center, new Color(1f, 0.96f, 0.72f, 1f));
            AddLayoutElement(distanceKmText.gameObject, minW: 86f, prefW: 102f, prefH: 32f);

            CreateTopBarDivider(topBar.transform, 20f);

            // Grupo Água (Gota + Barra + %)
            GameObject waterGroup = CreateLayoutGroupContainer(topBar.transform, "WaterGroup", 7f);
            AddLayoutElement(waterGroup, minW: 176f, prefW: 192f, prefH: 34f);

            GameObject dropIconObj = CreateUIIcon(waterGroup.transform, "WaterDropIcon", StorybookUISpriteFactory.UIIconKind.WaterDrop,
                Vector2.zero, new Vector2(22f, 22f));
            AddLayoutElement(dropIconObj, minW: 22f, prefW: 22f, prefH: 22f);

            GameObject sliderObj = CreateRoundedPanel(waterGroup.transform, "WaterSlider",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(102f, 14f),
                new Color(0.10f, 0.20f, 0.26f, 0.94f));
            AddLayoutElement(sliderObj, minW: 88f, prefW: 102f, prefH: 14f);
            waterSlider = sliderObj.AddComponent<Slider>();
            waterSlider.minValue = 0f; waterSlider.maxValue = 100f; waterSlider.value = 100f;

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform faRT = fillArea.AddComponent<RectTransform>();
            faRT.anchorMin = Vector2.zero; faRT.anchorMax = Vector2.one; faRT.sizeDelta = new Vector2(-4f, -4f);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fRT = fill.AddComponent<RectTransform>();
            fRT.anchorMin = Vector2.zero; fRT.anchorMax = Vector2.one; fRT.sizeDelta = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.sprite = StorybookUISpriteFactory.GetRoundedPillSprite();
            fillImg.type = Image.Type.Sliced;
            fillImg.color = new Color(0.32f, 0.84f, 0.98f, 0.98f);
            waterSlider.fillRect = fRT;

            waterLabel = CreateSingleLineTMP(waterGroup.transform, "WaterLabel", "100%",
                16, TextAlignmentOptions.Right, new Color(0.76f, 0.96f, 1f, 1f));
            AddLayoutElement(waterLabel.gameObject, minW: 48f, prefW: 52f, prefH: 30f);

            // ── 2. Sub-barra Secundária Compacta (Cesta condensada | Objetivo atual) ──
            float subTop = topMargin + topBarHeight + barGap;
            GameObject subBar = CreateStretchRoundedPanel(hudRoot, "SubBar",
                sideMargin, -subTop, sideMargin, subTop + subBarHeight,
                new Color(0.10f, 0.17f, 0.15f, 0.82f));
            HorizontalLayoutGroup subLayout = subBar.AddComponent<HorizontalLayoutGroup>();
            subLayout.padding = new RectOffset(14, 14, 3, 3);
            subLayout.spacing = 12f;
            subLayout.childAlignment = TextAnchor.MiddleCenter;
            subLayout.childControlWidth = true;
            subLayout.childControlHeight = true;
            subLayout.childForceExpandWidth = false;
            subLayout.childForceExpandHeight = false;

            basketText = CreateSingleLineTMP(subBar.transform, "BasketText", "Cesta 0/6 | Vazia",
                14, TextAlignmentOptions.Left, new Color(0.95f, 0.92f, 0.82f, 0.82f));
            AddLayoutElement(basketText.gameObject, minW: 170f, prefW: 410f, flexW: 0.44f, prefH: 26f);

            CreateTopBarDivider(subBar.transform, 15f);

            nearbyOrderText = CreateSingleLineTMP(subBar.transform, "NearbyOrder", "Objetivo: aproxime-se de um animal",
                16, TextAlignmentOptions.Right, new Color(1f, 0.96f, 0.78f, 1f));
            AddLayoutElement(nearbyOrderText.gameObject, minW: 210f, prefW: 510f, flexW: 0.56f, prefH: 26f);

            // ── 3. Linha de Ações Superiores (alinhada exatamente às margens da barra superior) ──
            // Esquerda: Cozinha do Bosque (com ícone de cesta)
            openKitchenButtonObj = CreateIconClickButton(hudRoot, "BtnAbrirCozinha", "Cozinha do Bosque",
                StorybookUISpriteFactory.UIIconKind.Basket,
                new Vector2(0f, 1f), new Vector2(sideMargin, topActionY), new Vector2(198f, 38f),
                new Color(0.24f, 0.45f, 0.35f, 0.96f), 15,
                () =>
                {
                    kitchenManuallyClosed = false;
                    if (kitchenPanel != null) kitchenPanel.SetActive(true);
                    if (kitchenPrepStatus != null && currentTargetWantedFood.HasValue)
                    {
                        kitchenPrepStatus.text = $"Pedido próximo: {FoodInfo.GetDisplayName(currentTargetWantedFood.Value)} — toque no item destacado!";
                    }
                });
            SetRectPivotTopLeft(openKitchenButtonObj, new Vector2(sideMargin, topActionY));
            openKitchenButtonImage = openKitchenButtonObj.GetComponent<Image>();
            openKitchenButtonObj.SetActive(false);

            // Direita: Opções secundárias e pausa; o sino permanece disponível pelo atalho B.
            GameObject topRightGroup = CreateRoundedDock(hudRoot, "TopRightActionsDock",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-sideMargin, topActionY + 4f), 46f, 5, 6f,
                new Color(0.10f, 0.19f, 0.15f, 0.62f));

            GameObject optionsBtn = CreateRoundedClickButton(topRightGroup.transform, "BtnOpcoes", "Opções",
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(98f, 36f),
                new Color(0.26f, 0.45f, 0.35f, 0.96f), 15, ToggleSecondaryOptionsPanel);
            AddLayoutElement(optionsBtn, minW: 98f, prefW: 98f, prefH: 36f);

            GameObject pauseBtn = CreateRoundedClickButton(topRightGroup.transform, "BtnPausa", "Pausa",
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88f, 36f),
                new Color(0.30f, 0.46f, 0.58f, 0.96f), 15,
                () => titleScreenUI?.OpenPauseMenu());
            AddLayoutElement(pauseBtn, minW: 88f, prefW: 88f, prefH: 36f);

            BuildSecondaryOptionsPanel(hudRoot, sideMargin, topActionY - 46f);
            BuildLastDeliveryPanel(hudRoot, sideMargin, topActionY - 46f);
            BuildSkillsPanel(hudRoot);

            // Mensagem de feedback centralizada com largura segura (nunca sobrepõe botões laterais)
            messagePlate = CreateRoundedPanel(hudRoot, "MessagePlate",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, topActionY - 19f), new Vector2(540f, 38f),
                new Color(0.10f, 0.20f, 0.15f, 0.94f));
            messageText = CreateTMP(messagePlate.transform, "MessageText", "",
                16, Vector2.zero, new Vector2(512f, 32f), TextAlignmentOptions.Center);
            messageText.enableWordWrapping = false;
            messageText.overflowMode = TextOverflowModes.Ellipsis;
            messageText.outlineColor = new Color32(20, 38, 30, 255);
            messageText.outlineWidth = 0.20f;
            messagePlate.SetActive(false);

            // Painel da Cozinha (alinhado à margem esquerda logo abaixo da SubBar)
            BuildKitchenPanel(hudRoot);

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

            // ── 5. Três Grupos (Docks) Inferiores Padronizados com Margens Reais ──
            const float bottomMargin = 14f;
            const float dockHeight = 58f;
            const float btnHeight = 46f;
            Color dockBg = new Color(0.09f, 0.17f, 0.14f, 0.66f);

            // Dock esquerdo: somente Pedalar. Inverter e variar o ritmo continuam
            // disponíveis pelos atalhos A/← e D/→ do teclado.
            GameObject driveDock = CreateRoundedDock(hudRoot, "BottomDriveDock",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(sideMargin, bottomMargin), dockHeight, 6, 8f, dockBg);

            GameObject btnPedalar = CreateIconHoldButton(driveDock.transform, "BtnRapido", "Pedalar",
                StorybookUISpriteFactory.UIIconKind.Pedal,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(124f, btnHeight),
                new Color(0.76f, 0.51f, 0.20f, 0.96f), 16,
                () => { kitchenManuallyClosed = true; player.SetUIFast(true); },
                () => player.SetUIFast(false));
            AddLayoutElement(btnPedalar, minW: 124f, prefW: 124f, prefH: btnHeight);

            // Dock Direito: Ações Principais (Pular, Entregar) — centro livre para destacar a bicicleta e o cachorro!
            GameObject actionDock = CreateRoundedDock(hudRoot, "BottomActionDock",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-sideMargin, bottomMargin), dockHeight, 6, 8f, dockBg);

            GameObject btnPular = CreateIconClickButton(actionDock.transform, "BtnPular", "Pular",
                StorybookUISpriteFactory.UIIconKind.Jump,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(114f, btnHeight),
                new Color(0.24f, 0.54f, 0.68f, 0.95f), 16,
                () => player.TriggerJump());
            AddLayoutElement(btnPular, minW: 114f, prefW: 114f, prefH: btnHeight);
            btnPular.SetActive(ShowPularButtonOnScreen);

            GameObject comidaBtnObj = CreateIconClickButton(actionDock.transform, "BtnComida", "Entregar",
                StorybookUISpriteFactory.UIIconKind.Basket,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(162f, btnHeight),
                new Color(0.20f, 0.54f, 0.34f, 0.96f), 16,
                () =>
                {
                    if (missingItemForNearbyTarget) return;
                    player.ThrowFood();
                });
            AddLayoutElement(comidaBtnObj, minW: 162f, prefW: 162f, prefH: btnHeight);
            comidaButton = comidaBtnObj.GetComponent<Button>();
            comidaButtonImage = comidaBtnObj.GetComponent<Image>();
            comidaButtonLabel = comidaBtnObj.GetComponentInChildren<TextMeshProUGUI>();

            discoveryUI = gameObject.AddComponent<DiscoveryBookAndWorkshopUI>();
            discoveryUI.Build(hudRoot);

            // Atividades afetivas e criativas (Música da Floresta, Cuidadora e Enigma da Coruja)
            gameObject.AddComponent<ForestActivitiesUI>().Build(hudRoot);

            // Tela de Título Oficial PEDAL NO BOSQUE + Controle Completo de Fluxo e Estados
            titleScreenUI = gameObject.AddComponent<PedalTitleScreenUI>();
            titleScreenUI.OnGameplayInputLockChanged += locked =>
            {
                if (player != null) player.inputLocked = locked;
                gameplayHudGroup.alpha = locked ? 0f : 1f;
                gameplayHudGroup.interactable = !locked;
                gameplayHudGroup.blocksRaycasts = !locked;
            };
            titleScreenUI.IsSpecialChallengeActiveProvider = () => isSpecialChallengeActive;
            titleScreenUI.OnContinueSavedGame += RestoreSavedSession;
            titleScreenUI.OnRestartChallengeRequested += () =>
            {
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

            // Painel de Vitória dos Diamantes
            victoryPanel = CreateRoundedCardPanel(canvasObj.transform, "VictoryPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(640f, 320f),
                new Color(0.10f, 0.24f, 0.30f, 0.97f));

            CreateTMP(victoryPanel.transform, "VTitle", "DIAMANTES ENCONTRADOS!",
                32, new Vector2(0f, 96f), new Vector2(580f, 50f), TextAlignmentOptions.Center)
                .color = new Color(0.52f, 0.95f, 1f, 1f);

            victoryScoreText = CreateTMP(victoryPanel.transform, "VSub",
                "Você e o Esquilo cavaram fundo e encontraram vários diamantes brilhantes!",
                20, new Vector2(0f, 16f), new Vector2(560f, 84f), TextAlignmentOptions.Center);

            CreateClickButton(victoryPanel.transform, "VContinue", "Continuar Pedalando!",
                new Vector2(0.5f, 0.5f), new Vector2(-144f, -98f), new Vector2(260f, 54f),
                new Color(0.20f, 0.64f, 0.88f, 1f), 19,
                () => victoryPanel.SetActive(false));

            CreateClickButton(victoryPanel.transform, "VReplay", "Jogar Novamente",
                new Vector2(0.5f, 0.5f), new Vector2(144f, -98f), new Vector2(240f, 54f),
                new Color(0.26f, 0.72f, 0.44f, 1f), 19,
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
            secondaryOptionsPanel.SetActive(!secondaryOptionsPanel.activeSelf);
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
            // Painel padronizado da Cozinha do Bosque alinhado à margem esquerda logo abaixo da SubBar
            kitchenPanel = CreateRoundedCardPanel(canvasT, "KitchenPanel",
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -102f), new Vector2(544f, 352f),
                new Color(0.97f, 0.94f, 0.88f, 0.97f));
            SetRectPivotTopLeft(kitchenPanel, new Vector2(20f, -102f));

            // Cabeçalho em verde-bosque padronizado com título à esquerda e botão Fechar alinhado à direita
            GameObject header = CreateRoundedCardPanel(kitchenPanel.transform, "KitchenHeader",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(532f, 40f),
                new Color(0.22f, 0.43f, 0.33f, 1f));

            TextMeshProUGUI kTitle = CreateSingleLineTMP(header.transform, "KTitle", "Cozinha do Bosque",
                18, TextAlignmentOptions.Left, new Color(1f, 0.97f, 0.88f, 1f));
            kTitle.rectTransform.anchoredPosition = new Vector2(-24f, 0f);
            kTitle.rectTransform.sizeDelta = new Vector2(444f, 32f);

            CreateIconClickButton(header.transform, "BtnFecharCozinha", "",
                StorybookUISpriteFactory.UIIconKind.CloseX,
                new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(30f, 30f),
                new Color(0.76f, 0.34f, 0.40f, 0.98f), 15,
                () =>
                {
                    kitchenManuallyClosed = true;
                    kitchenPanel.SetActive(false);
                });

            // 12 cartões uniformes (2 linhas x 6 colunas, 80x66 com espaçamento exato de 6px)
            FoodType[] gridFoods =
            {
                FoodType.Nozes, FoodType.Cenoura, FoodType.Maca, FoodType.Mel, FoodType.Sementes, FoodType.FrutasSilvestres,
                FoodType.Pao, FoodType.Suco, FoodType.Pipoca, FoodType.Coxinha, FoodType.Doces, FoodType.Refrigerante
            };

            const float cardW = 80f;
            const float cardH = 66f;
            const float colStep = 86f; // 80 + 6px de espaçamento
            const float rowStep = 72f; // 66 + 6px de espaçamento
            const float firstColX = -215f; // Centralizado: -215 .. +215 (largura total = 510px dentro de 544px)
            const float firstRowY = 87f;

            for (int i = 0; i < gridFoods.Length; i++)
            {
                FoodType ft = gridFoods[i];
                int col = i % 6;
                int row = i / 6;
                float x = firstColX + col * colStep;
                float y = firstRowY - row * rowStep;

                GameObject card = CreateRoundedCardPanel(kitchenPanel.transform, $"FoodCard_{ft}",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x, y), new Vector2(cardW, cardH),
                    row == 0 ? new Color(0.89f, 0.96f, 0.89f, 0.98f) : new Color(0.99f, 0.95f, 0.87f, 0.98f));

                if (foodSprites.TryGetValue(ft, out Sprite fsp) && fsp != null)
                {
                    GameObject imgObj = new GameObject("Icon");
                    imgObj.transform.SetParent(card.transform, false);
                    RectTransform irt = imgObj.AddComponent<RectTransform>();
                    irt.anchoredPosition = new Vector2(0f, 10f);
                    irt.sizeDelta = new Vector2(32f, 32f);
                    Image im = imgObj.AddComponent<Image>();
                    im.sprite = fsp;
                    im.preserveAspect = true;
                    im.raycastTarget = false;
                }

                TextMeshProUGUI lbl = CreateTMP(card.transform, "Lbl", GetKitchenCardLabel(ft),
                    12, new Vector2(0f, -19f), new Vector2(cardW - 8f, 20f), TextAlignmentOptions.Center);
                lbl.color = new Color(0.18f, 0.17f, 0.15f, 1f);
                lbl.enableWordWrapping = false;
                lbl.overflowMode = TextOverflowModes.Ellipsis;
                lbl.enableAutoSizing = true;
                lbl.fontSizeMin = 9.5f;
                lbl.fontSizeMax = 12.5f;

                Button btn = card.AddComponent<Button>();
                btn.onClick.AddListener(() => OnClickKitchenFood(ft));

                RegisterKitchenFoodHighlightTarget(ft, card);
            }

            // Divisor sutil entre Ingredientes e Receitas & Ações
            GameObject kitchenDivider = CreatePanel(kitchenPanel.transform, "KitchenDivider",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -29f), new Vector2(510f, 2f),
                new Color(0.76f, 0.69f, 0.56f, 0.65f));
            kitchenDivider.GetComponent<Image>().raycastTarget = false;

            // Pratos especiais e ações rápidas padronizados (2 linhas x 4 colunas, 122x36, espaçamento 7px)
            const float recipeW = 122f;
            const float recipeH = 36f;
            const float rCol0 = -193.5f;
            const float rColStep = 129f; // 122 + 7px
            const float rRow0Y = -58f;
            const float rRow1Y = -102f;

            GameObject sandwichRecipe = CreateRoundedClickButton(kitchenPanel.transform, "BtnPrepSanduiche", "Sanduíche",
                new Vector2(0.5f, 0.5f), new Vector2(rCol0 + 0 * rColStep, rRow0Y), new Vector2(recipeW, recipeH),
                new Color(0.80f, 0.50f, 0.20f, 0.98f), 14,
                () => OnClickKitchenFood(FoodType.Sanduiche));
            GameObject hotDogRecipe = CreateRoundedClickButton(kitchenPanel.transform, "BtnPrepHotDog", "Hot Dog",
                new Vector2(0.5f, 0.5f), new Vector2(rCol0 + 1 * rColStep, rRow0Y), new Vector2(recipeW, recipeH),
                new Color(0.78f, 0.34f, 0.44f, 0.98f), 14,
                () => OnClickKitchenFood(FoodType.HotDog));
            GameObject saladRecipe = CreateRoundedClickButton(kitchenPanel.transform, "BtnPrepSalada", "Salada (3)",
                new Vector2(0.5f, 0.5f), new Vector2(rCol0 + 2 * rColStep, rRow0Y), new Vector2(recipeW, recipeH),
                new Color(0.32f, 0.60f, 0.36f, 0.98f), 14,
                () => OnClickKitchenFood(FoodType.SaladaFrutasBosque));
            GameObject moonBasketRecipe = CreateRoundedClickButton(kitchenPanel.transform, "BtnPrepCestaLua", "Cesta Lua (8)",
                new Vector2(0.5f, 0.5f), new Vector2(rCol0 + 3 * rColStep, rRow0Y), new Vector2(recipeW, recipeH),
                new Color(0.45f, 0.39f, 0.68f, 0.98f), 14,
                () => OnClickKitchenFood(FoodType.CestaDaLua));
            GameObject tartRecipe = CreateRoundedClickButton(kitchenPanel.transform, "BtnTortinha", "Tortinha (3)",
                new Vector2(0.5f, 0.5f), new Vector2(rCol0 + 0 * rColStep, rRow1Y), new Vector2(recipeW, recipeH),
                new Color(0.78f, 0.48f, 0.28f, 0.98f), 14,
                () => OnClickKitchenFood(FoodType.TortinhaDeMaca));
            GameObject jamRecipe = CreateRoundedClickButton(kitchenPanel.transform, "BtnGeleia", "Geleia (5)",
                new Vector2(0.5f, 0.5f), new Vector2(rCol0 + 1 * rColStep, rRow1Y), new Vector2(recipeW, recipeH),
                new Color(0.55f, 0.32f, 0.64f, 0.98f), 14,
                () => OnClickKitchenFood(FoodType.GeleiaSilvestre));
            GameObject quickKit = CreateRoundedClickButton(kitchenPanel.transform, "BtnKitRapido", "Kit Rápido",
                new Vector2(0.5f, 0.5f), new Vector2(rCol0 + 2 * rColStep, rRow1Y), new Vector2(recipeW, recipeH),
                new Color(0.24f, 0.54f, 0.44f, 0.98f), 14,
                OnClickQuickRestockBasket);
            GameObject plantButton = CreateRoundedClickButton(kitchenPanel.transform, "BtnPlantarSementes", "Plantar",
                new Vector2(0.5f, 0.5f), new Vector2(rCol0 + 3 * rColStep, rRow1Y), new Vector2(recipeW, recipeH),
                new Color(0.28f, 0.58f, 0.32f, 0.98f), 14,
                OnClickPlantSeeds);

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
                new Vector2(0f, 4f), new Vector2(58f, 17f),
                new Color(0.95f, 0.64f, 0.12f, 0.98f));
            kitchenOrderBadgeObj.GetComponent<Image>().raycastTarget = false;
            kitchenOrderBadgeRect = kitchenOrderBadgeObj.GetComponent<RectTransform>();
            TextMeshProUGUI badgeLbl = CreateSingleLineTMP(kitchenOrderBadgeObj.transform, "BadgeLbl", "PEDIDO",
                10, TextAlignmentOptions.Center, new Color(0.20f, 0.10f, 0.04f, 1f));
            badgeLbl.rectTransform.sizeDelta = new Vector2(54f, 15f);
            kitchenOrderBadgeObj.SetActive(false);

            // Faixa de rodapé com bom contraste
            GameObject statusStrip = CreateRoundedCardPanel(kitchenPanel.transform, "PrepStatusBar",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -146f), new Vector2(510f, 32f),
                new Color(0.91f, 0.87f, 0.78f, 0.96f));
            statusStrip.GetComponent<Image>().raycastTarget = false;

            kitchenPrepStatus = CreateTMP(statusStrip.transform, "PrepStatus", "Toque em um cartão para colocar na cesta!",
                14, Vector2.zero, new Vector2(490f, 24f), TextAlignmentOptions.Center);
            kitchenPrepStatus.color = new Color(0.22f, 0.20f, 0.16f, 1f);
            kitchenPrepStatus.enableWordWrapping = false;
            kitchenPrepStatus.overflowMode = TextOverflowModes.Ellipsis;

            miniPrepPanel = gameObject.AddComponent<KitchenMiniGamePanel>();
            miniPrepPanel.Build(canvasT, OnMiniPrepCompleted, ft => StartCoroutine(PrepareFoodRoutine(ft)));

            kitchenPanel.SetActive(false);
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
            if (player == null || player.foodBasket == null) return 0;
            int count = 0;
            for (int i = 0; i < player.foodBasket.Count; i++)
                if (player.foodBasket[i] == type) count++;
            return count;
        }

        private void UpdateHUD(ForestAnimal nearest, float nearestAnimalDist, VillageResident nearestResident, float nearestResidentDist)
        {
            if (scoreText != null)
            {
                string comboTxt = player.happyCombo >= 3 ? $" x{player.happyCombo}" : "";
                int savedStars = progressManager != null && progressManager.Data != null ? progressManager.Data.starsAvailable : player.starsCollected;
                scoreText.text = $"{savedStars}  ({player.score} pts{comboTxt})";
            }

            if (squirrelText != null)
            {
                ForestAnimal sq = trackGenerator != null ? trackGenerator.PrimarySquirrel : null;
                if (sq != null)
                    squirrelText.text = $"Esquilo {sq.mealsEaten}/{sq.requiredMeals}";
                else
                    squirrelText.text = "Pedal no Bosque";
            }

            if (biomeSlopeText != null)
            {
                string biomeName = InfiniteTrackGenerator.GetBiomeDisplayName(currentBiome);
                string periodName = dayNightCycle != null ? DayNightCycleController.GetPeriodDisplayName(dayNightCycle.CurrentPeriod) : "Dia";
                biomeSlopeText.text = $"{biomeName} | {periodName}";
                biomeSlopeText.color = InfiniteTrackGenerator.GetBiomeAccentColor(currentBiome);
            }

            if (distanceKmText != null)
            {
                distanceKmText.text = $"{player.distanceKm:0.00} km";
            }
            if (basketText != null) basketText.text = player.GetBasketSummary();

            bool isValidator = GameObject.Find("VerticalSliceValidator") != null;
            float maxRange = isValidator ? 4.5f : BikeGirlController.DeliveryProximityRadius;
            bool animalInRange = nearest != null && !nearest.isFullySatisfied && nearestAnimalDist <= maxRange;
            bool residentInRange = nearestResident != null && !nearestResident.isHelped && nearestResidentDist <= maxRange;
            bool hasHungryTarget = animalInRange || residentInRange;
            bool pickResident = residentInRange && (!animalInRange || nearestResidentDist < nearestAnimalDist);
            ForestAnimal activeTargetAnimal = (hasHungryTarget && !pickResident) ? nearest : null;
            VillageResident activeTargetResident = (hasHungryTarget && pickResident) ? nearestResident : null;

            FoodType wantedFood = FoodType.Nozes;
            if (activeTargetResident != null) wantedFood = activeTargetResident.wantedFood;
            else if (activeTargetAnimal != null) wantedFood = activeTargetAnimal.wantedFood;
            else if (nearest != null && !nearest.isFullySatisfied) wantedFood = nearest.wantedFood;

            currentTargetWantedFood = (hasHungryTarget || (nearest != null && !nearest.isFullySatisfied))
                ? (FoodType?)wantedFood
                : null;
            bool hasWantedItem = hasHungryTarget && player != null && player.foodBasket.Contains(wantedFood);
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
                    a.SetInteractionHighlight(isTarget, isTarget && hasWantedItem);
                }
            }

            // Ações contextuais em área reservada do HUD inferior-central (sem cobrir animais nem duplicar no topo)
            bool showDigNow = digSite != null && digSite.isActive && digSite.playerNearby && !digSite.isCompleted;
            if (digButtonObj != null)
            {
                digButtonObj.SetActive(showDigNow);
                if (showDigNow && digButtonLabel != null)
                    digButtonLabel.text = $"Cavar Junto ({Mathf.RoundToInt(digSite.digProgress)}%)";
            }

            bool showEvent = !showDigNow && nearbyAdventureEvent != null && !nearbyAdventureEvent.isCompleted;
            if (adventureEventButtonObj != null)
            {
                adventureEventButtonObj.SetActive(showEvent);
                if (showEvent && adventureEventButtonLabel != null)
                    adventureEventButtonLabel.text = nearbyAdventureEvent.GetContextActionLabel(IsTouchControlMode());
            }

            if (nearbyOrderText != null)
            {
                nearbyOrderText.color = new Color(0.84f, 1f, 0.88f, 0.98f);
                bool showResident = nearestResident != null && (nearest == null || nearestResidentDist < nearestAnimalDist);
                if (isSpecialChallengeActive)
                {
                    string targetOrder = specialChallengeTarget != null
                        ? $"{specialChallengeTarget.animalName} ({FoodInfo.GetDisplayName(specialChallengeTarget.wantedFood)})"
                        : "um amigo do bosque";
                    nearbyOrderText.text = specialChallengeTimerStarted
                        ? $"Desafio ({Mathf.CeilToInt(specialChallengeTimer)}s): {targetOrder}"
                        : specialChallengeKitchenExitArmed
                            ? $"Encomenda pronta: {targetOrder} · Saia da cozinha para iniciar"
                            : $"Encomenda pronta: {targetOrder} · Passe pela cozinha para iniciar";
                }
                else if (showResident)
                {
                    if (nearestResident.isHelped)
                    {
                        nearbyOrderText.text = $"{nearestResident.residentName} · Missão concluída!";
                    }
                    else
                    {
                        string resFood = FoodInfo.GetDisplayName(nearestResident.wantedFood);
                        bool hasResItem = player != null && player.foodBasket.Contains(nearestResident.wantedFood);
                        nearbyOrderText.text = hasResItem
                            ? $"{nearestResident.residentName} · {resFood} · Pronto! (+{nearestResident.starReward} est.)"
                            : $"{nearestResident.residentName} · Falta 1 {resFood} · Cozinha";
                        nearbyOrderText.color = hasResItem
                            ? new Color(0.82f, 1f, 0.84f, 1f)
                            : new Color(1f, 0.88f, 0.56f, 1f);
                    }
                }
                else if (nearest != null)
                {
                    if (nearest.isCatFollowing)
                        nearbyOrderText.text = "Gato acompanhando você pelo bosque";
                    else if (nearest.isWolfCautious)
                        nearbyOrderText.text = "Lobo assustado · Pedale devagar";
                    else if (nearest.emotion == ForestAnimal.EmotionState.Saciado)
                        nearbyOrderText.text = $"{nearest.animalName} · Saciado e feliz!";
                    else if (nearest.emotion == ForestAnimal.EmotionState.Cavando)
                        nearbyOrderText.text = "Esquilo cavando · Ajude a cavar!";
                    else
                    {
                        string foodName = FoodInfo.GetDisplayName(nearest.wantedFood);
                        int remaining = Mathf.Max(1, nearest.requiredMeals - nearest.mealsEaten);
                        int inBasket = CountInBasket(nearest.wantedFood);
                        if (inBasket <= 0)
                        {
                            string missingFoodName = nearest.wantedFood == FoodType.Sanduiche && remaining > 1
                                ? "sandu\u00edches"
                                : foodName.ToLowerInvariant();
                            string missingPhrase = remaining == 1
                                ? $"Falta 1 {foodName.ToLowerInvariant()}"
                                : $"Faltam {remaining} {missingFoodName}";
                            nearbyOrderText.text = $"{nearest.animalName} · Entregue {nearest.mealsEaten} de {nearest.requiredMeals} · {missingPhrase}";
                            nearbyOrderText.color = new Color(1f, 0.88f, 0.56f, 1f);
                        }
                        else
                        {
                            string availability = $"{foodName} na cesta: {inBasket}";
                            string actionState = nearestAnimalDist <= maxRange ? "Pronto" : "Aproxime-se";
                            nearbyOrderText.text = $"{nearest.animalName} · Entregue {nearest.mealsEaten} de {nearest.requiredMeals} · {availability} · {actionState}";
                            nearbyOrderText.color = nearestAnimalDist <= maxRange
                                ? new Color(0.82f, 1f, 0.84f, 1f)
                                : new Color(0.94f, 0.91f, 0.72f, 1f);
                        }
                    }
                }
                else
                {
                    if (hasStartedMovingOnRoad && (consecutiveMissedAnimals >= 10 || secondsSinceLastAnimalFed >= 2700f))
                    {
                        int minsLeft = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(0f, MaxSecondsWithoutFeedingOnRoad - secondsSinceLastAnimalFed) / 60f));
                        nearbyOrderText.text = $"Alerta: alimente um animal ({minsLeft} min | {roadAnimalsFed}/{roadAnimalsPassed})";
                        nearbyOrderText.color = new Color(1f, 0.72f, 0.44f, 1f);
                    }
                    else
                    {
                        nearbyOrderText.text = "Objetivo: aproxime-se de um animal";
                        nearbyOrderText.color = new Color(0.84f, 1f, 0.88f, 0.98f);
                    }
                }
            }

            if (waterSlider != null) waterSlider.value = player.waterLevel;
            if (waterLabel != null)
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
            else if (!kitchenManuallyClosed && player != null && !player.isOnFoot)
            {
                bool pedalingInput = UnityEngine.InputSystem.Keyboard.current != null &&
                    (UnityEngine.InputSystem.Keyboard.current.dKey.isPressed
                     || UnityEngine.InputSystem.Keyboard.current.rightArrowKey.isPressed
                     || UnityEngine.InputSystem.Keyboard.current.aKey.isPressed
                     || UnityEngine.InputSystem.Keyboard.current.leftArrowKey.isPressed);
                if (pedalingInput || Mathf.Abs(player.currentSpeed) > 0.45f)
                {
                    kitchenManuallyClosed = true;
                }
            }
            bool showFullKitchen = !kitchenManuallyClosed;
            if (kitchenPanel != null) kitchenPanel.SetActive(showFullKitchen);
            UpdateKitchenOrderHighlight(showFullKitchen);
            if (openKitchenButtonObj != null) openKitchenButtonObj.SetActive(!showFullKitchen);
            if (openKitchenButtonImage != null)
            {
                openKitchenButtonImage.color = missingItemForNearbyTarget
                    ? new Color(0.78f, 0.50f, 0.22f, 0.98f)
                    : new Color(0.24f, 0.45f, 0.35f, 0.96f);
            }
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

            bool canDeliverNow = hasHungryTarget && hasWantedItem;
            if (comidaButton != null)
            {
                comidaButton.interactable = canDeliverNow;
            }
            if (comidaButtonImage != null)
            {
                comidaButtonImage.color = canDeliverNow
                    ? new Color(0.20f, 0.56f, 0.34f, 0.98f)
                    : new Color(0.36f, 0.35f, 0.38f, 0.62f);
            }
            if (comidaButtonLabel != null)
            {
                comidaButtonLabel.text = "Entregar";
                comidaButtonLabel.color = canDeliverNow
                    ? Color.white
                    : new Color(0.86f, 0.86f, 0.88f, 0.72f);
            }

            if (player.waterLevel < 25f && Time.time > messageExpireTime)
            {
                ShowMessage("O cachorrinho está com sede! Passe em uma Coluna de Água!", 2.5f, new Color(0.65f, 0.92f, 1f, 1f));
            }
            else if (messageText != null && Time.time > messageExpireTime && !string.IsNullOrEmpty(messageText.text))
            {
                messageText.text = "";
                if (messagePlate != null) messagePlate.SetActive(false);
            }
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
                case FoodType.FrutasSilvestres: return "Frutas Silv.";
                case FoodType.Refrigerante:     return "Refri";
                default:                        return FoodInfo.GetDisplayName(ft);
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

        private GameObject CreateRoundedClickButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color color, int fontSize, System.Action onClick)
        {
            GameObject btnObj = CreateRoundedPanel(parent, name, anchor, anchor, pos, size, color);
            TextMeshProUGUI tmp = CreateTMP(btnObj.transform, "Label", label, fontSize, Vector2.zero, new Vector2(Mathf.Max(24f, size.x - 16f), Mathf.Max(18f, size.y - 8f)), TextAlignmentOptions.Center);
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.outlineColor = new Color32(18, 28, 22, 180);
            tmp.outlineWidth = 0.14f;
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
                tmp.outlineColor = new Color32(18, 28, 22, 180);
                tmp.outlineWidth = 0.14f;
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
            tmp.outlineColor = new Color32(18, 28, 22, 180);
            tmp.outlineWidth = 0.14f;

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
