# Game Design Document (GDD) — Pedal no Bosque (Evolução V1)

## 1. Visão Geral e Estudo de Referências

O **Pedal no Bosque** é um jogo 2D lateral aconchegante (*Cozy Cycling Life Sim*) sobre pedalar por trilhas vivas da floresta ao lado do cachorrinho companheiro, observar a natureza, preparar lanches naturais/artesanais e atender pedidos dos animais e moradores sem pressa punitiva.

### Conceitos Adaptados das Referências (Sem Cópia de Identidade)
| Referência | Conceito-Chave Estudado | Adaptação ao Pedal no Bosque |
|---|---|---|
| **Milki Delivery** | Entregas de bicicleta, gestão de cesta e progressão de equipamento | Cesta persistente com slots visuais claros, upgrades de capacidade/velocidade e entregas fluidas em movimento ou parada breve. |
| **Mail Time** | Personalidade dos animais, diálogos curtos, histórias e vínculos | Cada espécie ganha traços próprios, micro-histórias em 2–3 etapas, reações à aproximação e registro afetivo no Diário. |
| **Forest Fables: Cozy Life Sim** | Ambientação acolhedora, pixel art coesa, natureza viva e UX mobile | Direção de Pixel Art 2D unificada, botões táteis ergonômicos para polegar e ritmo relaxante sem punições severas. |
| **SEASON: A Letter to the Future** | Exploração contemplativa, ciclismo e imersão sonora/ambiental | Aceleração suave com inércia natural de bicicleta, sons de pneus por superfície, clima e Diário de Descobertas contemplativo. |
| **Mika and the Witch's Mountain** | Fluidez das entregas sem quebra constante de fluxo | Redução drástica de interrupções de menu: entregas diretas da cesta, preparo em lote na cozinha e pedidos visíveis à distância. |

---

## 2. Reformulação do Comportamento dos Animais e Conservação

### 2.1 Princípio Educativo e Conservação da Natureza
> **Diretriz:** O jogo **não incentiva** a alimentação de animais silvestres com comida humana/ultraprocessada na vida real.
- Alimentos humanos inadequados (`HotDog`, `Coxinha`, `Refrigerante`, `Doces`, `Pipoca`) serão **removidos dos pedidos de animais silvestres** (podendo permanecer apenas em eventos específicos de moradores humanos da *Vila dos Viajantes*, caso mantidos por compatibilidade).
- Pedidos de animais passam a refletir **itens naturais compatíveis com a biologia de cada espécie** ou **preparos simbólicos de cuidado ecológico** (ex.: sementes selecionadas, frutas silvestres, néctar/mel, raízes/folhas), acompanhados de notas educativas no **Diário de Descobertas** explicando por que na vida real devemos apenas observar e preservar o habitat.

### 2.2 Preferências Alimentares por Espécie (Base Biológica + Gameplay)
| Espécie | Dieta Real (Referência Ecológica) | Pedidos Recomendados no Jogo | Personalidade & Comportamento |
|---|---|---|---|
| **Esquilo** | Sementes, nozes, brotos | Nozes, Sementes | Ágil, curioso; cava segredos quando saciado. |
| **Coelho** | Folhas, ervas, raízes, frutas | Cenoura, Maçã, Frutas Silvestres | Tímido; orelhas atentas, recua se bike vier rápido. |
| **Cervo** | Brotos, folhas, frutas | Maçã, Cenoura, Salada do Bosque | Sereno; observa à distância antes de se aproximar. |
| **Filhote de Urso** | Frutas, mel, raízes, insetos | Mel, Frutas Silvestres, Maçã | Brincalhão; animação de farejar e sentar. |
| **Passarinhos** | Sementes, pequenas frutas | Sementes, Frutas Silvestres | Pousam em grupo; voam curto se assustados. |
| **Ouriço** | Insetos, frutas caídas, raízes | Maçã, Frutas Silvestres, Sementes | Noturno/crepuscular; enrola-se se bike passar rápido. |
| **Guaxinim** | Onívoro (frutas, nozes, pequenos animais) | Nozes, Maçã, Frutas Silvestres | Curioso; lava/manipula o alimento com as patas. |
| **Castor** | Casca de árvore, brotos, raízes | Cenoura, Maçã, Brotos/Sementes | Trabalhador; próximo a rios e pontes (`Vale das Águas`). |
| **Sapo** | Insetívoro (moscas, pequenos insetos) | *Petisco de Insetos / Orvalho* (ou observação sem comida humana) | Vive na margem do rio; coaxa e salta para a água. |
| **Coruja Noturna** | Pequenos roedores/insetos (carnívora) | *Encontro de Observação / Enigma* (sem comida inadequada) ou Petisco Natural Noturno | Aparece à noite/madrugada; responde com piado e história. |
| **Raposa** | Onívora/carnívora (frutas, pequenos animais) | Frutas Silvestres, Maçã | Observadora; aproxima-se devagar se bicicleta estiver lenta. |
| **Quati** | Frutas, insetos, ovos | Frutas Silvestres, Maçã, Mel | Sociável; abana a cauda erguida em alerta amigável. |
| **Gato** | Carnívoro doméstico (ração/peixe/carne) | Petisco de Peixe / Leite Especial (ou Morador da Vila) | Companheiro da Vila; acompanha a bike por um trecho. |
| **Lobo** | Carnívoro (fauna silvestre) | *Interação de Respeito e Calma* (desacelerar para ganhar confiança) ou Petisco Especial de Carne | Cauteloso; só aceita aproximação em baixa velocidade. |

