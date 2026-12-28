using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Etapa 7 — Diário de Exploração & Oficina do PEDAL NO BOSQUE:
    /// Interface delicada em paleta de livro ilustrado (creme, sálvia, lavanda, rosa e dourado) com 3 abas:
    /// 1. Livro dos Animais (14 páginas com silhuetas suaves para espécies ainda não descobertas);
    /// 2. Colecionáveis (7 categorias) e Conquistas (9 medalhas);
    /// 3. Oficina de Personalização (Bicicletas, Cestas, Acessórios, Personagem e Cachorrinho).
    /// </summary>
    public class DiscoveryBookAndWorkshopUI : MonoBehaviour
    {
        private GameObject modalRoot;
        private GameObject tabAnimalsObj;
        private GameObject tabCollectionsObj;
        private GameObject tabWorkshopObj;
        private GameObject tabAlbumObj;
        private readonly TextMeshProUGUI[] albumMomentLabels = new TextMeshProUGUI[6];
        private readonly TextMeshProUGUI[] albumStoryLabels = new TextMeshProUGUI[5];

        private TextMeshProUGUI headerStarsText;
        private TextMeshProUGUI footerFeedbackText;

        // Aba 1: Livro dos Animais
        private int currentAnimalPage = 0;
        private Image animalIllustration;
        private TextMeshProUGUI animalPageCounter;
        private TextMeshProUGUI animalNameText;
        private TextMeshProUGUI animalDetailsText;
        private TextMeshProUGUI animalCuriosityText;

        // Aba 2: Colecionáveis & Conquistas
        private TextMeshProUGUI[] collectibleLabels = new TextMeshProUGUI[7];
        private TextMeshProUGUI[] achievementLabels = new TextMeshProUGUI[9];
        private Image[] achievementBadges = new Image[9];

        // Aba 3: Oficina de Personalização
        private CustomizationCategory currentCategory = CustomizationCategory.Bicicletas;
        private Transform workshopItemsContainer;
        private ScrollRect workshopScrollRect;
        private Image previewBaseBikeImg;
        private Image previewClothingImg;
        private Image previewHelmetImg;
        private Image previewAccessoryImg;
        private Image previewPuppyImg;
        private Image previewPuppyOutfitImg;
        private TextMeshProUGUI previewDetailTMP;
        private TextMeshProUGUI modalTitle;
        private string pendingVisualId;
        private const string NoPendingVisualHint = "Toque em qualquer item para equipar na hora!";
        private readonly Dictionary<CustomizationCategory, Image> workshopCategoryImages =
            new Dictionary<CustomizationCategory, Image>();
        private readonly List<GameObject> spawnedItemCards = new List<GameObject>();

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

        public void Build(Transform canvasParent)
        {
            // Fundo translúcido acolhedor
            modalRoot = CreatePanel(canvasParent, "DiarioExploracaoModal",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(960f, 560f),
                new Color(0.97f, 0.94f, 0.87f, 0.98f)); // Papel pergaminho suave!

            // Faixa superior do Diário em verde-sálvia delicado
            GameObject header = CreatePanel(modalRoot.transform, "Header",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -32f), new Vector2(960f, 64f),
                new Color(0.24f, 0.46f, 0.38f, 1f));

            modalTitle = CreateTMP(header.transform, "Title", "DIÁRIO DO PEDAL NO BOSQUE",
                23, new Vector2(-240f, 0f), new Vector2(440f, 40f), TextAlignmentOptions.Left,
                new Color(1f, 0.97f, 0.86f, 1f));

            headerStarsText = CreateTMP(header.transform, "Stars", "0 Estrelas",
                21, new Vector2(130f, 0f), new Vector2(170f, 36f), TextAlignmentOptions.Right,
                new Color(1f, 0.90f, 0.42f, 1f));

            CreateButton(header.transform, "BtnAdEstrelas", "+15 ★ Vídeo",
                new Vector2(284f, 0f), new Vector2(124f, 36f),
                new Color(0.32f, 0.54f, 0.78f, 0.98f), 14, () =>
                {
                    MonetizationAdsManager.EnsureInstance().ShowRewardedForStars("workshop_stars", 15, success =>
                    {
                        if (success)
                        {
                            if (PlayerProgressManager.Instance != null && headerStarsText != null)
                                headerStarsText.text = $"{PlayerProgressManager.Instance.Data.starsAvailable} Estrelas";
                            RefreshWorkshopItems();
                            if (footerFeedbackText != null)
                                footerFeedbackText.text = "+15 Estrelas recebidas! Aproveite na Oficina.";
                        }
                        else if (footerFeedbackText != null)
                        {
                            footerFeedbackText.text = "Anúncio indisponível no momento. Tente novamente em instantes!";
                        }
                    });
                });

            CreateButton(header.transform, "BtnFechar", "Fechar",
                new Vector2(410f, 0f), new Vector2(110f, 38f),
                new Color(0.76f, 0.36f, 0.42f, 0.95f), 17, Close);

            // 4 Abas Principais
            CreateButton(modalRoot.transform, "TabBtnAnimais", "Animais",
                new Vector2(-330f, 186f), new Vector2(204f, 40f),
                new Color(0.32f, 0.58f, 0.44f, 0.96f), 17, () => SwitchTab(0));

            CreateButton(modalRoot.transform, "TabBtnColecoes", "Coleções & Medalhas",
                new Vector2(-110f, 186f), new Vector2(214f, 40f),
                new Color(0.54f, 0.44f, 0.72f, 0.96f), 16, () => SwitchTab(1));

            CreateButton(modalRoot.transform, "TabBtnOficina", "Personalização",
                new Vector2(110f, 186f), new Vector2(204f, 40f),
                new Color(0.84f, 0.46f, 0.58f, 0.96f), 17, () => SwitchTab(2));

            CreateButton(modalRoot.transform, "TabBtnAlbum", "Álbum do Bosque",
                new Vector2(330f, 186f), new Vector2(204f, 40f),
                new Color(0.78f, 0.56f, 0.24f, 0.96f), 16, () => SwitchTab(3));

            BuildAnimalsTab(modalRoot.transform);
            BuildCollectionsTab(modalRoot.transform);
            BuildWorkshopTab(modalRoot.transform);
            BuildAlbumTab(modalRoot.transform);

            footerFeedbackText = CreateTMP(modalRoot.transform, "FooterHint",
                "Explore as 6 regiões para descobrir animais, colecionáveis e desbloquear personalizações!",
                15, new Vector2(0f, -252f), new Vector2(900f, 28f), TextAlignmentOptions.Center,
                new Color(0.34f, 0.28f, 0.22f, 0.92f));

            modalRoot.SetActive(false);
        }

        public void Open(int initialTab = 0)
        {
            if (modalRoot == null) return;
            modalRoot.SetActive(true);
            modalRoot.transform.SetAsLastSibling();
            SwitchTab(initialTab);
            RefreshHeader();
        }

        public void Close()
        {
            if (modalRoot != null) modalRoot.SetActive(false);
        }

        private void SwitchTab(int tabIndex)
        {
            pendingVisualId = null;
            bool workshop = tabIndex == 2;
            modalTitle.text = workshop ? "FIGURINO · GUARDA-ROUPA" : "DIÁRIO DO PEDAL NO BOSQUE";
            RectTransform footerRect = footerFeedbackText.rectTransform;
            footerRect.anchorMin = new Vector2(0f, 0f);
            footerRect.anchorMax = new Vector2(1f, 0f);
            footerRect.offsetMin = new Vector2(40f, 10f);
            footerRect.offsetMax = new Vector2(-40f, 46f);
            footerFeedbackText.alignment = TextAlignmentOptions.Center;
            footerFeedbackText.text = workshop ? NoPendingVisualHint
                : "Explore as 6 regiões para descobrir animais, colecionáveis e desbloquear personalizações!";
            tabAnimalsObj.SetActive(tabIndex == 0);
            tabCollectionsObj.SetActive(tabIndex == 1);
            tabWorkshopObj.SetActive(tabIndex == 2);
            if (tabAlbumObj != null) tabAlbumObj.SetActive(tabIndex == 3);
            FitWorkshop();

            RefreshHeader();
            if (tabIndex == 0) RefreshAnimalPage();
            else if (tabIndex == 1) RefreshCollectionsAndAchievements();
            else if (tabIndex == 2) RefreshWorkshopItems();
            else RefreshAlbumTab();
        }

        private void LateUpdate()
        {
            if (IsOpen && tabWorkshopObj.activeSelf) FitWorkshop();
        }

        private void FitWorkshop()
        {
            RectTransform modal = (RectTransform)modalRoot.transform;
            if (!tabWorkshopObj.activeSelf)
            {
                modal.localScale = Vector3.one;
                modal.anchoredPosition = Vector2.zero;
                return;
            }

            Rect viewport = ((RectTransform)modal.parent).rect;
            const float topClearance = 116f;
            const float margin = 16f;
            float availableWidth = viewport.width - 2f * margin;
            float availableHeight = viewport.height - topClearance - margin;
            float scale = Mathf.Clamp01(Mathf.Min(availableWidth / 960f, availableHeight / 560f));
            modal.localScale = new Vector3(scale, scale, 1f);
            modal.anchoredPosition = new Vector2(0f, (margin - topClearance) * .5f);
        }

        private void RefreshHeader()
        {
            var pm = PlayerProgressManager.Instance;
            if (pm != null && headerStarsText != null)
                headerStarsText.text = $"{pm.Data.starsAvailable} Estrelas";
        }

        // ─── ABA 1: LIVRO DOS ANIMAIS ────────────────────────────────

        private void BuildAnimalsTab(Transform parent)
        {
            tabAnimalsObj = new GameObject("TabAnimais");
            tabAnimalsObj.transform.SetParent(parent, false);
            tabAnimalsObj.AddComponent<RectTransform>().sizeDelta = new Vector2(920f, 380f);

            // Moldura esquerda da ilustração
            GameObject frame = CreatePanel(tabAnimalsObj.transform, "IllustrationFrame",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-240f, -10f), new Vector2(320f, 300f),
                new Color(0.90f, 0.95f, 0.88f, 1f));

            GameObject imgObj = new GameObject("AnimalImg");
            imgObj.transform.SetParent(frame.transform, false);
            RectTransform irt = imgObj.AddComponent<RectTransform>();
            irt.sizeDelta = new Vector2(230f, 230f);
            animalIllustration = imgObj.AddComponent<Image>();
            animalIllustration.preserveAspect = true;

            // Página direita: texto da enciclopédia
            GameObject page = CreatePanel(tabAnimalsObj.transform, "InfoPage",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(180f, -10f), new Vector2(460f, 300f),
                new Color(1f, 0.98f, 0.94f, 1f));

            animalNameText = CreateTMP(page.transform, "Name", "Esquilo",
                28, new Vector2(0f, 108f), new Vector2(420f, 40f), TextAlignmentOptions.Left,
                new Color(0.20f, 0.36f, 0.26f, 1f));

            animalDetailsText = CreateTMP(page.transform, "Details", "",
                17, new Vector2(0f, 20f), new Vector2(420f, 118f), TextAlignmentOptions.TopLeft,
                new Color(0.30f, 0.26f, 0.22f, 1f));

            animalCuriosityText = CreateTMP(page.transform, "Curiosity", "",
                16, new Vector2(0f, -92f), new Vector2(420f, 86f), TextAlignmentOptions.TopLeft,
                new Color(0.36f, 0.28f, 0.44f, 1f));

            // Navegação de páginas do Diário
            CreateButton(tabAnimalsObj.transform, "BtnPrevPage", "< Anterior",
                new Vector2(-190f, -196f), new Vector2(140f, 38f),
                new Color(0.34f, 0.54f, 0.46f, 0.95f), 16, () =>
                {
                    var pm = PlayerProgressManager.Instance;
                    if (pm == null || pm.AnimalCatalog.Count == 0) return;
                    currentAnimalPage = (currentAnimalPage - 1 + pm.AnimalCatalog.Count) % pm.AnimalCatalog.Count;
                    RefreshAnimalPage();
                });

            animalPageCounter = CreateTMP(tabAnimalsObj.transform, "PageCount", "Página 1 / 14",
                17, new Vector2(0f, -196f), new Vector2(220f, 32f), TextAlignmentOptions.Center,
                new Color(0.26f, 0.24f, 0.20f, 1f));

            CreateButton(tabAnimalsObj.transform, "BtnNextPage", "Próxima >",
                new Vector2(190f, -196f), new Vector2(140f, 38f),
                new Color(0.34f, 0.54f, 0.46f, 0.95f), 16, () =>
                {
                    var pm = PlayerProgressManager.Instance;
                    if (pm == null || pm.AnimalCatalog.Count == 0) return;
                    currentAnimalPage = (currentAnimalPage + 1) % pm.AnimalCatalog.Count;
                    RefreshAnimalPage();
                });
        }

        private void RefreshAnimalPage()
        {
            var pm = PlayerProgressManager.Instance;
            if (pm == null || pm.AnimalCatalog.Count == 0) return;

            AnimalBookEntry entry = pm.AnimalCatalog[currentAnimalPage];
            bool discovered = pm.IsAnimalDiscovered(entry.kind);

            animalIllustration.sprite = EcosystemSpriteFactory.LoadOrCreateAnimalSprite(entry.kind);
            animalIllustration.color = discovered ? Color.white : new Color(0.18f, 0.24f, 0.22f, 0.45f); // Silhueta suave!

            animalPageCounter.text = $"Página {currentAnimalPage + 1} / {pm.AnimalCatalog.Count}  ({pm.Data.discoveredAnimals.Count} descobertos)";

            if (discovered)
            {
                animalNameText.text = entry.displayName;
                animalDetailsText.text =
                    $"<b>Personalidade:</b> {entry.personality}\n" +
                    $"<b>Alimento favorito:</b> {entry.favoriteFood}\n" +
                    $"<b>Região:</b> {entry.nativeRegion}\n" +
                    $"<b>Estado:</b> Descoberto no Bosque (OK)";
                animalCuriosityText.text = $"<i>Curiosidade:</i> {entry.curiosity}";
            }
            else
            {
                animalNameText.text = "??? (Espécie Misteriosa)";
                animalDetailsText.text =
                    $"<b>Região provável:</b> {entry.nativeRegion}\n" +
                    $"<b>Estado:</b> Ainda não descoberto\n\n" +
                    "Continue pedalando com carinho e aproxime-se dos animais para registrar esta página!";
                animalCuriosityText.text = "";
            }
        }

        // ─── ABA 2: COLECIONÁVEIS & CONQUISTAS ───────────────────────

        private void BuildCollectionsTab(Transform parent)
        {
            tabCollectionsObj = new GameObject("TabColecoes");
            tabCollectionsObj.transform.SetParent(parent, false);
            tabCollectionsObj.AddComponent<RectTransform>().sizeDelta = new Vector2(920f, 380f);

            // Coluna Esquerda: 7 Colecionáveis
            GameObject colPanel = CreatePanel(tabCollectionsObj.transform, "CollectiblesBox",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-245f, -20f), new Vector2(390f, 355f),
                new Color(1f, 0.98f, 0.92f, 1f));

            CreateTMP(colPanel.transform, "CTitle", "Colecionáveis da Natureza",
                19, new Vector2(0f, 152f), new Vector2(360f, 30f), TextAlignmentOptions.Center,
                new Color(0.24f, 0.46f, 0.34f, 1f));

            for (int i = 0; i < 7; i++)
            {
                CollectibleKind kind = (CollectibleKind)i;
                float y = 108f - i * 42f;

                GameObject iconObj = new GameObject($"ColIcon_{kind}");
                iconObj.transform.SetParent(colPanel.transform, false);
                RectTransform irt = iconObj.AddComponent<RectTransform>();
                irt.anchoredPosition = new Vector2(-150f, y);
                irt.sizeDelta = new Vector2(34f, 34f);
                Image img = iconObj.AddComponent<Image>();
                img.sprite = TrailCollectibleItem.GetOrCreateSprite(kind);
                img.preserveAspect = true;

                collectibleLabels[i] = CreateTMP(colPanel.transform, $"ColLbl_{kind}",
                    $"{PlayerProgressManager.GetCollectibleDisplayName(kind)}: 0",
                    17, new Vector2(20f, y), new Vector2(290f, 32f), TextAlignmentOptions.Left,
                    new Color(0.26f, 0.24f, 0.20f, 1f));
            }

            // Coluna Direita: 9 Medalhas de Conquistas
            GameObject achPanel = CreatePanel(tabCollectionsObj.transform, "AchievementsBox",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(205f, -20f), new Vector2(470f, 355f),
                new Color(0.96f, 0.94f, 1f, 1f));

            CreateTMP(achPanel.transform, "ATitle", "Medalhas & Conquistas",
                19, new Vector2(0f, 152f), new Vector2(440f, 30f), TextAlignmentOptions.Center,
                new Color(0.42f, 0.30f, 0.58f, 1f));

            for (int i = 0; i < 9; i++)
            {
                float y = 114f - i * 33f;
                GameObject badgeObj = CreatePanel(achPanel.transform, $"Badge_{i}",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-206f, y), new Vector2(22f, 22f),
                    new Color(0.75f, 0.75f, 0.75f, 1f));
                achievementBadges[i] = badgeObj.GetComponent<Image>();

                achievementLabels[i] = CreateTMP(achPanel.transform, $"AchLbl_{i}", "",
                    14, new Vector2(18f, y), new Vector2(400f, 28f), TextAlignmentOptions.Left,
                    new Color(0.28f, 0.24f, 0.32f, 1f));
            }
        }

        private void BuildAlbumTab(Transform parent)
        {
            tabAlbumObj = new GameObject("TabAlbumBosque");
            tabAlbumObj.transform.SetParent(parent, false);
            tabAlbumObj.AddComponent<RectTransform>().sizeDelta = new Vector2(920f, 380f);

            GameObject momentsPanel = CreatePanel(tabAlbumObj.transform, "AlbumMomentsBox",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-235f, -20f), new Vector2(410f, 355f),
                new Color(1f, 0.98f, 0.92f, 1f));

            CreateTMP(momentsPanel.transform, "AMTitle", "Momentos Contemplativos",
                19, new Vector2(0f, 150f), new Vector2(380f, 30f), TextAlignmentOptions.Center,
                new Color(0.56f, 0.38f, 0.16f, 1f));

            for (int i = 0; i < albumMomentLabels.Length; i++)
            {
                float y = 100f - i * 44f;
                albumMomentLabels[i] = CreateTMP(momentsPanel.transform, $"AlbumMoment_{i}", "",
                    15, new Vector2(0f, y), new Vector2(370f, 36f), TextAlignmentOptions.Left,
                    new Color(0.28f, 0.24f, 0.20f, 1f));
            }

            GameObject storiesPanel = CreatePanel(tabAlbumObj.transform, "AlbumStoriesBox",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(215f, -20f), new Vector2(450f, 355f),
                new Color(0.94f, 0.98f, 0.94f, 1f));

            CreateTMP(storiesPanel.transform, "ASTitle", "Transformações do Bosque",
                19, new Vector2(0f, 150f), new Vector2(420f, 30f), TextAlignmentOptions.Center,
                new Color(0.18f, 0.44f, 0.28f, 1f));

            for (int i = 0; i < albumStoryLabels.Length; i++)
            {
                float y = 96f - i * 50f;
                albumStoryLabels[i] = CreateTMP(storiesPanel.transform, $"AlbumStory_{i}", "",
                    15, new Vector2(0f, y), new Vector2(410f, 42f), TextAlignmentOptions.Left,
                    new Color(0.20f, 0.30f, 0.24f, 1f));
            }
        }

        private void RefreshAlbumTab()
        {
            var pm = PlayerProgressManager.Instance;
            if (pm == null || pm.Data == null) return;

            (string id, string title)[] moments =
            {
                ("period_pordosol", "Pôr do Sol Dourado no Bosque"),
                ("period_noite", "Noite Estrelada com Vaga-lumes"),
                ("period_madrugada", "Madrugada Serena e Rara"),
                ("weather_rainbow", "Arco-Íris após a Chuva"),
                ("weather_rain", "Chuva Leve nas Folhas"),
                ("weather_mist", "Neblina Suave da Floresta")
            };
            for (int i = 0; i < albumMomentLabels.Length && i < moments.Length; i++)
            {
                bool got = pm.HasAlbumMoment(moments[i].id);
                albumMomentLabels[i].text = got ? $"★ <b>{moments[i].title}</b>" : $"○ {moments[i].title} (Ainda não vivido)";
                albumMomentLabels[i].color = got ? new Color(0.20f, 0.44f, 0.22f, 1f) : new Color(0.50f, 0.48f, 0.44f, 0.85f);
            }

            var d = pm.Data;
            albumStoryLabels[0].text = d.castorBridgeRepaired ? "★ <b>Ponte do Castor:</b> Concluída e em uso!" : "○ Ponte do Castor: Aguardando tábuas no Vale das Águas.";
            albumStoryLabels[1].text = d.squirrelSecretFound ? "★ <b>Reservas do Esquilo:</b> Toca secreta descoberta!" : "○ Reservas do Esquilo: Alimente o esquilo do Vale.";
            albumStoryLabels[2].text = d.owlMet ? "★ <b>Sabedoria da Coruja:</b> Encontro noturno vivido!" : "○ Sabedoria da Coruja: Pedale à noite no Bosque da Lua.";
            albumStoryLabels[3].text = $"• <b>Ouriço da Trilha:</b> Etapa {d.hedgehogStoryStage}/4 do abrigo.";
            albumStoryLabels[4].text = $"• <b>Vila dos Viajantes:</b> Nível {d.villageEvolutionLevel} ({d.totalDeliveries} entregas, {d.visitedBiomes.Count}/6 regiões).";
        }

        private void RefreshCollectionsAndAchievements()
        {
            var pm = PlayerProgressManager.Instance;
            if (pm == null) return;

            for (int i = 0; i < 7; i++)
            {
                CollectibleKind k = (CollectibleKind)i;
                collectibleLabels[i].text = $"{PlayerProgressManager.GetCollectibleDisplayName(k)}: <b>{pm.GetCollectibleCount(k)}</b>";
            }

            for (int i = 0; i < pm.Achievements.Count && i < achievementLabels.Length; i++)
            {
                AchievementDef def = pm.Achievements[i];
                bool unlocked = pm.IsAchievementUnlocked(def.id);
                achievementBadges[i].color = unlocked ? new Color(1f, 0.80f, 0.20f, 1f) : new Color(0.74f, 0.74f, 0.78f, 0.7f);
                achievementLabels[i].text = unlocked
                    ? $"<b>{def.title} (OK)</b> - {def.description}"
                    : $"{def.title} (+{def.starReward} Estrelas) - {def.description}";
                achievementLabels[i].color = unlocked ? new Color(0.18f, 0.42f, 0.24f, 1f) : new Color(0.45f, 0.42f, 0.48f, 0.9f);
            }
        }

        // ─── ABA 3: OFICINA DE PERSONALIZAÇÃO ────────────────────────

        private void BuildWorkshopTab(Transform parent)
        {
            tabWorkshopObj = new GameObject("TabOficina");
            tabWorkshopObj.transform.SetParent(parent, false);
            tabWorkshopObj.AddComponent<RectTransform>().sizeDelta = new Vector2(920f, 380f);

            string[] catNames = { "Bicicletas", "Cestas", "Rodas", "Capacetes", "Roupas", "Rastros", "Buzinas", "Acessórios", "Cachorrinho", "Raças Cães" };
            CustomizationCategory[] catValues =
            {
                CustomizationCategory.Bicicletas, CustomizationCategory.Cestas, CustomizationCategory.Rodas,
                CustomizationCategory.Capacetes, CustomizationCategory.Personagem, CustomizationCategory.Rastros,
                CustomizationCategory.Buzinas, CustomizationCategory.Acessorios, CustomizationCategory.Cachorrinho,
                CustomizationCategory.RacasCachorro
            };
            Color[] catCols =
            {
                new Color(0.86f, 0.48f, 0.62f, 0.95f),
                new Color(0.74f, 0.52f, 0.30f, 0.95f),
                new Color(0.46f, 0.52f, 0.74f, 0.95f),
                new Color(0.28f, 0.58f, 0.58f, 0.95f),
                new Color(0.76f, 0.44f, 0.32f, 0.95f),
                new Color(0.82f, 0.58f, 0.24f, 0.95f),
                new Color(0.32f, 0.64f, 0.68f, 0.95f),
                new Color(0.36f, 0.62f, 0.76f, 0.95f),
                new Color(0.34f, 0.62f, 0.44f, 0.95f),
                new Color(0.64f, 0.48f, 0.34f, 0.95f)
            };

            for (int i = 0; i < catNames.Length; i++)
            {
                CustomizationCategory cat = catValues[i];
                int col = i % 5;
                int row = i / 5;
                float x = -340f + col * 170f;
                float y = row == 0 ? 138f : 102f;
                Button category = CreateButton(tabWorkshopObj.transform, $"Cat_{cat}", catNames[i],
                    new Vector2(x, y), new Vector2(160f, 30f), catCols[i], 13, () =>
                    {
                        currentCategory = cat;
                        pendingVisualId = null;
                        footerFeedbackText.text = NoPendingVisualHint;
                        RefreshWorkshopItems();
                    });
                workshopCategoryImages[cat] = category.GetComponent<Image>();
            }

            // Preview ao vivo da ciclista à esquerda
            GameObject previewCard = CreatePanel(tabWorkshopObj.transform, "LivePreviewCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-318f, -60f), new Vector2(232f, 282f),
                new Color(0.92f, 0.96f, 0.91f, 0.98f));

            CreateTMP(previewCard.transform, "PreviewTitle", "SEU VISUAL",
                15, new Vector2(0f, 118f), new Vector2(210f, 26f), TextAlignmentOptions.Center,
                new Color(0.18f, 0.42f, 0.30f, 1f));

            previewBaseBikeImg = CreatePreviewLayer(previewCard.transform, "PreviewBike", new Vector2(0f, 8f), new Vector2(198f, 174f));
            previewClothingImg = CreatePreviewLayer(previewCard.transform, "PreviewClothing", new Vector2(0f, 8f), new Vector2(198f, 174f));
            previewHelmetImg = CreatePreviewLayer(previewCard.transform, "PreviewHelmet", new Vector2(0f, 8f), new Vector2(198f, 174f));
            previewAccessoryImg = CreatePreviewLayer(previewCard.transform, "PreviewAccessory", new Vector2(0f, 8f), new Vector2(198f, 174f));
            previewPuppyImg = CreatePreviewLayer(previewCard.transform, "PreviewPuppy", new Vector2(46f, 22f), new Vector2(48f, 48f));
            previewPuppyOutfitImg = CreatePreviewLayer(previewCard.transform, "PreviewPuppyOutfit", new Vector2(46f, 8f), new Vector2(36f, 26f));

            previewDetailTMP = CreateTMP(previewCard.transform, "PreviewDetail", "Toque em qualquer item para trocar na hora!",
                12, new Vector2(0f, -106f), new Vector2(212f, 48f), TextAlignmentOptions.Center,
                new Color(0.24f, 0.30f, 0.26f, 1f));

            // Grade de itens com Scroll vertical + RectMask2D à direita (sem nunca vazar da caixa!)
            GameObject container = CreatePanel(tabWorkshopObj.transform, "ItemsGrid",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(126f, -60f), new Vector2(634f, 282f),
                new Color(1f, 0.98f, 0.94f, 0.96f));
            container.AddComponent<RectMask2D>();
            workshopScrollRect = container.AddComponent<ScrollRect>();
            workshopScrollRect.horizontal = false;
            workshopScrollRect.vertical = true;
            workshopScrollRect.movementType = ScrollRect.MovementType.Clamped;
            workshopScrollRect.scrollSensitivity = 28f;

            GameObject scrollContent = new GameObject("ScrollContent", typeof(RectTransform));
            scrollContent.transform.SetParent(container.transform, false);
            RectTransform contentRT = scrollContent.GetComponent<RectTransform>();
            contentRT.anchorMin = new Vector2(0.5f, 1f);
            contentRT.anchorMax = new Vector2(0.5f, 1f);
            contentRT.pivot = new Vector2(0.5f, 1f);
            contentRT.anchoredPosition = Vector2.zero;
            contentRT.sizeDelta = new Vector2(620f, 282f);
            workshopScrollRect.content = contentRT;
            workshopItemsContainer = scrollContent.transform;
        }

        private void RefreshWorkshopItems()
        {
            var pm = PlayerProgressManager.Instance;
            if (pm == null || workshopItemsContainer == null) return;
            foreach (var category in workshopCategoryImages)
                category.Value.color = category.Key == currentCategory
                    ? new Color(.29f, .24f, .44f, 1f) : new Color(.36f, .43f, .36f, 1f);

            RefreshWorkshopPreview(pm);

            for (int i = 0; i < spawnedItemCards.Count; i++)
                if (spawnedItemCards[i] != null)
                {
                    spawnedItemCards[i].SetActive(false);
                    Destroy(spawnedItemCards[i]);
                }
            spawnedItemCards.Clear();

            string equippedId = pm.GetEquippedId(currentCategory);
            List<CustomizationItemDef> items = pm.Customizations.FindAll(c => c.category == currentCategory
                && c.id != "char_default" && c.id != "char_rabo_cavalo"
                && (c.id == equippedId || StyleAccessoriesFactory.CanEquipWardrobeVisual(c)));

            const int columns = 2;
            int rows = Mathf.CeilToInt(items.Count / (float)columns);
            RectTransform scrollContentRT = workshopItemsContainer as RectTransform;
            if (scrollContentRT != null)
            {
                scrollContentRT.sizeDelta = new Vector2(620f, Mathf.Max(282f, rows * 96f + 16f));
                scrollContentRT.anchoredPosition = Vector2.zero;
            }
            for (int i = 0; i < items.Count; i++)
            {
                CustomizationItemDef item = items[i];
                int col = i % columns;
                int row = i / columns;
                int itemsInRow = Mathf.Min(columns, items.Count - row * columns);
                float x = (col - (itemsInRow - 1) * .5f) * 300f;
                float y = -52f - row * 94f;

                bool unlocked = pm.IsCustomizationUnlocked(item.id);
                bool equipped = (equippedId == item.id);
                bool selected = pendingVisualId == item.id;

                Color cardBg = selected ? new Color(.81f, .89f, .75f) : equipped
                    ? new Color(0.91f, 0.87f, 0.96f, 1f)
                    : (unlocked ? new Color(0.95f, 0.95f, 0.98f, 1f) : new Color(0.96f, 0.92f, 0.88f, 1f));

                GameObject card = CreatePanel(workshopItemsContainer, $"Card_{item.id}",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(x, y), new Vector2(284f, 84f), cardBg);
                Image cardBgImg = card.GetComponent<Image>();
                if (cardBgImg != null) cardBgImg.raycastTarget = false;
                spawnedItemCards.Add(card);

                // Ícone da peça do guarda-roupa ou amostra de cor
                Sprite previewSp = StyleAccessoriesFactory.GetWardrobePreview(item.id);
                if (previewSp != null)
                {
                    Vector2 center = new Vector2(.5f, .5f);
                    GameObject badge = CreatePanel(card.transform, "PieceBadge", center, center,
                        new Vector2(-88f, 0f), new Vector2(70f, 70f),
                        equipped ? new Color(.79f, .87f, .72f) : new Color(.89f, .83f, .94f));
                    badge.GetComponent<Image>().raycastTarget = false;
                    GameObject iconGo = CreatePanel(badge.transform, "PieceIcon", center, center,
                        Vector2.zero, new Vector2(64f, 64f), Color.white);
                    Image iconImg = iconGo.GetComponent<Image>();
                    iconImg.sprite = previewSp;
                    iconImg.type = Image.Type.Simple;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                }

                CreateTMP(card.transform, "IName", item.displayName,
                    16, new Vector2(36f, 18f), new Vector2(164f, 28f), TextAlignmentOptions.Left,
                    new Color(0.22f, 0.20f, 0.24f, 1f));

                bool showCost = !unlocked && !equipped && !selected;
                string btnText = selected ? "Selecionado" : equipped ? "Retirar"
                    : unlocked ? "Selecionar" : $"Selecionar · {item.starCost}";
                Color btnCol = equipped
                    ? new Color(0.26f, 0.60f, 0.36f, 0.96f)
                    : (unlocked ? new Color(0.32f, 0.56f, 0.78f, 0.96f) : new Color(0.82f, 0.52f, 0.24f, 0.96f));

                string itemId = item.id;
                Button action = CreateButton(card.transform, "ActionBtn", btnText,
                    new Vector2(36f, -18f), new Vector2(164f, 32f), btnCol, 14, () =>
                    {
                        if (pm.TryUnlockOrToggleEquip(itemId, out string fb))
                        {
                            pendingVisualId = null;
                            Object.FindObjectOfType<BikeGirlController>()?.ApplyCustomizationVisuals();
                            if (currentCategory == CustomizationCategory.Buzinas) FlorestaSoundFX.Instance?.PlayBell();
                            MonetizationAdsManager.EnsureInstance().ShowAdOnCustomizationSwap(itemId);
                        }
                        else
                        {
                            pendingVisualId = itemId;
                        }
                        footerFeedbackText.text = fb;
                        RefreshHeader();
                        RefreshWorkshopItems();
                    });
                if (showCost)
                {
                    var label = action.GetComponentInChildren<TextMeshProUGUI>();
                    label.rectTransform.sizeDelta = new Vector2(118f, 30f);
                    label.rectTransform.anchoredPosition = new Vector2(-10f, 0f);
                    GameObject icon = new GameObject("CustoEstrelas", typeof(RectTransform), typeof(Image));
                    icon.transform.SetParent(action.transform, false);
                    var rect = (RectTransform)icon.transform;
                    rect.anchoredPosition = new Vector2(62f, 0f);
                    rect.sizeDelta = new Vector2(17f, 17f);
                    Image star = icon.GetComponent<Image>();
                    star.sprite = StorybookUISpriteFactory.GetIcon(StorybookUISpriteFactory.UIIconKind.Star);
                    star.preserveAspect = true;
                    star.raycastTarget = false;
                }
            }
        }

        private Image CreatePreviewLayer(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject go = CreatePanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, Color.white);
            Image img = go.GetComponent<Image>();
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.enabled = false;
            return img;
        }

        private void RefreshWorkshopPreview(PlayerProgressManager pm)
        {
            if (pm == null || previewBaseBikeImg == null) return;

            string bikeId = (currentCategory == CustomizationCategory.Bicicletas && !string.IsNullOrEmpty(pendingVisualId))
                ? pendingVisualId : pm.GetEquippedId(CustomizationCategory.Bicicletas);
            string basketId = (currentCategory == CustomizationCategory.Cestas && !string.IsNullOrEmpty(pendingVisualId))
                ? pendingVisualId : pm.GetEquippedId(CustomizationCategory.Cestas);
            string helmetId = (currentCategory == CustomizationCategory.Capacetes && !string.IsNullOrEmpty(pendingVisualId))
                ? pendingVisualId : pm.GetEquippedId(CustomizationCategory.Capacetes);
            string charId = (currentCategory == CustomizationCategory.Personagem && !string.IsNullOrEmpty(pendingVisualId))
                ? pendingVisualId : pm.GetEquippedId(CustomizationCategory.Personagem);
            string accId = (currentCategory == CustomizationCategory.Acessorios && !string.IsNullOrEmpty(pendingVisualId))
                ? pendingVisualId : pm.GetEquippedId(CustomizationCategory.Acessorios);
            string wheelId = (currentCategory == CustomizationCategory.Rodas && !string.IsNullOrEmpty(pendingVisualId))
                ? pendingVisualId : pm.GetEquippedId(CustomizationCategory.Rodas);

            Color frameTint = bikeId == "bike_default" ? Color.white : (pm.Customizations.Find(c => c.id == bikeId)?.tintColor ?? Color.white);
            Color basketTint = basketId == "basket_default" ? Color.white : (pm.Customizations.Find(c => c.id == basketId)?.tintColor ?? Color.white);
            int outfitIdx = charId switch
            {
                "char_roupa_branca_preta"  => 1,
                "char_roupa_rosa_branca"   => 2,
                "char_roupa_amarela_jeans" => 3,
                "char_roupa_azul_legging"  => 4,
                "char_roupa_verde_shorts"  => 5,
                _                          => 0
            };

            Sprite baseBike = FlorestaSpriteFactory.LoadGirlBikeSprite();
            previewBaseBikeImg.sprite = StyleThemeManager.GetOrCreateThemedBikeSprite(baseBike, GameVisualTheme.Bosque, outfitIdx, frameTint, basketTint, wheelId);
            previewBaseBikeImg.enabled = previewBaseBikeImg.sprite != null;

            Sprite clothSp = StyleAccessoriesFactory.GetWardrobePiece(charId);
            previewClothingImg.sprite = clothSp;
            previewClothingImg.enabled = clothSp != null;

            Sprite helmetSp = StyleAccessoriesFactory.GetWardrobePiece(helmetId);
            previewHelmetImg.sprite = helmetSp;
            previewHelmetImg.enabled = helmetSp != null;

            Sprite accSp = StyleAccessoriesFactory.GetWardrobePiece(accId);
            previewAccessoryImg.sprite = accSp;
            previewAccessoryImg.enabled = accSp != null;

            string puppyId = (currentCategory == CustomizationCategory.Cachorrinho && !string.IsNullOrEmpty(pendingVisualId))
                ? pendingVisualId : pm.GetEquippedId(CustomizationCategory.Cachorrinho);
            string dogBreedId = (currentCategory == CustomizationCategory.RacasCachorro && !string.IsNullOrEmpty(pendingVisualId))
                ? pendingVisualId : pm.GetEquippedId(CustomizationCategory.RacasCachorro);

            if (previewPuppyImg != null)
            {
                if (dogBreedId == "breed_1" || dogBreedId == "breed_2")
                {
                    previewPuppyImg.sprite = StyleAccessoriesFactory.GetWardrobePreview(dogBreedId);
                }
                else
                {
                    Sprite[] pFrames = FlorestaSpriteFactory.GetBasketPuppyStateFrames(FlorestaSpriteFactory.PuppyAnimState.NaCestinha);
                    previewPuppyImg.sprite = (pFrames != null && pFrames.Length > 0) ? pFrames[0] : null;
                }
                previewPuppyImg.color = Color.white;
                previewPuppyImg.enabled = previewPuppyImg.sprite != null;
            }
            if (previewPuppyOutfitImg != null)
            {
                var outfitStyle = StyleAccessoriesFactory.GetPuppyWardrobeStyle(puppyId);
                previewPuppyOutfitImg.sprite = StyleAccessoriesFactory.GetOrCreatePuppyOutfitSprite(outfitStyle);
                previewPuppyOutfitImg.enabled = previewPuppyOutfitImg.sprite != null;
            }

            if (previewDetailTMP != null)
            {
                string bName = pm.Customizations.Find(c => c.id == bikeId)?.displayName ?? "Bike";
                string hName = pm.Customizations.Find(c => c.id == helmetId)?.displayName ?? "Capacete";
                previewDetailTMP.text = $"{bName}\n{hName}";
            }
        }

        // ─── UI Helpers ──────────────────────────────────────────────

        private GameObject CreatePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = StorybookUISpriteFactory.GetRoundedCardSprite();
            img.type = Image.Type.Sliced;
            img.color = col;
            return go;
        }

        private TextMeshProUGUI CreateTMP(Transform parent, string name, string text, int fontSize, Vector2 pos, Vector2 size, TextAlignmentOptions align, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            float boosted = Mathf.Round(fontSize * 1.26f);
            tmp.text = text;
            tmp.fontSize = boosted;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = align;
            tmp.color = col;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMax = boosted;
            tmp.fontSizeMin = Mathf.Max(14f, Mathf.Round(boosted * 0.72f));
            tmp.extraPadding = true;
            return tmp;
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color col, int fontSize, System.Action onClick)
        {
            GameObject go = CreatePanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, col);
            CreateTMP(go.transform, "Lbl", label, fontSize, Vector2.zero, size, TextAlignmentOptions.Center, Color.white).raycastTarget = false;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            btn.onClick.AddListener(() => onClick());
            return btn;
        }
    }
}
