using System;
using UnityEngine;
#if PEDAL_LEVELPLAY
using Unity.Services.LevelPlay;
#endif
#if USE_ADMOB
using GoogleMobileAds.Api;
#endif

namespace FlorestaBicicleta
{
    /// <summary>
    /// Gerenciador central de Monetização por Anúncios (Wisocki Studios Pattern: Unity LevelPlay + Unity Ads Bidding).
    /// Carrega automaticamente MonetizationConfig de Assets/Resources/MonetizationConfig.asset.
    ///
    /// Fluxo visível de anúncios:
    /// - Intersticial ao iniciar o jogo (Jogar / Continuar), respeitando HasFullNoAds e cooldown.
    /// - Anúncio Premiado no meio da partida ao colher flores (ganha estrelas ao assistir ao vídeo).
    /// - Botões extras de Anúncio Premiado na Missão Concluída e na Oficina.
    /// </summary>
    public class MonetizationAdsManager : MonoBehaviour
    {
        public static MonetizationAdsManager Instance { get; private set; }

        [Header("Configuração (opcional — se vazio, carrega de Resources/MonetizationConfig)")]
        [SerializeField] private MonetizationConfig config;

        public event Action<string> OnAdFeedback;

        private float lastInterstitialTime = -999f;
        private float lastSwapAdTime = -999f;
        private float lastFlowerAdTime = -999f;
        private int flowersCollectedThisSession = 0;
        private bool pendingGameStartInterstitial = false;
        private Action<bool> pendingRewardCallback;
        private int pendingStarReward = 0;
        private bool adPausedGameplay = false;
        private float timeScaleBeforeAd = 1f;

#if PEDAL_LEVELPLAY
        private LevelPlayRewardedAd levelPlayRewardedAd;
        private LevelPlayInterstitialAd levelPlayInterstitialAd;
        private bool levelPlayInitialized = false;
#endif

#if USE_ADMOB
        private RewardedAd admobRewarded;
        private InterstitialAd admobInterstitial;
        [SerializeField] private string admobRewardedAndroidId = "ca-app-pub-3940256099942544/5224354917";
        [SerializeField] private string admobInterstitialAndroidId = "ca-app-pub-3940256099942544/1033173712";
#endif

        public static bool IsAnyAdSdkLinked
        {
            get
            {
#if PEDAL_LEVELPLAY || USE_ADMOB
                return true;
#else
                return false;
#endif
            }
        }

        public MonetizationConfig Config
        {
            get
            {
                if (config == null) config = MonetizationConfig.LoadFromResources();
                return config;
            }
        }

        public static MonetizationAdsManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("MonetizationAdsManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<MonetizationAdsManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeSdks();
        }

        public void InitializeSdks()
        {
            InitializeLevelPlay();
            InitializeAdMob();
        }

