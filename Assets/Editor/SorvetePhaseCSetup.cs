using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Fase C: Substitui coleta/entrega genérica por colisão pelo fluxo de pedido da florista,
/// escolha do sabor no carrinho parado e entrega da casquinha.
/// </summary>
public static class SorvetePhaseCSetup
{
    private const string TargetSceneName = "Girl power 1- Sorvete";

    [MenuItem("Sorvete/Fase C - Configurar Pedido e Florista")]
    public static void RunPhaseC()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.name != TargetSceneName)
        {
            EditorUtility.DisplayDialog(
                "Cena incorreta",
                $"Abra a cena '{TargetSceneName}.unity' antes de executar a Fase C.\nCena atual: '{activeScene.name}'.",
                "OK");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Fase C - Pedido da Florista e Sabores");

        GameObject actorsGroup = GameObject.Find("05_Gameplay_Actors");

        // 1. Desativa pickups genéricos de colisão (tag 'package' / 'Boost item')
        int disabledPickups = 0;
        foreach (GameObject root in activeScene.GetRootGameObjects())
        {
            foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
            {
                string lower = tr.name.ToLowerInvariant();
                if (lower.StartsWith("pickup") || lower.Contains("boost item"))
                {
                    if (tr.gameObject.activeSelf)
                    {
                        Undo.RecordObject(tr.gameObject, "Disable Generic Pickup");
                        tr.gameObject.SetActive(false);
                        disabledPickups++;
                    }
                }
            }
        }

        // 2. Cria ou atualiza SorveteGameManager (SorveteOrderManager + FlavorSelectionUI)
        GameObject managerObj = GameObject.Find("SorveteGameManager");
        if (managerObj == null)
        {
            managerObj = new GameObject("SorveteGameManager");
            Undo.RegisterCreatedObjectUndo(managerObj, "Create SorveteGameManager");
        }
        if (actorsGroup != null && managerObj.transform.parent != actorsGroup.transform)
            Undo.SetTransformParent(managerObj.transform, actorsGroup.transform, "Parent SorveteGameManager");

        if (managerObj.GetComponent<SorveteOrderManager>() == null)
            Undo.AddComponent<SorveteOrderManager>(managerObj);
        if (managerObj.GetComponent<FlavorSelectionUI>() == null)
            Undo.AddComponent<FlavorSelectionUI>(managerObj);

        // 3. Cria ou atualiza Florist_NPC no ponto de entrega/praça
        Vector3 floristPos = new Vector3(44f, 29f, 0f);
        GameObject tapete = GameObject.Find("tapeteee descarga");
        if (tapete != null)
            floristPos = tapete.transform.position + new Vector3(0f, 1.1f, 0f);

        GameObject floristObj = GameObject.Find("Florist_NPC");
        if (floristObj == null)
        {
            floristObj = new GameObject("Florist_NPC");
            Undo.RegisterCreatedObjectUndo(floristObj, "Create Florist_NPC");
            floristObj.transform.position = floristPos;
        }
        if (actorsGroup != null && floristObj.transform.parent != actorsGroup.transform)
            Undo.SetTransformParent(floristObj.transform, actorsGroup.transform, "Parent Florist_NPC");

        SpriteRenderer floristSr = floristObj.GetComponent<SpriteRenderer>();
        if (floristSr == null) floristSr = Undo.AddComponent<SpriteRenderer>(floristObj);
        floristSr.sortingLayerName = "PropsAndVehicles";
        floristSr.sortingOrder = 10;

        if (floristObj.GetComponent<FloristCustomer>() == null)
            Undo.AddComponent<FloristCustomer>(floristObj);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(activeScene);

        string summary =
            "Fase C aplicada em 'Girl power 1- Sorvete':\n" +
            $"- Pickups genéricos de colisão desativados: {disabledPickups}\n" +
            "- 'SorveteGameManager' configurado (SorveteOrderManager + FlavorSelectionUI)\n" +
            "- 'Florist_NPC' configurada (FloristCustomer)\n" +
            "- Fluxo ativo: Pedido da Florista -> [E] no Carrinho -> Escolher Sabor -> [E] Entregar na Florista (+100 pts)\n\n" +
            "Salve a cena (Ctrl+S) e teste no Play.";

        Debug.Log("[SorvetePhaseCSetup]\n" + summary);
        EditorUtility.DisplayDialog("Fase C Concluída", summary, "OK");
    }
}
