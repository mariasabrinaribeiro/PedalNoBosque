using UnityEngine;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Padrão arquitetural único de Profundidade, Ordenação Visual (SortingOrder),
    /// Planos de Terreno (Y) e Fatores de Parallax para TODO o Pedal no Bosque.
    ///
    /// Elimina números mágicos espalhados entre scripts e garante coerência estrutural entre:
    /// 1. Renderização (Fundo Distante -> Intermediário -> Terreno -> Objetos Atrás -> Faixa Jogável -> Protagonista -> Primeiro Plano)
    /// 2. Física e Colisões (mesmo piso Y = PlayableGroundY para bicicleta, obstáculos, rampas, pontes e colinas)
    /// 3. Geração Procedural (zonas de exclusão e limites de margem consistentes em todos os 6 biomas).
    /// </summary>
    public static class WorldDepth
    {
        // ─── Planos Verticais Oficiais (Arquitetura em 5 Camadas) ────
        /// <summary>Camada 4 — Piso físico da bicicleta, pneus, obstáculos físicos, rampas, tablado da ponte e base das colinas.</summary>
        public const float PlayableGroundY = -3.45f;

        /// <summary>Camada 4 (Recuo 18% na borda superior da terra/grama) — Posição exclusiva dos animais para a bike passar diante deles sem colisão.</summary>
        public const float AnimalShoulderY = -2.55f;

        /// <summary>Camada 3 — Margem de grama imediatamente atrás do caminho de terra: placas, cercas, arbustos baixos, casinhas de pássaro e Coluna de Água.</summary>
        public const float UpperVergeY = -2.40f;

        /// <summary>Camada 2 — Estruturas grandes assentadas na borda da relva (Barraca da Cozinha e Bancos de Praça, firmes no chão e fora da pista).</summary>
        public const float BackgroundStructureY = -2.38f;

        /// <summary>Camada 2 — Base de árvores fixas no mundo ancoradas na margem superior de grama.</summary>
        public const float WorldTreeY = -2.34f;

        /// <summary>Camada 5 — Prado inferior à frente da pista (flores e tufos presos ao chão em 1.00x).</summary>
        public const float ForegroundEdgeY = -4.15f;

        // ─── Fatores de Parallax Oficiais (Referencial Único: camX) ──
        public const float ParallaxSkyClouds      = 0.04f; // Camada 1A: Céu e nuvens distantes
        public const float ParallaxMountains      = 0.12f; // Camada 1B: Montanhas nevadas ao fundo
        public const float ParallaxValleyMist     = 0.18f; // Camada 1C: Névoa atmosférica no pé das montanhas
        public const float ParallaxRollingHills   = 0.26f; // Camada 2A: Colinas verdes suaves do vale
        public const float ParallaxDistantForest  = 0.46f; // Camada 2B: Bosques distantes compactos (menores que as árvores da trilha)
        public const float ParallaxValleyIpes     = 0.42f; // Camada 2: Ipês floridos no vale (se reativados)
        public const float ParallaxMidgroundTrees = 0.48f; // Camada 2: Floresta de segundo plano
        public const float ParallaxNearTrees      = 0.62f; // Camada 3: Árvores atrás da margem da trilha
        public const float ParallaxWorldLocked    = 1.00f; // Camada 4: Trilha, chão, árvores grandes, barraca, flores e animais (1.00!)
        public const float ParallaxForeground     = 1.00f; // Camada 5 (chão/flores): anda junto com o chão e a bicicleta!
        public const float ParallaxFraming        = 1.12f; // Camada 5 (copa superior): moldura aérea suave no topo da tela

        // ─── Convenção Padronizada de SortingOrder ───────────────────
        // 1. FUNDO DISTANTE (-20..-12)
        public const int BgSky                 = -20;
        public const int SkyStars              = -19;
        public const int SkyMoon               = -19;
        public const int BgMountains           = -18;
        public const int ValleyMist            = -17;
        public const int WeatherRainbow        = -16;
        public const int SkyClouds             = -16;
        public const int SkySunBloom           = -16;
        public const int BgRollingHills        = -15;
        public const int DistantForest         = -12;
        public const int SkyBirds              = -11;

        // 2. FUNDO INTERMEDIÁRIO (-10..-7)
        public const int MidgroundTrees        = -10;
        public const int ValleyFloweringTrees  = -9;

        // 3. TERRENO E ELEMENTOS DE PISTA (-6..-1)
        public const int RoadSurface           = -6;
        public const int TrailCanopyShadows    = -5;
        public const int NearParallaxShadow    = -5;
        public const int NearParallaxTrees     = -4;
        public const int HillAndFenceSurface   = -2; // Encosta da colina + cerca rústica SEMPRE atrás da bicicleta e animais
        public const int WorldBushesBehind     = -1;

        // 4. OBJETOS FIXOS ATRÁS DA PROTAGONISTA (0..7)
        public const int WorldTreesBehindTrail = 0;  // Carvalhos de segmento/colina (acima da encosta -2, atrás de animais/bike)
        public const int RiverWater            = 1;
        public const int RiverShimmer          = 2;
        public const int PropsBehindTrail      = 2;  // Pedras decorativas, troncos musgosos, tocas, placas, flores, chalés
        public const int BridgeDeck            = 3;  // Tablado da ponte (abaixo das rodas da bicicleta!)
        public const int BenchAndFurniture     = 3;
        public const int DistanceSign          = 3;
        public const int JumpRamp              = 4;
        public const int DigSite               = 4;
        public const int InteractiveStations   = 5;  // Barraca da Cozinha, Coluna de Água, Eventos de Aventura, Peixes
        public const int AnimalsAndResidents   = 6;
        public const int ResidentProp          = 7;
        public const int PicnicBlanket         = 7;

        // 5. FAIXA JOGÁVEL: BICICLETA ESTACIONADA, OBSTÁCULOS FÍSICOS E PROTAGONISTA (8..11)
        public const int ParkedBikeShadow      = 8;
        public const int ParkedBike            = 8;
        public const int PlayableObstacle      = 9;  // Pedras/Troncos/Raízes FÍSICOS com colisão na pista
        public const int PlayerSortingGroup    = 10; // SortingGroup único da menina + bike + cesta + cachorrinho!

        // Ordens LOCAIS dentro do SortingGroup da protagonista (nunca intercalam com sprites externos!)
        public const int PlayerLocalShadow     = 0;
        public const int PlayerLocalBikeOrGirl = 1;
        public const int PlayerLocalBasket     = 2;
        public const int PlayerLocalPuppy      = 3;
        public const int PlayerLocalHeadlight  = 4;

        // 6. ÍCONES DE MUNDO, COLECIONÁVEIS E EFEITOS (12..16)
        public const int AnimalOrderBubble     = 12;
        public const int EventSparkle          = 12;
        public const int TrailCollectible      = 13;
        public const int WeatherMist           = 13;
        public const int AerialCollectible     = 14;
        public const int VolumetricGodRays     = 14;
        public const int PuppyMoodBubble       = 15;
        public const int FirefliesAndSunMotes  = 15;
        public const int WeatherRain           = 15;
        public const int FeedbackParticles     = 16;
        public const int FoodProjectile        = 16;

        // 7. PRIMEIRO PLANO ORNAMENTAL (17..18)
        public const int ForegroundBase        = 17; // Vegetação na borda inferior (118%)
        public const int ForegroundFraming     = 18; // Copa superior, cipós e samambaias de moldura (122%)
    }
}
