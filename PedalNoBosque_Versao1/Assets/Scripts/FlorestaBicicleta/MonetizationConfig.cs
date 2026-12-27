using UnityEngine;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Configuração centralizada de Monetização (Unity LevelPlay + Unity Ads Bidding)
    /// para o Pedal no Bosque (Wisocki Studios).
    /// Salve em Assets/Resources/MonetizationConfig.asset para carregamento automático via LoadFromResources().
    /// </summary>
    [CreateAssetMenu(fileName = "MonetizationConfig", menuName = "Pedal no Bosque/Monetization Config")]
    public class MonetizationConfig : ScriptableObject
    {
        public const string ResourcesPath = "MonetizationConfig";

        [Header("Unity LevelPlay (platform.ironsrc.com)")]
        [Tooltip("App Key gerado em LevelPlay -> Add App (ex: 2a2f7bd0d)")]
        public string LevelPlayAppKey = "";

        [Tooltip("Ad Unit ID Rewarded gerado em LevelPlay -> Setup -> Ad units")]
        public string LevelPlayRewardedAdUnitId = "";

        [Tooltip("Ad Unit ID Interstitial gerado em LevelPlay -> Setup -> Ad units (opcional)")]
        public string LevelPlayInterstitialAdUnitId = "";

        [Header("Unity Cloud / Unity Ads (cloud.unity.com)")]
        [Tooltip("Unity Organization Core ID: wisockijr / 157998")]
        public string UnityOrgCoreId = "157998";

        [Tooltip("Numeric Android Game ID gerado em Monetization -> Apps")]
        public string UnityAdsAndroidGameId = "";

        [Tooltip("Placement IDs (Bidding) criados em Monetization -> Placements")]
        public string UnityAdsRewardedPlacement = "BP_Rewarded_Android";
        public string UnityAdsInterstitialPlacement = "BP_Interstitial_Android";

        [Header("Conformidade Infantil (Google Play Famílias / COPPA / LGPD)")]
        [Tooltip("Mantenha TRUE se o público declarado no Play Console incluir crianças (< 13 anos).")]
        public bool ChildDirectedMode = true;

        [Header("Regras Cozy de Exibição")]
        public bool EnableSoftInterstitials = true;
        public bool ShowInterstitialOnGameStart = true;
        public float InterstitialCooldownSeconds = 180f;

        [Header("Anúncio Premiado na Partida (Colher Flores)")]
        public bool ShowRewardedOnFlowerCollect = true;
        [Tooltip("Quantidade de flores colhidas para disparar o comercial premiado (a 1ª flor já dispara se houver anúncio pronto).")]
        public int FlowersPerRewardedAd = 3;
        public int FlowerRewardedStars = 5;
        public float FlowerAdCooldownSeconds = 30f;

        [Header("Links Legais (Wisocki Studios)")]
        public string PrivacyPolicyUrl = "https://wisockistudios.com/privacy-policy";
        public string TermsOfServiceUrl = "https://wisockistudios.com/terms-of-service";

        private static MonetizationConfig cached;

        public static MonetizationConfig LoadFromResources()
        {
            if (cached != null) return cached;
            cached = Resources.Load<MonetizationConfig>(ResourcesPath);
            if (cached == null)
            {
                cached = CreateInstance<MonetizationConfig>();
            }
            return cached;
        }
    }
}
