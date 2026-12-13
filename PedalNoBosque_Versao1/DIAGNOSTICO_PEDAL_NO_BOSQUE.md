# Diagnóstico Técnico e Auditoria — Pedal no Bosque (Versão 1)

Este documento apresenta a auditoria técnica do projeto **Pedal no Bosque (Versão 1)** (`PedalNoBosque_Versao1`), baseada na inspeção direta de cenas, scripts, prefabs/assets em `Resources/Floresta` e configurações de projeto (`ProjectSettings`).

> **Convenção de Evidência:** Todos os achados abaixo diferenciam **Problemas Comprovados** (observados diretamente no código-fonte, assets ou configurações) de **Hipóteses** (comportamentos prováveis que dependem de medição em Play Mode ou dispositivo Android).

---

## 1. Resumo Executivo da Arquitetura Atual

- **Cena ativa no Build (`ProjectSettings/EditorBuildSettings.asset`):** `Assets/Scenes/PedalNoBosque.unity`, contendo apenas a `Main Camera`. Toda a cena, HUD, mundo procedural, protagonista e sistemas são instanciados em runtime via `[RuntimeInitializeOnLoadMethod]` em `FlorestaSceneManager.AutoBootstrapOnForestScene()`.
- **Script central monolítico:** `Assets/Scripts/FlorestaBicicleta/FlorestaSceneManager.cs` possui **3.817 linhas** e concentra inicialização, câmera, HUD, painel da cozinha, lógica de desafios, Game Over, salvamento de cesta e loop de detecção de proximidade.
- **Compilação C#:** `Assembly-CSharp.csproj` compila sem erros ou avisos (`0 Erro(s)`, `0 Aviso(s)` via `dotnet build`).

---

## 2. Achados por Área (Comprovados vs. Hipóteses)

### 2.1 Enquadramento, Perspectiva e Câmera
- **Comprovado:** `FlorestaSceneManager.SetupCamera()` (linhas 291–296) fixa `orthographicSize = 4.25f` com câmera em `(3.35f, 0.42f, -10f)`. `LateUpdate()` (linhas 969–985) aplica `lookAhead = 3.35f` (frente) / `-1.65f` (ré) e `SmoothDamp`.
- **Comprovado:** `AmbientSceneryPolisher.cs` (linhas 94–96) desativou explicitamente as nuvens móveis (`BuildSkyClouds`) e as camadas `FlorestaDistante` / `FundoIntermediario` porque `bg_floresta.png` é um sprite opaco único contendo céu + nuvens + montanhas juntos. Isso impede paralaxe real de nuvens e faz o céu parecer estático.
- **Comprovado:** Existem assets de perspectiva incompatível na mesma pasta de recursos (`Assets/Resources/Floresta/girl_bike_topdown.png` junto de `girl_bike.png`), além de cenas e scripts legados de top-down (`Assets/Scripts/FlorestaTopDown/`).
- **Hipótese:** Em telas ultrawide mobile (20:9 / 21:9), `orthographicSize = 4.25f` pode cortar copas de árvores ou aproximar demais os balões de pedido do HUD superior, exigindo ajuste dinâmico por `aspect`.

### 2.2 Inconsistências Gráficas
- **Comprovado:** Mistura de estilos visuais incompatíveis:
  - Ilustrações pintadas/geradas em alta resolução em `Assets/Resources/Floresta/` (`abertura_bosque.png` 4,57 MB, `bg_floresta.png` 2,68 MB, `carvalho_bosque.png` 1,71 MB, `barraca_cozinha.png` 969 KB, `animal_urso.png` 973 KB).
  - Sprites procedurais gerados por código pixel-a-pixel em runtime via `new Texture2D` (`FlorestaSpriteFactory.cs`, `EcosystemSpriteFactory.cs`, `ParkSpriteFactory.cs`, `StorybookUISpriteFactory.cs`, `PuppyCompanionController.cs`).
  - Acessórios geométricos sobrepostos (`StyleAccessoriesFactory.cs`) como tiara, fitas e florzinhas nas rodas (`BikeGirlController.cs:204-244`).
- **Comprovado:** O projeto não possui pipeline unificado de **Pixel Art 2D** (mesmo `FilterMode.Bilinear` é usado em texturas procedurais, como em `PuppyCompanionController.cs:180`).

