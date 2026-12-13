# Roadmap de Desenvolvimento — Pedal no Bosque (Versão 1)

Este roadmap organiza todas as correções e evoluções em **5 níveis de prioridade (P0 a P4)**, respeitando a preservação do `SaveSystem`, das funcionalidades existentes (`Jogar`, `Continuar`, `Pausar`, `Configurações`) e a estabilidade do projeto.

---

## P0 — Problemas Críticos de Funcionamento

### P0.1 — Desacoplar e Blindar Ciclos de Diagnóstico e Game Over Punitivo
- **Problema identificado:** Scripts de diagnóstico (`DiagnosticTrackScene`, `TerrainGeometryDiagnostics`, `WorldIntegrityValidator`) rodam sempre no `Start()` de produção, e existe regra de Game Over por passar 18 animais ou 1h sem alimentar, conflitante com a proposta cozy.
- **Causa técnica:** `FlorestaSceneManager.Start()` (linhas 246–260) instancia validadores sem `#if UNITY_EDITOR || DEVELOPMENT_BUILD`; `UpdateAnimalFeedingGameOverCheck()` (linhas 748–863) dispara `TriggerHungerGameOver`.
- **Solução proposta:** Restringir validadores de desenvolvimento a `UNITY_EDITOR || DEVELOPMENT_BUILD` (mantendo `F9` para QA) e converter o alerta de fome dos animais em lembrete acolhedor opcional (sem Game Over punitivo no modo exploração livre).
- **Scripts/Prefabs envolvidos:** `FlorestaSceneManager.cs`, `WorldIntegrityValidator.cs`, `TerrainGeometryDiagnostics.cs`, `DiagnosticTrackScene.cs`.
- **Dependências:** Nenhuma.
- **Complexidade:** Baixa.
- **Risco de regressão:** Baixo (validar que `VerticalSliceValidator.cs` não dependa do fluxo antigo).
- **Critérios objetivos de aceitação:** Em build Release, `DiagnosticTrackScene` não executa; pedalar por 20+ animais sem entregar não encerra a sessão com tela de Game Over.
- **Teste (Play Mode e Android):** Rodar Play Mode passando 20 animais; testar build Android Development e Release.
- **Estratégia de reversão:** Reverter flag/condicional em `FlorestaSceneManager.cs`.

### P0.2 — Corrigir Perda Silenciosa de Itens na Cesta (`AddFoodToBasketSmart`)
- **Problema identificado:** Quando a cesta atinge `maxBasketSize` (6 tipos), adicionar um novo tipo remove silenciosamente **todas** as unidades de um item já guardado.
- **Causa técnica:** `BikeGirlController.AddFoodToBasketSmart()` (linhas 275–296) executa `foodBasket.RemoveAll(item => item == evictedFood)`.
- **Solução proposta:** Bloquear substituição automática silenciosa; retornar `false` quando cheia e exibir feedback claro indicando qual slot liberar ou permitindo troca explícita pelo jogador.
- **Scripts/Prefabs envolvidos:** `BikeGirlController.cs`, `FlorestaSceneManager.cs`.
- **Dependências:** Nenhuma.
- **Complexidade:** Baixa.
- **Risco de regressão:** Médio (afeta `SeparateMissingOrderItemsFromKitchen` e testes em `VerticalSliceValidator`).
- **Critérios objetivos de aceitação:** Nenhum item já presente na cesta desaparece sem ação explícita do jogador; UI informa "Cesta cheia (6/6)".
- **Teste (Play Mode e Android):** Encher 6 tipos, tentar adicionar um 7º via HUD/Cozinha e verificar preservação total dos 6 tipos anteriores.
- **Estratégia de reversão:** Restaurar método `AddFoodToBasketSmart` via Git.

