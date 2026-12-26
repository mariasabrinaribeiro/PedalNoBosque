using System.IO;
using UnityEditor;
using UnityEngine;

namespace FlorestaBicicleta.EditorTools
{
    public static class MonetizationConfigMenu
    {
        private const string AssetPath = "Assets/Resources/MonetizationConfig.asset";

        [MenuItem("Pedal no Bosque/Monetização/Criar ou Selecionar MonetizationConfig", false, 10)]
        public static void CreateOrSelectConfig()
        {
            MonetizationConfig asset = AssetDatabase.LoadAssetAtPath<MonetizationConfig>(AssetPath);
            if (asset == null)
            {
                string dir = Path.GetDirectoryName(AssetPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                asset = ScriptableObject.CreateInstance<MonetizationConfig>();
                AssetDatabase.CreateAsset(asset, AssetPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[PedalNoBosque] MonetizationConfig criado em " + AssetPath);
            }

            EditorUtility.FocusProjectWindow();
            Selection.activeObject = asset;
        }
    }
}
