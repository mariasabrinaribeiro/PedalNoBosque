using System.Collections.Generic;
using UnityEngine;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Sistema de Composição em 4 Planos com Paralaxe Independente e Vida Ambiental (PEDAL NO BOSQUE):
    /// - Plano 1 (Fundo Distante): nuvens macias em paralaxe lenta (combinado com as montanhas de fundo a 0.25x);
    /// - Plano 2 (Fundo Intermediário — 0.48x): bosques de pinheiros, árvores frondosas, colinas e cachoeiras distantes;
    /// - Plano 3 (Plano de Interação — 1.00x): estrada, ponte integrada, animais, moradores e a menina;
    /// - Plano 4 (Primeiro Plano — 1.28x): samambaias, cogumelos, flores grandes e pedras/raízes passando perto da câmera;
    /// - Vida e Movimento: pássaros voando no céu, borboletas coloridas e pétalas/folhas ao vento!
    /// </summary>
    [DefaultExecutionOrder(20)]
    public class AmbientSceneryPolisher : MonoBehaviour
    {
        private class ParallaxProp
        {
            public Transform tr;
            public SpriteRenderer sr;
            public float screenBaseX; // Posição base em espaço de tela (uniformemente espaçada dentro de screenSpan)
            public float y;
            public float parallax;    // Deslocamento aparente relativo à câmera (0.06 céu .. 0.52 árvores .. 1.18 primeiro plano)
            public float screenSpan;  // Largura total da janela de reciclagem em espaço de tela (sem lacunas e sem acúmulo!)
            public int variantIndex;
            public bool isTreeLayer;
            public int lastCycle;
        }

        private class CloudItem
        {
            public Transform tr;
            public float baseScreenX;
            public float windOffset;
            public float speed;
            public float y;
        }

        private class BirdItem
        {
            public Transform tr;
            public float speed;
            public float baseY;
            public float phase;
            public float baseScale;
        }

        private class ButterflyItem
        {
            public Transform tr;
            public SpriteRenderer sr;
            public float offsetX;
            public float baseY;
            public float phase;
            public float speed;
        }

        private class MoteItem
        {
            public Transform tr;
            public SpriteRenderer sr;
            public Vector2 velocity;
            public float phase;
            public float baseScale;
        }

        private Camera cam;
        private readonly List<CloudItem> clouds = new List<CloudItem>();
        private readonly List<ParallaxProp> distantForestProps = new List<ParallaxProp>();
        private readonly List<ParallaxProp> midgroundProps = new List<ParallaxProp>();
        private readonly List<ParallaxProp> nearTreeProps = new List<ParallaxProp>();
        private readonly List<ParallaxProp> foregroundProps = new List<ParallaxProp>();
        private readonly List<BirdItem> birds = new List<BirdItem>();
        private readonly List<ButterflyItem> butterflies = new List<ButterflyItem>();
        private readonly List<MoteItem> motes = new List<MoteItem>();

        private Sprite cloudSprite = null;
        private Sprite birdSprite;
        private Sprite butterflySprite;
        private Sprite moteSprite;
        private Sprite petalSprite;

        private BiomeType activeBiome = BiomeType.CampoFlorido;
        private Color currentMoteColor = new Color(1f, 0.96f, 0.72f, 0.72f);

        public void Initialize(Camera targetCamera)
        {
            cam = targetCamera;
            birdSprite = CreateBirdSprite();
            butterflySprite = CreateButterflySprite();
            moteSprite = CreateGlowMoteSprite();
            petalSprite = CreatePetalSprite();

            // Nuvens móveis separadas desativadas: bg_floresta.png já traz nuvens ilustradas no céu
            // e, como céu e montanhas estão no mesmo sprite opaco, nuvens separadas passam por cima das montanhas.
            // Removidas as árvores semi-transparentes (FlorestaDistante / FundoIntermediario)
            BuildNearTreesLayer();
            BuildForegroundLayer();
            BuildFlyingBirds();
            BuildButterflies();
            BuildAtmosphericMotes();
        }

        public void SetBiome(BiomeType biome)
        {
            activeBiome = biome;
        }

        private void BuildSkyClouds()
        {
            float[] cloudOffsets = { -19.5f, -10.8f, -1.2f, 8.6f, 17.8f };
            float[] cloudHeights = { 3.65f, 4.20f, 3.35f, 4.10f, 3.55f };
            float[] cloudScales = { 0.92f, 1.18f, 0.82f, 1.08f, 0.96f };
            for (int i = 0; i < cloudOffsets.Length; i++)
            {
                GameObject cObj = new GameObject($"NuvemDistante_{i}");
                cObj.transform.SetParent(transform, false);
                float startX = cloudOffsets[i] + Random.Range(-0.9f, 0.9f);
                float y = cloudHeights[i] + Random.Range(-0.14f, 0.14f);
                cObj.transform.position = new Vector3(startX, y, 2f);
                float sc = cloudScales[i];
                cObj.transform.localScale = new Vector3(sc, sc * 0.84f, 1f);

                SpriteRenderer sr = cObj.AddComponent<SpriteRenderer>();
                sr.sprite = cloudSprite;
                sr.flipX = (i % 2 == 1);
                sr.color = new Color(1f, 0.995f, 0.985f, Random.Range(0.92f, 0.98f));
                sr.sortingOrder = WorldDepth.SkyClouds;

                clouds.Add(new CloudItem
                {
                    tr = cObj.transform,
                    baseScreenX = startX,
                    windOffset = 0f,
                    speed = Random.Range(0.06f, 0.12f),
                    y = y
                });
            }
        }

        /// <summary>Plano 1.5 — Floresta de Fundo (paralaxe 0.22x e 0.32x): dupla camada de bosques e colinas distantes com névoa atmosférica.</summary>
        private void BuildDistantForestLayer()
        {
            const int count = 8;
            const float screenSpacing = 7.8f;
            float totalScreenSpan = count * screenSpacing; // 62.4f
            for (int i = 0; i < count; i++)
            {
                // Subcamada mais distante (0.22x) com névoa azulada suave para profundidade extra nas colinas
                GameObject farGo = new GameObject($"ColinaBosqueDistante_{i}");
                farGo.transform.SetParent(transform, false);
                SpriteRenderer farSr = farGo.AddComponent<SpriteRenderer>();
                farSr.sprite = BiomePropsFactory.CreateMidgroundTreeClusterSprite(i + 2);
                farSr.flipX = (i % 2 == 0);
                farSr.sortingOrder = WorldDepth.DistantForest - 1;
                farSr.color = new Color(0.58f, 0.76f, 0.62f, 0.88f);
                float farY = WorldDepth.UpperVergeY + 0.14f + (i % 3) * 0.16f;
                float farScale = 0.24f + (i % 3) * 0.035f;
                farGo.transform.localScale = new Vector3(farScale * 1.28f, farScale, 1f);
                distantForestProps.Add(new ParallaxProp
                {
                    tr = farGo.transform,
                    sr = farSr,
                    screenBaseX = -totalScreenSpan * 0.5f + i * screenSpacing + 3.6f,
                    y = farY,
                    parallax = 0.22f,
                    screenSpan = totalScreenSpan,
                    variantIndex = i + 2,
                    isTreeLayer = false,
                    lastCycle = int.MinValue
                });

                GameObject go = new GameObject($"FlorestaDistante_{i}");
                go.transform.SetParent(transform, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = BiomePropsFactory.CreateMidgroundTreeClusterSprite(i);
                sr.flipX = (i % 2 == 1);
                sr.sortingOrder = WorldDepth.DistantForest; // Entre montanhas distantes (-20) e árvores intermediárias (-10)
                // Tonalidade verde-bosque coesa sem transparência fantasma sobre as colinas
                sr.color = new Color(0.54f, 0.74f, 0.56f, 0.95f);
                float y = WorldDepth.UpperVergeY + 0.02f + (i % 3) * 0.16f;
                float scale = 0.28f + (i % 3) * 0.04f;
                go.transform.localScale = new Vector3(scale * 1.15f, scale, 1f);
                distantForestProps.Add(new ParallaxProp
                {
                    tr = go.transform,
                    sr = sr,
                    screenBaseX = -totalScreenSpan * 0.5f + i * screenSpacing,
                    y = y,
                    parallax = WorldDepth.ParallaxDistantForest,
                    screenSpan = totalScreenSpan,
                    variantIndex = i,
                    isTreeLayer = false,
                    lastCycle = int.MinValue
                });
            }
        }

        /// <summary>Plano 2 — Árvores Intermediárias (paralaxe 0.55x): bosques e árvores variadas atrás da estrada.</summary>
        private void BuildMidgroundLayer()
        {
            const int count = 7;
            const float screenSpacing = 9.0f;
            float totalScreenSpan = count * screenSpacing; // 63.0f
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject($"FundoIntermediario_{i}");
                go.transform.SetParent(transform, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                // No plano intermediário, use massas menores de bosque. O carvalho recortado
                // tem tronco e raízes muito detalhados para esta distância e parecia colado à pista.
                sr.sprite = BiomePropsFactory.CreateMidgroundTreeClusterSprite(i);
                sr.sortingOrder = WorldDepth.MidgroundTrees;
                sr.color = new Color(0.66f, 0.82f, 0.64f, 0.92f);
                float y = WorldDepth.UpperVergeY - 0.08f + 0.045f * (i % 3);
                float scale = 0.31f + (i % 3) * 0.035f;
                go.transform.localScale = new Vector3(scale, scale * (0.94f + (i % 2) * 0.08f), 1f);
                midgroundProps.Add(new ParallaxProp
                {
                    tr = go.transform,
                    sr = sr,
                    screenBaseX = -totalScreenSpan * 0.5f + i * screenSpacing,
                    y = y,
                    parallax = WorldDepth.ParallaxMidgroundTrees,
                    screenSpan = totalScreenSpan,
                    variantIndex = i + 1,
                    isTreeLayer = true,
                    lastCycle = int.MinValue
                });
            }
        }

        /// <summary>Plano 2.5 — Árvores Próximas: carvalhos ilustrados 100% fixos no solo (parallax 1.00x) com variação orgânica de porte e profundidade.</summary>
        private void BuildNearTreesLayer()
        {
            float[] screenOffsets = { -35.5f, -18.2f, -3.4f, 14.6f, 30.8f };
            float[] treeScales    = {  0.72f,  0.86f,  0.76f, 0.90f, 0.74f };
            float[] aspectRatios  = {  0.98f,  1.06f,  0.96f, 1.04f, 1.00f };
            float[] groundYs      =
            {
                WorldDepth.WorldTreeY + 0.06f,
                WorldDepth.WorldTreeY + 0.12f,
                WorldDepth.WorldTreeY + 0.04f,
                WorldDepth.WorldTreeY + 0.14f,
                WorldDepth.WorldTreeY + 0.07f
            };
            const float totalScreenSpan = 76f;

            for (int i = 0; i < screenOffsets.Length; i++)
            {
                GameObject go = new GameObject($"ArvoreOrganica_{i}");
                go.transform.SetParent(transform, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = BiomePropsFactory.LoadOakTreeSprite();
                sr.flipX = (i == 1 || i == 3);
                bool slightlyBack = (i == 1 || i == 3);
                sr.sortingOrder = WorldDepth.ComputeYSortOrder(
                    groundYs[i],
                    tieBreakerOffset: -5,
                    minOrder: WorldDepth.RoadSurface + 1,
                    maxOrder: WorldDepth.HillAndFenceSurface - 1);
                sr.color = slightlyBack
                    ? new Color(0.93f, 0.97f, 0.92f, 1f)
                    : (i % 2 == 0 ? Color.white : new Color(0.97f, 0.99f, 0.96f, 1f));

                float sc = treeScales[i];
                go.transform.localScale = new Vector3(sc, sc * aspectRatios[i], 1f);

                // Sombra de contato proporcional assentada na grama atrás do meio-fio (nunca invade a estrada)
                int shadowOrder = Mathf.Max(WorldDepth.RoadSurface + 1, sr.sortingOrder - 1);
                BiomePropsFactory.AddContactShadow(go.transform, new Vector3(0f, 0.02f, 0f), new Vector2(2.10f, 0.30f), shadowOrder);

                GentleSway sway = go.AddComponent<GentleSway>();
                sway.maxAngleDeg = 1.15f;
                sway.speed = Random.Range(0.85f, 1.25f);

                nearTreeProps.Add(new ParallaxProp
                {
                    tr = go.transform,
                    sr = sr,
                    screenBaseX = screenOffsets[i],
                    y = groundYs[i],
                    parallax = WorldDepth.ParallaxWorldLocked, // 1.00x fixo no mundo: troncos e sombras nunca andam sobre o gramado!
                    screenSpan = totalScreenSpan,
                    variantIndex = i,
                    isTreeLayer = false, // Mantém sprite estável ao ir e voltar (sem piscar nem trocar forma no meio do passeio)
                    lastCycle = 0
                });
            }
        }

        /// <summary>Plano 4 — Vegetação de Primeiro Plano: desativada para evitar canteiros cartunescos deslizando soltos sobre o solo pixel art.</summary>
        private void BuildForegroundLayer()
        {
            // A faixa inferior já é preenchida continuamente em pixel art com pequenos tufos fixos em EstradaFisica_*.
            // Evitamos instanciar adesivos de flores/samambaias borradas em 1.18x deslizando sobre o gramado.
        }

        private void BuildFlyingBirds()
        {
            float[] birdXs = { -11.5f, -4.8f, 2.6f, 9.4f, 15.2f };
            float[] birdYs = { 2.65f, 3.25f, 2.35f, 3.10f, 2.55f };
            for (int i = 0; i < birdXs.Length; i++)
            {
                GameObject bObj = new GameObject($"PassaroCeu_{i}");
                bObj.transform.SetParent(transform, false);
                float y = birdYs[i] + Random.Range(-0.18f, 0.18f);
                bObj.transform.position = new Vector3(birdXs[i], y, 0f);
                float sc = Random.Range(0.42f, 0.64f);
                bObj.transform.localScale = new Vector3(sc, sc, 1f);

                SpriteRenderer sr = bObj.AddComponent<SpriteRenderer>();
                sr.sprite = birdSprite;
                sr.color = new Color(0.24f, 0.30f, 0.38f, 0.54f);
                sr.sortingOrder = WorldDepth.SkyBirds;

                birds.Add(new BirdItem
                {
                    tr = bObj.transform,
                    speed = Random.Range(0.95f, 1.55f),
                    baseY = y,
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    baseScale = sc
                });
            }
        }

        private void BuildButterflies()
        {
            Color[] colors =
            {
                new Color(1f, 0.76f, 0.24f, 0.95f),
                new Color(1f, 0.46f, 0.76f, 0.95f),
                new Color(0.46f, 0.84f, 1f, 0.95f),
                new Color(0.98f, 0.56f, 0.28f, 0.95f)
            };

            for (int i = 0; i < 6; i++)
            {
                GameObject bfObj = new GameObject($"Borboleta_{i}");
                bfObj.transform.SetParent(transform, false);
                float sc = 0.48f + (i % 3) * 0.07f;
                bfObj.transform.localScale = new Vector3(sc, sc, 1f);

                SpriteRenderer sr = bfObj.AddComponent<SpriteRenderer>();
                sr.sprite = butterflySprite;
                sr.color = colors[i % colors.Length];
                sr.sortingOrder = WorldDepth.FirefliesAndSunMotes;

                butterflies.Add(new ButterflyItem
                {
                    tr = bfObj.transform,
                    sr = sr,
                    offsetX = -8f + i * 4.6f,
                    baseY = Random.Range(-1.7f, -0.55f),
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    speed = Random.Range(0.6f, 1.15f)
                });
            }
        }

        private void BuildAtmosphericMotes()
        {
            // Reduzido para 8 partículas leves para manter a cena limpa e destacar a protagonista
            for (int i = 0; i < 8; i++)
            {
                bool isPetal = (i % 2 == 0);
                GameObject mObj = new GameObject($"Atmosfera_{i}");
                mObj.transform.SetParent(transform, false);
                // Confinadas à altura das copas/prado (Y de 0.3 a 2.1), sem pontos isolados no céu sobre as montanhas
                mObj.transform.position = new Vector3(Random.Range(-10f, 12f), Random.Range(0.3f, 2.1f), 0f);
                float sc = isPetal ? Random.Range(0.24f, 0.40f) : Random.Range(0.18f, 0.32f);
                mObj.transform.localScale = new Vector3(sc, sc, 1f);

                SpriteRenderer sr = mObj.AddComponent<SpriteRenderer>();
                sr.sprite = isPetal ? petalSprite : moteSprite;
                sr.sortingOrder = 4; // Atrás da protagonista (camada 10), garantindo nitidez total
                sr.color = currentMoteColor;

                motes.Add(new MoteItem
                {
                    tr = mObj.transform,
                    sr = sr,
                    velocity = new Vector2(Random.Range(-1.0f, -0.35f), Random.Range(-0.2f, 0.12f)),
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    baseScale = sc
                });
            }
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            float camX = cam.transform.position.x;

            Color targetTint = GetBiomeParticleColor(activeBiome);
            currentMoteColor = Color.Lerp(currentMoteColor, targetTint, 2.5f * Time.deltaTime);

            // Plano 1: Nuvens suaves
            // Céu / Nuvens distantes: paralaxe mínima de 6% (0.06x) + brisa suave contínua (nunca dispara na frente das montanhas!)
            const float cloudSpan = 42f;
            const float cloudHalf = cloudSpan * 0.5f;
            for (int i = 0; i < clouds.Count; i++)
            {
                CloudItem c = clouds[i];
                c.windOffset += c.speed * Time.deltaTime;
                float rawCloud = c.baseScreenX - camX * 0.06f - c.windOffset;
                float screenOffset = Mathf.Repeat(rawCloud + cloudHalf, cloudSpan) - cloudHalf;
                float y = c.y + Mathf.Sin(Time.time * 0.4f + i) * 0.12f;
                c.tr.position = new Vector3(camX + screenOffset, y, 2f);
            }

            // Planos de Parallax unificados em espaço de tela (Mathf.Repeat O(1): zero lacunas, zero deriva acumulada,
            // zero deslizamento com a bicicleta parada, resposta imediata ao pedalar para frente ou para trás!)
            UpdateParallaxList(distantForestProps, camX);
            UpdateParallaxList(midgroundProps, camX);
            UpdateParallaxList(nearTreeProps, camX);
            UpdateParallaxList(foregroundProps, camX);

            // Pássaros voando no céu com batida de asas suave
            for (int i = 0; i < birds.Count; i++)
            {
                BirdItem b = birds[i];
                Vector3 p = b.tr.position;
                p.x += b.speed * Time.deltaTime;
                if (p.x > camX + 18f) p.x = camX - 16f - Random.Range(0f, 4f);
                if (p.x < camX - 20f) p.x = camX + 15f;
                p.y = b.baseY + Mathf.Sin(Time.time * 2.2f + b.phase) * 0.28f;
                b.tr.position = p;

                float wingFlap = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 7.5f + b.phase));
                b.tr.localScale = new Vector3(b.baseScale, b.baseScale * wingFlap, 1f);
            }

            // Borboletas com voo orgânico (curva em figura-8, inclinação natural e batida de asas suave)
            for (int i = 0; i < butterflies.Count; i++)
            {
                ButterflyItem bf = butterflies[i];
                float vx = Mathf.Cos(Time.time * 0.85f + bf.phase) * bf.speed;
                bf.offsetX += vx * Time.deltaTime;
                float x = camX + Mathf.Repeat(bf.offsetX + 12f, 24f) - 12f;
                float yWave = Mathf.Sin(Time.time * 3.1f + bf.phase) * 0.34f + Mathf.Cos(Time.time * 1.4f + bf.phase) * 0.14f;
                float y = bf.baseY + yWave;
                bf.tr.position = new Vector3(x, y, 0f);
                float flap = 0.28f + 0.72f * Mathf.Abs(Mathf.Sin(Time.time * 11.5f + bf.phase));
                float tilt = Mathf.Clamp(Mathf.Cos(Time.time * 3.1f + bf.phase) * 18f, -20f, 20f);
                bf.tr.localRotation = Quaternion.Euler(0f, 0f, tilt);
                bf.tr.localScale = new Vector3(0.46f * flap, 0.46f, 1f);
            }

            // Partículas atmosféricas (pétalas, folhas ao vento, brilhos)
            float windBoost = (activeBiome == BiomeType.Colinas) ? 2.1f : 1.0f;
            for (int i = 0; i < motes.Count; i++)
            {
                MoteItem m = motes[i];
                Vector3 p = m.tr.position;
                p.x += m.velocity.x * windBoost * Time.deltaTime;
                p.y += (m.velocity.y + Mathf.Sin(Time.time * 2.2f + m.phase) * 0.35f) * Time.deltaTime;

                if (p.x < camX - 13f) p.x = camX + 13f + Random.Range(0f, 3f);
                if (p.x > camX + 16f) p.x = camX - 12f;
                if (p.y < 0.25f) p.y = 2.05f;
                if (p.y > 2.20f) p.y = 0.35f;

                m.tr.position = p;
                m.tr.Rotate(0f, 0f, 42f * Time.deltaTime);

                float pulse = 0.85f + 0.25f * Mathf.Sin(Time.time * 3.0f + m.phase);
                m.tr.localScale = new Vector3(m.baseScale * pulse, m.baseScale * pulse, 1f);
                m.sr.color = currentMoteColor;
            }
        }

        private void UpdateParallaxList(List<ParallaxProp> list, float camX)
        {
            // Sistema único de paralaxe relativa à câmera (sem deriva acumulada e 100% reversível):
            // - Céu/Nuvens: 6% (0.06x)
            // - Montanhas e floresta distante (InfiniteTrackGenerator): 16% (0.16x)
            // - Árvores intermediárias: 52% (0.52x)
            // - Árvores próximas: 80% (0.80x)
            // - Estrada, pontes e objetos físicos (InfiniteTrackGenerator): 100% (1.00x fixos no mundo)
            // - Vegetação na borda inferior de primeiro plano: 118% (1.18x)
            for (int i = 0; i < list.Count; i++)
            {
                ParallaxProp item = list[i];
                float span = Mathf.Max(20f, item.screenSpan);
                float half = span * 0.5f;
                float raw = item.screenBaseX - camX * item.parallax;
                int cycle = Mathf.FloorToInt((raw + half) / span);
                float screenOffset = Mathf.Repeat(raw + half, span) - half;

                if (item.lastCycle == int.MinValue)
                {
                    item.lastCycle = cycle;
                }
                else if (cycle != item.lastCycle)
                {
                    item.lastCycle = cycle;
                    // Atualiza apenas a tonalidade atmosférica do bioma quando o item está bem fora do campo de visão,
                    // preservando o sprite original da árvore para evitar sumiços/trocas abruptas ao ir e voltar.
                    if (item.isTreeLayer && item.sr != null && Mathf.Abs(screenOffset) > half - 4f)
                    {
                        item.sr.color = GetTreeColorForBiome(activeBiome, item.parallax);
                    }
                }

                item.tr.position = new Vector3(camX + screenOffset, item.y, 0f);
            }
        }

        private static Color GetTreeColorForBiome(BiomeType biome, float parallax)
        {
            bool isNear = parallax > 0.6f;
            if (biome == BiomeType.BosqueDaLua)
            {
                return isNear
                    ? new Color(0.85f, 0.90f, 1f, 1f)
                    : new Color(0.68f, 0.76f, 0.92f, 0.85f);
            }
            if (biome == BiomeType.Colinas)
            {
                return isNear
                    ? new Color(0.96f, 0.99f, 0.94f, 1f)
                    : new Color(0.82f, 0.90f, 0.85f, 0.85f);
            }
            return isNear
                ? Color.white
                : new Color(0.78f, 0.87f, 0.83f, 0.85f);
        }

        private static Color GetBiomeParticleColor(BiomeType biome)
        {
            switch (biome)
            {
                case BiomeType.CampoFlorido:     return new Color(1f, 0.82f, 0.90f, 0.58f);
                case BiomeType.Colinas:          return new Color(0.88f, 0.98f, 0.62f, 0.80f);
                case BiomeType.RegiaoDoRio:      return new Color(0.68f, 0.94f, 1f, 0.78f);
                case BiomeType.TrilhaDaFloresta: return new Color(0.96f, 0.94f, 0.56f, 0.82f);
                case BiomeType.PequenaVila:      return new Color(1f, 0.88f, 0.52f, 0.82f);
                case BiomeType.BosqueDaLua:      return new Color(0.58f, 0.92f, 1f, 0.88f);
                default:                         return new Color(1f, 0.96f, 0.72f, 0.75f);
            }
        }

        // ─── Sprites Procedurais Suaves ──────────────────────────────

        private static Texture2D Blank(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            for (int i = 0; i < clear.Length; i++) clear[i] = Color.clear;
            tex.SetPixels(clear);
            return tex;
        }

        private static void SoftCircle(Texture2D tex, int cx, int cy, int r, Color col)
        {
            for (int y = cy - r; y <= cy + r; y++)
            {
                if (y < 0 || y >= tex.height) continue;
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || x >= tex.width) continue;
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / Mathf.Max(1f, r);
                    if (d <= 1f)
                    {
                        float a = col.a * Mathf.SmoothStep(1f, 0f, d * d);
                        Color existing = tex.GetPixel(x, y);
                        float outA = Mathf.Max(existing.a, a);
                        Color blended = Color.Lerp(existing, new Color(col.r, col.g, col.b, outA), a);
                        blended.a = outA;
                        tex.SetPixel(x, y, blended);
                    }
                }
            }
        }

        /// <summary>
        /// Nuvem 2D Cartoon/Storybook nítida em cel-shading (320x144, 68 PPU) com contorno suave
        /// azul-ardósia (#6EA5D4) harmonizado com as nuvens ilustradas de bg_floresta.png.
        /// </summary>
        private static Sprite CreateCloudSprite()
        {
            int w = 320, h = 144;
            Texture2D tex = Blank(w, h);
            Color outline = new Color(0.43f, 0.65f, 0.83f, 0.90f);
            Color shade   = new Color(0.84f, 0.93f, 1.00f, 0.98f);
            Color white   = new Color(0.99f, 0.995f, 1.00f, 1.00f);

            // Puffs da nuvem: (cx, cy, rx, ry)
            int[,] puffs =
            {
                {  78, 52, 46, 30 },
                { 140, 74, 58, 44 },
                { 204, 64, 48, 36 },
                { 252, 48, 38, 24 },
                { 164, 42, 96, 22 }
            };

            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float minD = 999f;
                    float minDInner = 999f;
                    for (int p = 0; p < puffs.GetLength(0); p++)
                    {
                        float dx = (x - puffs[p, 0]) / (float)puffs[p, 2];
                        float dy = (y - puffs[p, 1]) / (float)puffs[p, 3];
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d < minD) minD = d;

                        float dxI = (x - puffs[p, 0]) / (float)(puffs[p, 2] - 4);
                        float dyI = (y - (puffs[p, 1] + 5)) / (float)(puffs[p, 3] - 4);
                        float dI = Mathf.Sqrt(dxI * dxI + dyI * dyI);
                        if (dI < minDInner) minDInner = dI;
                    }

                    // Corte suave reto na base da nuvem estilo storybook
                    if (y < 24) continue;
                    if (y < 28 && minD <= 1.04f)
                    {
                        px[y * w + x] = outline;
                        continue;
                    }

                    if (minD <= 1.05f)
                    {
                        if (minD > 0.95f)
                        {
                            float edgeA = Mathf.Clamp01((1.05f - minD) / 0.10f);
                            px[y * w + x] = new Color(outline.r, outline.g, outline.b, outline.a * edgeA);
                        }
                        else if (minDInner <= 0.96f && y > 44)
                        {
                            px[y * w + x] = white;
                        }
                        else
                        {
                            px[y * w + x] = shade;
                        }
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 68f);
        }

        private static Sprite CreateBirdSprite()
        {
            int w = 48, h = 24;
            Texture2D tex = Blank(w, h);
            Color col = Color.white;
            for (int x = 4; x < 24; x++)
            {
                float t = (x - 4f) / 20f;
                int y = Mathf.RoundToInt(10f + Mathf.Sin(t * Mathf.PI) * 9f);
                for (int dy = -2; dy <= 1; dy++)
                    if (y + dy >= 0 && y + dy < h) tex.SetPixel(x, y + dy, col);
            }
            for (int x = 24; x < 44; x++)
            {
                float t = (x - 24f) / 20f;
                int y = Mathf.RoundToInt(10f + Mathf.Sin(t * Mathf.PI) * 9f);
                for (int dy = -2; dy <= 1; dy++)
                    if (y + dy >= 0 && y + dy < h) tex.SetPixel(x, y + dy, col);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 40f);
        }

        private static Sprite CreateButterflySprite()
        {
            int s = 36;
            Texture2D tex = Blank(s, s);
            SoftCircle(tex, 11, 22, 8, Color.white);
            SoftCircle(tex, 25, 22, 8, Color.white);
            SoftCircle(tex, 13, 13, 6, new Color(1f, 0.92f, 0.84f, 0.95f));
            SoftCircle(tex, 23, 13, 6, new Color(1f, 0.92f, 0.84f, 0.95f));
            for (int y = 10; y <= 26; y++)
            {
                tex.SetPixel(17, y, new Color(0.20f, 0.14f, 0.12f, 1f));
                tex.SetPixel(18, y, new Color(0.20f, 0.14f, 0.12f, 1f));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 44f);
        }

        private static Sprite CreateGlowMoteSprite()
        {
            int s = 32;
            Texture2D tex = Blank(s, s);
            SoftCircle(tex, 16, 16, 14, new Color(1f, 1f, 1f, 0.85f));
            SoftCircle(tex, 16, 16, 6, new Color(1f, 1f, 1f, 1f));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 42f);
        }

        private static Sprite CreatePetalSprite()
        {
            int s = 32;
            Texture2D tex = Blank(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - 16f) / 10f;
                    float ny = (y - 16f) / 6f;
                    if (nx * nx + ny * ny <= 1f)
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.92f));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 48f);
        }
    }
}
