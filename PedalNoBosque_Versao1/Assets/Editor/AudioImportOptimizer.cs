#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace FlorestaBicicleta.EditorTools
{
    /// <summary>
    /// Padroniza automaticamente as configurações de importação de áudio para Android
    /// em Assets/Resources/Floresta/Audio/ (SFX curtos vs. músicas e loops).
    /// </summary>
    public class AudioImportOptimizer : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("/Resources/Floresta/Audio/")) return;

            var importer = (AudioImporter)assetImporter;
            bool isLongLoop = path.Contains("/Audio/Music/") || path.Contains("/Audio/Bike/");

            importer.forceToMono = !isLongLoop;
            importer.loadInBackground = isLongLoop;

            var androidSettings = importer.GetOverrideSampleSettings("Android");
            androidSettings.compressionFormat = AudioCompressionFormat.Vorbis;
            androidSettings.quality = isLongLoop ? 0.55f : 0.70f;
            androidSettings.loadType = isLongLoop
                ? AudioClipLoadType.Streaming
                : AudioClipLoadType.DecompressOnLoad;
            importer.SetOverrideSampleSettings("Android", androidSettings);
        }
    }
}
#endif
