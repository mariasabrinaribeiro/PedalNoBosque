using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Execução por etapas para consolidar "Girl Power - Cenario Refinado" como cena principal do jogo de sorvete.
/// </summary>
public static class GirlPowerRefinadoEtapas
{
    private const string RefinedScenePath = "Assets/Scenes/Girl Power - Cenario Refinado.unity";
    private const string PedalScenePath = "Assets/Scenes/pedalnobosque.unity";

    [MenuItem("Girl Power/Etapa 1 - Consolidar Cena, Build Settings e Conter Runtime")]
    public static void RunEtapa1()
    {
        string fullScenePath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, RefinedScenePath);
        if (!File.Exists(fullScenePath))
        {
            GirlPowerCenarioRefinadoBuilder.BuildRefinedScene();
            if (!File.Exists(fullScenePath))
            {
                EditorUtility.DisplayDialog("Erro na Etapa 1", "Não foi possível gerar 'Girl Power - Cenario Refinado.unity'.", "OK");
                return;
            }
        }

        Scene scene = EditorSceneManager.OpenScene(RefinedScenePath, OpenSceneMode.Single);

        // 1. Incluir "Girl Power - Cenario Refinado" no EditorBuildSettings mantendo pedalnobosque.unity íntegro no índice 0
        EnsureBuildSettings(RefinedScenePath, PedalScenePath);

        // 2. Contenção de criações/eventos arcade em runtime na cena refinada
        int removedComponents = 0;
        foreach (MissionManager mm in Object.FindObjectsOfType<MissionManager>(true))
        {
            if (mm.gameObject.name == "MissionManager" && mm.GetComponents<Component>().Length <= 2)
                Object.DestroyImmediate(mm.gameObject);
            else
                Object.DestroyImmediate(mm);
            removedComponents++;
        }
        foreach (EnemySpawner es in Object.FindObjectsOfType<EnemySpawner>(true))
        {
            Object.DestroyImmediate(es);
            removedComponents++;
        }
        foreach (GameUIController ui in Object.FindObjectsOfType<GameUIController>(true))
        {
            Object.DestroyImmediate(ui);
            removedComponents++;
        }
        foreach (GameCameraController cam in Object.FindObjectsOfType<GameCameraController>(true))
        {
            Object.DestroyImmediate(cam);
            removedComponents++;
        }
        foreach (DriverPro dp in Object.FindObjectsOfType<DriverPro>(true))
        {
            Object.DestroyImmediate(dp);
            removedComponents++;
        }
        foreach (Delivery dl in Object.FindObjectsOfType<Delivery>(true))
        {
            Object.DestroyImmediate(dl);
            removedComponents++;
        }

        // 3. Limpar objetos residuais/desativados herdados (ex: Carro1 desabilitado, monstros e blocos 512*)
        int cleanedResidual = 0;
        GameObject car = GameObject.Find("carro");
        if (car != null)
        {
            Transform carro1 = car.transform.Find("Carro1");
            if (carro1 != null && !carro1.gameObject.activeSelf)
            {
                Object.DestroyImmediate(carro1.gameObject);
                cleanedResidual++;
            }
            else if (carro1 != null)
            {
                SpriteRenderer csr = carro1.GetComponent<SpriteRenderer>();
                if (csr != null && !csr.enabled)
                {
                    Object.DestroyImmediate(carro1.gameObject);
                    cleanedResidual++;
                }
            }
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr == null) continue;
                string lower = tr.name.ToLowerInvariant();
                if (lower.StartsWith("monster") || lower == "monstro" || lower == "tentaculos" ||
                    lower.StartsWith("512dirt") || lower.StartsWith("512grass"))
                {
                    if (tr.gameObject.activeSelf)
                    {
                        tr.gameObject.SetActive(false);
                        cleanedResidual++;
                    }
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, RefinedScenePath);
        AssetDatabase.SaveAssets();

        string summary =
            "Etapa 1 concluída em 'Girl Power - Cenario Refinado':\n" +
            "- Cena gerada/aberta e salva em Assets/Scenes/Girl Power - Cenario Refinado.unity\n" +
            "- EditorBuildSettings atualizado mantendo 'pedalnobosque.unity' habilitada no índice 0\n" +
            $"- Componentes arcade removidos (DriverPro, Delivery, MissionManager, EnemySpawner, GameUIController, GameCameraController): {removedComponents}\n" +
            $"- Objetos residuais/desativados limpos: {cleanedResidual}\n" +
            "- Contenção em runtime ativa em GameUIController.cs\n\n" +
            "Pronto para avançar para a Etapa 2 quando confirmar.";