### 2.3 Objetos Sobrepostos ou Mal Posicionados
- **Comprovado:** A existência de `WorldIntegrityValidator.cs` (acionado via `F9`) confirma histórico recorrente de sobreposição entre: `PonteMadeira` vs. rodas da bicicleta, `PropVivo` invadindo a faixa transitável (`Y < -2.70`), animais com espaçamento `< 3.6m` e ordenação de `SortingOrder`.
- **Comprovado:** `ForestAnimal.cs` (linhas 586–605) implementa desvio reativo de balões por frame (`activeBubbleOwners`) para tentar evitar sobreposição de balões de pedido entre animais próximos.
- **Comprovado:** `KitchenPanel` (`640x490` px em referência `1280x720`, `FlorestaSceneManager.cs:2244-2249`) abre centralizado, cobrindo a protagonista e parte do cenário durante o preparo/abastecimento.

### 2.4 Movimentação da Bicicleta
- **Comprovado:** `BikeGirlController.cs` (linhas 22–25) define `slowSpeed = 9.0f`, `fastSpeed = 15.5f`, `reverseSpeed = -7.2f`, `acceleration = 28f`. A aceleração de `28f` faz a transição de parado para `9.0` ou `15.5` em ~0,3–0,5s, resultando em arrancadas bruscas para um jogo contemplativo.
- **Comprovado:** `BikeGirlController.UpdateVisualAnimation()` (linhas 1398–1433) simula pedalada apenas com `bob` vertical senoidal e `forwardLean` no `visualRoot`, sem animação de pernas/pedais ou rotação dos pneus da ilustração `girl_bike.png` (apenas os cubos decorativos `RearWheelFlowerHub` e `FrontWheelFlowerHub` giram).

### 2.5 Animações Artificiais do Cachorro
- **Comprovado (Cachorrinho na Cesta — `BikeGirlController.cs:1175-1228`):** Alterna sprites discretos (`GetBasketPuppyStateFrames`) somados a bobbing vertical senoidal e `Quaternion.Lerp`.
- **Comprovado (Cachorrinho a Pé — `BikeGirlController.cs:1262-1336`):** Posição X controlada por `Mathf.Lerp(smoothPuppyLocalX, desiredLocalX, 7.5f * Time.deltaTime)` ancorada na menina (`1.08f * facingDir + Mathf.Sin(...)`), com salto contínuo `puppyHop = Mathf.Abs(Mathf.Sin(Time.time * 13f)) * 0.11f` durante caminhada, gerando aparência de deslizamento/mola robótica.
- **Comprovado (Cachorrinho da Trilha — `ForestAnimal.cs:1152-1266`):** Rig de 3 partes (`dogBodyTr`, `dogHeadTr`, `dogTailTr`) movido por senoides de rotação e escala sem curvas de antecipação/peso.

### 2.6 Animais Estáticos, Comportamentos e Preferências Alimentares
- **Comprovado:** `ForestAnimal.UpdateAnimalBehaviorStateMachine()` (`ForestAnimal.cs:1288-1330`) anima a maioria das 14 espécies apenas com respiração por `localScale` senoidal (`breathAmp = 0.014f` a `0.022f`) e `flipX`. `Passarinhos`, `CorujaNoturna` e `FilhoteUrso` têm `canStep = false` (permanecem fixos no ponto).
- **Comprovado (Inadequação Alimentar e Educativa):** Em `ForestAnimal.GetSpeciesPreferredFoods()` (`ForestAnimal.cs:341-376`), animais silvestres pedem alimentos humanos ultraprocessados/inadequados:
  - `Esquilo`: `Nozes`, `Sementes`, **`Pipoca`**
  - `Guaxinim`: `Maca`, `Nozes`, **`Coxinha`**, **`Sanduiche`**
  - `Sapo`: **`Sementes`**, **`Doces`**, **`Suco`** (sapos são insetívoros/carnívoros)
  - `Raposa`: `Maca`, **`Sanduiche`**, **`Coxinha`**
  - `Quati`: `Maca`, `Mel`, **`Pipoca`**, `FrutasSilvestres`
  - `Gato`: **`Suco`**, **`Sanduiche`**, **`HotDog`**, **`Doces`**
  - `Lobo`: **`HotDog`**, **`Sanduiche`**, **`Coxinha`**, `Mel`

