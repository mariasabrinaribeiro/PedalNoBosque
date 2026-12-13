# Plano de Testes — Pedal no Bosque (Play Mode e Android)

Este documento define os procedimentos objetivos de verificação antes e depois de cada etapa do `ROADMAP_DESENVOLVIMENTO.md`. **Nenhuma tarefa deve ser marcada como concluída sem executar os testes correspondentes.**

---

## 1. Ambiente e Ferramentas de Teste

- **Unity Editor (Play Mode):**
  - Resoluções obrigatórias no *Game View*: `1280x720` (16:9), `2400x1080` (20:9 Ultrawide) e *Device Simulator* (Android com notch/cutout).
  - Validadores internos: `WorldIntegrityValidator` (`F9`), `VerticalSliceValidator`.
- **Dispositivo Android Físico (ou Emulador ARM64):**
  - Build **IL2CPP** (`ARM64` + `ARMv7`), `MinSDK 24`.
  - Monitoramento via `adb logcat -s Unity` e **Unity Profiler** (CPU, Memory, GC Alloc).

---

## 2. Casos de Teste Obrigatórios

### CT-01 — Fluxo de Entrada, Pausa, Continuação e SaveSystem (Regressão Crítica)
1. Iniciar o jogo na cena `Assets/Scenes/PedalNoBosque.unity`.
2. Verificar se a **Tela Inicial** (`PedalTitleScreenUI`) aparece sem erros no Console.
3. Clicar em **Jogar**, pedalar 100m, entregar 2 itens e abrir **Pausar** (`ESC` ou botão Pausa).
4. Validar que `Time.timeScale == 0f` na Pausa e volta a `1f` ao clicar em **Continuar**.
5. Salvar e voltar ao Menu; fechar e reabrir o jogo/cena.
6. Verificar se o botão **Continuar** aparece e restaura posição X, cesta (`bikeBasket`), estrelas e descobertas.
7. **Critério de Aprovação:** Zero exceções no Console/Logcat; estado restaurado com 100% de fidelidade; compatibilidade preservada com `pedal_no_bosque_save.json` existente.

### CT-02 — Cesta Persistente, Cozinha e Entregas Fluidas (P0.2 / P1.1)
1. Encher a cesta com 6 tipos diferentes de alimentos (`maxBasketSize`).
2. Tentar adicionar um 7º tipo na Cozinha: verificar que **nenhum item existente é apagado silenciosamente** e que o jogador recebe aviso claro.
3. Aproximar-se de um animal com o item na cesta e tocar **1 vez** em **Entregar**: confirmar entrega direta sem abrir a Cozinha.
4. Na Barraca da Cozinha, preparar `x3` unidades de uma receita especial em lote e testar o botão **"Completar Pedido"** com estoque parcial na cesta.
5. **Critério de Aprovação:** Fluxo contínuo sem fechamento brusco acidental; contagem de estoque e cesta exata após cada operação.

### CT-03 — Física da Bicicleta, Terreno e Cachorrinho Companheiro (P1.2 / P1.3)
1. Pedalar em aceleração lenta, rápida, marcha à ré e sobre **Pontes de Madeira**, **Colinas** e **Rampas**.
2. Desmontar da bicicleta (`isOnFoot`) e caminhar para ambos os lados passando pela bicicleta estacionada; parar por 10 segundos.
3. **Critério de Aprovação:** Pneus apoiados na superfície sem afundar nem flutuar; aceleração progressiva sem trancos; cachorrinho a pé não teleporta, não atravessa a bike e não apresenta pulo senoidal robótico.

### CT-04 — Comportamento dos Animais, Dieta Educativa e Espaçamento (P1.4)
1. Percorrer no mínimo 3 segmentos de cada um dos 6 biomas.
2. Pressionar `F9` (`WorldIntegrityValidator`) ao longo do percurso.
3. Inspecionar todos os balões de pedido de animais silvestres encontrados.
4. **Critério de Aprovação:** 0% de pedidos com `Coxinha`, `HotDog`, `Pipoca`, `Doces` ou `Suco` para animais silvestres; espaçamento mínimo entre animais >= 8m; balões legíveis sem sobreposição.

### CT-05 — Interface Mobile, Safe Area e Legibilidade (P2.2)
1. Testar em `1280x720` e `2400x1080` com área de *notch* simulada.
2. Abrir Cozinha, Diário de Descobertas, Configurações e Pausa.
3. **Critério de Aprovação:** Protagonista permanece visível no centro durante o pedal; nenhum texto cortado (`Ellipsis` indesejado) ou sobreposto ao HUD; todos os botões respondem ao toque único.

### CT-06 — Desempenho, Memória e Áudio no Android (P0.3 / P2.3 / P4.1)
1. Executar build Android por **10 minutos contínuos** atravessando múltiplos biomas e períodos do dia (Manhã -> Noite).
2. Coletar métricas no Unity Profiler e `adb logcat`.
3. **Critério de Aprovação:**
   - Taxa de quadros >= **55 FPS** em aparelho intermediário (ou >= 30 FPS travado em aparelho de entrada, sem quedas bruscas ao reciclar segmentos).
   - **Zero** `NullReferenceException` ou `OutOfMemory` no Logcat.
   - Transição suave das músicas por bioma e som de rodas ao cruzar pontes de madeira.
