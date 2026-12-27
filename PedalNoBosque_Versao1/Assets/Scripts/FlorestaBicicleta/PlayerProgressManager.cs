using System;
using System.Collections.Generic;
using UnityEngine;
using FlorestaTopDown;

namespace FlorestaBicicleta
{
    public enum CollectibleKind
    {
        Estrelas,
        Flores,
        Sementes,
        FolhasEspeciais,
        Cogumelos,
        PedrasBrilhantes,
        TesourosSecretos
    }

    public enum CustomizationCategory
    {
        Bicicletas,
        Cestas,
        Acessorios,
        Personagem,
        Cachorrinho,
        Capacetes,
        Rodas,
        Rastros,
        Buzinas,
        RacasCachorro
    }

    public enum PlayerSkillKind
    {
        Equilibrio,
        Pedalada,
        Exploracao,
        Faro,
        Jardinagem,
        Culinaria
    }

    public class AnimalBookEntry
    {
        public ParkSpriteFactory.AnimalKind kind;
        public string displayName;
        public string personality;
        public string favoriteFood;
        public string nativeRegion;
        public string curiosity;
    }

    public class AchievementDef
    {
        public string id;
        public string title;
        public string description;
        public int starReward;
    }

    public class CustomizationItemDef
    {
        public string id;
        public CustomizationCategory category;
        public string displayName;
        public string badgeText;
        public int starCost;
        public Color tintColor;
    }

    /// <summary>
    /// Etapa 7 â€” Gerenciador Central de Progresso, Livro de Descobertas, Colecionáveis,
    /// Conquistas e Personalização do PEDAL NO BOSQUE (com persistência local em JSON via SaveSystem).
    /// </summary>
    public class PlayerProgressManager : MonoBehaviour
    {
        public static PlayerProgressManager Instance { get; private set; }

        public PlayerSaveData Data { get; private set; }

        public readonly List<AnimalBookEntry> AnimalCatalog = new List<AnimalBookEntry>();
        public readonly List<AchievementDef> Achievements = new List<AchievementDef>();
        public readonly List<CustomizationItemDef> Customizations = new List<CustomizationItemDef>();

        public event Action<string, Color> OnMilestoneBanner;
        public event Action<AnimalBookEntry> OnAnimalDiscovered;
        public event Action OnCustomizationChanged;

        private void Awake()
        {
            Instance = this;
            BuildAnimalCatalog();
            BuildAchievements();
            BuildCustomizations();
            Data = SaveSystem.Load();
            RefreshSpecialRecipeUnlocks();
            PlayStoreCatalog.ApplyEntitlementsToProgress(this);
        }

        public void ReloadFromDisk()
        {
            Data = SaveSystem.Load();
            RefreshSpecialRecipeUnlocks();
            PlayStoreCatalog.ApplyEntitlementsToProgress(this);
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause && Data != null) SaveSystem.Save(Data);
        }

        private void OnApplicationQuit()
        {
            if (Data != null) SaveSystem.Save(Data);
        }

