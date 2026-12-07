using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Organiza objetos soltos na raiz da cena Orla 3D em grupos lógicos sem alterar posições mundiais,
/// remove Missing Scripts e alerta sobre AudioListeners ou entidades duplicadas (com Undo).
/// </summary>
public static class Orla3DHierarchyOrganizerTool
{
    private static readonly string[] GroupNames =
    {
        "01_Cenario_E_Terreno",
        "02_Personagens_E_Pets",
        "03_Feira_E_Interativos",
        "04_Sistemas_E_Fluxo",
        "05_Camera_E_Luz"
    };

    [MenuItem("Girl Power/Orla 3D/Organização/Organizar Hierarquia e Limpar Cena (Seguro)", false, 20)]
    public static void OrganizeHierarchyAndAudit()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
        {
            EditorUtility.DisplayDialog("Organização Orla 3D", "Nenhuma cena ativa válida.", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Orla 3D: Organização Segura da Hierarquia");
        int undoGroup = Undo.GetCurrentGroup();

        Dictionary<string, Transform> groups = new Dictionary<string, Transform>();
        foreach (string gName in GroupNames)
        {
            groups[gName] = GetOrCreateRootGroup(scene, gName);
        }

        int movedCount = 0;
        int removedMissing = 0;

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject root = roots[i];
            if (root == null) continue;

            // Remove missing scripts across hierarchy safely with Undo
            foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
            {
                int miss = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
                if (miss > 0)
                {
                    Undo.RegisterCompleteObjectUndo(tr.gameObject, "Remover Missing Scripts");
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(tr.gameObject);
                    removedMissing += miss;
                }
            }

            if (IsGroupRoot(root.name)) continue;

            string targetGroup = ClassifyRootObject(root);
            if (!string.IsNullOrEmpty(targetGroup) && groups.TryGetValue(targetGroup, out Transform grpTr))
            {
                Undo.SetTransformParent(root.transform, grpTr, "Organizar em " + targetGroup);
                movedCount++;
            }
        }

        // Audit duplicates (alert only — never deletes manually placed objects!)
        List<string> warnings = new List<string>();

        AudioListener[] listeners = Object.FindObjectsOfType<AudioListener>(true);
        int activeListeners = 0;
        for (int i = 0; i < listeners.Length; i++)
            if (listeners[i].enabled && listeners[i].gameObject.activeInHierarchy) activeListeners++;
        if (activeListeners != 1)
            warnings.Add($"AudioListeners ativos: {activeListeners} (recomendado: exatamente 1).");

        CheckSingletonCount<GirlPowerOrla3DGameFlow>("GirlPowerOrla3DGameFlow", warnings);
        CheckSingletonCount<GirlPowerOrla3DFirstDelivery>("GirlPowerOrla3DFirstDelivery", warnings);
        CheckSingletonCount<GirlPowerOrla3DMegaSystems>("GirlPowerOrla3DMegaSystems", warnings);

        GirlPowerOrla3DPetCompanion[] pets = Object.FindObjectsOfType<GirlPowerOrla3DPetCompanion>(true);
        int activeDogs = 0;
        for (int i = 0; i < pets.Length; i++)
            if (!pets[i].isCat && pets[i].gameObject.activeInHierarchy && pets[i].followTarget != null) activeDogs++;
        if (activeDogs > 1)
            warnings.Add($"Cães seguidores ativos simultâneos: {activeDogs} (recomendado: 1).");

        Undo.CollapseUndoOperations(undoGroup);

        string report =
            $"Organização Segura Concluída ({scene.name}):\n" +
            $"- Objetos soltos agrupados (posições preservadas): {movedCount}\n" +
            $"- Missing Scripts removidos: {removedMissing}\n" +
            (warnings.Count == 0
                ? "- Auditoria de duplicatas/AudioListener: OK (nenhum conflito)."
                : "- Alertas encontrados:\n  • " + string.Join("\n  • ", warnings));

        if (warnings.Count > 0)
            Debug.LogWarning("[Orla 3D Organização]\n" + report);
        else
            Debug.Log("[Orla 3D Organização]\n" + report);

        EditorUtility.DisplayDialog("Organização Orla 3D", report, "OK");
    }

    private static void CheckSingletonCount<T>(string label, List<string> warnings) where T : Component
    {
        T[] found = Object.FindObjectsOfType<T>(true);
        if (found.Length > 1)
            warnings.Add($"Entidades {label} duplicadas: {found.Length}.");
    }

    private static bool IsGroupRoot(string name)
    {
        for (int i = 0; i < GroupNames.Length; i++)
            if (GroupNames[i] == name) return true;
        return false;
    }

    private static Transform GetOrCreateRootGroup(Scene scene, string groupName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == groupName) return root.transform;
        }
        GameObject go = new GameObject(groupName);
        Undo.RegisterCreatedObjectUndo(go, "Criar Grupo " + groupName);
        return go.transform;
    }

    private static string ClassifyRootObject(GameObject root)
    {
        if (root.GetComponent<Camera>() != null || root.GetComponent<Light>() != null)
            return "05_Camera_E_Luz";

        if (root.GetComponent<GirlPowerOrla3DGameFlow>() != null
            || root.GetComponent<GirlPowerOrla3DFirstDelivery>() != null
            || root.GetComponent<GirlPowerOrla3DMegaSystems>() != null
            || root.GetComponent<GirlPowerOrla3DAmbient>() != null
            || root.GetComponent<GirlPowerOrla3DAudio>() != null
            || root.GetComponent<GirlPowerOrla3DContactShadows>() != null
            || root.GetComponent<GirlPowerOrla3DInteractionHub>() != null)
            return "04_Sistemas_E_Fluxo";

        if (root.GetComponent<GirlPowerOrla3DCharacterAnimator>() != null
            || root.GetComponent<GirlPowerOrla3DPetCompanion>() != null
            || root.GetComponent<GirlPowerOrla3DNpcAI>() != null)
            return "02_Personagens_E_Pets";

        string low = root.name.ToLowerInvariant();
        if (low.Contains("barraca") || low.Contains("carrinho") || low.Contains("horta")
            || low.Contains("quiosque") || low.Contains("pavilhao") || low.Contains("flor")
            || low.Contains("mesa"))
            return "03_Feira_E_Interativos";

        return "01_Cenario_E_Terreno";
    }
}
