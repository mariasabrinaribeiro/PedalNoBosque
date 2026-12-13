using UnityEngine;

namespace FlorestaBicicleta
{
    /// <summary>
    /// Sistema leve de Metas Dinâmicas do Passeio (inspirado em Milki Delivery e Mika):
    /// Garante que o jogador sempre tenha um objetivo curto, variado e recompensador enquanto pedala,
    /// sem poluir o HUD nem interromper a exploração.
    /// </summary>
    public class TrailGoalTracker
    {
        public enum GoalKind { FeedAnimals, RideDistance, VisitNewBiome }

        public GoalKind CurrentKind { get; private set; } = GoalKind.FeedAnimals;
        public int CurrentIndex { get; private set; } = 0;
        public string Title { get; private set; } = "Meta: 3 entregas";
        public int TargetAmount { get; private set; } = 3;
        public int ProgressAmount { get; private set; } = 0;
        public int StarReward { get; private set; } = 2;

        private float goalStartMeters = 0f;
        private BiomeType goalStartBiome = BiomeType.CampoFlorido;

        public void Initialize(float currentMeters, BiomeType currentBiome)
        {
            CurrentIndex = 0;
            SetupGoal(0, currentMeters, currentBiome);
        }

        public float NormalizedProgress => TargetAmount > 0 ? Mathf.Clamp01(ProgressAmount / (float)TargetAmount) : 0f;

        public string GetProgressSubtitle()
        {
            if (CurrentKind == GoalKind.RideDistance)
                return $"{ProgressAmount}/{TargetAmount}m · +{StarReward}★";
            if (CurrentKind == GoalKind.VisitNewBiome)
                return $"Siga pela trilha · +{StarReward}★";
            return $"{ProgressAmount}/{TargetAmount} entregas · +{StarReward}★";
        }

        public bool RecordDelivery(float currentMeters, BiomeType currentBiome, out string completedMsg, out int stars)
        {
            completedMsg = null;
            stars = 0;
            if (CurrentKind != GoalKind.FeedAnimals) return false;
            ProgressAmount++;
            return CheckComplete(currentMeters, currentBiome, out completedMsg, out stars);
        }

        public bool UpdateDistanceAndBiome(float currentMeters, BiomeType currentBiome, out string completedMsg, out int stars)
        {
            completedMsg = null;
            stars = 0;
            if (CurrentKind == GoalKind.RideDistance)
            {
                ProgressAmount = Mathf.Max(0, Mathf.FloorToInt(currentMeters - goalStartMeters));
                return CheckComplete(currentMeters, currentBiome, out completedMsg, out stars);
            }
            if (CurrentKind == GoalKind.VisitNewBiome && currentBiome != goalStartBiome)
            {
                ProgressAmount = 1;
                return CheckComplete(currentMeters, currentBiome, out completedMsg, out stars);
            }
            return false;
        }

        private bool CheckComplete(float currentMeters, BiomeType currentBiome, out string completedMsg, out int stars)
        {
            if (ProgressAmount < TargetAmount)
            {
                completedMsg = null;
                stars = 0;
                return false;
            }
            stars = StarReward;
            string doneTitle = Title;
            CurrentIndex++;
            SetupGoal(CurrentIndex, currentMeters, currentBiome);
            completedMsg = $"{doneTitle} concluída! +{stars} Estrelas!";
            return true;
        }

        private void SetupGoal(int idx, float currentMeters, BiomeType currentBiome)
        {
            int pattern = idx % 4;
            goalStartMeters = currentMeters;
            goalStartBiome = currentBiome;
            ProgressAmount = 0;

            switch (pattern)
            {
                case 0:
                    CurrentKind = GoalKind.FeedAnimals;
                    TargetAmount = 3;
                    StarReward = 2;
                    Title = "Meta: Ajudar 3 amigos";
                    break;
                case 1:
                    CurrentKind = GoalKind.RideDistance;
                    TargetAmount = 250;
                    StarReward = 2;
                    Title = "Meta: Pedalar 250m";
                    break;
                case 2:
                    CurrentKind = GoalKind.VisitNewBiome;
                    TargetAmount = 1;
                    StarReward = 2;
                    Title = "Meta: Explorar nova região";
                    break;
                default:
                    CurrentKind = GoalKind.FeedAnimals;
                    TargetAmount = 5;
                    StarReward = 3;
                    Title = "Meta: Ajudar 5 amigos";
                    break;
            }
        }
    }
}