        private void PauseGameplayForAd()
        {
            if (adPausedGameplay) return;
            adPausedGameplay = true;
            timeScaleBeforeAd = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        private void ResumeGameplayAfterAd()
        {
            if (!adPausedGameplay) return;
            adPausedGameplay = false;
            Time.timeScale = timeScaleBeforeAd;
            AudioListener.pause = false;
        }

        // ─── Unity LevelPlay (Padrão Wisocki Studios) ─────────────────

        private void InitializeLevelPlay()
        {
#if PEDAL_LEVELPLAY
            MonetizationConfig cfg = Config;
            if (string.IsNullOrWhiteSpace(cfg.LevelPlayAppKey))
            {
                Debug.LogWarning("[PedalNoBosque LevelPlay] LevelPlayAppKey vazio em Resources/MonetizationConfig.");
                return;
            }

            if (cfg.ChildDirectedMode)
            {
                LevelPlay.SetMetaData("is_child_directed", "true");
                LevelPlay.SetMetaData("is_deviceid_optout", "true");
            }

            LevelPlay.OnInitSuccess += OnLevelPlayInitSuccess;
            LevelPlay.OnInitFailed += OnLevelPlayInitFailed;
            LevelPlay.Init(cfg.LevelPlayAppKey);
#endif
        }

#if PEDAL_LEVELPLAY
        private void OnLevelPlayInitSuccess(LevelPlayConfiguration lpConfig)
        {
            levelPlayInitialized = true;
            Debug.Log("[PedalNoBosque LevelPlay] SDK initialized.");

            MonetizationConfig cfg = Config;
            if (!string.IsNullOrWhiteSpace(cfg.LevelPlayRewardedAdUnitId))
            {
                levelPlayRewardedAd = new LevelPlayRewardedAd(cfg.LevelPlayRewardedAdUnitId);
                levelPlayRewardedAd.OnAdRewarded += (info, reward) =>
                {
                    ResumeGameplayAfterAd();
                    CompletePendingReward(true, null);
                };
                levelPlayRewardedAd.OnAdDisplayFailed += (info, error) =>
                {
                    Debug.LogWarning($"[PedalNoBosque LevelPlay] Rewarded display failed: {error}");
                    ResumeGameplayAfterAd();
                    CompletePendingReward(false, "Anúncio indisponível no momento. Tente novamente em instantes.");
                };
                levelPlayRewardedAd.OnAdClosed += _ =>
                {
                    ResumeGameplayAfterAd();
                    if (pendingRewardCallback != null)
                        CompletePendingReward(false, "Assista até o final para ganhar as estrelas!");
                    levelPlayRewardedAd.LoadAd();
                };
                levelPlayRewardedAd.LoadAd();
            }

            if (!PlayStoreCatalog.HasFullNoAds && !string.IsNullOrWhiteSpace(cfg.LevelPlayInterstitialAdUnitId))
            {
                levelPlayInterstitialAd = new LevelPlayInterstitialAd(cfg.LevelPlayInterstitialAdUnitId);
                levelPlayInterstitialAd.OnAdLoaded += _ =>
                {
                    if (pendingGameStartInterstitial)
                    {
                        pendingGameStartInterstitial = false;
                        TryShowSoftInterstitial("game_start");
                    }
                };
                levelPlayInterstitialAd.OnAdDisplayFailed += (info, error) =>
                {
                    Debug.LogWarning($"[PedalNoBosque LevelPlay] Interstitial display failed: {error}");
                    ResumeGameplayAfterAd();
                };
                levelPlayInterstitialAd.OnAdClosed += _ =>
                {
                    ResumeGameplayAfterAd();
                    if (!PlayStoreCatalog.HasFullNoAds)
                        levelPlayInterstitialAd.LoadAd();
                };
                levelPlayInterstitialAd.LoadAd();
            }
        }

        private void OnLevelPlayInitFailed(LevelPlayInitError error)
        {
            levelPlayInitialized = false;
            pendingGameStartInterstitial = false;
            Debug.LogWarning($"[PedalNoBosque LevelPlay] Init failed: {error}");
        }
#endif

        // ─── Google AdMob (Opcional) ──────────────────────────────────

        private void InitializeAdMob()
        {
#if USE_ADMOB
            if (Config.ChildDirectedMode)
            {
                RequestConfiguration requestConfig = new RequestConfiguration
                {
                    TagForChildDirectedTreatment = TagForChildDirectedTreatment.True,
                    MaxAdContentRating = MaxAdContentRating.G
                };
                MobileAds.SetRequestConfiguration(requestConfig);
            }

            MobileAds.Initialize(_ =>
            {
                LoadAdMobRewarded();
                if (!PlayStoreCatalog.HasFullNoAds)
                    LoadAdMobInterstitial();
            });
#endif
        }

        private void LoadAdMobRewarded()
        {
#if USE_ADMOB
            if (admobRewarded != null)
            {
                admobRewarded.Destroy();
                admobRewarded = null;
            }

            AdRequest request = new AdRequest();
            RewardedAd.Load(admobRewardedAndroidId, request, (RewardedAd ad, LoadAdError error) =>
            {
                if (error != null || ad == null) return;
                admobRewarded = ad;
                admobRewarded.OnAdFullScreenContentClosed += () =>
                {
                    ResumeGameplayAfterAd();
                    LoadAdMobRewarded();
                };
            });
#endif
        }

        private void LoadAdMobInterstitial()
        {
#if USE_ADMOB
            if (PlayStoreCatalog.HasFullNoAds) return;
            if (admobInterstitial != null)
            {
                admobInterstitial.Destroy();
                admobInterstitial = null;
            }

            AdRequest request = new AdRequest();
            InterstitialAd.Load(admobInterstitialAndroidId, request, (InterstitialAd ad, LoadAdError error) =>
            {
                if (error != null || ad == null) return;
                admobInterstitial = ad;
                admobInterstitial.OnAdFullScreenContentClosed += () =>
                {
                    ResumeGameplayAfterAd();
                    LoadAdMobInterstitial();
                };
            });
#endif
        }

        // ─── API Pública para UI & Fluxo de Jogo ──────────────────────

        public bool IsRewardedAvailable()
        {
#if PEDAL_LEVELPLAY
            if (levelPlayInitialized && levelPlayRewardedAd != null && levelPlayRewardedAd.IsAdReady()) return true;
#endif
#if USE_ADMOB
            if (admobRewarded != null && admobRewarded.CanShowAd()) return true;
#endif
#if UNITY_EDITOR
            return true;
#else
            return false;
#endif
        }

        /// <summary>
        /// Chamado ao iniciar a partida (Jogar / Continuar).
        /// Exibe anúncio intersticial imediatamente se pronto, ou assim que terminar de carregar.
        /// </summary>
        public void TryShowGameStartInterstitial()
        {
            if (!Config.ShowInterstitialOnGameStart) return;
            if (PlayStoreCatalog.HasFullNoAds) return;
            if (Time.unscaledTime - lastInterstitialTime < Config.InterstitialCooldownSeconds) return;

            if (!TryShowSoftInterstitial("game_start"))
            {
                pendingGameStartInterstitial = true;
            }
        }

        /// <summary>
        /// Chamado no meio da partida quando a jogadora colhe uma flor pontuada.
        /// Dispara anúncio premiado para ganhar estrelas ao assistir o vídeo.
        /// </summary>
        public void OnFlowerCollected()
        {
            MonetizationConfig cfg = Config;
            if (!cfg.ShowRewardedOnFlowerCollect) return;

            flowersCollectedThisSession++;
            int interval = Mathf.Max(1, cfg.FlowersPerRewardedAd);
            bool isTriggerFlower = (flowersCollectedThisSession == 1) || (flowersCollectedThisSession % interval == 0);
            if (!isTriggerFlower) return;
            if (Time.unscaledTime - lastFlowerAdTime < cfg.FlowerAdCooldownSeconds) return;
            if (!IsRewardedAvailable()) return;

            lastFlowerAdTime = Time.unscaledTime;
            ShowRewardedForStars("flower_collect", Mathf.Max(1, cfg.FlowerRewardedStars));
        }

        /// <summary>
        /// Chamado toda vez que o jogador troca bicicleta, cesta, acessório, roupinha ou capacete na Oficina.
        /// Dispara um comercial imediatamente (respeitando apenas a compra Sem Anúncios).
        /// </summary>
        public void ShowAdOnCustomizationSwap(string itemId)
        {
            if (PlayStoreCatalog.HasFullNoAds) return;
            if (Time.unscaledTime - lastSwapAdTime < 1.5f) return;
            lastSwapAdTime = Time.unscaledTime;

#if PEDAL_LEVELPLAY
            if (levelPlayInitialized && levelPlayInterstitialAd != null && levelPlayInterstitialAd.IsAdReady())
            {
                lastInterstitialTime = Time.unscaledTime;
                PauseGameplayForAd();
                levelPlayInterstitialAd.ShowAd("customization_swap");
                return;
            }
            if (levelPlayInitialized && levelPlayRewardedAd != null && levelPlayRewardedAd.IsAdReady())
            {
                ShowRewardedForStars("customization_swap", 2);
                return;
            }
#endif

#if USE_ADMOB
            if (admobInterstitial != null && admobInterstitial.CanShowAd())
            {
                lastInterstitialTime = Time.unscaledTime;
                PauseGameplayForAd();
                admobInterstitial.Show();
                return;
            }
            if (admobRewarded != null && admobRewarded.CanShowAd())
            {
                ShowRewardedForStars("customization_swap", 2);
                return;
            }
#endif
        }

        /// <summary>
        /// Exibe um anúncio recompensado opcional e credita starReward estrelas ao jogador.
        /// </summary>
        public void ShowRewardedForStars(string placementTag, int starReward, Action<bool> onFinished = null)
        {
            pendingStarReward = Mathf.Max(1, starReward);
            pendingRewardCallback = onFinished;

#if PEDAL_LEVELPLAY
            if (levelPlayInitialized && levelPlayRewardedAd != null && levelPlayRewardedAd.IsAdReady())
            {
                PauseGameplayForAd();
                levelPlayRewardedAd.ShowAd(placementTag);
                return;
            }
#endif

#if USE_ADMOB
            if (admobRewarded != null && admobRewarded.CanShowAd())
            {
                PauseGameplayForAd();
                admobRewarded.Show(_ =>
                {
                    ResumeGameplayAfterAd();
                    CompletePendingReward(true, null);
                });
                return;
            }
#endif

#if UNITY_EDITOR
            CompletePendingReward(true, null);
#else
            CompletePendingReward(false, "Anúncio em preparação! Verifique a conexão ou tente novamente em instantes.");
#endif
        }

        /// <summary>
        /// Exibe um intersticial respeitando cooldown e compra Sem Anúncios.
        /// </summary>
        public bool TryShowSoftInterstitial(string placementTag)
        {
            MonetizationConfig cfg = Config;
            if (!cfg.EnableSoftInterstitials) return false;
            if (PlayStoreCatalog.HasFullNoAds) return false;
            if (Time.unscaledTime - lastInterstitialTime < cfg.InterstitialCooldownSeconds) return false;

#if PEDAL_LEVELPLAY
            if (levelPlayInitialized && levelPlayInterstitialAd != null && levelPlayInterstitialAd.IsAdReady())
            {
                lastInterstitialTime = Time.unscaledTime;
                pendingGameStartInterstitial = false;
                PauseGameplayForAd();
                levelPlayInterstitialAd.ShowAd(placementTag);
                return true;
            }
#endif

#if USE_ADMOB
            if (admobInterstitial != null && admobInterstitial.CanShowAd())
            {
                lastInterstitialTime = Time.unscaledTime;
                pendingGameStartInterstitial = false;
                PauseGameplayForAd();
                admobInterstitial.Show();
                return true;
            }
#endif

            return false;
        }

        private void CompletePendingReward(bool success, string feedbackIfFailed)
        {
            int reward = pendingStarReward;
            Action<bool> cb = pendingRewardCallback;
            pendingStarReward = 0;
            pendingRewardCallback = null;

            if (success)
            {
                if (PlayerProgressManager.Instance != null)
                {
                    PlayerProgressManager.Instance.AddStars(reward);
                    SaveSystem.Save(PlayerProgressManager.Instance.Data);
                }
                FlorestaSoundFX.Instance?.PlayDiamond();
                OnAdFeedback?.Invoke($"+{reward} Estrelas recebidas! Obrigado pelo apoio.");
            }
            else if (!string.IsNullOrEmpty(feedbackIfFailed))
            {
                OnAdFeedback?.Invoke(feedbackIfFailed);
            }

            cb?.Invoke(success);
        }
    }
}
