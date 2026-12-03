using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Fase D: Configura o HUD alinhado ao estado real do jogo e o enquadramento da aba Game na escala real (1x).
/// Inclui também atalho para executar todas as fases (A -> D) em sequência na cena 'Girl power 1- Sorvete'.
/// </summary>
public static class SorvetePhaseDSetup
{
    private const string TargetSceneName = "Girl power 1- Sorvete";

    [MenuItem("Sorvete/Fase D - Configurar HUD e Enquadramento")]
    public static void RunPhaseD()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.name != TargetSceneName)
        {
            EditorUtility.DisplayDialog(
                "Cena incorreta",
                $"Abra a cena '{TargetSceneName}.unity' antes de executar a Fase D.\nCena atual: '{activeScene.name}'.",
                "OK");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Fase D - HUD e Enquadramento");

        // 1. Anexa SorveteHUDController ao SorveteGameManager
        GameObject managerObj = GameObject.Find("SorveteGameManager");
        if (managerObj == null)
        {
            managerObj = new GameObject("SorveteGameManager");
            Undo.RegisterCreatedObjectUndo(managerObj, "Create SorveteGameManager");
            Undo.AddComponent<SorveteOrderManager>(managerObj);
            Undo.AddComponent<FlavorSelectionUI>(managerObj);
        }
        if (managerObj.GetComponent<SorveteHUDController>() == null)
            Undo.AddComponent<SorveteHUDController>(managerObj);

        // 2. Limpa/desativa UI arcade estática no Canvas e ajusta CanvasScaler para escala real
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas != null)
        {
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = Undo.AddComponent<CanvasScaler>(canvas.gameObject);
            Undo.RecordObject(scaler, "Configure CanvasScaler");
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            string[] legacyNames = { "Panel", "Pause", "Play", "Exit", "Button" };
            foreach (string legacy in legacyNames)
            {
                Transform t = canvas.transform.Find(legacy);
                if (t != null && t.gameObject.activeSelf)
                {
                    Undo.RecordObject(t.gameObject, "Disable Legacy UI");
                    t.gameObject.SetActive(false);
                }
            }
        }

        // 3. Ajusta enquadramento da Main Camera na escala real (orthographicSize = 6.0f)
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            Undo.RecordObject(mainCam, "Configure Camera Framing");
            mainCam.orthographic = true;
            mainCam.orthographicSize = 6.0f;

            GameObject player = GameObject.Find("Player_Sorveteira");
            if (player != null)
            {
                Undo.RecordObject(mainCam.transform, "Center Camera on Player");
                mainCam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, -10f);
            }
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(activeScene);

        string summary =
            "Fase D aplicada em 'Girl power 1- Sorvete':\n" +
            "- SorveteHUDController adicionado ao SorveteGameManager\n" +
            "- UI arcade legada (Panel/Pause/Play/Exit/Button) desativada no Canvas\n" +
            "- CanvasScaler padronizado para 1280x720 (Match 0.5)\n" +
            "- Main Camera ajustada para Orthographic Size 6.0 e alinhada à jogadora\n\n" +
            "Confira a aba Game na escala 1x, dê Play para validar o ciclo completo e salve com Ctrl+S.";

        Debug.Log("[SorvetePhaseDSetup]\n" + summary);
        EditorUtility.DisplayDialog("Fase D Concluída", summary, "OK");
    }

    [MenuItem("Sorvete/Executar Todas as Fases (A -> D)")]
    public static void RunAllPhases()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.name != TargetSceneName)
        {
            EditorUtility.DisplayDialog(
                "Cena incorreta",
                $"Abra a cena '{TargetSceneName}.unity' antes de executar as fases.\nCena atual: '{activeScene.name}'.",
                "OK");
            return;
        }

        SorvetePhaseAOrganizer.RunPhaseA();
        SorvetePhaseBSetup.RunPhaseB();
        SorvetePhaseCSetup.RunPhaseC();
        RunPhaseD();
    }
}
