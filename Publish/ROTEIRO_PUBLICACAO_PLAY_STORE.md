# Roteiro Passo a Passo — Publicar "Pedal no Bosque" na Google Play Store

Este roteiro acompanha **exatamente** os menus e nomes em português do seu **Painel de controle** no Google Play Console, na ordem certa para publicar sem travar em nenhuma etapa.

---

## Dados e arquivos já prontos em `Publish/`

- **E-mail de contato/suporte:** `support@wisockistudios.com`
- **Chave de assinatura:** `Publish/keystore/user.keystore` *(faça backup fora do PC e NUNCA envie para o GitHub)*
- **Imagens e textos da loja:** `Publish/PlayStore_Kit/` (`TEXTOS_PLAY_STORE.txt`)
- **Política de Privacidade pronta:** `Publish/POLITICA_DE_PRIVACIDADE.html` *(já atualizada com `support@wisockistudios.com`)*

---

## ETAPA 0 — Gerar o pacote `.aab` no Unity

1. Abra o **Unity** no projeto **`PedalNoBosque`** (`C:\renato\GitHub\CarrinhoSorvete_Aula1\PedalNoBosque`).
2. Em **`Edit > Project Settings > Player`**:
   - **Default Icon:** arraste `Assets/Icons/icone_pedal_no_bosque_1024.png`.
   - Aba **Android**:
     - **Company Name:** `Wisocki`
     - **Product Name:** `Pedal no Bosque`
     - **Version:** `1.0.0`
     - **Package Name:** `com.wisocki.pedalnobosque`
     - **Bundle Version Code:** `1` *(sempre aumente +1 a cada novo `.aab` enviado: 2, 3, 4...)*
     - **Minimum API Level:** `Android 7.0 (API level 24)`
     - **Target API Level:** `Automatic (highest installed)`
     - **Scripting Backend:** `IL2CPP`
     - **Target Architectures:** marque **ARMv7** e **ARM64**
3. Em **Publishing Settings**:
   - Marque **`Custom Keystore`**, selecione `Publish/keystore/user.keystore` e digite as senhas do Keystore e do Alias.
4. Gere o pacote:
   - Menu superior: **`Pedal no Bosque > Build, Deploy & Launch > Build Android AAB (Google Play Store)`**.

---

## ETAPA 1 — **Configure seu aplicativo** *(Obrigatório primeiro — destrava o restante)*

No **Painel de controle**, role até **Configure seu aplicativo** → clique em **Ver tarefas** e preencha:

### 1.1 **Definir política de privacidade**
- Publique `Publish/POLITICA_DE_PRIVACIDADE.html` (no **Google Sites** ou **GitHub Pages**) e cole o link público (URL) no campo solicitado → **Salvar**.

### 1.2 **Acesso ao app**
- Marque: **`Todas as funcionalidades do meu app estão disponíveis sem restrições de acesso`** *(não tem login nem senha)* → **Salvar**.

### 1.3 **Anúncios**
- Marque: **`Não, meu app não contém anúncios`** → **Salvar**.

### 1.4 **Classificações de conteúdo** *(Tela: 1 Categoria → 2 Questionário → 3 Resumo)*
1. **Categoria:**
   - **Endereço de e-mail:** `support@wisockistudios.com`
   - **Categoria:** marque **`Jogo`** → clique em **Próxima**.
2. **Questionário:**
   - Responda **Não** para todas as perguntas (sem violência, sem linguagem imprópria, sem sexo, sem drogas, sem apostas, sem interação online/chat, sem compartilhamento de localização e sem compras digitais).
   - Clique em **Salvar** → **Próxima**.
3. **Resumo:**
   - Confira a classificação gerada (**Livre / L**) → clique em **Enviar**.

### 1.5 **Público-alvo**
- Marque as faixas etárias desejadas (ex.: `5 anos ou menos`, `6 a 8`, `9 a 12`, `13 a 15`, `16 a 17`, `18 anos ou mais`).
- Em *Atrativo para crianças*: responda **Sim** *(o app já cumpre a Política para Famílias: 100% offline, sem anúncios, sem coleta de dados e com Área dos Pais protegida)*.
- Clique em **Próxima** → **Salvar**.

### 1.6 **Apps de notícias / Recursos financeiros / Saúde / Apps governamentais**
- Para cada um que aparecer na lista, marque **Não** → **Salvar**.

### 1.7 **Segurança dos dados**
- *"Seu app coleta ou compartilha algum dos tipos de dados de usuário obrigatórios?"* → marque **Não**.
- Clique em **Próxima** → **Salvar**.

### 1.8 **Selecionar uma categoria de app e informar detalhes de contato**
- **App ou jogo:** `Jogo`
- **Categoria:** `Casual` *(ou `Aventura`)*
- **Tags:** até 5, ex.: `Casual`, `Aventura`, `Offline`, `Um jogador`, `Estilizado`
- **E-mail:** `support@wisockistudios.com`
- Clique em **Salvar**.

### 1.9 **Configurar página da loja**
Use `Publish/PlayStore_Kit/TEXTOS_PLAY_STORE.txt` e as imagens de `Publish/PlayStore_Kit/`:
- **Nome do app:** `Pedal no Bosque`
- **Breve descrição:** `Pedale pelo bosque com seu cachorrinho, alimente animais e descubra segredos!`
- **Descrição completa:** copie de `TEXTOS_PLAY_STORE.txt`.
- **Ícone do app (`512x512`):** `01_icone_app_512x512.png`
- **Gráfico de recursos (`1024x500`):** `02_grafico_de_recursos_1024x500.png`
- **Capturas de tela (Celular, Tablet 7" e Tablet 10"):** envie `03` a `06` (`1920x1080`).
- Clique em **Salvar**.

---

## ETAPA 2 — **Comece a testar agora** *(Testes internos — sem revisão)*

Volte ao **Painel de controle** → **Comece a testar agora** → **Ver tarefas**:
1. **Selecionar testadores:** crie uma lista de e-mails (inclua seu Gmail da Play Store) → marque a lista → **Salvar**.
2. **Criar e lançar uma versão → Criar uma nova versão:**
   - Se aparecer **Assinatura de apps do Google Play**, clique em **Continuar**.
   - Em **App bundles**, envie o `.aab` gerado no Unity.
   - Em **Notas da versão**, cole o texto *O que há de novo* de `TEXTOS_PLAY_STORE.txt`.
3. **Visualizar e confirmar o lançamento** → confirme para liberar.
4. Na aba **Testadores**, copie o link de convite, abra no celular Android e instale pela própria Play Store para testar.

---

## ETAPA 3 — **Libere seu aplicativo**

Nessa seção do painel você verá 4 trilhas:

1. **Testes fechados** *(Obrigatório apenas se sua conta for pessoal nova, criada após nov/2023)*:
   - Se exigido pelo seu painel, crie um teste fechado com **pelo menos 12 testadores** mantendo o app instalado por **14 dias seguidos**, e depois clique em **Solicitar acesso à produção**.
2. **Testes abertos** — *Opcional (pode pular).*
3. **Pré-registro** — *Opcional (pode pular).*
4. **Produção — Criar e publicar uma versão** *(Obrigatório para ir ao ar na Play Store)*:
   - Selecione os países/regiões (**Brasil** ou **Todos os países**).
   - Clique em **Promover versão** (do Teste Interno/Fechado) ou envie o `.aab` final.
   - Vá em **Visão geral da publicação** → **Enviar alterações para revisão**.
   - Aguarde a aprovação do Google (1 a 7 dias no primeiro lançamento).
