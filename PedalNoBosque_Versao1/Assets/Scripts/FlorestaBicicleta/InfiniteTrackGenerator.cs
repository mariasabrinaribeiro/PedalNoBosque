using System.Collections.Generic;
using UnityEngine;
using TMPro;
using FlorestaTopDown;

namespace FlorestaBicicleta
{
    public enum BiomeType
    {
        CampoFlorido,
        Colinas,
        RegiaoDoRio,
        TrilhaDaFloresta,
        PequenaVila,
        BosqueDaLua
    }

    /// <summary>
    /// Etapa 2 — Gerador Procedural Infinito por Segmentos:
    /// Cria módulos contínuos de 5 biomas (Campo Florido, Colinas, Região do Rio com pontes de madeira,
    /// Trilha da Floresta e Pequena Vila) com regras de segurança, garantias de água/cozinha,
    /// reciclagem de segmentos antigos, fundo infinito e placas de marco de distância (km).
    /// </summary>
    public class InfiniteTrackGenerator : MonoBehaviour
    {
        public class TrackSegment
        {
            public int index;
            public BiomeType biome;
            public float startX;
            public float endX;
            public GameObject root;
            public readonly List<ForestAnimal> animals = new List<ForestAnimal>();
            public readonly List<VillageResident> residents = new List<VillageResident>();
            public readonly List<TrailAdventureEvent> events = new List<TrailAdventureEvent>();
        }

        private const float SegmentLength = 48f;
        private const float SpawnAheadDistance = 150f;
        private const float DespawnBehindDistance = 120f;
        private const float MinObstacleSpacing = 11f;
        private const float RampAnimalClearanceBefore = 4.2f;
        private const float RampAnimalClearanceAfter = 10.5f;
        private const float DistanceUnitsPerMeter = 1f / 2.5f; // 1 unidade = 2.5m => 200 unidades = 500m (0.5 km)
        private const float MilestoneStepUnits = 200f;         // Marco visual a cada 0.5 km

        public readonly List<ForestAnimal> ActiveAnimals = new List<ForestAnimal>();
        public readonly List<VillageResident> ActiveResidents = new List<VillageResident>();
        public readonly List<TrailAdventureEvent> ActiveEvents = new List<TrailAdventureEvent>();
        public float MinSafeBacktrackX { get; private set; } = -4f;
        public ForestAnimal PrimarySquirrel { get; private set; }

        private readonly List<TrackSegment> activeSegments = new List<TrackSegment>();
        private readonly Dictionary<int, GameObject> bgTiles = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, GameObject> roadTiles = new Dictionary<int, GameObject>();
        private readonly Queue<GameObject> bgTilePool = new Queue<GameObject>();
        private readonly Queue<GameObject> roadTilePool = new Queue<GameObject>();
        private readonly List<int> tempRemoveIndices = new List<int>();
        private readonly List<BiomeType> biomeBag = new List<BiomeType>();
        private readonly Queue<TrailAdventureEvent.EventKind> recentAdventureEvents = new Queue<TrailAdventureEvent.EventKind>();

        private Dictionary<FoodType, Sprite> foodSprites;
        private Sprite happySp;
        private Sprite crySp;
        private Sprite tearSp;
        private Sprite[] heartParticles;
        private Sprite bgSprite;
        private Sprite roadStripSprite;
        private float bgTileWidth = 20f;
        private float roadTileWidth = 20f;
        private float bgBottomWorldY = -4.22f;
        private float bgWorldY = 1.5f;
        private float lastWaterColumnX = -999f;

        private int nextSegmentIndex = 0;
        private float nextSegmentStartX = 0f;
        private float nextMilestoneX = MilestoneStepUnits;
        private BiomeType lastBiome = BiomeType.CampoFlorido;

        // Regras de segurança de recursos (garante que o jogador nunca fique sem água ou cozinha)
        private int segmentsSinceLastWater = 0;
        private int segmentsSinceLastKitchen = 0;

        public void Initialize(
            float cameraWorldHeight,
            Dictionary<FoodType, Sprite> foodMap,
            Sprite happySprite,
            Sprite crySprite,
            Sprite tearSprite,
            Sprite[] heartParticleSprites)
        {
            foodSprites = foodMap;
            happySp = happySprite;
            crySp = crySprite;
            tearSp = tearSprite;
            heartParticles = heartParticleSprites;

            bgSprite = FlorestaSpriteFactory.LoadForestBackgroundSprite(cameraWorldHeight);
            roadStripSprite = FlorestaSpriteFactory.LoadForestRoadStripSprite(cameraWorldHeight);
            if (bgSprite != null)
            {
                // Largura exata do tile FullRect (sem sobreposição dupla de alfa nas emendas)
                bgTileWidth = Mathf.Max(8f, bgSprite.bounds.size.x);
                roadTileWidth = roadStripSprite != null ? Mathf.Max(8f, roadStripSprite.bounds.size.x) : bgTileWidth;
                bgBottomWorldY = 1.5f - cameraWorldHeight * 0.5f;
                // Preserva a altura exata do horizonte/montanhas mesmo com o prolongamento superior de céu
                float origSceneryHeight = Mathf.Max(0.1f, -bgSprite.bounds.min.y * 2f);
                bgWorldY = 1.5f + (cameraWorldHeight - origSceneryHeight) * 0.5f;
            }

            // Gera o fundo inicial, a pista física 1.0x e os primeiros 3 segmentos à frente
            UpdateWorld(0f, 2f);
        }

        public void UpdateWorld(float playerX, float cameraX)
        {
            UpdateSegments(playerX);
            UpdateBackgroundTiles(cameraX, GetBiomeAtX(playerX));
        }

        public BiomeType GetBiomeAtX(float x)
        {
            for (int i = 0; i < activeSegments.Count; i++)
            {
                TrackSegment seg = activeSegments[i];
                if (x >= seg.startX && x < seg.endX)
                    return seg.biome;
            }
            return activeSegments.Count > 0 ? activeSegments[0].biome : BiomeType.CampoFlorido;
        }

        /// <summary>
        /// Retorna a elevação vertical da trilha (em metros/unidades de mundo acima do nível base da estrada)
        /// e a inclinação visual da bicicleta (em graus) ao atravessar a Ponte de Madeira ou a Subida/Descida das Montanhas.
        /// </summary>
        public float GetTrackElevationAtX(float worldX, out float pitchAngleDeg)
        {
            pitchAngleDeg = 0f;
            for (int i = 0; i < activeSegments.Count; i++)
            {
                TrackSegment seg = activeSegments[i];
                if (worldX < seg.startX || worldX >= seg.endX) continue;
                return ComputeSegmentElevationAtX(seg, worldX, out pitchAngleDeg);
            }
            return 0f;
        }

        private static float ComputeSegmentElevationAtX(TrackSegment seg, float worldX, out float pitchAngleDeg)
        {
            pitchAngleDeg = 0f;
            if (seg == null) return 0f;
            return TerrainHeightProfile.EvaluateSegment(seg.biome, seg.index, seg.startX, worldX, out pitchAngleDeg);
        }

        public void GetActiveSegmentBoundaries(List<float> outBoundaryXs)
        {
            outBoundaryXs.Clear();
            for (int i = 0; i < activeSegments.Count; i++)
            {
                if (activeSegments[i] == null) continue;
                outBoundaryXs.Add(activeSegments[i].startX);
                if (i == activeSegments.Count - 1) outBoundaryXs.Add(activeSegments[i].endX);
            }
        }

        public static string GetBiomeDisplayName(BiomeType biome)
        {
            switch (biome)
            {
                case BiomeType.CampoFlorido:     return "Vale das Flores";
                case BiomeType.Colinas:          return "Montanhas do Vento";
                case BiomeType.RegiaoDoRio:      return "Vale das Águas";
                case BiomeType.TrilhaDaFloresta: return "Floresta dos Segredos";
                case BiomeType.PequenaVila:      return "Vila dos Viajantes";
                case BiomeType.BosqueDaLua:      return "Bosque da Lua";
                default:                         return "Bosque";
            }
        }

        public static string GetBiomeArrivalTip(BiomeType biome)
        {
            switch (biome)
            {
                case BiomeType.CampoFlorido:
                    return "Vale das Flores! Pétalas ao vento, flores coloridas e bichinhos amigáveis!";
                case BiomeType.Colinas:
                    return "Montanhas do Vento! Descidas embaladas, folhas voando e rampas com estrelas!";
                case BiomeType.RegiaoDoRio:
                    return "Vale das Águas! Atravesse as pontes de madeira e refresque o cachorrinho!";
                case BiomeType.TrilhaDaFloresta:
                    return "Floresta dos Segredos! Fique atento às raízes, troncos e animais misteriosos!";
                case BiomeType.PequenaVila:
                    return "Vila dos Viajantes! Ajude os moradores nas missões e abasteça na Cozinha!";
                case BiomeType.BosqueDaLua:
                    return "Bosque da Lua! Vaga-lumes, flores luminosas e a Coruja Noturna esperam por você!";
                default:
                    return "Continue pedalando pelo Pedal no Bosque!";
            }
        }

        public static Color GetBiomeAccentColor(BiomeType biome)
        {
            switch (biome)
            {
                case BiomeType.CampoFlorido:     return new Color(0.68f, 1f, 0.72f, 1f);
                case BiomeType.Colinas:          return new Color(1f, 0.90f, 0.50f, 1f);
                case BiomeType.RegiaoDoRio:      return new Color(0.56f, 0.90f, 1f, 1f);
                case BiomeType.TrilhaDaFloresta: return new Color(0.74f, 0.96f, 0.62f, 1f);
                case BiomeType.PequenaVila:      return new Color(1f, 0.80f, 0.88f, 1f);
                case BiomeType.BosqueDaLua:      return new Color(0.74f, 0.84f, 1f, 1f);
                default:                         return Color.white;
            }
        }

        // ─── Fundo Infinito ──────────────────────────────────────────

        private Color backgroundTint = Color.white;

        private const float BgParallaxFactor = WorldDepth.ParallaxMountains; // Plano 1 (Montanhas Distantes): 12%!