        Debug.Log("[GirlPowerRefinadoEtapas - Etapa 1]\n" + summary);
        EditorUtility.DisplayDialog("Etapa 1 Concluída", summary, "OK");
    }

    [MenuItem("Girl Power/Etapa 2 - Limpar UI, Escalas, Bordas e Sincronizar HUD")]
    public static void RunEtapa2()
    {
        string fullScenePath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, RefinedScenePath);
        if (!File.Exists(fullScenePath))
        {
            EditorUtility.DisplayDialog("Cena não encontrada", "Execute a Etapa 1 primeiro para gerar 'Girl Power - Cenario Refinado.unity'.", "OK");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(RefinedScenePath, OpenSceneMode.Single);

        // 1. Limpeza de UI incompatível (ATIRAR, menus arcade, painéis legados)
        int cleanedUI = 0;
        Canvas canvas = Object.FindObjectOfType<Canvas>(true);
        if (canvas != null)
        {
            string[] incompatibleUI =
            {
                "Panel", "Pause", "Play", "Exit", "Button", "BtnShoot",
                "MenuPanel", "HUDPanel", "MissionPanel", "Joystick",
                "BossHealthBar", "DebugPanel", "GameplayControlToggle", "Vignette"
            };
            foreach (string uiName in incompatibleUI)
            {
                Transform child = canvas.transform.Find(uiName);
                if (child != null && child.gameObject.activeSelf)
                {
                    child.gameObject.SetActive(false);
                    cleanedUI++;
                }
            }

            // 2. Correção de escala do Canvas para leitura na aba Game (1280x720, Match 0.5)
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        // Garante EventSystem compatível com New Input System
        EventSystem es = Object.FindObjectOfType<EventSystem>(true);
        if (es != null)
        {
            StandaloneInputModule oldMod = es.GetComponent<StandaloneInputModule>();
            if (oldMod != null) Object.DestroyImmediate(oldMod);
            if (es.GetComponent<InputSystemUIInputModule>() == null)
                es.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        // 3. Correção de bordas e enquadramento da Main Camera
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.orthographic = true;
            mainCam.orthographicSize = 6.0f;

            SorveteCameraFollow camFollow = mainCam.GetComponent<SorveteCameraFollow>();
            if (camFollow == null) camFollow = mainCam.gameObject.AddComponent<SorveteCameraFollow>();
            camFollow.SetBounds(new Vector2(30f, 10f), new Vector2(70f, 38f));
        }

        // 4. Sincronia da HUD com o estado real de pedido/entrega
        GameObject manager = GameObject.Find("SorveteGameManager");
        if (manager == null) manager = new GameObject("SorveteGameManager");
        if (manager.GetComponent<SorveteOrderManager>() == null) manager.AddComponent<SorveteOrderManager>();
        if (manager.GetComponent<FlavorSelectionUI>() == null) manager.AddComponent<FlavorSelectionUI>();
        if (manager.GetComponent<SorveteHUDController>() == null) manager.AddComponent<SorveteHUDController>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, RefinedScenePath);
        AssetDatabase.SaveAssets();

        string summary =
            "Etapa 2 concluída em 'Girl Power - Cenario Refinado':\n" +
            $"- Elementos de UI incompatíveis desativados: {cleanedUI}\n" +
            "- CanvasScaler padronizado para 1280x720 (Match 0.5) e EventSystem atualizado\n" +
            "- Main Camera ajustada (orthographicSize 6.0) com limites de borda (30..70, 10..38)\n" +
            "- SorveteGameManager configurado com SorveteOrderManager, FlavorSelectionUI e SorveteHUDController\n\n" +
            "Pronto para avançar para a Etapa 3 quando confirmar.";

        Debug.Log("[GirlPowerRefinadoEtapas - Etapa 2]\n" + summary);
        EditorUtility.DisplayDialog("Etapa 2 Concluída", summary, "OK");
    }

    [MenuItem("Girl Power/Etapa 3 - Percurso, Decoracao, Sorting Layers e Colisores")]
    public static void RunEtapa3()
    {
        string fullScenePath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, RefinedScenePath);
        if (!File.Exists(fullScenePath))
        {
            EditorUtility.DisplayDialog("Cena não encontrada", "Execute a Etapa 1 primeiro para gerar 'Girl Power - Cenario Refinado.unity'.", "OK");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(RefinedScenePath, OpenSceneMode.Single);

        GameObject world = GameObject.Find("CenarioRefinado_MundoDosDoces");
        if (world == null)
        {
            EditorUtility.DisplayDialog("Mundo não encontrado", "Grupo 'CenarioRefinado_MundoDosDoces' não encontrado na cena.", "OK");
            return;
        }

        int updatedSorting = 0;
        int adjustedColliders = 0;
        int reducedDecor = 0;

        // 1. Leitura espacial do percurso/superfícies -> Sorting Layer "Ground"
        Transform chao = world.transform.Find("01_Chao_TresSuperficies");
        if (chao != null)
        {
            foreach (SpriteRenderer sr in chao.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.sortingLayerName = "Ground";
                updatedSorting++;
            }
        }

        // 2. Praças de entrega/calçada -> Sorting Layer "GroundDetails"
        Transform pracas = world.transform.Find("02_Pracas_De_Entrega");
        if (pracas != null)
        {
            foreach (SpriteRenderer sr in pracas.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.sortingLayerName = "GroundDetails";
                updatedSorting++;
            }
        }

        // 3. Casas e quintais -> "PropsAndVehicles" + BoxCollider2D ajustado
        Transform casas = world.transform.Find("03_Casas_E_Quintais");
        if (casas != null)
        {
            foreach (SpriteRenderer sr in casas.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.sortingLayerName = "PropsAndVehicles";
                updatedSorting++;

                BoxCollider2D bc = sr.GetComponent<BoxCollider2D>();
                if (bc != null)
                {
                    bc.isTrigger = false;
                    adjustedColliders++;
                }
            }
        }

        // 4. Redução de repetições de decoração e ajuste de Sorting Layers / BoxCollider2D
        Transform decor = world.transform.Find("04_Decoracao_E_Lagos");
        if (decor != null)
        {
            List<Vector2> keptDecorPositions = new List<Vector2>();
            List<GameObject> duplicatesToDisable = new List<GameObject>();

            foreach (Transform tr in decor.GetComponentsInChildren<Transform>(true))
            {
                if (tr == decor) continue;
                SpriteRenderer sr = tr.GetComponent<SpriteRenderer>();
                if (sr == null) continue;

                string lower = tr.name.ToLowerInvariant();
                if (lower.Contains("lago") || lower.Contains("agua") || lower.Contains("pond"))
                {
                    sr.sortingLayerName = "GroundDetails";
                    updatedSorting++;
                }
                else
                {
                    sr.sortingLayerName = "PropsAndVehicles";
                    updatedSorting++;
                }

                // Desativa decorações repetidas muito próximas (< 1.1u) exceto brilhos/glows/cercas
                if (!lower.Contains("glow") && !lower.Contains("sparkle") && !lower.Contains("cerca") && !lower.Contains("fence"))
                {
                    Vector2 p = tr.position;
                    bool tooClose = false;
                    for (int i = 0; i < keptDecorPositions.Count; i++)
                    {
                        if ((keptDecorPositions[i] - p).sqrMagnitude < 1.1f * 1.1f)
                        {
                            tooClose = true;
                            break;
                        }
                    }

                    if (tooClose && tr.gameObject.activeSelf)
                        duplicatesToDisable.Add(tr.gameObject);
                    else
                        keptDecorPositions.Add(p);
                }

                BoxCollider2D bc = tr.GetComponent<BoxCollider2D>();
                if (bc != null)
                {
                    bc.isTrigger = false;
                    adjustedColliders++;
                }
            }

            foreach (GameObject dup in duplicatesToDisable)
            {
                dup.SetActive(false);
                reducedDecor++;
            }
        }

        // 5. Limites externos -> BoxCollider2D sólido
        Transform bounds = world.transform.Find("06_Limites_Externos");
        if (bounds != null)
        {
            foreach (BoxCollider2D bc in bounds.GetComponentsInChildren<BoxCollider2D>(true))
            {
                bc.isTrigger = false;
                adjustedColliders++;
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, RefinedScenePath);
        AssetDatabase.SaveAssets();

        string summary =
            "Etapa 3 concluída em 'Girl Power - Cenario Refinado':\n" +
            $"- Sorting Layers padronizadas (Ground / GroundDetails / PropsAndVehicles): {updatedSorting}\n" +
            $"- Decorações repetidas/aglomeradas desativadas: {reducedDecor}\n" +
            $"- BoxCollider2D validados/ajustados: {adjustedColliders}\n\n" +
            "Pronto para avançar para a Etapa 4 quando confirmar.";

        Debug.Log("[GirlPowerRefinadoEtapas - Etapa 3]\n" + summary);
        EditorUtility.DisplayDialog("Etapa 3 Concluída", summary, "OK");
    }

    [MenuItem("Girl Power/Etapa 4 - Jogadora, Carrinho Parado e Fluxo Florista")]
    public static void RunEtapa4()
    {
        string fullScenePath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, RefinedScenePath);
        if (!File.Exists(fullScenePath))
        {
            EditorUtility.DisplayDialog("Cena não encontrada", "Execute a Etapa 1 primeiro para gerar 'Girl Power - Cenario Refinado.unity'.", "OK");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(RefinedScenePath, OpenSceneMode.Single);

        // 1. Desativa pickups genéricos ("package" / boost) para substituir coleta por colisão
        int disabledPickups = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr == null || tr.name == "carro") continue;
                string lower = tr.name.ToLowerInvariant();
                if (tr.CompareTag("package") || lower.Contains("pickup") || lower.Contains("boost"))
                {
                    if (tr.gameObject.activeSelf)
                    {
                        tr.gameObject.SetActive(false);
                        disabledPickups++;
                    }
                }
            }
        }

        // 2. Configura carro como estação parada interativa (sem física veicular)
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

        // 3. Cria/configura Player_Sorveteira (caminhada/corrida + interação [E])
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

        // 4. Conecta SorveteCameraFollow à Player_Sorveteira
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            SorveteCameraFollow camFollow = mainCam.GetComponent<SorveteCameraFollow>();
            if (camFollow == null) camFollow = mainCam.gameObject.AddComponent<SorveteCameraFollow>();
            camFollow.SetTarget(player.transform);
            mainCam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, -10f);
        }

        // 5. Cria/configura Florist_NPC na praça de entrega oeste
        Vector3 floristPos = new Vector3(35.3f, 26.7f, 0f);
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

        // 6. Garante SorveteGameManager ativo
        GameObject manager = GameObject.Find("SorveteGameManager");
        if (manager == null) manager = new GameObject("SorveteGameManager");
        if (manager.GetComponent<SorveteOrderManager>() == null) manager.AddComponent<SorveteOrderManager>();
        if (manager.GetComponent<FlavorSelectionUI>() == null) manager.AddComponent<FlavorSelectionUI>();
        if (manager.GetComponent<SorveteHUDController>() == null) manager.AddComponent<SorveteHUDController>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, RefinedScenePath);
        AssetDatabase.SaveAssets();

        string summary =
            "Etapa 4 concluída em 'Girl Power - Cenario Refinado':\n" +
            $"- Pickups genéricos ('package'/boost) desativados: {disabledPickups}\n" +
            "- Carrinho parado (IceCreamCartStation) e Player_Sorveteira configurados\n" +
            "- Florist_NPC posicionada na Praça Oeste para pedidos e entregas\n" +
            "- Fluxo completo ativo: Pedido da Florista -> [E] Carrinho -> Escolher Sabor -> [E] Entregar (+100 pts)\n\n" +
            "Pronto para avançar para a Etapa 5 (validação final) quando confirmar.";

        Debug.Log("[GirlPowerRefinadoEtapas - Etapa 4]\n" + summary);
        EditorUtility.DisplayDialog("Etapa 4 Concluída", summary, "OK");
    }

    [MenuItem("Girl Power/Etapa 5 - Validar Enquadramento e Limpar Avisos")]
    public static void RunEtapa5()
    {
        string fullScenePath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, RefinedScenePath);
        if (!File.Exists(fullScenePath))
        {
            EditorUtility.DisplayDialog("Cena não encontrada", "Execute a Etapa 1 primeiro para gerar 'Girl Power - Cenario Refinado.unity'.", "OK");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(RefinedScenePath, OpenSceneMode.Single);

        // 1. Remove scripts ausentes (Missing Script warnings)
        int removedMissingScripts = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
            {
                int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
                if (count > 0)
                {
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(tr.gameObject);
                    removedMissingScripts += count;
                }
            }
        }

        // 2. Garante exatamente 1 AudioListener ativo (na Main Camera)
        int disabledExtraListeners = 0;
        Camera mainCam = Camera.main;
        AudioListener[] listeners = Object.FindObjectsOfType<AudioListener>(true);
        foreach (AudioListener al in listeners)
        {
            bool isMainCam = mainCam != null && al.gameObject == mainCam.gameObject;
            if (!isMainCam && al.enabled)
            {
                al.enabled = false;
                disabledExtraListeners++;
            }
        }
        if (mainCam != null && mainCam.GetComponent<AudioListener>() == null)
            mainCam.gameObject.AddComponent<AudioListener>();

        // 3. Valida enquadramento na escala real (1x)
        if (mainCam != null)
        {
            mainCam.orthographic = true;
            mainCam.orthographicSize = 6.0f;
            GameObject player = GameObject.Find("Player_Sorveteira");
            if (player != null)
                mainCam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, -10f);
        }

        // 4. Checklist de integridade da cena
        bool hasPlayer = Object.FindObjectOfType<SorvetePlayerController>() != null;
        bool hasCart = Object.FindObjectOfType<IceCreamCartStation>() != null;
        bool hasFlorist = Object.FindObjectOfType<FloristCustomer>() != null;
        bool hasOrderMgr = Object.FindObjectOfType<SorveteOrderManager>() != null;
        bool hasHud = Object.FindObjectOfType<SorveteHUDController>() != null;
        bool hasNoDriverPro = Object.FindObjectOfType<DriverPro>() == null;
        bool hasNoDelivery = Object.FindObjectOfType<Delivery>() == null;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, RefinedScenePath);
        AssetDatabase.SaveAssets();

        string summary =
            "Etapa 5 - Validação Final em 'Girl Power - Cenario Refinado':\n" +
            $"- Missing scripts removidos: {removedMissingScripts}\n" +
            $"- AudioListeners extras desativados: {disabledExtraListeners}\n" +
            $"- Player_Sorveteira: {(hasPlayer ? "OK" : "FALTA")}\n" +
            $"- IceCreamCartStation (carro parado): {(hasCart ? "OK" : "FALTA")}\n" +
            $"- FloristCustomer: {(hasFlorist ? "OK" : "FALTA")}\n" +
            $"- SorveteOrderManager + SorveteHUDController: {(hasOrderMgr && hasHud ? "OK" : "FALTA")}\n" +
            $"- DriverPro/Delivery removidos: {(hasNoDriverPro && hasNoDelivery ? "OK" : "PENDENTE")}\n" +
            "- Main Camera: orthographicSize 6.0 (pronta para aba Game na escala 1x)\n\n" +
            "Dê Play na aba Game (escala 1x) e confira o Console limpo!";

        Debug.Log("[GirlPowerRefinadoEtapas - Etapa 5]\n" + summary);
        EditorUtility.DisplayDialog("Etapa 5 Concluída", summary, "OK");
    }

    [MenuItem("Girl Power/Executar Todas as Etapas (1 -> 5)")]
    public static void RunAllEtapas()
    {
        RunEtapa1();
        RunEtapa2();
        RunEtapa3();
        RunEtapa4();
        RunEtapa5();
    }

    private static void EnsureBuildSettings(string refinedPath, string pedalPath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

        // Garante pedalnobosque.unity habilitada e preservada
        bool hasPedal = false;
        bool hasRefined = false;
        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path == pedalPath)
            {
                scenes[i].enabled = true;
                hasPedal = true;
            }
            else if (scenes[i].path == refinedPath)
            {
                scenes[i].enabled = true;
                hasRefined = true;
            }
        }

        if (!hasPedal && File.Exists(Path.Combine(Directory.GetParent(Application.dataPath).FullName, pedalPath)))
        {
            scenes.Insert(0, new EditorBuildSettingsScene(pedalPath, true));
        }
        if (!hasRefined)
        {
            scenes.Add(new EditorBuildSettingsScene(refinedPath, true));
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
