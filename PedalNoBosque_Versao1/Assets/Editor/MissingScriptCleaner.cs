using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FlorestaBicicleta.EditorTools
{
    /// <summary>
    /// Remove automaticamente componentes com script ausente ("Missing Script") nas cenas abertas
    /// do Editor e disponibiliza o comando manual no menu "Pedal no Bosque/Limpar Missing Scripts".
    /// </summary>
    [InitializeOnLoad]
    public static class MissingScriptCleaner
    {
        static MissingScriptCleaner()
        {
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorApplication.delayCall += () => CleanOpenScenes(logWhenClean: false);
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            CleanScene(scene, logWhenClean: false);
        }

        [MenuItem("Pedal no Bosque/Limpar Missing Scripts da Cena e Prefabs")]
        public static void CleanOpenScenesAndPrefabsMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[MissingScriptCleaner] Saia do Play Mode antes de limpar Missing Scripts.");
                return;
            }

            int sceneRemoved = CleanOpenScenes(logWhenClean: true);
            int prefabRemoved = CleanAllPrefabsInAssets();
            if (sceneRemoved > 0 || prefabRemoved > 0)
            {
                AssetDatabase.SaveAssets();
                Debug.Log($"[MissingScriptCleaner] Limpeza concluída: {sceneRemoved} removido(s) em cena(s) aberta(s) e {prefabRemoved} em prefab(s). Salve a cena (Ctrl+S) se necessário.");
            }
            else
            {
                Debug.Log("[MissingScriptCleaner] Nenhum Missing Script encontrado nas cenas abertas ou nos prefabs de Assets/.");
            }
        }

        private static int CleanOpenScenes(bool logWhenClean)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return 0;

            int totalRemoved = 0;
            int count = SceneManager.sceneCount;
            for (int i = 0; i < count; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                totalRemoved += CleanScene(scene, logWhenClean);
            }
            return totalRemoved;
        }

        private static int CleanScene(Scene scene, bool logWhenClean)
        {
            if (!scene.IsValid() || !scene.isLoaded) return 0;

            int removedInScene = 0;
            List<string> cleanedObjects = new List<string>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                removedInScene += CleanHierarchyRecursive(roots[i], cleanedObjects);
            }

            if (removedInScene > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                Debug.Log($"[MissingScriptCleaner] Removido(s) {removedInScene} Missing Script(s) na cena '{scene.name}': {string.Join(", ", cleanedObjects)}");
            }
            else if (logWhenClean)
            {
                Debug.Log($"[MissingScriptCleaner] Cena '{scene.name}' está limpa (0 Missing Scripts).");
            }

            return removedInScene;
        }

        private static int CleanAllPrefabsInAssets()
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            int totalRemoved = 0;

            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                if (string.IsNullOrEmpty(path)) continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                try
                {
                    List<string> cleanedObjects = new List<string>();
                    int removed = CleanHierarchyRecursive(root, cleanedObjects);
                    if (removed > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        totalRemoved += removed;
                        Debug.Log($"[MissingScriptCleaner] Removido(s) {removed} Missing Script(s) no prefab '{path}': {string.Join(", ", cleanedObjects)}");
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return totalRemoved;
        }

        private static int CleanHierarchyRecursive(GameObject go, List<string> cleanedObjects)
        {
            if (go == null) return 0;

            int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            if (removed > 0)
            {
                cleanedObjects.Add(GetHierarchyPath(go.transform));
            }

            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                removed += CleanHierarchyRecursive(t.GetChild(i).gameObject, cleanedObjects);
            }
            return removed;
        }

        private static string GetHierarchyPath(Transform t)
        {
            if (t == null) return string.Empty;
            string path = t.name;
            while (t.parent != null)
            {
                t = t.parent;
                path = t.name + "/" + path;
            }
            return path;
        }
    }
}