        private void UpdateBackgroundTiles(float cameraX, BiomeType biome)
        {
            if (bgSprite == null) return;

            Color targetTint = biome switch
            {
                BiomeType.CampoFlorido => new Color32(249, 255, 239, 255),
                BiomeType.Colinas => new Color32(255, 244, 219, 255),
                BiomeType.RegiaoDoRio => new Color32(222, 251, 253, 255),
                BiomeType.TrilhaDaFloresta => new Color32(211, 235, 217, 255),
                BiomeType.PequenaVila => new Color32(255, 241, 226, 255),
                BiomeType.BosqueDaLua => new Color32(181, 194, 244, 255),
                _ => new Color32(255, 255, 255, 255)
            };
            float fade = 1f - Mathf.Exp(-1.7f * Time.deltaTime);
            Color nightShade = Color.Lerp(Color.white, new Color32(116, 133, 159, 255),
                DayNightCycleController.CurrentNightStrength);
            backgroundTint = Color.Lerp(backgroundTint, targetTint * nightShade, fade);

            // 1. Camada de Paisagem e Montanhas Distantes (faixa contínua sem recortes laterais)
            float parallaxShiftX = cameraX * (1f - BgParallaxFactor);
            float effectiveX = cameraX - parallaxShiftX;
            int centerIdx = Mathf.FloorToInt(effectiveX / bgTileWidth);
            int minKeep = centerIdx - 3;
            int maxKeep = centerIdx + 4;

            for (int i = minKeep; i <= maxKeep; i++)
            {
                if (!bgTiles.TryGetValue(i, out GameObject bgObj) || bgObj == null)
                {
                    if (bgTilePool.Count > 0)
                    {
                        bgObj = bgTilePool.Dequeue();
                        if (bgObj != null)
                        {
                            bgObj.name = $"CenarioFloresta_{i}";
                            bgObj.SetActive(true);
                        }
                    }
                    if (bgObj == null)
                    {
                        bgObj = new GameObject($"CenarioFloresta_{i}");
                        bgObj.transform.SetParent(transform, false);
                        SpriteRenderer sr = bgObj.AddComponent<SpriteRenderer>();
                        sr.sprite = bgSprite;
                        sr.flipX = false;
                        sr.sortingOrder = WorldDepth.BgMountains;
                    }
                    bgTiles[i] = bgObj;
                }
                bgObj.GetComponent<SpriteRenderer>().color = backgroundTint;
                bgObj.transform.position = new Vector3(parallaxShiftX + i * bgTileWidth, bgWorldY, 5f);
            }

            tempRemoveIndices.Clear();
            foreach (var kv in bgTiles)
            {
                if (kv.Key < minKeep - 1 || kv.Key > maxKeep + 1)
                    tempRemoveIndices.Add(kv.Key);
            }

            for (int i = 0; i < tempRemoveIndices.Count; i++)
            {
                int idx = tempRemoveIndices[i];
                GameObject tile = bgTiles[idx];
                if (tile != null)
                {
                    tile.SetActive(false);
                    bgTilePool.Enqueue(tile);
                }
                bgTiles.Remove(idx);
            }

            // 2. Camada da Estrada e Margens Físicas (1.00x fixas no mundo, faixa contínua sem emendas!)
            Sprite stripSp = roadStripSprite != null ? roadStripSprite : bgSprite;
            float rWidth = roadTileWidth > 0.1f ? roadTileWidth : bgTileWidth;
            int roadCenterIdx = Mathf.FloorToInt(cameraX / rWidth);
            int roadMinKeep = roadCenterIdx - 3;
            int roadMaxKeep = roadCenterIdx + 4;

            for (int i = roadMinKeep; i <= roadMaxKeep; i++)
            {
                if (!roadTiles.TryGetValue(i, out GameObject roadObj) || roadObj == null)
                {
                    if (roadTilePool.Count > 0)
                    {
                        roadObj = roadTilePool.Dequeue();
                        if (roadObj != null)
                        {
                            roadObj.name = $"EstradaFisica_{i}";
                            roadObj.SetActive(true);
                        }
                    }
                    if (roadObj == null)
                    {
                        roadObj = new GameObject($"EstradaFisica_{i}");
                        roadObj.transform.SetParent(transform, false);
                        SpriteRenderer rsr = roadObj.AddComponent<SpriteRenderer>();
                        rsr.sprite = stripSp;
                        rsr.flipX = false;
                        rsr.sortingOrder = WorldDepth.RoadSurface;
                    }
                    roadTiles[i] = roadObj;
                }
                float roadY = (roadStripSprite != null) ? bgBottomWorldY : 1.5f;
                roadObj.transform.position = new Vector3(i * rWidth, roadY, 0f);
            }

            tempRemoveIndices.Clear();
            foreach (var kv in roadTiles)
            {
                if (kv.Key < roadMinKeep - 1 || kv.Key > roadMaxKeep + 1)
                    tempRemoveIndices.Add(kv.Key);
            }

            for (int i = 0; i < tempRemoveIndices.Count; i++)
            {
                int idx = tempRemoveIndices[i];
                GameObject tile = roadTiles[idx];
                if (tile != null)
                {
                    tile.SetActive(false);
                    roadTilePool.Enqueue(tile);
                }
                roadTiles.Remove(idx);
            }
        }

        // ─── Segmentos Infinitos ─────────────────────────────────────

        private void UpdateSegments(float playerX)
        {
            // Gera segmentos à frente
            while (nextSegmentStartX < playerX + SpawnAheadDistance)
            {
                SpawnNextSegment();
            }

            // Recicla segmentos muito atrás do jogador
            while (activeSegments.Count > 0 && activeSegments[0].endX < playerX - DespawnBehindDistance)
            {
                TrackSegment old = activeSegments[0];

                // Nunca recicla um segmento se o esquilo estiver cavando ou o gato estiver acompanhando a bike
                bool keepSegment = false;
                for (int i = 0; i < old.animals.Count; i++)
                {
                    if (old.animals[i] != null &&
                        (old.animals[i].emotion == ForestAnimal.EmotionState.Cavando || old.animals[i].isCatFollowing))
                    {
                        keepSegment = true;
                        break;
                    }
                }
                if (keepSegment) break;

                activeSegments.RemoveAt(0);
                for (int i = 0; i < old.animals.Count; i++)
                {
                    ForestAnimal a = old.animals[i];
                    ActiveAnimals.Remove(a);
                    if (a == PrimarySquirrel) PrimarySquirrel = null;
                }
                for (int i = 0; i < old.residents.Count; i++)
                {
                    ActiveResidents.Remove(old.residents[i]);
                }
                for (int i = 0; i < old.events.Count; i++)
                {
                    ActiveEvents.Remove(old.events[i]);
                }

                MinSafeBacktrackX = Mathf.Max(MinSafeBacktrackX, old.endX + 2f);
                if (old.root != null) Destroy(old.root);
            }

            // Garante referência válida do Esquilo para o HUD
            if (PrimarySquirrel == null)
            {
                for (int i = 0; i < ActiveAnimals.Count; i++)
                {
                    if (ActiveAnimals[i] != null && ActiveAnimals[i].isSquirrelSpecial)
                    {
                        PrimarySquirrel = ActiveAnimals[i];
                        break;
                    }
                }
            }
        }

        private BiomeType PickNextBiome()
        {
            if (nextSegmentIndex == 0)
            {
                lastBiome = BiomeType.CampoFlorido;
                return BiomeType.CampoFlorido;
            }
            if (nextSegmentIndex == 1)
            {
                // Região demonstrativa de referência (Vale das Águas com Ponte) logo após o início!
                lastBiome = BiomeType.RegiaoDoRio;
                return BiomeType.RegiaoDoRio;
            }
            if (nextSegmentIndex == 2)
            {
                // Montanhas do Vento (Subida e Descida real!) logo após atravessar a ponte!
                lastBiome = BiomeType.Colinas;
                return BiomeType.Colinas;
            }

            if (biomeBag.Count == 0)
            {
                biomeBag.Add(BiomeType.CampoFlorido);
                biomeBag.Add(BiomeType.Colinas);
                biomeBag.Add(BiomeType.RegiaoDoRio);
                biomeBag.Add(BiomeType.TrilhaDaFloresta);
                biomeBag.Add(BiomeType.PequenaVila);
                biomeBag.Add(BiomeType.BosqueDaLua);

                // Embaralha (Fisher-Yates)
                for (int i = biomeBag.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    BiomeType tmp = biomeBag[i];
                    biomeBag[i] = biomeBag[j];
                    biomeBag[j] = tmp;
                }

                // Evita repetir exatamente o último bioma na virada da sacola
                if (biomeBag[0] == lastBiome && biomeBag.Count > 1)
                {
                    BiomeType tmp = biomeBag[0];
                    biomeBag[0] = biomeBag[1];
                    biomeBag[1] = tmp;
                }
            }

            BiomeType chosen = biomeBag[0];
            biomeBag.RemoveAt(0);
            lastBiome = chosen;
            return chosen;
        }

        private void SpawnNextSegment()
        {
            BiomeType biome = PickNextBiome();
            float startX = nextSegmentStartX;
            float endX = startX + SegmentLength;

            GameObject root = new GameObject($"Segmento_{nextSegmentIndex}_{biome}");
            root.transform.SetParent(transform, false);

            TrackSegment seg = new TrackSegment
            {
                index = nextSegmentIndex,
                biome = biome,
                startX = startX,
                endX = endX,
                root = root
            };

            // Lista de zonas bloqueadas onde obstáculos NÃO podem nascer (regra de segurança)
            List<(float min, float max)> blockedZones = new List<(float min, float max)>();
            List<float> placedObstacles = new List<float>();

            bool spawnedWater = false;
            bool spawnedKitchen = false;

            if (nextSegmentIndex == 0)
            {
                BuildStarterSegment(seg, blockedZones, placedObstacles, out spawnedWater, out spawnedKitchen);
            }
            else
            {
                switch (biome)
                {
                    case BiomeType.CampoFlorido:
                        BuildCampoFlorido(seg, blockedZones, placedObstacles, ref spawnedWater, ref spawnedKitchen);
                        break;
                    case BiomeType.Colinas:
                        BuildColinas(seg, blockedZones, placedObstacles, ref spawnedWater, ref spawnedKitchen);
                        break;
                    case BiomeType.RegiaoDoRio:
                        BuildRegiaoDoRio(seg, blockedZones, placedObstacles, ref spawnedWater, ref spawnedKitchen);
                        break;
                    case BiomeType.TrilhaDaFloresta:
                        BuildTrilhaDaFloresta(seg, blockedZones, placedObstacles, ref spawnedWater, ref spawnedKitchen);
                        break;
                    case BiomeType.PequenaVila:
                        BuildPequenaVila(seg, blockedZones, placedObstacles, ref spawnedWater, ref spawnedKitchen);
                        break;
                    case BiomeType.BosqueDaLua:
                        BuildBosqueDaLua(seg, blockedZones, placedObstacles, ref spawnedWater, ref spawnedKitchen);
                        break;
                }

                // Regras de segurança globais: garante água e cozinha em posições livres (nunca sobre pontes, colinas ou chalés!)
                if (!spawnedWater && segmentsSinceLastWater >= 2)
                {
                    float wx = FindSafeUnblockedX(seg, startX + 7f, blockedZones, 3.8f);
                    SpawnWaterColumn(root.transform, wx, blockedZones, ComputeSegmentElevationAtX(seg, wx, out _));
                    spawnedWater = true;
                }

                if (!spawnedKitchen && segmentsSinceLastKitchen >= 3)
                {
                    float kx = FindSafeKitchenX(seg, startX + SegmentLength - 7f, blockedZones, 5.0f);
                    SpawnKitchenStation(root.transform, kx, blockedZones, ComputeSegmentElevationAtX(seg, kx, out _));
                    spawnedKitchen = true;
                }
            }

            // Colecionável natural coerente com o bioma, respeitando elevação da colina e vão de ponte
            SpawnBiomeCollectible(seg, root.transform, biome, startX, seg.index);

            // Evento contextual de aventura em posição livre e apoiada no terreno real
            SpawnContextualAdventureEvent(seg, biome, startX, blockedZones);

            // Placas de marco de distância (a cada 0.5 km) evitando vão do rio, barraca, animais e outros adereços
            while (nextMilestoneX < endX)
            {
                if (nextMilestoneX >= startX)
                {
                    float kmValue = (nextMilestoneX / DistanceUnitsPerMeter) / 1000f;
                    float signX = IsInsideRiverSpan(seg, nextMilestoneX) ? (seg.startX + 32.5f) : nextMilestoneX;
                    signX = FindSafeSignX(seg, root.transform, signX, startX + 3.0f, endX - 3.0f, 3.2f);
                    SpawnDistanceSign(root.transform, signX, kmValue, ComputeSegmentElevationAtX(seg, signX, out _));
                }
                nextMilestoneX += MilestoneStepUnits;
            }

            segmentsSinceLastWater = spawnedWater ? 0 : segmentsSinceLastWater + 1;
            segmentsSinceLastKitchen = spawnedKitchen ? 0 : segmentsSinceLastKitchen + 1;

            activeSegments.Add(seg);
            nextSegmentIndex++;
            nextSegmentStartX = endX;
        }

        // ─── Construtores dos 5 Biomas ───────────────────────────────

        private void BuildStarterSegment(
            TrackSegment seg,
            List<(float min, float max)> blocked,
            List<float> obstacles,
            out bool hasWater,
            out bool hasKitchen)
        {
            Transform p = seg.root.transform;
            float s = seg.startX;

            SpawnMeadowFlowers(seg, p, s, seg.index);

            // Ritmo visual equilibrado nos primeiros metros: placa -> carvalho -> quiosque -> banco -> animais -> água -> carvalho -> rampa
            SpawnProp(p, BiomePropsFactory.CreateDirectionalTrailSignSprite(0), new Vector3(s + 2.6f, WorldDepth.UpperVergeY, 0f), 0.94f, WorldDepth.ComputeYSortOrder(WorldDepth.UpperVergeY));
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 5.2f, WorldDepth.WorldTreeY - 0.02f, 0f), 0.82f, WorldDepth.ComputeYSortOrder(WorldDepth.WorldTreeY - 0.02f), 1.05f, flipX: false);

