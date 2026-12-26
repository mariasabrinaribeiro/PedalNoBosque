# Guia de Monetização — Pedal no Bosque (Wisocki Studios)

Padrão **Unity LevelPlay + Unity Ads (Bidding) + Google Play Billing (IAP)** adaptado do playbook oficial da **Wisocki Studios** para o **Pedal no Bosque** (`com.wisocki.florestabicicleta`, Unity `2022.3.62f3`).

---

## 1. Dados do Projeto & Contas

| Item | Valor |
| :--- | :--- |
| **Package Name (Android)** | `com.wisocki.florestabicicleta` |
| **Google Play Console Org** | `Wisocki Studios` (`5908143863489141438` — `renato@wisockijunior.com.br`) |
| **Unity Org / Core ID** | `wisockijr` / `157998` |
| **Privacy Policy** | `https://wisockistudios.com/privacy-policy` |
| **app-ads.txt** | `https://wisockistudios.com/app-ads.txt` |
| **Unity Ads Placements (Bidding)** | `BP_Rewarded_Android`, `BP_Interstitial_Android` |
| **Configuração no Unity** | `Assets/Resources/MonetizationConfig.asset` |

---

## 2. Pré-requisitos no Unity Editor

1. **Vincular Unity Cloud Project:**
   - `Edit → Project Settings → Services` → vincular à organização `wisockijr` (`157998`) e criar/selecionar o projeto **Pedal no Bosque**.
2. **Instalar Pacotes (`Window → Package Manager`):**
   - `com.unity.purchasing` (`5.6.1+` / Unity IAP — ativa automaticamente `PlayStoreCatalog.cs` via `UNITY_PURCHASING`).
   - `com.unity.services.levelplay` (`9.7.1+` — Unity LevelPlay Mediation SDK).
   - `com.unity.external-dependency-manager` (`2.1.1+`).
   - Em **Ads Mediation → Integration Manager**, instalar o adaptador **Unity Ads** (`ISUnityAdsAdapterDependencies.xml`). *(Não é necessário instalar `com.unity.ads` avulso.)*
3. **Ativar o Symbol do LevelPlay:**
   - Em `Edit → Project Settings → Player → Android → Other Settings → Scripting Define Symbols`, adicionar:
     `PEDAL_LEVELPLAY`
4. **Criar e preencher o `MonetizationConfig.asset`:**
   - No menu superior do Unity: **Pedal no Bosque → Monetização → Criar ou Selecionar MonetizationConfig**.
   - Preencher `LevelPlayAppKey`, `LevelPlayRewardedAdUnitId`, `LevelPlayInterstitialAdUnitId` e `UnityAdsAndroidGameId`.
   - Manter `ChildDirectedMode = true` se o público declarado no Play Console incluir crianças (< 13 anos).

---

## 3. Unity Cloud + Unity LevelPlay (Passo a Passo)

### Passo A — Unity Cloud (`cloud.unity.com`)
1. **Monetization → Apps** → adicionar `com.wisocki.florestabicicleta`, Mediation = **Unity LevelPlay** → copiar o **Android Game ID** numérico.
2. **Monetization → Placements** → criar:
   - `BP_Rewarded_Android` (Rewarded, Bidding)
   - `BP_Interstitial_Android` (Interstitial, Bidding)
3. **Monetization → Settings → Test device** → adicionar o **GAID** do celular/tablet Android de teste.
   - *(Para público infantil, conferir também nas configurações do app no Unity Cloud que a opção Child-directed / COPPA está ativa.)*

### Passo B — Unity LevelPlay (`platform.ironsrc.com`)
> Clique em **LevelPlay** na barra azul escura à esquerda (não em *ironSource Ads*).

1. **Add App** → Android (`com.wisocki.florestabicicleta`) → copiar **LevelPlay App Key** para `MonetizationConfig.asset`.
2. **Setup → Networks** → conectar **UnityAds** com Org Core ID `157998` e Stats API Key.
3. **Setup → Ad units** → criar **Rewarded** e **Interstitial** → copiar os **Ad Unit IDs** para `MonetizationConfig.asset`.
4. **Setup → Instances** → selecionar o app → clicar em **UnityAds** em **Bidding**:
   - **Game ID:** colar o Android Game ID numérico.
   - **Rewarded:** Instance `UnityAds_Rewarded`, Placement `BP_Rewarded_Android`, Mediation groups `All Countries`.
   - **Interstitial:** Instance `UnityAds_Interstitial`, Placement `BP_Interstitial_Android`, Mediation groups `All Countries`.
   - Clicar em **Save** (atualização 100% server-side, sem precisar rebuildar o `.aab`).

---

## 4. Google Play Console (`5908143863489141438`) — Público Infantil & IAP

### Passo A — Conteúdo do App & Primeiro `.aab`
1. Criar o app **Pedal no Bosque** (*Gratuito*).
2. **Política → Conteúdo do app:**
   - **Política de privacidade:** `https://wisockistudios.com/privacy-policy`
   - **Público-alvo e conteúdo:** como o jogo tem estética infantil/storybook e Área dos Pais, inclua as faixas infantis (ex.: **6–8, 9–12, 13–15, 16–17, 18+** ou **Todas as idades**) e mantenha `ChildDirectedMode = true` no `MonetizationConfig.asset`.
   - **Anúncios:** **Sim, meu app contém anúncios** · **ID de publicidade (AD_ID):** **Sim**.
   - **Classificação etária (IARC):** Compras digitais = **Sim**, Loot Boxes = **Não**.
   - **Segurança dos dados:** Dados coletados = **Sim** (criptografado em trânsito; IDs do dispositivo e histórico de compras), Criação de conta = **Não**.
3. Gerar o primeiro `.aab` assinado (**Pedal no Bosque → Build, Deploy & Launch → Build Android AAB**) e enviar para **Teste interno** ou **Teste fechado** para liberar **Monetizar com o Google Play**.

### Passo B — Produtos Únicos (One-time products)
Em **Monetizar com o Google Play → Produtos → Produtos únicos**, criar exatamente os 3 SKUs de `PlayStoreCatalog.cs`:

| SKU (`Product ID`) | Nome sugerido | Preço base | Purchase option ID |
| :--- | :--- | :--- | :--- |
| `com.wisocki.florestabicicleta.pack_acessorios` | Pacote Bicicleta e Cachorrinho | R$ 9,90 | `buy-default` |
| `com.wisocki.florestabicicleta.pack_roupas_biomas` | Pacote Roupas e Biomas Extras | R$ 12,90 | `buy-default` |
| `com.wisocki.florestabicicleta.full_sem_anuncios` | Versão Completa Sem Anúncios | R$ 19,90 | `buy-default` |

> **Atenção:** o `Purchase option ID` deve ser **`buy-default`** (apenas letras minúsculas, números e hífen `-`, sem `_`), tipo **Buy**, e cada produto precisa estar **Ativo**.

---

## 5. Verificação no Dispositivo Real (ADB)

Instalar sempre pelo **link de teste do Google Play** (nunca por APK solto ao testar compras):

```powershell
adb logcat -d | Select-String -Pattern "\[PedalNoBosque|LevelPlay|IAP"
```

- **Anúncios saudáveis:** `[PedalNoBosque LevelPlay] SDK initialized.`
- **IAP saudável:** botões exibem o preço localizado da Play Store, compra abre o *Test card* (\$0.00) e ativa o pacote imediatamente.