### 2.3 Máquina de Estados Orgânica e Cachorrinho Companheiro
- **Estados dos Animais:** `Descanso (Idle)` -> `Alerta/Curiosidade (Notice)` -> `Aproximação/Caminhada (Walk)` -> `Alimentação (Eat)` -> `Reação/Agradecimento (React)` -> `Retorno ao Habitat`.
- **Espaçamento:** Garantir distância mínima de **8m a 12m** entre encontros na trilha para evitar poluição de balões e dar respiro contemplativo.
- **Cachorrinho Companheiro (na cesta e a pé):**
  - Substituir `Mathf.Sin` contínuo de pulo (`puppyHop`) por ciclos reais de **trote, farejamento, sentar e abanar rabo**.
  - Seguir a protagonista com *steering* suave (zona morta de 0.6m, aceleração e desaceleração graduais, sem teletransporte nem travessia de bicicleta).

---

## 3. Sistema de Cesta, Cozinha e Fluxo de Entregas

**Objetivo:** Eliminar interrupções constantes durante o passeio.

1. **Cesta de Bicicleta Persistente e Previsível:**
   - Exibir capacidade por **slots de tipo + quantidade individual** (ex.: até 6 tipos, expandível para 8 e 10 via upgrades, até 5–10 unidades por tipo).
   - **Proibir remoção silenciosa:** Se a cesta estiver cheia, impedir adição e indicar visualmente qual slot liberar (em vez de apagar todas as unidades de outro item em `AddFoodToBasketSmart`).
2. **Balões Informativos Inteligentes:**
   - Mostrar ícone do item pedido + quantidade (`x2`) + indicador de cor: **Verde** (tem na cesta), **Âmbar** (falta unidade/preparo), **Azul** (interação especial/observação).
3. **Entrega Direta Fluida:**
   - Um toque no botão **Entregar** (ou toque no animal) dentro do raio entrega 1 unidade ou o lote completo disponível sem abrir menus.
4. **Cozinha em Lote e Integração com a Barraca:**
   - **Ações rápidas:** Itens naturais simples podem ser coletados na trilha ou reabastecidos rapidamente em estoque limitado na barraca.
   - **Cozinha completa (Receitas Especiais):** Acessada ao parar próximo à **Barraca da Cozinha** (com botão contextual discreto no HUD apenas quando parado ou próximo à barraca, **sem fechar bruscamente ao menor movimento** e sem abrir em cima da protagonista).
   - **Preparo em lote (Batch Crafting):** Permitir preparar `x1`, `x3` ou `x5` unidades de receitas especiais antecipadamente para levar na cesta.
   - **Botão "Completar Pedido":** Calcula automaticamente o que já existe na cesta e separa/prepara apenas o que falta.

---

## 4. Progressão, Exploração e Desbloqueios

Aproveitando o `PlayerProgressManager` e `SaveSystem` existentes:
- **Descoberta de 6 Regiões:** Vale das Flores, Montanhas do Vento, Vale das Águas, Floresta dos Segredos, Vila dos Viajantes, Bosque da Lua — com desbloqueio gradual de receitas e espécies raras por região.
- **Upgrades de Bicicleta e Cesta:**
  - *Cesta:* 6 -> 8 -> 10 slots e maior empilhamento por slot.
  - *Bicicleta:* Melhor tração em subidas, suspensão suave em obstáculos, farol ampliado à noite.
- **Diário de Descobertas e Coleção:** Registro das 14 espécies com ilustração, hábitos reais de conservação, curiosidade e progresso de amizade.
- **Eventos Climáticos e Encontros Raros:** Chuva leve, arco-íris, neblina matinal e estrela cadente atrelados a encontros raros (ex.: Coruja na madrugada, vaga-lumes no Bosque da Lua).

---

## 5. Interface (UX Mobile) e Identidade Sonora

### 5.1 Interface Mobile
- **Hierarquia Limpa:** Manter no máximo **3 zonas fixas** em tela durante o pedal:
  1. Topo esquerdo compacto: Cartão do pedido próximo / resumo rápido da cesta.
  2. Topo direito compacto: Água do cachorrinho, estrelas/distância e botão Pausa.
  3. Rodapé lateral (zona dos polegares): Controles discretos de velocidade/freio/pulo e botão contextual de Entrega/Interação.
- **Não encobrir a protagonista:** Painéis de Cozinha e Diário devem ancorar lateralmente ou em gaveta inferior/superior sem tampar o centro da pista quando em modo rápido.
- **Preservar fluxos:** Manter intactos `Jogar`, `Continuar`, `Pausar`, `Configurações` e `SaveSystem`.

### 5.2 Identidade Sonora (Sem Saturação Auditiva)
- **Manter e calibrar** as 9 trilhas MP3 reais de `Resources/Floresta/Audio/` com crossfade suave.
- **Adicionar camadas ambientais sutis (loops leves):**
  - Som contínuo de **rodas da bicicleta** variando por superfície (terra batida, ponte de madeira, grama).
  - **Ambiência natural** por região/clima (brisa nas folhas, riacho próximo a pontes, chuva leve abafada).
  - **Vocalizações suaves** dos animais com cooldown mínimo (evitar repetição em sequência) e feedback tátil/sonoro discreto a cada entrega concluída.