        // â”€â”€â”€ Catálogo do Livro dos Animais (14 espécies) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        private void BuildAnimalCatalog()
        {
            AnimalCatalog.Clear();
            AnimalCatalog.Add(new AnimalBookEntry
            {
                kind = ParkSpriteFactory.AnimalKind.Esquilo,
                displayName = "Esquilo",
                personality = "Curioso e brincalhão",
                favoriteFood = "Nozes e Sementes",
                nativeRegion = "Vale das Flores / Floresta dos Segredos",
                curiosity = "Adora esconder tesouros na terra fofa e compartilha diamantes com quem cuida dele!"
            });
            AnimalCatalog.Add(new AnimalBookEntry
            {
                kind = ParkSpriteFactory.AnimalKind.Coelho,
                displayName = "Coelho",
                personality = "Gentil e saltitante",
                favoriteFood = "Cenoura e Maçã",
                nativeRegion = "Vale das Flores / Vila dos Viajantes",
                curiosity = "Suas orelhas compridas ouvem a campainha da bicicleta de longe!"
            });
            AnimalCatalog.Add(new AnimalBookEntry
            {
                kind = ParkSpriteFactory.AnimalKind.Gato,
                displayName = "Gato",
                personality = "Carinhoso e companheiro",
                favoriteFood = "Suco e Sanduíche",
                nativeRegion = "Vila dos Viajantes",
                curiosity = "Quando fica bem alimentado, adora acompanhar a bicicleta soltando corações!"
            });
            AnimalCatalog.Add(new AnimalBookEntry
            {
                kind = ParkSpriteFactory.AnimalKind.Lobo,
                displayName = "Lobo",
                personality = "Protetor e cauteloso",
                favoriteFood = "Hot Dog e Mel",
                nativeRegion = "Floresta dos Segredos",
                curiosity = "Prefere quem chega bem devagar e com respeito; quando confia, vira um grande guardião."
            });
            AnimalCatalog.Add(new AnimalBookEntry
            {
                kind = ParkSpriteFactory.AnimalKind.Quati,
                displayName = "Quati",
                personality = "Alegre e farejador",
                favoriteFood = "Maçã e Mel",
                nativeRegion = "Vale das Águas",
                curiosity = "Usa seu focinho ágil para explorar frutas doces perto dos riachos."
            });
            AnimalCatalog.Add(new AnimalBookEntry
            {
                kind = ParkSpriteFactory.AnimalKind.Raposa,
                displayName = "Raposa",
                personality = "Esperta e observadora",
                favoriteFood = "Maçã e Sanduíche",
                nativeRegion = "Montanhas do Vento / Bosque da Lua",
                curiosity = "Move-se silenciosamente entre as colinas e adora admirar o pôr do sol."
            });
            AnimalCatalog.Add(new AnimalBookEntry
            {
                kind = ParkSpriteFactory.AnimalKind.Cervo,
                displayName = "Cervo",
                personality = "Sereno e elegante",
                favoriteFood = "Maçã e Cenoura",
                nativeRegion = "Montanhas do Vento / Vale das Águas",
                curiosity = "É um dos guardiões mais tranquilos da floresta e adora tardes calmas."
            });
            AnimalCatalog.Add(new AnimalBookEntry
            {
                kind = ParkSpriteFactory.AnimalKind.Ourico,
                displayName = "Ouriço",
                personality = "Tímido e doce",
                favoriteFood = "Maçã e Nozes",
                nativeRegion = "Vale das Flores / Floresta dos Segredos",
                curiosity = "Apesar dos espinhos, é super amigável e faz uma fungadinha fofa ao ganhar comida."
            });
            AnimalCatalog.Add(new AnimalBookEntry
            {
                kind = ParkSpriteFactory.AnimalKind.Guaxinim,
                displayName = "Guaxinim",
                personality = "Travesso e inventivo",
                favoriteFood = "Nozes e Coxinha",
                nativeRegion = "Floresta dos Segredos / Vila dos Viajantes",
                curiosity = "Com suas patinhas habilidosas, adora lavar frutas na água antes de comer!"
            });
            AnimalCatalog.Add(new AnimalBookEntry
            {
                kind = ParkSpriteFactory.AnimalKind.FilhoteUrso,
                displayName = "Filhote de Urso",
                personality = "Fofinho e guloso",
                favoriteFood = "Mel e Maçã",
                nativeRegion = "Montanhas do Vento / Bosque da Lua",
                curiosity = "Sente o cheirinho de mel dourado a metros de distância!"
            });
            AnimalCatalog.Add(new AnimalBookEntry
            {
                kind = ParkSpriteFactory.AnimalKind.Passarinhos,
                displayName = "Passarinhos",
                personality = "Cantores e festivos",
                favoriteFood = "Sementes e Maçã",
                nativeRegion = "Vale das Flores / Montanhas do Vento",
                curiosity = "Sempre viajam em dupla e cantam melodias alegres quando a bicicleta passa."
            });
            AnimalCatalog.Add(new AnimalBookEntry
            {
                kind = ParkSpriteFactory.AnimalKind.Castor,
                displayName = "Castor",
                personality = "Trabalhador e criativo",
                favoriteFood = "Cenoura e Nozes",
                nativeRegion = "Vale das Águas",
                curiosity = "É o grande engenheiro dos rios e ajuda a manter as margens sempre seguras!"
            });
            AnimalCatalog.Add(new AnimalBookEntry
            {
                kind = ParkSpriteFactory.AnimalKind.Sapo,
                displayName = "Sapo",
                personality = "Saltitante e tranquilo",
                favoriteFood = "Sementes e Suco",
                nativeRegion = "Vale das Águas",
                curiosity = "Adora descansar nas vitórias-régias e dar pulinhos alegres ao som da água."
            });
            AnimalCatalog.Add(new AnimalBookEntry
            {
                kind = ParkSpriteFactory.AnimalKind.CorujaNoturna,
                displayName = "Coruja Noturna",
                personality = "Sábia e misteriosa",
                favoriteFood = "Nozes e Mel",
                nativeRegion = "Bosque da Lua / Floresta dos Segredos",
                curiosity = "Seus grandes olhos dourados brilham sob o luar enquanto vigia os vaga-lumes."
            });
        }

        private void BuildAchievements()
        {
            Achievements.Clear();
            Achievements.Add(new AchievementDef { id = "first_feed", title = "Primeiro Carinho", description = "Alimente seu primeiro animal no bosque.", starReward = 2 });
            Achievements.Add(new AchievementDef { id = "first_km", title = "Primeira Viagem", description = "Pedale 1.0 km pelas trilhas do bosque.", starReward = 3 });
            Achievements.Add(new AchievementDef { id = "first_region", title = "Nova Paisagem", description = "Descubra uma nova região além do início.", starReward = 2 });
            Achievements.Add(new AchievementDef { id = "owl_night", title = "Amiga da Lua", description = "Encontre a sábia Coruja Noturna.", starReward = 3 });
            Achievements.Add(new AchievementDef { id = "squirrel_secret", title = "Segredo dos Diamantes", description = "Ajude o Esquilo a cavar e achar diamantes!", starReward = 5 });
            Achievements.Add(new AchievementDef { id = "ten_deliveries", title = "Entregadora do Bosque", description = "Faça 10 entregas felizes para animais ou moradores.", starReward = 4 });
            Achievements.Add(new AchievementDef { id = "animal_lover", title = "Diário Vivo", description = "Descubra 6 espécies diferentes no Livro dos Animais.", starReward = 4 });
            Achievements.Add(new AchievementDef { id = "six_regions", title = "Exploradora Completa", description = "Visite todas as 6 regiões do Pedal no Bosque!", starReward = 6 });
            Achievements.Add(new AchievementDef { id = "treasure_hunter", title = "Colecionadora", description = "Colete 10 itens especiais da natureza.", starReward = 4 });
        }

