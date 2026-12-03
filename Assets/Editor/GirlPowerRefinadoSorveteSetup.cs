using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Etapa 2: Consolida o jogo de carrinho de sorvete tendo "Girl Power - Cenario Refinado" como cena principal:
/// - Gera/abre a cena refinada e registra no EditorBuildSettings mantendo pedalnobosque.unity íntegro
/// - Remove fluxo arcade (DriverPro, Delivery, MissionManager, GameCameraController, pickups "package")
/// - Limpa UI legada do Canvas e padroniza CanvasScaler (1280x720) e enquadramento da câmera
/// - Sincroniza carro parado, Player_Sorveteira, Florist_NPC, SorveteOrderManager, FlavorSelectionUI e SorveteHUDController
/// </summary>
public static class GirlPowerRefinadoSorveteSetup
{
    private const string RefinedScenePath = "Assets/Scenes/Girl Power - Cenario Refinado.unity";

    [MenuItem("Girl Power/3. Consolidar Jogo de Sorvete (Etapa 2)")]
    public static void RunConsolidation()
    {
        string fullScenePath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, RefinedScenePath);
        if (!File.Exists(fullScenePath))
        {
            GirlPowerCenarioRefinadoBuilder.BuildRefinedScene();
            if (!File.Exists(fullScenePath))
            {
                EditorUtility.DisplayDialog("Erro", "Não foi possível gerar 'Girl Power - Cenario Refinado.unity'.", "OK");
                return;
            }
        }

        Scene scene = EditorSceneManager.OpenScene(RefinedScenePath, OpenSceneMode.Single);

        // 1. Registrar cena no EditorBuildSettings mantendo pedalnobosque.unity intacta no índice 0
        EnsureBuildSettingsContains(RefinedScenePath);

        // 2. Remover componentes arcade (DriverPro, Delivery, MissionManager, EnemySpawner)
        foreach (DriverPro dp in Object.FindObjectsOfType<DriverPro>(true))
            Object.DestroyImmediate(dp);
        foreach (Delivery dl in Object.FindObjectsOfType<Delivery>(true))
            Object.DestroyImmediate(dl);
        foreach (MissionManager mm in Object.FindObjectsOfType<MissionManager>(true))
        {
            if (mm.gameObject.name == "MissionManager")
                Object.DestroyImmediate(mm.gameObject);
            else
                Object.DestroyImmediate(mm);
        }
        foreach (EnemySpawner es in Object.FindObjectsOfType<EnemySpawner>(true))
            Object.DestroyImmediate(es);