### P0.3 — Object Pooling de Segmentos, Tiles e Partículas para Android
- **Problema identificado:** Engasgos (GC spikes) e crescimento/fragmentação de memória durante passeios longos no Android.
- **Causa técnica:** `InfiniteTrackGenerator.cs` (linhas 258, 302, 353) usa `Destroy()` e `Instantiate()` contínuos para `TrackSegment`, `bgTiles` e `roadTiles`; partículas (`FallingParticle`, `CoracaoCachorrinho`) são criadas e destruídas a cada segundo.
- **Solução proposta:** Implementar `ObjectPool<T>` simples para segmentos de trilha, tiles de fundo/estrada, ícones de coração e projéteis (`SideFoodProjectile`).
- **Scripts/Prefabs envolvidos:** `InfiniteTrackGenerator.cs`, `BikeGirlController.cs`, `PuppyCompanionController.cs`, `SideFoodProjectile.cs`.
- **Dependências:** Nenhuma.
- **Complexidade:** Média-Alta.
- **Risco de regressão:** Médio-Alto (risco de estado residual em objetos reciclados, como animais já saciados ou eventos já concluídos).
- **Critérios objetivos de aceitação:** Zero chamadas de `Destroy` por reciclagem de segmento após aquecimento inicial; alocação GC por frame < 1 KB durante deslocamento contínuo.
- **Teste (Play Mode e Android):** Pedalar por 2 km contínuos no Unity Profiler (CPU/GC) e em dispositivo Android intermediário mantendo >= 55 FPS.
- **Estratégia de reversão:** Manter flag `UseObjectPooling` ou reverter commit do `InfiniteTrackGenerator.cs`.

---

## P1 — Fluidez e Qualidade da Jogabilidade

### P1.1 — Reestruturar Fluxo Cesta, Cozinha e Entregas (Sem Interrupções)
- **Problema identificado:** Abertura da Cozinha cobre o centro da tela (`640x490`) e fecha abruptamente ao menor movimento (`currentSpeed > 0.65f`); reabastecimento automático (`RestockLowKitchenItems`) anula gestão de estoque.
- **Causa técnica:** `FlorestaSceneManager.cs` (`BuildKitchenPanel`, `UpdateHUD` linhas 3305–3316, `RestockLowKitchenItems` linhas 2723–2735).
- **Solução proposta:**
  1. Transformar Cozinha completa em painel lateral/inferior que não encobre a protagonista, acessível na Barraca ou via botão quando parada.
  2. Adicionar preparo em lote (`x1`, `x3`, `x5`) e botão **"Completar Pedido"** ciente do estoque atual na cesta.
  3. Permitir entrega direta com 1 toque quando o item estiver na cesta, sem abrir painéis.
- **Scripts/Prefabs envolvidos:** `FlorestaSceneManager.cs`, `KitchenMiniGamePanel.cs`, `KitchenStation.cs`, `BikeGirlController.cs`.
- **Dependências:** P0.2.
- **Complexidade:** Média.
- **Risco de regressão:** Médio (integração com `SaveSystem.kitchenFoodStock` e `bikeBasket`).
- **Critérios objetivos de aceitação:** Jogador consegue pedalar 500m e atender 5 animais seguidos usando apenas entregas diretas da cesta sem abrir a Cozinha; botão "Completar Pedido" adiciona apenas a diferença necessária.
- **Teste (Play Mode e Android):** Preparar lote na Cozinha, sair pedalando, entregar com 1 toque; testar com cesta parcialmente preenchida.
- **Estratégia de reversão:** Manter compatibilidade dos campos `kitchenFoodStock` e `bikeBasket` no `PlayerSaveData`.

### P1.2 — Calibrar Física e Movimentação Suave da Bicicleta
- **Problema identificado:** Arrancada muito rápida (`acceleration = 28f`, `slowSpeed = 9.0f`, `fastSpeed = 15.5f`) prejudica controle fino perto de animais e transmite sensação artificial.
- **Causa técnica:** Parâmetros de velocidade em `BikeGirlController.cs:22-25` e `UpdateVisualAnimation()` sem rotação real de rodas.
- **Solução proposta:** Ajustar curva de aceleração progressiva (inércia suave de bicicleta), velocidade de cruzeiro contemplativa (~6.5–7.5 u/s) e sprint suave (~11–12 u/s), com inclinação natural de terreno e desaceleração gradual sem freio brusco.
- **Scripts/Prefabs envolvidos:** `BikeGirlController.cs`.
- **Dependências:** Nenhuma.
- **Complexidade:** Baixa-Média.
- **Risco de regressão:** Médio (afeta física de salto em rampas `JumpRamp` e detecção de velocidade do Lobo).
- **Critérios objetivos de aceitação:** Transição parado -> cruzeiro leva ~0,9–1,2s suavemente; bicicleta sobe pontes e rampas sem afundar pneus.
- **Teste (Play Mode e Android):** Testar subida de colina, salto em rampa e aproximação lenta do Lobo no toque mobile e teclado.
- **Estratégia de reversão:** Expor parâmetros em `[SerializeField]`/constantes de fácil rollback.

