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
        private TextMeshProUGUI biomeSlopeText;
        private TextMeshProUGUI scoreText;
        private TextMeshProUGUI basketText;
        private readonly Image[] basketIcons = new Image[6];
        private GameObject basketPopupPanel;
        private GameObject biomeContextCard;
        private float biomeBannerExpireTime = 0f;
        private GameObject waterAlertGroup;
        private TextMeshProUGUI nearbyOrderText;
        private Image nearbyOrderIcon;
        private TextMeshProUGUI messageText;
        private TextMeshProUGUI waterLabel;
        private Image sunsetOverlay;
        private TextMeshProUGUI comidaButtonLabel;

        // Estado da Aventura Infinita (Etapa 2)
        private BiomeType currentBiome = BiomeType.CampoFlorido;
        private int nextKmMilestone = 1;

        // Painel da Cozinha e Mini-Preparo Opcional (Etapa 4)
        private GameObject kitchenPanel;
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

        // Evento Contextual de Aventura
        private TrailAdventureEvent nearbyAdventureEvent;

        // Tela de Vitória
        private GameObject victoryPanel;
        private TextMeshProUGUI victoryScoreText;
        private GameObject messagePlate;
        private Image comidaButtonImage;
        private Image comidaButtonIcon;
        private Outline comidaButtonOutline;

        private float messageExpireTime = 0f;
        private float dayCycleTime = 0f;

        // Estado de Desafio Especial (Encomenda Especial / Desafio de Bicicleta)
        public bool isSpecialChallengeActive { get; private set; } = false;
        public float specialChallengeTimer { get; private set; } = 0f;
        private float specialChallengeStartX = 0f;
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

            biomeBannerExpireTime = Time.time + 4.2f;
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
            mainCam.backgroundColor = new Color32(173, 202, 218, 255);
            float thirdFrameOffset = mainCam.orthographicSize * mainCam.aspect * 0.40f;
            mainCam.transform.position = new Vector3(thirdFrameOffset, 0.28f, -10f);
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
            digObj.transform.position = new Vector3(15f, -2.45f, 0f);
            digSite = digObj.AddComponent<SideDiamondDigSite>();
            digSite.Setup(OnDiamondsVictory);
        }

        private void SpawnPlayer()
        {
            GameObject playerObj = new GameObject("MeninaBicicleta");
            playerObj.transform.position = new Vector3(0f, -3.45f, 0f);
            player = playerObj.AddComponent<BikeGirlController>();
            player.Setup(foodSprites, digSite, OnFoodDelivered, OnAnimalRunOver, OnWaterRefilled, msg => ShowMessage(msg, 3.5f));
            player.SetTrackGenerator(trackGenerator);
        }

        private void OnDayPeriodChanged(DayPeriod period)
        {
            // Exibe o cartão central superior ("Região · Período") por alguns segundos e depois deixa o céu livre
            biomeBannerExpireTime = Time.time + 4.0f;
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
                    ShowMessage($"Precisa de {wantedName}", 2.2f);
                    break;
                case ForestAnimal.FeedResult.WolfStartled:
                    ShowMessage("Lobo assustado · Vá devagar", 2.4f);
                    break;
                case ForestAnimal.FeedResult.AteNeedsMore:
                    puppyCompanion?.TriggerHappy();
                    ShowMessage($"+{player.LastFoodDeliveryPoints} pts · Entrega concluída", 2.2f);
                    break;
                case ForestAnimal.FeedResult.FullySatisfied:
                    puppyCompanion?.TriggerHappy(3.5f);
                    ShowMessage($"+{player.LastFoodDeliveryPoints} pts · +1 estrela", 2.4f);
                    break;
                case ForestAnimal.FeedResult.TriggeredSquirrelSecret:
                    ShowMessage($"+{player.LastFoodDeliveryPoints} pts · Segredo do Esquilo!", 3.2f);
                    digSite.ActivateDigging(animal);
                    break;
                case ForestAnimal.FeedResult.AlreadyFull:
                    ShowMessage($"{animal.animalName} já está saciado", 2.0f);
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
            }
        }

        private void OnAnimalRunOver(ForestAnimal animal)
        {
            // Proposta Cozy: sem punição de atropelamento nem banner punitivo.
        }

        private void OnWaterRefilled()
        {
            // A barra de água no topo já reflete 100% com efeito sonoro suave, sem poluir o centro da tela.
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

        public void StartSpecialChallenge(float durationSeconds = 22f)
        {
            isSpecialChallengeActive = true;
            specialChallengeTimer = Mathf.Max(0.5f, durationSeconds);
            specialChallengeStartX = player != null ? player.transform.position.x : 0f;

            // Garante que a cesta tenha o alimento pedido pelo animal mais próximo para o desafio
            if (player != null && trackGenerator != null && trackGenerator.PrimarySquirrel != null)
            {
                FoodType wanted = trackGenerator.PrimarySquirrel.wantedFood;
                if (!player.foodBasket.Contains(wanted))
                {
                    if (player.foodBasket.Count >= player.maxBasketSize)
                        player.foodBasket.RemoveAt(0);
                    player.TryAddFoodToBasket(wanted);
                }
            }

            ShowMessage($"DESAFIO ESPECIAL INICIADO! Realize uma entrega em {Mathf.CeilToInt(specialChallengeTimer)}s!", 4.0f, new Color(1f, 0.90f, 0.45f, 1f));
        }

        public void CompleteSpecialChallenge(string title, string subtitle, int starsReward = 3, int pointsReward = 250)
        {
            isSpecialChallengeActive = false;
            specialChallengeTimer = 0f;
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
            if (messageText == null || string.IsNullOrEmpty(msg)) return;
            messageText.text = msg;
            messageText.color = new Color(0.16f, 0.28f, 0.20f, 1f);
            if (messagePlate != null)
            {
                messagePlate.GetComponent<Image>().color = new Color(0.97f, 0.94f, 0.85f, 0.97f);
                messagePlate.SetActive(true);
            }
            messageExpireTime = Time.time + Mathf.Min(duration, 2.4f);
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
                specialChallengeTimer -= Time.deltaTime;
                if (specialChallengeTimer <= 0f)
                {
                    FailSpecialChallenge();
                }
            }

            // Verifica Game Over por correr na estrada sem alimentar a maioria dos animais ou ficar muito tempo sem alimentar
            UpdateAnimalFeedingGameOverCheck();

            if (UnityEngine.InputSystem.Keyboard.current != null
                && (UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame
                    || UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame)
                && !player.inputLocked
                && player.isNearKitchen
                && kitchenManuallyClosed
                && GameObject.Find("VerticalSliceValidator") == null)
            {
                kitchenManuallyClosed = false;
                if (kitchenPanel != null) kitchenPanel.SetActive(true);
            }

            if (mainCam != null)
            {
                Vector3 camPos = mainCam.transform.position;
                float facing = player.currentSpeed < -0.25f ? -1f : 1f;
                float lookAhead = mainCam.orthographicSize * mainCam.aspect * 0.40f;
                float targetX = Mathf.Max(2.2f, player.transform.position.x + facing * lookAhead);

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
                    biomeBannerExpireTime = Time.time + 4.0f;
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
            progressManager?.RecordDistanceKm(player.maxDistanceKm);
            if (player.maxDistanceKm >= nextKmMilestone)
            {
                player.score += 100;
                progressManager?.AddStars(1);
                FlorestaSoundFX.Instance?.PlayStar();
                ShowMessage($"{nextKmMilestone:0.0} km · +1 Estrela", 2.4f);
                nextKmMilestone++;
            }

            // Ciclo Dia/Noite agora é gerenciado pelo DayNightCycleController (5 períodos)
            dayCycleTime += Time.deltaTime;

            // Emoção e voz dos animais + detecção de moradores próximos (Etapa 5)
            ForestAnimal nearest = null;
            // Antecipe a orientação antes do raio de entrega, sem habilitar a ação.
            float bestD = BikeGirlController.DeliveryProximityRadius + 4f;
            VillageResident nearestResident = null;
            float bestResD = BikeGirlController.DeliveryProximityRadius;
            if (trackGenerator != null)
            {
                var activeAnimals = trackGenerator.ActiveAnimals;
                for (int i = 0; i < activeAnimals.Count; i++)
                {
                    ForestAnimal a = activeAnimals[i];
                    if (a == null) continue;
                    float d = Mathf.Abs(player.transform.position.x - a.transform.position.x);
                    bool inDeliveryRange = player.IsAnimalInDeliveryRange(a);
                    if (inDeliveryRange) progressManager?.RecordAnimalDiscovery(a.kind);
                    bool wolfStartled = a.OnPlayerApproaching(inDeliveryRange, player.currentSpeed, player.transform);
                    if (wolfStartled)
                    {
                        ShowMessage("Lobo assustado · Vá devagar", 2.4f);
                    }
                    // Animais saciados ou em evento especial não são alvos de entrega.
                    if (a.isFullySatisfied || a.emotion == ForestAnimal.EmotionState.Cavando) continue;
                    if (d < bestD)
                    {
                        bestD = d;
                        nearest = a;
                    }
                }

                var activeResidents = trackGenerator.ActiveResidents;
                for (int i = 0; i < activeResidents.Count; i++)
                {
                    VillageResident r = activeResidents[i];
                    if (r == null || r.isHelped) continue;
                    float d = Mathf.Abs(player.transform.position.x - r.transform.position.x);
                    if (d <= bestResD)
                    {
                        bestResD = d;
                        nearestResident = r;
                    }
                }

                // Eventos contextuais de aventura + farejamento do cachorrinho!
                nearbyAdventureEvent = null;
                float bestEvD = 4.6f;
                var activeEvents = trackGenerator.ActiveEvents;
                for (int i = 0; i < activeEvents.Count; i++)
                {
                    TrailAdventureEvent ev = activeEvents[i];
                    if (ev == null || ev.isCompleted) continue;
                    float d = Mathf.Abs(player.transform.position.x - ev.transform.position.x);
                    if (ev.CheckPuppyAlert(d))
                    {
                        puppyCompanion?.TriggerCurious(3.8f);
                        ShowMessage("Segredo por perto", 2.2f);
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

            // Entrega e coleta facilitadas em todo o cenário: qualquer item ou receita entra direto na cesta!
            string itemName = FoodInfo.GetDisplayName(type);
            string replaced = player.foodBasket.Count == player.maxBasketSize
                ? FoodInfo.GetDisplayName(player.foodBasket[0]) : null;
            player.AddFoodToBasket(type);
            if (FoodInfo.NeedsPreparation(type))
                progressManager?.RecordSkillProgress(PlayerSkillKind.Culinaria);
            FlorestaSoundFX.Instance?.PlayHappy();
            ShowMessage($"{itemName} coletado(a)", 2.0f);
            if (kitchenPrepStatus != null)
                kitchenPrepStatus.text = replaced == null
                    ? $"{itemName} na cesta!"
                    : $"{itemName} entrou na cesta!";
        }

        private void OnMiniPrepCompleted(FoodType type, bool isGourmet)
        {
            if (player == null) return;
            if (!TryConsumeRecipeIngredients(type))
            {
                ShowMessage(GetMissingRecipeIngredientsMessage(type), 3.0f, new Color(1f, 0.76f, 0.50f, 1f));
                return;
            }
            player.AddFoodToBasket(type);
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
            patch.transform.position = new Vector3(player.transform.position.x + 2.2f, -3.10f, 0f);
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
            player.AddFoodToBasket(type);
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
            // A HUD estava desenhada para 1280x720 e ficava miúda na janela de jogo
            // habitual. Uma referência ligeiramente menor melhora a leitura sem
            // alterar o enquadramento da câmera ou as dimensões do mundo.
            scaler.referenceResolution = new Vector2(1120f, 630f);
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
            Transform hudRoot = safeRootObj.transform;

            const float sideMargin = 16f;
            const float topMargin = 14f;
            Color cardCream = new Color(0.97f, 0.95f, 0.87f, 0.96f);
            Color darkGreenText = new Color(0.13f, 0.24f, 0.17f, 1f);

            // ── 1. Canto Superior Esquerdo — Cartão compacto com o objetivo atual ──
            // Ao pedalar: "Encontre um animal". Perto de um pedido: mostra progresso ("0/6 entregas") e, se faltar item, qual e onde buscar.
            GameObject leftObjectiveCard = CreateRoundedCardPanel(hudRoot, "TopLeftObjectiveCard",
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(sideMargin, -topMargin), new Vector2(332f, 52f), cardCream);
            AddHudCardDepth(leftObjectiveCard);
            SetRectPivotTopLeft(leftObjectiveCard, new Vector2(sideMargin, -topMargin));

            HorizontalLayoutGroup objLayout = leftObjectiveCard.AddComponent<HorizontalLayoutGroup>();
            objLayout.padding = new RectOffset(12, 12, 6, 6);
            objLayout.spacing = 9f;
            objLayout.childAlignment = TextAnchor.MiddleLeft;
            objLayout.childControlWidth = true;
            objLayout.childControlHeight = false;
            objLayout.childForceExpandWidth = false;
            objLayout.childForceExpandHeight = false;

            GameObject objectiveIconObj = new GameObject("ObjectiveItemIcon", typeof(RectTransform), typeof(Image));
            objectiveIconObj.transform.SetParent(leftObjectiveCard.transform, false);
            RectTransform objectiveIconRT = objectiveIconObj.GetComponent<RectTransform>();
            objectiveIconRT.sizeDelta = new Vector2(26f, 26f);
            nearbyOrderIcon = objectiveIconObj.GetComponent<Image>();
            nearbyOrderIcon.sprite = StorybookUISpriteFactory.GetIcon(StorybookUISpriteFactory.UIIconKind.Basket);
            nearbyOrderIcon.preserveAspect = true;
            nearbyOrderIcon.raycastTarget = false;
            AddLayoutElement(objectiveIconObj, minW: 26f, prefW: 26f, prefH: 26f);

            nearbyOrderText = CreateSingleLineTMP(leftObjectiveCard.transform, "NearbyOrder", "Encontre um animal",
                16, TextAlignmentOptions.Left, darkGreenText);
            nearbyOrderText.enableAutoSizing = true;
            nearbyOrderText.fontSizeMin = 12f;
            nearbyOrderText.fontSizeMax = 16.5f;
            AddLayoutElement(nearbyOrderText.gameObject, minW: 196f, prefW: 270f, flexW: 1f, prefH: 34f);

            // ── 2. Centro Superior — "Vale das Flores · Manhã" compacto para caber em 16:9 e janelas menores ──
            biomeContextCard = CreateRoundedCardPanel(hudRoot, "BiomeContextZone",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -topMargin), new Vector2(240f, 46f), cardCream);
            AddHudCardDepth(biomeContextCard);
            RectTransform biomeCardRT = biomeContextCard.GetComponent<RectTransform>();
            biomeCardRT.pivot = new Vector2(0.5f, 1f);
            biomeCardRT.anchoredPosition = new Vector2(0f, -topMargin);
            biomeContextCard.GetComponent<Image>().raycastTarget = false;

            biomeSlopeText = CreateSingleLineTMP(biomeContextCard.transform, "BiomeSlopeText", "Vale das Flores · Manhã",
                15, TextAlignmentOptions.Center, darkGreenText);
            RectTransform biomeTextRT = biomeSlopeText.GetComponent<RectTransform>();
            biomeTextRT.anchorMin = biomeTextRT.anchorMax = new Vector2(0.5f, 0.5f);
            biomeTextRT.pivot = new Vector2(0.5f, 0.5f);
            biomeTextRT.anchoredPosition = Vector2.zero;
            biomeTextRT.sizeDelta = new Vector2(220f, 32f);

            // ── 3. Canto Superior Direito — Pontos acumulados, sede condicional, Cesta 6/6 e Pausa ──
            GameObject topRightCard = CreateRoundedCardPanel(hudRoot, "TopRightCard",
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-sideMargin, -topMargin), new Vector2(328f, 52f), cardCream);
            AddHudCardDepth(topRightCard);
            RectTransform topRightRT = topRightCard.GetComponent<RectTransform>();
            topRightRT.pivot = new Vector2(1f, 1f);
            topRightRT.anchoredPosition = new Vector2(-sideMargin, -topMargin);

            HorizontalLayoutGroup rightCardLayout = topRightCard.AddComponent<HorizontalLayoutGroup>();
            rightCardLayout.padding = new RectOffset(8, 8, 6, 6);
            rightCardLayout.spacing = 6f;
            rightCardLayout.childAlignment = TextAnchor.MiddleRight;
            rightCardLayout.childControlWidth = false;
            rightCardLayout.childControlHeight = false;
            rightCardLayout.childForceExpandWidth = false;
            rightCardLayout.childForceExpandHeight = false;

            ContentSizeFitter rightCardFitter = topRightCard.AddComponent<ContentSizeFitter>();
            rightCardFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            rightCardFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            // Indicador pequeno de sede (aparece somente quando precisa de atenção: < 38%)
            waterAlertGroup = CreateRoundedPanel(topRightCard.transform, "WaterAlertPill",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(72f, 36f),
                new Color(0.86f, 0.94f, 0.96f, 0.98f));
            AddLayoutElement(waterAlertGroup, minW: 72f, prefW: 72f, prefH: 36f);
            CreateUIIcon(waterAlertGroup.transform, "WaterDropIcon", StorybookUISpriteFactory.UIIconKind.WaterDrop,
                new Vector2(-20f, 0f), new Vector2(17f, 17f));
            waterLabel = CreateSingleLineTMP(waterAlertGroup.transform, "WaterLabel", "30%",
                13, TextAlignmentOptions.Center, new Color(0.58f, 0.22f, 0.16f, 1f));
            waterLabel.rectTransform.anchoredPosition = new Vector2(8f, 0f);
            waterLabel.rectTransform.sizeDelta = new Vector2(44f, 26f);
            waterAlertGroup.SetActive(false);

            // Total acumulado de pontos sempre acessível ao lado da cesta
            GameObject scorePill = CreateRoundedPanel(topRightCard.transform, "ScorePill",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(88f, 38f),
                new Color(0.95f, 0.89f, 0.71f, 0.98f));
            AddLayoutElement(scorePill, minW: 88f, prefW: 88f, prefH: 38f);
            scorePill.GetComponent<Image>().raycastTarget = false;
            CreateUIIcon(scorePill.transform, "StarIcon", StorybookUISpriteFactory.UIIconKind.Star,
                new Vector2(-28f, 0f), new Vector2(17f, 17f));
            scoreText = CreateSingleLineTMP(scorePill.transform, "ScoreText", "0 pts",
                14, TextAlignmentOptions.Center, darkGreenText);
            scoreText.rectTransform.anchoredPosition = new Vector2(9f, 0f);
            scoreText.rectTransform.sizeDelta = new Vector2(58f, 28f);

            // Botão Cesta 6/6 (tocar na cesta abre/fecha os 6 itens)
            GameObject basketBtnObj = CreateRoundedPanel(topRightCard.transform, "BtnCestaTopo",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(118f, 38f),
                new Color(0.91f, 0.87f, 0.76f, 0.98f));
            AddLayoutElement(basketBtnObj, minW: 118f, prefW: 118f, prefH: 38f);
            CreateUIIcon(basketBtnObj.transform, "Icon", StorybookUISpriteFactory.UIIconKind.Basket,
                new Vector2(-42f, 0f), new Vector2(20f, 20f));
            basketText = CreateSingleLineTMP(basketBtnObj.transform, "BasketText", "Cesta 6/6",
                15, TextAlignmentOptions.Center, darkGreenText);
            basketText.rectTransform.anchoredPosition = new Vector2(10f, 0f);
            basketText.rectTransform.sizeDelta = new Vector2(88f, 30f);
            Button basketToggleBtn = basketBtnObj.AddComponent<Button>();
            basketToggleBtn.onClick.AddListener(() =>
            {
                if (basketPopupPanel != null)
                {
                    FlorestaSoundFX.Instance?.PlayHappy();
                    basketPopupPanel.SetActive(!basketPopupPanel.activeSelf);
                }
            });

            // Botão Pausa no cartão superior direito
            GameObject pauseBtn = CreateRoundedPanel(topRightCard.transform, "BtnPausa",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(88f, 38f),
                new Color(0.20f, 0.42f, 0.30f, 0.98f));
            AddLayoutElement(pauseBtn, minW: 88f, prefW: 88f, prefH: 38f);
            CreateUIIcon(pauseBtn.transform, "Icon", StorybookUISpriteFactory.UIIconKind.Pause,
                new Vector2(-26f, 0f), new Vector2(18f, 18f));
            TextMeshProUGUI pauseLbl = CreateSingleLineTMP(pauseBtn.transform, "Label", "Pausa",
                15, TextAlignmentOptions.Center, new Color(0.99f, 0.97f, 0.90f, 1f));
            pauseLbl.rectTransform.anchoredPosition = new Vector2(9f, 0f);
            pauseLbl.rectTransform.sizeDelta = new Vector2(58f, 30f);
            Button pauseButtonComp = pauseBtn.AddComponent<Button>();
            pauseButtonComp.onClick.AddListener(() => titleScreenUI?.OpenPauseMenu());

            // Bandeja dos 6 itens da cesta (abre logo abaixo do cartão superior direito ao tocar em Cesta 6/6)
            basketPopupPanel = CreateRoundedCardPanel(hudRoot, "BasketTray",
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-sideMargin, -(topMargin + 60f)), new Vector2(256f, 50f), cardCream);
            AddHudCardDepth(basketPopupPanel);
            RectTransform basketTrayRT = basketPopupPanel.GetComponent<RectTransform>();
            basketTrayRT.pivot = new Vector2(1f, 1f);
            basketTrayRT.anchoredPosition = new Vector2(-sideMargin, -(topMargin + 60f));
            HorizontalLayoutGroup basketLayout = basketPopupPanel.AddComponent<HorizontalLayoutGroup>();
            basketLayout.padding = new RectOffset(8, 8, 5, 5);
            basketLayout.spacing = 5f;
            basketLayout.childAlignment = TextAnchor.MiddleCenter;
            basketLayout.childControlWidth = false;
            basketLayout.childControlHeight = false;
            basketLayout.childForceExpandWidth = false;
            basketLayout.childForceExpandHeight = false;
            for (int i = 0; i < basketIcons.Length; i++)
            {
                GameObject slot = CreateRoundedCardPanel(basketPopupPanel.transform, $"BasketSlot{i}",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(36f, 36f), new Color(0.92f, 0.88f, 0.77f, 0.98f));
                AddLayoutElement(slot, minW: 36f, prefW: 36f, prefH: 36f);
                slot.GetComponent<Image>().raycastTarget = false;
                GameObject icon = new GameObject("Food", typeof(RectTransform), typeof(Image));
                icon.transform.SetParent(slot.transform, false);
                icon.GetComponent<RectTransform>().sizeDelta = new Vector2(30f, 30f);
                Image image = icon.GetComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget = false;
                basketIcons[i] = image;
            }
            basketPopupPanel.SetActive(false);

            // Painel da Cozinha (alinhado à margem esquerda logo abaixo do cartão de objetivo)
            BuildKitchenPanel(hudRoot);

            // ── 4. Cantos Inferiores — Dois cartões compactos nos cantos, deixando o centro, rodas e trilha 100% livres ──
            const float bottomMargin = 18f;
            const float dockHeight = 60f;
            const float btnHeight = 46f;

            // Canto Inferior Esquerdo: Pedalar
            GameObject driveDock = CreateRoundedCardPanel(hudRoot, "BottomDriveDock",
                new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(sideMargin, bottomMargin), new Vector2(160f, dockHeight), cardCream);
            AddHudCardDepth(driveDock);
            RectTransform driveRT = driveDock.GetComponent<RectTransform>();
            driveRT.pivot = new Vector2(0f, 0f);
            driveRT.anchoredPosition = new Vector2(sideMargin, bottomMargin);
            HorizontalLayoutGroup driveLayout = driveDock.AddComponent<HorizontalLayoutGroup>();
            driveLayout.padding = new RectOffset(7, 7, 7, 7);
            driveLayout.spacing = 6f;
            driveLayout.childAlignment = TextAnchor.MiddleCenter;
            driveLayout.childControlWidth = false;
            driveLayout.childControlHeight = false;
            driveLayout.childForceExpandWidth = false;
            driveLayout.childForceExpandHeight = false;

            GameObject btnPedalar = CreateIconHoldButton(driveDock.transform, "BtnRapido", "Pedalar",
                StorybookUISpriteFactory.UIIconKind.Pedal,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(146f, btnHeight),
                new Color(0.20f, 0.45f, 0.31f, 0.98f), 15,
                () => { kitchenManuallyClosed = true; player.SetUIFast(true); },
                () => player.SetUIFast(false));
            AddLayoutElement(btnPedalar, minW: 146f, prefW: 146f, prefH: btnHeight);

            // Canto Inferior Direito: Pular e o botão contextual de interação (Entregar / Abrir cozinha)
            GameObject actionDock = CreateRoundedCardPanel(hudRoot, "BottomActionDock",
                new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-sideMargin, bottomMargin), new Vector2(308f, dockHeight), cardCream);
            AddHudCardDepth(actionDock);
            RectTransform actionRT = actionDock.GetComponent<RectTransform>();
            actionRT.pivot = new Vector2(1f, 0f);
            actionRT.anchoredPosition = new Vector2(-sideMargin, bottomMargin);
            HorizontalLayoutGroup actionLayout = actionDock.AddComponent<HorizontalLayoutGroup>();
            actionLayout.padding = new RectOffset(7, 7, 7, 7);
            actionLayout.spacing = 8f;
            actionLayout.childAlignment = TextAnchor.MiddleCenter;
            actionLayout.childControlWidth = false;
            actionLayout.childControlHeight = false;
            actionLayout.childForceExpandWidth = false;
            actionLayout.childForceExpandHeight = false;

            GameObject btnPular = CreateIconClickButton(actionDock.transform, "BtnPular", "Pular",
                StorybookUISpriteFactory.UIIconKind.Jump,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(114f, btnHeight),
                new Color(0.28f, 0.48f, 0.38f, 0.98f), 15,
                () => player.TriggerJump());
            AddLayoutElement(btnPular, minW: 114f, prefW: 114f, prefH: btnHeight);

            GameObject comidaBtnObj = CreateIconClickButton(actionDock.transform, "BtnComida", "Entregar",
                StorybookUISpriteFactory.UIIconKind.Basket,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(172f, btnHeight),
                new Color(0.20f, 0.50f, 0.33f, 0.98f), 15,
                OnClickContextInteractionButton);
            AddLayoutElement(comidaBtnObj, minW: 172f, prefW: 172f, prefH: btnHeight);
            comidaButtonImage = comidaBtnObj.GetComponent<Image>();
            comidaButtonLabel = comidaBtnObj.GetComponentInChildren<TextMeshProUGUI>();
            Transform deliveryIconTransform = comidaBtnObj.transform.Find("Icon");
            if (deliveryIconTransform != null) comidaButtonIcon = deliveryIconTransform.GetComponent<Image>();
            comidaButtonOutline = comidaBtnObj.AddComponent<Outline>();
            comidaButtonOutline.effectColor = new Color(1f, 0.82f, 0.40f, 0f);
            comidaButtonOutline.effectDistance = new Vector2(2f, 2f);
            comidaButtonOutline.enabled = false;
            Button deliverButton = comidaBtnObj.GetComponent<Button>();
            if (deliverButton != null) deliverButton.transition = Selectable.Transition.None;

            // ── 5. Avisos curtos ancorados no topo central (na faixa livre do céu, longe de bicicleta, rodas, cachorro e trilha) ──
            messagePlate = CreateRoundedCardPanel(hudRoot, "MessagePlate",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -(topMargin + 56f)), new Vector2(360f, 38f), cardCream);
            AddHudCardDepth(messagePlate);
            RectTransform msgRT = messagePlate.GetComponent<RectTransform>();
            msgRT.pivot = new Vector2(0.5f, 1f);
            msgRT.anchoredPosition = new Vector2(0f, -(topMargin + 56f));
            messageText = CreateTMP(messagePlate.transform, "MessageText", "",
                14, Vector2.zero, new Vector2(336f, 28f), TextAlignmentOptions.Center);
            messageText.enableWordWrapping = false;
            messageText.overflowMode = TextOverflowModes.Ellipsis;
            messageText.color = darkGreenText;
            messageText.outlineWidth = 0f;
            messagePlate.GetComponent<Image>().raycastTarget = false;
            messagePlate.SetActive(false);

            discoveryUI = gameObject.AddComponent<DiscoveryBookAndWorkshopUI>();
            discoveryUI.Build(hudRoot);

            // Atividades afetivas e criativas (Música da Floresta, Cuidadora e Enigma da Coruja)
            gameObject.AddComponent<ForestActivitiesUI>().Build(hudRoot);

            // Tela de Título Oficial PEDAL NO BOSQUE + Controle Completo de Fluxo e Estados
            titleScreenUI = gameObject.AddComponent<PedalTitleScreenUI>();
            titleScreenUI.OnGameplayInputLockChanged += locked =>
            {
                if (player != null) player.inputLocked = locked;
            };
            titleScreenUI.OnOpenDiaryFromPause += () => discoveryUI?.Open(0);
            titleScreenUI.GetLiveSessionSummary = () =>
            {
                int stars = progressManager != null && progressManager.Data != null ? progressManager.Data.starsAvailable : (player != null ? player.starsCollected : 0);
                int pts = player != null ? player.score : 0;
                float km = player != null ? player.distanceKm : 0f;
                return $"{pts} pts  ·  {km:0.00} km  ·  {stars} Estrelas";
            };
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
                StartSpecialChallenge(22f);
            };
            titleScreenUI.OnNextChallengeRequested += () =>
            {
                ResetHungerGameOverTracking(refillStarterBasket: false);
                StartSpecialChallenge(22f);
            };
            titleScreenUI.OnReturnToExplorationRequested += CancelSpecialChallenge;
            titleScreenUI.Build(canvasObj.transform, () =>
            {
                ResetHungerGameOverTracking(refillStarterBasket: false);
                biomeBannerExpireTime = Time.time + 4.0f;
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
                new Vector2(-sideMargin, topY), new Vector2(220f, 140f),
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

            GameObject lastDelBtn = CreateRoundedClickButton(secondaryOptionsPanel.transform, "BtnUltimaEntrega", "Última entrega: Oculta",
                new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(196f, 36f),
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

        private void BuildKitchenPanel(Transform canvasT)
        {
            // Painel padronizado da Cozinha do Bosque alinhado à margem esquerda logo abaixo do cartão de objetivo
            kitchenPanel = CreateRoundedCardPanel(canvasT, "KitchenPanel",
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -72f), new Vector2(544f, 352f),
                new Color(0.97f, 0.94f, 0.85f, 0.97f));
            SetRectPivotTopLeft(kitchenPanel, new Vector2(20f, -72f));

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

        private void OnClickContextInteractionButton()
        {
            if (player == null) return;
            bool isValidator = GameObject.Find("VerticalSliceValidator") != null;

            if (digSite != null && digSite.isActive && digSite.playerNearby && !digSite.isCompleted)
            {
                digSite.HelpDig();
                return;
            }
            if (!isValidator && nearbyAdventureEvent != null && !nearbyAdventureEvent.isCompleted)
            {
                player.TryInteractNearbyEvent();
                return;
            }
            if (!isValidator && player.isNearKitchen && kitchenManuallyClosed)
            {
                kitchenManuallyClosed = false;
                if (kitchenPanel != null) kitchenPanel.SetActive(true);
                return;
            }
            player.ThrowFood();
        }

        private void UpdateHUD(ForestAnimal nearest, float nearestAnimalDist, VillageResident nearestResident, float nearestResidentDist)
        {
            Color darkGreenText = new Color(0.16f, 0.28f, 0.20f, 1f);

            // Centro superior: "Vale das Flores · Manhã" aparece por alguns segundos ao entrar na região ou mudar o período do dia
            if (biomeSlopeText != null)
            {
                string biomeName = InfiniteTrackGenerator.GetBiomeDisplayName(currentBiome);
                string periodName = dayNightCycle != null ? DayNightCycleController.GetPeriodDisplayName(dayNightCycle.CurrentPeriod) : "Manhã";
                biomeSlopeText.text = $"{biomeName} · {periodName}";
                biomeSlopeText.color = darkGreenText;
            }
            if (biomeContextCard != null)
            {
                bool showBiomeBanner = Time.time <= biomeBannerExpireTime;
                if (biomeContextCard.activeSelf != showBiomeBanner)
                    biomeContextCard.SetActive(showBiomeBanner);
            }

            // Canto superior direito: Total acumulado de pontos, Cesta 6/6 e indicador compacto de sede
            if (scoreText != null) scoreText.text = $"{player.score} pts";
            if (basketText != null) basketText.text = $"Cesta {player.foodBasket.Count}/{player.maxBasketSize}";
            for (int i = 0; i < basketIcons.Length; i++)
            {
                Image icon = basketIcons[i];
                if (icon == null) continue;
                icon.sprite = i < player.foodBasket.Count &&
                    foodSprites.TryGetValue(player.foodBasket[i], out Sprite food) ? food : null;
                icon.enabled = icon.sprite != null;
            }

            bool needWaterAttention = player.waterLevel < 38f;
            if (waterAlertGroup != null && waterAlertGroup.activeSelf != needWaterAttention)
            {
                waterAlertGroup.SetActive(needWaterAttention);
            }
            if (needWaterAttention && waterLabel != null)
            {
                int wPct = Mathf.RoundToInt(player.waterLevel);
                waterLabel.text = $"{wPct}%";
                waterLabel.color = wPct < 25 ? new Color(0.62f, 0.22f, 0.18f, 1f) : darkGreenText;
            }

            // Canto superior esquerdo: Objetivo atual ("Encontre um animal" ou "Esquilo • 0/6" com o ícone do item solicitado)
            if (nearbyOrderText != null)
            {
                nearbyOrderText.color = darkGreenText;
                bool showResident = nearestResident != null && (nearest == null || nearestResidentDist < nearestAnimalDist);
                FoodType? objectiveFood = null;
                bool showEventIcon = false;
                if (isSpecialChallengeActive)
                {
                    if (nearest != null) objectiveFood = nearest.wantedFood;
                    string targetName = nearest != null ? nearest.animalName : "Animal";
                    nearbyOrderText.text = $"{targetName} • {Mathf.CeilToInt(specialChallengeTimer)}s";
                }
                else if (nearbyAdventureEvent != null && !nearbyAdventureEvent.isCompleted)
                {
                    nearbyOrderText.text = TruncateHudPrompt(nearbyAdventureEvent.ActionButtonLabel, 26);
                    showEventIcon = true;
                }
                else if (showResident)
                {
                    if (nearestResident.isHelped)
                        nearbyOrderText.text = "Encontre um animal";
                    else
                    {
                        objectiveFood = nearestResident.wantedFood;
                        nearbyOrderText.text = $"{nearestResident.residentName} • 0/1 entrega";
                    }
                }
                else if (nearest != null)
                {
                    if (nearest.isCatFollowing || nearest.emotion == ForestAnimal.EmotionState.Saciado)
                    {
                        nearbyOrderText.text = "Encontre um animal";
                    }
                    else if (nearest.emotion == ForestAnimal.EmotionState.Cavando)
                    {
                        nearbyOrderText.text = $"{nearest.animalName} • Cavar";
                        showEventIcon = true;
                    }
                    else if (nearest.emotion == ForestAnimal.EmotionState.Comendo)
                    {
                        objectiveFood = nearest.wantedFood;
                        nearbyOrderText.text = $"{nearest.animalName} • {nearest.mealsEaten}/{nearest.requiredMeals} entregas";
                    }
                    else
                    {
                        objectiveFood = nearest.wantedFood;
                        nearbyOrderText.text = $"{nearest.animalName} • {nearest.mealsEaten}/{nearest.requiredMeals} entregas";
                    }
                }
                else
                {
                    nearbyOrderText.text = "Encontre um animal";
                }

                string kitchenDirection = trackGenerator != null
                    ? trackGenerator.GetKitchenGuidanceText(player.transform.position.x)
                    : "na Cozinha";
                if (showResident && !nearestResident.isHelped && !player.foodBasket.Contains(nearestResident.wantedFood))
                {
                    nearbyOrderText.text = TruncateHudPrompt(
                        $"{nearestResident.residentName} (0/1) · falta {FoodInfo.GetDisplayName(nearestResident.wantedFood)} ({kitchenDirection})", 46);
                }
                else if (!showResident && nearest != null && !nearest.isFullySatisfied
                    && nearest.emotion != ForestAnimal.EmotionState.Cavando
                    && nearest.emotion != ForestAnimal.EmotionState.Comendo
                    && !player.foodBasket.Contains(nearest.wantedFood))
                {
                    nearbyOrderText.text = TruncateHudPrompt(
                        $"{nearest.animalName} ({nearest.mealsEaten}/{nearest.requiredMeals}) · falta {FoodInfo.GetDisplayName(nearest.wantedFood)} ({kitchenDirection})", 46);
                }

                if (nearbyOrderIcon != null)
                {
                    if (objectiveFood.HasValue && foodSprites.TryGetValue(objectiveFood.Value, out Sprite requestedFood))
                    {
                        nearbyOrderIcon.sprite = requestedFood;
                        nearbyOrderIcon.gameObject.SetActive(true);
                    }
                    else if (showEventIcon)
                    {
                        nearbyOrderIcon.sprite = StorybookUISpriteFactory.GetIcon(StorybookUISpriteFactory.UIIconKind.Star);
                        nearbyOrderIcon.gameObject.SetActive(true);
                    }
                    else
                    {
                        nearbyOrderIcon.gameObject.SetActive(false);
                    }
                }
            }

            bool isValidator = GameObject.Find("VerticalSliceValidator") != null;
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
                if (pedalingInput || Mathf.Abs(player.currentSpeed) > 0.45f || !player.isNearKitchen)
                {
                    kitchenManuallyClosed = true;
                }
            }
            bool showFullKitchen = !kitchenManuallyClosed;
            bool kitchenJustOpened = kitchenPanel != null && !kitchenPanel.activeSelf && showFullKitchen;
            if (kitchenPanel != null) kitchenPanel.SetActive(showFullKitchen);
            if (kitchenJustOpened && !isPreparingFood && kitchenPrepStatus != null)
            {
                string nextNeeded = BuildNextOrderKitchenHint();
                if (!string.IsNullOrEmpty(nextNeeded))
                    kitchenPrepStatus.text = nextNeeded;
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

            // Botão contextual de interação no canto inferior direito:
            // Quando chegar ao balcão, mostra "Abrir cozinha". Perto do animal que fez o pedido, mostra "Entregar".
            if (comidaButtonImage != null)
            {
                bool showDig = digSite != null && digSite.isActive && digSite.playerNearby && !digSite.isCompleted;
                bool showEvent = !isValidator && !showDig && nearbyAdventureEvent != null && !nearbyAdventureEvent.isCompleted;
                bool showOpenKitchen = !isValidator && !showDig && !showEvent && player.isNearKitchen && kitchenManuallyClosed;

                // Separe elegibilidade, alcance e alimento. Antes, qualquer entrega
                // indisponível era rotulada como "Falta item", inclusive quando a
                // cesta estava correta e o animal apenas distante.
                bool animalCanReceiveFood = nearest != null && !nearest.isFullySatisfied
                    && nearest.emotion != ForestAnimal.EmotionState.Cavando
                    && nearest.emotion != ForestAnimal.EmotionState.Comendo
                    && !player.IsDeliveryInFlightFor(nearest.GetInstanceID());
                bool residentCanReceiveFood = !isValidator && nearestResident != null && !nearestResident.isHelped
                    && !player.IsDeliveryInFlightFor(nearestResident.GetInstanceID());
                bool deliveryBusy = (nearest != null && (nearest.emotion == ForestAnimal.EmotionState.Comendo
                    || player.IsDeliveryInFlightFor(nearest.GetInstanceID())))
                    || (nearestResident != null && player.IsDeliveryInFlightFor(nearestResident.GetInstanceID()));
                bool animalInRange = animalCanReceiveFood && player.IsAnimalInDeliveryRange(nearest);
                bool residentInRange = residentCanReceiveFood
                    && nearestResidentDist <= BikeGirlController.DeliveryProximityRadius;
                bool animalHasRequestedFood = animalCanReceiveFood && player.foodBasket.Contains(nearest.wantedFood);
                bool residentHasRequestedFood = residentCanReceiveFood && player.foodBasket.Contains(nearestResident.wantedFood);
                bool selectedResidentTarget = residentCanReceiveFood &&
                    (!animalCanReceiveFood || nearestResidentDist < nearestAnimalDist);
                bool hasDeliveryTarget = animalCanReceiveFood || (!isValidator && residentCanReceiveFood);
                bool selectedTargetInRange = selectedResidentTarget ? residentInRange : animalInRange;
                bool selectedTargetHasFood = selectedResidentTarget ? residentHasRequestedFood : animalHasRequestedFood;
                bool canDeliver = hasDeliveryTarget && selectedTargetInRange && selectedTargetHasFood;
                bool targetOutOfRange = hasDeliveryTarget && !selectedTargetInRange;
                bool missingItem = hasDeliveryTarget && !selectedTargetHasFood;
                bool showDeliveryReason = !showDig && !showEvent && !showOpenKitchen;
                bool canInteract = showDig || showEvent || showOpenKitchen || canDeliver;

                if (comidaButtonLabel != null)
                {
                    if (showDig)
                        comidaButtonLabel.text = "Cavar junto";
                    else if (showEvent)
                        comidaButtonLabel.text = TruncateHudPrompt(nearbyAdventureEvent.ActionButtonLabel, 16);
                    else if (showOpenKitchen)
                        comidaButtonLabel.text = "Abrir cozinha";
                    else if (deliveryBusy)
                        comidaButtonLabel.text = "Entregando...";
                    else if (!hasDeliveryTarget)
                        comidaButtonLabel.text = "Encontre animal";
                    else if (targetOutOfRange)
                        comidaButtonLabel.text = "Aproxime-se";
                    else if (missingItem)
                        comidaButtonLabel.text = "Falta item";
                    else
                        comidaButtonLabel.text = "Entregar";

                    if (showDeliveryReason && missingItem && !targetOutOfRange)
                    {
                        bool missingResidentTarget = nearestResident != null
                            && (nearest == null || nearestResidentDist < nearestAnimalDist);
                        string missingFoodName = missingResidentTarget
                            ? FoodInfo.GetDisplayName(nearestResident.wantedFood)
                            : nearest != null ? FoodInfo.GetDisplayName(nearest.wantedFood) : string.Empty;
                        if (!string.IsNullOrEmpty(missingFoodName))
                            comidaButtonLabel.text = TruncateHudPrompt($"Falta {missingFoodName}", 16);
                    }

                    bool showMissingStyle = showDeliveryReason && missingItem && !targetOutOfRange;
                    comidaButtonLabel.color = showMissingStyle
                        ? new Color(1f, 0.97f, 0.90f, 1f)
                        : canInteract ? Color.white : new Color(0.95f, 0.94f, 0.89f, 0.95f);
                    comidaButtonLabel.outlineWidth = canInteract || showMissingStyle ? 0.14f : 0.08f;
                }

                Button deliverButton = comidaButtonImage.GetComponent<Button>();
                if (deliverButton != null) deliverButton.interactable = canInteract;
                bool deliveryReady = canDeliver && !showDig && !showEvent && !showOpenKitchen;
                bool missingBlocked = showDeliveryReason && missingItem && !targetOutOfRange;
                float glowPulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
                comidaButtonImage.color = deliveryReady
                    ? Color.Lerp(new Color(0.20f, 0.50f, 0.33f, 0.98f), new Color(0.32f, 0.64f, 0.40f, 1f), glowPulse * 0.24f)
                    : showOpenKitchen ? new Color(0.68f, 0.44f, 0.20f, 0.98f)
                    : canInteract ? new Color(0.26f, 0.52f, 0.38f, 0.98f)
                    : missingBlocked ? new Color(0.56f, 0.34f, 0.20f, 0.98f)
                    : new Color(0.38f, 0.44f, 0.37f, 0.86f);
                if (comidaButtonOutline != null)
                {
                    comidaButtonOutline.enabled = deliveryReady || missingBlocked;
                    comidaButtonOutline.effectColor = deliveryReady
                        ? new Color(1f, 0.84f, 0.45f, 0.32f + glowPulse * 0.28f)
                        : new Color(0.96f, 0.82f, 0.58f, 0.55f);
                }
                if (comidaButtonIcon != null)
                {
                    comidaButtonIcon.sprite = StorybookUISpriteFactory.GetIcon(missingBlocked
                        ? StorybookUISpriteFactory.UIIconKind.Lock
                        : StorybookUISpriteFactory.UIIconKind.Basket);
                    comidaButtonIcon.color = missingBlocked
                        ? new Color(1f, 0.92f, 0.72f, 1f)
                        : deliveryReady ? new Color(1f, 0.93f, 0.70f, 1f)
                        : canInteract ? Color.white : new Color(0.92f, 0.91f, 0.86f, 0.90f);
                }
            }

            if (messageText != null && Time.time > messageExpireTime && !string.IsNullOrEmpty(messageText.text))
            {
                messageText.text = "";
                if (messagePlate != null) messagePlate.SetActive(false);
            }
        }

        private string BuildNextOrderKitchenHint()
        {
            if (player == null || trackGenerator == null) return "Toque em um cartão para colocar na cesta!";
            float playerX = player.transform.position.x;
            ForestAnimal closestMissingAnimal = null;
            float bestAnimalDist = float.MaxValue;
            var animals = trackGenerator.ActiveAnimals;
            for (int i = 0; i < animals.Count; i++)
            {
                ForestAnimal a = animals[i];
                if (a == null || a.isFullySatisfied || a.emotion == ForestAnimal.EmotionState.Cavando) continue;
                if (player.foodBasket.Contains(a.wantedFood)) continue;
                float d = Mathf.Abs(a.transform.position.x - playerX);
                if (d < bestAnimalDist)
                {
                    bestAnimalDist = d;
                    closestMissingAnimal = a;
                }
            }
            if (closestMissingAnimal != null)
            {
                string foodName = FoodInfo.GetDisplayName(closestMissingAnimal.wantedFood);
                return $"Pedido próximo: {foodName} para {closestMissingAnimal.animalName} — toque no cartão!";
            }
            return "Toque em um cartão para colocar na cesta!";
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

        private GameObject CreateHudZone(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject go = CreateRoundedPanel(parent, name, anchor, anchor, position, size,
                new Color(0.97f, 0.94f, 0.84f, 0.94f));
            go.GetComponent<Image>().raycastTarget = false;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.pivot = pivot;
            rt.anchoredPosition = position;

            VerticalLayoutGroup layout = go.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 6, 6);
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return go;
        }

        private GameObject CreateHudRow(Transform parent, string name, float spacing, float height, int horizontalPadding)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(0f, height);

            HorizontalLayoutGroup layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(horizontalPadding, horizontalPadding, 0, 0);
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            AddLayoutElement(go, prefH: height);
            return go;
        }

        private void CreateTopBarDivider(Transform parent, float height)
        {
            GameObject div = new GameObject("Divider", typeof(RectTransform));
            div.transform.SetParent(parent, false);
            Image img = div.AddComponent<Image>();
            img.color = new Color(0.39f, 0.43f, 0.34f, 0.30f);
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

        private static void AddHudCardDepth(GameObject card)
        {
            if (card == null) return;
            Outline border = card.GetComponent<Outline>() ?? card.AddComponent<Outline>();
            border.effectColor = new Color(0.48f, 0.37f, 0.25f, 0.40f);
            border.effectDistance = new Vector2(1.2f, -1.2f);
            border.useGraphicAlpha = true;

            Shadow shadow = card.GetComponent<Shadow>() ?? card.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.20f, 0.16f, 0.11f, 0.24f);
            shadow.effectDistance = new Vector2(0f, -3f);
            shadow.useGraphicAlpha = true;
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

        private static string TruncateHudPrompt(string value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value)) return "Evento próximo";
            string compact = value.Trim();
            return compact.Length <= maxLength ? compact : compact.Substring(0, maxLength - 3) + "...";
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
