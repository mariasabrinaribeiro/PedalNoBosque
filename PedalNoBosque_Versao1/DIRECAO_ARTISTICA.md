# Direção Artística — Pedal no Bosque (Pixel Art 2D Aconchegante)

## 1. Pilar Visual: Coesão de Universo

O objetivo artístico é substituir a mistura atual (ilustrações de alta resolução + texturas procedurais `Texture2D` em runtime + acessórios geométricos) por uma **identidade unificada em Pixel Art 2D aconchegante**, mantendo a protagonista, a bicicleta e o cachorrinho reconhecíveis e fiéis à essência do projeto.

### Regras de Ouro
1. **Resolução e PPU (Pixels Per Unit) Únicos:** Padronizar **32 PPU** (ou **16 PPU** para cenário base) em todos os sprites do mundo, garantindo que o tamanho de cada "pixel" na tela seja consistente entre protagonista, animais, árvores, barracas e props.
2. **Filtro `Point (no filter)` e Sem Compressão Destrutiva:** Todas as spritesheets de pixel art devem usar `FilterMode.Point` e compressão `None` (ou `RGBA32` em atlas compactos) para preservar bordas nítidas sem borrões.
3. **Proibição de Perspectiva Incompatível:** Todo o conteúdo jogável deve seguir estritamente **corte lateral 2D (side-view)** com leve profundidade de margem. Assets top-down (como `girl_bike_topdown.png`) não devem ser misturados na cena lateral.

---

## 2. Paleta de Cores Harmoniosa (Livro Ilustrado da Floresta)

- **Regra de Contraste:** Fundo com menor saturação e contraste suave; plano jogável (bicicleta, cachorrinho, animais) com contorno escuro quente (`#2D231E` ou `#1E352B`, evitando preto puro `#000000`) e saturação controlada para leitura imediata em telas de celular sob luz solar.
- **Paletas por Região:**
  - *Vale das Flores:* Verdes quentes (`#6FA353`, `#4B7F45`), florais pastel, terra clara arenosa (`#C8A27A`).
  - *Montanhas do Vento:* Verdes-oliva, rochas azul-acinzentadas, tons dourados de outono.
  - *Vale das Águas:* Azuis turquesa suaves, madeira quente nas pontes (`#8C5A3C`), reflexos claros.
  - *Floresta dos Segredos:* Verdes profundos (`#2C543E`), musgo e feixes de luz âmbar.
  - *Vila dos Viajantes:* Terracota, creme (`#F5ECD8`), telhados acolhedores e lanternas quentes.
  - *Bosque da Lua:* Índigo suave (`#223052`), ciano bioluminescente em vaga-lumes e cogumelos.

---

## 3. Profundidade, Parallax e Cenário Vivo

Mantendo a estrutura de camadas do `WorldDepth.cs` como referência única:

| Plano | Parallax (`camX`) | Elementos | Regra Visual |
|---|---|---|---|
| **1. Céu e Astro** | `0.05x – 0.08x` | Céu em gradiente, Sol/Lua, Estrelas, Nuvens **separadas** do fundo | Nuvens em sprites independentes com deriva lenta pelo vento. |
| **2. Montanhas Distantes** | `0.15x` | Silhuetas de montanhas com névoa atmosférica | Sem contorno escuro; cores próximas ao tom do céu. |
| **3. Bosques Intermediários** | `0.35x – 0.55x` | Árvores médias, colinas suaves, copas distantes | Saturação reduzida em 30–40% em relação à trilha. |
| **4. Plano Jogável** | `1.00x` | Trilha de terra, pontes, rampas, barraca, animais, bicicleta | Contorno definido, sombra de contato no solo (`PlayableGroundY` / `UpperVergeY`). |
| **5. Primeiro Plano** | `1.18x – 1.22x` | Samambaias e folhas nas bordas extremas | Opacidade/posicionamento que **nunca** bloqueie a bicicleta ou balões de pedido. |

### Correção Crítica de Fundo
- Separar `bg_floresta.png` em camadas modulares leves (céu limpo + nuvens independentes + montanhas + faixa de bosque), eliminando a limitação atual apontada em `AmbientSceneryPolisher.cs:94-96` e reduzindo o consumo de memória de 2,68 MB por sprite único.

---

## 4. Iluminação por Período do Dia e Clima