### P1.3 — Reformular Comportamento do Cachorrinho Companheiro (Cesta e A Pé)
- **Problema identificado:** Cachorrinho a pé desliza por `Lerp` relativo à menina com pulo senoidal robótico (`Mathf.Abs(Mathf.Sin(Time.time * 13f))`).
- **Causa técnica:** `BikeGirlController.cs:1262-1336` e `PuppyCompanionController.cs`.
- **Solução proposta:** Implementar seguimento físico independente com zona morta (0,6m), aceleração/desaceleração próprias, desvio natural da bicicleta estacionada e estados de animação distintos (`Sentado`, `Trote`, `Farejando`, `Abanando Rabo`).
- **Scripts/Prefabs envolvidos:** `BikeGirlController.cs`, `PuppyCompanionController.cs`, `FlorestaSpriteFactory.cs`.
- **Dependências:** P2.1 (Spritesheets de animação).
- **Complexidade:** Média.
- **Risco de regressão:** Baixo-Médio.
- **Critérios objetivos de aceitação:** Zero pulos senoidais contínuos quando caminhando; cachorro para suavemente atrás/ao lado da menina sem atravessar a bike.
- **Teste (Play Mode e Android):** Desmontar da bike, andar para esquerda/direita e ficar parado 10s observando transições.
- **Estratégia de reversão:** Reverter bloco de atualização do cachorro em `BikeGirlController.cs`.

### P1.4 — Reformular Preferências Alimentares e Comportamento dos Animais
- **Problema identificado:** Animais silvestres pedem `Coxinha`, `HotDog`, `Pipoca`, `Doces`, `Suco`; animações limitadas a `localScale` senoidal.
- **Causa técnica:** `ForestAnimal.GetSpeciesPreferredFoods()` (`ForestAnimal.cs:341-376`) e `UpdateAnimalBehaviorStateMachine()` (`ForestAnimal.cs:1288-1330`).
- **Solução proposta:**
  1. Substituir pedidos de animais silvestres por itens naturais biologicamente coerentes ou interações de observação (ver tabela no GDD).
  2. Aumentar espaçamento mínimo entre animais para **8–12m** em `InfiniteTrackGenerator.cs`.
  3. Criar máquina de estados com `Descanso`, `Alerta`, `Caminhada`, `Alimentação` e `Reação`.
- **Scripts/Prefabs envolvidos:** `ForestAnimal.cs`, `FoodTypes.cs`, `InfiniteTrackGenerator.cs`, `PlayerProgressManager.cs`.
- **Dependências:** Atualização do catálogo no `PlayerProgressManager.cs`.
- **Complexidade:** Média.
- **Risco de regressão:** Médio (garantir que saves antigos com `bikeBasket` contendo itens antigos não quebrem o `SaveSystem.Load()`).
- **Critérios objetivos de aceitação:** 0% dos animais silvestres pedem ultraprocessados humanos; espaçamento >= 8m verificado no `WorldIntegrityValidator`.
- **Teste (Play Mode e Android):** Percorrer os 6 biomas, validar balões de todas as 14 espécies e testar migração de save antigo.
- **Estratégia de reversão:** Manter valores do enum `FoodType` intactos (apenas remover da lista de sorteio dos animais silvestres) para 100% de retrocompatibilidade do JSON.

---

## P2 — Refinamento Visual, Interface e Sonoro

### P2.1 — Pipeline Unificado de Pixel Art 2D + Separação de Camadas de Fundo
- **Problema identificado:** Mistura de ilustrações 4,5 MB + texturas procedurais `Texture2D` em CPU; `bg_floresta.png` único impede nuvens em paralaxe.
- **Causa técnica:** `FlorestaSpriteFactory.cs`, `EcosystemSpriteFactory.cs`, `AmbientSceneryPolisher.cs:94-96`.
- **Solução proposta:** Migrar sprites para atlas de Pixel Art 2D (32 PPU, `FilterMode.Point`), separar céu/nuvens/montanhas em camadas independentes e eliminar geração pesada de `Texture2D` via `SetPixel` no `Start()`.
- **Scripts/Prefabs envolvidos:** `FlorestaSpriteFactory.cs`, `EcosystemSpriteFactory.cs`, `AmbientSceneryPolisher.cs`, `Assets/Resources/Floresta/`.
- **Dependências:** Produção/importação dos novos assets em Pixel Art 2D.
- **Complexidade:** Alta.
- **Risco de regressão:** Médio (ajustar `WorldDepth` offsets caso dimensões de sprites mudem).
- **Critérios objetivos de aceitação:** Nuvens se movem em parallax (`0.06x`) atrás das montanhas (`0.15x`); redução >= 50% no uso de memória de texturas em `Resources/Floresta`.
- **Teste (Play Mode e Android):** Inspeção visual em 16:9 e 20:9 + Memory Profiler no Android.
- **Estratégia de reversão:** Manter branch dedicada de arte e sprites legados em backup até aprovação visual.