        private void BuildCustomizations()
        {
            Customizations.Clear();
            // Bicicletas (cores vibrantes e bem visíveis no quadro)
            Customizations.Add(new CustomizationItemDef { id = "bike_default", category = CustomizationCategory.Bicicletas, displayName = "Bike Clássica", badgeText = "Original", starCost = 0, tintColor = Color.white });
            Customizations.Add(new CustomizationItemDef { id = "bike_rosa", category = CustomizationCategory.Bicicletas, displayName = "Bike Rosa Flor", badgeText = "Rosa", starCost = 0, tintColor = new Color(1f, 0.24f, 0.60f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "bike_azul", category = CustomizationCategory.Bicicletas, displayName = "Bike Azul Celeste", badgeText = "Azul", starCost = 0, tintColor = new Color(0.14f, 0.58f, 1f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "bike_verde", category = CustomizationCategory.Bicicletas, displayName = "Bike Verde Bosque", badgeText = "Verde", starCost = 4, tintColor = new Color(0.14f, 0.78f, 0.34f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "bike_lilas", category = CustomizationCategory.Bicicletas, displayName = "Bike Lilás Sonho", badgeText = "Lilás", starCost = 5, tintColor = new Color(0.62f, 0.26f, 0.96f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "bike_amarela", category = CustomizationCategory.Bicicletas, displayName = "Bike Amarela Sol", badgeText = "Amarela", starCost = 5, tintColor = new Color(1f, 0.82f, 0.08f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "bike_estelar", category = CustomizationCategory.Bicicletas, displayName = "Bike Estelar Especial", badgeText = "Especial", starCost = 8, tintColor = new Color(0.36f, 0.24f, 0.86f, 1f) });

            // Cestas (cores fortes e bem visíveis)
            Customizations.Add(new CustomizationItemDef { id = "basket_default", category = CustomizationCategory.Cestas, displayName = "Cesta de Madeira", badgeText = "Madeira", starCost = 0, tintColor = new Color(0.76f, 0.56f, 0.34f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "basket_flores", category = CustomizationCategory.Cestas, displayName = "Cesta de Flores", badgeText = "Flores", starCost = 0, tintColor = new Color(1f, 0.24f, 0.58f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "basket_vime", category = CustomizationCategory.Cestas, displayName = "Cesta de Vime", badgeText = "Vime", starCost = 0, tintColor = new Color(0.94f, 0.54f, 0.12f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "basket_colorida", category = CustomizationCategory.Cestas, displayName = "Cesta Colorida", badgeText = "Festa", starCost = 5, tintColor = new Color(0.10f, 0.74f, 0.98f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "basket_lua", category = CustomizationCategory.Cestas, displayName = "Cesta da Lua", badgeText = "Temática", starCost = 7, tintColor = new Color(0.48f, 0.30f, 0.98f, 1f) });

            // Acessórios
            Customizations.Add(new CustomizationItemDef { id = "acc_default", category = CustomizationCategory.Acessorios, displayName = "Campainha Clássica", badgeText = "Trim!", starCost = 0, tintColor = Color.white });
            Customizations.Add(new CustomizationItemDef { id = "acc_capacete", category = CustomizationCategory.Acessorios, displayName = "Capacete Florido", badgeText = "Flor", starCost = 3, tintColor = new Color(1f, 0.72f, 0.84f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "acc_lanterna", category = CustomizationCategory.Acessorios, displayName = "Lanterna Dourada", badgeText = "Brilho", starCost = 5, tintColor = new Color(1f, 0.90f, 0.42f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "acc_borboletas", category = CustomizationCategory.Acessorios, displayName = "Enfeite Borboletas", badgeText = "Voo", starCost = 6, tintColor = new Color(0.62f, 0.92f, 1f, 1f) });

            // Personagem (Cabelo Longo Florido padrão + Rabo de Cavalo liberado de início para alternar quando quiser!)
            Customizations.Add(new CustomizationItemDef { id = "char_default", category = CustomizationCategory.Personagem, displayName = "Cabelo Longo Florido", badgeText = "Longo", starCost = 0, tintColor = new Color(0.84f, 0.57f, 0.30f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "char_rabo_cavalo", category = CustomizationCategory.Personagem, displayName = "Rabo de Cavalo", badgeText = "Laço", starCost = 0, tintColor = new Color(1f, 0.52f, 0.72f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "char_chapeu", category = CustomizationCategory.Personagem, displayName = "Chapéu de Palha", badgeText = "Sol", starCost = 3, tintColor = new Color(1f, 0.90f, 0.56f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "char_laco", category = CustomizationCategory.Personagem, displayName = "Laço Lavanda", badgeText = "Lavanda", starCost = 4, tintColor = new Color(0.84f, 0.74f, 1f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "char_capa", category = CustomizationCategory.Personagem, displayName = "Capa Exploradora", badgeText = "Aventura", starCost = 6, tintColor = new Color(0.56f, 0.92f, 0.74f, 1f) });
            AddWardrobeItem("char_colete_mel", CustomizationCategory.Personagem, "Colete Mel", new Color(.78f, .55f, .28f), 0);
            AddWardrobeItem("char_colete_amora", CustomizationCategory.Personagem, "Colete Amora", new Color(.54f, .36f, .47f), 2);
            AddWardrobeItem("char_roupa_branca_preta", CustomizationCategory.Personagem, "Blusa Branca & Calça Preta", new Color(0.92f, 0.94f, 0.96f), 0);
            AddWardrobeItem("char_roupa_rosa_branca", CustomizationCategory.Personagem, "Camisa Rosa & Calça Branca", new Color(0.98f, 0.56f, 0.74f), 0);
            AddWardrobeItem("char_roupa_amarela_jeans", CustomizationCategory.Personagem, "Camisa Amarela & Jeans", new Color(0.99f, 0.86f, 0.30f), 2);
            AddWardrobeItem("char_roupa_azul_legging", CustomizationCategory.Personagem, "Manga Longa & Legging", new Color(0.46f, 0.62f, 0.86f), 3);
            AddWardrobeItem("char_roupa_verde_shorts", CustomizationCategory.Personagem, "Camisa Verde & Shorts", new Color(0.36f, 0.76f, 0.46f), 4);
            AddWardrobeItem("acc_lenco_amora", CustomizationCategory.Acessorios, "Lenço Amora", new Color(.67f, .39f, .51f), 0);
            AddWardrobeItem("helmet_default", CustomizationCategory.Capacetes, "Capacete original", new Color(.25f, .66f, .67f), 0);
            AddWardrobeItem("helmet_salvia", CustomizationCategory.Capacetes, "Capacete Sálvia", new Color(.39f, .56f, .46f), 0);
            AddWardrobeItem("helmet_lavanda", CustomizationCategory.Capacetes, "Capacete Lavanda", new Color(.57f, .48f, .68f), 2);
            AddWardrobeItem("helmet_raposa", CustomizationCategory.Capacetes, "Touca de Raposa", new Color(.94f, .49f, .24f), 0);
            AddWardrobeItem("char_capa_amarela", CustomizationCategory.Personagem, "Capa Amarela", new Color(.97f, .80f, .24f), 0);
            AddWardrobeItem("acc_cachecol_outono", CustomizationCategory.Acessorios, "Cachecol Outono", new Color(.90f, .42f, .22f), 0);
            AddWardrobeItem("helmet_ceu", CustomizationCategory.Capacetes, "Capacete Céu", new Color(.34f, .49f, .62f), 0);
            AddWardrobeItem("char_colete_folha", CustomizationCategory.Personagem, "Colete Folha", new Color(.35f, .49f, .40f), 0);
            AddWardrobeItem("acc_lenco_mel", CustomizationCategory.Acessorios, "Lenço Mel", new Color(.72f, .50f, .27f), 0);

            // Cachorrinho (roupinhas personalizadas já disponíveis para vestir o cachorrinho na cesta!)
            Customizations.Add(new CustomizationItemDef { id = "puppy_default", category = CustomizationCategory.Cachorrinho, displayName = "Coleira de Flor", badgeText = "Flor", starCost = 0, tintColor = new Color(0.28f, 0.76f, 0.74f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "puppy_sueter", category = CustomizationCategory.Cachorrinho, displayName = "Suéter Listrado", badgeText = "Suéter", starCost = 0, tintColor = new Color(0.98f, 0.54f, 0.72f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "puppy_capinha", category = CustomizationCategory.Cachorrinho, displayName = "Capinha Real", badgeText = "Real", starCost = 0, tintColor = new Color(0.28f, 0.50f, 0.88f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "puppy_lenco", category = CustomizationCategory.Cachorrinho, displayName = "Bandana Vermelha", badgeText = "Lenço", starCost = 0, tintColor = new Color(1f, 0.42f, 0.46f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "puppy_coleira", category = CustomizationCategory.Cachorrinho, displayName = "Coleira Estrelinha", badgeText = "Estrela", starCost = 4, tintColor = new Color(1f, 0.88f, 0.34f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "puppy_oculos", category = CustomizationCategory.Cachorrinho, displayName = "Óculos de Aventura", badgeText = "Estiloso", starCost = 5, tintColor = new Color(0.48f, 0.84f, 1f, 1f) });

            // Rodas / Pneus
            Customizations.Add(new CustomizationItemDef { id = "wheel_default", category = CustomizationCategory.Rodas, displayName = "Pneu Clássico", badgeText = "Original", starCost = 0, tintColor = Color.white });
            Customizations.Add(new CustomizationItemDef { id = "wheel_branca", category = CustomizationCategory.Rodas, displayName = "Pneu Branco Retrô", badgeText = "Retrô", starCost = 0, tintColor = new Color(0.96f, 0.94f, 0.86f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "wheel_dourada", category = CustomizationCategory.Rodas, displayName = "Aro Dourado", badgeText = "Ouro", starCost = 0, tintColor = new Color(1f, 0.82f, 0.16f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "wheel_arcoiris", category = CustomizationCategory.Rodas, displayName = "Brilho Arco-Íris", badgeText = "Arco-Íris", starCost = 4, tintColor = new Color(0.96f, 0.42f, 0.88f, 1f) });

            // Rastros / Partículas atrás da bicicleta
            Customizations.Add(new CustomizationItemDef { id = "trail_default", category = CustomizationCategory.Rastros, displayName = "Sem Rastro", badgeText = "Natural", starCost = 0, tintColor = Color.white });
            Customizations.Add(new CustomizationItemDef { id = "trail_petalas", category = CustomizationCategory.Rastros, displayName = "Pétalas de Flores", badgeText = "Flores", starCost = 0, tintColor = new Color(1f, 0.56f, 0.78f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "trail_estrelas", category = CustomizationCategory.Rastros, displayName = "Estrelinhas", badgeText = "Brilho", starCost = 0, tintColor = new Color(1f, 0.90f, 0.28f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "trail_folhas", category = CustomizationCategory.Rastros, displayName = "Folhas de Outono", badgeText = "Outono", starCost = 3, tintColor = new Color(0.96f, 0.54f, 0.18f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "trail_coracoes", category = CustomizationCategory.Rastros, displayName = "Corações", badgeText = "Carinho", starCost = 4, tintColor = new Color(1f, 0.34f, 0.48f, 1f) });

            // Buzinas / Sons da Campainha
            Customizations.Add(new CustomizationItemDef { id = "bell_default", category = CustomizationCategory.Buzinas, displayName = "Campainha Clássica", badgeText = "Trim!", starCost = 0, tintColor = Color.white });
            Customizations.Add(new CustomizationItemDef { id = "bell_magica", category = CustomizationCategory.Buzinas, displayName = "Sininho Mágico", badgeText = "Mágico", starCost = 0, tintColor = new Color(0.68f, 0.54f, 1f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "bell_pato", category = CustomizationCategory.Buzinas, displayName = "Buzina de Pato", badgeText = "Quá!", starCost = 0, tintColor = new Color(1f, 0.80f, 0.20f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "bell_vento", category = CustomizationCategory.Buzinas, displayName = "Sininho de Vento", badgeText = "Suave", starCost = 3, tintColor = new Color(0.46f, 0.86f, 0.88f, 1f) });

            // Raças / Cores do Cachorrinho na Cesta
            Customizations.Add(new CustomizationItemDef { id = "breed_0", category = CustomizationCategory.RacasCachorro, displayName = "Cachorrinho Caramelo", badgeText = "Caramelo", starCost = 0, tintColor = Color.white });
            Customizations.Add(new CustomizationItemDef { id = "breed_1", category = CustomizationCategory.RacasCachorro, displayName = "Cachorrinho Creme", badgeText = "Creme", starCost = 0, tintColor = new Color(1f, 0.96f, 0.84f, 1f) });
            Customizations.Add(new CustomizationItemDef { id = "breed_2", category = CustomizationCategory.RacasCachorro, displayName = "Cachorrinho Chocolate", badgeText = "Chocolate", starCost = 0, tintColor = new Color(0.74f, 0.52f, 0.36f, 1f) });
        }

        // â”€â”€â”€ API de Progresso, Descobertas e Colecionáveis â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        public bool IsAnimalDiscovered(ParkSpriteFactory.AnimalKind kind)
        {
            return Data != null && Data.discoveredAnimals.Contains(kind.ToString());
        }

        public void RecordAnimalDiscovery(ParkSpriteFactory.AnimalKind kind)
        {
            if (Data == null) return;
            string key = kind.ToString();
            if (kind == ParkSpriteFactory.AnimalKind.CorujaNoturna && !Data.owlMet)
            {
                Data.owlMet = true;
                TryUnlockAchievement("owl_night");
            }

            if (Data.discoveredAnimals.Contains(key)) return;

            Data.discoveredAnimals.Add(key);
            AnimalBookEntry entry = AnimalCatalog.Find(a => a.kind == kind);
            string name = entry != null ? entry.displayName : key;

            FlorestaSoundFX.Instance?.PlayStar();
            if (OnAnimalDiscovered != null)
            {
                OnAnimalDiscovered.Invoke(entry ?? new AnimalBookEntry
                {
                    kind = kind,
                    displayName = name,
                    nativeRegion = "Bosque",
                    favoriteFood = "Petisco"
                });
            }
            else
            {
                OnMilestoneBanner?.Invoke($"Nova descoberta no Livro dos Animais: {name}!", new Color(1f, 0.92f, 0.56f, 1f));
            }

            if (Data.discoveredAnimals.Count >= 6)
                TryUnlockAchievement("animal_lover");

            SaveSystem.Save(Data);
        }

        public bool HasAlbumMoment(string momentId)
        {
            return Data != null && Data.albumMoments != null && Data.albumMoments.Contains(momentId);
        }

        public void RecordAlbumMoment(string momentId, string title)
        {
            if (Data == null || string.IsNullOrEmpty(momentId)) return;
            if (Data.albumMoments == null) Data.albumMoments = new List<string>();
            if (Data.albumMoments.Contains(momentId)) return;

            Data.albumMoments.Add(momentId); Data.starsAvailable += 1; Data.totalStarsEarned += 1; AddCollectible(CollectibleKind.Estrelas, 1, saveNow: false);
            SaveSystem.Save(Data);
            if (!string.IsNullOrEmpty(title))
                OnMilestoneBanner?.Invoke($"Álbum do Bosque: {title}", new Color(0.98f, 0.90f, 0.56f, 1f));
        }

        public void RecordBiomeVisited(BiomeType biome)
        {
            if (Data == null) return;
            string key = biome.ToString();
            if (Data.visitedBiomes.Contains(key)) return;

            Data.visitedBiomes.Add(key);
            if (Data.visitedBiomes.Count >= 2)
                TryUnlockAchievement("first_region");
            if (Data.visitedBiomes.Count >= 6)
                TryUnlockAchievement("six_regions");

            SaveSystem.Save(Data);
        }



        public void RecordDelivery(bool isSquirrelSecret = false)
        {
            if (Data == null) return;
            Data.totalDeliveries++;
            RefreshSpecialRecipeUnlocks();
            if (Data.totalDeliveries == 1)
                TryUnlockAchievement("first_feed");
            if (Data.totalDeliveries >= 10)
                TryUnlockAchievement("ten_deliveries");

            if (isSquirrelSecret && !Data.squirrelSecretFound)
            {
                Data.squirrelSecretFound = true;
                AddCollectible(CollectibleKind.TesourosSecretos, 1);
                TryUnlockAchievement("squirrel_secret");
            }
            EvaluateVillageEvolution();
            SaveSystem.Save(Data);
        }



        public bool IsRecipeUnlocked(FoodType recipe)
        {
            if (Data == null) return false;
            if (recipe == FoodType.Sanduiche || recipe == FoodType.HotDog) return true;
            return Data.unlockedRecipes.Contains(recipe.ToString());
        }

        private void RefreshSpecialRecipeUnlocks()
        {
            if (Data == null) return;
            if (Data.totalDeliveries >= 3) UnlockSpecialRecipe(FoodType.SaladaFrutasBosque);
            if (Data.totalDeliveries >= 8) UnlockSpecialRecipe(FoodType.CestaDaLua);
            if (Data.totalDeliveries >= 3) UnlockSpecialRecipe(FoodType.TortinhaDeMaca);
            if (Data.totalDeliveries >= 5) UnlockSpecialRecipe(FoodType.GeleiaSilvestre);
            if (GetSkillLevel(PlayerSkillKind.Culinaria) >= 2)
            {
                UnlockSpecialRecipe(FoodType.TortinhaDeMaca);
                UnlockSpecialRecipe(FoodType.GeleiaSilvestre);
            }
        }

        private void UnlockSpecialRecipe(FoodType recipe)
        {
            string key = recipe.ToString();
            if (Data.unlockedRecipes.Contains(key)) return;
            Data.unlockedRecipes.Add(key);
            FlorestaSoundFX.Instance?.PlayDiamond();
            OnMilestoneBanner?.Invoke(
                $"Nova receita desbloqueada: {FoodInfo.GetDisplayName(recipe)}! Prepare-a na Cozinha do Bosque.",
                new Color(1f, 0.88f, 0.50f, 1f));
        }

        public void RecordAdventureAction(TrailAdventureEvent.EventKind eventKind)
        {
            if (Data == null) return;
            switch (eventKind)
            {
                case TrailAdventureEvent.EventKind.FloresMurchas:
                    Data.flowersWateredCount++;
                    RecordSkillProgress(PlayerSkillKind.Jardinagem, saveNow: false);
                    break;
                case TrailAdventureEvent.EventKind.PonteQuebrada:
                    Data.bridgesRepairedCount++;
                    Data.castorBridgeRepaired = true;
                    break;
                case TrailAdventureEvent.EventKind.PonteCastorPronta:
                    Data.castorBridgeFollowupScheduled = true;
                    break;
                case TrailAdventureEvent.EventKind.OuricoProcurandoAbrigo:
                    if (Data.hedgehogStoryStage == 0) Data.hedgehogStoryStage = 1;
                    RecordAnimalDiscovery(ParkSpriteFactory.AnimalKind.Ourico);
                    break;
                case TrailAdventureEvent.EventKind.OuricoTocaBloqueada:
                    if (Data.hedgehogStoryStage == 1) Data.hedgehogStoryStage = 2;
                    RecordAnimalDiscovery(ParkSpriteFactory.AnimalKind.Ourico);
                    break;
                case TrailAdventureEvent.EventKind.OuricoReconstruirAbrigo:
                    if (Data.hedgehogStoryStage == 2) Data.hedgehogStoryStage = 3;
                    RecordAnimalDiscovery(ParkSpriteFactory.AnimalKind.Ourico);
                    break;
                case TrailAdventureEvent.EventKind.OuricoCelebraComAnimais:
                    if (Data.hedgehogStoryStage == 3) Data.hedgehogStoryStage = 4;
                    RecordAnimalDiscovery(ParkSpriteFactory.AnimalKind.Ourico);
                    break;
                case TrailAdventureEvent.EventKind.PassaroCaido:
                    Data.birdsRescuedCount++;
                    break;
                default:
                    Data.totalDeliveries++;
                    break;
            }
            RefreshSpecialRecipeUnlocks();
            EvaluateVillageEvolution();
            SaveSystem.Save(Data);
        }



        public bool TryScheduleCastorBridgeFollowup()
        {
            if (Data == null || !Data.castorBridgeRepaired || Data.castorBridgeFollowupScheduled) return false;
            Data.castorBridgeFollowupScheduled = true;
            SaveSystem.Save(Data);
            return true;
        }

        public void EvaluateVillageEvolution()
        {
            if (Data == null) return;
            int totalGoodDeeds = Data.totalDeliveries + Data.flowersWateredCount + Data.bridgesRepairedCount + Data.birdsRescuedCount;
            int newLevel = totalGoodDeeds >= 10 ? 3 : (totalGoodDeeds >= 6 ? 2 : (totalGoodDeeds >= 3 ? 1 : 0));

            if (newLevel > Data.villageEvolutionLevel)
            {
                Data.villageEvolutionLevel = newLevel;
                string levelName = newLevel == 1 ? "Vila Florida" : (newLevel == 2 ? "Praca Festiva" : "Vila Encantada");
                FlorestaSoundFX.Instance?.PlayDiamond();
                OnMilestoneBanner?.Invoke($"A Vila dos Viajantes evoluiu para o Nivel {newLevel}: {levelName}!", new Color(1f, 0.90f, 0.56f, 1f));
            }
        }

        public void RecordDistanceKm(float km)
        {
            if (Data == null) return;
            if (km > Data.bestDistanceKm) Data.bestDistanceKm = km;
            if (km >= 1.0f) TryUnlockAchievement("first_km");
            int reachedSteps = Mathf.FloorToInt(km * 2f);
            if (reachedSteps > Data.pedalingDistanceSteps)
            {
                int gainedSteps = reachedSteps - Data.pedalingDistanceSteps;
                Data.pedalingDistanceSteps = reachedSteps;
                RecordSkillProgress(PlayerSkillKind.Pedalada, gainedSteps, saveNow: false);
                SaveSystem.Save(Data);
            }
        }

        private const int SkillLevelOneXp = 3;
        private const int SkillLevelTwoXp = 8;
        private const int SkillLevelThreeXp = 15;

        public int GetSkillXp(PlayerSkillKind skill)
        {
            if (Data == null) return 0;
            switch (skill)
            {
                case PlayerSkillKind.Equilibrio: return Data.balanceSkillXp;
                case PlayerSkillKind.Pedalada: return Data.pedalingSkillXp;
                case PlayerSkillKind.Exploracao: return Data.explorationSkillXp;
                case PlayerSkillKind.Faro: return Data.puppyScentSkillXp;
                case PlayerSkillKind.Jardinagem: return Data.gardeningSkillXp;
                case PlayerSkillKind.Culinaria: return Data.cookingSkillXp;
                default: return 0;
            }
        }

        public int GetSkillLevel(PlayerSkillKind skill)
        {
            int xp = GetSkillXp(skill);
            return xp >= SkillLevelThreeXp ? 3 : (xp >= SkillLevelTwoXp ? 2 : (xp >= SkillLevelOneXp ? 1 : 0));
        }

        public void RecordSkillProgress(PlayerSkillKind skill, int amount = 1, bool saveNow = true)
        {
            if (Data == null || amount <= 0) return;
            int previousLevel = GetSkillLevel(skill);
            switch (skill)
            {
                case PlayerSkillKind.Equilibrio: Data.balanceSkillXp += amount; break;
                case PlayerSkillKind.Pedalada: Data.pedalingSkillXp += amount; break;
                case PlayerSkillKind.Exploracao: Data.explorationSkillXp += amount; break;
                case PlayerSkillKind.Faro: Data.puppyScentSkillXp += amount; break;
                case PlayerSkillKind.Jardinagem: Data.gardeningSkillXp += amount; break;
                case PlayerSkillKind.Culinaria: Data.cookingSkillXp += amount; break;
            }

            int newLevel = GetSkillLevel(skill);
            if (newLevel > previousLevel)
            {
                FlorestaSoundFX.Instance?.PlayDiamond();
                OnMilestoneBanner?.Invoke(
                    $"{GetSkillDisplayName(skill)} evoluiu para o nível {newLevel}. {GetSkillBenefit(skill, newLevel)}",
                    new Color(0.76f, 0.96f, 0.72f, 1f));
                if (skill == PlayerSkillKind.Culinaria) RefreshSpecialRecipeUnlocks();
            }
            if (saveNow) SaveSystem.Save(Data);
        }

        public string GetSkillsSummary()
        {
            return "HABILIDADES DA AVENTURA\n"
                + SkillLine(PlayerSkillKind.Equilibrio, "Equilíbrio") + "\n"
                + SkillLine(PlayerSkillKind.Pedalada, "Pedalada") + "\n"
                + SkillLine(PlayerSkillKind.Exploracao, "Exploração") + "\n"
                + SkillLine(PlayerSkillKind.Faro, "Faro do cachorro") + "\n"
                + SkillLine(PlayerSkillKind.Jardinagem, "Jardinagem") + "\n"
                + SkillLine(PlayerSkillKind.Culinaria, "Culinária");
        }

        private string SkillLine(PlayerSkillKind skill, string label)
        {
            int level = GetSkillLevel(skill);
            int xp = GetSkillXp(skill);
            int next = level == 0 ? SkillLevelOneXp : (level == 1 ? SkillLevelTwoXp : SkillLevelThreeXp);
            return level >= 3 ? $"{label}: Nv. 3 (máximo)" : $"{label}: Nv. {level} â€” {xp}/{next}";
        }

        public static string GetSkillDisplayName(PlayerSkillKind skill)
        {
            switch (skill)
            {
                case PlayerSkillKind.Equilibrio: return "Equilíbrio";
                case PlayerSkillKind.Pedalada: return "Pedalada";
                case PlayerSkillKind.Exploracao: return "Exploração";
                case PlayerSkillKind.Faro: return "Faro do cachorro";
                case PlayerSkillKind.Jardinagem: return "Jardinagem";
                case PlayerSkillKind.Culinaria: return "Culinária";
                default: return "Habilidade";
            }
        }

        private static string GetSkillBenefit(PlayerSkillKind skill, int level)
        {
            switch (skill)
            {
                case PlayerSkillKind.Equilibrio: return level == 3 ? "A cesta já não perde lanches nos tropeços." : "A menina se recupera melhor dos obstáculos.";
                case PlayerSkillKind.Pedalada: return "As subidas ficam um pouco mais fáceis.";
                case PlayerSkillKind.Exploracao: return "A menina alcança uma área maior a pé.";
                case PlayerSkillKind.Faro: return "O cachorrinho fareja pistas de mais longe.";
                case PlayerSkillKind.Jardinagem: return "Canteiros maduros podem render mais frutas.";
                case PlayerSkillKind.Culinaria: return "A cozinha pode liberar receitas especiais.";
                default: return "";
            }
        }

        public void AddStars(int amount)
        {
            if (Data == null || amount <= 0) return;
            Data.starsAvailable += amount;
            Data.totalStarsEarned += amount;
            AddCollectible(CollectibleKind.Estrelas, amount, saveNow: false);
            SaveSystem.Save(Data);
        }



        public void AddCollectible(CollectibleKind kind, int amount = 1, bool saveNow = true)
        {
            if (Data == null || amount <= 0) return;
            string key = kind.ToString();
            CollectibleSaveEntry entry = Data.collectibles.Find(c => c.key == key);
            if (entry == null)
            {
                entry = new CollectibleSaveEntry { key = key, count = 0 };
                Data.collectibles.Add(entry);
            }
            entry.count += amount;

            if (GetTotalNatureCollectibles() >= 10)
                TryUnlockAchievement("treasure_hunter");

            if (saveNow) SaveSystem.Save(Data);
        }

        public int GetCollectibleCount(CollectibleKind kind)
        {
            if (Data == null) return 0;
            CollectibleSaveEntry entry = Data.collectibles.Find(c => c.key == kind.ToString());
            return entry != null ? entry.count : 0;
        }

        public int GetTotalNatureCollectibles()
        {
            if (Data == null) return 0;
            int total = 0;
            for (int i = 0; i < Data.collectibles.Count; i++)
            {
                if (Data.collectibles[i].key != CollectibleKind.Estrelas.ToString())
                    total += Data.collectibles[i].count;
            }
            return total;
        }

        public bool IsAchievementUnlocked(string id)
        {
            return Data != null && Data.unlockedAchievements.Contains(id);
        }

        public void TryUnlockAchievement(string id)
        {
            if (Data == null || Data.unlockedAchievements.Contains(id)) return;
            AchievementDef def = Achievements.Find(a => a.id == id);
            if (def == null) return;

            Data.unlockedAchievements.Add(id);
            Data.starsAvailable += def.starReward;
            Data.totalStarsEarned += def.starReward;
            AddCollectible(CollectibleKind.Estrelas, def.starReward, saveNow: false);

            FlorestaSoundFX.Instance?.PlayDiamond();
            OnMilestoneBanner?.Invoke($"Medalha desbloqueada: {def.title}! (+{def.starReward} Estrelas)", new Color(1f, 0.88f, 0.42f, 1f));
            SaveSystem.Save(Data);
        }



        // â”€â”€â”€ Personalização (Desbloquear, Equipar e Retirar) â”€â”€â”€â”€â”€â”€â”€â”€â”€

        public bool IsCustomizationUnlocked(string itemId)
        {
            if (Data == null) return false;
            if (Data.unlockedCustomizations.Contains(itemId)) return true;
            CustomizationItemDef def = Customizations.Find(c => c.id == itemId);
            return def != null && def.starCost <= 0;
        }

        private void AddWardrobeItem(string id, CustomizationCategory category, string name, Color tint, int cost)
        {
            Customizations.Add(new CustomizationItemDef
            {
                id = id, category = category, displayName = name, tintColor = tint, starCost = cost
            });
        }

        public string GetEquippedId(CustomizationCategory cat)
        {
            if (Data == null) return "";
            switch (cat)
            {
                case CustomizationCategory.Bicicletas:  return Data.equippedBike;
                case CustomizationCategory.Cestas:      return Data.equippedBasket;
                case CustomizationCategory.Acessorios:  return Data.equippedAccessory;
                case CustomizationCategory.Personagem:  return Data.equippedCharacter;
                case CustomizationCategory.Cachorrinho:   return Data.equippedPuppy;
                case CustomizationCategory.Capacetes:     return Data.equippedHelmet;
                case CustomizationCategory.Rodas:         return Data.equippedWheel;
                case CustomizationCategory.Rastros:       return Data.equippedTrail;
                case CustomizationCategory.Buzinas:       return Data.equippedBell;
                case CustomizationCategory.RacasCachorro: return Data.equippedDogBreed;
                default: return "";
            }
        }

        public CustomizationItemDef GetEquippedDef(CustomizationCategory cat)
        {
            string id = GetEquippedId(cat);
            return Customizations.Find(c => c.id == id);
        }

        public bool UnlockCustomizationCategories(params CustomizationCategory[] categories)
        {
            if (Data == null || categories == null || categories.Length == 0) return false;
            bool unlockedAny = false;
            for (int i = 0; i < Customizations.Count; i++)
            {
                CustomizationItemDef def = Customizations[i];
                if (def == null) continue;
                bool matchesCategory = false;
                for (int c = 0; c < categories.Length; c++)
                {
                    if (def.category == categories[c])
                    {
                        matchesCategory = true;
                        break;
                    }
                }
                if (!matchesCategory || Data.unlockedCustomizations.Contains(def.id)) continue;
                Data.unlockedCustomizations.Add(def.id);
                unlockedAny = true;
            }
            if (unlockedAny) OnCustomizationChanged?.Invoke();
            return unlockedAny;
        }

        public bool TryUnlockOrToggleEquip(string itemId, out string feedback)
        {
            feedback = "";
            if (Data == null) return false;
            CustomizationItemDef item = Customizations.Find(c => c.id == itemId);
            if (item == null) return false;

            if (!IsCustomizationUnlocked(itemId))
            {
                if (Data.starsAvailable < item.starCost)
                {
                    feedback = $"Precisa de {item.starCost} Estrelas (voce tem {Data.starsAvailable}).";
                    FlorestaSoundFX.Instance?.PlayWrong();
                    return false;
                }
                Data.starsAvailable -= item.starCost;
                Data.unlockedCustomizations.Add(itemId);
                EquipItem(item);
                FlorestaSoundFX.Instance?.PlayDiamond();
                feedback = $"Desbloqueou e equipou: {item.displayName}!";
                SaveSystem.Save(Data);
                OnCustomizationChanged?.Invoke();
                return true;
            }

            // Se já está equipado, clicar novamente retira e volta ao padrão da categoria!
            if (GetEquippedId(item.category) == itemId)
            {
                string defaultId = GetDefaultId(item.category);
                SetEquippedId(item.category, defaultId);
                feedback = itemId == defaultId ? $"{item.displayName} já está ativo." : $"Retirou {item.displayName}.";
            }
            else
            {
                EquipItem(item);
                feedback = $"Equipou: {item.displayName}!";
            }

            FlorestaSoundFX.Instance?.PlayHappy();
            SaveSystem.Save(Data);
            OnCustomizationChanged?.Invoke();
            return true;
        }

        private void EquipItem(CustomizationItemDef item)
        {
            SetEquippedId(item.category, item.id);
        }

        private void SetEquippedId(CustomizationCategory cat, string id)
        {
            switch (cat)
            {
                case CustomizationCategory.Bicicletas:  Data.equippedBike = id; break;
                case CustomizationCategory.Cestas:      Data.equippedBasket = id; break;
                case CustomizationCategory.Acessorios:  Data.equippedAccessory = id; break;
                case CustomizationCategory.Personagem:  Data.equippedCharacter = id; break;
                case CustomizationCategory.Cachorrinho:   Data.equippedPuppy = id; break;
                case CustomizationCategory.Capacetes:     Data.equippedHelmet = id; break;
                case CustomizationCategory.Rodas:         Data.equippedWheel = id; break;
                case CustomizationCategory.Rastros:       Data.equippedTrail = id; break;
                case CustomizationCategory.Buzinas:       Data.equippedBell = id; break;
                case CustomizationCategory.RacasCachorro: Data.equippedDogBreed = id; break;
            }
        }

        private static string GetDefaultId(CustomizationCategory cat)
        {
            switch (cat)
            {
                case CustomizationCategory.Bicicletas:    return "bike_default";
                case CustomizationCategory.Cestas:        return "basket_default";
                case CustomizationCategory.Acessorios:    return "acc_default";
                case CustomizationCategory.Personagem:    return "char_default";
                case CustomizationCategory.Cachorrinho:   return "puppy_default";
                case CustomizationCategory.Capacetes:     return "helmet_default";
                case CustomizationCategory.Rodas:         return "wheel_default";
                case CustomizationCategory.Rastros:       return "trail_default";
                case CustomizationCategory.Buzinas:       return "bell_default";
                case CustomizationCategory.RacasCachorro: return "breed_0";
                default: return "bike_default";
            }
        }

        public static string GetCollectibleDisplayName(CollectibleKind kind)
        {
            switch (kind)
            {
                case CollectibleKind.Estrelas:         return "Estrelas";
                case CollectibleKind.Flores:           return "Flores";
                case CollectibleKind.Sementes:         return "Sementes";
                case CollectibleKind.FolhasEspeciais:  return "Folhas Especiais";
                case CollectibleKind.Cogumelos:        return "Cogumelos";
                case CollectibleKind.PedrasBrilhantes: return "Pedras Brilhantes";
                case CollectibleKind.TesourosSecretos: return "Tesouros Secretos";
                default: return "Colecionável";
            }
        }
    }
}
