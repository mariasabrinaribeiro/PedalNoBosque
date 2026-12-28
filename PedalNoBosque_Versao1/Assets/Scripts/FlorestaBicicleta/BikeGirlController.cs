using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using UnityEngine.Rendering;
using FlorestaTopDown;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Controla a menina com o cachorrinho na cesta na cena lateral da floresta:
    /// - Pedala devagar, rÃ¡pido e volta pela estrada;
    /// - Sente Subidas (mais pesada, bicicleta inclina pra cima) e Descidas (embala, inclina pra baixo);
    /// - Carrega cesta de atÃ© 5 lanches e arremessa o alimento certo em arco para os animais;
    /// - Se passar rÃ¡pido em cima de um animal, atropela (-50 pts + lÃ¡grimas);
    /// - Cachorrinho sente sede (som ofegante < 25%) e bebe nas Colunas de Ãgua;
    /// - Ajuda o Esquilo a cavar a terra para encontrar os diamantes!
    /// </summary>
    public class BikeGirlController : MonoBehaviour
    {
        [Header("Velocidades")]
        public float slowSpeed = 7.2f;
        public float fastSpeed = 12.2f;
        public float reverseSpeed = -5.5f;
        public float acceleration = 11.5f;

        [Header("Limites da Estrada")]
        public bool infiniteRoad = true;
        public float minX = -4f;
        public float maxX = 160f;

        [Header("Status")]
        public int score = 0;
        public int happyCombo = 0;
        public float waterLevel = 100f;
        public float waterDrainPerSecond = 2.0f;
        // A cesta comporta seis tipos diferentes; cada tipo pode ser empilhado em vÃ¡rias unidades.
        public int maxBasketSize = 6;

        public readonly List<FoodType> foodBasket = new List<FoodType>();
        public float currentSpeed { get; private set; } = 0f;
        public bool isFaroMode { get; private set; }
        public bool isOnFoot { get; private set; }
        public bool canDismountAtNearbyEvent { get; set; }
        public string currentSlopeLabel { get; private set; } = "Plano";
        public bool isNearKitchen { get; private set; } = false;
        public bool inputLocked { get; set; } = false;

        [Header("FÃ­sica de Salto (Etapa 1)")]
        public float manualJumpVelocity = 7.8f;
        public float jumpGravity = -19.5f;
        public float jumpHeight { get; private set; } = 0f;
        private float verticalVelocity = 0f;
        private float baseGroundY = WorldDepth.PlayableGroundY;
        private float stumbleTimer = 0f;
        public int starsCollected { get; private set; } = 0;
        public int gourmetBonusCharges { get; set; } = 0;
        public float distanceMeters => Mathf.Max(0f, transform.position.x * 2.5f);
        public float distanceKm => distanceMeters / 1000f;
        public float maxDistanceKm { get; private set; } = 0f;

        public void SetMinX(float newMinX)
        {
            if (newMinX > minX) minX = newMinX;
        }

        private Transform visualRoot;
        private SpriteRenderer bikeSR; private Sprite baseBikeSprite;
        private SpriteRenderer basketDecorSR;
        private SpriteRenderer wardrobeBellSR;
        // Plano visual de contato dos pneus acima de PlayableGroundY (mantÃ©m os pneus apoiados sobre a faixa de terra
        // da trilha em Y=-2.14, bem acima das pontas da grama frontal em -2.44, sincronizado com rampas e pontes).
        public const float TireVisualGroundOffsetY = 0.12f;
        private const float BikeVisualRoadOffsetY = TireVisualGroundOffsetY;
        private SpriteRenderer basketPuppySR;
        private SpriteRenderer walkingGirlSR;
        private SpriteRenderer walkingPuppySR;
        private SpriteRenderer parkedBikeSR;
        private Sprite walkingGirlSprite;
        private Sprite[] walkingGirlFrames;
        private Sprite walkingPuppySprite;
        private Sprite parkedBikeSprite;
        private static Sprite cachedBasketDecorSprite;
        private float parkedBikeX;
        private float nextPuppyFootHeartTime = 0f;
        private float footIdleTime = 0f;
        private float rideIdleTime = 0f;
        private float puppyPettingTimer = 0f;
        private float smoothPuppyLocalX = 1.05f;
        private float smoothPuppyVelX = 0f;
        public bool IsMovingOnFoot { get; private set; }
        public bool IsMoving => isOnFoot ? IsMovingOnFoot : Mathf.Abs(currentSpeed) > 0.12f;
        public float FacingDirection => facingDir;
        public FlorestaSpriteFactory.PuppyAnimState CurrentPuppyAnimState { get; private set; } = FlorestaSpriteFactory.PuppyAnimState.NaCestinha;
        public Transform ActivePuppyTransform => (isOnFoot && walkingPuppySR != null) ? walkingPuppySR.transform : (basketPuppySR != null ? basketPuppySR.transform : transform);
        private SpriteRenderer customAccentBadgeSR;
        private SpriteRenderer helmetWardrobeSR;
        private SpriteRenderer clothingWardrobeSR;
        private SpriteRenderer scarfWardrobeSR;
        private SpriteRenderer girlTiaraSR;
        private SpriteRenderer handlebarStreamersSR;
        private SpriteRenderer rearWheelHubSR;
        private SpriteRenderer frontWheelHubSR;
        private SpriteRenderer puppyOutfitSR;
        private const float VisualWheelRadius = 0.50f;
        private float wheelHubSpinDeg;
        private float nextBikeTrailSpawnTime;
        private string equippedTrailId = "trail_default";
        private string equippedDogBreedId = "breed_0";
        private Sprite customDogBreedSprite;
        private float ribbonPhase;
        private float puppyStride;
        private float nextBasketLookCheck;
        private bool basketAnimalNearby;
        private float slopeMultiplier = 1f;
        private float bikeSpeedMultiplier = 1f; private float stumbleRecoveryScale = 1f; private int lastAppliedScoreTier = -1; public int missionOutfitIndex = 0;
        private float slopeTiltDeg = 0f;
        private float currentTrackElevation = 0f;
        private float currentTrackPitchDeg = 0f;
        private float facingDir = 1f;
        private float lastThrowTime = -1f;
        private float lastThirstSoundTime = -10f;

        private Dictionary<FoodType, Sprite> foodSprites;
        private Sprite tearSprite;
        private SideDiamondDigSite digSiteRef;
        private InfiniteTrackGenerator trackGeneratorRef;

        // Inputs de botÃµes na tela
        private bool uiSlowPressed = false;
        private bool uiFastPressed = false;
        private bool uiReversePressed = false;

        private System.Action<ForestAnimal, FoodType, ForestAnimal.FeedResult> onFoodDelivered;
        private System.Action<ForestAnimal> onAnimalRunOver;
        private System.Action onWaterRefilled;
        private readonly HashSet<WaterColumn> waterColumnsUsedThisContact = new HashSet<WaterColumn>();
        private System.Action<string> onInfoMessage;
        private System.Action onResidentDeliveryConfirmed;

        public void Setup(
            Dictionary<FoodType, Sprite> foodMap,
            SideDiamondDigSite digSite,
            System.Action<ForestAnimal, FoodType, ForestAnimal.FeedResult> deliveredCb,
            System.Action<ForestAnimal> runOverCb,
            System.Action waterCb,
            System.Action<string> infoCb,
            System.Action residentDeliveryConfirmedCb = null)
        {
            foodSprites = foodMap;
            digSiteRef = digSite;
            onFoodDelivered = deliveredCb;
            onAnimalRunOver = runOverCb;
            onWaterRefilled = waterCb;
            onInfoMessage = infoCb;
            onResidentDeliveryConfirmed = residentDeliveryConfirmedCb;

            tearSprite = ParkSpriteFactory.CreateTearDropSprite();

            // ComeÃ§a com 5 alimentos naturais na cesta (deixando 1 espaÃ§o livre de 6 para preparo/coleta)
            foodBasket.Clear();
            foodBasket.Add(FoodType.Nozes);
            foodBasket.Add(FoodType.Cenoura);
            foodBasket.Add(FoodType.Maca);
            foodBasket.Add(FoodType.Mel);
            foodBasket.Add(FoodType.Sementes);

            // SortingGroup Ãºnico na protagonista: impede intercalaÃ§Ã£o indevida entre bike, cesta, cachorrinho e objetos do cenÃ¡rio!
            SortingGroup sg = gameObject.GetComponent<SortingGroup>();
            if (sg == null) sg = gameObject.AddComponent<SortingGroup>();
            baseGroundY = WorldDepth.PlayableGroundY;
            sg.sortingOrder = WorldDepth.ComputeYSortOrder(baseGroundY);

            visualRoot = new GameObject("BikeVisual").transform;
            visualRoot.SetParent(transform);
            visualRoot.localPosition = new Vector3(0f, BikeVisualRoadOffsetY, 0f);
            // Alinha visualmente os pneus Ã  faixa de terra sem deslocar a raiz fÃ­sica nem seus colisores.
            visualRoot.localScale = Vector3.one * 1.10f;
            Vector3 initPos = transform.position;
            initPos.y = baseGroundY;
            transform.position = initPos;

            // Sombra de contato da bicicleta presa Ã  base dos pneus
            BiomePropsFactory.AddContactShadow(visualRoot, new Vector3(0f, 0.02f, 0f), new Vector2(1.95f, 0.24f), WorldDepth.PlayerLocalShadow);

            bikeSR = visualRoot.gameObject.AddComponent<SpriteRenderer>();
            baseBikeSprite = FlorestaSpriteFactory.LoadGirlBikeWithoutBasketPuppySprite() ?? FlorestaSpriteFactory.LoadGirlBikeSprite(); bikeSR.sprite = baseBikeSprite;
            bikeSR.sortingOrder = WorldDepth.PlayerLocalBikeOrGirl;
            helmetWardrobeSR = CreateWardrobeLayer("CapaceteFigurino", 3);
            clothingWardrobeSR = CreateWardrobeLayer("RoupaFigurino", 1);
            scarfWardrobeSR = CreateWardrobeLayer("LencoFigurino", 2);
            wardrobeBellSR = CreateWardrobeLayer("CampainhaFigurino", 2);
            Sprite bellSprite = StyleAccessoriesFactory.GetWardrobePreview("acc_default");
            if (bellSprite != null)
            {
                wardrobeBellSR.sprite = bellSprite;
                wardrobeBellSR.transform.localScale = Vector3.one * (.17f / bellSprite.bounds.size.x);
            }

            // DecoraÃ§Ã£o artesanal rica da cesta dianteira (guirlanda de flores silvestres + frutas e quitutes visÃ­veis!)
            GameObject basketDecorObj = new GameObject("DecoracaoCestaBosque");
            basketDecorObj.transform.SetParent(visualRoot, false);
            basketDecorObj.transform.localPosition = new Vector3(0.52f, 1.05f, 0f);
            basketDecorSR = basketDecorObj.AddComponent<SpriteRenderer>();
            basketDecorSR.sprite = BuildBasketDecorationSprite();
            basketDecorSR.sortingOrder = WorldDepth.PlayerLocalBasket;

            // Cachorrinho expressivo na cestinha alinhado ao pixel exato (0.799, 1.357) de girl_bike.png (ZERO duplicaÃ§Ã£o!)
            GameObject basketPuppyObj = new GameObject("CachorrinhoNaCestaExpressivo");
            basketPuppyObj.transform.SetParent(visualRoot, false);
            basketPuppyObj.transform.localPosition = new Vector3(0.799f, 1.357f, 0f);
            basketPuppySR = basketPuppyObj.AddComponent<SpriteRenderer>();
            Sprite[] basketFrames = FlorestaSpriteFactory.GetBasketPuppyStateFrames(FlorestaSpriteFactory.PuppyAnimState.NaCestinha);
            if (basketFrames != null && basketFrames.Length > 0) basketPuppySR.sprite = basketFrames[0];
            basketPuppySR.sortingOrder = WorldDepth.PlayerLocalPuppy;

            // Tiara dourada com enfeite de flores encaixada no capacete/cabeÃ§a
            GameObject tiaraObj = new GameObject("GirlTiaraFlowers");
            tiaraObj.transform.SetParent(visualRoot, false);
            tiaraObj.transform.localPosition = new Vector3(-0.14f, 2.34f, 0f);
            tiaraObj.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
            girlTiaraSR = tiaraObj.AddComponent<SpriteRenderer>();
            girlTiaraSR.sprite = StyleAccessoriesFactory.GetOrCreateTiaraFlowersSprite();
            girlTiaraSR.sortingOrder = WorldDepth.PlayerLocalBikeOrGirl + 1;

            // Fitas delicadas no guidÃ£o (menores e posicionadas para nÃ£o atravessar o braÃ§o da menina)
            GameObject streamersObj = new GameObject("HandlebarStreamers");
            streamersObj.transform.SetParent(visualRoot, false);
            streamersObj.transform.localPosition = new Vector3(0.46f, 1.38f, 0f);
            streamersObj.transform.localScale = new Vector3(0.58f, 0.58f, 1f);
            handlebarStreamersSR = streamersObj.AddComponent<SpriteRenderer>();
            handlebarStreamersSR.sprite = StyleAccessoriesFactory.GetOrCreateHandlebarStreamersSprite();
            handlebarStreamersSR.sortingOrder = WorldDepth.PlayerLocalBikeOrGirl - 1;

            // Florzinhas douradas nos cubos das duas rodas
            GameObject rearHubObj = new GameObject("RearWheelFlowerHub");
            rearHubObj.transform.SetParent(visualRoot, false);
            rearHubObj.transform.localPosition = new Vector3(-0.842f, 0.56f, 0f);
            rearWheelHubSR = rearHubObj.AddComponent<SpriteRenderer>();
            rearWheelHubSR.sprite = StyleAccessoriesFactory.GetOrCreateWheelFlowerHubSprite();
            rearWheelHubSR.sortingOrder = WorldDepth.PlayerLocalBikeOrGirl + 1;

            GameObject frontHubObj = new GameObject("FrontWheelFlowerHub");
            frontHubObj.transform.SetParent(visualRoot, false);
            frontHubObj.transform.localPosition = new Vector3(0.842f, 0.56f, 0f);
            frontWheelHubSR = frontHubObj.AddComponent<SpriteRenderer>();
            frontWheelHubSR.sprite = StyleAccessoriesFactory.GetOrCreateWheelFlowerHubSprite();
            frontWheelHubSR.sortingOrder = WorldDepth.PlayerLocalBikeOrGirl + 1;

            Sprite spokes = CreateWheelSpokeSprite();
            AddWheelSpokes(rearHubObj.transform, spokes);
            AddWheelSpokes(frontHubObj.transform, spokes);

            // Roupinha personalizada encaixada no pescoÃ§o/peito do cachorrinho (acima da borda da cesta!)
            GameObject puppyOutfitObj = new GameObject("PuppyOutfitLayer");
            puppyOutfitObj.transform.SetParent(basketPuppyObj.transform, false);
            puppyOutfitObj.transform.localPosition = new Vector3(0.01f, -0.02f, -0.005f);
            puppyOutfitObj.transform.localScale = new Vector3(0.62f, 0.62f, 1f);
            puppyOutfitSR = puppyOutfitObj.AddComponent<SpriteRenderer>();
            puppyOutfitSR.sprite = StyleAccessoriesFactory.GetOrCreatePuppyOutfitSprite(StyleAccessoriesFactory.PuppyOutfitStyle.ColeiraFlor);
            puppyOutfitSR.sortingOrder = WorldDepth.PlayerLocalPuppy + 1;

            // Adorno legado mantido desativado para nunca flutuar flor solta na frente do rosto da menina
            GameObject badgeObj = new GameObject("CustomAccent");
            badgeObj.transform.SetParent(visualRoot, false);
            badgeObj.transform.localPosition = new Vector3(0.55f, 1.95f, 0f);
            badgeObj.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            customAccentBadgeSR = badgeObj.AddComponent<SpriteRenderer>();
            customAccentBadgeSR.sprite = TrailCollectibleItem.GetOrCreateSprite(CollectibleKind.Flores);
            customAccentBadgeSR.sortingOrder = WorldDepth.PlayerLocalPuppy;
            customAccentBadgeSR.enabled = false;

            ApplyCustomizationVisuals();

            BoxCollider2D col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.2f, 2.4f);
            col.offset = new Vector2(0f, 1.2f);

            Rigidbody2D rb = gameObject.AddComponent<Rigidbody2D>();
            rb.isKinematic = true;
        }

        public void AddFoodToBasket(FoodType type)
        {
            AddFoodToBasketSmart(type, null, out _);
        }

        /// <summary>
        /// Adiciona o alimento na cesta sem remover silenciosamente itens existentes.
        /// Se a cesta atingir o limite de tipos (maxBasketSize), preserva o estoque atual.
        /// </summary>
        public void AddFoodToBasketSmart(FoodType type, FoodType? preserveFood, out FoodType? replacedFood)
        {
            replacedFood = null;
            if (!CanAcceptFoodType(type)) return;
            foodBasket.Add(type);
        }

        public bool CanAcceptFoodType(FoodType type)
        {
            return foodBasket.Contains(type) || BasketUsedSlots < maxBasketSize;
        }

        public bool TryAddFoodToBasket(FoodType type)
        {
            if (!CanAcceptFoodType(type)) return false;
            foodBasket.Add(type);
            return true;
        }

        private readonly HashSet<FoodType> basketSlotCache = new HashSet<FoodType>();

        public int BasketUsedSlots
        {
            get
            {
                basketSlotCache.Clear();
                for (int i = 0; i < foodBasket.Count; i++)
                    basketSlotCache.Add(foodBasket[i]);
                return basketSlotCache.Count;
            }
        }

        public int CountFoodInBasket(FoodType type)
        {
            int count = 0;
            for (int i = 0; i < foodBasket.Count; i++)
                if (foodBasket[i] == type) count++;
            return count;
        }

        public bool TryConsumeFood(FoodType type, int amount)
        {
            if (amount <= 0 || CountFoodInBasket(type) < amount) return false;
            for (int i = foodBasket.Count - 1; i >= 0 && amount > 0; i--)
            {
                if (foodBasket[i] != type) continue;
                foodBasket.RemoveAt(i);
                amount--;
            }
            return amount == 0;
        }

        public bool TryConsumeFood(FoodType type)
        {
            return foodBasket.Remove(type);
        }

        public string GetBasketSummary()
        {
            if (foodBasket.Count == 0)
                return $"Cesta 0/{maxBasketSize} tipos | Vazia (use a Cozinha)";

            List<FoodType> uniqueOrder = new List<FoodType>();
            Dictionary<FoodType, int> counts = new Dictionary<FoodType, int>();
            for (int i = 0; i < foodBasket.Count; i++)
            {
                FoodType ft = foodBasket[i];
                if (!counts.ContainsKey(ft))
                {
                    uniqueOrder.Add(ft);
                    counts[ft] = 1;
                }
                else
                {
                    counts[ft]++;
                }
            }

            const int maxVisibleTypes = 3;
            List<string> parts = new List<string>();
            int visible = Mathf.Min(maxVisibleTypes, uniqueOrder.Count);
            for (int i = 0; i < visible; i++)
            {
                FoodType ft = uniqueOrder[i];
                int qty = counts[ft];
                string shortName = GetCompactFoodName(ft);
                parts.Add(qty > 1 ? $"{qty}x {shortName}" : shortName);
            }

            int extraTypes = uniqueOrder.Count - visible;
            string suffix = extraTypes > 0 ? $" (+{extraTypes})" : "";
            return $"Cesta {uniqueOrder.Count}/{maxBasketSize} tipos Â· {foodBasket.Count} itens: {string.Join(", ", parts)}{suffix}";
        }

        private static string GetCompactFoodName(FoodType type)
        {
            switch (type)
            {
                case FoodType.FrutasSilvestres:   return "Frutas";
                case FoodType.SaladaFrutasBosque: return "Salada";
                case FoodType.TortinhaDeMaca:     return "Tortinha";
                case FoodType.GeleiaSilvestre:    return "Geleia";
                case FoodType.Refrigerante:       return "Refri";
                default:                          return FoodInfo.GetDisplayName(type);
            }
        }

        public void SetTrackGenerator(InfiniteTrackGenerator generator) => trackGeneratorRef = generator;

        public void SetFaroMode(bool enabled)
        {
            if (isFaroMode == enabled) return;
            isFaroMode = enabled;
            if (enabled)
                onInfoMessage?.Invoke("Modo Faro ativo: pare a bicicleta e siga o sinal do cachorrinho.");
            else
                onInfoMessage?.Invoke("Modo Faro encerrado. Vamos continuar pedalando!");
        }

        private SpriteRenderer CreateWardrobeLayer(string layerName, int orderOffset)
        {
            GameObject layer = new GameObject(layerName);
            layer.transform.SetParent(visualRoot, false);
            SpriteRenderer renderer = layer.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = WorldDepth.PlayerLocalBikeOrGirl + orderOffset;
            return renderer;
        }

        private void ApplyWardrobePiece(SpriteRenderer layer, string item)
        {
            if (layer == null) return;
            layer.sprite = StyleAccessoriesFactory.GetWardrobePiece(item);
            layer.flipX = bikeSR.flipX;
            layer.enabled = !isOnFoot && layer.sprite != null;
        }

        public void ApplyCustomizationVisuals()
        {
            var pm = PlayerProgressManager.Instance;
            if (pm == null || bikeSR == null) return;

            GameVisualTheme baseTheme = StyleThemeManager.ParseTheme(pm.Data != null ? pm.Data.selectedTheme : "bosque");
            GameVisualTheme activeStyle = StyleThemeManager.GetEffectiveCharacterStyle(baseTheme, score, out int tier);
            lastAppliedScoreTier = tier;
            string characterId = pm.GetEquippedId(CustomizationCategory.Personagem);
            string basketId = pm.GetEquippedId(CustomizationCategory.Cestas);
            string bikeId = pm.GetEquippedId(CustomizationCategory.Bicicletas);
            string accId = pm.GetEquippedId(CustomizationCategory.Acessorios);
            Color frameTint = bikeId == "bike_default" ? Color.white : pm.GetEquippedDef(CustomizationCategory.Bicicletas)?.tintColor ?? Color.white;
            Color basketTint = basketId == "basket_default" ? Color.white : pm.GetEquippedDef(CustomizationCategory.Cestas)?.tintColor ?? Color.white;
            if (bikeId == "bike_estelar") frameTint = new Color(.50f, .43f, .80f);
            string wheelId = pm.GetEquippedId(CustomizationCategory.Rodas);
            equippedTrailId = pm.GetEquippedId(CustomizationCategory.Rastros);
            equippedDogBreedId = pm.GetEquippedId(CustomizationCategory.RacasCachorro);
            customDogBreedSprite = (equippedDogBreedId == "breed_1" || equippedDogBreedId == "breed_2")
                ? StyleAccessoriesFactory.GetWardrobePreview(equippedDogBreedId)
                : null;
            int missionOutfitIndex = characterId switch { "char_roupa_branca_preta" => 1, "char_roupa_rosa_branca" => 2, "char_roupa_amarela_jeans" => 3, "char_roupa_azul_legging" => 4, "char_roupa_verde_shorts" => 5, _ => 0 };
            bikeSR.sprite = StyleThemeManager.GetOrCreateThemedBikeSprite(baseBikeSprite, GameVisualTheme.Bosque, missionOutfitIndex, frameTint, basketTint, wheelId);
            if (basketPuppySR != null)
            {
                basketPuppySR.color = Color.white;
                if (customDogBreedSprite != null) basketPuppySR.sprite = customDogBreedSprite;
            }
            bikeSR.color = Color.white;


            string helmetId = pm.GetEquippedId(CustomizationCategory.Capacetes);
            ApplyWardrobePiece(helmetWardrobeSR, helmetId);
            if (helmetWardrobeSR != null) helmetWardrobeSR.transform.localPosition = new Vector3(-0.025f * facingDir, -0.035f, 0f);
            ApplyWardrobePiece(clothingWardrobeSR, characterId);
            ApplyWardrobePiece(scarfWardrobeSR, accId);
            UpdateWardrobeBellPosition();
            wardrobeBellSR.enabled = !isOnFoot && accId == "acc_default" && wardrobeBellSR.sprite != null;
            if (basketDecorSR != null)
            {
                basketDecorSR.color = basketId == "basket_flores" ? new Color(1f, .86f, .94f) : Color.white;
                basketDecorSR.transform.localScale = basketId == "basket_flores" ? Vector3.one * 1.12f : Vector3.one;
            }

            if (girlTiaraSR != null)
            {
                girlTiaraSR.sprite = StyleAccessoriesFactory.GetOrCreateTiaraFlowersSprite();
                girlTiaraSR.enabled = !isOnFoot && helmetWardrobeSR.sprite == null
                    && (activeStyle == GameVisualTheme.Bosque || activeStyle == GameVisualTheme.Primavera);
            }

            if (handlebarStreamersSR != null)
                handlebarStreamersSR.enabled = !isOnFoot;

            if (rearWheelHubSR != null)
                rearWheelHubSR.gameObject.SetActive(!isOnFoot);

            if (frontWheelHubSR != null)
                frontWheelHubSR.gameObject.SetActive(!isOnFoot);

            // 2. Roupinha personalizada do cachorrinho na cesta
            if (puppyOutfitSR != null)
            {
                string puppyId = pm.GetEquippedId(CustomizationCategory.Cachorrinho);
                StyleAccessoriesFactory.PuppyOutfitStyle outfitStyle = StyleAccessoriesFactory.GetPuppyWardrobeStyle(puppyId);
                puppyOutfitSR.sprite = StyleAccessoriesFactory.GetOrCreatePuppyOutfitSprite(outfitStyle);
                puppyOutfitSR.enabled = !isOnFoot && puppyOutfitSR.sprite != null;
            }

            // 3. ProgressÃ£o real da cesta e bicicleta equipadas (P3.2)
            maxBasketSize = basketId switch
            {
                "basket_flores"   => 7,
                "basket_vime"     => 7,
                "basket_colorida" => 8,
                "basket_lua"      => 10,
                _                 => 6
            };

            string puppyEquippedId = pm.GetEquippedId(CustomizationCategory.Cachorrinho); waterDrainPerSecond = puppyEquippedId != "puppy_default" ? 1.55f : 2.0f; stumbleRecoveryScale = (accId == "acc_capacete" || bikeId == "bike_estelar") ? 1.65f : (bikeId != "bike_default" ? 1.30f : 1.0f);
            bikeSpeedMultiplier = bikeId switch
            {
                "bike_estelar" => 1.12f,
                "bike_lilas"   => 1.08f,
                "bike_amarela" => 1.08f,
                "bike_azul"    => 1.05f,
                "bike_verde"   => 1.05f,
                "bike_rosa"    => 1.04f,
                _              => 1.00f
            };

            // MantÃ©m o adorno legado desligado para nÃ£o flutuar flor solta na frente do rosto
            if (customAccentBadgeSR != null)
                customAccentBadgeSR.enabled = false;
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        internal void VerifyAppliedWardrobe()
        {
            var progress = PlayerProgressManager.Instance;
            if (progress == null) return;
            string characterId = progress.GetEquippedId(CustomizationCategory.Personagem);
            string helmetId = progress.GetEquippedId(CustomizationCategory.Capacetes);
            string accessoryId = progress.GetEquippedId(CustomizationCategory.Acessorios);
            VerifyWardrobeSlot(characterId, "roupa", clothingWardrobeSR,
                expected: characterId.StartsWith("char_colete_") || characterId == "char_capa_amarela");
            VerifyWardrobeSlot(helmetId, "capacete", helmetWardrobeSR, expected: helmetId != "helmet_default");
            VerifyWardrobeSlot(accessoryId, "acessÃ³rio", scarfWardrobeSR,
                expected: accessoryId.StartsWith("acc_lenco_") || accessoryId == "acc_cachecol_outono");
        }

        private void VerifyWardrobeSlot(string itemId, string slot, SpriteRenderer renderer, bool expected)
        {
            if (expected && (renderer == null || renderer.sprite == null || (!isOnFoot && !renderer.enabled)))
                Debug.LogWarning($"[Figurino] {itemId}: slot {slot} sem sprite ativo em {name}.", this);
        }

        private void UpdateWardrobeBellPosition()
        {
            if (wardrobeBellSR == null) return;
            wardrobeBellSR.flipX = facingDir < 0f;
            wardrobeBellSR.transform.localPosition = new Vector3(.47f * facingDir, 1.42f, 0f);
        }

        public void SetUISlow(bool pressed) => uiSlowPressed = pressed;
        public void SetUIFast(bool pressed) => uiFastPressed = pressed;
        public void SetUIReverse(bool pressed) => uiReversePressed = pressed;

        public void TeleportToX(float targetX)
        {
            if (isOnFoot) ToggleExploreMode();
            currentSpeed = 0f;
            verticalVelocity = 0f;
            jumpHeight = 0f;
            uiSlowPressed = uiFastPressed = uiReversePressed = false;
            minX = Mathf.Min(minX, targetX - 4f);
            transform.position = new Vector3(targetX, baseGroundY, 0f);
        }

        public void PetPuppy()
        {
            puppyPettingTimer = 3.2f;
            CurrentPuppyAnimState = FlorestaSpriteFactory.PuppyAnimState.RecebendoCarinho;
            FlorestaSoundFX.Instance?.PlayDogBark();
            onInfoMessage?.Invoke("Carinho no cachorrinho! Ele fechou os olhinhos de alegria e abanou o rabinho!");
        }

        public bool ToggleExploreMode()
        {
            // Modo a pé desabilitado: a ciclista permanece sempre na bicicleta.
            if (!isOnFoot) return false;
            {
                if (jumpHeight > 0.08f)
                {
                    onInfoMessage?.Invoke("Aguarde a bicicleta tocar o chÃ£o antes de descer.");
                    return false;
                }

                // Freia suavemente e imediatamente ao descer da bicicleta
                currentSpeed = 0f;
                uiSlowPressed = uiFastPressed = uiReversePressed = false;
                if (visualRoot != null)
                {
                    visualRoot.localPosition = Vector3.zero;
                    visualRoot.localRotation = Quaternion.identity;
                }

                isOnFoot = true;
                IsMovingOnFoot = false;
                footIdleTime = 0f;
                rideIdleTime = 0f;
                puppyPettingTimer = 0f;
                parkedBikeX = transform.position.x;
                smoothPuppyLocalX = 1.05f * facingDir;

                // Desloca a menina 1.45m Ã  frente da bicicleta estacionada para NUNCA sobrepor a roda ou o quadro!
                Vector3 pos = transform.position;
                pos.x = parkedBikeX + 1.45f * facingDir;
                transform.position = pos;

                if (bikeSR != null) bikeSR.enabled = false;

                if (helmetWardrobeSR != null) helmetWardrobeSR.enabled = false;
                if (clothingWardrobeSR != null) clothingWardrobeSR.enabled = false;
            if (scarfWardrobeSR != null) scarfWardrobeSR.enabled = false;
            if (wardrobeBellSR != null) wardrobeBellSR.enabled = false;
                if (basketDecorSR != null) basketDecorSR.enabled = false;
                if (basketPuppySR != null) basketPuppySR.enabled = false;
                if (girlTiaraSR != null) girlTiaraSR.enabled = false;
                if (handlebarStreamersSR != null) handlebarStreamersSR.enabled = false;
                if (rearWheelHubSR != null) rearWheelHubSR.gameObject.SetActive(false);
                if (frontWheelHubSR != null) frontWheelHubSR.gameObject.SetActive(false);
                if (puppyOutfitSR != null) puppyOutfitSR.enabled = false;
                if (customAccentBadgeSR != null) customAccentBadgeSR.enabled = false;
                CreateFootVisuals();
                CurrentPuppyAnimState = FlorestaSpriteFactory.PuppyAnimState.Feliz;
                FlorestaSoundFX.Instance?.PlayDogBark();
                onInfoMessage?.Invoke("VocÃª e o cachorrinho desceram da bicicleta! Caminhem juntos (A/D), faÃ§a carinho nele (C) ou aperte Q para voltar a pedalar.");
                return true;
            }

            if (Mathf.Abs(transform.position.x - parkedBikeX) > 9f)
            {
                onInfoMessage?.Invoke("Aproxime-se da bicicleta estacionada para voltar a pedalar.");
                return false;
            }

            isOnFoot = false;
            IsMovingOnFoot = false;
            rideIdleTime = 0f;
            CurrentPuppyAnimState = FlorestaSpriteFactory.PuppyAnimState.NaCestinha;
            if (walkingGirlSR != null) Destroy(walkingGirlSR.gameObject);
            if (walkingPuppySR != null) Destroy(walkingPuppySR.gameObject);
            if (parkedBikeSR != null) Destroy(parkedBikeSR.gameObject);

            // Reposiciona suavemente no selim da bicicleta estacionada
            Vector3 bikePos = transform.position;
            bikePos.x = parkedBikeX;
            transform.position = bikePos;
            if (visualRoot != null)
            {
                visualRoot.localPosition = new Vector3(0f, BikeVisualRoadOffsetY, 0f);
                visualRoot.localRotation = Quaternion.identity;
            }

            if (bikeSR != null) bikeSR.enabled = true;
            if (basketDecorSR != null) basketDecorSR.enabled = true;
            if (basketPuppySR != null) basketPuppySR.enabled = true;
            ApplyCustomizationVisuals();
            FlorestaSoundFX.Instance?.PlayDogBark();
            onInfoMessage?.Invoke("VocÃª e o cachorrinho voltaram Ã  bicicleta! Bom passeio pelo bosque!");
            return true;
        }

        private void CreateFootVisuals()
        {
            if (parkedBikeSprite == null)
                parkedBikeSprite = FlorestaSpriteFactory.ExtractRealParkedBikeSprite() ?? BuildParkedBikeSprite();
            if (walkingGirlFrames == null || walkingGirlFrames.Length == 0)
                walkingGirlFrames = FlorestaSpriteFactory.GetWalkingGirlSprites();
            if (walkingGirlSprite == null)
                walkingGirlSprite = (walkingGirlFrames != null && walkingGirlFrames.Length > 0)
                    ? walkingGirlFrames[0]
                    : (FlorestaSpriteFactory.ExtractRealWalkingGirlSprite() ?? BuildWalkingGirlSprite());
            if (walkingPuppySprite == null)
                walkingPuppySprite = FlorestaSpriteFactory.ExtractRealRunningPuppySprite();

            float parkedElev = trackGeneratorRef != null
                ? trackGeneratorRef.GetTrackElevationAtX(parkedBikeX, out _)
                : currentTrackElevation;

            GameObject bike = new GameObject("BicicletaEstacionada");
            bike.transform.position = new Vector3(parkedBikeX, baseGroundY + TireVisualGroundOffsetY + parkedElev, 0f);
            parkedBikeSR = bike.AddComponent<SpriteRenderer>();
            parkedBikeSR.sprite = parkedBikeSprite;
            parkedBikeSR.flipX = facingDir < 0f;
            parkedBikeSR.sortingOrder = WorldDepth.ComputeYSortOrder(baseGroundY, tieBreakerOffset: -2);
            BiomePropsFactory.AddContactShadow(bike.transform, new Vector3(0f, 0.02f, 0f), new Vector2(1.95f, 0.24f), WorldDepth.ParkedBikeShadow - 1);

            GameObject girl = new GameObject("MeninaExplorandoAPe");
            girl.transform.SetParent(transform, false);
            girl.transform.localPosition = new Vector3(0f, BikeVisualRoadOffsetY, 0f);
            walkingGirlSR = girl.AddComponent<SpriteRenderer>();
            walkingGirlSR.sprite = walkingGirlSprite;
            walkingGirlSR.flipX = facingDir < 0f;
            walkingGirlSR.sortingOrder = WorldDepth.PlayerLocalBikeOrGirl;
            BiomePropsFactory.AddContactShadow(girl.transform, new Vector3(0f, 0.01f, 0f), new Vector2(0.85f, 0.18f), WorldDepth.PlayerLocalShadow);

            if (walkingPuppySprite != null)
            {
                GameObject puppy = new GameObject("CachorrinhoExplorandoAPe");
                puppy.transform.SetParent(transform, false);
                puppy.transform.localPosition = new Vector3(1.05f * facingDir, BikeVisualRoadOffsetY, 0f);
                walkingPuppySR = puppy.AddComponent<SpriteRenderer>();
                walkingPuppySR.sprite = walkingPuppySprite;
                walkingPuppySR.flipX = facingDir < 0f;
                walkingPuppySR.sortingOrder = WorldDepth.PlayerLocalPuppy;
                BiomePropsFactory.AddContactShadow(puppy.transform, new Vector3(0f, 0.01f, 0f), new Vector2(0.72f, 0.16f), WorldDepth.PlayerLocalShadow);
                nextPuppyFootHeartTime = Time.time + 0.6f;
            }
        }

        /// <summary>
        /// Guirlanda florida de vime e quitutes coloridos (maÃ§Ã£, mel, pÃ£ozinho, amoras e laÃ§o)
        /// decorando a cesta dianteira da bicicleta ao lado do cachorrinho (120x92, 125 PPU).
        /// </summary>
        private static Sprite BuildBasketDecorationSprite()
        {
            if (cachedBasketDecorSprite != null) return cachedBasketDecorSprite;
            int w = 120, h = 92;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            for (int i = 0; i < clear.Length; i++) clear[i] = Color.clear;
            tex.SetPixels(clear);

            Color ink = new Color(0.23f, 0.11f, 0.08f, 1f);
            Color leafDark = new Color(0.22f, 0.48f, 0.16f, 1f);
            Color leafLight = new Color(0.46f, 0.74f, 0.24f, 1f);
            Color appleRed = new Color(0.92f, 0.24f, 0.24f, 1f);
            Color appleHigh = new Color(1f, 0.62f, 0.58f, 1f);
            Color honeyGold = new Color(0.98f, 0.76f, 0.20f, 1f);
            Color breadWarm = new Color(0.88f, 0.60f, 0.28f, 1f);
            Color berryPurple = new Color(0.58f, 0.26f, 0.76f, 1f);
            Color ribbonCoral = new Color(0.94f, 0.40f, 0.46f, 1f);
            Color flowerPink = new Color(1f, 0.52f, 0.70f, 1f);
            Color flowerYellow = new Color(1f, 0.88f, 0.26f, 1f);
            Color flowerBlue = new Color(0.48f, 0.80f, 1f, 1f);

            // 1. Quitutes aparecendo na borda da cesta (maÃ§Ã£ vermelha brilhante, pÃ£ozinho dourado, potinho de mel e amoras)
            // PÃ£ozinho / croissant artesanal Ã  esquerda da borda
            DrawSpriteCircle(tex, 32, 56, 11, ink);
            DrawSpriteCircle(tex, 32, 56, 9, breadWarm);
            DrawSpriteCircle(tex, 30, 58, 5, new Color(0.96f, 0.76f, 0.44f, 1f));

            // MaÃ§Ã£ vermelha lustrosa com cabinho e folha verde
            DrawSpriteCircle(tex, 48, 58, 12, ink);
            DrawSpriteCircle(tex, 48, 58, 10, appleRed);
            DrawSpriteCircle(tex, 45, 61, 3, appleHigh);
            FillSpriteRect(tex, 47, 68, 50, 74, ink);
            DrawSpriteCircle(tex, 53, 71, 4, leafLight);

            // Potinho de mel dourado com tampa creme na direita
            FillSpriteRect(tex, 72, 48, 92, 66, ink);
            FillSpriteRect(tex, 74, 50, 90, 63, honeyGold);
            FillSpriteRect(tex, 71, 63, 93, 69, ink);
            FillSpriteRect(tex, 73, 64, 91, 68, new Color(0.98f, 0.94f, 0.82f, 1f));

            // Cacho de frutinhas silvestres roxas
            int[] bx = { 61, 67, 64 };
            int[] by = { 54, 55, 60 };
            for (int i = 0; i < bx.Length; i++)
            {
                DrawSpriteCircle(tex, bx[i], by[i], 6, ink);
                DrawSpriteCircle(tex, bx[i], by[i], 4, berryPurple);
            }

            // 2. Guirlanda de hera e flores silvestres tranÃ§ada na frente da cesta de vime (y = 28..46)
            for (int i = 0; i < 7; i++)
            {
                int lx = 24 + i * 12;
                int ly = 36 - Mathf.RoundToInt(Mathf.Sin((i / 6f) * Mathf.PI) * 6f);
                DrawSpriteCircle(tex, lx, ly, 8, ink);
                DrawSpriteCircle(tex, lx, ly, 6, (i % 2 == 0) ? leafDark : leafLight);
            }

            // Flores coloridas ao longo da guirlanda da cesta
            int[] fx = { 28, 46, 64, 82 };
            int[] fy = { 36, 31, 31, 35 };
            Color[] fCols = { flowerPink, flowerYellow, flowerBlue, flowerPink };
            for (int i = 0; i < fx.Length; i++)
            {
                DrawSpriteCircle(tex, fx[i], fy[i], 8, ink);
                DrawSpriteCircle(tex, fx[i], fy[i], 6, fCols[i]);
                DrawSpriteCircle(tex, fx[i], fy[i], 2, Color.white);
            }

            // LaÃ§o coral charmoso na lateral da cesta
            DrawSpriteCircle(tex, 92, 38, 8, ink);
            DrawSpriteCircle(tex, 92, 38, 6, ribbonCoral);
            FillSpriteRect(tex, 88, 22, 93, 34, ink);
            FillSpriteRect(tex, 89, 24, 92, 33, ribbonCoral);
            FillSpriteRect(tex, 93, 22, 98, 34, ink);
            FillSpriteRect(tex, 94, 24, 97, 33, ribbonCoral);

            tex.Apply();
            cachedBasketDecorSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 125f);
            return cachedBasketDecorSprite;
        }

        /// <summary>
        /// Menina explorando a pÃ© em alta resoluÃ§Ã£o (160x220, 100 PPU) no mesmo estilo Cozy Storybook
        /// de girl_bike.png (capacete azul-turquesa, blusa listrada coral/creme, calÃ§a jeans, tÃªnis rosa e contorno #3B1C14).
        /// </summary>
        private static Sprite BuildWalkingGirlSprite()
        {
            int w = 160, h = 220;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            for (int i = 0; i < clear.Length; i++) clear[i] = Color.clear;
            tex.SetPixels(clear);

            Color ink = new Color(0.23f, 0.11f, 0.08f, 1f);
            Color skin = new Color(0.98f, 0.78f, 0.64f, 1f);
            Color blush = new Color(0.96f, 0.56f, 0.54f, 1f);
            Color hairDark = new Color(0.54f, 0.31f, 0.16f, 1f);
            Color hairMid = new Color(0.72f, 0.45f, 0.24f, 1f);
            Color helmetTeal = new Color(0.38f, 0.78f, 0.84f, 1f);
            Color helmetLight = new Color(0.62f, 0.90f, 0.94f, 1f);
            Color shirtCoral = new Color(0.94f, 0.48f, 0.36f, 1f);
            Color shirtCream = new Color(0.99f, 0.94f, 0.84f, 1f);
            Color jeansDark = new Color(0.26f, 0.46f, 0.68f, 1f);
            Color jeansMid = new Color(0.36f, 0.58f, 0.80f, 1f);
            Color shoePink = new Color(0.94f, 0.52f, 0.66f, 1f);

            int cx = 80;

            // 1. TÃªnis rosa e branco com contorno #3B1C14
            FillSpriteRect(tex, cx - 22, 4, cx - 2, 18, ink);
            FillSpriteRect(tex, cx - 19, 7, cx - 4, 15, shoePink);
            FillSpriteRect(tex, cx - 20, 5, cx - 3, 8, Color.white);

            FillSpriteRect(tex, cx + 2, 4, cx + 24, 18, ink);
            FillSpriteRect(tex, cx + 4, 7, cx + 21, 15, shoePink);
            FillSpriteRect(tex, cx + 3, 5, cx + 22, 8, Color.white);

            // 2. CalÃ§a jeans azul
            FillSpriteRect(tex, cx - 18, 18, cx - 3, 74, ink);
            FillSpriteRect(tex, cx - 15, 20, cx - 6, 72, jeansDark);
            FillSpriteRect(tex, cx + 3, 18, cx + 18, 74, ink);
            FillSpriteRect(tex, cx + 6, 20, cx + 15, 72, jeansMid);
            FillSpriteRect(tex, cx - 18, 62, cx + 18, 82, ink);
            FillSpriteRect(tex, cx - 15, 65, cx + 15, 79, jeansMid);

            // 3. Camiseta listrada coral e creme (idÃªntica a girl_bike.png)
            FillSpriteRect(tex, cx - 20, 78, cx + 20, 132, ink);
            for (int y = 81; y < 129; y++)
            {
                Color sc = (((y - 81) / 7) % 2 == 0) ? shirtCoral : shirtCream;
                FillSpriteRect(tex, cx - 17, y, cx + 17, y + 1, sc);
            }

            // BraÃ§os simpÃ¡ticos ao lado do corpo
            FillSpriteRect(tex, cx - 28, 84, cx - 17, 122, ink);
            FillSpriteRect(tex, cx - 25, 87, cx - 19, 114, skin);
            FillSpriteRect(tex, cx + 17, 84, cx + 28, 122, ink);
            FillSpriteRect(tex, cx + 19, 87, cx + 25, 114, skin);

            // 4. Cabelo castanho esvoaÃ§ante + rosto sorridente
            DrawSpriteCircle(tex, cx - 18, 138, 18, ink);
            DrawSpriteCircle(tex, cx - 18, 138, 15, hairDark);
            DrawSpriteCircle(tex, cx - 26, 128, 13, ink);
            DrawSpriteCircle(tex, cx - 26, 128, 10, hairMid);

            DrawSpriteCircle(tex, cx, 152, 24, ink);
            DrawSpriteCircle(tex, cx, 152, 21, skin);
            DrawSpriteCircle(tex, cx + 8, 146, 4, blush);
            DrawSpriteCircle(tex, cx + 10, 154, 3, ink); // Olho brilhante
            DrawSpriteCircle(tex, cx + 11, 155, 1, Color.white);
            FillSpriteRect(tex, cx + 6, 140, cx + 14, 143, ink); // Sorriso

            // 5. Capacete azul-turquesa arredondado com faixa branca
            for (int y = 156; y <= 186; y++)
            {
                int halfW = Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0f, 28f * 28f - (y - 156f) * (y - 156f))));
                FillSpriteRect(tex, cx - halfW - 3, y, cx + halfW + 3, y + 1, ink);
                FillSpriteRect(tex, cx - halfW, y, cx + halfW, y + 1, y > 172 ? helmetLight : helmetTeal);
            }
            FillSpriteRect(tex, cx - 28, 155, cx + 29, 161, ink);
            FillSpriteRect(tex, cx - 25, 157, cx + 26, 159, Color.white);

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 4f / (float)h), 92f);
        }

        /// <summary>
        /// Bicicleta rosa estacionada com o cachorrinho aguardando na cesta florida (220x150, 95 PPU).
        /// </summary>
        private static Sprite BuildParkedBikeSprite()
        {
            int w = 220, h = 150;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            for (int i = 0; i < clear.Length; i++) clear[i] = Color.clear;
            tex.SetPixels(clear);

            Color ink = new Color(0.23f, 0.11f, 0.08f, 1f);
            Color tire = new Color(0.20f, 0.18f, 0.18f, 1f);
            Color rim = new Color(0.94f, 0.92f, 0.88f, 1f);
            Color framePink = new Color(0.95f, 0.64f, 0.72f, 1f);
            Color basketWicker = new Color(0.82f, 0.56f, 0.28f, 1f);
            Color puppyFur = new Color(0.90f, 0.68f, 0.42f, 1f);

            // Rodas traseira e dianteira com aros claros
            int[] wx = { 54, 162 };
            for (int i = 0; i < wx.Length; i++)
            {
                DrawSpriteCircle(tex, wx[i], 36, 30, ink);
                DrawSpriteCircle(tex, wx[i], 36, 27, tire);
                DrawSpriteCircle(tex, wx[i], 36, 21, rim);
                DrawSpriteCircle(tex, wx[i], 36, 17, Color.clear);
                DrawSpriteCircle(tex, wx[i], 36, 5, ink);
            }

            // Quadro rosa pastel com contorno escuro
            FillSpriteRect(tex, 54, 34, 112, 42, ink);
            FillSpriteRect(tex, 56, 36, 110, 40, framePink);
            FillSpriteRect(tex, 92, 36, 102, 86, ink);
            FillSpriteRect(tex, 94, 38, 100, 84, framePink);
            FillSpriteRect(tex, 96, 56, 156, 64, ink);
            FillSpriteRect(tex, 98, 58, 154, 62, framePink);
            FillSpriteRect(tex, 150, 36, 160, 102, ink);
            FillSpriteRect(tex, 152, 38, 158, 100, framePink);

            // Selim marrom e guidÃ£o
            FillSpriteRect(tex, 82, 84, 108, 94, ink);
            FillSpriteRect(tex, 84, 86, 106, 92, basketWicker);
            FillSpriteRect(tex, 142, 98, 162, 106, ink);

            // Cesta de vime dianteira com o cachorrinho e flores
            FillSpriteRect(tex, 156, 68, 190, 96, ink);
            FillSpriteRect(tex, 159, 71, 187, 93, basketWicker);
            DrawSpriteCircle(tex, 173, 104, 13, ink);
            DrawSpriteCircle(tex, 173, 104, 10, puppyFur);
            DrawSpriteCircle(tex, 177, 106, 2, ink); // Olhinho do cachorrinho
            DrawSpriteCircle(tex, 164, 92, 5, new Color(1f, 0.48f, 0.66f, 1f));
            DrawSpriteCircle(tex, 182, 92, 5, new Color(1f, 0.88f, 0.26f, 1f));

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 6f / (float)h), 88f);
        }

        private static void FillSpriteRect(Texture2D tex, int x1, int y1, int x2, int y2, Color color)
        {
            for (int x = x1; x < x2; x++) for (int y = y1; y < y2; y++) tex.SetPixel(x, y, color);
        }

        private static void DrawSpriteCircle(Texture2D tex, int cx, int cy, int radius, Color color)
        {
            for (int x = cx - radius; x <= cx + radius; x++) for (int y = cy - radius; y <= cy + radius; y++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius
                    && x >= 0 && y >= 0 && x < tex.width && y < tex.height) tex.SetPixel(x, y, color);
        }

        // Estado de gestos tÃ¡teis para celular (arrasto horizontal = pedalar/voltar, arrasto cima = pular, toque = entregar)
        [SerializeField] private bool logTouchGestures;
        private Finger activeFinger;
        private Vector2 touchStartPos;
        private Vector2 touchLastPos;
        private double touchStartTime;
        private float touchTravelPx;
        private bool touchDragging;
        private bool touchSwipeJumped;
        private bool touchJumpPending;
        private bool touchTapPending;
        private bool touchSceneGesturesSuppressed;
        private float nextTouchSpeedLog;
        private readonly List<RaycastResult> touchUiHits = new List<RaycastResult>();

        private float MinimumDragPx => Mathf.Max(26f, Screen.width * .024f);

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            Touch.onFingerDown += OnTouchBegan;
            Touch.onFingerMove += OnTouchMoved;
            Touch.onFingerUp += OnTouchEnded;
        }

        private void OnDisable()
        {
            Touch.onFingerDown -= OnTouchBegan;
            Touch.onFingerMove -= OnTouchMoved;
            Touch.onFingerUp -= OnTouchEnded;
            EnhancedTouchSupport.Disable();
            ResetTouchGestureState();
        }

        public void SetTouchSceneGesturesSuppressed(bool suppressed)
        {
            touchSceneGesturesSuppressed = suppressed;
            if (suppressed) ResetTouchGestureState();
        }

        private void ResetTouchGestureState()
        {
            activeFinger = null;
            touchTravelPx = 0f;
            touchDragging = false;
            touchSwipeJumped = false;
            touchJumpPending = false;
            touchTapPending = false;
        }

        public void StopMovementForUI()
        {
            currentSpeed = 0f;
            uiSlowPressed = false;
            uiFastPressed = false;
            uiReversePressed = false;
            ResetTouchGestureState();
        }

        private bool IsTouchOverUi(Vector2 position)
        {
            EventSystem events = EventSystem.current;
            if (events == null) return false;
            events.RaycastAll(new PointerEventData(events) { position = position }, touchUiHits);
            bool overUi = touchUiHits.Exists(hit => hit.module is UnityEngine.UI.GraphicRaycaster);
            touchUiHits.Clear();
            return overUi;
        }

        private void OnTouchBegan(Finger finger)
        {
            if (activeFinger != null || inputLocked || touchSceneGesturesSuppressed || Screen.width <= 0) return;
            Touch touch = finger.currentTouch;
            if (IsTouchOverUi(touch.screenPosition)) return;

            activeFinger = finger;
            touchStartPos = touchLastPos = touch.screenPosition;
            touchStartTime = touch.time;
            touchTravelPx = 0f;
            touchDragging = false;
            touchSwipeJumped = false;
            nextTouchSpeedLog = 0f;
            LogTouchGesture("Began");
        }

        private void RecordTouchPosition(Vector2 position)
        {
            touchTravelPx += Vector2.Distance(position, touchLastPos);
            touchLastPos = position;
            touchDragging |= touchTravelPx >= MinimumDragPx;
        }

        private void OnTouchMoved(Finger finger)
        {
            if (finger != activeFinger) return;
            bool wasDragging = touchDragging;
            RecordTouchPosition(finger.currentTouch.screenPosition);
            if (!wasDragging && touchDragging) LogTouchGesture("Moved â†’ limiar de arrasto atingido");
            Vector2 offset = touchLastPos - touchStartPos;
            if (!touchSwipeJumped && offset.y >= Mathf.Max(55f, Screen.height * .075f)
                && offset.y > Mathf.Abs(offset.x) * 1.15f)
            {
                touchSwipeJumped = true;
                touchJumpPending = true;
            }
        }

        private void OnTouchEnded(Finger finger)
        {
            if (finger != activeFinger) return;
            Touch touch = finger.currentTouch;
            RecordTouchPosition(touch.screenPosition);
            bool tap = touch.phase == UnityEngine.InputSystem.TouchPhase.Ended && !touchDragging
                && !touchSwipeJumped && touchTravelPx < MinimumDragPx * .8f
                && touch.time - touchStartTime <= .28 && !IsTouchOverUi(touchLastPos);
            touchTapPending |= tap;
            LogTouchGesture(touch.phase + (tap ? " â†’ interaÃ§Ã£o" : ""), currentSpeed);
            activeFinger = null;
        }

        private void ReadDirectTouchDriveInput(
            out float touchTargetSpeed,
            out bool touchForward,
            out bool touchReverse,
            out bool touchJumpPressed,
            out bool touchTapDeliver)
        {
            touchJumpPressed = touchJumpPending;
            touchTapDeliver = touchTapPending;
            touchJumpPending = false;
            touchTapPending = false;

            float offsetX = activeFinger != null ? touchLastPos.x - touchStartPos.x : 0f;
            float minDragPx = MinimumDragPx;
            touchForward = offsetX >= minDragPx;
            touchReverse = offsetX <= -minDragPx;
            float maxDragPx = Mathf.Max(95f, Screen.width * .11f);
            float intensity = Mathf.InverseLerp(minDragPx, maxDragPx, Mathf.Abs(offsetX));
            touchTargetSpeed = touchForward ? Mathf.Lerp(slowSpeed, fastSpeed, intensity)
                : touchReverse ? reverseSpeed : 0f;
        }

        private void LogTouchGesture(string phase, float requestedSpeed = 0f)
        {
            if (!logTouchGestures) return;
            ResolveDeliveryTarget(trackGeneratorRef, transform.position.x, float.PositiveInfinity,
                out ForestAnimal animal, out float animalDistance, out VillageResident resident, out float residentDistance,
                out bool pickResident);
            string target = pickResident ? resident.residentName : animal != null ? animal.animalName : "nenhum";
            float distance = pickResident ? residentDistance : animalDistance;
            string distanceText = float.IsInfinity(distance) ? "â€”" : $"{distance:0.00}";
            Debug.Log($"[Toque] {phase} | deslocamento acumulado {touchTravelPx:0.0}px | " +
                $"horizontal {touchLastPos.x - touchStartPos.x:0.0}px | alvo {requestedSpeed:0.00} u/s | " +
                $"velocidade aplicada {currentSpeed:0.00} u/s | pedido {target}, distÃ¢ncia {distanceText} u", this);
        }

        private void Update()
        {
            float baseTargetSpeed = 0f;
            bool actionPressed = false;
            bool bellPressed = false;
            bool jumpPressed = false;
            bool faroPressed = false;

            if (inputLocked)
            {
                ResetTouchGestureState();
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, acceleration * 2f * Time.deltaTime);
                return;
            }

            ReadDirectTouchDriveInput(
                out float touchTargetSpeed,
                out bool touchForward,
                out bool touchReverse,
                out bool touchJumpPressed,
                out bool touchTapDeliver);

            if (touchJumpPressed) jumpPressed = true;
            if (touchTapDeliver) actionPressed = true;

            if (Keyboard.current != null)
            {
                bool right = Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed;
                bool left = Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed;
                bool shift = Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;

                if (uiFastPressed || (right && shift)) baseTargetSpeed = fastSpeed;
                else if (touchForward || touchReverse) baseTargetSpeed = touchTargetSpeed;
                else if (uiSlowPressed || right) baseTargetSpeed = slowSpeed;
                else if (uiReversePressed || left) baseTargetSpeed = reverseSpeed;

                if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame)
                    actionPressed = true;
                if (Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame)
                    jumpPressed = true;
                bellPressed = Keyboard.current.bKey.wasPressedThisFrame;
                faroPressed = Keyboard.current.fKey.wasPressedThisFrame;
                if (Keyboard.current.cKey.wasPressedThisFrame) PetPuppy();
            }
            else
            {
                if (uiFastPressed) baseTargetSpeed = fastSpeed;
                else if (touchForward || touchReverse) baseTargetSpeed = touchTargetSpeed;
                else if (uiSlowPressed) baseTargetSpeed = slowSpeed;
                else if (uiReversePressed) baseTargetSpeed = reverseSpeed;
            }

            if (faroPressed) SetFaroMode(!isFaroMode);
            if (bellPressed) RingBell();
            if (jumpPressed) TriggerJump();

            if (lastAppliedScoreTier >= 0 && (score / 150) > lastAppliedScoreTier)
            {
                ApplyCustomizationVisuals();
                FlorestaSoundFX.Instance?.PlayStar();
            }

            float comboBoost = happyCombo >= 3 ? 1.18f : 1f;
            float thirstPenalty = waterLevel <= 1f ? 0.55f : 1f;
            float stumblePenalty = stumbleTimer > 0f ? 0.72f : 1f;
            float targetSpeed = baseTargetSpeed * slopeMultiplier * bikeSpeedMultiplier * comboBoost * thirstPenalty * stumblePenalty;
            int pedalingLevel = PlayerProgressManager.Instance != null
                ? PlayerProgressManager.Instance.GetSkillLevel(PlayerSkillKind.Pedalada) : 0;
            if (slopeTiltDeg > 0f) targetSpeed *= 1f + pedalingLevel * 0.06f;
            if (isFaroMode || isOnFoot) targetSpeed = 0f;

            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.deltaTime);
            if (logTouchGestures && activeFinger != null && touchDragging && Time.unscaledTime >= nextTouchSpeedLog)
            {
                nextTouchSpeedLog = Time.unscaledTime + .2f;
                LogTouchGesture("Moved", targetSpeed);
            }

            // FÃ­sica vertical do salto (rampas ou pulo manual)
            if (jumpHeight > 0f || verticalVelocity > 0f)
            {
                verticalVelocity += jumpGravity * Time.deltaTime;
                jumpHeight += verticalVelocity * Time.deltaTime;
                if (jumpHeight <= 0f)
                {
                    jumpHeight = 0f;
                    verticalVelocity = 0f;
                }
            }

            Vector3 pos = transform.position;
            bool footRight = uiFastPressed || uiSlowPressed || touchForward || (Keyboard.current != null
                && (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed));
            bool footLeft = uiReversePressed || touchReverse || (Keyboard.current != null
                && (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed));
            float moveX = isOnFoot ? ((footRight ? 1f : 0f) - (footLeft ? 1f : 0f)) * 2f : currentSpeed;
            float nextX = pos.x + moveX * Time.deltaTime;
            int explorationLevel = PlayerProgressManager.Instance != null
                ? PlayerProgressManager.Instance.GetSkillLevel(PlayerSkillKind.Exploracao) : 0;
            float walkRange = 7f + explorationLevel;
            pos.x = isOnFoot ? Mathf.Clamp(nextX, parkedBikeX - walkRange, parkedBikeX + walkRange)
                : (infiniteRoad ? Mathf.Max(minX, nextX) : Mathf.Clamp(nextX, minX, maxX));

            // ColisÃ£o fÃ­sica real contra obstÃ¡culos sÃ³lidos na trilha (Pedra, Tronco, Raiz):
            // A bicicleta/menina NUNCA atravessa uma pedra sÃ³lida pelo chÃ£o â€” para/recua suavemente atÃ© saltar (W / Pular)!
            ResolveSolidObstacleCollisions(ref pos, moveX);

            // ElevaÃ§Ã£o fÃ­sica real com amostragem nas DUAS rodas (-0.842m e +0.842m, metade exata do entre-eixos de girl_bike.png em 1.10x)
            // sobre ponte, colinas e rampas: garante apoio exato dos dois pneus na madeira sem afundar nem flutuar!
            if (trackGeneratorRef != null)
            {
                const float wheelHalfSpan = 0.842f;
                float rearX = pos.x - wheelHalfSpan;
                float frontX = pos.x + wheelHalfSpan;
                float rearElev = trackGeneratorRef.GetTrackElevationAtX(rearX, out _)
                               + JumpRamp.EvaluateActiveRampSurfaceAtX(rearX);
                float frontElev = trackGeneratorRef.GetTrackElevationAtX(frontX, out _)
                                + JumpRamp.EvaluateActiveRampSurfaceAtX(frontX);
                currentTrackElevation = 0.5f * (rearElev + frontElev);
                currentTrackPitchDeg = Mathf.Atan2(frontElev - rearElev, wheelHalfSpan * 2f) * Mathf.Rad2Deg;
            }
            else
            {
                currentTrackElevation = 0f;
                currentTrackPitchDeg = 0f;
            }

            pos.y = baseGroundY + currentTrackElevation + jumpHeight;
            if ((pos.x <= minX && currentSpeed < 0f) || (!infiniteRoad && pos.x >= maxX && currentSpeed > 0f))
                currentSpeed = 0f;
            float travelledX = pos.x - transform.position.x;
            transform.position = pos;

            if (distanceKm > maxDistanceKm) maxDistanceKm = distanceKm;

            // Vira o sprite se estiver voltando pela estrada
            if (currentSpeed > 0.25f || moveX > 0.1f) { facingDir = 1f; if (bikeSR != null) bikeSR.flipX = false; }
            else if (currentSpeed < -0.25f || moveX < -0.1f) { facingDir = -1f; if (bikeSR != null) bikeSR.flipX = true; }

            if (helmetWardrobeSR != null)
            {
                helmetWardrobeSR.flipX = facingDir < 0f;
                helmetWardrobeSR.transform.localPosition = new Vector3(-0.025f * facingDir, -0.035f, 0f);
            }
            if (clothingWardrobeSR != null) clothingWardrobeSR.flipX = facingDir < 0f;
            if (scarfWardrobeSR != null) scarfWardrobeSR.flipX = facingDir < 0f;
            UpdateWardrobeBellPosition();

            if (basketDecorSR != null)
            {
                basketDecorSR.flipX = facingDir < 0f;
                basketDecorSR.transform.localPosition = new Vector3(.74f * facingDir, 1.08f, 0f);
            }

            // Atualiza cabelo comprido / rabo de cavalo (alto e longe da roda!), tiara, fitas e florzinhas das rodas
            if (!isOnFoot)
            {
                float speedNorm = Mathf.Clamp01(Mathf.Abs(currentSpeed) / Mathf.Max(1f, fastSpeed));
                if (girlTiaraSR != null)
                {
                    girlTiaraSR.flipX = facingDir < 0f;
                    girlTiaraSR.transform.localPosition = new Vector3(-0.14f * facingDir, 2.34f, 0f);
                }
                if (handlebarStreamersSR != null)
                {
                    handlebarStreamersSR.flipX = facingDir < 0f;
                    handlebarStreamersSR.transform.localPosition = new Vector3(0.46f * facingDir, 1.38f, 0f);
                    ribbonPhase = Mathf.Repeat(ribbonPhase + Time.deltaTime * (3f + speedNorm * 8f), Mathf.PI * 2f);
                    float streamerWave = Mathf.Sin(ribbonPhase) * (1.5f + speedNorm * 6.5f);
                    handlebarStreamersSR.transform.localRotation = Quaternion.Euler(0f, 0f, -(streamerWave * facingDir));
                }
                wheelHubSpinDeg = Mathf.Repeat(wheelHubSpinDeg - travelledX / VisualWheelRadius * Mathf.Rad2Deg, 360f);
                if (rearWheelHubSR != null)
                {
                    rearWheelHubSR.transform.localPosition = new Vector3(-0.842f * facingDir, 0.56f, 0f);
                    rearWheelHubSR.transform.localRotation = Quaternion.Euler(0f, 0f, wheelHubSpinDeg);
                }
                if (frontWheelHubSR != null)
                {
                    frontWheelHubSR.transform.localPosition = new Vector3(0.842f * facingDir, 0.56f, 0f);
                    frontWheelHubSR.transform.localRotation = Quaternion.Euler(0f, 0f, wheelHubSpinDeg);
                }
                if (puppyOutfitSR != null)
                {
                    puppyOutfitSR.flipX = facingDir < 0f;
                    puppyOutfitSR.transform.localPosition = new Vector3(0.01f * facingDir, -0.02f, -0.005f);
                }
            }
            if (basketPuppySR != null && !isOnFoot)
            {
                basketPuppySR.flipX = facingDir < 0f;
                bool isMovingBike = Mathf.Abs(currentSpeed) > 0.12f;
                if (isMovingBike) rideIdleTime = 0f;
                else rideIdleTime += Time.deltaTime;
                if (puppyPettingTimer > 0f) puppyPettingTimer -= Time.deltaTime;

                FlorestaSpriteFactory.PuppyAnimState basketState;
                if (puppyPettingTimer > 0f)
                    basketState = FlorestaSpriteFactory.PuppyAnimState.RecebendoCarinho;
                else if (isFaroMode || BasketPuppyNoticesAnimal())
                    basketState = FlorestaSpriteFactory.PuppyAnimState.Curioso;
                else if (rideIdleTime > 8.0f)
                    basketState = FlorestaSpriteFactory.PuppyAnimState.Descansando;
                else if (rideIdleTime > 3.5f && Mathf.FloorToInt(rideIdleTime) % 3 == 0)
                    basketState = FlorestaSpriteFactory.PuppyAnimState.Curioso;
                else
                    basketState = FlorestaSpriteFactory.PuppyAnimState.NaCestinha;

                CurrentPuppyAnimState = basketState;
                Sprite[] bFrames = FlorestaSpriteFactory.GetBasketPuppyStateFrames(basketState);
                if (customDogBreedSprite != null)
                {
                    basketPuppySR.sprite = customDogBreedSprite;
                }
                else if (bFrames != null && bFrames.Length > 0)
                {
                    float bRate = (basketState == FlorestaSpriteFactory.PuppyAnimState.RecebendoCarinho) ? 6.5f
                        : (basketState == FlorestaSpriteFactory.PuppyAnimState.Descansando ? 1.5f
                        : (isMovingBike ? 5.2f : 2.6f));
                    int bIdx = Mathf.FloorToInt(Time.time * bRate) % bFrames.Length;
                    if (basketState == FlorestaSpriteFactory.PuppyAnimState.NaCestinha && bFrames.Length == 3)
                        bIdx = Mathf.Repeat(Time.time, 4.2f) < .13f ? 2 : bIdx % 2;
                    basketPuppySR.sprite = bFrames[bIdx];
                }
                // OscilaÃ§Ã£o leve ligada Ã  bicicleta, mantendo o corpo do cÃ£o apoiado no cesto
                float bikeLinkFreq = isMovingBike ? (3.8f + Mathf.Abs(currentSpeed) * 0.35f) : 1.6f;
                float basketBob = isMovingBike
                    ? Mathf.Sin(Time.time * bikeLinkFreq) * 0.006f
                    : Mathf.Sin(Time.time * 1.6f) * 0.002f;
                basketPuppySR.transform.localPosition = new Vector3(0.799f * facingDir, 1.357f + basketBob, 0f);
                float basketBreath = Mathf.Sin(Time.time * (isMovingBike ? 2.6f : 1.9f)) * .012f;
                basketPuppySR.transform.localScale = new Vector3(1f, 1f + basketBreath, 1f);
                float curiousTilt = (basketState == FlorestaSpriteFactory.PuppyAnimState.Curioso)
                    ? Mathf.Sin(Time.time * 2.2f) * 2.5f : 0f;
                basketPuppySR.transform.localRotation = Quaternion.Lerp(
                    basketPuppySR.transform.localRotation,
                    Quaternion.Euler(0f, 0f, curiousTilt),
                    8f * Time.deltaTime);

                if (puppyPettingTimer > 0f && Time.time >= nextPuppyFootHeartTime)
                {
                    nextPuppyFootHeartTime = Time.time + 0.6f;
                    GameObject heartObj = new GameObject("CoracaoCachorrinhoCesta");
                    heartObj.transform.position = basketPuppySR.transform.position + new Vector3(0f, 0.65f, 0f);
                    heartObj.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
                    SpriteRenderer hsr = heartObj.AddComponent<SpriteRenderer>();
                    hsr.sprite = FlorestaSpriteFactory.CreateHeartIconSprite();
                    hsr.sortingOrder = 16;
                    heartObj.AddComponent<FallingParticle>().Init(new Vector3(Random.Range(-0.22f, 0.22f), 0.85f, 0f), -0.3f, 0.95f);
                }
            }

            // Sede do cachorrinho + som ofegante quando Ã¡gua estÃ¡ baixa
            float drain = Mathf.Abs(currentSpeed) > 0.2f ? (Mathf.Abs(currentSpeed) > 5f ? 1.45f : 0.95f) : 0.25f;
            waterLevel = Mathf.Max(0f, waterLevel - waterDrainPerSecond * drain * Time.deltaTime);
            if (waterLevel < 25f && Time.time - lastThirstSoundTime > 7.5f)
            {
                lastThirstSoundTime = Time.time;
                FlorestaSoundFX.Instance?.PlayThirst();
            }

            IsMovingOnFoot = isOnFoot && Mathf.Abs(travelledX) > 0.05f * Time.deltaTime;

            if (!isOnFoot && Mathf.Abs(currentSpeed) > 1.2f && !string.IsNullOrEmpty(equippedTrailId) && equippedTrailId != "trail_default" && Time.time >= nextBikeTrailSpawnTime)
            {
                nextBikeTrailSpawnTime = Time.time + 0.14f;
                GameObject trailObj = new GameObject("BikeTrailFX");
                trailObj.transform.position = transform.position + new Vector3(-0.95f * facingDir, 0.35f + Random.Range(-0.12f, 0.28f), 0f);
                trailObj.transform.localScale = Vector3.one * Random.Range(0.28f, 0.42f);
                SpriteRenderer tsr = trailObj.AddComponent<SpriteRenderer>();
                tsr.sprite = equippedTrailId == "trail_coracoes"
                    ? FlorestaSpriteFactory.CreateHeartIconSprite()
                    : StorybookUISpriteFactory.GetIcon(StorybookUISpriteFactory.UIIconKind.Star);
                tsr.color = equippedTrailId switch
                {
                    "trail_petalas"  => new Color(1f, 0.56f, 0.78f, 0.92f),
                    "trail_estrelas" => new Color(1f, 0.90f, 0.28f, 0.95f),
                    "trail_folhas"   => new Color(0.96f, 0.54f, 0.18f, 0.92f),
                    _                => new Color(1f, 0.34f, 0.48f, 0.92f)
                };
                tsr.sortingOrder = 15;
                trailObj.AddComponent<FallingParticle>().Init(new Vector3(-facingDir * Random.Range(0.4f, 1.1f), Random.Range(0.35f, 0.95f), 0f), -0.6f, 0.75f);
            }

            UpdateVisualAnimation();
            if (walkingGirlSR != null)
            {
                walkingGirlSR.flipX = facingDir < 0f;
                bool isMovingFoot = IsMovingOnFoot;
                if (walkingGirlFrames != null && walkingGirlFrames.Length >= 3)
                {
                    if (isMovingFoot)
                    {
                        int stepFrame = 1 + (Mathf.FloorToInt(Time.time * 7.5f) % 2);
                        walkingGirlSR.sprite = walkingGirlFrames[stepFrame];
                    }
                    else
                    {
                        walkingGirlSR.sprite = walkingGirlFrames[0];
                    }
                }
                float girlBob = isMovingFoot ? Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.04f : Mathf.Sin(Time.time * 2.4f) * 0.01f;
                walkingGirlSR.transform.localPosition = new Vector3(0f, girlBob, 0f);
            }
            if (walkingPuppySR != null)
            {
                walkingPuppySR.flipX = facingDir < 0f;
                bool isMovingFoot = IsMovingOnFoot;
                if (isMovingFoot) footIdleTime = 0f;
                else footIdleTime += Time.deltaTime;

                if (puppyPettingTimer > 0f) puppyPettingTimer -= Time.deltaTime;

                // Determina o estado animado dentre os 8 estados do cachorrinho
                FlorestaSpriteFactory.PuppyAnimState state;
                if (puppyPettingTimer > 0f)
                    state = FlorestaSpriteFactory.PuppyAnimState.RecebendoCarinho;
                else if (isFaroMode)
                    state = FlorestaSpriteFactory.PuppyAnimState.Farejando;
                else if (isMovingFoot)
                    state = FlorestaSpriteFactory.PuppyAnimState.Correndo;
                else if (footIdleTime > 7.5f)
                    state = FlorestaSpriteFactory.PuppyAnimState.Descansando;
                else if (footIdleTime > 3.6f && Mathf.FloorToInt(footIdleTime) % 3 == 0)
                    state = FlorestaSpriteFactory.PuppyAnimState.Curioso;
                else if (footIdleTime < 2.2f)
                    state = FlorestaSpriteFactory.PuppyAnimState.Feliz;
                else
                    state = FlorestaSpriteFactory.PuppyAnimState.Sentado;

                CurrentPuppyAnimState = state;
                Sprite[] pFrames = FlorestaSpriteFactory.GetPuppyStateFrames(state);
                if (pFrames != null && pFrames.Length > 0)
                {
                    float animRate = (state == FlorestaSpriteFactory.PuppyAnimState.Correndo) ? 9.5f
                        : (state == FlorestaSpriteFactory.PuppyAnimState.RecebendoCarinho ? 7.2f
                        : (state == FlorestaSpriteFactory.PuppyAnimState.Descansando ? 1.8f : 4.8f));
                    puppyStride = Mathf.Repeat(puppyStride + Mathf.Abs(travelledX) / .76f, 1f);
                    int pIdx = state == FlorestaSpriteFactory.PuppyAnimState.Correndo
                        ? Mathf.Min(pFrames.Length - 1, Mathf.FloorToInt(puppyStride * pFrames.Length))
                        : Mathf.FloorToInt(Time.time * animRate) % pFrames.Length;
                    walkingPuppySR.sprite = pFrames[pIdx];
                }

                // MantÃ©m distÃ¢ncia natural e suave da menina e contorna a bicicleta estacionada sem teleporte nem travessia!
                float desiredLocalX = (isMovingFoot ? 1.12f : 0.96f) * facingDir;
                float candidateWorldX = transform.position.x + desiredLocalX;
                if (Mathf.Abs(candidateWorldX - parkedBikeX) < 1.20f)
                {
                    float pushDir = (transform.position.x >= parkedBikeX) ? 1f : -1f;
                    desiredLocalX = 1.22f * pushDir;
                }
                smoothPuppyLocalX = Mathf.SmoothDamp(smoothPuppyLocalX, desiredLocalX, ref smoothPuppyVelX, 0.22f, 6.5f, Time.deltaTime);
                walkingPuppySR.transform.localPosition = new Vector3(smoothPuppyLocalX, 0f, 0f);

                // InclinaÃ§Ã£o suave de curiosidade / respiraÃ§Ã£o natural no estado Parado e Descansando
                float puppyTilt = (state == FlorestaSpriteFactory.PuppyAnimState.Curioso)
                    ? Mathf.Sin(Time.time * 2.8f) * 8.5f
                    : (state == FlorestaSpriteFactory.PuppyAnimState.Farejando ? -5f * facingDir : 0f);
                walkingPuppySR.transform.localRotation = Quaternion.Lerp(
                    walkingPuppySR.transform.localRotation,
                    Quaternion.Euler(0f, 0f, puppyTilt),
                    8f * Time.deltaTime);
                float breathScale = (state == FlorestaSpriteFactory.PuppyAnimState.Sentado || state == FlorestaSpriteFactory.PuppyAnimState.Descansando)
                    ? 1f + Mathf.Sin(Time.time * 2.4f) * 0.025f : 1f;
                walkingPuppySR.transform.localScale = new Vector3(1f, breathScale, 1f);

                if (puppyPettingTimer > 0f && Time.time >= nextPuppyFootHeartTime)
                {
                    nextPuppyFootHeartTime = Time.time + .65f;
                    GameObject heartObj = new GameObject("CoracaoCachorrinhoAPe");
                    heartObj.transform.position = walkingPuppySR.transform.position + new Vector3(0f, 0.78f, 0f);
                    heartObj.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
                    SpriteRenderer hsr = heartObj.AddComponent<SpriteRenderer>();
                    hsr.sprite = FlorestaSpriteFactory.CreateHeartIconSprite();
                    hsr.sortingOrder = 16;
                    heartObj.AddComponent<FallingParticle>().Init(new Vector3(Random.Range(-0.22f, 0.22f), 0.85f, 0f), -0.3f, 0.95f);
                }
            }

            if (actionPressed)
            {
                if (digSiteRef != null && digSiteRef.isActive && digSiteRef.playerNearby && !digSiteRef.isCompleted)
                    digSiteRef.HelpDig();
                else if (!TryInteractNearbyEvent())
                    ThrowFood();
            }
        }

        public void RingBell()
        {
            FlorestaSoundFX.Instance?.PlayBell();
            if (trackGeneratorRef != null)
            {
                var animals = trackGeneratorRef.ActiveAnimals;
                for (int i = 0; i < animals.Count; i++)
                {
                    ForestAnimal a = animals[i];
                    if (a != null && Mathf.Abs(a.transform.position.x - transform.position.x) < 10f)
                        a.OnBellHeard();
                }
            }
            onInfoMessage?.Invoke("Trim-trim! A campainha chamou a atencao dos bichinhos por perto!");
        }

        public bool TryInteractNearbyEvent()
        {
            if (trackGeneratorRef == null) return false;
            var events = trackGeneratorRef.ActiveEvents;
            TrailAdventureEvent best = null;
            float bestD = 4.5f;
            for (int i = 0; i < events.Count; i++)
            {
                TrailAdventureEvent ev = events[i];
                if (ev == null || ev.isCompleted) continue;
                float d = Mathf.Abs(ev.transform.position.x - transform.position.x);
                if (d < bestD)
                {
                    bestD = d;
                    best = ev;
                }
            }

            if (best != null && best.TryInteract(this, out string msg))
            {
                onInfoMessage?.Invoke(msg);
                return true;
            }
            return false;
        }

        public void TriggerJump(float customVelocity = -1f)
        {
            if (jumpHeight > 0.28f) return; // Permite pular com resposta imediata no chÃ£o ou durante um solavanco baixo
            verticalVelocity = customVelocity > 0f ? customVelocity : manualJumpVelocity;
            FlorestaSoundFX.Instance?.PlayJump();
        }

        private static void AddWheelSpokes(Transform hub, Sprite sprite)
        {
            var spokes = new GameObject("RaiosDaRoda");
            spokes.transform.SetParent(hub, false);
            SpriteRenderer renderer = spokes.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = WorldDepth.PlayerLocalBikeOrGirl - 1;
        }

        private static Sprite CreateWheelSpokeSprite()
        {
            const int size = 80;
            const float center = (size - 1) * .5f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            Color32 spoke = new Color32(119, 139, 142, 192);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float radius = Mathf.Sqrt(dx * dx + dy * dy);
                    if (radius < 5f || radius > 32f) continue;
                    float angle = Mathf.Atan2(dy, dx) + .13f;
                    float rayAngle = Mathf.PI / 4f;
                    float offset = Mathf.Repeat(angle + rayAngle * .5f, rayAngle) - rayAngle * .5f;
                    if (Mathf.Abs(offset) * radius < .75f) pixels[y * size + x] = spoke;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size / (2f * VisualWheelRadius));
        }

        private bool BasketPuppyNoticesAnimal()
        {
            if (Time.time < nextBasketLookCheck) return basketAnimalNearby;
            nextBasketLookCheck = Time.time + .22f;
            basketAnimalNearby = false;
            if (trackGeneratorRef == null) return false;
            foreach (ForestAnimal animal in trackGeneratorRef.ActiveAnimals)
            {
                if (animal == null) continue;
                float ahead = (animal.transform.position.x - transform.position.x) * facingDir;
                if (ahead < .8f || ahead > 4.6f) continue;
                basketAnimalNearby = true;
                break;
            }
            return basketAnimalNearby;
        }

        private void UpdateVisualAnimation()
        {
            if (visualRoot == null) return;
            float absSpd = Mathf.Abs(currentSpeed);
            // A inclinaÃ§Ã£o da trilha estÃ¡ no espaÃ§o do mundo (nÃ£o inverte com flipX) e usa a altura real roda-a-roda!
            float combinedSlopeDeg = trackGeneratorRef != null ? currentTrackPitchDeg : slopeTiltDeg;
            float slopeAlignBlend = Mathf.Clamp01(Mathf.Abs(combinedSlopeDeg) / 2.2f);
            if (jumpHeight > 0.05f)
            {
                // Inclina o nariz da bicicleta suavemente no ar durante o salto
                float airTilt = Mathf.Clamp(verticalVelocity * 1.9f, -14f, 16f) * facingDir;
                visualRoot.localPosition = new Vector3(0f, BikeVisualRoadOffsetY, 0f);
                visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, Quaternion.Euler(0f, 0f, airTilt), 10f * Time.deltaTime);
            }
            else if (absSpd > 0.15f)
            {
                float freq = absSpd > 4.5f ? 14f : 7.5f;
                bool onElevatedDeck = currentTrackElevation > 0.005f;
                float bobAmp = onElevatedDeck ? 0f : Mathf.Lerp(0.040f, 0.010f, slopeAlignBlend);
                float bob = Mathf.Abs(Mathf.Sin(Time.time * freq)) * bobAmp;
                // Em pontes, rampas e subidas zera a inclinaÃ§Ã£o artificial para frente para o pneu dianteiro nunca afundar!
                float forwardLean = onElevatedDeck ? 0f : -Mathf.Clamp(currentSpeed / Mathf.Max(1f, fastSpeed), -1f, 1f) * 1.8f * (1f - slopeAlignBlend);
                float tilt = combinedSlopeDeg + forwardLean;
                visualRoot.localPosition = new Vector3(0f, BikeVisualRoadOffsetY + bob, 0f);
                float rotSpeed = onElevatedDeck ? 32f : 26f;
                visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, Quaternion.Euler(0f, 0f, tilt), rotSpeed * Time.deltaTime);
            }
            else
            {
                visualRoot.localPosition = Vector3.Lerp(
                    visualRoot.localPosition,
                    new Vector3(0f, BikeVisualRoadOffsetY, 0f),
                    12f * Time.deltaTime);
                visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, Quaternion.Euler(0f, 0f, combinedSlopeDeg), 16f * Time.deltaTime);
            }
        }

        public const float DeliveryProximityRadius = 8.5f;

        /// <summary>
        /// Fonte Ãºnica de verdade para resolver qual animal ou morador faminto estÃ¡ no alcance de entrega.
        /// Compartilhada entre o HUD (FlorestaSceneManager) e a entrega real (ThrowFood).
        /// </summary>
        public static void ResolveDeliveryTarget(
            InfiniteTrackGenerator track,
            float playerX,
            float maxRadius,
            out ForestAnimal targetAnimal,
            out float bestAnimalDist,
            out VillageResident targetResident,
            out float bestResidentDist,
            out bool pickResident)
        {
            targetAnimal = null;
            bestAnimalDist = float.PositiveInfinity;
            targetResident = null;
            bestResidentDist = float.PositiveInfinity;
            pickResident = false;

            if (track == null) return;

            var animals = track.ActiveAnimals;
            for (int i = 0; i < animals.Count; i++)
            {
                ForestAnimal a = animals[i];
                if (a == null || a.isFullySatisfied
                    || a.emotion == ForestAnimal.EmotionState.Saciado
                    || a.emotion == ForestAnimal.EmotionState.Cavando)
                    continue;

                float d = Mathf.Abs(a.transform.position.x - playerX);
                if (d <= maxRadius && d < bestAnimalDist)
                {
                    bestAnimalDist = d;
                    targetAnimal = a;
                }
            }

            var residents = track.ActiveResidents;
            for (int i = 0; i < residents.Count; i++)
            {
                VillageResident r = residents[i];
                if (r == null || r.isHelped) continue;

                float d = Mathf.Abs(r.transform.position.x - playerX);
                if (d <= maxRadius && d < bestResidentDist)
                {
                    bestResidentDist = d;
                    targetResident = r;
                }
            }

            pickResident = targetResident != null && (targetAnimal == null || bestResidentDist < bestAnimalDist);
        }

        public void ThrowFood()
        {
            // Debounceia tambÃ©m tentativas sem item ou fora de alcance, evitando mensagens e
            // entregas acidentais em outro alvo quando a tela recebe um toque duplo.
            if (Time.time - lastThrowTime < 0.65f) return;
            lastThrowTime = Time.time;

            // Usa exatamente a mesma resoluÃ§Ã£o de alvo do HUD e do botÃ£o Entregar.
            ResolveDeliveryTarget(
                trackGeneratorRef,
                transform.position.x,
                DeliveryProximityRadius,
                out ForestAnimal targetAnimal,
                out _,
                out VillageResident targetResident,
                out _,
                out bool deliverToResident);

            if (targetAnimal == null && targetResident == null)
            {
                onInfoMessage?.Invoke("Aproxime-se de um animal para entregar o lanche!");
                return;
            }

            FoodType wanted = deliverToResident ? targetResident.wantedFood : targetAnimal.wantedFood;
            int requiredAmount = deliverToResident ? 1 : Mathf.Max(1, targetAnimal.RemainingOrderQuantity);
            int availableAmount = CountFoodInBasket(wanted);
            if (availableAmount < requiredAmount)
            {
                // A entrega Ã© atÃ´mica: nÃ£o consome nada se faltar qualquer unidade.
                FlorestaSoundFX.Instance?.PlayWrong();
                string foodName = FoodInfo.GetDisplayName(wanted);
                int missing = requiredAmount - availableAmount;
                string unit = missing == 1 ? GetSingularFoodName(wanted) : PluralizeFoodName(foodName);
                onInfoMessage?.Invoke($"Falta{(missing == 1 ? "" : "m")} {missing} {unit} na cesta.");
                return;
            }

            if (!deliverToResident && targetAnimal.kind == ParkSpriteFactory.AnimalKind.Lobo && targetAnimal.isWolfCautious)
            {
                targetAnimal.ReceiveFoodBatch(wanted, requiredAmount);
                onInfoMessage?.Invoke("O lobo ainda estÃ¡ assustado. Pedale devagar e tente novamente.");
                return;
            }

            FoodType chosen = wanted;
            if (!TryConsumeFood(chosen, requiredAmount)) return;

            FlorestaSoundFX.Instance?.PlayThrow();
            if (!deliverToResident)
            {
                ForestAnimal.FeedResult result = targetAnimal.ReceiveFoodBatch(chosen, requiredAmount);
                if (logTouchGestures)
                    Debug.Log($"[Toque] Resultado da entrega: {targetAnimal.animalName}, {requiredAmount} unidade(s), {result}.", this);
                HandleAnimalFeedResult(targetAnimal, chosen, result);
                return;
            }

            Vector3 startPos = transform.position + new Vector3(facingDir * 0.9f, 1.8f, 0f);
            GameObject projObj = new GameObject("AlimentoArremessado");
            Vector3 residentEndPos = targetResident.transform.position + new Vector3(0f, 1.2f, 0f);
            projObj.AddComponent<SideFoodProjectile>().LaunchToResident(chosen, startPos, residentEndPos, targetResident, foodSprites[chosen], HandleResidentDelivery);
        }

        private static string PluralizeFoodName(string name)
        {
            switch (name.ToLowerInvariant())
            {
                case "mel": return "mÃ©is";
                case "pÃ£o": return "pÃ£es";
                case "maÃ§Ã£": return "maÃ§Ã£s";
                case "cenoura": return "cenouras";
                case "semente": return "sementes";
                case "pipoca": return "pipocas";
                case "coxinha": return "coxinhas";
                case "suco": return "sucos";
                case "refri": return "refris";
                default: return name.EndsWith("s", System.StringComparison.OrdinalIgnoreCase) ? name : name + "s";
            }
        }

        private static string GetSingularFoodName(FoodType food)
        {
            switch (food)
            {
                case FoodType.Nozes: return "noz";
                case FoodType.Sementes: return "semente";
                case FoodType.FrutasSilvestres: return "fruta silvestre";
                case FoodType.Doces: return "doce";
                default: return FoodInfo.GetDisplayName(food).ToLowerInvariant();
            }
        }

        private void HandleResidentDelivery(VillageResident resident, FoodType given)
        {
            VillageResident.DeliveryResult res = resident.ReceiveItem(given);
            if (res == VillageResident.DeliveryResult.Completed)
            {
                score += resident.pointReward;
                starsCollected += resident.starReward;
                PlayerProgressManager.Instance?.AddStars(resident.starReward);
                PlayerProgressManager.Instance?.RecordDelivery();
                happyCombo++;
                if (FoodInfo.NeedsPreparation(given) && gourmetBonusCharges > 0)
                {
                    gourmetBonusCharges--;
                    score += 50;
                }
                onResidentDeliveryConfirmed?.Invoke();
            }
            else if (res == VillageResident.DeliveryResult.WrongItem)
            {
                FlorestaSoundFX.Instance?.PlayWrong();
                onInfoMessage?.Invoke($"{resident.residentName} queria {FoodInfo.GetDisplayName(resident.wantedFood)}, nÃ£o {FoodInfo.GetDisplayName(given)}!");
            }
        }

        private void HandleFoodArrived(ForestAnimal animal, FoodType given)
        {
            ForestAnimal.FeedResult res = animal.ReceiveFood(given);
            HandleAnimalFeedResult(animal, given, res);
        }

        private void HandleAnimalFeedResult(ForestAnimal animal, FoodType given, ForestAnimal.FeedResult res)
        {
            switch (res)
            {
                case ForestAnimal.FeedResult.AteNeedsMore:
                    score += (animal.kind == ParkSpriteFactory.AnimalKind.Lobo) ? 120 : 80;
                    if (FoodInfo.NeedsPreparation(given) && gourmetBonusCharges > 0)
                    {
                        gourmetBonusCharges--;
                        score += 50;
                        onInfoMessage?.Invoke($"BÃ´nus Gourmet! {FoodInfo.GetDisplayName(given)} artesanal! +50 pts extras!");
                    }
                    happyCombo++;
                    PlayerProgressManager.Instance?.RecordDelivery();
                    FlorestaSoundFX.Instance?.PlayHappy();
                    break;
                case ForestAnimal.FeedResult.FullySatisfied:
                    score += (animal.kind == ParkSpriteFactory.AnimalKind.Lobo) ? 220
                           : (animal.kind == ParkSpriteFactory.AnimalKind.Gato ? 175 : 150);
                    if (FoodInfo.NeedsPreparation(given) && gourmetBonusCharges > 0)
                    {
                        gourmetBonusCharges--;
                        score += 50;
                        onInfoMessage?.Invoke($"BÃ´nus Gourmet! {FoodInfo.GetDisplayName(given)} artesanal! +50 pts extras!");
                    }
                    happyCombo++;
                    PlayerProgressManager.Instance?.RecordDelivery();
                    PlayerProgressManager.Instance?.AddStars(1);
                    FlorestaSoundFX.Instance?.PlayHappy();
                    break;
                case ForestAnimal.FeedResult.TriggeredSquirrelSecret:
                    score += 300;
                    happyCombo++;
                    PlayerProgressManager.Instance?.RecordDelivery(isSquirrelSecret: true);
                    FlorestaSoundFX.Instance?.PlayDiamond();
                    break;
                case ForestAnimal.FeedResult.AlreadyFull:
                    score += 20;
                    FlorestaSoundFX.Instance?.PlayHappy();
                    break;
                case ForestAnimal.FeedResult.WolfStartled:
                    FlorestaSoundFX.Instance?.PlayWrong();
                    break;
                case ForestAnimal.FeedResult.WrongFood:
                    FlorestaSoundFX.Instance?.PlayWrong();
                    break;
            }
            onFoodDelivered?.Invoke(animal, given, res);
        }

        private void SpawnGirlTears()
        {
            for (int i = 0; i < 4; i++)
            {
                GameObject tear = new GameObject("LagrimaMenina");
                tear.transform.position = transform.position + new Vector3(Random.Range(-0.3f, 0.3f), 2.3f, 0f);
                SpriteRenderer sr = tear.AddComponent<SpriteRenderer>();
                sr.sprite = tearSprite;
                sr.sortingOrder = 16;
                tear.AddComponent<FallingParticle>().Init(
                    new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.3f, 0.9f), 0f),
                    gravity: -4.2f,
                    duration: 0.85f
                );
            }
        }

        private void ResolveSolidObstacleCollisions(ref Vector3 pos, float moveX)
        {
            var obs = TrailObstacle.ActiveObstacles;
            if (obs == null || obs.Count == 0) return;

            // Largura real da bicicleta (pneu dianteiro/traseiro) para nunca parar com a roda em cima do tronco
            float playerHalfWidth = isOnFoot ? 0.32f : 0.90f;
            for (int i = 0; i < obs.Count; i++)
            {
                TrailObstacle ob = obs[i];
                if (ob == null || !ob.gameObject.activeInHierarchy) continue;

                float obX = ob.transform.position.x;
                float minDist = ob.HalfBlockWidth + playerHalfWidth;
                float dx = pos.x - obX;
                if (Mathf.Abs(dx) >= minDist) continue;

                // Se jÃ¡ estiver pulando sobre o obstÃ¡culo, premia o salto limpo
                if (jumpHeight >= 0.30f)
                {
                    if (ob.TryRewardJumpOver())
                    {
                        score += 15;
                        PlayerProgressManager.Instance?.RecordSkillProgress(PlayerSkillKind.Equilibrio);
                        FlorestaSoundFX.Instance?.PlayStar();
                    }
                    continue;
                }

                // Ao encostar na pedra/tronco no chÃ£o: faz um pequeno salto fÃ­sico automÃ¡tico por cima
                // SEM nunca prender a bicicleta no lugar nem jogar o jogador para trÃ¡s!
                if (isOnFoot)
                {
                    if (verticalVelocity <= 0.1f) verticalVelocity = 3.2f;
                    continue;
                }

                if (ob.TryHit())
                {
                    int balanceLevel = PlayerProgressManager.Instance != null
                        ? PlayerProgressManager.Instance.GetSkillLevel(PlayerSkillKind.Equilibrio) : 0;
                    stumbleTimer = Mathf.Max(0.15f, 0.32f - balanceLevel * 0.05f);

                    // Solavanco vertical suficiente para a roda subir e passar por cima da pedra sem travar
                    verticalVelocity = Mathf.Max(verticalVelocity, 6.2f);
                    float dir = Mathf.Abs(moveX) > 0.05f ? Mathf.Sign(moveX) : facingDir;
                    currentSpeed = dir * Mathf.Max(Mathf.Abs(currentSpeed) * 0.65f, 3.2f);

                    FlorestaSoundFX.Instance?.PlayBump();
                    onInfoMessage?.Invoke($"Opa! {char.ToUpper(ob.DisplayName[0])}{ob.DisplayName.Substring(1)} na trilha â€” aperte PULAR para ganhar +15 pts!");
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            SlopeZone slope = other.GetComponent<SlopeZone>();
            if (slope != null)
            {
                slopeMultiplier = slope.SpeedMultiplier;
                currentSlopeLabel = slope.DisplayLabel;
                slopeTiltDeg = slope.slopeType == SlopeZone.SlopeType.Subida ? 9f : -9f;
                if (slope.slopeType == SlopeZone.SlopeType.Descida)
                {
                    FlorestaSoundFX.Instance?.PlayDogBark();
                }
                return;
            }

            WaterColumn water = other.GetComponent<WaterColumn>();
            if (water != null)
            {
                if (waterColumnsUsedThisContact.Add(water))
                    RefillWater(water.transform.position);
                return;
            }

            if (other.GetComponent<KitchenStation>() != null)
            {
                isNearKitchen = true;
                return;
            }

            // Rampa / Lombada de salto!
            JumpRamp ramp = other.GetComponent<JumpRamp>();
            if (ramp != null && currentSpeed > 1.2f && ramp.CanTrigger())
            {
                float boostVel = ramp.launchVelocity + Mathf.Clamp(Mathf.Abs(currentSpeed) * 0.22f, 0f, 2.2f);
                TriggerJump(boostVel);
                return;
            }

            // Estrela aÃ©rea coletÃ¡vel
            AerialCollectible star = other.GetComponent<AerialCollectible>();
            if (star != null && star.Collect())
            {
                starsCollected++;
                score += star.bonusPoints;
                PlayerProgressManager.Instance?.AddStars(1);
                FlorestaSoundFX.Instance?.PlayStar();
                onInfoMessage?.Invoke($"Estrela no ar coletada! +1 Estrela e +{star.bonusPoints} pts!");
                return;
            }

            // ColecionÃ¡vel natural da trilha (Etapa 7)
            TrailCollectibleItem natureItem = other.GetComponent<TrailCollectibleItem>();
            if (natureItem != null && natureItem.TryCollect())
            {
                score += natureItem.bonusPoints;
                PlayerProgressManager.Instance?.AddCollectible(natureItem.kind, 1);
                if (natureItem.kind == CollectibleKind.Sementes) TryAddFoodToBasket(FoodType.Sementes);
                else if (natureItem.kind == CollectibleKind.Flores)
                {
                    TryAddFoodToBasket(FoodType.FrutasSilvestres);
                    MonetizationAdsManager.EnsureInstance().OnFlowerCollected();
                }
                FlorestaSoundFX.Instance?.PlayStar();
                return;
            }

            // ObstÃ¡culo na trilha (Pedra, Tronco, Raiz) â€” jÃ¡ resolvido de forma contÃ­nua e sÃ³lida em ResolveSolidObstacleCollisions!
            if (other.GetComponent<TrailObstacle>() != null)
            {
                return;
            }

            ForestAnimal animal = other.GetComponent<ForestAnimal>();
            if (animal != null)
            {
                // SÃ³ penaliza se passar rÃ¡pido no chÃ£o; saltos altos por cima nÃ£o atingem o animal.
                if (jumpHeight < 0.85f && Mathf.Abs(currentSpeed) > 12.5f && animal.OnRunOver())
                {
                    score = Mathf.Max(0, score - 50);
                    happyCombo = 0;
                    FlorestaSoundFX.Instance?.PlayCry();
                    SpawnGirlTears();
                    onAnimalRunOver?.Invoke(animal);
                }
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            WaterColumn water = other.GetComponent<WaterColumn>();
            if (water != null && waterLevel < 98f && waterColumnsUsedThisContact.Add(water))
                RefillWater(water.transform.position);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            WaterColumn water = other.GetComponent<WaterColumn>();
            if (water != null)
                waterColumnsUsedThisContact.Remove(water);

            if (other.GetComponent<SlopeZone>() != null)
            {
                slopeMultiplier = 1f;
                currentSlopeLabel = "Plano";
                slopeTiltDeg = 0f;
            }
            if (other.GetComponent<KitchenStation>() != null)
            {
                isNearKitchen = false;
            }
        }

        private void RefillWater(Vector3 pos)
        {
            if (waterLevel >= 99f) return;
            waterLevel = 100f;
            FlorestaSoundFX.Instance?.PlayWater();
            FlorestaSoundFX.Instance?.PlayDogBark();

            for (int i = 0; i < 6; i++)
            {
                GameObject drop = new GameObject("GotaAgua");
                drop.transform.position = pos + new Vector3(Random.Range(-0.4f, 0.4f), 1.0f, 0f);
                SpriteRenderer sr = drop.AddComponent<SpriteRenderer>();
                sr.sprite = tearSprite;
                sr.sortingOrder = 16;
                drop.AddComponent<FallingParticle>().Init(
                    new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(1.0f, 2.2f), 0f),
                    gravity: -4.8f,
                    duration: 0.75f
                );
            }
            onWaterRefilled?.Invoke();
        }

        /// <summary>
        /// Reabastece automaticamente as vagas disponÃ­veis da cesta ao passar pela Barraca da Cozinha,
        /// priorizando os pedidos dos animais e moradores prÃ³ximos para que o jogador nunca fique travado com a cesta vazia.
        /// </summary>
        public void AutoRestockBasketAtKitchen()
        {
            int added = 0;
            if (trackGeneratorRef != null)
            {
                var animals = trackGeneratorRef.ActiveAnimals;
                for (int i = 0; i < animals.Count && BasketUsedSlots < maxBasketSize; i++)
                {
                    ForestAnimal a = animals[i];
                    if (a != null && !a.isFullySatisfied && Mathf.Abs(a.transform.position.x - transform.position.x) < 35f)
                    {
                        if (!foodBasket.Contains(a.wantedFood))
                        {
                            foodBasket.Add(a.wantedFood);
                            added++;
                        }
                    }
                }

                var residents = trackGeneratorRef.ActiveResidents;
                for (int i = 0; i < residents.Count && BasketUsedSlots < maxBasketSize; i++)
                {
                    VillageResident r = residents[i];
                    if (r != null && !r.isHelped && Mathf.Abs(r.transform.position.x - transform.position.x) < 35f)
                    {
                        if (!foodBasket.Contains(r.wantedFood))
                        {
                            foodBasket.Add(r.wantedFood);
                            added++;
                        }
                    }
                }
            }

            FoodType[] staples =
            {
                FoodType.Nozes,
                FoodType.Cenoura,
                FoodType.Maca,
                FoodType.Mel,
                FoodType.Sementes,
                FoodType.FrutasSilvestres,
                FoodType.Suco,
                FoodType.Pao
            };
            for (int i = 0; i < staples.Length && BasketUsedSlots < maxBasketSize; i++)
            {
                if (!foodBasket.Contains(staples[i]))
                {
                    foodBasket.Add(staples[i]);
                    added++;
                }
            }
            for (int i = 0; BasketUsedSlots < maxBasketSize; i++)
            {
                foodBasket.Add(staples[i % staples.Length]);
                added++;
            }

            if (added > 0)
            {
                FlorestaSoundFX.Instance?.PlayHappy();
                onInfoMessage?.Invoke("Cesta reabastecida na Barraca da Cozinha! Toque em 'Cozinha do Bosque' se quiser escolher receitas!");
            }
        }
    }
}