### P2.2 — Limpeza e Ergonomia da Interface Mobile (HUD)
- **Problema identificado:** Excesso de cartões, pílulas e botões competindo no topo e centro da tela.
- **Causa técnica:** `FlorestaSceneManager.BuildHUD()` instancia >12 elementos visíveis ou concorrentes.
- **Solução proposta:** Consolidar notificações em 1 único canal de feedback discreto; agrupar botões secundários; garantir área de toque >= 48x48 dp e contraste WCAG >= 4.5:1.
- **Scripts/Prefabs envolvidos:** `FlorestaSceneManager.cs`, `PedalTitleScreenUI.cs`, `DiscoveryBookAndWorkshopUI.cs`.
- **Dependências:** P1.1.
- **Complexidade:** Média.
- **Risco de regressão:** Baixo-Médio.
- **Critérios objetivos de aceitação:** Área central (onde pedala a protagonista) 100% livre durante o jogo; todos os botões alcançáveis pelos polegares em 1280x720 e 2400x1080.
- **Teste (Play Mode e Android):** Testar em simulador 16:9, 20:9 (com notch) e aparelho Android físico.
- **Estratégia de reversão:** Reverter alterações de layout no `BuildHUD()`.

### P2.3 — Ambiência Sonora Natural e Rodas por Superfície
- **Problema identificado:** Faltam sons contínuos sutis de pneus (terra/madeira/grama) e ambiência natural dinâmica (rio, vento, chuva) para complementar as 9 trilhas MP3.
- **Causa técnica:** `FlorestaSoundFX.cs` gerencia músicas e SFX pontuais, sem camada de loop ambiental/superfície.
- **Solução proposta:** Adicionar 2 `AudioSource` dedicados com crossfade suave: um para superfície de rolagem (modulada por `currentSpeed` e terreno) e outro para ambiência de bioma/clima, com limitador de cooldown em vozes animais.
- **Scripts/Prefabs envolvidos:** `FlorestaSoundFX.cs`, `BikeGirlController.cs`, `WeatherAndPhenomenaController.cs`.
- **Dependências:** Clipes de áudio curtos e leves (`.ogg`/`.wav` em loop).
- **Complexidade:** Baixa-Média.
- **Risco de regressão:** Baixo.
- **Critérios objetivos de aceitação:** Transição suave de som de pneu ao entrar na ponte de madeira; sem clipping ou sobreposição de >2 vozes animais simultâneas.
- **Teste (Play Mode e Android):** Atravessar ponte no *Vale das Águas* e testar controle de volume em Configurações.
- **Estratégia de reversão:** Desativar canais extras em `FlorestaSoundFX.cs`.

---

## P3 — Progressão, Conteúdo e Desacoplamento

### P3.1 — Modularização do `FlorestaSceneManager` e Remoção de Dependência `FlorestaTopDown`
- **Problema identificado:** `FlorestaSceneManager.cs` tem 3.817 linhas; 16 scripts dependem de `FlorestaTopDown`.
- **Causa técnica:** Acúmulo incremental no protótipo sem extração de serviços (`BasketInventoryService`, `HudController`, `CameraFollowController`).
- **Solução proposta:** Mover `FoodTypes` e utilitários compartilhados para `FlorestaBicicleta` (ou `PedalNoBosque.Core`), e extrair Cozinha/HUD do `FlorestaSceneManager.cs` para componentes dedicados sem alterar comportamento.
- **Scripts/Prefabs envolvidos:** `FlorestaSceneManager.cs`, `FoodTypes.cs` e scripts em `FlorestaBicicleta/`.
- **Dependências:** P1.1 e P2.2 estabilizados.
- **Complexidade:** Média.
- **Risco de regressão:** Médio.
- **Critérios objetivos de aceitação:** Zero referências `using FlorestaTopDown` nos scripts ativos de `FlorestaBicicleta`; compilação limpa.
- **Teste (Play Mode e Android):** Rodar suíte completa de testes após refatoração.
- **Estratégia de reversão:** Refatoração em commits pequenos e atômicos por classe extraída.