        // 3. Desativar pickups genéricos com tag "package" e Boost item
        int disabledPickups = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr == null) continue;
                string lower = tr.name.ToLowerInvariant();
                if (tr.CompareTag("package") || lower.Contains("pickup") || lower.Contains("boost"))
                {
                    if (tr.gameObject.activeSelf && tr.name != "carro")
                    {
                        tr.gameObject.SetActive(false);
                        disabledPickups++;
                    }
                }
            }
        }

        // 4. Configurar carro como estação parada e interativa
        GameObject car = GameObject.Find("carro");
        if (car != null)
        {
            car.tag = "Carro";
            Rigidbody2D carRb = car.GetComponent<Rigidbody2D>();
            if (carRb == null) carRb = car.AddComponent<Rigidbody2D>();
            carRb.bodyType = RigidbodyType2D.Static;
            carRb.gravityScale = 0f;

            BoxCollider2D carCol = car.GetComponent<BoxCollider2D>();
            if (carCol == null) carCol = car.AddComponent<BoxCollider2D>();
            carCol.isTrigger = false;

            if (car.GetComponent<IceCreamCartStation>() == null)
                car.AddComponent<IceCreamCartStation>();
        }

        // 5. Criar/configurar Player_Sorveteira ao lado do carro
        Vector3 startPos = car != null ? car.transform.position + new Vector3(0f, -2.0f, 0f) : new Vector3(59.3f, 18.0f, 0f);
        GameObject player = GameObject.Find("Player_Sorveteira");
        if (player == null)
        {
            player = new GameObject("Player_Sorveteira");
            player.transform.position = startPos;
        }

        SpriteRenderer playerSr = player.GetComponent<SpriteRenderer>();
        if (playerSr == null) playerSr = player.AddComponent<SpriteRenderer>();
        playerSr.sortingLayerName = "PropsAndVehicles";
        playerSr.sortingOrder = 15;

        Rigidbody2D playerRb = player.GetComponent<Rigidbody2D>();
        if (playerRb == null) playerRb = player.AddComponent<Rigidbody2D>();
        playerRb.gravityScale = 0f;
        playerRb.interpolation = RigidbodyInterpolation2D.Interpolate;
        playerRb.constraints = RigidbodyConstraints2D.FreezeRotation;

        CircleCollider2D playerCol = player.GetComponent<CircleCollider2D>();
        if (playerCol == null) playerCol = player.AddComponent<CircleCollider2D>();
        playerCol.isTrigger = false;
        playerCol.radius = 0.35f;

        if (player.GetComponent<SorvetePlayerController>() == null)
            player.AddComponent<SorvetePlayerController>();

        // 6. Posicionar Florist_NPC na praça de entrega oeste (ou norte)
        Vector3 floristPos = new Vector3(35.3f, 26.6f, 0f);
        GameObject plazaWest = GameObject.Find("Descarga de sorvete - Praça Oeste");
        if (plazaWest != null)
            floristPos = plazaWest.transform.position + new Vector3(0f, 0.9f, 0f);

        GameObject florist = GameObject.Find("Florist_NPC");
        if (florist == null)
        {
            florist = new GameObject("Florist_NPC");
            florist.transform.position = floristPos;
        }
        SpriteRenderer floristSr = florist.GetComponent<SpriteRenderer>();
        if (floristSr == null) floristSr = florist.AddComponent<SpriteRenderer>();
        floristSr.sortingLayerName = "PropsAndVehicles";
        floristSr.sortingOrder = 14;
        if (florist.GetComponent<FloristCustomer>() == null)
            florist.AddComponent<FloristCustomer>();

        // 7. Criar/configurar SorveteGameManager (OrderManager + FlavorSelectionUI + HUD)
        GameObject manager = GameObject.Find("SorveteGameManager");
        if (manager == null) manager = new GameObject("SorveteGameManager");
        if (manager.GetComponent<SorveteOrderManager>() == null) manager.AddComponent<SorveteOrderManager>();
        if (manager.GetComponent<FlavorSelectionUI>() == null) manager.AddComponent<FlavorSelectionUI>();
        if (manager.GetComponent<SorveteHUDController>() == null) manager.AddComponent<SorveteHUDController>();

        // 8. Limpar UI incompatível no Canvas e ajustar escala 1280x720
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas != null)
        {
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            string[] legacyNames = { "Panel", "Pause", "Play", "Exit", "Button" };
            foreach (string legacy in legacyNames)
            {
                Transform t = canvas.transform.Find(legacy);
                if (t != null) t.gameObject.SetActive(false);
            }
        }

        // 9. Configurar câmera e limites do cenário refinado (sem vazamento de borda)
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            GameCameraController oldCam = mainCam.GetComponent<GameCameraController>();
            if (oldCam != null) Object.DestroyImmediate(oldCam);

            mainCam.orthographic = true;
            mainCam.orthographicSize = 6.0f;
            mainCam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, -10f);

            SorveteCameraFollow camFollow = mainCam.GetComponent<SorveteCameraFollow>();
            if (camFollow == null) camFollow = mainCam.gameObject.AddComponent<SorveteCameraFollow>();
            camFollow.SetTarget(player.transform);
            camFollow.SetBounds(new Vector2(30f, 10f), new Vector2(70f, 38f));
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, RefinedScenePath);
        AssetDatabase.SaveAssets();

        string summary =
            "Etapa 2 concluída em 'Girl Power - Cenario Refinado':\n" +
            $"- Cena registrada no EditorBuildSettings (pedalnobosque.unity preservada)\n" +
            $"- Pickups genéricos ('package'/boost) desativados: {disabledPickups}\n" +
            "- DriverPro/Delivery/MissionManager removidos\n" +
            "- Carrinho parado (IceCreamCartStation), Player_Sorveteira e Florist_NPC configurados\n" +
            "- SorveteOrderManager + FlavorSelectionUI + SorveteHUDController sincronizados\n" +
            "- CanvasScaler (1280x720) e câmera (size 6.0, bounds 30..70 / 10..38) ajustados\n\n" +
            "Dê Play na aba Game (escala 1x) para testar o fluxo completo!";

        Debug.Log("[GirlPowerRefinadoSorveteSetup]\n" + summary);
        EditorUtility.DisplayDialog("Etapa 2 Concluída", summary, "OK");
    }

    private static void EnsureBuildSettingsContains(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path == scenePath)
            {
                scenes[i].enabled = true;
                EditorBuildSettings.scenes = scenes.ToArray();
                return;
            }
        }

        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
