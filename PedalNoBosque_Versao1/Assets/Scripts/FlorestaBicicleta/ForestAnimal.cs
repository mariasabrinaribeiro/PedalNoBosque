using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using FlorestaTopDown;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Animal ilustrado na cena lateral da floresta:
    /// - Voz própria (miado, uivo, chiado, latidinho, etc.);
    /// - Apetite individual e pedido próprio de comida (7 alimentos);
    /// - Animação de mastigar feliz + chuva de corações subindo na cabeça;
    /// - Choro com lágrimas azuis se atropelado em alta velocidade;
    /// - Volta a sentir fome depois de ~35s para o jogo render bastante;
    /// - Segredo especial do Esquilo (6 porções -> cava a terra para achar diamantes!).
    /// </summary>
    public class ForestAnimal : MonoBehaviour
    {
        public enum EmotionState { ComFome, Empolgado, Comendo, Saciado, Chorando, Cavando }

        public string animalName;
        public ParkSpriteFactory.AnimalKind kind;
        public EmotionState emotion { get; private set; } = EmotionState.ComFome;

        public int requiredMeals = 3;
        public int mealsEaten { get; private set; } = 0;
        public FoodType wantedFood { get; private set; }
        public bool isSquirrelSpecial => kind == ParkSpriteFactory.AnimalKind.Esquilo;
        public bool isFullySatisfied => mealsEaten >= requiredMeals;

        private SpriteRenderer bodyRenderer;
        private SpriteRenderer animalOutfitRenderer;
        private SpriteRenderer statusIconRenderer;
        private TextMeshPro requestQuantityText;
        private SpriteRenderer targetHighlightRenderer;
        private Transform statusIconTransform;
        private bool isHighlightedTarget = false;
        private static Sprite cachedTargetRingSprite;

        private Dictionary<FoodType, Sprite> foodSprites;
        private Sprite iconHappy;
        private Sprite iconCry;
        private Sprite tearSprite;
        private Sprite[] heartParticles;

        private Vector3 basePosition;
        private float bobPhase;
        private float habitatStepPhase;
        private float lastRunOverTime = -5f;
        private float lastVoiceTime = -10f;
        private float reHungryTimer = 0f;

        // Comportamentos especiais (Etapa 3: Lobo cauteloso e Gato companheiro)
        public bool isWolfCautious { get; private set; } = false;
        public bool isCatFollowing { get; private set; } = false;
        private float wolfCalmTimer = 0f;
        private float catFollowTimer = 0f;
        private float catHeartTimer = 0f;
        private Transform trackedPlayer;
        private bool isRestingBySchedule = false;
        private bool picnicAttracted = false;
        private float picnicAttractionTime = 0f;
        private SpriteRenderer diaryIconRenderer;
        private static Sprite cachedDiaryIconSprite;

        private enum BehaviorState { Idle, Notice, Celebrate, Move }
        private BehaviorState behaviorState = BehaviorState.Idle;
        private float patrolTargetX;
        private float patrolWaitTimer = 1.8f;
        private bool isPatrolStepping = false;
        private float horizontalVelocity = 0f;
        private Animator animalAnimator;
        private float lastAnimSpeed = -1f;
        private bool lastAnimIsHappy = false;
        private bool lastAnimCelebrate = false;

        // Rig articulado exclusivo para o cachorrinho da trilha (Idle, Alert, Greeting, Walk, ReturnToIdle)
        private bool isTrailDog = false;
        private bool dogRigReady = false;
        private enum DogAnimState { Idle, Alert, Greeting, Walk, ReturnToIdle }
        private DogAnimState dogAnimState = DogAnimState.Idle;
        private Transform dogRigRoot;
        private Transform dogBodyTr;
        private Transform dogHeadTr;
        private Transform dogTailTr;
        private SpriteRenderer dogHeadSR;
        private Sprite dogHeadOpenSprite;
        private Sprite dogHeadBlinkSprite;
        private Vector3 dogHeadBaseLocalPos;
        private Vector3 dogTailBaseLocalPos;
        private float dogBlinkTimer = 2.8f;
        private float dogBlinkRemaining = 0f;
        private float dogGreetingTimer = 0f;
        private float dogHeadAngle = 0f;
        private float dogTailAngle = 0f;
        private float dogHeadOffsetY = 0f;

        private struct CachedDogRigSprites
        {
            public Sprite body;
            public Sprite headOpen;
            public Sprite headBlink;
            public Sprite tail;
            public Vector3 headLocalPos;
            public Vector3 tailLocalPos;
        }
        private static readonly Dictionary<int, CachedDogRigSprites> dogRigCache = new Dictionary<int, CachedDogRigSprites>();
        private float picnicTargetX = 0f;
        private static readonly List<ForestAnimal> activeBubbleOwners = new List<ForestAnimal>();

        private float bubbleBaseY = 1.55f;
        private float currentBubbleY = 1.55f;
        private Vector3 restScale = Vector3.one;

        private void OnEnable()
        {
            if (!activeBubbleOwners.Contains(this))
                activeBubbleOwners.Add(this);
        }

        private void OnDisable()
        {
            activeBubbleOwners.Remove(this);
        }

        public void Setup(
            ParkSpriteFactory.AnimalKind animalKind,
            string displayName,
            int mealsNeeded,
            Dictionary<FoodType, Sprite> foodMap,
            Sprite happySp,
            Sprite crySp,
            Sprite tearSp,
            Sprite[] heartParticleSprites)
        {
            kind = animalKind;
            animalName = displayName;
            requiredMeals = mealsNeeded;
            foodSprites = foodMap;
            iconHappy = happySp;
            iconCry = crySp;
            tearSprite = tearSp;
            heartParticles = heartParticleSprites;

            basePosition = transform.position;
            patrolTargetX = basePosition.x;
            patrolWaitTimer = Random.Range(1.2f, 3.2f);
            restScale = transform.localScale;
            bobPhase = Random.Range(0f, Mathf.PI * 2f);

            int animalOrder = WorldDepth.ComputeYSortOrder(
                basePosition.y,
                tieBreakerOffset: 2,
                minOrder: WorldDepth.AnimalsAndResidents,
                maxOrder: WorldDepth.PlayerSortingGroup - 1);

            bodyRenderer = gameObject.AddComponent<SpriteRenderer>();
            animalAnimator = GetComponent<Animator>();
            isTrailDog = !string.IsNullOrEmpty(animalName) && (animalName.Contains("Cachorr") || animalName.Contains("Cão"));
            bodyRenderer.sprite = LoadSideAnimalSprite(kind);
            bool initialFlip = (Mathf.Abs(Mathf.RoundToInt(basePosition.x * 10f)) % 2 == 1);
            bodyRenderer.flipX = initialFlip;
            bodyRenderer.sortingOrder = animalOrder;

            if (isTrailDog)
            {
                TryBuildTrailDogRig(animalOrder, initialFlip);
                dogBlinkTimer = Random.Range(2.4f, 4.8f);
            }

            AttachAnimalPersonalizedOutfit();

            // Sombra de contato proporcional à largura real da espécie (evita que grupos como a Família de Ursos pareçam soltos)
            Vector2 shadowSize;
            if (kind == ParkSpriteFactory.AnimalKind.FilhoteUrso)
                shadowSize = new Vector2(1.88f, 0.28f);
            else if (kind == ParkSpriteFactory.AnimalKind.Cervo || kind == ParkSpriteFactory.AnimalKind.Lobo)
                shadowSize = new Vector2(1.42f, 0.25f);
            else if (kind == ParkSpriteFactory.AnimalKind.Passarinhos)
                shadowSize = new Vector2(0.76f, 0.11f);
            else if (kind == ParkSpriteFactory.AnimalKind.Esquilo || kind == ParkSpriteFactory.AnimalKind.Coelho
                  || kind == ParkSpriteFactory.AnimalKind.Ourico || kind == ParkSpriteFactory.AnimalKind.Sapo)
                shadowSize = new Vector2(0.80f, 0.18f);
            else
                shadowSize = new Vector2(1.04f, 0.22f);

            BiomePropsFactory.AddContactShadow(transform, new Vector3(0f, 0.01f, 0f), shadowSize, animalOrder - 1);

            GameObject iconObj = new GameObject("OrderBubble");
            iconObj.transform.SetParent(transform);
            // Aproxima cada ícone do seu dono conforme a estatura real da espécie (sem flutuar longe nas copas)
            bool isSmall = kind == ParkSpriteFactory.AnimalKind.Esquilo || kind == ParkSpriteFactory.AnimalKind.Coelho
                || kind == ParkSpriteFactory.AnimalKind.Ourico || kind == ParkSpriteFactory.AnimalKind.Sapo
                || kind == ParkSpriteFactory.AnimalKind.Passarinhos;
            bool isTall = kind == ParkSpriteFactory.AnimalKind.Cervo || kind == ParkSpriteFactory.AnimalKind.FilhoteUrso
                || kind == ParkSpriteFactory.AnimalKind.Lobo;
            bubbleBaseY = kind == ParkSpriteFactory.AnimalKind.Lobo
                ? 2.52f
                : (isSmall ? 1.38f : (isTall ? 2.12f : 1.70f));
            currentBubbleY = bubbleBaseY;
            iconObj.transform.localPosition = new Vector3(0f, bubbleBaseY, 0f);
            iconObj.transform.localScale = new Vector3(0.62f, 0.62f, 1f);
            statusIconTransform = iconObj.transform;

            GameObject foodIconObj = new GameObject("OrderFoodIcon");
            foodIconObj.transform.SetParent(iconObj.transform, false);
            foodIconObj.transform.localPosition = new Vector3(0f, 0.05f, -0.01f);
            foodIconObj.transform.localScale = new Vector3(0.86f, 0.86f, 1f);
            statusIconRenderer = foodIconObj.AddComponent<SpriteRenderer>();
            statusIconRenderer.sortingOrder = WorldDepth.AnimalOrderBubble;

            GameObject quantityObj = new GameObject("OrderQuantity");
            quantityObj.transform.SetParent(iconObj.transform, false);
            quantityObj.transform.localPosition = new Vector3(0f, -0.34f, -0.02f);
            requestQuantityText = quantityObj.AddComponent<TextMeshPro>();
            requestQuantityText.rectTransform.sizeDelta = new Vector2(1.4f, 0.55f);
            requestQuantityText.text = "\u00d73";
            requestQuantityText.fontSize = 3.6f;
            requestQuantityText.fontStyle = FontStyles.Bold;
            requestQuantityText.alignment = TextAlignmentOptions.Center;
            requestQuantityText.color = new Color32(73, 50, 28, 255);
            requestQuantityText.outlineWidth = 0.18f;
            requestQuantityText.outlineColor = new Color32(255, 249, 224, 255);
            requestQuantityText.enableWordWrapping = false;
            requestQuantityText.sortingOrder = WorldDepth.AnimalOrderBubble + 1;

            // Contorno e medalhão discreto atrás do balão de pedido (acima de PlayerSortingGroup = 10 para não conflitar com a bike)
            GameObject badgeBgObj = new GameObject("OrderBubblePlate");
            badgeBgObj.transform.SetParent(iconObj.transform, false);
            badgeBgObj.transform.localPosition = new Vector3(0f, 0f, 0.01f);
            badgeBgObj.transform.localScale = new Vector3(1.16f, 1.16f, 1f);
            SpriteRenderer badgeBgSr = badgeBgObj.AddComponent<SpriteRenderer>();
            badgeBgSr.sprite = GetOrCreateOrderBubblePlateSprite();
            badgeBgSr.sortingOrder = WorldDepth.AnimalOrderBubble - 1;

            // Aro discreto de destaque quando este animal é o alvo ativo de entrega da jogadora
            GameObject ringObj = new GameObject("TargetHighlightRing");
            ringObj.transform.SetParent(iconObj.transform, false);
            ringObj.transform.localPosition = Vector3.zero;
            ringObj.transform.localScale = new Vector3(1.24f, 1.24f, 1f);
            targetHighlightRenderer = ringObj.AddComponent<SpriteRenderer>();
            targetHighlightRenderer.sprite = GetOrCreateTargetRingSprite();
            targetHighlightRenderer.sortingOrder = WorldDepth.AnimalOrderBubble;
            targetHighlightRenderer.enabled = false;

            // Pequeno ícone de Diário ao lado do balão enquanto o animal ainda não foi registrado
            GameObject diaryObj = new GameObject("DiaryDiscoveryIcon");
            diaryObj.transform.SetParent(iconObj.transform, false);
            diaryObj.transform.localPosition = new Vector3(0.64f, 0.38f, -0.02f);
            diaryObj.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
            diaryIconRenderer = diaryObj.AddComponent<SpriteRenderer>();
            diaryIconRenderer.sprite = GetOrCreateDiaryIconSprite();
            diaryIconRenderer.sortingOrder = WorldDepth.AnimalOrderBubble + 2;
            diaryObj.SetActive(false);

            BoxCollider2D col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.2f, 2.5f);
            col.offset = new Vector2(0f, 1.1f);

            PickNextFoodOrder();
        }

        private void AttachAnimalPersonalizedOutfit()
        {
            if (bodyRenderer == null) return;
            // Evita poluir passarinhos muito pequenos em bando
            if (kind == ParkSpriteFactory.AnimalKind.Passarinhos) return;

            int seed = Mathf.Abs(Mathf.RoundToInt(basePosition.x * 13f) + (int)kind * 7);
            StyleAccessoriesFactory.AnimalOutfitStyle style = (StyleAccessoriesFactory.AnimalOutfitStyle)(seed % 4);
            Sprite outfitSp = StyleAccessoriesFactory.GetOrCreateAnimalOutfitSprite(style);
            if (outfitSp == null) return;

            float yPos;
            float scale;
            if (style == StyleAccessoriesFactory.AnimalOutfitStyle.CoroaFlores)
            {
                // Coroinha de flores sobre a cabeça do animal
                if (kind == ParkSpriteFactory.AnimalKind.Cervo || kind == ParkSpriteFactory.AnimalKind.Lobo)
                { yPos = 1.62f; scale = 0.86f; }
                else if (kind == ParkSpriteFactory.AnimalKind.FilhoteUrso)
                { yPos = 1.56f; scale = 0.92f; }
                else if (kind == ParkSpriteFactory.AnimalKind.Esquilo || kind == ParkSpriteFactory.AnimalKind.Coelho
                      || kind == ParkSpriteFactory.AnimalKind.Ourico || kind == ParkSpriteFactory.AnimalKind.Sapo)
                { yPos = 0.96f; scale = 0.66f; }
                else
                { yPos = 1.18f; scale = 0.76f; }
            }
            else
            {
                // Bandana, colete floral ou lacinho no peito/pescoço do animal
                if (kind == ParkSpriteFactory.AnimalKind.Cervo || kind == ParkSpriteFactory.AnimalKind.Lobo)
                { yPos = 0.92f; scale = 0.92f; }
                else if (kind == ParkSpriteFactory.AnimalKind.FilhoteUrso)
                { yPos = 0.86f; scale = 0.98f; }
                else if (kind == ParkSpriteFactory.AnimalKind.Esquilo || kind == ParkSpriteFactory.AnimalKind.Coelho
                      || kind == ParkSpriteFactory.AnimalKind.Ourico || kind == ParkSpriteFactory.AnimalKind.Sapo)
                { yPos = 0.48f; scale = 0.68f; }
                else
                { yPos = 0.64f; scale = 0.80f; }
            }

            GameObject outfitObj = new GameObject("AnimalOutfit");
            outfitObj.transform.SetParent(transform, false);
            outfitObj.transform.localPosition = new Vector3(0f, yPos, -0.005f);
            outfitObj.transform.localScale = new Vector3(scale, scale, 1f);
            animalOutfitRenderer = outfitObj.AddComponent<SpriteRenderer>();
            animalOutfitRenderer.sprite = outfitSp;
            animalOutfitRenderer.flipX = bodyRenderer.flipX;
            animalOutfitRenderer.sortingOrder = 7;
        }

        internal Sprite OrderPortraitSprite => bodyRenderer != null ? bodyRenderer.sprite : null;

        private Sprite LoadSideAnimalSprite(ParkSpriteFactory.AnimalKind k)
        {
            if (!string.IsNullOrEmpty(animalName) && (animalName.Contains("Cachorr") || animalName.Contains("Cão")))
            {
                int variant = Mathf.Abs(Mathf.RoundToInt(basePosition.x));
                Sprite dogSp = EcosystemSpriteFactory.LoadOrCreateAmbientForestDogSprite(variant);
                if (dogSp != null) return dogSp;
            }
            return EcosystemSpriteFactory.LoadOrCreateAnimalSprite(k);
        }

        public void PickNextFoodOrder()
        {
            FoodType[] preferred = GetSpeciesPreferredFoods(kind);
            wantedFood = preferred[Random.Range(0, preferred.Length)];
            emotion = EmotionState.ComFome;
            UpdateBubble();
        }

        public void SetInitialFoodOrder(FoodType food)
        {
            if (mealsEaten > 0) return;
            wantedFood = food;
            emotion = EmotionState.ComFome;
            UpdateBubble();
        }

        private static FoodType[] GetSpeciesPreferredFoods(ParkSpriteFactory.AnimalKind k)
        {
            switch (k)
            {
                case ParkSpriteFactory.AnimalKind.Esquilo:
                    return new[] { FoodType.Nozes, FoodType.Sementes };
                case ParkSpriteFactory.AnimalKind.Coelho:
                    return new[] { FoodType.Cenoura, FoodType.Maca, FoodType.FrutasSilvestres };
                case ParkSpriteFactory.AnimalKind.Cervo:
                    return new[] { FoodType.Maca, FoodType.Cenoura, FoodType.FrutasSilvestres };
                case ParkSpriteFactory.AnimalKind.FilhoteUrso:
                    return new[] { FoodType.Mel, FoodType.Maca, FoodType.FrutasSilvestres };
                case ParkSpriteFactory.AnimalKind.Passarinhos:
                    return new[] { FoodType.Sementes, FoodType.FrutasSilvestres };
                case ParkSpriteFactory.AnimalKind.Ourico:
                    return new[] { FoodType.Maca, FoodType.FrutasSilvestres, FoodType.Sementes };
                case ParkSpriteFactory.AnimalKind.Guaxinim:
                    return new[] { FoodType.Maca, FoodType.Nozes, FoodType.FrutasSilvestres };
                case ParkSpriteFactory.AnimalKind.Castor:
                    return new[] { FoodType.Cenoura, FoodType.Maca, FoodType.Sementes };
                case ParkSpriteFactory.AnimalKind.Sapo:
                    return new[] { FoodType.FrutasSilvestres, FoodType.Sementes };
                case ParkSpriteFactory.AnimalKind.CorujaNoturna:
                    return new[] { FoodType.Nozes, FoodType.Sementes, FoodType.FrutasSilvestres };
                case ParkSpriteFactory.AnimalKind.Raposa:
                    return new[] { FoodType.Maca, FoodType.FrutasSilvestres };
                case ParkSpriteFactory.AnimalKind.Quati:
                    return new[] { FoodType.Maca, FoodType.Mel, FoodType.FrutasSilvestres };
                case ParkSpriteFactory.AnimalKind.Gato:
                    return new[] { FoodType.Pao, FoodType.Maca, FoodType.Mel };
                case ParkSpriteFactory.AnimalKind.Lobo:
                    return new[] { FoodType.Mel, FoodType.FrutasSilvestres, FoodType.Maca };
                default:
                    return new[] { FoodType.Maca, FoodType.Nozes, FoodType.FrutasSilvestres };
            }
        }

        private void UpdateBubble()
        {
            if (statusIconRenderer == null) return;
            statusIconRenderer.enabled = true;
            statusIconRenderer.sortingOrder = 12;
            bool hasActiveFoodOrder = emotion == EmotionState.ComFome || emotion == EmotionState.Empolgado;
            if (requestQuantityText != null)
            {
                requestQuantityText.text = $"\u00d7{Mathf.Max(1, requiredMeals - mealsEaten)}";
                requestQuantityText.gameObject.SetActive(hasActiveFoodOrder);
            }
            if (emotion == EmotionState.Saciado || emotion == EmotionState.Comendo || emotion == EmotionState.Cavando)
            {
                statusIconRenderer.sprite = iconHappy;
            }
            else if (emotion == EmotionState.Chorando)
            {
                statusIconRenderer.sprite = iconCry;
            }
            else
            {
                Sprite sp = null;
                if (foodSprites != null) foodSprites.TryGetValue(wantedFood, out sp);
                if (sp == null || sp.texture == null)
                    sp = ParkSpriteFactory.CreateFoodSprite(wantedFood);
                statusIconRenderer.sprite = sp;
            }
        }

        public void SetInteractionHighlight(bool isActiveTarget, bool playerHasItem)
        {
            isHighlightedTarget = isActiveTarget && !isFullySatisfied && emotion != EmotionState.Saciado;
            if (statusIconTransform != null)
            {
                float targetScale = isHighlightedTarget ? 0.78f : 0.60f;
                statusIconTransform.localScale = Vector3.Lerp(
                    statusIconTransform.localScale,
                    new Vector3(targetScale, targetScale, 1f),
                    12f * Time.deltaTime);
            }
            if (statusIconRenderer != null)
            {
                Color c = Color.white;
                c.a = isHighlightedTarget ? 1f : 0.80f;
                statusIconRenderer.color = c;
            }
            if (targetHighlightRenderer != null)
            {
                targetHighlightRenderer.enabled = isHighlightedTarget;
                if (isHighlightedTarget)
                {
                    // Destaca apenas o balão do destinatário atual com contorno dourado nítido ao redor do prato redondo
                    float pulse = 1.24f + Mathf.Sin(Time.time * 4.2f) * 0.03f;
                    targetHighlightRenderer.transform.localScale = new Vector3(pulse, pulse, 1f);
                    targetHighlightRenderer.color = playerHasItem
                        ? new Color(1.00f, 0.84f, 0.22f, 0.98f)
                        : new Color(0.95f, 0.74f, 0.20f, 0.92f);
                }
            }
        }

        private static Sprite cachedOrderBubblePlateSprite;

        private static Sprite GetOrCreateOrderBubblePlateSprite()
        {
            if (cachedOrderBubblePlateSprite != null) return cachedOrderBubblePlateSprite;
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[s * s];
            float half = (s - 1) * 0.5f;
            Color fillCream = new Color(0.99f, 0.97f, 0.91f, 0.96f);
            Color rimBrown = new Color(0.32f, 0.22f, 0.16f, 0.94f);
            Color softShadow = new Color(0.10f, 0.12f, 0.10f, 0.24f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ds = Mathf.Sqrt(dx * dx + (dy + 0.06f) * (dy + 0.06f));

                    if (d <= 0.80f)
                        px[y * s + x] = fillCream;
                    else if (d <= 0.90f)
                        px[y * s + x] = rimBrown;
                    else if (ds <= 0.98f)
                        px[y * s + x] = new Color(softShadow.r, softShadow.g, softShadow.b, softShadow.a * (1f - (ds - 0.88f) / 0.10f));
                    else
                        px[y * s + x] = Color.clear;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            cachedOrderBubblePlateSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 46f);
            return cachedOrderBubblePlateSprite;
        }

        private static Sprite GetOrCreateTargetRingSprite()
        {
            if (cachedTargetRingSprite != null) return cachedTargetRingSprite;
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[s * s];
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                    float ring = (d >= 0.78f && d <= 0.97f)
                        ? Mathf.Sin(((d - 0.78f) / 0.19f) * Mathf.PI)
                        : 0f;
                    px[y * s + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(ring * 1.15f));
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            cachedTargetRingSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 42f);
            return cachedTargetRingSprite;
        }

        private static Sprite GetOrCreateDiaryIconSprite()
        {
            if (cachedDiaryIconSprite != null) return cachedDiaryIconSprite;
            const int s = 32;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[s * s];
            Color moss = new Color(0.22f, 0.44f, 0.32f, 1f);
            Color sage = new Color(0.32f, 0.58f, 0.42f, 1f);
            Color cream = new Color(0.98f, 0.95f, 0.86f, 1f);
            Color gold = new Color(0.96f, 0.80f, 0.28f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    if (x < 5 || x > 26 || y < 3 || y > 28)
                    {
                        px[y * s + x] = Color.clear;
                        continue;
                    }
                    bool isBorder = (x == 5 || x == 26 || y == 3 || y == 28);
                    bool isSpine = (x >= 6 && x <= 8);
                    bool isPages = (x >= 23 && x <= 25 && y >= 5 && y <= 26);
                    bool isEmblem = (x >= 13 && x <= 19 && y >= 13 && y <= 19);
                    if (isBorder) px[y * s + x] = moss;
                    else if (isSpine) px[y * s + x] = moss;
                    else if (isPages) px[y * s + x] = cream;
                    else if (isEmblem) px[y * s + x] = gold;
                    else px[y * s + x] = sage;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            cachedDiaryIconSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 44f);
            return cachedDiaryIconSprite;
        }

        private void Update()
        {
            if (statusIconTransform != null)
            {
                bool hasActiveFoodOrder = emotion == EmotionState.ComFome || emotion == EmotionState.Empolgado;
                float playerDistance = trackedPlayer != null
                    ? Mathf.Abs(trackedPlayer.position.x - transform.position.x)
                    : float.PositiveInfinity;
                // Balões ficam legíveis antes do raio de entrega (8,5 u), mostrando cada pedido visível no trecho.
                bool revealOrder = hasActiveFoodOrder && playerDistance <= 24f;
                if (revealOrder && statusIconRenderer != null
                    && (statusIconRenderer.sprite == null || statusIconRenderer.sprite.texture == null))
                {
                    UpdateBubble();
                }
                statusIconTransform.gameObject.SetActive(revealOrder || !hasActiveFoodOrder);
                if (requestQuantityText != null)
                    requestQuantityText.gameObject.SetActive(revealOrder && hasActiveFoodOrder);
                if (diaryIconRenderer != null)
                {
                    bool isUndiscovered = PlayerProgressManager.Instance != null
                        && !PlayerProgressManager.Instance.IsAnimalDiscovered(kind);
                    diaryIconRenderer.gameObject.SetActive(isUndiscovered && playerDistance <= 24f);
                }

                float scaleY = Mathf.Max(0.5f, Mathf.Abs(transform.localScale.y));
                float scaleX = Mathf.Max(0.5f, Mathf.Abs(transform.localScale.x));
                float targetBubbleY = bubbleBaseY;
                float targetBubbleLocalX = 0f;

                // Mantém o balão centralizado sobre o próprio animal e eleva suavemente quando a bicicleta se aproxima
                if (trackedPlayer != null)
                {
                    float dxPlayer = Mathf.Abs(transform.position.x - trackedPlayer.position.x);
                    if (dxPlayer < 4.2f)
                    {
                        float clearHelmetLocalY = Mathf.Max(bubbleBaseY, 3.95f / scaleY);
                        float tClear = Mathf.Clamp01((4.2f - dxPlayer) / 1.6f);
                        targetBubbleY = Mathf.Lerp(bubbleBaseY, clearHelmetLocalY, tClear);
                    }
                }

                // Evita sobreposição entre balões de animais próximos
                float myWorldX = transform.position.x;
                float myWorldY = transform.position.y + targetBubbleY * scaleY;
                for (int i = 0; i < activeBubbleOwners.Count; i++)
                {
                    ForestAnimal other = activeBubbleOwners[i];
                    if (other == null || other == this || other.statusIconTransform == null || !other.statusIconTransform.gameObject.activeSelf)
                        continue;
                    // Desempate determinístico por posição X (ou InstanceID) para não oscilar
                    if (other.transform.position.x > myWorldX + 0.01f
                        || (Mathf.Abs(other.transform.position.x - myWorldX) <= 0.01f && other.GetInstanceID() > GetInstanceID()))
                        continue;

                    Vector3 otherWorld = other.statusIconTransform.position;
                    if (Mathf.Abs(otherWorld.x - myWorldX) < 1.65f && Mathf.Abs(otherWorld.y - myWorldY) < 1.35f)
                    {
                        targetBubbleY = Mathf.Max(targetBubbleY, (otherWorld.y + 1.25f - transform.position.y) / scaleY);
                        myWorldY = transform.position.y + targetBubbleY * scaleY;
                    }
                }

                // Mantém o balão abaixo do HUD superior e dentro das bordas laterais sem desconectar do animal
                Camera mainCam = Camera.main;
                if (mainCam != null && mainCam.orthographic)
                {
                    float maxHudWorldY = mainCam.transform.position.y + mainCam.orthographicSize - 1.15f;
                    float maxLocalY = (maxHudWorldY - transform.position.y) / scaleY;
                    if (maxLocalY > bubbleBaseY)
                        targetBubbleY = Mathf.Min(targetBubbleY, maxLocalY);

                    float halfW = mainCam.orthographicSize * mainCam.aspect;
                    float safeMargin = 0.95f;
                    float minWorldX = mainCam.transform.position.x - halfW + safeMargin;
                    float maxWorldX = mainCam.transform.position.x + halfW - safeMargin;
                    if (maxWorldX > minWorldX)
                    {
                        float clampedWorldX = Mathf.Clamp(myWorldX, minWorldX, maxWorldX);
                        float maxShift = 0.45f;
                        float shiftWorld = Mathf.Clamp(clampedWorldX - myWorldX, -maxShift, maxShift);
                        targetBubbleLocalX = shiftWorld / scaleX;
                    }
                }

                if (trackedPlayer != null)
                {
                    float playerOffsetX = myWorldX - trackedPlayer.position.x;
                    if (Mathf.Abs(playerOffsetX) < 1.65f)
                    {
                        targetBubbleY = Mathf.Max(targetBubbleY, bubbleBaseY + 0.48f);
                        targetBubbleLocalX += (playerOffsetX >= 0f ? 0.55f : -0.55f) / scaleX;
                    }
                }
                targetBubbleY = Mathf.Min(targetBubbleY, bubbleBaseY + 0.55f); currentBubbleY = Mathf.Lerp(currentBubbleY, targetBubbleY, 18f * Time.deltaTime);

                float spd = (emotion == EmotionState.Empolgado || emotion == EmotionState.Comendo) ? 7.5f : 3.4f;
                float amp = (emotion == EmotionState.Empolgado || emotion == EmotionState.Comendo) ? 0.12f : 0.07f;
                float curLocalX = Mathf.Lerp(statusIconTransform.localPosition.x, targetBubbleLocalX, 18f * Time.deltaTime);
                statusIconTransform.localPosition = new Vector3(curLocalX, currentBubbleY + Mathf.Sin(Time.time * spd + bobPhase) * amp, 0f);
            }

            // Lobo se acalma depois de alguns segundos quando a menina desacelera
            if (isWolfCautious)
            {
                wolfCalmTimer -= Time.deltaTime;
                if (wolfCalmTimer <= 0f)
                {
                    isWolfCautious = false;
                    if (bodyRenderer != null) bodyRenderer.color = Color.white;
                }
            }

            // Comportamento especial do Gato: acompanha a bicicleta alegremente após ser alimentado!
            if (picnicAttracted)
            {
                if (picnicAttractionTime > 0f)
                {
                    picnicAttractionTime -= Time.deltaTime;
                    float dx = picnicTargetX - transform.position.x;
                    float step = Mathf.Clamp(dx * 2.8f, -3.8f, 3.8f) * Time.deltaTime;
                    float bob = Mathf.Abs(Mathf.Sin(Time.time * 5.4f + bobPhase)) * (Mathf.Abs(dx) > 0.3f ? 0.12f : 0.04f);
                    transform.position = new Vector3(transform.position.x + step, basePosition.y + bob, 0f);
                    if (bodyRenderer != null && Mathf.Abs(dx) > 0.2f) bodyRenderer.flipX = dx < 0f;
                }
                else
                {
                    float dx = basePosition.x - transform.position.x;
                    float targetVel = Mathf.Abs(dx) > 0.12f ? Mathf.Clamp(dx * 2.2f, -3f, 3f) : 0f;
                    horizontalVelocity = Mathf.MoveTowards(horizontalVelocity, targetVel, 12f * Time.deltaTime);
                    float retBob = Mathf.Abs(Mathf.Sin(Time.time * 6.5f + bobPhase)) * (Mathf.Abs(horizontalVelocity) > 0.12f ? 0.08f : 0f);
                    transform.position = new Vector3(transform.position.x + horizontalVelocity * Time.deltaTime, basePosition.y + retBob, 0f);
                    if (Mathf.Abs(horizontalVelocity) > 0.05f) SetFacingLeft(horizontalVelocity < 0f);
                    if (Mathf.Abs(dx) < 0.12f)
                    {
                        horizontalVelocity = 0f;
                        transform.position = basePosition;
                        picnicAttracted = false;
                        behaviorState = BehaviorState.Idle;
                        emotion = mealsEaten >= requiredMeals ? EmotionState.Saciado : EmotionState.ComFome;
                        UpdateBubble();
                    }
                    SyncAnimatorParameters(Mathf.Abs(horizontalVelocity), emotion == EmotionState.Saciado, false);
                }
            }
            else if (isCatFollowing && trackedPlayer != null)
            {
                behaviorState = BehaviorState.Move;
                catFollowTimer -= Time.deltaTime;
                float targetX = trackedPlayer.position.x - 2.6f;
                float dx = targetX - transform.position.x;
                float targetVel = Mathf.Abs(dx) > 0.18f ? Mathf.Clamp(dx * 3.6f, -6.5f, 6.5f) : 0f;
                horizontalVelocity = Mathf.MoveTowards(horizontalVelocity, targetVel, 18f * Time.deltaTime);
                float trotBounce = Mathf.Abs(Mathf.Sin(Time.time * 11f)) * (Mathf.Abs(horizontalVelocity) > 0.25f ? 0.22f : 0.04f);
                transform.position = new Vector3(transform.position.x + horizontalVelocity * Time.deltaTime, basePosition.y + trotBounce, 0f);
                if (Mathf.Abs(horizontalVelocity) > 0.05f) SetFacingLeft(horizontalVelocity < 0f);

                catHeartTimer += Time.deltaTime;
                if (catHeartTimer >= 2.2f)
                {
                    catHeartTimer = 0f;
                    SpawnHeart(transform.position + new Vector3(0f, 1.8f, 0f));
                }

                if (catFollowTimer <= 0f)
                {
                    isCatFollowing = false;
                    horizontalVelocity = 0f;
                    basePosition = new Vector3(transform.position.x, basePosition.y, 0f);
                    transform.position = basePosition;
                    behaviorState = BehaviorState.Idle;
                }
                SyncAnimatorParameters(Mathf.Abs(horizontalVelocity), true, false);
            }
            else if (emotion == EmotionState.Comendo || emotion == EmotionState.Chorando || emotion == EmotionState.Cavando)
            {
                behaviorState = BehaviorState.Celebrate;
                horizontalVelocity = 0f;
                SyncAnimatorParameters(0f, emotion == EmotionState.Comendo, emotion == EmotionState.Comendo);
                if (isTrailDog && dogRigReady) UpdateTrailDogStateMachine(forceGreeting: emotion == EmotionState.Comendo);
            }
            else if (isTrailDog && dogRigReady)
            {
                UpdateTrailDogStateMachine(forceGreeting: false);
            }
            else
            {
                UpdateAnimalBehaviorStateMachine();
            }

            // Animais normais voltam a sentir fome depois de ~35s para manter o jogo longo
            if (emotion == EmotionState.Saciado && !isSquirrelSpecial && !isCatFollowing)
            {
                reHungryTimer += Time.deltaTime;
                if (reHungryTimer >= 35f)
                {
                    reHungryTimer = 0f;
                    mealsEaten = Mathf.Max(0, requiredMeals - 1);
                    PickNextFoodOrder();
                }
            }
        }

        public void AttractToPicnic(Vector3 picnicPosition, float duration)
        {
            if (emotion == EmotionState.Chorando || isCatFollowing) return;
            picnicAttracted = true;
            picnicAttractionTime = duration;
            picnicTargetX = picnicPosition.x + Random.Range(-2.5f, 2.5f);
            emotion = EmotionState.Empolgado;
            UpdateBubble();
        }

        public bool OnPlayerApproaching(bool isClose, float playerSpeed = 0f, Transform playerTransform = null)
        {
            if (playerTransform != null) trackedPlayer = playerTransform;

            // Comportamento especial do Lobo: assusta-se se a bicicleta chegar rápido demais!
            if (kind == ParkSpriteFactory.AnimalKind.Lobo && isClose && !isFullySatisfied && Mathf.Abs(playerSpeed) > 8.5f)
            {
                bool justStartled = !isWolfCautious;
                isWolfCautious = true;
                wolfCalmTimer = 2.6f;
                if (bodyRenderer != null) bodyRenderer.color = new Color(1f, 0.86f, 0.82f, 1f);
                if (justStartled) FlorestaSoundFX.Instance?.PlayAnimalVoice(kind, isTrailDog);
                return justStartled;
            }

            if (emotion == EmotionState.ComFome && isClose)
            {
                emotion = EmotionState.Empolgado;
                if (Time.time - lastVoiceTime > 6f)
                {
                    lastVoiceTime = Time.time;
                    FlorestaSoundFX.Instance?.PlayAnimalVoice(kind, isTrailDog);
                }
            }
            else if (emotion == EmotionState.Empolgado && !isClose)
            {
                emotion = EmotionState.ComFome;
            }
            return false;
        }

        public enum FeedResult { WrongFood, AteNeedsMore, FullySatisfied, TriggeredSquirrelSecret, AlreadyFull, WolfStartled }

        public int RemainingOrderQuantity => Mathf.Max(0, requiredMeals - mealsEaten);

        /// <summary>Aplica uma entrega completa em uma só interação. Quantidade insuficiente não altera o animal.</summary>
        public FeedResult ReceiveFoodBatch(FoodType givenFood, int quantity)
        {
            if (isFullySatisfied || emotion == EmotionState.Saciado || emotion == EmotionState.Cavando)
                return FeedResult.AlreadyFull;
            if (kind == ParkSpriteFactory.AnimalKind.Lobo && isWolfCautious)
            {
                StartCoroutine(ShakeNoRoutine());
                FlorestaSoundFX.Instance?.PlayAnimalVoice(kind, isTrailDog);
                return FeedResult.WolfStartled;
            }
            if (givenFood != wantedFood) return FeedResult.WrongFood;
            if (quantity < RemainingOrderQuantity) return FeedResult.WrongFood;

            // A entrega em lote conclui o pedido atual; ReceiveFood mantém os efeitos e recompensas existentes.
            mealsEaten = Mathf.Max(0, requiredMeals - 1);
            return ReceiveFood(givenFood);
        }

        public FeedResult ReceiveFood(FoodType givenFood)
        {
            if (emotion == EmotionState.Cavando) return FeedResult.AlreadyFull;
            if (kind == ParkSpriteFactory.AnimalKind.Lobo && isWolfCautious)
            {
                StartCoroutine(ShakeNoRoutine());
                FlorestaSoundFX.Instance?.PlayAnimalVoice(kind, isTrailDog);
                return FeedResult.WolfStartled;
            }
            if (emotion == EmotionState.Saciado)
            {
                StartCoroutine(EatAndHeartsRoutine(6, true));
                FlorestaSoundFX.Instance?.PlayAnimalVoice(kind, isTrailDog);
                return FeedResult.AlreadyFull;
            }

            if (givenFood != wantedFood)
            {
                StartCoroutine(ShakeNoRoutine());
                return FeedResult.WrongFood;
            }

            mealsEaten++;
            FlorestaSoundFX.Instance?.PlayAnimalVoice(kind, isTrailDog);

            if (mealsEaten >= requiredMeals)
            {
                if (isSquirrelSpecial)
                {
                    emotion = EmotionState.Cavando;
                    UpdateBubble();
                    StartCoroutine(EatAndHeartsRoutine(1, true));
                    return FeedResult.TriggeredSquirrelSecret;
                }
                else
                {
                    emotion = EmotionState.Saciado;
                    reHungryTimer = 0f;
                    UpdateBubble();
                    StartCoroutine(EatAndHeartsRoutine(1, true));
                    // Mantém o animal presente e vivo na sua área da trilha após a entrega (sem sumir ou fugir do ponto)
                    return FeedResult.FullySatisfied;
                }
            }
            else
            {
                emotion = EmotionState.Comendo;
                UpdateBubble();
                StartCoroutine(EatAndHeartsRoutine(1, false));
                return FeedResult.AteNeedsMore;
            }
        }

        public bool OnRunOver()
        {
            if (emotion == EmotionState.Cavando) return false;
            if (Time.time - lastRunOverTime < 2.4f) return false;
            lastRunOverTime = Time.time;

            emotion = EmotionState.Chorando;
            UpdateBubble();
            StartCoroutine(CryRoutine());
            return true;
        }

        public void MoveToDigSpot(Vector3 digPos)
        {
            emotion = EmotionState.Cavando;
            basePosition = digPos;
            transform.position = digPos;
            UpdateBubble();
        }

        /// <summary>Rotina natural dos animais por horário do dia (Manhã, Entardecer, Noite e Madrugada).</summary>
        public void ApplyDayPeriodRoutine(DayPeriod period)
        {
            bool isNocturnal = (kind == ParkSpriteFactory.AnimalKind.CorujaNoturna
                             || kind == ParkSpriteFactory.AnimalKind.Lobo
                             || kind == ParkSpriteFactory.AnimalKind.Raposa
                             || kind == ParkSpriteFactory.AnimalKind.Guaxinim);

            if (period == DayPeriod.Manha)
            {
                isRestingBySchedule = false;
                if (bodyRenderer != null && !isWolfCautious) bodyRenderer.color = Color.white;
                if (kind == ParkSpriteFactory.AnimalKind.Passarinhos)
                    FlorestaSoundFX.Instance?.PlayAnimalVoice(kind, isTrailDog);
            }
            else if (period == DayPeriod.PorDoSol || period == DayPeriod.Noite)
            {
                isRestingBySchedule = !isNocturnal;
                if (bodyRenderer != null && !isWolfCautious)
                {
                    bodyRenderer.color = isRestingBySchedule
                        ? new Color(0.86f, 0.88f, 0.94f, 0.94f) // Descansando calmamente
                        : Color.white;                           // Noturnos despertos!
                }
                if (period == DayPeriod.Noite && kind == ParkSpriteFactory.AnimalKind.CorujaNoturna)
                    FlorestaSoundFX.Instance?.PlayAnimalVoice(kind, isTrailDog);
            }
            else
            {
                isRestingBySchedule = false;
                if (bodyRenderer != null && !isWolfCautious) bodyRenderer.color = Color.white;
            }
        }

        /// <summary>Reação gentil à campainha da bicicleta: acalma o Lobo e alegra os bichinhos próximos!</summary>
        public void OnBellHeard()
        {
            isRestingBySchedule = false;
            if (isWolfCautious)
            {
                isWolfCautious = false;
                wolfCalmTimer = 0f;
                if (bodyRenderer != null) bodyRenderer.color = Color.white;
            }
            if (Time.time - lastVoiceTime > 3.5f)
            {
                lastVoiceTime = Time.time;
                FlorestaSoundFX.Instance?.PlayAnimalVoice(kind, isTrailDog);
                SpawnHeart(transform.position + new Vector3(0f, 2.0f, 0f));
            }
        }

        private IEnumerator EatAndHeartsRoutine(int heartCount, bool keepSaciado)
        {
            Vector3 baseScale = restScale.sqrMagnitude > 0.01f ? restScale : Vector3.one;
            // Mantém as patas apoiadas no chão durante toda a reação sem salto brusco de X
            Vector3 reactPos = new Vector3(transform.position.x, basePosition.y, 0f);
            transform.position = reactPos;

            // Um único coração discreto já confirma a entrega sem roubar atenção da reação do animal
            int heartsToSpawn = Mathf.Clamp(heartCount, 1, 1);
            for (int i = 0; i < heartsToSpawn; i++)
                SpawnHeart(reactPos + new Vector3(0f, 1.85f, 0f));

            // 1. Pequena reação da cabeça (para o cachorrinho articulado, mantém corpo e patas 100% firmes no chão)
            if (isTrailDog && dogRigReady)
            {
                dogGreetingTimer = 1.15f;
                transform.position = reactPos;
                transform.localRotation = Quaternion.identity;
                transform.localScale = baseScale;
                yield return new WaitForSeconds(0.95f);
            }
            else
            {
                float headDur = 0.28f;
                float t = 0f;
                while (t < headDur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / headDur);
                    float nod = Mathf.Sin(u * Mathf.PI);
                    transform.position = reactPos;
                    transform.localRotation = Quaternion.Euler(0f, 0f, (bodyRenderer != null && bodyRenderer.flipX ? 1f : -1f) * 4.5f * nod);
                    transform.localScale = new Vector3(baseScale.x * (1f + 0.025f * nod), baseScale.y * (1f - 0.02f * nod), baseScale.z);
                    yield return null;
                }

                // 2. Duas abanadas de cauda / corpo em ritmo alegre (sem tirar as patas do chão)
                for (int wag = 0; wag < 2; wag++)
                {
                    float wagDur = 0.22f;
                    float wt = 0f;
                    while (wt < wagDur)
                    {
                        wt += Time.deltaTime;
                        float u = Mathf.Clamp01(wt / wagDur);
                        float swing = Mathf.Sin(u * Mathf.PI * 2f);
                        float chew = Mathf.Sin(u * Mathf.PI);
                        transform.position = reactPos;
                        transform.localRotation = Quaternion.Euler(0f, 0f, swing * 3.4f);
                        transform.localScale = new Vector3(baseScale.x * (1f + .022f * chew), baseScale.y * (1f - .025f * chew), baseScale.z);
                        yield return null;
                    }
                }
            }

            // 3. Retorna suavemente à pose de repouso
            transform.localRotation = Quaternion.identity;
            transform.localScale = baseScale;
            transform.position = reactPos;

            if (!keepSaciado && emotion == EmotionState.Comendo)
            {
                PickNextFoodOrder();
            }
            behaviorState = Mathf.Abs(transform.position.x - basePosition.x) > 0.10f
                ? BehaviorState.Move
                : BehaviorState.Idle;
            SyncAnimatorParameters(0f, emotion == EmotionState.Saciado, false);
        }

        private void SetFacingLeft(bool faceLeft)
        {
            if (isTrailDog && dogRigReady && dogRigRoot != null)
            {
                dogRigRoot.localScale = new Vector3(faceLeft ? -1f : 1f, 1f, 1f);
                return;
            }
            if (bodyRenderer != null) bodyRenderer.flipX = faceLeft;
            if (animalOutfitRenderer != null) animalOutfitRenderer.flipX = faceLeft;
        }

        private void TryBuildTrailDogRig(int animalOrder, bool initialFlip)
        {
            int key = Mathf.Abs(Mathf.RoundToInt(basePosition.x)) % 3;
            if (!dogRigCache.TryGetValue(key, out CachedDogRigSprites rig))
            {
                Texture2D src = Resources.Load<Texture2D>($"Floresta/animal_cachorro_{key}");
                if (src == null) return;
                Texture2D readable = FlorestaSpriteFactory.GetReadableTextureCopy(src);
                if (readable == null || !readable.isReadable) return;

                int w = readable.width;
                int h = readable.height;
                const float targetWorldHeight = 1.56f;
                float ppu = h / targetWorldHeight;
                Vector2 bodyPivot = key == 0
                    ? new Vector2(0.5205f, 0.1152f)
                    : (key == 1 ? new Vector2(0.5371f, 0.1104f) : new Vector2(0.5298f, 0.1055f));
                Vector2 headPivot = new Vector2(0.435f, 0.545f);
                Vector2 tailPivot = new Vector2(0.700f, 0.245f);

                Color[] srcPx = readable.GetPixels();
                Color[] bodyPx = new Color[w * h];
                Color[] headPx = new Color[w * h];
                Color[] headBlinkPx = new Color[w * h];
                Color[] tailPx = new Color[w * h];

                int tailMinX = Mathf.RoundToInt(w * 0.695f);
                int tailMaxY = Mathf.RoundToInt(h * 0.495f);
                int headOverlapPx = Mathf.RoundToInt(h * 0.015f);

                for (int y = 0; y < h; y++)
                {
                    float v = y / (float)(h - 1);
                    int row = y * w;
                    for (int x = 0; x < w; x++)
                    {
                        float u = x / (float)(w - 1);
                        Color c = srcPx[row + x];
                        if (c.a <= 0.01f) continue;

                        if (x >= tailMinX && y <= tailMaxY)
                        {
                            tailPx[row + x] = c;
                            continue;
                        }

                        // Curva suave logo acima da bandana para separar cabeça/orelhas do tronco
                        float neckSplitV = 0.555f - Mathf.Clamp01((u - 0.30f) / 0.30f) * 0.015f;
                        int splitY = Mathf.RoundToInt(neckSplitV * h);
                        if (y >= splitY - headOverlapPx)
                            headPx[row + x] = c;
                        if (y <= splitY + headOverlapPx / 2)
                            bodyPx[row + x] = c;
                    }
                }

                // Gera variação piscando preservando exatamente a pelagem ao redor dos olhos
                System.Array.Copy(headPx, headBlinkPx, headPx.Length);
                Color furSample = srcPx[Mathf.RoundToInt(h * 0.72f) * w + Mathf.RoundToInt(w * 0.37f)];
                if (furSample.a < 0.8f) furSample = new Color(0.86f, 0.76f, 0.60f, 1f);
                Color lidInk = new Color(0.24f, 0.12f, 0.07f, 1f);
                PaintDogEyeBlink(headBlinkPx, w, h, 0.302f, 0.665f, 0.044f, 0.036f, furSample, lidInk);
                PaintDogEyeBlink(headBlinkPx, w, h, 0.448f, 0.656f, 0.046f, 0.036f, furSample, lidInk);

                Texture2D MakeTex(Color[] pixels)
                {
                    Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    t.filterMode = FilterMode.Bilinear;
                    t.wrapMode = TextureWrapMode.Clamp;
                    t.SetPixels(pixels);
                    t.Apply();
                    return t;
                }

                rig = new CachedDogRigSprites
                {
                    body = Sprite.Create(MakeTex(bodyPx), new Rect(0, 0, w, h), bodyPivot, ppu, 0, SpriteMeshType.FullRect),
                    headOpen = Sprite.Create(MakeTex(headPx), new Rect(0, 0, w, h), headPivot, ppu, 0, SpriteMeshType.FullRect),
                    headBlink = Sprite.Create(MakeTex(headBlinkPx), new Rect(0, 0, w, h), headPivot, ppu, 0, SpriteMeshType.FullRect),
                    tail = Sprite.Create(MakeTex(tailPx), new Rect(0, 0, w, h), tailPivot, ppu, 0, SpriteMeshType.FullRect),
                    headLocalPos = new Vector3((headPivot.x - bodyPivot.x) * (w / ppu), (headPivot.y - bodyPivot.y) * (h / ppu), -0.005f),
                    tailLocalPos = new Vector3((tailPivot.x - bodyPivot.x) * (w / ppu), (tailPivot.y - bodyPivot.y) * (h / ppu), 0.005f)
                };
                dogRigCache[key] = rig;
            }

            GameObject rootObj = new GameObject("DogRigRoot");
            rootObj.transform.SetParent(transform, false);
            rootObj.transform.localPosition = Vector3.zero;
            rootObj.transform.localScale = new Vector3(initialFlip ? -1f : 1f, 1f, 1f);
            dogRigRoot = rootObj.transform;

            GameObject tailObj = new GameObject("DogTail");
            tailObj.transform.SetParent(dogRigRoot, false);
            tailObj.transform.localPosition = rig.tailLocalPos;
            dogTailBaseLocalPos = rig.tailLocalPos;
            dogTailTr = tailObj.transform;
            SpriteRenderer tailSr = tailObj.AddComponent<SpriteRenderer>();
            tailSr.sprite = rig.tail;
            tailSr.sortingOrder = animalOrder - 1;

            GameObject bodyObj = new GameObject("DogBody");
            bodyObj.transform.SetParent(dogRigRoot, false);
            bodyObj.transform.localPosition = Vector3.zero;
            dogBodyTr = bodyObj.transform;
            SpriteRenderer bodySr = bodyObj.AddComponent<SpriteRenderer>();
            bodySr.sprite = rig.body;
            bodySr.sortingOrder = animalOrder;

            GameObject headObj = new GameObject("DogHead");
            headObj.transform.SetParent(dogRigRoot, false);
            headObj.transform.localPosition = rig.headLocalPos;
            dogHeadBaseLocalPos = rig.headLocalPos;
            dogHeadTr = headObj.transform;
            dogHeadSR = headObj.AddComponent<SpriteRenderer>();
            dogHeadOpenSprite = rig.headOpen;
            dogHeadBlinkSprite = rig.headBlink;
            dogHeadSR.sprite = dogHeadOpenSprite;
            dogHeadSR.sortingOrder = animalOrder + 1;

            bodyRenderer.enabled = false;
            dogRigReady = true;
        }

        private static void PaintDogEyeBlink(Color[] px, int w, int h, float cxU, float cyV, float rxU, float ryV, Color fur, Color ink)
        {
            int cx = Mathf.RoundToInt(cxU * w);
            int cy = Mathf.RoundToInt(cyV * h);
            int rx = Mathf.RoundToInt(rxU * w);
            int ry = Mathf.RoundToInt(ryV * h);
            for (int y = Mathf.Max(0, cy - ry); y <= Mathf.Min(h - 1, cy + ry); y++)
            {
                for (int x = Mathf.Max(0, cx - rx); x <= Mathf.Min(w - 1, cx + rx); x++)
                {
                    float nx = (x - cx) / (float)Mathf.Max(1, rx);
                    float ny = (y - cy) / (float)Mathf.Max(1, ry);
                    if (nx * nx + ny * ny <= 1f && px[y * w + x].a > 0.5f)
                    {
                        float lidY = -0.22f + 0.34f * (1f - nx * nx);
                        px[y * w + x] = Mathf.Abs(ny - lidY) < 0.16f ? ink : fur;
                    }
                }
            }
        }

        private void UpdateTrailDogStateMachine(bool forceGreeting)
        {
            if (dogGreetingTimer > 0f) dogGreetingTimer -= Time.deltaTime;

            float distToPlayer = trackedPlayer != null
                ? Mathf.Abs(trackedPlayer.position.x - transform.position.x)
                : float.PositiveInfinity;
            float distFromBase = Mathf.Abs(basePosition.x - transform.position.x);

            if (forceGreeting || dogGreetingTimer > 0f || (trackedPlayer != null && distToPlayer <= 4.5f && !isFullySatisfied))
                dogAnimState = DogAnimState.Greeting;
            else if (trackedPlayer != null && distToPlayer <= 9.0f)
                dogAnimState = DogAnimState.Alert;
            else if (distFromBase > 0.08f)
                dogAnimState = DogAnimState.Walk;
            else if (Mathf.Abs(dogHeadAngle) > 0.5f || Mathf.Abs(dogTailAngle) > 0.5f)
                dogAnimState = DogAnimState.ReturnToIdle;
            else
                dogAnimState = DogAnimState.Idle;

            if (dogAnimState == DogAnimState.Alert || dogAnimState == DogAnimState.Greeting)
            {
                if (trackedPlayer != null)
                {
                    float dxToPlayer = trackedPlayer.position.x - transform.position.x;
                    if (Mathf.Abs(dxToPlayer) > 0.30f) SetFacingLeft(dxToPlayer < 0f);
                }
            }

            // Caminhada suave caso esteja deslocado da base
            if (dogAnimState == DogAnimState.Walk)
            {
                float dx = basePosition.x - transform.position.x;
                float targetVel = Mathf.Clamp(dx * 2.2f, -1.6f, 1.6f);
                horizontalVelocity = Mathf.MoveTowards(horizontalVelocity, targetVel, 7.0f * Time.deltaTime);
                if (Mathf.Abs(horizontalVelocity) > 0.05f) SetFacingLeft(horizontalVelocity < 0f);
                float stepArc = Mathf.Abs(Mathf.Sin(Time.time * 8.5f + bobPhase)) * 0.035f;
                transform.position = new Vector3(transform.position.x + horizontalVelocity * Time.deltaTime, basePosition.y + stepArc, 0f);
            }
            else
            {
                horizontalVelocity = 0f;
                transform.position = basePosition;
            }

            // Piscadas naturais em Idle / Alert / ReturnToIdle
            if (dogHeadSR != null)
            {
                if (dogBlinkRemaining > 0f)
                {
                    dogBlinkRemaining -= Time.deltaTime;
                    dogHeadSR.sprite = dogHeadBlinkSprite != null ? dogHeadBlinkSprite : dogHeadOpenSprite;
                }
                else
                {
                    dogHeadSR.sprite = dogHeadOpenSprite;
                    dogBlinkTimer -= Time.deltaTime;
                    if (dogBlinkTimer <= 0f)
                    {
                        dogBlinkRemaining = 0.13f;
                        dogBlinkTimer = Random.Range(3.2f, 5.6f);
                    }
                }
            }

            // Alvos suaves para cabeça e cauda (zero deformação exagerada, patas sempre apoiadas)
            float targetHeadAngle = 0f;
            float targetTailAngle = 0f;
            float targetHeadY = 0f;
            if (dogAnimState == DogAnimState.Idle || dogAnimState == DogAnimState.ReturnToIdle)
            {
                float breath = Mathf.Sin(Time.time * 2.1f + bobPhase);
                targetHeadY = breath * 0.006f;
                targetHeadAngle = breath * 1.1f;
                targetTailAngle = Mathf.Sin(Time.time * 2.4f + bobPhase) * 2.2f;
            }
            else if (dogAnimState == DogAnimState.Alert)
            {
                targetHeadY = 0.014f;
                targetHeadAngle = 4.5f + Mathf.Sin(Time.time * 2.8f + bobPhase) * 1.0f;
                targetTailAngle = 4.0f + Mathf.Sin(Time.time * 4.5f + bobPhase) * 3.5f;
            }
            else if (dogAnimState == DogAnimState.Greeting)
            {
                targetHeadY = 0.012f + Mathf.Sin(Time.time * 5.2f + bobPhase) * 0.006f;
                targetHeadAngle = 3.5f + Mathf.Sin(Time.time * 5.2f + bobPhase) * 3.0f;
                targetTailAngle = Mathf.Sin(Time.time * 11.5f + bobPhase) * 15.5f;
            }
            else if (dogAnimState == DogAnimState.Walk)
            {
                targetHeadY = Mathf.Abs(Mathf.Sin(Time.time * 8.5f + bobPhase)) * 0.008f;
                targetHeadAngle = Mathf.Sin(Time.time * 8.5f + bobPhase) * 2.5f;
                targetTailAngle = Mathf.Sin(Time.time * 8.5f + bobPhase) * 5.5f;
            }

            dogHeadOffsetY = Mathf.Lerp(dogHeadOffsetY, targetHeadY, 8f * Time.deltaTime);
            dogHeadAngle = Mathf.Lerp(dogHeadAngle, targetHeadAngle, 8f * Time.deltaTime);
            dogTailAngle = Mathf.Lerp(dogTailAngle, targetTailAngle, 12f * Time.deltaTime);

            if (dogHeadTr != null)
            {
                dogHeadTr.localPosition = dogHeadBaseLocalPos + new Vector3(0f, dogHeadOffsetY, 0f);
                dogHeadTr.localRotation = Quaternion.Euler(0f, 0f, dogHeadAngle);
            }
            if (dogTailTr != null)
            {
                dogTailTr.localRotation = Quaternion.Euler(0f, 0f, dogTailAngle);
            }
            if (dogBodyTr != null && dogAnimState != DogAnimState.Walk)
            {
                float breathScale = 1f + Mathf.Sin(Time.time * 2.1f + bobPhase) * 0.008f;
                dogBodyTr.localScale = new Vector3(1f, breathScale, 1f);
            }
            SyncAnimatorParameters(Mathf.Abs(horizontalVelocity), dogAnimState == DogAnimState.Greeting, dogAnimState == DogAnimState.Greeting);
        }

        private void SyncAnimatorParameters(float speed, bool isHappy, bool celebrate)
        {
            if (animalAnimator == null || !animalAnimator.isActiveAndEnabled) return;
            if (!Mathf.Approximately(speed, lastAnimSpeed))
            {
                lastAnimSpeed = speed;
                animalAnimator.SetFloat("Speed", speed);
            }
            if (isHappy != lastAnimIsHappy)
            {
                lastAnimIsHappy = isHappy;
                animalAnimator.SetBool("IsHappy", isHappy);
            }
            if (celebrate != lastAnimCelebrate)
            {
                lastAnimCelebrate = celebrate;
                animalAnimator.SetBool("Celebrate", celebrate);
            }
        }

        private void UpdateAnimalBehaviorStateMachine()
        {
            Vector3 baseScale = restScale.sqrMagnitude > 0.01f ? restScale : Vector3.one;
            float distToPlayer = trackedPlayer != null
                ? Mathf.Abs(trackedPlayer.position.x - transform.position.x)
                : float.PositiveInfinity;
            bool playerInNotice = trackedPlayer != null && distToPlayer <= 7.5f
                && !isFullySatisfied && !isWolfCautious && !isRestingBySchedule;

            // Transições limpas entre Idle -> Notice -> Move -> Idle
            if (behaviorState == BehaviorState.Celebrate)
                behaviorState = Mathf.Abs(transform.position.x - basePosition.x) > 0.10f ? BehaviorState.Move : BehaviorState.Idle;

            if (playerInNotice)
                behaviorState = BehaviorState.Notice;
            else if (behaviorState == BehaviorState.Notice)
                behaviorState = Mathf.Abs(transform.position.x - basePosition.x) > 0.08f ? BehaviorState.Move : BehaviorState.Idle;

            // Respiração orgânica contínua para todos os animais (patas apoiadas no chão)
            float breath = Mathf.Sin(Time.time * (behaviorState == BehaviorState.Notice ? 3.8f : 2.2f) + bobPhase);
            float breathAmp = behaviorState == BehaviorState.Notice ? 0.022f : 0.014f;
            if (kind == ParkSpriteFactory.AnimalKind.Coelho && behaviorState == BehaviorState.Notice)
            {
                float alert = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.time * 4.5f + bobPhase)), 4f);
                breath += alert * .55f;
            }
            else if (kind == ParkSpriteFactory.AnimalKind.Esquilo)
            {
                breath += Mathf.Sin(Time.time * 6.2f + bobPhase) * .22f;
            }
            transform.localScale = new Vector3(
                baseScale.x * (1f - breathAmp * 0.65f * breath),
                baseScale.y * (1f + breathAmp * breath),
                baseScale.z);

            if (behaviorState == BehaviorState.Notice && trackedPlayer != null)
            {
                float dxToPlayer = trackedPlayer.position.x - transform.position.x;
                if (Mathf.Abs(dxToPlayer) > 0.25f)
                    SetFacingLeft(dxToPlayer < 0f);

                bool canStep = kind != ParkSpriteFactory.AnimalKind.Passarinhos
                    && kind != ParkSpriteFactory.AnimalKind.CorujaNoturna
                    && kind != ParkSpriteFactory.AnimalKind.FilhoteUrso;
                if (canStep)
                {
                    float desiredX = basePosition.x + Mathf.Clamp(dxToPlayer * 0.20f, -0.45f, 0.45f);
                    float stepDx = desiredX - transform.position.x;
                    float targetVel = Mathf.Abs(stepDx) > 0.05f ? Mathf.Clamp(stepDx * 2.4f, -1.35f, 1.35f) : 0f;
                    horizontalVelocity = Mathf.MoveTowards(horizontalVelocity, targetVel, 6.5f * Time.deltaTime);
                    if (Mathf.Abs(horizontalVelocity) > 0.05f)
                    {
                        SetFacingLeft(horizontalVelocity < 0f);
                        float hop = GetHabitatStepLift();
                        transform.position = new Vector3(transform.position.x + horizontalVelocity * Time.deltaTime, basePosition.y + hop, 0f);
                    }
                    else
                    {
                        transform.position = new Vector3(transform.position.x, basePosition.y, 0f);
                    }
                }
                else
                {
                    horizontalVelocity = 0f;
                }
                SyncAnimatorParameters(Mathf.Abs(horizontalVelocity), false, false);
                return;
            }

            if (behaviorState == BehaviorState.Move)
            {
                float dx = basePosition.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.06f)
                {
                    float targetVel = Mathf.Clamp(dx * 2.2f, -1.5f, 1.5f);
                    horizontalVelocity = Mathf.MoveTowards(horizontalVelocity, targetVel, 6.5f * Time.deltaTime);
                    if (Mathf.Abs(horizontalVelocity) > 0.05f) SetFacingLeft(horizontalVelocity < 0f);
                    float hop = GetHabitatStepLift();
                    transform.position = new Vector3(transform.position.x + horizontalVelocity * Time.deltaTime, basePosition.y + hop, 0f);
                }
                else
                {
                    horizontalVelocity = 0f;
                    transform.position = basePosition;
                    behaviorState = BehaviorState.Idle;
                }
                SyncAnimatorParameters(Mathf.Abs(horizontalVelocity), emotion == EmotionState.Saciado, false);
                return;
            }

            // BehaviorState.Idle: animações por espécie + micro-patrulha suave com Mathf.MoveTowards
            if (kind == ParkSpriteFactory.AnimalKind.Sapo)
            {
                horizontalVelocity = 0f;
                float idleCycle = Mathf.Repeat(Time.time + bobPhase, 3.3f);
                float hop = idleCycle < .44f ? Mathf.Sin(idleCycle / .44f * Mathf.PI) * .20f : 0f;
                transform.position = new Vector3(transform.position.x, basePosition.y + hop, 0f);
            }
            else if (kind == ParkSpriteFactory.AnimalKind.Passarinhos)
            {
                horizontalVelocity = 0f;
                float hop = Mathf.Abs(Mathf.Sin(Time.time * 3.8f + bobPhase)) * 0.045f;
                transform.position = basePosition + new Vector3(0f, hop, 0f);
            }
            else if (kind == ParkSpriteFactory.AnimalKind.CorujaNoturna)
            {
                horizontalVelocity = 0f;
                transform.position = basePosition;
            }
            else if (!isRestingBySchedule && kind != ParkSpriteFactory.AnimalKind.FilhoteUrso)
            {
                if (isPatrolStepping)
                {
                    float dx = patrolTargetX - transform.position.x;
                    if (Mathf.Abs(dx) > 0.05f)
                    {
                        float targetVel = Mathf.Clamp(dx * 2.0f, -0.85f, 0.85f);
                        horizontalVelocity = Mathf.MoveTowards(horizontalVelocity, targetVel, 5.0f * Time.deltaTime);
                        if (Mathf.Abs(horizontalVelocity) > 0.05f) SetFacingLeft(horizontalVelocity < 0f);
                        float hop = GetHabitatStepLift();
                        transform.position = new Vector3(transform.position.x + horizontalVelocity * Time.deltaTime, basePosition.y + hop, 0f);
                    }
                    else
                    {
                        horizontalVelocity = 0f;
                        transform.position = new Vector3(patrolTargetX, basePosition.y, 0f);
                        isPatrolStepping = false;
                        patrolWaitTimer = Random.Range(2.4f, 4.6f);
                    }
                }
                else
                {
                    horizontalVelocity = Mathf.MoveTowards(horizontalVelocity, 0f, 6.0f * Time.deltaTime);
                    patrolWaitTimer -= Time.deltaTime;
                    if (patrolWaitTimer <= 0f)
                    {
                        patrolTargetX = basePosition.x + Random.Range(-0.42f, 0.42f);
                        isPatrolStepping = Mathf.Abs(patrolTargetX - transform.position.x) > 0.10f;
                        if (!isPatrolStepping) patrolWaitTimer = Random.Range(2.0f, 3.8f);
                    }
                }
            }
            else
            {
                horizontalVelocity = 0f;
            }
            SyncAnimatorParameters(Mathf.Abs(horizontalVelocity), emotion == EmotionState.Saciado, false);
        }

        private float GetHabitatStepLift()
        {
            float move = Mathf.Abs(horizontalVelocity);
            if (move <= .05f) return 0f;
            bool rabbit = kind == ParkSpriteFactory.AnimalKind.Coelho;
            bool squirrel = kind == ParkSpriteFactory.AnimalKind.Esquilo;
            float stride = rabbit ? .45f : (squirrel ? .32f : .56f);
            habitatStepPhase = Mathf.Repeat(habitatStepPhase + move * Time.deltaTime / stride, 1f);
            float lift = Mathf.Sin(habitatStepPhase * Mathf.PI);
            float height = rabbit ? .13f : (squirrel ? .063f : .027f);
            return lift * height * Mathf.Clamp01(move / .48f);
        }

        private IEnumerator ShakeNoRoutine()
        {
            float elapsed = 0f;
            while (elapsed < 0.35f)
            {
                elapsed += Time.deltaTime;
                transform.position = basePosition + new Vector3(Mathf.Sin(elapsed * 45f) * 0.15f, 0f, 0f);
                yield return null;
            }
            transform.position = basePosition;
        }

        private IEnumerator CryRoutine()
        {
            for (int i = 0; i < 6; i++)
                SpawnTear(transform.position + new Vector3(Random.Range(-0.45f, 0.45f), 1.4f, 0f));

            float elapsed = 0f;
            while (elapsed < 0.5f)
            {
                elapsed += Time.deltaTime;
                transform.position = basePosition + new Vector3(Mathf.Sin(elapsed * 40f) * 0.14f, 0f, 0f);
                yield return null;
            }
            transform.position = basePosition;

            for (int wave = 0; wave < 3; wave++)
            {
                yield return new WaitForSeconds(0.65f);
                if (emotion != EmotionState.Chorando) yield break;
                SpawnTear(transform.position + new Vector3(Random.Range(-0.35f, 0.35f), 1.4f, 0f));
                SpawnTear(transform.position + new Vector3(Random.Range(-0.35f, 0.35f), 1.4f, 0f));
            }

            if (emotion == EmotionState.Chorando)
            {
                emotion = isFullySatisfied ? EmotionState.Saciado : EmotionState.ComFome;
                UpdateBubble();
            }
        }

        private void SpawnHeart(Vector3 pos)
        {
            if (heartParticles == null || heartParticles.Length == 0) return;
            // Afasta o coração da região imediata da roda/cesta quando a bicicleta está ao lado do animal
            if (trackedPlayer != null)
            {
                float dx = pos.x - trackedPlayer.position.x;
                if (Mathf.Abs(dx) < 2.4f)
                {
                    float awaySign = Mathf.Abs(dx) > 0.05f ? Mathf.Sign(dx) : 1f;
                    pos.x += awaySign * 0.85f;
                    pos.y = Mathf.Max(pos.y, transform.position.y + 1.85f);
                }
            }
            GameObject go = new GameObject("CoracaoFeliz");
            go.transform.position = pos;
            float sc = Random.Range(0.6f, 1.0f);
            go.transform.localScale = new Vector3(sc, sc, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = heartParticles[Random.Range(0, heartParticles.Length)];
            sr.sortingOrder = WorldDepth.FeedbackParticles;
            go.AddComponent<FallingParticle>().Init(
                new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(1.5f, 2.7f), 0f),
                gravity: 0.4f,
                duration: Random.Range(0.95f, 1.4f)
            );
        }

        private void SpawnTear(Vector3 pos)
        {
            GameObject go = new GameObject("Lagrima");
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = tearSprite;
            sr.sortingOrder = 16;
            go.AddComponent<FallingParticle>().Init(
                new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.5f, 1.2f), 0f),
                gravity: -4.5f,
                duration: 0.9f
            );
        }
    }
}