### 2.7 Sistema de Pedidos, Entregas, Inventário e Cozinha
- **Comprovado:** `BikeGirlController.maxBasketSize = 6` tipos (`BikeGirlController.cs:38`). Em `AddFoodToBasketSmart()` (linhas 275–296), se a cesta já tiver 6 tipos diferentes e o jogador adicionar um 7º, o método remove **todas as unidades** de um tipo existente (`foodBasket.RemoveAll(item => item == evictedFood)`).
- **Comprovado:** `FlorestaSceneManager.UpdateHUD()` (linhas 3305–3316) fecha a Cozinha automaticamente assim que o jogador tenta pedalar (`Mathf.Abs(player.currentSpeed) > 0.65f`), e `OnFoodDelivered()` (linhas 424–428) fecha todos os painéis após alimentar.
- **Comprovado:** `RestockLowKitchenItems()` (`FlorestaSceneManager.cs:2723-2735`) reabastece automaticamente qualquer item da cozinha com `< 6` para `12` sempre que a cozinha abre, esvaziando a necessidade de planejamento de estoque.
- **Comprovado:** Existe regra punitiva de Game Over por passar `18` animais seguidos ou ficar `3600s` sem alimentar (`FlorestaSceneManager.cs:178-181, 835-862`), conflitante com a experiência relaxante.

### 2.8 Poluição Visual na Interface
- **Comprovado:** `FlorestaSceneManager.BuildHUD()` instancia simultaneamente no `GameplayHudRoot`: `TopLeftOrderCard`, `BtnAbrirCozinha`, `BtnComida` (Entregar), `RegionBanner`, `WeatherPill`, `MessagePlate`, `DiscoveryCard`, `MobileTouchHintPill`, `BtnCavar`, `BtnEventoAventura`, `ContextActionRow`, além de `DiscoveryBookAndWorkshopUI` e `ForestActivitiesUI` — gerando competição por atenção no topo e no centro da tela.

### 2.9 Desempenho no Android e Arquitetura
- **Comprovado (Sem Object Pooling de Segmentos):** `InfiniteTrackGenerator.UpdateSegments()` (linhas 313–354) e `UpdateBackgroundTiles()` (linhas 258, 302) destroem GameObjects (`Destroy(old.root)`, `Destroy(bgTiles[idx])`, `Destroy(roadTiles[idx])`) e instanciam novos continuamente durante o passeio.
- **Comprovado (Alocação de Texturas em Runtime):** `FlorestaSpriteFactory.cs` (6 chamadas `new Texture2D`), `EcosystemSpriteFactory.cs` e `ParkSpriteFactory.cs` geram texturas em CPU no `Start()`.
- **Comprovado (Peso de Assets em `Resources/Floresta`):** Texturas de fundo e personagens chegam a 4,57 MB (`.png` descomprimido na memória ao carregar via `Resources.Load`), e 9 músicas `.mp3` somam ~35 MB em `Resources/Floresta/Audio/`.
- **Comprovado (Configurações Android):** `ProjectSettings.asset` usa `scriptingBackend: 1` (IL2CPP), `AndroidMinSdkVersion: 24`, `AndroidMinifyRelease: 0` (sem stripping de código gerenciado/R8), `AndroidMTRendering: 1`.
- **Comprovado (Sistemas Duplicados / Acoplamento):** 16 scripts de `FlorestaBicicleta` importam `using FlorestaTopDown;` para acessar `FoodTypes`, `ParkSpriteFactory`, `KitchenStation` e `WaterColumn`. Além disso, 4 scripts de diagnóstico/piloto (`ValeDasFloresCinematicPilot`, `WorldIntegrityValidator`, `TerrainGeometryDiagnostics`, `DiagnosticTrackScene`) são adicionados e atualizados em produção no `Start()` de `FlorestaSceneManager.cs:239-256`.
- **Hipótese:** Em dispositivos Android com 2–3 GB de RAM, o pico de memória das texturas + sprites procedurais + destruição/instanciação de segmentos pode causar engasgos (GC spikes) a cada 48m (`SegmentLength = 48f`) e risco de OOM em sessões longas.