Aproveitando `DayNightCycleController.cs` e `WeatherAndPhenomenaController.cs`:
- **Manhã:** Luz fresca levemente azulada/dourada, neblina baixa sutil no vale.
- **Tarde:** Cores plenas, partículas suaves de pólen/folhas ao vento.
- **Pôr do Sol:** Gradiente âmbar/coral no céu e tint suave (`sunsetOverlay`) sem escurecer a leitura da trilha.
- **Noite / Madrugada:** Céu índigo legível (nunca breu), farol da bicicleta com cone de luz suave, janelas da Vila acesas e vaga-lumes com brilho em pool.

---

## 5. Animações Orgânicas (Bicicleta, Cachorro e Animais)

- **Bicicleta e Protagonista:**
  - Rodas com giro proporcional à velocidade linear (`angularSpeed = speed / wheelRadius`).
  - Ciclo de pedalada das pernas (4–6 frames) sincronizado com a velocidade; em descidas/embalo, pernas relaxam nos pedais.
  - Cabelo e fitas com animação secundária de 3–4 frames ao vento.
- **Cachorrinho Companheiro:**
  - *Na cesta:* Respiração sutil, orelhas reagindo ao vento, piscar de olhos, olhar curioso para animais próximos.
  - *A pé:* Ciclo real de trote/caminhada (4–6 frames), farejar com focinho no chão e sentar ao parar — eliminando o pulo senoidal contínuo.
- **Animais da Floresta:**
  - Cada espécie com no mínimo 3 estados animados em sprite/rig limpo: `Idle` (respirar/piscar/orelhas), `Walk/Hop` (deslocamento natural no habitat) e `Eat/Happy` (mastigação e reação acolhedora).


## Execução do refinamento na cena principal

Cena da build: Assets/Scenes/PedalNoBosque.unity. O Vale das Flores é o trecho-piloto. A direção comum é pixel art lateral, com menor contraste ao fundo e leitura imediata da ciclista, dos animais e dos pedidos.

| Etapa | Já integrado na cena da build | O que ainda falta entregar ou conferir |
|---|---|---|
| 1. Luz e profundidade | Céu, nuvens, estrelas e cordilheira em camadas. Paletas por região e período. Escurecimento com área de leitura em torno do farol. | Capturar os cinco períodos no mesmo enquadramento. Conferir emendas nas duas direções e a leitura da trilha à noite. |
| 2. Vegetação e atmosfera | Copas, montanhas, nuvens e samambaias renderizadas no Blender. Vaga-lumes ganham espaço quando a atividade diurna diminui. | Avaliar densidade de folhagem e visibilidade da ciclista e dos balões em proporções distintas. |
| 3. Animais e bicicleta | Movimento das rodas ligado ao deslocamento. Trote do cachorro com seis quadros, pose sentada e piscar na cesta. Passos e reações diferenciadas em alguns animais. | Separar o cabelo e as pernas da protagonista para animar a pedalada e a pose de embalo. Completar as poses por espécie e testar as entregas. |
| 4. Cozinha e vila | Casas e barraca laterais do Blender, balcão, placa e lanternas com estado noturno. | Aprovar o conjunto visto da câmera jogável. Conferir proporções, placa e passagem pela margem. |
| 5. Cesta e pedidos | Cesta com os ícones da cozinha, nomes e quantidades. | Conferir cesta vazia, cheia com dez tipos, entrega e retorno da cozinha em tela pequena. Revisar a apresentação dos balões de pedido junto com o cenário. |
| 6. Noite e som | Clareira Lunar com brilho ciano. Ambiências sintetizadas de pássaros e brisa durante o dia e insetos à noite, com transição pelo ciclo e redução na pausa. | Escutar em jogo o equilíbrio com música e efeitos. Validar as descobertas noturnas, o retorno ao dia e o áudio após retomar da pausa. |

A validação final inclui Play Mode com o ciclo completo, entrega e cozinha, seguida de uma sessão Android em uma tela estreita e outra larga. O acabamento do piloto define o padrão antes da expansão para os demais biomas.


### Revisão da composição em movimento

- O céu em gradiente, as nuvens, a cordilheira e os bosques têm camadas próprias. Nuvens, pássaros, borboletas e partículas usam uma margem de reciclagem que acompanha a largura visível.
- O primeiro plano usa samambaias do Blender limitadas à borda inferior. A compilação confirma a integração; a leitura visual em resoluções diferentes depende do Play Mode.
- O Bosque da Lua tem um marco visual próprio: a Clareira Lunar, com pedras azuladas, cogumelos ciano e brilho que acompanha a força da noite. A clareira fica na margem, sem adicionar interação, recompensa ou volume de colisão.
- Continuam pendentes os quadros independentes de pedalada e cabelo, a avaliação das reações por espécie em jogo, a leitura da placa e da cesta em tela pequena e a mixagem das ambiências de dia e de noite no Unity.
