using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace FlorestaBicicleta
{
    [Serializable]
    public class CollectibleSaveEntry
    {
        public string key;
        public int count;
    }

    [Serializable]
    public class PlayerSaveData
    {
        public int saveVersion = 1;
        public string language = "pt"; // "pt", "en", "es"
        public int starsAvailable = 0;
        public int totalStarsEarned = 0;
        public float bestDistanceKm = 0f;
        public int totalDeliveries = 0;
        public bool squirrelSecretFound = false;
        public bool owlMet = false;

        // Impacto do jogador no mundo vivo e evolução da Vila dos Viajantes (Etapa 10)
        public int flowersWateredCount = 0;
        public int bridgesRepairedCount = 0;
        public bool castorBridgeRepaired = false;
        public bool castorBridgeFollowupScheduled = false;
        public int hedgehogStoryStage = 0;
        public int birdsRescuedCount = 0;
        public int villageEvolutionLevel = 0;

        public int balanceSkillXp = 0;
        public int pedalingSkillXp = 0;
        public int explorationSkillXp = 0;
        public int puppyScentSkillXp = 0;
        public int gardeningSkillXp = 0;
        public int cookingSkillXp = 0;
        public int pedalingDistanceSteps = 0;

        public List<string> discoveredAnimals = new List<string>();
        public List<string> visitedBiomes = new List<string>();
        public List<CollectibleSaveEntry> collectibles = new List<CollectibleSaveEntry>();
        // Quantidades no estoque da cozinha e unidades atualmente guardadas na cesta da bicicleta.
        public List<CollectibleSaveEntry> kitchenFoodStock = new List<CollectibleSaveEntry>();
        public List<string> bikeBasket = new List<string>();
        public bool hasSavedBikeBasket = false;
        public List<string> unlockedAchievements = new List<string>();
        public List<string> unlockedCustomizations = new List<string>();
        public List<string> unlockedRecipes = new List<string>();
        public List<string> albumMoments = new List<string>();

        public string equippedBike = "bike_default";
        public string equippedBasket = "basket_default";
        public string equippedAccessory = "acc_default";
        public string equippedCharacter = "char_default";
        public string equippedHelmet = "helmet_default";
        public string equippedPuppy = "puppy_default";
        public string equippedWheel = "wheel_default";
        public string equippedTrail = "trail_default";
        public string equippedBell = "bell_default";
        public string equippedDogBreed = "breed_0";
        public string selectedTheme = "bosque";

        // Configurações persistentes e estado de sessão para o fluxo Continuar / Menu
        public float musicVolume = 0.80f;
        public float sfxVolume = 0.85f;
        public bool gentleControlAssist = true;
        public bool hasActiveSession = false;
        public float lastSavedPositionX = 0f;
        public int completedChallengesCount = 0;
    }

    /// <summary>
    /// Etapa 7 — Sistema de Persistência Local em JSON (100% offline, zero dados pessoais/PII):
    /// Inclui versionamento do formato, validação dos dados carregados, backup automático (.bak)
    /// e recuperação segura contra arquivos inexistentes ou corrompidos.
    /// </summary>
    public static class SaveSystem
    {
        private const int CurrentSaveVersion = 1;

        private enum SaveReadStatus
        {
            Missing,
            Valid,
            Invalid
        }

        private static string SaveDirectory
        {
            get
            {
#if UNITY_EDITOR
                if (VerticalSliceValidator.TestDirectory != null) return VerticalSliceValidator.TestDirectory;
#endif
                return Application.persistentDataPath;
            }
        }

        private static string PrimaryPath => Path.Combine(SaveDirectory, "pedal_no_bosque_save.json");
        private static string BackupPath => Path.Combine(SaveDirectory, "pedal_no_bosque_save.bak");

        public static PlayerSaveData Load()
        {
            PlayerSaveData loaded;
            string readError;
            SaveReadStatus primaryStatus = TryReadFile(PrimaryPath, out loaded, out readError);
            if (primaryStatus == SaveReadStatus.Valid)
            {
                Sanitize(loaded);
                return loaded;
            }
            if (primaryStatus == SaveReadStatus.Invalid)
                LogReadFailure(PrimaryPath, readError);

            SaveReadStatus backupStatus = TryReadFile(BackupPath, out loaded, out readError);
            if (backupStatus == SaveReadStatus.Valid)
            {
                Sanitize(loaded);
                if (primaryStatus == SaveReadStatus.Invalid && !TryQuarantinePrimary())
                    return loaded;
                WriteSave(loaded, preservePrevious: false);
                return loaded;
            }
            if (backupStatus == SaveReadStatus.Invalid)
                LogReadFailure(BackupPath, readError);

            if (primaryStatus == SaveReadStatus.Invalid && !TryQuarantinePrimary())
                return CreateDefault();

            PlayerSaveData fresh = CreateDefault();
            Save(fresh);
            return fresh;
        }

        public static bool Save(PlayerSaveData data) => WriteSave(data, preservePrevious: true);

        public static bool HasSavedProgress(PlayerSaveData data)
        {
            if (data == null) return false;
            return data.hasActiveSession
                || data.totalDeliveries > 0
                || data.bestDistanceKm > 0.01f
                || data.totalStarsEarned > 0
                || data.completedChallengesCount > 0
                || data.bridgesRepairedCount > 0
                || data.flowersWateredCount > 0;
        }

        private static bool WriteSave(PlayerSaveData data, bool preservePrevious)
        {
            if (data == null) return false;
            Sanitize(data);

            string tempPath = null;
            try
            {
                string dir = Path.GetDirectoryName(PrimaryPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonUtility.ToJson(data, true);
                tempPath = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".tmp");
                using (FileStream stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)))
                {
                    writer.Write(json);
                    writer.Flush();
                    stream.Flush(true);
                }

                if (preservePrevious)
                {
                    string readError;
                    SaveReadStatus previousStatus = TryReadFile(PrimaryPath, out _, out readError);
                    if (previousStatus == SaveReadStatus.Valid)
                    {
                        File.Copy(PrimaryPath, BackupPath, true);
                    }
                    else if (previousStatus == SaveReadStatus.Invalid)
                    {
                        LogReadFailure(PrimaryPath, readError);
                        if (!TryQuarantinePrimary()) return false;
                    }
                }

                bool replaced = false;
                if (File.Exists(PrimaryPath))
                {
                    try
                    {
                        File.Replace(tempPath, PrimaryPath, null);
                        replaced = true;
                    }
                    catch (NotSupportedException ex)
                    {
                        Debug.LogWarning($"[PedalNoBosque.SaveSystem] File.Replace indisponivel; usando fallback: {ex.Message}");
                    }
                    catch (IOException ex)
                    {
                        Debug.LogWarning($"[PedalNoBosque.SaveSystem] File.Replace falhou; usando fallback: {ex.Message}");
                    }
                }

                if (!replaced)
                {
                    if (File.Exists(PrimaryPath))
                        File.Delete(PrimaryPath);
                    File.Move(tempPath, PrimaryPath);
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PedalNoBosque.SaveSystem] Erro ao salvar progresso: {ex.Message}");
                return false;
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempPath) && File.Exists(tempPath))
                {
                    try
                    {
                        File.Delete(tempPath);
                    }
                    catch (IOException ex)
                    {
                        Debug.LogWarning($"[PedalNoBosque.SaveSystem] Erro ao remover arquivo temporario: {ex.Message}");
                    }
                    catch (UnauthorizedAccessException ex)
                    {
                        Debug.LogWarning($"[PedalNoBosque.SaveSystem] Sem permissao para remover arquivo temporario: {ex.Message}");
                    }
                }
            }
        }

        private static SaveReadStatus TryReadFile(string path, out PlayerSaveData data, out string error)
        {
            data = null;
            error = null;

            string json;
            try
            {
                json = File.ReadAllText(path);
            }
            catch (FileNotFoundException)
            {
                return SaveReadStatus.Missing;
            }
            catch (DirectoryNotFoundException)
            {
                return SaveReadStatus.Missing;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return SaveReadStatus.Invalid;
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                error = "O arquivo esta vazio.";
                return SaveReadStatus.Invalid;
            }

            try
            {
                data = JsonUtility.FromJson<PlayerSaveData>(json);
                if (data == null || data.saveVersion <= 0)
                {
                    data = null;
                    error = "O JSON nao contem dados de save validos.";
                    return SaveReadStatus.Invalid;
                }
                return SaveReadStatus.Valid;
            }
            catch (Exception ex)
            {
                data = null;
                error = ex.Message;
                return SaveReadStatus.Invalid;
            }
        }

        private static void LogReadFailure(string path, string error)
        {
            Debug.LogWarning($"[PedalNoBosque.SaveSystem] Save invalido ou ilegivel em '{path}': {error}");
        }

        private static bool TryQuarantinePrimary()
        {
            string quarantinePath = PrimaryPath + ".corrupt-" + Guid.NewGuid().ToString("N");
            try
            {
                File.Move(PrimaryPath, quarantinePath);
                Debug.LogWarning($"[PedalNoBosque.SaveSystem] Save primario corrompido preservado em '{quarantinePath}'.");
                return true;
            }
            catch (FileNotFoundException)
            {
                return true;
            }
            catch (DirectoryNotFoundException)
            {
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PedalNoBosque.SaveSystem] Nao foi possivel preservar o save primario corrompido: {ex.Message}");
                return false;
            }
        }

        public static PlayerSaveData CreateDefault()
        {
            PlayerSaveData d = new PlayerSaveData { saveVersion = CurrentSaveVersion };
            Sanitize(d);
            return d;
        }

        private static void Sanitize(PlayerSaveData data)
        {
            data.saveVersion = CurrentSaveVersion;
            if (data.starsAvailable < 0) data.starsAvailable = 0;
            if (data.totalStarsEarned < data.starsAvailable) data.totalStarsEarned = data.starsAvailable;
            if (data.bestDistanceKm < 0f) data.bestDistanceKm = 0f;
            if (data.totalDeliveries < 0) data.totalDeliveries = 0;

            if (data.discoveredAnimals == null) data.discoveredAnimals = new List<string>();
            if (data.visitedBiomes == null) data.visitedBiomes = new List<string>();
            if (data.collectibles == null) data.collectibles = new List<CollectibleSaveEntry>();
            if (data.kitchenFoodStock == null) data.kitchenFoodStock = new List<CollectibleSaveEntry>();
            if (data.bikeBasket == null) data.bikeBasket = new List<string>();
            if (data.unlockedAchievements == null) data.unlockedAchievements = new List<string>();
            if (data.unlockedCustomizations == null) data.unlockedCustomizations = new List<string>();
            if (data.unlockedRecipes == null) data.unlockedRecipes = new List<string>();
            if (data.albumMoments == null) data.albumMoments = new List<string>();

            // Garante itens gratuitos iniciais sempre desbloqueados
            string[] defaults = { "bike_default", "basket_default", "acc_default", "char_default", "puppy_default" };
            for (int i = 0; i < defaults.Length; i++)
            {
                if (!data.unlockedCustomizations.Contains(defaults[i]))
                    data.unlockedCustomizations.Add(defaults[i]);
            }

            if (string.IsNullOrEmpty(data.equippedBike)) data.equippedBike = "bike_default";
            if (string.IsNullOrEmpty(data.equippedBasket)) data.equippedBasket = "basket_default";
            if (string.IsNullOrEmpty(data.equippedAccessory)) data.equippedAccessory = "acc_default";
            if (string.IsNullOrEmpty(data.equippedCharacter)) data.equippedCharacter = "char_default";
            if (string.IsNullOrEmpty(data.equippedHelmet)) data.equippedHelmet = "helmet_default";
            if (string.IsNullOrEmpty(data.equippedWheel)) data.equippedWheel = "wheel_default";
            if (string.IsNullOrEmpty(data.equippedTrail)) data.equippedTrail = "trail_default";
            if (string.IsNullOrEmpty(data.equippedBell)) data.equippedBell = "bell_default";
            if (string.IsNullOrEmpty(data.equippedDogBreed)) data.equippedDogBreed = "breed_0";
            if (string.IsNullOrEmpty(data.equippedPuppy)) data.equippedPuppy = "puppy_default";
            if (string.IsNullOrEmpty(data.selectedTheme)) data.selectedTheme = "bosque";

            data.musicVolume = Mathf.Clamp01(data.musicVolume);
            data.sfxVolume = Mathf.Clamp01(data.sfxVolume);
            if (data.lastSavedPositionX < 0f) data.lastSavedPositionX = 0f;
            if (data.completedChallengesCount < 0) data.completedChallengesCount = 0;
        }
    }
}