### P3.2 — Progressão de Bicicleta, Cesta e Micro-Histórias dos Animais
- **Problema identificado:** Upgrades de cesta/bicicleta e narrativas ambientais ainda têm impacto limitado na jogabilidade.
- **Causa técnica:** `PlayerProgressManager.cs` armazena customizações visuais, mas poucas alteram capacidade da cesta (`maxBasketSize`) ou mecânica.
- **Solução proposta:** Conectar upgrades da Oficina (`DiscoveryBookAndWorkshopUI`) a melhorias reais (cesta 6 -> 8 -> 10 slots, farol noturno, tração em subidas) e adicionar arcos curtos de 3 encontros por espécie no Diário.
- **Scripts/Prefabs envolvidos:** `PlayerProgressManager.cs`, `DiscoveryBookAndWorkshopUI.cs`, `BikeGirlController.cs`, `SaveSystem.cs`.
- **Dependências:** P0.2, P1.1, P1.4.
- **Complexidade:** Média.
- **Risco de regressão:** Baixo (desde que `SaveSystem.Sanitize` trate campos novos com defaults seguros).
- **Critérios objetivos de aceitação:** Comprar upgrade de cesta aumenta `maxBasketSize` e persiste após reiniciar o app.
- **Teste (Play Mode e Android):** Comprar upgrade, reiniciar cena/app e verificar capacidade e dados salvos.
- **Estratégia de reversão:** Manter `saveVersion` retrocompatível.

---

## P4 — Expansões Futuras e Diferenciação Comercial

### P4.1 — Otimização de Build Android (Bundle Size, Stripping e Compression)
- **Problema identificado:** `AndroidMinifyRelease: 0` e ~35 MB de MP3 + PNGs grandes aumentam tamanho do AAB/APK e tempo de carregamento.
- **Causa técnica:** `ProjectSettings.asset` e configurações de importação de áudio/textura em `Resources/Floresta/`.
- **Solução proposta:** Converter músicas para Vorbis (`.ogg` qualidade 0.5–0.6, `Streaming` load type), ativar Managed Stripping Level (`Medium`) e compressão ASTC para texturas não-pixel-art (ou atlas compactos).
- **Scripts/Prefabs envolvidos:** `ProjectSettings.asset`, `.meta` dos assets de áudio e textura.
- **Dependências:** P2.1.
- **Complexidade:** Baixa-Média.
- **Risco de regressão:** Baixo-Médio (testar stripping com `JsonUtility` usando `[Preserve]` ou `link.xml` no `PlayerSaveData`).
- **Critérios objetivos de aceitação:** Redução >= 40% no tamanho do AAB e tempo de cold start < 3s no Android.
- **Teste (Play Mode e Android):** Gerar AAB Release com IL2CPP + Stripping e validar `SaveSystem.Load/Save` no dispositivo.
- **Estratégia de reversão:** Restaurar `.meta` e `ProjectSettings.asset`.

### P4.2 — Modo Álbum Contemplativo e Eventos Sazonais
- **Problema identificado:** Oportunidade de diferenciação comercial inspirada em *SEASON* e *Forest Fables*.
- **Causa técnica:** Sistema de eventos raros já existe em `WeatherAndPhenomenaController` e `TrailAdventureEvent`.
- **Solução proposta:** Permitir registrar "momentos" (cartões ilustrados de encontros raros + clima) no Diário de Descobertas.
- **Scripts/Prefabs envolvidos:** `DiscoveryBookAndWorkshopUI.cs`, `PlayerProgressManager.cs`, `WeatherAndPhenomenaController.cs`.
- **Dependências:** P2.1, P3.2.
- **Complexidade:** Média.
- **Risco de regressão:** Baixo.
- **Critérios objetivos de aceitação:** Jogador consegue visualizar registros de encontros raros salvos no Diário entre sessões.
- **Teste (Play Mode e Android):** Triggerar evento raro, registrar e verificar persistência.
- **Estratégia de reversão:** Feature toggle no `DiscoveryBookAndWorkshopUI`.