            SpawnKitchenStation(p, s + 9.4f, blocked);
            SpawnBench(p, s + 13.8f);
            SpawnProp(p, BiomePropsFactory.CreatePicnicBasketAndCrateSprite(), new Vector3(s + 15.6f, WorldDepth.UpperVergeY, 0f), 0.86f, WorldDepth.PropsBehindTrail);

            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Esquilo, "Esquilo", 6, s + 18.6f, blocked);
            SpawnProp(p, BiomePropsFactory.CreateMossyLogAndFernsSprite(), new Vector3(s + 22.8f, WorldDepth.UpperVergeY + 0.08f, 0f), 0.90f, WorldDepth.PropsBehindTrail);
            SpawnWaterColumn(p, s + 26.4f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Gato, "Cachorrinho da Trilha", 2, s + 30.8f, blocked);

            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 35.2f, WorldDepth.WorldTreeY + 0.04f, 0f), 0.76f, WorldDepth.ComputeYSortOrder(WorldDepth.WorldTreeY + 0.04f), 1.0f, flipX: true);
            SpawnProp(p, BiomePropsFactory.CreateAnimalBurrowSprite(), new Vector3(s + 36.8f, WorldDepth.UpperVergeY + 0.08f, 0f), 0.90f, WorldDepth.PropsBehindTrail);

            ClearDecorativePropsAround(p, s + 42.0f, propClearance: 2.2f, treeClearance: 3.0f);
            SpawnRampWithStars(p, s + 42.0f, blocked);
            SpawnSwayingProp(p, BiomePropsFactory.CreateForestBushSprite(), new Vector3(s + 46.2f, WorldDepth.UpperVergeY + 0.12f, 0f), 0.88f, WorldDepth.WorldBushesBehind, 1.2f);

            hasWater = true;
            hasKitchen = true;
        }

        private static float GetHillPropYShift(TrackSegment seg, float elev)
        {
            if (seg == null || seg.biome != BiomeType.Colinas) return 0f;
            return Mathf.Clamp01(elev / 0.18f) * -0.30f;
        }

        // Canteiros exuberantes de flores silvestres, roseiras e árvores floridas (Cerejeira/Ipê Rosa, Amarelo e Lilás)
        private void SpawnMeadowFlowers(TrackSegment seg, Transform parent, float start, int variant)
        {
            float[] offsets = { 2.0f, 8.6f, 16.4f, 22.8f, 26.8f, 32.5f, 36.6f, 44.2f };
            for (int i = 0; i < offsets.Length; i++)
            {
                float fx = start + offsets[i];
                if (IsInsideRiverSpan(seg, fx)) continue;
                float elev = ComputeSegmentElevationAtX(seg, fx, out _);
                float hillShift = GetHillPropYShift(seg, elev);
                float yBase = (seg != null && seg.biome == BiomeType.Colinas && elev > 0.04f)
                    ? (WorldDepth.UpperVergeY + 0.06f + elev + hillShift)
                    : (WorldDepth.UpperVergeY + 0.08f + elev + hillShift);
                float sc = 0.80f + ((i * 2 + variant) % 4) * 0.08f;
                SpawnSwayingProp(parent, BiomePropsFactory.CreateFlowerPatchSprite(variant + i),
                    new Vector3(fx, yBase, 0f), sc, WorldDepth.PropsBehindTrail, 1.3f, flipX: (i % 2 == 1));
            }

            // Roseiras floridas intercaladas na margem para enriquecer a vegetação da trilha
            float[] roseOffsets = { 5.2f, 19.6f, 34.4f, 42.6f };
            for (int r = 0; r < roseOffsets.Length; r++)
            {
                float rx = start + roseOffsets[r];
                if (IsInsideRiverSpan(seg, rx)) continue;
                float elev = ComputeSegmentElevationAtX(seg, rx, out _);
                float hillShift = GetHillPropYShift(seg, elev);
                bool onHill = seg != null && seg.biome == BiomeType.Colinas && elev > 0.04f;
                float yBase = onHill
                    ? (WorldDepth.UpperVergeY + 0.08f + elev + hillShift)
                    : (WorldDepth.UpperVergeY + 0.12f + elev + hillShift);
                int roseSort = onHill ? (WorldDepth.HillAndFenceSurface - 1) : (WorldDepth.PropsBehindTrail - 1);
                float rScale = 0.84f + ((r + variant) % 3) * 0.07f;
                SpawnSwayingProp(parent, BiomePropsFactory.CreateRoseBushSprite(variant + r),
                    new Vector3(rx, yBase, 0f), rScale, roseSort, 1.15f, flipX: (r % 2 == 1));
            }
        }

        private static bool IsInsideRiverSpan(TrackSegment seg, float x)
        {
            if (seg == null || seg.biome != BiomeType.RegiaoDoRio) return false;
            float bridgeCenter = seg.startX + 22f;
            return Mathf.Abs(x - bridgeCenter) < 7.8f;
        }

        private static float FindSafeUnblockedX(TrackSegment seg, float preferredX, List<(float min, float max)> blocked, float margin)
        {
            float minX = seg.startX + 4.5f;
            float maxX = seg.endX - 4.5f;
            float best = Mathf.Clamp(preferredX, minX, maxX);

            bool IsBlocked(float cx)
            {
                if (IsInsideRiverSpan(seg, cx)) return true;
                for (int i = 0; i < blocked.Count; i++)
                    if (cx >= blocked[i].min - margin * 0.35f && cx <= blocked[i].max + margin * 0.35f)
                        return true;
                return false;
            }

            if (!IsBlocked(best)) return best;
            for (float delta = 2.5f; delta <= 22f; delta += 2.5f)
            {
                if (best + delta <= maxX && !IsBlocked(best + delta)) return best + delta;
                if (best - delta >= minX && !IsBlocked(best - delta)) return best - delta;
            }
            return best;
        }

        private void BuildCampoFlorido(
            TrackSegment seg,
            List<(float min, float max)> blocked,
            List<float> obstacles,
            ref bool hasWater,
            ref bool hasKitchen)
        {
            Transform p = seg.root.transform;
            float s = seg.startX;

            SpawnMeadowFlowers(seg, p, s, seg.index);
            SpawnBench(p, s + 11.5f);

            // Vegetação extra, casinha de pássaros, placa direcional, tronco musgoso e toca de animais
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 9.2f, WorldDepth.WorldTreeY - 0.02f, 0f), 0.84f, WorldDepth.ComputeYSortOrder(WorldDepth.WorldTreeY - 0.02f), 1.1f, flipX: false);
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 35.4f, WorldDepth.WorldTreeY + 0.05f, 0f), 0.74f, WorldDepth.ComputeYSortOrder(WorldDepth.WorldTreeY + 0.05f), 1.0f, flipX: true);
            SpawnProp(p, BiomePropsFactory.CreateDirectionalTrailSignSprite(seg.index), new Vector3(s + 2.2f, WorldDepth.UpperVergeY, 0f), 0.94f, WorldDepth.ComputeYSortOrder(WorldDepth.UpperVergeY));
            SpawnProp(p, BiomePropsFactory.CreatePicnicBasketAndCrateSprite(), new Vector3(s + 13.4f, WorldDepth.UpperVergeY, 0f), 0.90f, 2);
            SpawnProp(p, BiomePropsFactory.CreateMossyLogAndFernsSprite(), new Vector3(s + 28.8f, WorldDepth.UpperVergeY + 0.08f, 0f), 0.92f, 1);
            SpawnProp(p, BiomePropsFactory.CreateAnimalBurrowSprite(), new Vector3(s + 39.8f, WorldDepth.UpperVergeY + 0.08f, 0f), 0.92f, 1);
            SpawnSwayingProp(p, BiomePropsFactory.CreateForestBushSprite(), new Vector3(s + 44.0f, WorldDepth.UpperVergeY + 0.12f, 0f), 0.90f, -1, 1.2f);

            // Bastante animais variados no Campo Florido: Gato, Cachorrinho, Coelho, Esquilo, Passarinhos, Raposa e Família de Ursos!
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Gato, "Gatinho do Campo", 2, s + 6.5f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Gato, "Cachorrinho do Bosque", 2, s + 15.2f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Coelho, "Coelho", 2, s + 19.5f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Passarinhos, "Passarinhos", 2, s + 21.8f, blocked);

            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Esquilo, "Esquilo", 3, s + 31.5f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.FilhoteUrso, "Família de Ursos", 3, s + 37.5f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Raposa, "Raposa", 3, s + 42.2f, blocked);

            // Animais têm prioridade; a rampa só nasce se houver folga após todas as áreas de entrega.
            SpawnRampWithStars(p, s + 22f, blocked);

            if (seg.index % 2 == 1)
                SpawnResident(seg, VillageResident.ResidentKind.FamiliaPiquenique, s + 45.8f, blocked);
            else
                TrySpawnSafeObstacle(p, TrailObstacle.ObstacleKind.Pedra, s + 46f, blocked, obstacles);
        }

        private void BuildColinas(
            TrackSegment seg,
            List<(float min, float max)> blocked,
            List<float> obstacles,
            ref bool hasWater,
            ref bool hasKitchen)
        {
            Transform p = seg.root.transform;
            float s = seg.startX;

            // Colina de Montanha Cozy Storybook (24m exatos: s+6..s+30) gerada do MESMO perfil compartilhado
            // TerrainHeightProfile (alterna subida suave 0.95m e acentuada 1.32m) + EdgeCollider2D 1:1 na superfície!
            float hillPeak = TerrainHeightProfile.GetHillPeakForSegment(seg.index);
            GameObject hillObj = new GameObject($"ColinaMontanha_{seg.index}");
            hillObj.transform.SetParent(p, false);
            // Alinha a faixa de terra da colina sob o plano físico dos pneus para as rodas nunca flutuarem na descida
            hillObj.transform.position = new Vector3(s + 18f, WorldDepth.PlayableGroundY - 0.08f, 0f);
            SpriteRenderer hillSR = hillObj.AddComponent<SpriteRenderer>();
            hillSR.sprite = BiomePropsFactory.CreateMountainHillTrailSprite(hillPeak);
            hillSR.sortingOrder = WorldDepth.HillAndFenceSurface;
            TerrainHeightProfile.AttachHillSurfaceCollider(hillObj, hillPeak);

            GameObject fenceObj = new GameObject("CercaMargemDaColina");
            fenceObj.transform.SetParent(hillObj.transform, false);
            SpriteRenderer fenceRenderer = fenceObj.AddComponent<SpriteRenderer>();
            fenceRenderer.sprite = BiomePropsFactory.GetMountainFenceSprite(hillPeak);
            fenceRenderer.sortingLayerID = hillSR.sortingLayerID;
            fenceRenderer.sortingOrder = WorldDepth.MountainFence;

            // Carvalhos e decoração apoiados na cota real da colina (árvores ATRÁS da cerca -3 para raízes nunca ficarem em cima da madeira!)
            float e10 = ComputeSegmentElevationAtX(seg, s + 10f, out _);
            float e26 = ComputeSegmentElevationAtX(seg, s + 26f, out _);
            float e75 = ComputeSegmentElevationAtX(seg, s + 7.5f, out _);
            float e218 = ComputeSegmentElevationAtX(seg, s + 21.8f, out _);
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 10.4f, WorldDepth.WorldTreeY + e10 + GetHillPropYShift(seg, e10) - 0.02f, 0f), 0.84f, WorldDepth.HillAndFenceSurface - 1, 1.1f, flipX: false);
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 26.8f, WorldDepth.WorldTreeY + e26 + GetHillPropYShift(seg, e26) + 0.02f, 0f), 0.74f, WorldDepth.HillAndFenceSurface - 1, 1.0f, flipX: true);
            SpawnProp(p, BiomePropsFactory.CreateDirectionalTrailSignSprite(2), new Vector3(s + 1.4f, WorldDepth.UpperVergeY + 0.04f, 0f), 0.95f, WorldDepth.ComputeYSortOrder(WorldDepth.UpperVergeY + 0.04f));
            SpawnProp(p, BiomePropsFactory.CreateMossyStonesClusterSprite(), new Vector3(s + 7.5f, WorldDepth.UpperVergeY - 0.24f + e75, 0f), 0.94f, WorldDepth.PropsBehindTrail);
            SpawnProp(p, BiomePropsFactory.CreateMossyLogAndFernsSprite(), new Vector3(s + 21.8f, WorldDepth.UpperVergeY - 0.26f + e218, 0f), 1.02f, WorldDepth.PropsBehindTrail);
            SpawnSwayingProp(p, BiomePropsFactory.CreateForestBushSprite(), new Vector3(s + 42.2f, WorldDepth.UpperVergeY + 0.14f, 0f), 0.90f, WorldDepth.WorldBushesBehind, 1.2f);
            SpawnMeadowFlowers(seg, p, s, seg.index + 1);

            // Subida longa (s+6..s+18) seguida de descida embalada (s+18..s+30) + rampa de salto!
            CreateSlope(p, SlopeZone.SlopeType.Subida, s + 12f, 12f);
            CreateSlope(p, SlopeZone.SlopeType.Descida, s + 24f, 12f);
            blocked.Add((s + 5f, s + 31f));

            // Animais na base, subida, topo e descida da montanha (Família de Ursos, Cervo, Raposa, Esquilo, Gato e Cachorrinho!)
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Gato, "Cachorrinho da Trilha", 2, s + 4.2f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Cervo, "Cervo", 4, s + 13.0f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.FilhoteUrso, "Família de Ursos", 4, s + 18.5f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Raposa, "Raposa", 3, s + 25.0f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Esquilo, "Esquilo", 3, s + 28.4f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Gato, "Gatinho da Colina", 2, s + 39.8f, blocked);

            // A rampa nasce 100% na faixa plana após o fim da descida da colina (s+30 -> s+32.0) para entrada e saída limpas no solo!
            SpawnRampWithStars(p, s + 32.0f, blocked);

            // Água opcional no pé da colina (longe da divisa de segmento para nunca duplicar bebedouro na tela!)
            if (segmentsSinceLastWater >= 1)
            {
                SpawnWaterColumn(p, s + 36.5f, blocked);
                hasWater = true;
            }
        }

        private void BuildRegiaoDoRio(
            TrackSegment seg,
            List<(float min, float max)> blocked,
            List<float> obstacles,
            ref bool hasWater,
            ref bool hasKitchen)
        {
            Transform p = seg.root.transform;
            float s = seg.startX;

            // Conjunto integrado: Rio sob a ponte + Ponte de Madeira desenhada à mão calibrada exatamente no centro das tábuas
            float bridgeCenterX = s + TerrainHeightProfile.BridgeCenterOffset;
            float deckOffsetY = BikeGirlController.TireVisualGroundOffsetY;
            GameObject riverGroup = new GameObject($"RioPonteIntegrada_{seg.index}");
            riverGroup.transform.SetParent(p, false);
            riverGroup.transform.position = new Vector3(bridgeCenterX, WorldDepth.PlayableGroundY, 0f);

            // Água cristalina encaixada sob o arco da ponte sem deixar faixa de terra aparecer entre o arco e a água (flui até abaixo da câmera!)
            GameObject waterObj = new GameObject("AguaRio");
            waterObj.transform.SetParent(riverGroup.transform, false);
            waterObj.transform.localPosition = new Vector3(0f, -1.52f + deckOffsetY, 0f);
            SpriteRenderer waterSR = waterObj.AddComponent<SpriteRenderer>();
            waterSR.sprite = BiomePropsFactory.CreateRiverWaterSprite();
            waterSR.sortingOrder = WorldDepth.RiverWater;

            // Camada de correnteza cintilante animada sob os pilares
            GameObject shimmerObj = new GameObject("CorrentezaBrilho");
            shimmerObj.transform.SetParent(riverGroup.transform, false);
            shimmerObj.transform.localPosition = new Vector3(0f, -1.08f + deckOffsetY, 0f);
            SpriteRenderer shimmerSR = shimmerObj.AddComponent<SpriteRenderer>();
            shimmerSR.sprite = BiomePropsFactory.CreateRiverShimmerSprite();
            shimmerSR.sortingOrder = WorldDepth.RiverShimmer;

            // Aterros suaves de terra batida conectando a faixa da estrada (EstradaFisica_*) às duas cabeceiras da ponte
            Sprite approachSp = BiomePropsFactory.CreateBridgeApproachApronSprite();
            if (approachSp != null)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    GameObject apronObj = new GameObject(side < 0 ? "CabeceiraTerraEsq" : "CabeceiraTerraDir");
                    apronObj.transform.SetParent(riverGroup.transform, false);
                    apronObj.transform.localPosition = new Vector3(side * 4.35f, -0.26f + deckOffsetY, 0f);
                    SpriteRenderer apronSR = apronObj.AddComponent<SpriteRenderer>();
                    apronSR.sprite = approachSp;
                    apronSR.sortingOrder = WorldDepth.BridgeDeck - 1;
                }
            }

            // Ponte de madeira com superfície superior alinhada exatamente à base dos pneus (0.000 u de erro na emenda!)
            GameObject bridgeObj = new GameObject("PonteMadeira");
            bridgeObj.transform.SetParent(riverGroup.transform, false);
            bridgeObj.transform.localPosition = new Vector3(0f, deckOffsetY, 0f);
            SpriteRenderer bridgeSR = bridgeObj.AddComponent<SpriteRenderer>();
            bridgeSR.sprite = BiomePropsFactory.CreateWoodenBridgeSprite();
            bridgeSR.sortingOrder = WorldDepth.BridgeDeck;

            // Sombras de contato suaves assentando as pedras das cabeceiras sobre a margem
            BiomePropsFactory.AddContactShadow(riverGroup.transform, new Vector3(-4.10f, -0.78f + deckOffsetY, 0f), new Vector2(1.65f, 0.24f), WorldDepth.BridgeDeck - 1);
            BiomePropsFactory.AddContactShadow(riverGroup.transform, new Vector3(4.10f, -0.78f + deckOffsetY, 0f), new Vector2(1.65f, 0.24f), WorldDepth.BridgeDeck - 1);

            // Carvalhos ilustrados, arbustos, pedras musgosas e placas nas margens atrás do meio-fio da estrada
            // Carvalhos menores e mais recuados assentam na margem sem competir com a ponte
            // nem serem cortados abruptamente junto ao limite lateral da câmera.
            // Carvalhos harmonizados em escala consistente com os demais biomas (sem árvores anãs junto à ponte)
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(bridgeCenterX - 9.6f, WorldDepth.WorldTreeY, 0f), 0.80f, WorldDepth.WorldTreesBehindTrail, 0.9f, flipX: false);
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(bridgeCenterX + 9.0f, WorldDepth.WorldTreeY + 0.12f, 0f), 0.70f, WorldDepth.WorldTreesBehindTrail - 1, 0.85f, flipX: true);
            SpawnProp(p, BiomePropsFactory.CreateMossyStonesClusterSprite(), new Vector3(bridgeCenterX - 6.0f, WorldDepth.UpperVergeY, 0f), 0.94f, WorldDepth.PropsBehindTrail);
            SpawnProp(p, BiomePropsFactory.CreateMossyLogAndFernsSprite(), new Vector3(bridgeCenterX + 6.4f, WorldDepth.UpperVergeY, 0f), 0.92f, WorldDepth.PropsBehindTrail);
            // Placa direcional bem separada do cachorrinho e do bebedouro (sem sobreposição!)
            SpawnProp(p, BiomePropsFactory.CreateDirectionalTrailSignSprite(1), new Vector3(s + 1.6f, WorldDepth.UpperVergeY, 0f), 0.94f, WorldDepth.ComputeYSortOrder(WorldDepth.UpperVergeY));
            SpawnSwayingProp(p, BiomePropsFactory.CreateForestBushSprite(), new Vector3(s + 36.2f, WorldDepth.UpperVergeY + 0.12f, 0f), 0.90f, WorldDepth.WorldBushesBehind, 1.2f);
            SpawnMeadowFlowers(seg, p, s, seg.index + 2);

            // Vida na água (peixes em pool saltando + correnteza + balanço leve da madeira)
            riverGroup.AddComponent<LivingRiverFeature>().Setup(shimmerObj.transform, bridgeObj.transform);

            // Bloqueia obstáculos sobre a ponte e nas cabeceiras (segurança)
            blocked.Add((bridgeCenterX - 8.5f, bridgeCenterX + 8.5f));

            // Coluna de água garantida na Região do Rio (respeitando espaçamento mínimo entre bebedouros)
            SpawnWaterColumn(p, s + 9.8f, blocked);
            hasWater = true;

            // Animais bem espaçados (>= 8m entre silhuetas) nas duas margens do rio para leitura clara sem amontoamento
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Gato, "Cachorrinho do Rio", 2, s + 5.6f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Quati, "Quati", 3, s + 11.5f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Sapo, "Sapo", 2, s + 28.8f, blocked);
            if (seg.index % 2 == 1)
            {
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.FilhoteUrso, "Família de Ursos", 3, s + 37.5f, blocked);
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Cervo, "Cervo", 4, s + 45.8f, blocked);
            }
            else
            {
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Castor, "Castor", 3, s + 37.2f, blocked);
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Cervo, "Cervo", 4, s + 45.8f, blocked);
            }
        }

        private void BuildTrilhaDaFloresta(
            TrackSegment seg,
            List<(float min, float max)> blocked,
            List<float> obstacles,
            ref bool hasWater,
            ref bool hasKitchen)
        {
            Transform p = seg.root.transform;
            float s = seg.startX;

            // Carvalhos imponentes da mata atrás do meio-fio da trilha (escala coerente com Campo Florido e Colinas)
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 11.8f, WorldDepth.WorldTreeY, 0f), 0.82f, WorldDepth.ComputeYSortOrder(WorldDepth.WorldTreeY), 1.1f, flipX: false);
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 35.8f, WorldDepth.WorldTreeY + 0.14f, 0f), 0.72f, WorldDepth.ComputeYSortOrder(WorldDepth.WorldTreeY + 0.14f), 1.0f, flipX: true);

            // Vegetação densa e elementos de descoberta da floresta
            SpawnSwayingProp(p, BiomePropsFactory.CreateForestBushSprite(), new Vector3(s + 2.6f, WorldDepth.UpperVergeY + 0.12f, 0f), 0.94f, -1, 1.2f);
            SpawnProp(p, BiomePropsFactory.CreateAnimalBurrowSprite(), new Vector3(s + 10.6f, WorldDepth.UpperVergeY + 0.08f, 0f), 0.95f, 1);
            SpawnProp(p, BiomePropsFactory.CreateDirectionalTrailSignSprite(seg.index), new Vector3(s + 16.4f, WorldDepth.UpperVergeY, 0f), 0.94f, WorldDepth.ComputeYSortOrder(WorldDepth.UpperVergeY));
            SpawnProp(p, BiomePropsFactory.CreateMossyLogAndFernsSprite(), new Vector3(s + 21.8f, WorldDepth.UpperVergeY + 0.08f, 0f), 0.95f, 1);
            SpawnProp(p, BiomePropsFactory.CreateGlowingMushroomSprite(), new Vector3(s + 37.8f, WorldDepth.UpperVergeY + 0.08f, 0f), 0.92f, 1);
            SpawnProp(p, BiomePropsFactory.CreateMossyStonesClusterSprite(), new Vector3(s + 43.4f, WorldDepth.UpperVergeY + 0.08f, 0f), 0.92f, 1);
            SpawnMeadowFlowers(seg, p, s, seg.index + 3);

            // Muitos animais na Trilha da Floresta: Família de Ursos, Lobo, Quati, Ouriço, Gato, Cachorrinho, Raposa e Esquilo!
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Gato, "Gatinho do Bosque", 2, s + 4.5f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Ourico, "Ouriço", 2, s + 7.2f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.FilhoteUrso, "Família de Ursos", 4, s + 13.5f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Lobo, "Lobo", 4, s + 19.5f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Gato, "Cachorrinho", 2, s + 24.0f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Quati, "Quati", 3, s + 34.0f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Esquilo, "Esquilo", 4, s + 41.0f, blocked);

            // Obstáculos naturais bem espaçados com espaço seguro para saltar
            TrySpawnSafeObstacle(p, TrailObstacle.ObstacleKind.Raiz, s + 8.5f, blocked, obstacles);
            TrySpawnSafeObstacle(p, TrailObstacle.ObstacleKind.Tronco, s + 28.5f, blocked, obstacles);
            TrySpawnSafeObstacle(p, TrailObstacle.ObstacleKind.Pedra, s + 45.8f, blocked, obstacles);
        }

        private void BuildPequenaVila(
            TrackSegment seg,
            List<(float min, float max)> blocked,
            List<float> obstacles,
            ref bool hasWater,
            ref bool hasKitchen)
        {
            Transform p = seg.root.transform;
            float s = seg.startX;

            // 1. Chalé enxaimel recuado no gramado ao fundo da praça (escala menor para profundidade)
            float cottageY = WorldDepth.WorldTreeY + 0.30f;
            int cottageOrder = WorldDepth.ComputeYSortOrder(cottageY);
            Sprite cottageSprite = BiomePropsFactory.CreateVillageCottageSprite(seg.index);
            Vector3 cottagePosition = new Vector3(s + 7.5f, cottageY, 0f);
            const float cottageScale = 0.72f;
            SpawnProp(p, cottageSprite, cottagePosition, cottageScale, cottageOrder);
            if (cottageSprite != null && cottageSprite.texture.name.StartsWith("vila_lateral_", System.StringComparison.Ordinal))
            {
                float artScale = cottageSprite.bounds.size.x / 4.85f * cottageScale;
                KitchenStation.AddVillageVerge(p, cottagePosition, cottageScale * .92f, cottageOrder - 1);
                SpawnCottageWindowGlow(p, cottagePosition + new Vector3(-1.24f, 1.41f, 0f) * artScale, artScale, cottageOrder);
                SpawnCottageWindowGlow(p, cottagePosition + new Vector3(1.24f, 1.41f, 0f) * artScale, artScale, cottageOrder);
            }
            BiomePropsFactory.AddContactShadow(p, new Vector3(s + 7.5f, cottageY + 0.03f, 0f), new Vector2(2.70f, 0.30f), cottageOrder - 1);

            // Postes e placa direcional da praça
            SpawnProp(p, BiomePropsFactory.CreateDirectionalTrailSignSprite(seg.index), new Vector3(s + 1.8f, WorldDepth.UpperVergeY, 0f), 0.88f, WorldDepth.ComputeYSortOrder(WorldDepth.UpperVergeY));
            SpawnVillageLamp(p, new Vector3(s + 3.2f, WorldDepth.UpperVergeY, 0f), 0.86f, WorldDepth.PropsBehindTrail);
            SpawnVillageLamp(p, new Vector3(s + 24.8f, WorldDepth.UpperVergeY, 0f), 0.86f, WorldDepth.PropsBehindTrail);
            SpawnVillageLamp(p, new Vector3(s + 44.0f, WorldDepth.UpperVergeY, 0f), 0.86f, WorldDepth.PropsBehindTrail);

            // Evolução visual da Vila dos Viajantes conforme villageEvolutionLevel
            int villageLevel = PlayerProgressManager.Instance?.Data != null
                ? PlayerProgressManager.Instance.Data.villageEvolutionLevel : 0;
            if (villageLevel >= 1)
            {
                SpawnCottageWindowGlow(p, cottagePosition + new Vector3(-0.85f, 0.95f, 0f), cottageScale * 0.85f, cottageOrder + 1);
                SpawnCottageWindowGlow(p, cottagePosition + new Vector3(0.85f, 0.95f, 0f), cottageScale * 0.85f, cottageOrder + 1);
            }
            if (villageLevel >= 2)
            {
                SpawnVillageLamp(p, new Vector3(s + 12.2f, WorldDepth.UpperVergeY, 0f), 0.86f, WorldDepth.PropsBehindTrail);
                SpawnMeadowFlowers(seg, p, s + 4f, seg.index + 17);
            }

            // Vegetação e canteiros da vila ao longo da margem
            SpawnMeadowFlowers(seg, p, s, seg.index + 4);

            // 2. Árvore acolhedora com animal e banco de praça na área central (s + 18..24)
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 18.2f, WorldDepth.WorldTreeY, 0f), 0.80f, WorldDepth.ComputeYSortOrder(WorldDepth.WorldTreeY), 1.1f);
            SpawnBench(p, s + 23.4f);

            // Bebedouro entre o banco e o quiosque (s + 27.2f)
            if (segmentsSinceLastWater >= 1)
            {
                SpawnWaterColumn(p, s + 27.2f, blocked);
                hasWater = true;
            }

            // 3. Quiosque / Barraca da Cozinha (s + 32.2f)
            SpawnKitchenStation(p, s + 32.2f, blocked);
            hasKitchen = true;

            // 4. Mesa de piquenique com toalha xadrez e cesta mais adiante do quiosque (s + 39.2f)
            SpawnProp(p, BiomePropsFactory.CreatePicnicTableWithBlanketAndBasketSprite(),
                new Vector3(s + 39.2f, WorldDepth.UpperVergeY + 0.04f, 0f), 0.96f, WorldDepth.BenchAndFurniture);

            // Moradores da Vila com Missões Aleatórias posicionados ao lado do banco e da mesa de piquenique
            VillageResident.ResidentKind[] residentPool =
            {
                VillageResident.ResidentKind.Crianca,
                VillageResident.ResidentKind.SenhorBanco,
                VillageResident.ResidentKind.FamiliaPiquenique,
                VillageResident.ResidentKind.ViajanteSede,
                VillageResident.ResidentKind.Musico,
                VillageResident.ResidentKind.Feirante
            };
            VillageResident.ResidentKind r1 = residentPool[seg.index % residentPool.Length];
            VillageResident.ResidentKind r2 = residentPool[(seg.index + 2) % residentPool.Length];
            SpawnResident(seg, r1, s + 21.5f, blocked);
            SpawnResident(seg, r2, s + 42.2f, blocked);

            // Animais distribuídos: perto do chalé, junto à árvore da praça e após a mesa de piquenique
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Gato, "Cachorrinho da Vila", 2, s + 11.2f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Esquilo, "Esquilo da Praça", 2, s + 18.8f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Gato, "Gato da Praça", 2, s + 45.2f, blocked);
        }

        private void BuildBosqueDaLua(
            TrackSegment seg,
            List<(float min, float max)> blocked,
            List<float> obstacles,
            ref bool hasWater,
            ref bool hasKitchen)
        {
            Transform p = seg.root.transform;
            float s = seg.startX;

            // Carvalhos, flores lunares, cogumelos encantados e elementos de descoberta ao longo da trilha noturna
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 11.2f, WorldDepth.WorldTreeY - 0.02f, 0f), 0.84f, WorldDepth.ComputeYSortOrder(WorldDepth.WorldTreeY - 0.02f), 1.1f, flipX: false);
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 46.6f, WorldDepth.WorldTreeY + 0.05f, 0f), 0.72f, WorldDepth.ComputeYSortOrder(WorldDepth.WorldTreeY + 0.05f), 1.0f, flipX: true);
            SpawnSwayingProp(p, BiomePropsFactory.CreateMoonFlowerSprite(), new Vector3(s + 3.4f, WorldDepth.UpperVergeY + 0.08f, 0f), 0.95f, 1, 1.3f);
            SpawnProp(p, BiomePropsFactory.CreateGlowingMushroomSprite(), new Vector3(s + 9.4f, WorldDepth.UpperVergeY + 0.08f, 0f), 0.94f, 1);
            SpawnProp(p, BiomePropsFactory.CreateAnimalBurrowSprite(), new Vector3(s + 15.0f, WorldDepth.UpperVergeY + 0.08f, 0f), 0.92f, 1);
            SpawnProp(p, BiomePropsFactory.CreateMossyLogAndFernsSprite(), new Vector3(s + 20.6f, WorldDepth.UpperVergeY + 0.08f, 0f), 0.92f, 1);
            SpawnSwayingProp(p, BiomePropsFactory.CreateMoonFlowerSprite(), new Vector3(s + 36.4f, WorldDepth.UpperVergeY + 0.08f, 0f), 0.95f, 1, 1.3f);
            SpawnProp(p, BiomePropsFactory.CreateGlowingMushroomSprite(), new Vector3(s + 41.2f, WorldDepth.UpperVergeY + 0.08f, 0f), 0.92f, 1);
            SpawnSwayingProp(p, BiomePropsFactory.CreateForestBushSprite(), new Vector3(s + 44.2f, WorldDepth.UpperVergeY + 0.12f, 0f), 0.90f, -1, 1.2f);
            SpawnMeadowFlowers(seg, p, s, seg.index + 5);
            SpawnMoonGlade(p, new Vector3(s + 28.6f, WorldDepth.UpperVergeY + 0.42f, 0f));

            // Bastante animais no Bosque da Lua: Gato, Cachorrinho, Coruja, Família de Ursos, Cervo e Raposa!
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Gato, "Gato", 2, s + 6.5f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Gato, "Cachorrinho", 2, s + 12.5f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.CorujaNoturna, "Coruja", 3, s + 17.5f, blocked);

            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.FilhoteUrso, "Família de Ursos", 3, s + 33.5f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Cervo, "Cervo", 4, s + 39.2f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Raposa, "Raposa", 3, s + 42.8f, blocked);

            // A rampa iluminada é opcional quando sua janela de salto alcança uma área de entrega.
            SpawnRampWithStars(p, s + 24f, blocked);

            // Obstáculo natural seguro no final do segmento
            TrySpawnSafeObstacle(p, TrailObstacle.ObstacleKind.Raiz, s + 45.8f, blocked, obstacles);
        }

        // ─── Helpers de Spawn + Regras de Segurança ──────────────────

        private static Sprite moonGladeSprite;

        private void SpawnMoonGlade(Transform parent, Vector3 position)
        {
            if (moonGladeSprite == null)
            {
                Texture2D texture = Resources.Load<Texture2D>("Floresta/clareira_lunar");
                if (texture == null) return;
                moonGladeSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(.5f, .12f), texture.width / 5.65f, 0, SpriteMeshType.FullRect);
            }

            const int order = WorldDepth.HillAndFenceSurface + 1;
            var glade = new GameObject("ClareiraLunar");
            glade.transform.SetParent(parent, false);
            glade.transform.position = position;
            SpriteRenderer silhouette = glade.AddComponent<SpriteRenderer>();
            silhouette.sprite = moonGladeSprite;
            silhouette.sortingOrder = order;
            AddMoonGladeLight(glade.transform, position + new Vector3(-1.32f, .87f, 0f), .58f, order);
            AddMoonGladeLight(glade.transform, position + new Vector3(.28f, 1.16f, 0f), .78f, order);
        }

        private static void AddMoonGladeLight(Transform parent, Vector3 position, float scale, int order)
        {
            var glow = new GameObject("BrilhoClareiraLunar");
            glow.transform.SetParent(parent, false);
            glow.transform.position = position;
            glow.transform.localScale = new Vector3(scale, scale * .75f, 1f);
            SpriteRenderer renderer = glow.AddComponent<SpriteRenderer>();
            renderer.sprite = GetOrCreateLampGlowSprite();
            renderer.color = Color.clear;
            renderer.sortingOrder = order + 1;
            glow.AddComponent<VillageLampGlowRunner>().Init(renderer, null, position.x * .23f,
                new Color32(114, 239, 224, 255));
        }

        private void SpawnVillageLamp(Transform parent, Vector3 pos, float scale, int sortOrder)
        {
            GameObject go = new GameObject("PosteVila");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = BiomePropsFactory.CreateVillageLampSprite();
            sr.sortingOrder = sortOrder;

            GameObject glowObj = new GameObject("BrilhoPoste");
            glowObj.transform.SetParent(go.transform, false);
            glowObj.transform.localPosition = new Vector3(0f, 2.36f, -0.01f);
            glowObj.transform.localScale = new Vector3(2.45f, 2.45f, 1f);
            SpriteRenderer glowSr = glowObj.AddComponent<SpriteRenderer>();
            glowSr.sprite = GetOrCreateLampGlowSprite();
            glowSr.sortingOrder = sortOrder + 1;
            glowSr.color = new Color(1f, 0.90f, 0.50f, 0f);

            GameObject coreObj = new GameObject("BrilhoNucleoPoste");
            coreObj.transform.SetParent(go.transform, false);
            coreObj.transform.localPosition = new Vector3(0f, 2.36f, -0.02f);
            coreObj.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
            SpriteRenderer coreSr = coreObj.AddComponent<SpriteRenderer>();
            coreSr.sprite = glowSr.sprite;
            coreSr.sortingOrder = sortOrder + 2;
            coreSr.color = new Color(1f, 0.97f, 0.76f, 0f);

            glowObj.AddComponent<VillageLampGlowRunner>().Init(glowSr, coreSr, pos.x * 0.37f);
        }

        private static void SpawnCottageWindowGlow(Transform parent, Vector3 position, float artScale, int cottageOrder)
        {
            var windowLight = new GameObject("LuzJanela");
            windowLight.transform.SetParent(parent, false);
            windowLight.transform.position = position;
            windowLight.transform.localScale = new Vector3(0.51f, 0.59f, 1f) * artScale;
            SpriteRenderer renderer = windowLight.AddComponent<SpriteRenderer>();
            renderer.sprite = GetOrCreateLampGlowSprite();
            renderer.sortingOrder = cottageOrder + 1;
            renderer.color = Color.clear;
            windowLight.AddComponent<VillageLampGlowRunner>().Init(renderer, null, 0f);
        }

        private static Sprite cachedLampGlowSprite;

        internal static Sprite GetOrCreateLampGlowSprite()
        {
            if (cachedLampGlowSprite != null) return cachedLampGlowSprite;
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
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.55f);
                    px[y * s + x] = new Color(1f, 0.92f, 0.56f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            cachedLampGlowSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 42f);
            return cachedLampGlowSprite;
        }

        private class VillageLampGlowRunner : MonoBehaviour
        {
            private SpriteRenderer glowSr;
            private SpriteRenderer coreSr;
            private float phase;
            private Color glowColor;

            public void Init(SpriteRenderer sr, SpriteRenderer core, float animPhase, Color? tint = null)
            {
                glowSr = sr;
                coreSr = core;
                phase = animPhase;
                glowColor = tint ?? new Color(1f, .90f, .50f, 1f);
            }

            private void Update()
            {
                float night = DayNightCycleController.CurrentNightStrength;
                float pulse = 0.90f + 0.10f * Mathf.Sin(Time.time * 2.4f + phase);
                if (glowSr != null)
                {
                    Color color = glowColor;
                    color.a = night * .78f * pulse;
                    glowSr.color = color;
                }
                if (coreSr != null)
                    coreSr.color = new Color(1f, 0.97f, 0.76f, night * 0.65f * pulse);
            }
        }

        private void SpawnProp(Transform parent, Sprite sp, Vector3 pos, float scale, int sortOrder)
        {
            if (sp == null) return;
            GameObject go = new GameObject("PropBioma");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = sortOrder;

            // Sombra de contato discreta sob adereços apoiados no chão (ignora bandeirolas aéreas)
            if (pos.y < -1.0f)
            {
                bool isWideStructure = sp.bounds.size.x > 3.0f;
                float w = Mathf.Clamp(sp.bounds.size.x * 0.78f, 0.65f, isWideStructure ? 3.20f : 2.30f);
                float h = Mathf.Clamp(w * 0.16f, 0.14f, isWideStructure ? 0.42f : 0.32f);
                int shadowOrder = Mathf.Max(WorldDepth.RoadSurface + 1, sortOrder - 1);
                Vector3 shadowOffset = new Vector3(0f, isWideStructure ? -0.02f : 0.01f, 0f);
                BiomePropsFactory.AddContactShadow(go.transform, shadowOffset, new Vector2(w, h), shadowOrder);
            }
        }

        private void SpawnSwayingProp(Transform parent, Sprite sp, Vector3 pos, float scale, int sortOrder, float maxAngleDeg, bool flipX = false)
        {
            if (sp == null) return;
            GameObject go = new GameObject("PropVivo");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.flipX = flipX;
            sr.sortingOrder = sortOrder;
            GentleSway sway = go.AddComponent<GentleSway>();
            sway.maxAngleDeg = maxAngleDeg;
            sway.speed = Random.Range(1.3f, 2.0f);

            // Sombra de contato discreta sob árvores, arbustos e canteiros apoiados no solo
            if (pos.y < -1.0f)
            {
                bool isLargeTree = sortOrder == WorldDepth.WorldTreesBehindTrail;
                float w = Mathf.Clamp(sp.bounds.size.x * (isLargeTree ? 0.56f : 0.62f), 0.70f, isLargeTree ? 2.80f : 2.45f);
                float h = Mathf.Clamp(w * (isLargeTree ? 0.18f : 0.16f), 0.14f, isLargeTree ? 0.42f : 0.34f);
                int shadowOrder = sortOrder <= WorldDepth.HillAndFenceSurface
                    ? (sortOrder - 1)
                    : Mathf.Max(WorldDepth.RoadSurface + 1, sortOrder - 1);
                BiomePropsFactory.AddContactShadow(go.transform, new Vector3(0f, isLargeTree ? 0.05f : 0.01f, 0f), new Vector2(w, h), shadowOrder);
            }
        }

        private void CreateSlope(Transform parent, SlopeZone.SlopeType type, float xCenter, float length)
        {
            GameObject obj = new GameObject(type == SlopeZone.SlopeType.Subida ? "ZonaSubida" : "ZonaDescida");
            obj.transform.SetParent(parent, false);
            obj.transform.position = new Vector3(xCenter, WorldDepth.PlayableGroundY + 0.07f, 0f);
            obj.AddComponent<SlopeZone>().SetupSideTrail(type, new Vector2(length, 3.8f));
        }

        private void SpawnRampWithStars(Transform parent, float rx, List<(float min, float max)> blocked)
        {
            // Use the same directional clearance as animal spawning; the landing side is longer
            // because the bike can travel about 9.5 units after triggering a ramp at full speed.
            for (int i = 0; i < ActiveAnimals.Count; i++)
            {
                ForestAnimal animal = ActiveAnimals[i];
                if (animal == null) continue;
                float animalDeltaFromRamp = animal.transform.position.x - rx;
                if (IsWithinRampAnimalClearance(animalDeltaFromRamp)) return;
            }
            for (int i = 0; i < ActiveResidents.Count; i++)
            {
                VillageResident resident = ActiveResidents[i];
                if (resident == null) continue;
                if (IsWithinRampAnimalClearance(resident.transform.position.x - rx)) return;
            }
            for (int i = 0; i < ActiveEvents.Count; i++)
            {
                TrailAdventureEvent ev = ActiveEvents[i];
                if (ev == null) continue;
                if (IsWithinRampAnimalClearance(ev.transform.position.x - rx)) return;
            }

            GameObject rObj = new GameObject($"RampaSalto_{rx:F0}");
            rObj.transform.SetParent(parent, false);
            // Alinha a base da rampa exatamente ao plano visual dos pneus para a bicicleta subir encostada na madeira!
            rObj.transform.position = new Vector3(
                rx,
                WorldDepth.PlayableGroundY + BikeGirlController.TireVisualGroundOffsetY - 0.03f,
                0f);
            rObj.AddComponent<JumpRamp>().Setup();

            // Bloqueia obstáculos antes da rampa e em toda a área de aterrissagem
            blocked.Add((rx - 3.5f, rx + 11.5f));

            for (int i = 0; i < 3; i++)
            {
                GameObject stObj = new GameObject($"EstrelaAr_{rx:F0}_{i}");
                stObj.transform.SetParent(parent, false);
                float sx = rx + 2.2f + i * 1.6f;
                float sy = WorldDepth.PlayableGroundY + 2.12f + (i == 1 ? 0.55f : 0f);
                stObj.transform.position = new Vector3(sx, sy, 0f);
                stObj.AddComponent<AerialCollectible>().Setup(50);
            }
        }

        private static bool IsWithinRampAnimalClearance(float delta)
        {
            return delta < 0f
                ? -delta < RampAnimalClearanceBefore
                : delta < RampAnimalClearanceAfter;
        }

        private void SpawnKitchenStation(Transform parent, float kx, List<(float min, float max)> blocked, float elev = 0f)
        {
            // Limpa árvores e props decorativos sobrepostos para que a barraca tenha clareira própria na margem
            ClearDecorativePropsAround(parent, kx, propClearance: 2.65f, treeClearance: 3.60f);

            // Recua a base da barraca para a faixa gramada superior (UpperVergeY + 0.20f), separando-a da linha de circulação da bike
            const float KitchenVergeRecessY = 0.20f;
            GameObject kObj = new GameObject($"BarracaCozinha_{kx:F0}");
            kObj.transform.SetParent(parent, false);
            kObj.transform.position = new Vector3(kx, WorldDepth.UpperVergeY + KitchenVergeRecessY + elev, 0f);
            kObj.AddComponent<KitchenStation>().Setup(useLateralArt: false);
            blocked.Add((kx - 5.2f, kx + 5.2f));
        }

        private float FindSafeKitchenX(TrackSegment seg, float preferredX, List<(float min, float max)> blocked, float margin)
        {
            float minX = seg.startX + 5.0f;
            float maxX = seg.endX - 5.5f;
            float best = Mathf.Clamp(preferredX, minX, maxX);

            bool IsBlockedForKitchen(float cx)
            {
                if (IsInsideRiverSpan(seg, cx)) return true;
                if (seg != null && seg.biome == BiomeType.Colinas && ComputeSegmentElevationAtX(seg, cx, out _) > 0.05f)
                    return true;
                for (int i = 0; i < blocked.Count; i++)
                {
                    if (cx >= blocked[i].min - margin * 0.45f && cx <= blocked[i].max + margin * 0.45f)
                        return true;
                }
                for (int i = 0; i < ActiveAnimals.Count; i++)
                {
                    ForestAnimal a = ActiveAnimals[i];
                    if (a != null && Mathf.Abs(a.transform.position.x - cx) < 5.0f)
                        return true;
                }
                return false;
            }

            if (!IsBlockedForKitchen(best)) return best;
            for (float delta = 2.5f; delta <= 32f; delta += 2.5f)
            {
                if (best + delta <= maxX && !IsBlockedForKitchen(best + delta)) return best + delta;
                if (best - delta >= minX && !IsBlockedForKitchen(best - delta)) return best - delta;
            }
            return FindSafeUnblockedX(seg, preferredX, blocked, margin);
        }

        private static void ClearDecorativePropsAround(Transform parent, float centerX, float propClearance, float treeClearance)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child == null) continue;
                string n = child.name;
                if (n != "PropBioma" && n != "PropVivo") continue;

                SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
                bool isTree = n == "PropVivo" && sr != null && (sr.sortingOrder <= WorldDepth.WorldTreesBehindTrail || (sr.sprite != null && sr.sprite.bounds.size.y > 2.6f));
                float radius = isTree ? treeClearance : propClearance;
                if (Mathf.Abs(child.position.x - centerX) < radius)
                {
                    Destroy(child.gameObject);
                }
            }
        }

        private static float AvoidKitchenOverlapX(Transform parent, float xPos, float minX, float maxX, float clearance)
        {
            if (parent == null) return xPos;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child != null && child.name.StartsWith("BarracaCozinha_"))
                {
                    float dx = xPos - child.position.x;
                    if (Mathf.Abs(dx) < clearance)
                    {
                        float shifted = dx >= 0f ? child.position.x + clearance + 0.6f : child.position.x - clearance - 0.6f;
                        return Mathf.Clamp(shifted, minX, maxX);
                    }
                }
            }
            return xPos;
        }

        private void SpawnBench(Transform parent, float xPos)
        {
            GameObject go = new GameObject($"BancoPraca_{xPos:F0}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(xPos, WorldDepth.UpperVergeY, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = BiomePropsFactory.LoadParkBenchSprite();
            sr.sortingOrder = WorldDepth.BenchAndFurniture;

            // Sombras de contato suaves e separadas para ancorar o banco e o vaso ao solo sem deslocar os objetos
            BiomePropsFactory.AddContactShadow(go.transform, new Vector3(-0.18f, 0.01f, 0f), new Vector2(1.88f, 0.25f), WorldDepth.PropsBehindTrail);
            BiomePropsFactory.AddContactShadow(go.transform, new Vector3(0.96f, 0.01f, 0f), new Vector2(0.72f, 0.18f), WorldDepth.PropsBehindTrail);

            // Complemento sutil de variedade botânica (lavanda, folhagem pendente e botões) no vaso ao lado do banco
            GameObject potAccent = new GameObject("VasoFloresVariadas");
            potAccent.transform.SetParent(go.transform, false);
            potAccent.transform.localPosition = new Vector3(0.94f, 0.60f, 0f);
            SpriteRenderer potSr = potAccent.AddComponent<SpriteRenderer>();
            potSr.sprite = BiomePropsFactory.CreateBenchPotAccentSprite();
            potSr.sortingOrder = WorldDepth.BenchAndFurniture + 1;
        }

        private void SpawnWaterColumn(Transform parent, float wx, List<(float min, float max)> blocked, float elev = 0f)
        {
            // Evita dois bebedouros idênticos aparecendo juntos na mesma tela
            if (Mathf.Abs(wx - lastWaterColumnX) < 26f) return;
            lastWaterColumnX = wx;

            GameObject wObj = new GameObject($"ColunaAgua_{wx:F0}");
            wObj.transform.SetParent(parent, false);
            wObj.transform.position = new Vector3(wx, WorldDepth.UpperVergeY + elev, 0f);
            wObj.AddComponent<WaterColumn>().Setup();
            blocked.Add((wx - 4.5f, wx + 4.5f));
        }

        private void SpawnAnimal(
            TrackSegment seg,
            ParkSpriteFactory.AnimalKind kind,
            string displayName,
            int meals,
            float xPos,
            List<(float min, float max)> blocked)
        {
            // Garante espaçamento mínimo de 7.5m entre quaisquer animais e 16m da mesma espécie
            // para cada silhueta ficar legível sem amontoamento entre árvores!
            for (int i = 0; i < ActiveAnimals.Count; i++)
            {
                ForestAnimal existing = ActiveAnimals[i];
                if (existing == null) continue;
                float dist = Mathf.Abs(existing.transform.position.x - xPos);
                bool sameVisualSpecies = existing.kind == kind
                    || ((existing.kind == ParkSpriteFactory.AnimalKind.Quati || existing.kind == ParkSpriteFactory.AnimalKind.Guaxinim)
                        && (kind == ParkSpriteFactory.AnimalKind.Quati || kind == ParkSpriteFactory.AnimalKind.Guaxinim));
                if (sameVisualSpecies && dist < 16.0f)
                {
                    return;
                }
                if (dist < 9.0f)
                {
                    return;
                }
            }

            // Keep animals clear of the ramp footprint and its full-speed landing distance.
            for (int i = 0; i < JumpRamp.ActiveRamps.Count; i++)
            {
                JumpRamp ramp = JumpRamp.ActiveRamps[i];
                if (ramp == null) continue;
                float animalDeltaFromRamp = xPos - ramp.transform.position.x;
                if (IsWithinRampAnimalClearance(animalDeltaFromRamp)) return;
            }

            bool isTrailDogSpawn = !string.IsNullOrEmpty(displayName)
                && (displayName.Contains("Cachorr") || displayName.Contains("Cão"));
            if (isTrailDogSpawn)
            {
                // Mantém o cachorrinho afastado de troncos e raízes de árvores para leitura limpa no gramado/trilha
                for (int i = 0; i < seg.root.transform.childCount; i++)
                {
                    Transform ch = seg.root.transform.GetChild(i);
                    SpriteRenderer sr = ch.GetComponent<SpriteRenderer>();
                    if (ch.name == "PropVivo" && sr != null && sr.sprite != null && sr.sprite.bounds.size.y > 2.6f)
                    {
                        float dxTree = xPos - ch.position.x;
                        if (Mathf.Abs(dxTree) < 2.6f)
                        {
                            float dir = dxTree >= 0f ? 1f : -1f;
                            xPos = Mathf.Clamp(ch.position.x + dir * 2.8f, seg.startX + 3.8f, seg.endX - 3.8f);
                        }
                    }
                }
            }

            float hillElev = (seg.biome == BiomeType.Colinas) ? ComputeSegmentElevationAtX(seg, xPos, out _) : 0f;
            float hillShift = GetHillPropYShift(seg, hillElev);
            float dogGroundBias = isTrailDogSpawn ? -0.04f : 0f;
            GameObject obj = new GameObject($"Animal_{displayName}_{seg.index}");
            obj.transform.SetParent(seg.root.transform, false);
            obj.transform.position = new Vector3(xPos, WorldDepth.UpperVergeY + dogGroundBias + hillElev + hillShift, 0f);

            // Variação sutil e controlada de tamanho para manter leitura coerente entre espécies
            float scaleVar = 0.94f + ((Mathf.Abs(Mathf.RoundToInt(xPos * 10f)) + seg.index) % 4) * 0.03f;
            obj.transform.localScale = new Vector3(scaleVar, scaleVar, 1f);

            ForestAnimal a = obj.AddComponent<ForestAnimal>();
            a.Setup(kind, displayName, meals, foodSprites, happySp, crySp, tearSp, heartParticles);
            if (displayName == "Cachorrinho da Trilha")
                a.SetInitialFoodOrder(FoodType.Sanduiche);
            else if (seg.biome == BiomeType.RegiaoDoRio && kind == ParkSpriteFactory.AnimalKind.Quati)
                a.SetInitialFoodOrder(FoodType.Mel);
            seg.animals.Add(a);
            ActiveAnimals.Add(a);

            if (a.isSquirrelSpecial && PrimarySquirrel == null)
                PrimarySquirrel = a;

            blocked.Add((xPos - 4.5f, xPos + 4.5f));
        }

        private void SpawnResident(
            TrackSegment seg,
            VillageResident.ResidentKind kind,
            float xPos,
            List<(float min, float max)> blocked)
        {
            GameObject obj = new GameObject($"Morador_{kind}_{seg.index}");
            obj.transform.SetParent(seg.root.transform, false);
            obj.transform.position = new Vector3(xPos, WorldDepth.UpperVergeY, 0f);

            VillageResident r = obj.AddComponent<VillageResident>();
            BiomePropsFactory.AddContactShadow(obj.transform, new Vector3(0f, 0.01f, 0f), new Vector2(1.1f, 0.24f), 2);
            r.Setup(kind, foodSprites, happySp, heartParticles);
            seg.residents.Add(r);
            ActiveResidents.Add(r);
            blocked.Add((xPos - 4.5f, xPos + 4.5f));
        }

        private bool TrySpawnSafeObstacle(
            Transform parent,
            TrailObstacle.ObstacleKind kind,
            float candidateX,
            List<(float min, float max)> blocked,
            List<float> placedObstacles)
        {
            for (int i = 0; i < blocked.Count; i++)
            {
                if (candidateX >= blocked[i].min && candidateX <= blocked[i].max)
                    return false;
            }

            for (int i = 0; i < placedObstacles.Count; i++)
            {
                if (Mathf.Abs(candidateX - placedObstacles[i]) < MinObstacleSpacing)
                    return false;
            }

            GameObject obObj = new GameObject($"Obstaculo_{kind}_{candidateX:F0}");
            obObj.transform.SetParent(parent, false);
            obObj.transform.position = new Vector3(
                candidateX,
                WorldDepth.PlayableGroundY + BikeGirlController.TireVisualGroundOffsetY - 0.06f,
                0f);
            obObj.AddComponent<TrailObstacle>().Setup(kind);
            placedObstacles.Add(candidateX);
            return true;
        }

        private void SpawnBiomeCollectible(TrackSegment seg, Transform parent, BiomeType biome, float startX, int segIndex)
        {
            CollectibleKind kind;
            switch (biome)
            {
                case BiomeType.CampoFlorido:
                    kind = (segIndex % 2 == 0) ? CollectibleKind.Flores : CollectibleKind.Sementes;
                    break;
                case BiomeType.Colinas:
                    kind = (segIndex % 2 == 0) ? CollectibleKind.FolhasEspeciais : CollectibleKind.PedrasBrilhantes;
                    break;
                case BiomeType.RegiaoDoRio:
                    kind = (segIndex % 2 == 0) ? CollectibleKind.PedrasBrilhantes : CollectibleKind.Flores;
                    break;
                case BiomeType.TrilhaDaFloresta:
                    kind = (segIndex % 3 == 0) ? CollectibleKind.TesourosSecretos : CollectibleKind.Cogumelos;
                    break;
                case BiomeType.PequenaVila:
                    kind = (segIndex % 2 == 0) ? CollectibleKind.Flores : CollectibleKind.Sementes;
                    break;
                case BiomeType.BosqueDaLua:
                    kind = (segIndex % 2 == 0) ? CollectibleKind.TesourosSecretos : CollectibleKind.Cogumelos;
                    break;
                default:
                    kind = CollectibleKind.Flores;
                    break;
            }

            float cx = (biome == BiomeType.RegiaoDoRio) ? (startX + 33f) : (startX + 29f);
            float elev = ComputeSegmentElevationAtX(seg, cx, out _);
            GameObject colObj = new GameObject($"Colecionavel_{kind}_{segIndex}");
            colObj.transform.SetParent(parent, false);
            colObj.transform.position = new Vector3(cx, -2.15f + elev, 0f);
            colObj.AddComponent<TrailCollectibleItem>().Setup(kind);
        }

        private void SpawnContextualAdventureEvent(TrackSegment seg, BiomeType biome, float startX, List<(float min, float max)> blocked)
        {
            if (seg.index != 0 && TrySpawnHedgehogStoryEvent(seg, biome, startX, blocked)) return;
            // Nem todo trecho precisa de uma missão: intervalos sem eventos deixam o passeio respirar.
            if (seg.index != 0 && Random.value > 0.72f) return;

            TrailAdventureEvent.EventKind[] candidates;
            switch (biome)
            {
                case BiomeType.CampoFlorido:
                    candidates = new[] {
                        TrailAdventureEvent.EventKind.FloresMurchas,
                        TrailAdventureEvent.EventKind.MusicaDaFloresta,
                        TrailAdventureEvent.EventKind.CuidadoraAbrigo,
                        TrailAdventureEvent.EventKind.PassaroCaido
                    };
                    break;
                case BiomeType.Colinas:
                    candidates = new[] {
                        TrailAdventureEvent.EventKind.PicapauArvore,
                        TrailAdventureEvent.EventKind.PegadasCachorro,
                        TrailAdventureEvent.EventKind.PassaroCaido
                    };
                    break;
                case BiomeType.RegiaoDoRio:
                    candidates = new[] {
                        TrailAdventureEvent.EventKind.LimparRiacho,
                        TrailAdventureEvent.EventKind.PonteQuebrada,
                        TrailAdventureEvent.EventKind.MusicaDaFloresta
                    };
                    PlayerProgressManager pm = PlayerProgressManager.Instance;
                    if (pm != null && pm.Data != null && pm.Data.castorBridgeRepaired
                        && pm.TryScheduleCastorBridgeFollowup())
                    {
                        candidates = new[] { TrailAdventureEvent.EventKind.PonteCastorPronta };
                    }
                    break;
                case BiomeType.TrilhaDaFloresta:
                    candidates = new[] {
                        TrailAdventureEvent.EventKind.ToupeiraSubterranea,
                        TrailAdventureEvent.EventKind.EnigmaCoruja,
                        TrailAdventureEvent.EventKind.TesouroEscondido,
                        TrailAdventureEvent.EventKind.PicapauArvore
                    };
                    break;
                case BiomeType.PequenaVila:
                    candidates = new[] {
                        TrailAdventureEvent.EventKind.RatinhoCarteiro,
                        TrailAdventureEvent.EventKind.TexugoOficina,
                        TrailAdventureEvent.EventKind.CuidadoraAbrigo,
                        TrailAdventureEvent.EventKind.FloresMurchas
                    };
                    break;
                case BiomeType.BosqueDaLua:
                    candidates = new[] {
                        TrailAdventureEvent.EventKind.EnigmaCoruja,
                        TrailAdventureEvent.EventKind.MusicaDaFloresta,
                        TrailAdventureEvent.EventKind.ToupeiraSubterranea,
                        TrailAdventureEvent.EventKind.TesouroEscondido
                    };
                    break;
                default:
                    candidates = new[] { TrailAdventureEvent.EventKind.FloresMurchas };
                    break;
            }

            TrailAdventureEvent.EventKind kind = seg.index == 0
                ? TrailAdventureEvent.EventKind.FloresMurchas
                : ChooseWeightedAdventureEvent(candidates);

            float rawEx = (seg.index == 0) ? startX + 27.5f : startX + 33.5f;
            // Garante folga mínima de 5.2m de qualquer animal para eventos musicais/contextuais nunca nascerem sobre a raposa ou ursos!
            float ex = FindSafeUnblockedX(seg, rawEx, blocked, 5.2f);
            for (int i = 0; i < ActiveAnimals.Count; i++)
            {
                ForestAnimal a = ActiveAnimals[i];
                if (a != null && Mathf.Abs(a.transform.position.x - ex) < 4.4f)
                    return;
            }
            float elev = ComputeSegmentElevationAtX(seg, ex, out _);
            GameObject evObj = new GameObject($"EventoAventura_{kind}_{seg.index}");
            evObj.transform.SetParent(seg.root.transform, false);
            evObj.transform.position = new Vector3(ex, WorldDepth.UpperVergeY + elev, 0f);
            TrailAdventureEvent ev = evObj.AddComponent<TrailAdventureEvent>();
            ev.Setup(kind);
            seg.events.Add(ev);
            ActiveEvents.Add(ev);
            blocked.Add((ex - 3.5f, ex + 3.5f));
        }

        private bool TrySpawnHedgehogStoryEvent(TrackSegment seg, BiomeType biome, float startX, List<(float min, float max)> blocked)
        {
            PlayerProgressManager pm = PlayerProgressManager.Instance;
            if (pm == null || pm.Data == null || pm.Data.hedgehogStoryStage >= 4) return false;
            if (biome != BiomeType.CampoFlorido && biome != BiomeType.TrilhaDaFloresta && biome != BiomeType.PequenaVila) return false;

            TrailAdventureEvent.EventKind storyKind;
            switch (pm.Data.hedgehogStoryStage)
            {
                case 0: storyKind = TrailAdventureEvent.EventKind.OuricoProcurandoAbrigo; break;
                case 1: storyKind = TrailAdventureEvent.EventKind.OuricoTocaBloqueada; break;
                case 2: storyKind = TrailAdventureEvent.EventKind.OuricoReconstruirAbrigo; break;
                default: storyKind = TrailAdventureEvent.EventKind.OuricoCelebraComAnimais; break;
            }

            for (int i = 0; i < ActiveEvents.Count; i++)
                if (ActiveEvents[i] != null && !ActiveEvents[i].isCompleted && ActiveEvents[i].kind == storyKind)
                    return false;
            if (Random.value > 0.28f) return false;

            float eventX = FindSafeUnblockedX(seg, startX + 35f, blocked, 4.8f);
            GameObject eventObject = new GameObject($"HistoriaOurico_{pm.Data.hedgehogStoryStage + 1}_{seg.index}");
            eventObject.transform.SetParent(seg.root.transform, false);
            eventObject.transform.position = new Vector3(eventX, WorldDepth.UpperVergeY, 0f);
            TrailAdventureEvent adventure = eventObject.AddComponent<TrailAdventureEvent>();
            adventure.Setup(storyKind);
            seg.events.Add(adventure);
            ActiveEvents.Add(adventure);
            blocked.Add((eventX - 3.5f, eventX + 3.5f));
            return true;
        }

        private TrailAdventureEvent.EventKind ChooseWeightedAdventureEvent(TrailAdventureEvent.EventKind[] candidates)
        {
            // A raridade é escolhida primeiro; a lista do bioma limita o resultado ao contexto local.
            float roll = Random.value;
            int targetRarity = roll < 0.62f ? 0 : (roll < 0.91f ? 1 : 2);
            List<TrailAdventureEvent.EventKind> pool = new List<TrailAdventureEvent.EventKind>();
            for (int pass = 0; pass < 3 && pool.Count == 0; pass++)
            {
                int rarity = (targetRarity + pass) % 3;
                for (int i = 0; i < candidates.Length; i++)
                    if (GetAdventureRarity(candidates[i]) == rarity && !recentAdventureEvents.Contains(candidates[i]))
                        pool.Add(candidates[i]);
                if (pool.Count == 0)
                {
                    for (int i = 0; i < candidates.Length; i++)
                        if (GetAdventureRarity(candidates[i]) == rarity) pool.Add(candidates[i]);
                }
            }

            TrailAdventureEvent.EventKind selected = pool.Count > 0
                ? pool[Random.Range(0, pool.Count)] : candidates[Random.Range(0, candidates.Length)];
            recentAdventureEvents.Enqueue(selected);
            while (recentAdventureEvents.Count > 3) recentAdventureEvents.Dequeue();
            return selected;
        }

        private static int GetAdventureRarity(TrailAdventureEvent.EventKind kind)
        {
            if (kind == TrailAdventureEvent.EventKind.TesouroEscondido
                || kind == TrailAdventureEvent.EventKind.EnigmaCoruja
                || kind == TrailAdventureEvent.EventKind.PonteCastorPronta) return 2;
            if (kind == TrailAdventureEvent.EventKind.PegadasCachorro
                || kind == TrailAdventureEvent.EventKind.ToupeiraSubterranea
                || kind == TrailAdventureEvent.EventKind.PonteQuebrada
                || kind == TrailAdventureEvent.EventKind.LimparRiacho) return 1;
            return 0;
        }

        private float FindSafeSignX(TrackSegment seg, Transform parent, float preferredX, float minX, float maxX, float clearance)
        {
            float[] candidateOffsets = { 0f, -3.6f, 3.6f, -6.8f, 6.8f, -10.0f, 10.0f };
            for (int c = 0; c < candidateOffsets.Length; c++)
            {
                float candidate = Mathf.Clamp(preferredX + candidateOffsets[c], minX, maxX);
                if (IsInsideRiverSpan(seg, candidate)) continue;
                bool conflict = false;

                for (int i = 0; i < ActiveAnimals.Count && !conflict; i++)
                {
                    ForestAnimal a = ActiveAnimals[i];
                    if (a != null && Mathf.Abs(a.transform.position.x - candidate) < clearance) conflict = true;
                }
                for (int i = 0; i < ActiveResidents.Count && !conflict; i++)
                {
                    VillageResident r = ActiveResidents[i];
                    if (r != null && Mathf.Abs(r.transform.position.x - candidate) < clearance) conflict = true;
                }
                for (int i = 0; i < ActiveEvents.Count && !conflict; i++)
                {
                    TrailAdventureEvent ev = ActiveEvents[i];
                    if (ev != null && Mathf.Abs(ev.transform.position.x - candidate) < clearance) conflict = true;
                }
                for (int i = 0; i < JumpRamp.ActiveRamps.Count && !conflict; i++)
                {
                    JumpRamp ramp = JumpRamp.ActiveRamps[i];
                    if (ramp != null && Mathf.Abs(ramp.transform.position.x - candidate) < clearance) conflict = true;
                }
                if (!conflict && parent != null)
                {
                    for (int i = 0; i < parent.childCount; i++)
                    {
                        Transform child = parent.GetChild(i);
                        if (child == null) continue;
                        string n = child.name;
                        if ((n.StartsWith("BarracaCozinha") || n.StartsWith("ColunaAgua") || n.StartsWith("BancoPraca") || n.StartsWith("ArvoreCasinha") || n == "PropBioma")
                            && Mathf.Abs(child.position.x - candidate) < 2.6f)
                        {
                            conflict = true;
                            break;
                        }
                    }
                }
                if (!conflict) return candidate;
            }
            return AvoidKitchenOverlapX(parent, preferredX, minX, maxX, clearance);
        }

        private void SpawnDistanceSign(Transform parent, float xPos, float kmValue, float elev = 0f)
        {
            GameObject signObj = new GameObject($"PlacaKm_{kmValue:F1}");
            signObj.transform.SetParent(parent, false);
            float signY = WorldDepth.UpperVergeY + 0.02f + elev;
            signObj.transform.position = new Vector3(xPos, signY, 0f);

            int signOrder = WorldDepth.ComputeYSortOrder(WorldDepth.UpperVergeY + 0.02f);
            SpriteRenderer sr = signObj.AddComponent<SpriteRenderer>();
            sr.sprite = BiomePropsFactory.CreateDistanceSignSprite();
            sr.sortingOrder = signOrder;
            BiomePropsFactory.AddContactShadow(signObj.transform, new Vector3(0f, 0.01f, 0f), new Vector2(0.95f, 0.20f), signOrder - 1);

            GameObject txtObj = new GameObject("KmLabel");
            txtObj.transform.SetParent(signObj.transform, false);
            txtObj.transform.localPosition = new Vector3(0f, 1.24f, -0.05f);
            TextMeshPro tmp = txtObj.AddComponent<TextMeshPro>();
            tmp.rectTransform.sizeDelta = new Vector2(2.2f, 0.8f);
            tmp.text = $"{kmValue:0.0} km";
            tmp.fontSize = 3.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.23f, 0.11f, 0.06f, 1f);
            tmp.sortingOrder = signOrder + 1;
        }

        private static string GetAnimalName(ParkSpriteFactory.AnimalKind kind)
        {
            switch (kind)
            {
                case ParkSpriteFactory.AnimalKind.Esquilo:       return "Esquilo";
                case ParkSpriteFactory.AnimalKind.Coelho:        return "Coelho";
                case ParkSpriteFactory.AnimalKind.Gato:          return "Gato";
                case ParkSpriteFactory.AnimalKind.Lobo:          return "Lobo";
                case ParkSpriteFactory.AnimalKind.Quati:         return "Quati";
                case ParkSpriteFactory.AnimalKind.Raposa:        return "Raposa";
                case ParkSpriteFactory.AnimalKind.Cervo:         return "Cervo";
                case ParkSpriteFactory.AnimalKind.Ourico:        return "Ouriço";
                case ParkSpriteFactory.AnimalKind.Guaxinim:      return "Guaxinim";
                case ParkSpriteFactory.AnimalKind.FilhoteUrso:   return "Filhote de Urso";
                case ParkSpriteFactory.AnimalKind.Passarinhos:   return "Passarinhos";
                case ParkSpriteFactory.AnimalKind.Castor:        return "Castor";
                case ParkSpriteFactory.AnimalKind.Sapo:          return "Sapo";
                case ParkSpriteFactory.AnimalKind.CorujaNoturna: return "Coruja";
                default:                                         return "Bichinho";
            }
        }

        private static int GetAnimalMeals(ParkSpriteFactory.AnimalKind kind)
        {
            switch (kind)
            {
                case ParkSpriteFactory.AnimalKind.Esquilo:       return 6;
                case ParkSpriteFactory.AnimalKind.Coelho:        return 2;
                case ParkSpriteFactory.AnimalKind.Gato:          return 2;
                case ParkSpriteFactory.AnimalKind.Lobo:          return 4;
                case ParkSpriteFactory.AnimalKind.Quati:         return 4;
                case ParkSpriteFactory.AnimalKind.Raposa:        return 3;
                case ParkSpriteFactory.AnimalKind.Cervo:         return 5;
                case ParkSpriteFactory.AnimalKind.Ourico:        return 2;
                case ParkSpriteFactory.AnimalKind.Guaxinim:      return 3;
                case ParkSpriteFactory.AnimalKind.FilhoteUrso:   return 4;
                case ParkSpriteFactory.AnimalKind.Passarinhos:   return 2;
                case ParkSpriteFactory.AnimalKind.Castor:        return 3;
                case ParkSpriteFactory.AnimalKind.Sapo:          return 2;
                case ParkSpriteFactory.AnimalKind.CorujaNoturna: return 3;
                default:                                         return 3;
            }
        }
    }
}
