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
            public readonly List<KitchenStation> kitchens = new List<KitchenStation>();
        }

        private const float SegmentLength = 48f;
        private const float SpawnAheadDistance = 130f;
        private const float DespawnBehindDistance = 95f;
        private const float MinObstacleSpacing = 11f;
        private const float MinAnimalSpacing = 16f;
        private const float MinRampHazardSpacing = 10f;
        private const float MinRampAnimalSpacing = 20f;
        private const float MinRampSpacing = 16f;
        private const float DistanceUnitsPerMeter = 1f / 2.5f; // 1 unidade = 2.5m => 200 unidades = 500m (0.5 km)
        private const float MilestoneStepUnits = 200f;         // Marco visual a cada 0.5 km

        public readonly List<ForestAnimal> ActiveAnimals = new List<ForestAnimal>();
        public readonly List<VillageResident> ActiveResidents = new List<VillageResident>();
        public readonly List<TrailAdventureEvent> ActiveEvents = new List<TrailAdventureEvent>();
        public readonly List<KitchenStation> ActiveKitchens = new List<KitchenStation>();
        public float MinSafeBacktrackX { get; private set; } = -4f;
        public ForestAnimal PrimarySquirrel { get; private set; }

        private class ParallaxLayerPool
        {
            public string prefix;
            public Sprite sprite;
            public float parallaxFactor;
            public int sortingOrder;
            public float zDepth;
            public float tileWidth;
            public readonly Dictionary<int, GameObject> tiles = new Dictionary<int, GameObject>();
        }

        private readonly List<TrackSegment> activeSegments = new List<TrackSegment>();
        private readonly List<ParallaxLayerPool> parallaxLayers = new List<ParallaxLayerPool>();
        private readonly Dictionary<int, GameObject> roadTiles = new Dictionary<int, GameObject>();
        private readonly List<BiomeType> biomeBag = new List<BiomeType>();
        private readonly Queue<TrailAdventureEvent.EventKind> recentAdventureEvents = new Queue<TrailAdventureEvent.EventKind>();
        private readonly List<float> recentRampXs = new List<float>();
        private readonly List<float> recentWaterXs = new List<float>();

        private Dictionary<FoodType, Sprite> foodSprites;
        private Sprite happySp;
        private Sprite crySp;
        private Sprite tearSp;
        private Sprite[] heartParticles;
        private Sprite bgSprite;
        private Sprite roadStripSprite;
        private float bgTileWidth = 34.13f;
        private float roadTileWidth = 25.6f;
        private float bgCenterWorldY = FlorestaSpriteFactory.BackgroundCenterWorldY;
        private float bgBottomWorldY = FlorestaSpriteFactory.RoadBottomWorldY;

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

            bgCenterWorldY = FlorestaSpriteFactory.BackgroundCenterWorldY;
            bgBottomWorldY = FlorestaSpriteFactory.RoadBottomWorldY;

            // Parallax real em 4 camadas estritamente periódicas (ZERO emenda horizontal):
            // Céu/nuvens (0.04x) -> Montanhas nevadas (0.12x) -> Colinas verdes (0.26x) -> Bosques distantes (0.46x)
            parallaxLayers.Clear();
            AddParallaxLayer("ParallaxCeu", FlorestaSpriteFactory.LoadSkyCloudsLayerSprite(),
                WorldDepth.ParallaxSkyClouds, WorldDepth.BgSky, 8f);
            AddParallaxLayer("ParallaxMontanhas", FlorestaSpriteFactory.LoadMountainsLayerSprite(),
                WorldDepth.ParallaxMountains, WorldDepth.BgMountains, 7f);
            AddParallaxLayer("ParallaxColinas", FlorestaSpriteFactory.LoadRollingHillsLayerSprite(),
                WorldDepth.ParallaxRollingHills, WorldDepth.BgRollingHills, 6f);
            AddParallaxLayer("ParallaxBosqueDistante", FlorestaSpriteFactory.LoadDistantTreelineLayerSprite(),
                WorldDepth.ParallaxDistantForest, WorldDepth.DistantForest, 5f);

            bgSprite = parallaxLayers.Count > 0 ? parallaxLayers[0].sprite : FlorestaSpriteFactory.LoadForestBackgroundSprite(cameraWorldHeight);
            roadStripSprite = FlorestaSpriteFactory.LoadForestRoadStripSprite(cameraWorldHeight);
            if (bgSprite != null)
            {
                bgTileWidth = Mathf.Max(8f, bgSprite.bounds.size.x - 0.015f);
            }
            if (roadStripSprite != null)
            {
                roadTileWidth = Mathf.Max(8f, roadStripSprite.bounds.size.x - 0.015f);
            }

            // Gera o fundo inicial em camadas, a pista física 1.0x e os primeiros 3 segmentos à frente
            UpdateWorld(0f, 2f);
        }

        private void AddParallaxLayer(string prefix, Sprite sprite, float factor, int sortingOrder, float zDepth)
        {
            if (sprite == null) return;
            parallaxLayers.Add(new ParallaxLayerPool
            {
                prefix = prefix,
                sprite = sprite,
                parallaxFactor = factor,
                sortingOrder = sortingOrder,
                zDepth = zDepth,
                tileWidth = Mathf.Max(8f, sprite.bounds.size.x - 0.015f)
            });
        }

        public void UpdateWorld(float playerX, float cameraX)
        {
            PruneSafetyEventHistory(playerX);
            UpdateBackgroundTiles(cameraX);
            UpdateSegments(playerX);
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

        // ─── Fundo Infinito em 4 Camadas de Parallax ────────────────

        private void UpdateBackgroundTiles(float cameraX)
        {
            // 1. Atualiza as 4 camadas independentes de parallax (0.04x -> 0.12x -> 0.26x -> 0.46x)
            for (int l = 0; l < parallaxLayers.Count; l++)
            {
                ParallaxLayerPool layer = parallaxLayers[l];
                if (layer.sprite == null) continue;

                float parallaxShiftX = cameraX * (1f - layer.parallaxFactor);
                float effectiveX = cameraX - parallaxShiftX;
                int centerIdx = Mathf.FloorToInt(effectiveX / layer.tileWidth);
                int minKeep = centerIdx - 2;
                int maxKeep = centerIdx + 3;

                for (int i = minKeep; i <= maxKeep; i++)
                {
                    if (!layer.tiles.TryGetValue(i, out GameObject bgObj) || bgObj == null)
                    {
                        bgObj = new GameObject($"{layer.prefix}_{i}");
                        bgObj.transform.SetParent(transform, false);
                        SpriteRenderer sr = bgObj.AddComponent<SpriteRenderer>();
                        sr.sprite = layer.sprite;
                        sr.flipX = false;
                        sr.sortingOrder = layer.sortingOrder;
                        layer.tiles[i] = bgObj;
                    }
                    bgObj.transform.position = new Vector3(parallaxShiftX + i * layer.tileWidth, bgCenterWorldY, layer.zDepth);
                }

                List<int> toRemove = null;
                foreach (var kv in layer.tiles)
                {
                    if (kv.Key < minKeep - 1 || kv.Key > maxKeep + 1)
                    {
                        if (toRemove == null) toRemove = new List<int>();
                        toRemove.Add(kv.Key);
                    }
                }

                if (toRemove != null)
                {
                    for (int i = 0; i < toRemove.Count; i++)
                    {
                        int idx = toRemove[i];
                        if (layer.tiles[idx] != null) Destroy(layer.tiles[idx]);
                        layer.tiles.Remove(idx);
                    }
                }
            }

            // 2. Camada da Estrada e Prado Florido (1.00x fixos no mundo! Chão e flores andam junto com a bicicleta!)
            Sprite stripSp = roadStripSprite != null ? roadStripSprite : bgSprite;
            float rTileW = roadStripSprite != null ? roadTileWidth : bgTileWidth;
            int roadCenterIdx = Mathf.FloorToInt(cameraX / rTileW);
            int roadMinKeep = roadCenterIdx - 2;
            int roadMaxKeep = roadCenterIdx + 3;

            for (int i = roadMinKeep; i <= roadMaxKeep; i++)
            {
                if (!roadTiles.TryGetValue(i, out GameObject roadObj) || roadObj == null)
                {
                    roadObj = new GameObject($"EstradaFisica_{i}");
                    roadObj.transform.SetParent(transform, false);
                    SpriteRenderer rsr = roadObj.AddComponent<SpriteRenderer>();
                    rsr.sprite = stripSp;
                    rsr.flipX = false; // Prado e estrada contínuos sem costura espelhada
                    rsr.sortingOrder = WorldDepth.RoadSurface; // 100% fixo no mundo físico!
                    roadTiles[i] = roadObj;
                }
                float roadY = (roadStripSprite != null) ? bgBottomWorldY : bgCenterWorldY;
                roadObj.transform.position = new Vector3(i * rTileW, roadY, 0f);
            }

            List<int> roadRemove = null;
            foreach (var kv in roadTiles)
            {
                if (kv.Key < roadMinKeep - 1 || kv.Key > roadMaxKeep + 1)
                {
                    if (roadRemove == null) roadRemove = new List<int>();
                    roadRemove.Add(kv.Key);
                }
            }

            if (roadRemove != null)
            {
                for (int i = 0; i < roadRemove.Count; i++)
                {
                    int idx = roadRemove[i];
                    if (roadTiles[idx] != null) Destroy(roadTiles[idx]);
                    roadTiles.Remove(idx);
                }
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
                for (int i = 0; i < old.kitchens.Count; i++)
                {
                    ActiveKitchens.Remove(old.kitchens[i]);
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
                    spawnedWater = SpawnWaterColumn(seg, root.transform, wx, blockedZones);
                }

                if (!spawnedKitchen && segmentsSinceLastKitchen >= 1)
                {
                    float kx = FindSafeUnblockedX(seg, startX + SegmentLength - 7f, blockedZones, 4.5f);
                    SpawnKitchenStation(seg, root.transform, kx, blockedZones, ComputeSegmentElevationAtX(seg, kx, out _));
                    spawnedKitchen = true;
                }
            }

            // Colecionável natural coerente com o bioma, respeitando elevação da colina e vão de ponte
            SpawnBiomeCollectible(seg, root.transform, biome, startX, seg.index);

            // Evento contextual de aventura em posição livre e apoiada no terreno real
            SpawnContextualAdventureEvent(seg, biome, startX, blockedZones);

            // Placas de marco de distância (a cada 0.5 km) evitando vão do rio e acompanhando elevação de colinas
            while (nextMilestoneX < endX)
            {
                if (nextMilestoneX >= startX)
                {
                    float kmValue = (nextMilestoneX / DistanceUnitsPerMeter) / 1000f;
                    float signX = IsInsideRiverSpan(seg, nextMilestoneX) ? (seg.startX + 32.5f) : nextMilestoneX;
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

            // 1. Clareira do Vale das Flores inspirada na referência aprovada:
            //    Carvalho imponente (~7.5u) na borda esquerda abrindo a vista para montanhas e vale ->
            //    Árvore lilás (~6.8u) marcando a clareira com flores na margem -> Barraca (4.45u) com sombra, acesso de terra e vasos ->
            //    Banco sob a árvore dourada (~7.3u) -> Esquilo e próxima parada visíveis com antecedência.
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s - 2.2f, WorldDepth.WorldTreeY, 0f), 1.04f, WorldDepth.WorldTreesBehindTrail, 0.7f);
            SpawnProp(p, BiomePropsFactory.CreateMossyStonesClusterSprite(), new Vector3(s + 1.4f, WorldDepth.UpperVergeY - 0.02f, 0f), 0.86f, WorldDepth.PropsBehindTrail);
            SpawnSwayingProp(p, BiomePropsFactory.CreateFlowerPatchSprite(0), new Vector3(s + 2.6f, WorldDepth.UpperVergeY, 0f), 0.90f, WorldDepth.PropsBehindTrail, 1.1f);

            // Árvore lilás marcando a clareira com flores agrupadas na margem
            SpawnSwayingProp(p, BiomePropsFactory.LoadLilacIpeTreeSprite(), new Vector3(s + 4.8f, WorldDepth.WorldTreeY, 0f), 0.94f, WorldDepth.WorldTreesBehindTrail, 0.85f);
            SpawnSwayingProp(p, BiomePropsFactory.CreateFlowerPatchSprite(1), new Vector3(s + 6.1f, WorldDepth.UpperVergeY, 0f), 0.92f, WorldDepth.PropsBehindTrail, 1.1f);

            // Barraca da Cozinha assentada com sombra, acesso de terra e vasos agrupados na lateral
            SpawnKitchenStation(seg, p, s + 9.4f, blocked);

            // Banco de praça sob a árvore dourada logo ao lado da barraca
            SpawnBench(p, s + 14.2f, withShadeTree: true, goldenTree: true);

            // Margens agrupadas ao longo da trilha até as próximas paradas (mantendo a vista das montanhas limpa)
            SpawnSwayingProp(p, BiomePropsFactory.CreateFlowerPatchSprite(0), new Vector3(s + 17.6f, WorldDepth.UpperVergeY, 0f), 0.88f, WorldDepth.PropsBehindTrail, 1.1f);
            SpawnProp(p, BiomePropsFactory.CreateMossyLogAndFernsSprite(), new Vector3(s + 26.0f, WorldDepth.UpperVergeY - 0.03f, 0f), 0.94f, WorldDepth.PropsBehindTrail);
            SpawnSwayingProp(p, BiomePropsFactory.CreateForestBushSprite(), new Vector3(s + 30.2f, WorldDepth.UpperVergeY - 0.03f, 0f), 0.94f, WorldDepth.WorldBushesBehind, 1.1f);
            SpawnSwayingProp(p, BiomePropsFactory.LoadLilacIpeTreeSprite(), new Vector3(s + 36.8f, WorldDepth.WorldTreeY, 0f), 0.90f, WorldDepth.WorldTreesBehindTrail, 0.85f);
            SpawnSwayingProp(p, BiomePropsFactory.CreateFlowerPatchSprite(1), new Vector3(s + 38.2f, WorldDepth.UpperVergeY, 0f), 0.90f, WorldDepth.PropsBehindTrail, 1.1f);
            SpawnProp(p, BiomePropsFactory.CreateMossyStonesClusterSprite(), new Vector3(s + 41.2f, WorldDepth.UpperVergeY - 0.02f, 0f), 0.88f, WorldDepth.PropsBehindTrail);

            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Esquilo, "Esquilo", 6, s + 21.0f, blocked);
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Vaca, "Vaca", 3, s + 33.8f, blocked);
            hasWater = SpawnWaterColumn(seg, p, s + 44.5f, blocked);
            hasKitchen = true;
        }

        // Agrupa flores silvestres em pontos de margem sem poluir o meio do vale
        private void SpawnMeadowFlowers(TrackSegment seg, Transform parent, float start, int variant)
        {
            float[] groupCenters = { 3.0f, 16.5f, 36.5f, 44.0f };
            for (int i = 0; i < groupCenters.Length; i++)
            {
                float fx = start + groupCenters[i];
                if (IsInsideRiverSpan(seg, fx)) continue;
                float elev = ComputeSegmentElevationAtX(seg, fx, out _);
                float sc = 0.84f + ((i + variant) % 2) * 0.08f;
                SpawnSwayingProp(parent, BiomePropsFactory.CreateFlowerPatchSprite(variant + i),
                    new Vector3(fx, WorldDepth.UpperVergeY + 0.02f + elev, 0f), sc, WorldDepth.PropsBehindTrail, 1.2f);
            }
        }

        private static bool IsInsideRiverSpan(TrackSegment seg, float x)
        {
            if (seg == null || seg.biome != BiomeType.RegiaoDoRio) return false;
            float bridgeCenter = seg.startX + 22f;
            return Mathf.Abs(x - bridgeCenter) < 7.8f;
        }

        private static bool IsInsideHillSlope(TrackSegment seg, float x)
        {
            if (seg == null || seg.biome != BiomeType.Colinas) return false;
            // A encosta + cerca rústica de Montanhas do Vento ocupa [startX + 6 .. startX + 30];
            // mantém folga nas cabeceiras para nenhuma barraca ou bebedouro flutuar sobre a cerca!
            return x >= seg.startX + 3.5f && x <= seg.startX + 33.5f;
        }

        private float FindSafeUnblockedX(TrackSegment seg, float preferredX, List<(float min, float max)> blocked, float margin)
        {
            float minX = seg.startX + 4.5f;
            float maxX = seg.endX - 4.5f;
            float best = Mathf.Clamp(preferredX, minX, maxX);

            bool IsBlocked(float cx)
            {
                if (IsInsideRiverSpan(seg, cx)) return true;
                if (IsInsideHillSlope(seg, cx)) return true;
                if (IsNearActiveAnimal(cx, margin + 2.5f)) return true;
                for (int r = 0; r < ActiveResidents.Count; r++)
                {
                    VillageResident resident = ActiveResidents[r];
                    if (resident != null && Mathf.Abs(resident.transform.position.x - cx) < margin + 2.5f)
                        return true;
                }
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
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 9.2f, WorldDepth.WorldTreeY, 0f), 0.94f, WorldDepth.WorldTreesBehindTrail, 0.9f);
            SpawnSwayingProp(p, BiomePropsFactory.LoadLilacIpeTreeSprite(), new Vector3(s + 34.5f, WorldDepth.WorldTreeY, 0f), 0.90f, WorldDepth.WorldTreesBehindTrail, 0.9f);
            SpawnProp(p, BiomePropsFactory.CreateDirectionalTrailSignSprite(seg.index), new Vector3(s + 4.0f, -2.38f, 0f), 0.94f, 1);
            SpawnProp(p, BiomePropsFactory.CreatePicnicBasketAndCrateSprite(), new Vector3(s + 13.4f, -2.40f, 0f), 0.90f, 2);
            SpawnProp(p, BiomePropsFactory.CreateBirdhousePostSprite(), new Vector3(s + 17.4f, -2.38f, 0f), 0.94f, 1);
            SpawnProp(p, BiomePropsFactory.CreateMossyLogAndFernsSprite(), new Vector3(s + 28.8f, -2.39f, 0f), 0.92f, 1);
            SpawnProp(p, BiomePropsFactory.CreateAnimalBurrowSprite(), new Vector3(s + 39.8f, -2.39f, 0f), 0.92f, 1);
            SpawnSwayingProp(p, BiomePropsFactory.CreateForestBushSprite(), new Vector3(s + 44.0f, -2.38f, 0f), 0.90f, -1, 1.2f);

            // Animais bem espaçados com folga real entre a área de entrega (7.5m) e a rampa seguinte
            bool variantEven = (seg.index % 2 == 0);
            if (variantEven)
            {
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Vaca, "Vaca", 3, s + 8.0f, blocked);
                SpawnRampWithStars(seg, p, s + 29.0f, blocked);
            }
            else
            {
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Boi, "Boi", 3, s + 8.5f, blocked);
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Coelho, "Coelho", 2, s + 24.5f, blocked);
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Porco, "Porco", 2, s + 40.5f, blocked);
            }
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
            hillObj.transform.position = new Vector3(s + 18f, WorldDepth.PlayableGroundY, 0f);
            SpriteRenderer hillSR = hillObj.AddComponent<SpriteRenderer>();
            hillSR.sprite = BiomePropsFactory.CreateMountainHillTrailSprite(hillPeak);
            hillSR.sortingOrder = WorldDepth.HillAndFenceSurface;
            TerrainHeightProfile.AttachHillSurfaceCollider(hillObj, hillPeak);

            // Carvalhos e decoração de trilha acompanhando a elevação exata da colina (sortOrder WorldTreesBehindTrail = 0 > encosta -2!)
            float e10 = ComputeSegmentElevationAtX(seg, s + 10f, out _);
            float e26 = ComputeSegmentElevationAtX(seg, s + 26f, out _);
            float e75 = ComputeSegmentElevationAtX(seg, s + 7.5f, out _);
            float e218 = ComputeSegmentElevationAtX(seg, s + 21.8f, out _);
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 10f, WorldDepth.WorldTreeY + e10, 0f), 0.92f, WorldDepth.WorldTreesBehindTrail, 0.9f);
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 26f, WorldDepth.WorldTreeY + e26, 0f), 0.90f, WorldDepth.WorldTreesBehindTrail, 0.9f);
            SpawnProp(p, BiomePropsFactory.CreateDirectionalTrailSignSprite(2), new Vector3(s + 2.4f, WorldDepth.UpperVergeY + 0.04f, 0f), 0.95f, WorldDepth.PropsBehindTrail);
            SpawnProp(p, BiomePropsFactory.CreateMossyStonesClusterSprite(), new Vector3(s + 7.5f, WorldDepth.UpperVergeY + 0.03f + e75, 0f), 0.94f, WorldDepth.PropsBehindTrail);
            SpawnProp(p, BiomePropsFactory.CreateMossyLogAndFernsSprite(), new Vector3(s + 21.8f, WorldDepth.UpperVergeY + 0.03f + e218, 0f), 0.92f, WorldDepth.PropsBehindTrail);
            SpawnProp(p, BiomePropsFactory.CreateBirdhousePostSprite(), new Vector3(s + 31.2f, WorldDepth.UpperVergeY + 0.04f, 0f), 0.92f, WorldDepth.PropsBehindTrail);
            SpawnSwayingProp(p, BiomePropsFactory.CreateForestBushSprite(), new Vector3(s + 42.2f, WorldDepth.UpperVergeY + 0.04f, 0f), 0.90f, WorldDepth.WorldBushesBehind, 1.2f);
            SpawnMeadowFlowers(seg, p, s, seg.index + 1);

            // Subida longa (s+6..s+18) seguida de descida embalada (s+18..s+30)
            CreateSlope(p, SlopeZone.SlopeType.Subida, s + 12f, 12f);
            CreateSlope(p, SlopeZone.SlopeType.Descida, s + 24f, 12f);

            // Animais bem espaçados na montanha (Boi, Cervo, Tigre e Família de Ursos) sem sobrepor rampa nem coluna de água!
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Boi, "Boi", 3, s + 5.5f, blocked);
            SpawnAnimal(seg, (seg.index % 2 == 0) ? ParkSpriteFactory.AnimalKind.Cervo : ParkSpriteFactory.AnimalKind.FilhoteUrso,
                (seg.index % 2 == 0) ? "Cervo" : "Família de Ursos", 3, s + 18.5f, blocked);

            if (segmentsSinceLastWater >= 2)
            {
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Tigre, "Tigre", 3, s + 34.5f, blocked);
                hasWater = SpawnWaterColumn(seg, p, s + 44.5f, blocked);
            }
            else
            {
                SpawnRampWithStars(seg, p, s + 39.0f, blocked);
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

            // Conjunto integrado: Rio sob a ponte + Ponte de Madeira com piso superior no exato nível das rodas (-3.45f)
            float bridgeCenterX = s + 22f;
            GameObject riverGroup = new GameObject($"RioPonteIntegrada_{seg.index}");
            riverGroup.transform.SetParent(p, false);
            riverGroup.transform.position = new Vector3(bridgeCenterX, -3.45f, 0f);

            // Água cristalina contida sob o tablado da ponte
            GameObject waterObj = new GameObject("AguaRio");
            waterObj.transform.SetParent(riverGroup.transform, false);
            waterObj.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            SpriteRenderer waterSR = waterObj.AddComponent<SpriteRenderer>();
            waterSR.sprite = BiomePropsFactory.CreateRiverWaterSprite();
            waterSR.sortingOrder = 1;

            // Camada de correnteza cintilante animada sob os pilares
            GameObject shimmerObj = new GameObject("CorrentezaBrilho");
            shimmerObj.transform.SetParent(riverGroup.transform, false);
            shimmerObj.transform.localPosition = new Vector3(0f, -0.43f, 0f);
            SpriteRenderer shimmerSR = shimmerObj.AddComponent<SpriteRenderer>();
            shimmerSR.sprite = BiomePropsFactory.CreateRiverShimmerSprite();
            shimmerSR.sortingOrder = 2;

            // Ponte de madeira com piso transitável no topo (todas as vigas e pilares ficam ABAIXO dos pneus da bicicleta!)
            GameObject bridgeObj = new GameObject("PonteMadeira");
            bridgeObj.transform.SetParent(riverGroup.transform, false);
            bridgeObj.transform.localPosition = Vector3.zero;
            SpriteRenderer bridgeSR = bridgeObj.AddComponent<SpriteRenderer>();
            bridgeSR.sprite = BiomePropsFactory.CreateWoodenBridgeSprite();
            bridgeSR.sortingOrder = 3;

            // Carvalhos ilustrados, arbustos, pedras musgosas e placas nas margens atrás do meio-fio da estrada
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(bridgeCenterX - 8.2f, WorldDepth.WorldTreeY, 0f), 0.95f, WorldDepth.WorldTreesBehindTrail, 0.9f);
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(bridgeCenterX + 8.4f, WorldDepth.WorldTreeY, 0f), 0.92f, WorldDepth.WorldTreesBehindTrail, 0.9f);
            SpawnProp(p, BiomePropsFactory.CreateMossyStonesClusterSprite(), new Vector3(bridgeCenterX - 6.0f, -2.39f, 0f), 0.94f, 1);
            SpawnProp(p, BiomePropsFactory.CreateMossyLogAndFernsSprite(), new Vector3(bridgeCenterX + 6.4f, -2.39f, 0f), 0.92f, 1);
            SpawnProp(p, BiomePropsFactory.CreateDirectionalTrailSignSprite(1), new Vector3(s + 2.4f, -2.38f, 0f), 0.94f, 1);
            SpawnSwayingProp(p, BiomePropsFactory.CreateForestBushSprite(), new Vector3(s + 34.8f, -2.38f, 0f), 0.90f, -1, 1.2f);
            SpawnMeadowFlowers(seg, p, s, seg.index + 2);

            // Vida na água (peixes em pool saltando + correnteza + balanço leve da madeira)
            riverGroup.AddComponent<LivingRiverFeature>().Setup(shimmerObj.transform, bridgeObj.transform);

            // Bloqueia obstáculos sobre a ponte e nas cabeceiras (segurança)
            blocked.Add((bridgeCenterX - 8.5f, bridgeCenterX + 8.5f));

            // Coluna de água garantida na Região do Rio (s + 8.5f, bem antes da ponte em s + 22f)!
            hasWater = SpawnWaterColumn(seg, p, s + 8.5f, blocked);

            // Animais espaçados após a ponte (Onça-Pintada, Chimpanzé, Castor e Quati) com >12m de respiro!
            if (seg.index % 2 == 1)
            {
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Onca, "Onça-Pintada", 3, s + 32.5f, blocked);
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Chimpanze, "Chimpanzé", 3, s + 44.0f, blocked);
            }
            else
            {
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Castor, "Castor", 3, s + 32.5f, blocked);
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Quati, "Quati", 3, s + 44.0f, blocked);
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

            // Carvalhos imponentes da mata atrás do meio-fio da trilha
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 12f, WorldDepth.WorldTreeY, 0f), 0.98f, WorldDepth.WorldTreesBehindTrail, 0.9f);
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 35f, WorldDepth.WorldTreeY, 0f), 0.94f, WorldDepth.WorldTreesBehindTrail, 0.9f);

            // Vegetação densa e elementos de descoberta da floresta
            SpawnSwayingProp(p, BiomePropsFactory.CreateForestBushSprite(), new Vector3(s + 2.6f, -2.38f, 0f), 0.94f, -1, 1.2f);
            SpawnProp(p, BiomePropsFactory.CreateAnimalBurrowSprite(), new Vector3(s + 10.6f, -2.39f, 0f), 0.95f, 1);
            SpawnProp(p, BiomePropsFactory.CreateDirectionalTrailSignSprite(seg.index), new Vector3(s + 16.4f, -2.38f, 0f), 0.94f, 1);
            SpawnProp(p, BiomePropsFactory.CreateMossyLogAndFernsSprite(), new Vector3(s + 21.8f, -2.39f, 0f), 0.95f, 1);
            SpawnProp(p, BiomePropsFactory.CreateBirdhousePostSprite(), new Vector3(s + 31.2f, -2.38f, 0f), 0.94f, 1);
            SpawnProp(p, BiomePropsFactory.CreateGlowingMushroomSprite(), new Vector3(s + 37.8f, -2.40f, 0f), 0.92f, 1);
            SpawnProp(p, BiomePropsFactory.CreateMossyStonesClusterSprite(), new Vector3(s + 43.4f, -2.39f, 0f), 0.92f, 1);
            SpawnMeadowFlowers(seg, p, s, seg.index + 3);

            // Animais espaçados na Trilha da Floresta (Chimpanzé, Tigre, Onça-Pintada, Lobo e Esquilo) com amplo respiro!
            if (seg.index % 2 == 0)
            {
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Chimpanze, "Chimpanzé", 3, s + 9.0f, blocked);
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Tigre, "Tigre", 3, s + 24.5f, blocked);
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Esquilo, "Esquilo", 4, s + 40.5f, blocked);
            }
            else
            {
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Onca, "Onça-Pintada", 3, s + 9.0f, blocked);
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Lobo, "Lobo", 4, s + 24.5f, blocked);
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Ourico, "Ouriço", 2, s + 40.5f, blocked);
            }

            // Apenas 1 obstáculo natural seguro e distante dos animais
            TrySpawnSafeObstacle(p, TrailObstacle.ObstacleKind.Tronco, s + 32.5f, blocked, obstacles);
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

            // Chalés enxaimel ilustrados espaçados harmoniosamente ao longo do meio-fio (-2.36f) sem sobrepor bebedouro ou barraca
            SpawnProp(p, BiomePropsFactory.CreateVillageCottageSprite(seg.index), new Vector3(s + 7.5f, -2.36f, 0f), 1.0f, 1);
            SpawnProp(p, BiomePropsFactory.CreateVillageCottageSprite(seg.index + 1), new Vector3(s + 41.5f, -2.36f, 0f), 0.98f, 1);

            // Postes de ferro forjado com lanterna, guirlandas de bandeirolas e banco de praça
            SpawnProp(p, BiomePropsFactory.CreateVillageLampSprite(), new Vector3(s + 3.2f, -2.40f, 0f), 1.0f, 2);
            SpawnProp(p, BiomePropsFactory.CreateVillageLampSprite(), new Vector3(s + 21.0f, -2.40f, 0f), 1.0f, 2);
            SpawnProp(p, BiomePropsFactory.CreateVillageLampSprite(), new Vector3(s + 36.8f, -2.40f, 0f), 1.0f, 2);

            SpawnProp(p, BiomePropsFactory.CreateVillageBuntingSprite(), new Vector3(s + 12.1f, 0.12f, 0f), 1.0f, 2);
            SpawnProp(p, BiomePropsFactory.CreateVillageBuntingSprite(), new Vector3(s + 28.9f, 0.12f, 0f), 1.0f, 2);

            // Barraca da Cozinha garantida na Vila dos Viajantes (s + 15.5f)
            SpawnKitchenStation(seg, p, s + 15.5f, blocked);
            hasKitchen = true;

            // Banco de praça na área central (s + 25.0f)
            SpawnBench(p, s + 25.0f);

            // Bebedouro na praça da vila (s + 31.8f, livre de qualquer chalé!)
            if (segmentsSinceLastWater >= 1)
            {
                hasWater = SpawnWaterColumn(seg, p, s + 31.8f, blocked);
            }

            // Carvalho acolhedor e detalhes artesanais da praça da vila atrás do meio-fio
            SpawnSwayingProp(p, BiomePropsFactory.LoadGoldenOakTreeSprite(), new Vector3(s + 28.5f, WorldDepth.WorldTreeY, 0f), 0.94f, WorldDepth.WorldTreesBehindTrail, 0.9f);
            SpawnProp(p, BiomePropsFactory.CreateDirectionalTrailSignSprite(seg.index), new Vector3(s + 1.8f, -2.38f, 0f), 0.94f, 1);
            SpawnProp(p, BiomePropsFactory.CreatePicnicBasketAndCrateSprite(), new Vector3(s + 18.2f, -2.40f, 0f), 0.92f, 2);
            SpawnProp(p, BiomePropsFactory.CreateBirdhousePostSprite(), new Vector3(s + 22.8f, -2.38f, 0f), 0.94f, 1);
            SpawnMeadowFlowers(seg, p, s, seg.index + 4);

            // Moradores da Vila com Missões Aleatórias posicionados ao lado do banco e na saída da praça (sem sobreposição!)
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
            SpawnResident(seg, r1, s + 28.0f, blocked);

            // Animais da fazenda/vila bem espaçados (Porco, Vaca, Boi e Gato) sem sobrepor cozinha nem morador!
            SpawnAnimal(seg, (seg.index % 2 == 0) ? ParkSpriteFactory.AnimalKind.Porco : ParkSpriteFactory.AnimalKind.Vaca,
                (seg.index % 2 == 0) ? "Porco" : "Vaca", 2, s + 5.5f, blocked);
            SpawnAnimal(seg, (seg.index % 2 == 0) ? ParkSpriteFactory.AnimalKind.Boi : ParkSpriteFactory.AnimalKind.Gato,
                (seg.index % 2 == 0) ? "Boi" : "Gato da Praça", 2, s + 42.5f, blocked);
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
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 11f, WorldDepth.WorldTreeY, 0f), 0.96f, WorldDepth.WorldTreesBehindTrail, 0.9f);
            SpawnSwayingProp(p, BiomePropsFactory.LoadOakTreeSprite(), new Vector3(s + 47f, WorldDepth.WorldTreeY, 0f), 0.90f, WorldDepth.WorldTreesBehindTrail, 0.9f);
            SpawnSwayingProp(p, BiomePropsFactory.CreateMoonFlowerSprite(), new Vector3(s + 2.2f, -2.39f, 0f), 0.95f, 1, 1.3f);
            SpawnProp(p, BiomePropsFactory.CreateGlowingMushroomSprite(), new Vector3(s + 5.4f, -2.40f, 0f), 0.94f, 1);
            SpawnProp(p, BiomePropsFactory.CreateAnimalBurrowSprite(), new Vector3(s + 15.0f, -2.39f, 0f), 0.92f, 1);
            SpawnProp(p, BiomePropsFactory.CreateMossyLogAndFernsSprite(), new Vector3(s + 18.5f, -2.39f, 0f), 0.92f, 1);
            SpawnProp(p, BiomePropsFactory.CreateBirdhousePostSprite(), new Vector3(s + 30.8f, -2.38f, 0f), 0.94f, 1);
            SpawnSwayingProp(p, BiomePropsFactory.CreateMoonFlowerSprite(), new Vector3(s + 36.4f, -2.39f, 0f), 0.95f, 1, 1.3f);
            SpawnProp(p, BiomePropsFactory.CreateGlowingMushroomSprite(), new Vector3(s + 41.2f, -2.40f, 0f), 0.92f, 1);
            SpawnSwayingProp(p, BiomePropsFactory.CreateForestBushSprite(), new Vector3(s + 44.2f, -2.38f, 0f), 0.90f, -1, 1.2f);

            // Coruja pousada na relva seguida de folga ampla (>= 20m, > 12.5m após o raio de entrega) antes da rampa
            SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.CorujaNoturna, "Coruja", 3, s + 8.5f, blocked);
            if (seg.index % 2 == 0)
            {
                SpawnRampWithStars(seg, p, s + 29.5f, blocked);
            }
            else
            {
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Onca, "Onça-Pintada", 3, s + 26.0f, blocked);
                SpawnAnimal(seg, ParkSpriteFactory.AnimalKind.Tigre, "Tigre", 3, s + 43.0f, blocked);
            }
        }

        // ─── Helpers de Spawn + Regras de Segurança ──────────────────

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
            AddPropGroundShadow(go.transform, sp, sortOrder);
        }

        private void SpawnSwayingProp(Transform parent, Sprite sp, Vector3 pos, float scale, int sortOrder, float maxAngleDeg)
        {
            if (sp == null) return;
            GameObject go = new GameObject("PropVivo");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = sortOrder;
            AddPropGroundShadow(go.transform, sp, sortOrder);
            // Contraste atmosférico suave: arbustos atrás recebem véu leve; árvores-marco em WorldTreesBehindTrail mantêm cores vivas
            if (sortOrder < WorldDepth.WorldTreesBehindTrail)
            {
                sr.color = new Color(0.92f, 0.91f, 0.86f, 0.94f);
            }
            else if (sortOrder == WorldDepth.WorldTreesBehindTrail)
            {
                sr.color = new Color(0.98f, 0.98f, 0.95f, 1f);
            }
            GentleSway sway = go.AddComponent<GentleSway>();
            sway.maxAngleDeg = maxAngleDeg;
            sway.speed = Random.Range(1.3f, 2.0f);
        }

        private static void AddPropGroundShadow(Transform prop, Sprite sprite, int sortOrder)
        {
            if (prop == null || sprite == null) return;
            // Um contato elíptico comum assenta props pequenos e grandes no mesmo plano.
            float width = Mathf.Clamp(sprite.bounds.size.x * 0.70f, 0.65f, 2.8f);
            float height = Mathf.Clamp(sprite.bounds.size.x * 0.08f, 0.12f, 0.30f);
            BiomePropsFactory.AddContactShadow(prop, new Vector3(0f, 0.015f, 0f),
                new Vector2(width, height), sortOrder - 1);
        }

        private void CreateSlope(Transform parent, SlopeZone.SlopeType type, float xCenter, float length)
        {
            GameObject obj = new GameObject(type == SlopeZone.SlopeType.Subida ? "ZonaSubida" : "ZonaDescida");
            obj.transform.SetParent(parent, false);
            obj.transform.position = new Vector3(xCenter, -2.95f, 0f);
            obj.AddComponent<SlopeZone>().SetupSideTrail(type, new Vector2(length, 3.8f));
        }

        private void SpawnRampWithStars(TrackSegment seg, Transform parent, float rx, List<(float min, float max)> blocked)
        {
            rx = FindSafeRampX(seg, rx, blocked);
            if (float.IsNaN(rx)) return;

            GameObject rObj = new GameObject($"RampaSalto_{rx:F0}");
            rObj.transform.SetParent(parent, false);
            rObj.transform.position = new Vector3(rx, WorldDepth.PlayableGroundY + ComputeSegmentElevationAtX(seg, rx, out _), 0f);
            rObj.AddComponent<JumpRamp>().Setup();

            // Bloqueia obstáculos antes da rampa e em toda a área de aterrissagem
            blocked.Add((rx - 8f, rx + 10f));
            recentRampXs.Add(rx);

            for (int i = 0; i < 3; i++)
            {
                GameObject stObj = new GameObject($"EstrelaAr_{rx:F0}_{i}");
                stObj.transform.SetParent(parent, false);
                float sx = rx + 2.2f + i * 1.6f;
                float sy = -0.9f + ComputeSegmentElevationAtX(seg, sx, out _) + (i == 1 ? 0.55f : 0f);
                stObj.transform.position = new Vector3(sx, sy, 0f);
                stObj.AddComponent<AerialCollectible>().Setup(50);
            }
        }

        public bool TryGetNearestKitchenDeltaX(float playerX, out float signedDeltaX)
        {
            signedDeltaX = 0f;
            float bestAbs = float.MaxValue;
            bool found = false;
            for (int i = 0; i < ActiveKitchens.Count; i++)
            {
                KitchenStation ks = ActiveKitchens[i];
                if (ks == null) continue;
                float kx = ks.transform.position.x;
                if (kx < MinSafeBacktrackX) continue;
                float delta = kx - playerX;
                float abs = Mathf.Abs(delta);
                if (abs < bestAbs)
                {
                    bestAbs = abs;
                    signedDeltaX = delta;
                    found = true;
                }
            }
            return found;
        }

        public string GetKitchenGuidanceText(float playerX)
        {
            if (TryGetNearestKitchenDeltaX(playerX, out float deltaX))
            {
                if (Mathf.Abs(deltaX) <= 4.5f) return "na Cozinha aqui";
                return deltaX < 0f ? "na Cozinha atrás" : "na Cozinha à frente";
            }
            return "na Cozinha à frente";
        }

        private void SpawnKitchenStation(TrackSegment seg, Transform parent, float kx, List<(float min, float max)> blocked, float elev = 0f)
        {
            // Caminhinho de terra curvo ligando a trilha principal (-3.48) até a base assentada da Barraca (-2.38)
            GameObject pathObj = new GameObject($"CaminhoBarraca_{kx:F0}");
            pathObj.transform.SetParent(parent, false);
            pathObj.transform.position = new Vector3(kx - 0.16f, -3.48f + elev, 0.02f);
            pathObj.transform.localScale = new Vector3(1.22f, 0.78f, 1f);
            SpriteRenderer pathSR = pathObj.AddComponent<SpriteRenderer>();
            pathSR.sprite = BiomePropsFactory.CreateKitchenDirtPathSprite();
            pathSR.sortingOrder = WorldDepth.RoadSurface + 1;

            GameObject kObj = new GameObject($"BarracaCozinha_{kx:F0}");
            kObj.transform.SetParent(parent, false);
            // Assentada firmemente na borda superior da relva (-2.38f), nunca flutuando nem tangenciando a roda traseira
            kObj.transform.position = new Vector3(kx, WorldDepth.BackgroundStructureY + elev, 0f);
            KitchenStation station = kObj.AddComponent<KitchenStation>();
            station.Setup();
            if (seg != null) seg.kitchens.Add(station);
            ActiveKitchens.Add(station);

            // Vasos rústicos de cerâmica e lavandas agrupados na margem esquerda da barraca (como na referência!)
            SpawnProp(parent, BiomePropsFactory.CreateSideClayPotsClusterSprite(),
                new Vector3(kx - 2.04f, WorldDepth.BackgroundStructureY - 0.06f + elev, 0f), 1.02f, WorldDepth.PropsBehindTrail + 1);
            blocked.Add((kx - 5f, kx + 5f));
        }

        private void SpawnBench(Transform parent, float xPos, bool withShadeTree = true, bool goldenTree = false)
        {
            if (withShadeTree)
            {
                Sprite shadeTree = goldenTree
                    ? BiomePropsFactory.LoadGoldenOakTreeSprite()
                    : BiomePropsFactory.LoadOakTreeSprite();
                SpawnSwayingProp(parent, shadeTree,
                    new Vector3(xPos + 0.65f, WorldDepth.WorldTreeY, 0f),
                    goldenTree ? 0.98f : 0.92f,
                    WorldDepth.WorldTreesBehindTrail,
                    0.75f);
            }

            GameObject go = new GameObject($"BancoPraca_{xPos:F0}");
            go.transform.SetParent(parent, false);
            // Assentado sob a copa da árvore na borda da relva (-2.38f), proporcional à barraca e à ciclista
            go.transform.position = new Vector3(xPos, WorldDepth.BackgroundStructureY, 0f);
            go.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = BiomePropsFactory.LoadParkBenchSprite();
            sr.sortingOrder = WorldDepth.PropsBehindTrail;
            sr.color = new Color(0.98f, 0.96f, 0.92f, 1f);
            BiomePropsFactory.AddContactShadow(go.transform, new Vector3(0f, 0.01f, 0f), new Vector2(2.10f, 0.25f), WorldDepth.PropsBehindTrail - 1);

            // Agrupa um tufo de flores na margem externa do banco
            SpawnSwayingProp(parent, BiomePropsFactory.CreateFlowerPatchSprite(goldenTree ? 1 : 0),
                new Vector3(xPos + 1.65f, WorldDepth.UpperVergeY, 0f), 0.84f, WorldDepth.PropsBehindTrail, 1.1f);
        }

        private bool SpawnWaterColumn(TrackSegment seg, Transform parent, float wx, List<(float min, float max)> blocked)
        {
            wx = FindSafeWaterX(seg, wx, blocked);
            if (float.IsNaN(wx)) return false;

            GameObject wObj = new GameObject($"ColunaAgua_{wx:F0}");
            wObj.transform.SetParent(parent, false);
            float elev = ComputeSegmentElevationAtX(seg, wx, out _);
            wObj.transform.position = new Vector3(wx, WorldDepth.UpperVergeY + elev, 0f);
            wObj.AddComponent<WaterColumn>().Setup();
            blocked.Add((wx - MinRampHazardSpacing, wx + MinRampHazardSpacing));
            recentWaterXs.Add(wx);
            return true;
        }

        private float FindSafeRampX(TrackSegment seg, float preferredX, List<(float min, float max)> blocked)
        {
            return FindNearestSafeEventX(seg, preferredX, 4f, candidate =>
            {
                if (IsInsideRiverSpan(seg, candidate)) return false;
                if (IsInsideHillSlope(seg, candidate)) return false;
                if (IsNearActiveAnimal(candidate, MinRampAnimalSpacing)) return false;
                if (IsNearAny(recentWaterXs, candidate, MinRampHazardSpacing)) return false;
                if (IsNearAny(recentRampXs, candidate, MinRampSpacing)) return false;
                return !IsInsideBlockedZone(candidate, blocked, 2f);
            });
        }

        private float FindSafeWaterX(TrackSegment seg, float preferredX, List<(float min, float max)> blocked)
        {
            return FindNearestSafeEventX(seg, preferredX, 4f, candidate =>
            {
                if (IsInsideRiverSpan(seg, candidate)) return false;
                if (IsInsideHillSlope(seg, candidate)) return false;
                if (IsNearActiveAnimal(candidate, MinRampHazardSpacing)) return false;
                if (IsNearAny(recentRampXs, candidate, MinRampHazardSpacing)) return false;
                if (IsNearAny(recentWaterXs, candidate, 18f)) return false;
                return !IsInsideBlockedZone(candidate, blocked, 2f);
            });
        }

        private float FindNearestSafeEventX(TrackSegment seg, float preferredX, float edgePadding, System.Func<float, bool> isSafe)
        {
            float minX = seg.startX + edgePadding;
            float maxX = seg.endX - edgePadding;
            float center = Mathf.Clamp(preferredX, minX, maxX);
            if (isSafe(center)) return center;

            for (float offset = 1f; offset <= SegmentLength; offset += 1f)
            {
                float left = center - offset;
                if (left >= minX && isSafe(left)) return left;
                float right = center + offset;
                if (right <= maxX && isSafe(right)) return right;
            }
            return float.NaN;
        }

        private static bool IsInsideBlockedZone(float x, List<(float min, float max)> blocked, float margin)
        {
            for (int i = 0; i < blocked.Count; i++)
                if (x >= blocked[i].min - margin && x <= blocked[i].max + margin)
                    return true;
            return false;
        }

        private bool IsNearActiveAnimal(float x, float radius)
        {
            for (int i = 0; i < ActiveAnimals.Count; i++)
            {
                ForestAnimal animal = ActiveAnimals[i];
                if (animal != null && Mathf.Abs(animal.transform.position.x - x) < radius)
                    return true;
            }
            return false;
        }

        private static bool IsNearAny(List<float> positions, float x, float radius)
        {
            for (int i = 0; i < positions.Count; i++)
                if (Mathf.Abs(positions[i] - x) < radius)
                    return true;
            return false;
        }

        private void PruneSafetyEventHistory(float playerX)
        {
            float cutoff = playerX - DespawnBehindDistance - 20f;
            recentRampXs.RemoveAll(x => x < cutoff);
            recentWaterXs.RemoveAll(x => x < cutoff);
        }

        private void SpawnAnimal(
            TrackSegment seg,
            ParkSpriteFactory.AnimalKind kind,
            string displayName,
            int meals,
            float xPos,
            List<(float min, float max)> blocked)
        {
            // Evita sobreposição com rampas, colunas de água, pontes, barracas da cozinha ou eventos já posicionados
            for (int i = 0; i < blocked.Count; i++)
            {
                if (xPos >= blocked[i].min - 2.0f && xPos <= blocked[i].max + 2.0f)
                {
                    return;
                }
            }

            // Mantém no mínimo 16 unidades entre pedidos e protege o espaço de rampas e bebedouros.
            for (int i = 0; i < ActiveAnimals.Count; i++)
            {
                ForestAnimal existing = ActiveAnimals[i];
                if (existing == null) continue;
                float dist = Mathf.Abs(existing.transform.position.x - xPos);
                if (dist < MinAnimalSpacing)
                {
                    return;
                }
            }
            if (IsNearAny(recentRampXs, xPos, MinRampAnimalSpacing) ||
                IsNearAny(recentWaterXs, xPos, MinRampHazardSpacing)) return;

            float hillElev = (seg.biome == BiomeType.Colinas) ? ComputeSegmentElevationAtX(seg, xPos, out _) : 0f;
            GameObject obj = new GameObject($"Animal_{displayName}_{seg.index}");
            obj.transform.SetParent(seg.root.transform, false);
            // Camada 4 (Regra de Posicionamento dos Animais): deslocados 15% a 20% mais para o fundo da pista (AnimalShoulderY = -2.55f),
            // na borda superior do caminho de terra onde encontra a grama, para a bicicleta passar diante deles sem colisão punitiva!
            float animalGroundY = kind == ParkSpriteFactory.AnimalKind.CorujaNoturna
                ? WorldDepth.UpperVergeY
                : WorldDepth.AnimalShoulderY;
            obj.transform.position = new Vector3(xPos, animalGroundY + hillElev, 0f);

            // Variação natural de tamanho para diferenciar os animais ambientais
            float scaleVar = 0.90f + ((Mathf.Abs(Mathf.RoundToInt(xPos * 10f)) + seg.index) % 4) * 0.055f;
            obj.transform.localScale = new Vector3(scaleVar, scaleVar, 1f);

            ForestAnimal a = obj.AddComponent<ForestAnimal>();
            a.Setup(kind, displayName, meals, foodSprites, happySp, crySp, tearSp, heartParticles);
            seg.animals.Add(a);
            ActiveAnimals.Add(a);

            if (a.isSquirrelSpecial && PrimarySquirrel == null)
            {
                // A cesta inicial contém nozes; o primeiro pedido do esquilo deve ser atendível sem desvio.
                a.SetInitialFoodOrder(FoodType.Nozes);
                PrimarySquirrel = a;
            }

            blocked.Add((xPos - MinAnimalSpacing * 0.5f, xPos + MinAnimalSpacing * 0.5f));
        }

        private void SpawnResident(
            TrackSegment seg,
            VillageResident.ResidentKind kind,
            float xPos,
            List<(float min, float max)> blocked)
        {
            GameObject obj = new GameObject($"Morador_{kind}_{seg.index}");
            obj.transform.SetParent(seg.root.transform, false);
            obj.transform.position = new Vector3(xPos, -2.42f, 0f);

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
            obObj.transform.position = new Vector3(candidateX, WorldDepth.PlayableGroundY, 0f);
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
            // Não sobrecarrega os 3 primeiros segmentos introdutórios nem segmentos já densos
            if (seg.index < 3) return;
            if (TrySpawnHedgehogStoryEvent(seg, biome, startX, blocked)) return;
            // Nem todo trecho precisa de uma missão: intervalos sem eventos deixam o passeio respirar.
            if (Random.value > 0.48f) return;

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

            float rawEx = startX + 31f;
            float ex = FindSafeUnblockedX(seg, rawEx, blocked, 6.5f);
            // Se mesmo após a busca o ponto ainda colidir com zona bloqueada (rampa, animal, ponte, água), pula o evento neste segmento!
            for (int i = 0; i < blocked.Count; i++)
            {
                if (ex >= blocked[i].min - 2.5f && ex <= blocked[i].max + 2.5f)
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
            blocked.Add((ex - 6.5f, ex + 6.5f));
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

            float eventX = startX + 35f;
            GameObject eventObject = new GameObject($"HistoriaOurico_{pm.Data.hedgehogStoryStage + 1}_{seg.index}");
            eventObject.transform.SetParent(seg.root.transform, false);
            eventObject.transform.position = new Vector3(eventX, -2.42f, 0f);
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

        private void SpawnDistanceSign(Transform parent, float xPos, float kmValue, float elev = 0f)
        {
            GameObject signObj = new GameObject($"PlacaKm_{kmValue:F1}");
            signObj.transform.SetParent(parent, false);
            signObj.transform.position = new Vector3(xPos, WorldDepth.UpperVergeY + 0.02f + elev, 0f);

            SpriteRenderer sr = signObj.AddComponent<SpriteRenderer>();
            sr.sprite = BiomePropsFactory.CreateDistanceSignSprite();
            sr.sortingOrder = WorldDepth.DistanceSign;
            BiomePropsFactory.AddContactShadow(signObj.transform, new Vector3(0f, 0.01f, 0f), new Vector2(0.85f, 0.18f), WorldDepth.PropsBehindTrail);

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
            tmp.sortingOrder = 4;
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
                case ParkSpriteFactory.AnimalKind.Boi:           return "Boi";
                case ParkSpriteFactory.AnimalKind.Vaca:          return "Vaca";
                case ParkSpriteFactory.AnimalKind.Porco:         return "Porco";
                case ParkSpriteFactory.AnimalKind.Chimpanze:     return "Chimpanzé";
                case ParkSpriteFactory.AnimalKind.Tigre:         return "Tigre";
                case ParkSpriteFactory.AnimalKind.Onca:          return "Onça-Pintada";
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
                case ParkSpriteFactory.AnimalKind.Boi:           return 3;
                case ParkSpriteFactory.AnimalKind.Vaca:          return 3;
                case ParkSpriteFactory.AnimalKind.Porco:         return 2;
                case ParkSpriteFactory.AnimalKind.Chimpanze:     return 3;
                case ParkSpriteFactory.AnimalKind.Tigre:         return 3;
                case ParkSpriteFactory.AnimalKind.Onca:          return 3;
                default:                                         return 3;
            }
        }
    }
}
