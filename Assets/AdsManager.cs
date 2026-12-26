using System;
using System.Collections;
using UnityEngine;
#if UNITY_ADS
using UnityEngine.Advertisements;
#endif

/// <summary>
/// Gerenciador central de monetização (Rewarded Ads e Interstitial).
/// Compila sem erros mesmo antes de instalar o SDK; suporta Unity Ads (UNITY_ADS)
/// e simulação em Play Mode no Editor.
/// </summary>
public class AdsManager : MonoBehaviour
#if UNITY_ADS
    , IUnityAdsInitializationListener, IUnityAdsLoadListener, IUnityAdsShowListener
#endif
{
    public static AdsManager Instance { get; private set; }

    [Header("Configuração Unity Ads (Dashboard Unity)")]
    [SerializeField] private string androidGameId = "0000000";
    [SerializeField] private string iosGameId = "0000000";
    [SerializeField] private string interstitialUnitId = "Interstitial_Android";
    [SerializeField] private string rewardedUnitId = "Rewarded_Android";
    [SerializeField] private bool testMode = true;

    [Header("Regras Google Play (Público Infantil / Cooldown)")]
    [SerializeField] private bool childDirectedMode = true;
    [SerializeField] private float minInterstitialInterval = 60f;

    private float lastInterstitialTime = -999f;
    private float lastRewardedTime = -999f;
    private Action pendingRewardCallback;
    private Action pendingCloseCallback;
    private bool isShowingSimulatedAd = false;

#if UNITY_ADS
    private bool isInitialized = false;
    private bool isInterstitialLoaded = false;
    private bool isRewardedLoaded = false;
#endif

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeAds();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void InitializeAds()
    {
#if UNITY_ADS
        string gameId = Application.platform == RuntimePlatform.IPhonePlayer ? iosGameId : androidGameId;
        if (!Advertisement.isInitialized && Advertisement.isSupported && !string.IsNullOrEmpty(gameId) && gameId != "0000000")
        {
            if (childDirectedMode)
            {
                MetaData gdpr = new MetaData("privacy");
                gdpr.Set("mode", "mixed");
                Advertisement.SetMetaData(gdpr);

                MetaData userMeta = new MetaData("user");
                userMeta.Set("nonbehavioral", "true");
                Advertisement.SetMetaData(userMeta);
            }
            Advertisement.Initialize(gameId, testMode, this);
        }
#else
        Debug.Log("[AdsManager] Modo simulação ativo (instale o pacote 'Advertisement Legacy' no Package Manager e defina UNITY_ADS para anúncios reais).");
#endif
    }

    public bool IsRewardedReady()
    {
#if UNITY_ADS
        return isInitialized && isRewardedLoaded;
#else
        return !isShowingSimulatedAd;
#endif
    }

    public void ShowRewardedAd(Action onRewarded, Action onClosedWithoutReward = null)
    {
        if (isShowingSimulatedAd) return;

#if UNITY_ADS
        if (isInitialized && isRewardedLoaded)
        {
            pendingRewardCallback = onRewarded;
            pendingCloseCallback = onClosedWithoutReward;
            AudioListener.pause = true;
            Advertisement.Show(rewardedUnitId, this);
            return;
        }
        Debug.LogWarning("[AdsManager] Rewarded ainda não carregado.");
        onClosedWithoutReward?.Invoke();
#else
        StartCoroutine(SimulateAdRoutine(true, onRewarded, onClosedWithoutReward));
#endif
    }

    public void ShowInterstitialIfReady(Action onClosed = null)
    {
        // Evita mostrar interstitial logo após um anúncio premiado ou antes do cooldown
        if (Time.unscaledTime - lastRewardedTime < 30f ||
            Time.unscaledTime - lastInterstitialTime < minInterstitialInterval)
        {
            onClosed?.Invoke();
            return;
        }

#if UNITY_ADS
        if (isInitialized && isInterstitialLoaded)
        {
            lastInterstitialTime = Time.unscaledTime;
            pendingCloseCallback = onClosed;
            AudioListener.pause = true;
            Advertisement.Show(interstitialUnitId, this);
            return;
        }
        onClosed?.Invoke();
#else
        lastInterstitialTime = Time.unscaledTime;
        StartCoroutine(SimulateAdRoutine(false, null, onClosed));
#endif
    }

    private IEnumerator SimulateAdRoutine(bool isRewarded, Action onRewarded, Action onClosed)
    {
        isShowingSimulatedAd = true;
        Debug.Log($"[AdsManager - Simulação] Exibindo anúncio {(isRewarded ? "Premiado" : "Interstitial")}...");
        yield return new WaitForSecondsRealtime(0.8f);
        isShowingSimulatedAd = false;

        if (isRewarded)
        {
            lastRewardedTime = Time.unscaledTime;
            onRewarded?.Invoke();
        }
        else
        {
            onClosed?.Invoke();
        }
    }

#if UNITY_ADS
    public void OnInitializationComplete()
    {
        isInitialized = true;
        Advertisement.Load(interstitialUnitId, this);
        Advertisement.Load(rewardedUnitId, this);
    }

    public void OnInitializationFailed(UnityAdsInitializationError error, string message)
    {
        Debug.LogWarning($"[AdsManager] Falha ao inicializar Unity Ads: {error} - {message}");
    }

    public void OnUnityAdsAdLoaded(string placementId)
    {
        if (placementId == interstitialUnitId) isInterstitialLoaded = true;
        if (placementId == rewardedUnitId) isRewardedLoaded = true;
    }

    public void OnUnityAdsFailedToLoad(string placementId, UnityAdsLoadError error, string message)
    {
        Debug.LogWarning($"[AdsManager] Falha ao carregar {placementId}: {error} - {message}");
    }

    public void OnUnityAdsShowFailure(string placementId, UnityAdsShowError error, string message)
    {
        AudioListener.pause = false;
        pendingCloseCallback?.Invoke();
        pendingRewardCallback = null;
        pendingCloseCallback = null;
        Advertisement.Load(placementId, this);
    }

    public void OnUnityAdsShowStart(string placementId) { }
    public void OnUnityAdsShowClick(string placementId) { }

    public void OnUnityAdsShowComplete(string placementId, UnityAdsShowCompletionState showCompletionState)
    {
        AudioListener.pause = false;
        if (placementId == rewardedUnitId && showCompletionState == UnityAdsShowCompletionState.COMPLETED)
        {
            lastRewardedTime = Time.unscaledTime;
            pendingRewardCallback?.Invoke();
        }
        else
        {
            pendingCloseCallback?.Invoke();
        }

        pendingRewardCallback = null;
        pendingCloseCallback = null;

        if (placementId == interstitialUnitId) isInterstitialLoaded = false;
        if (placementId == rewardedUnitId) isRewardedLoaded = false;
        Advertisement.Load(placementId, this);
    }
#endif
}
