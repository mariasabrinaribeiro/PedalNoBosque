using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Fase B: Configura a cena 'Girl power 1- Sorvete' para o fluxo a pé:
/// - Remove DriverPro/Delivery do 'carro' e desativa monstros estáticos
/// - Transforma 'carro' em estação parada interativa (IceCreamCartStation)
/// - Cria 'Player_Sorveteira' com caminhada/corrida (SorvetePlayerController)
/// - Configura Main Camera com SorveteCameraFollow
/// </summary>
public static class SorvetePhaseBSetup
{
    private const string TargetSceneName = "Girl power 1- Sorvete";

    [MenuItem("Sorvete/Fase B - Configurar Jogador e Carrinho")]
    public static void RunPhaseB()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.name != TargetSceneName)
        {
            EditorUtility.DisplayDialog(
                "Cena incorreta",
                $"Abra a cena '{TargetSceneName}.unity' antes de executar a Fase B.\nCena atual: '{activeScene.name}'.",
                "OK");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Fase B - Jogador e Carrinho Parado");

        GameObject actorsGroup = GameObject.Find("05_Gameplay_Actors");
        GameObject car = GameObject.Find("carro");
        if (car == null)
        {
            EditorUtility.DisplayDialog("Objeto não encontrado", "Objeto 'carro' não encontrado na cena.", "OK");
            return;
        }

        // 1. Remove comportamento arcade de veículo/tiro/entrega genérica do carro
        DriverPro oldDriver = car.GetComponent<DriverPro>();
        if (oldDriver != null) Undo.DestroyObjectImmediate(oldDriver);

        Delivery oldDelivery = car.GetComponent<Delivery>();
        if (oldDelivery != null) Undo.DestroyObjectImmediate(oldDelivery);

        // 2. Configura o carro como estação parada e interativa
        Undo.RecordObject(car, "Configure Parked Cart");
        car.tag = "Carro";

        Rigidbody2D carRb = car.GetComponent<Rigidbody2D>();
        if (carRb == null) carRb = Undo.AddComponent<Rigidbody2D>(car);
        carRb.bodyType = RigidbodyType2D.Static;
        carRb.gravityScale = 0f;

        BoxCollider2D carBodyCol = car.GetComponent<BoxCollider2D>();
        if (carBodyCol == null) carBodyCol = Undo.AddComponent<BoxCollider2D>(car);
        carBodyCol.isTrigger = false;

        if (car.GetComponent<IceCreamCartStation>() == null)
            Undo.AddComponent<IceCreamCartStation>(car);

        // 3. Desativa monstros estáticos herdados do modo arcade
        int disabledMonsters = 0;
        foreach (GameObject root in activeScene.GetRootGameObjects())
        {
            foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
            {
                string lower = tr.name.ToLowerInvariant();
                if (lower.StartsWith("monster") || lower == "monstro" || lower == "tentaculos")
                {
                    if (tr.gameObject.activeSelf)
                    {
                        Undo.RecordObject(tr.gameObject, "Disable Arcade Monster");
                        tr.gameObject.SetActive(false);
                        disabledMonsters++;
                    }
                }
            }
        }

        // 4. Cria ou atualiza Player_Sorveteira ao lado do carrinho
        GameObject player = GameObject.Find("Player_Sorveteira");
        if (player == null)
        {
            player = new GameObject("Player_Sorveteira");
            Undo.RegisterCreatedObjectUndo(player, "Create Player_Sorveteira");
            player.transform.position = car.transform.position + new Vector3(0f, -2.1f, 0f);
        }

        if (actorsGroup != null && player.transform.parent != actorsGroup.transform)
            Undo.SetTransformParent(player.transform, actorsGroup.transform, "Parent Player");

        SpriteRenderer playerSr = player.GetComponent<SpriteRenderer>();
        if (playerSr == null) playerSr = Undo.AddComponent<SpriteRenderer>(player);
        playerSr.sortingLayerName = "PropsAndVehicles";
        playerSr.sortingOrder = 10;

        Rigidbody2D playerRb = player.GetComponent<Rigidbody2D>();
        if (playerRb == null) playerRb = Undo.AddComponent<Rigidbody2D>(player);
        playerRb.gravityScale = 0f;
        playerRb.interpolation = RigidbodyInterpolation2D.Interpolate;
        playerRb.constraints = RigidbodyConstraints2D.FreezeRotation;

        CircleCollider2D playerCol = player.GetComponent<CircleCollider2D>();
        if (playerCol == null) playerCol = Undo.AddComponent<CircleCollider2D>(player);
        playerCol.isTrigger = false;
        playerCol.radius = 0.35f;

        if (player.GetComponent<SorvetePlayerController>() == null)
            Undo.AddComponent<SorvetePlayerController>(player);

        // 5. Configura Main Camera para seguir Player_Sorveteira
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            GameCameraController oldCam = mainCam.GetComponent<GameCameraController>();
            if (oldCam != null) Undo.DestroyObjectImmediate(oldCam);

            SorveteCameraFollow camFollow = mainCam.GetComponent<SorveteCameraFollow>();
            if (camFollow == null) camFollow = Undo.AddComponent<SorveteCameraFollow>(mainCam.gameObject);
            camFollow.SetTarget(player.transform);

            Undo.RecordObject(mainCam.transform, "Align Camera");
            mainCam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, -10f);
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(activeScene);

        string summary =
            "Fase B aplicada em 'Girl power 1- Sorvete':\n" +
            "- DriverPro e Delivery removidos de 'carro'\n" +
            "- 'carro' configurado como estação parada (IceCreamCartStation)\n" +
            $"- Monstros/tentáculos arcade desativados: {disabledMonsters}\n" +
            "- 'Player_Sorveteira' criado/configurado (WASD/Setas + Shift correr + E interagir)\n" +
            "- Main Camera configurada com SorveteCameraFollow\n\n" +
            "Salve a cena (Ctrl+S) e teste no Play.";

        Debug.Log("[SorvetePhaseBSetup]\n" + summary);
        EditorUtility.DisplayDialog("Fase B Concluída", summary, "OK");
    }
}
