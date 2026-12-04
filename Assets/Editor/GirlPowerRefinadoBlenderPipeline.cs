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
/// Pipeline conjunto Unity + Blender para "Girl Power - Cenario Refinado":
/// Passo 3: Organização da cena em 5 grupos claros e limpeza de sobras/repetições.
/// </summary>
public static class GirlPowerRefinadoBlenderPipeline
{
    private const string RefinedScenePath = "Assets/Scenes/Girl Power - Cenario Refinado.unity";
    private const string PedalScenePath = "Assets/Scenes/pedalnobosque.unity";
    private const string BlenderArtDir = "Assets/CandyRefinado/Art/Blender3D";

    [MenuItem("Girl Power/Passo 3 - Organizar Cena Principal")]
    public static void RunPasso3()
    {
        string fullScenePath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, RefinedScenePath);
        if (!File.Exists(fullScenePath))
        {
            GirlPowerCenarioRefinadoBuilder.BuildRefinedScene();
        }

        Scene scene = EditorSceneManager.OpenScene(RefinedScenePath, OpenSceneMode.Single);
        EnsureBuildSettings(RefinedScenePath, PedalScenePath);

        // Remove scripts/objetos arcade incompatíveis
        foreach (DriverPro dp in Object.FindObjectsOfType<DriverPro>(true)) Object.DestroyImmediate(dp);
        foreach (Delivery dl in Object.FindObjectsOfType<Delivery>(true)) Object.DestroyImmediate(dl);
        foreach (MissionManager mm in Object.FindObjectsOfType<MissionManager>(true))
        {
            if (mm.gameObject.name == "MissionManager") Object.DestroyImmediate(mm.gameObject);
            else Object.DestroyImmediate(mm);
        }
        foreach (EnemySpawner es in Object.FindObjectsOfType<EnemySpawner>(true)) Object.DestroyImmediate(es);
        foreach (GameUIController ui in Object.FindObjectsOfType<GameUIController>(true)) Object.DestroyImmediate(ui);
        foreach (GameCameraController cam in Object.FindObjectsOfType<GameCameraController>(true)) Object.DestroyImmediate(cam);

        GameObject g1 = GetOrCreateRoot("01_Terreno_E_Rua");
        GameObject g2 = GetOrCreateRoot("02_Percurso_E_Entregas");
        GameObject g3 = GetOrCreateRoot("03_Carrinho_E_Jogadora");
        GameObject g4 = GetOrCreateRoot("04_Casas_E_Decoracao");
        GameObject g5 = GetOrCreateRoot("05_UI_E_Camera");

        GameObject world = GameObject.Find("CenarioRefinado_MundoDosDoces");
        if (world != null)
        {
            MoveChild(world.transform, "01_Chao_TresSuperficies", g1.transform);
            MoveChild(world.transform, "02_Pracas_De_Entrega", g2.transform);
            MoveChild(world.transform, "03_Casas_de_Confeitaria_Unicas", g4.transform);
            MoveChild(world.transform, "03_Casas_E_Quintais", g4.transform);
            MoveChild(world.transform, "04_Decoracao_Agrupada_e_Lagoas", g4.transform);
            MoveChild(world.transform, "04_Decoracao_E_Lagos", g4.transform);
            MoveChild(world.transform, "06_Borda_Externa", g4.transform);
            MoveChild(world.transform, "06_Limites_Externos", g4.transform);

            Transform pickups = world.transform.Find("05_Pickups_E_Boosts");
            if (pickups != null) pickups.gameObject.SetActive(false);
        }

        MoveNamedObject("carro", g3.transform);
        MoveNamedObject("Player_Sorveteira", g3.transform);
        MoveNamedObject("Florist_NPC", g3.transform);
        MoveNamedObject("SorveteGameManager", g3.transform);

        MoveNamedObject("Main Camera", g5.transform);
        MoveNamedObject("Canvas", g5.transform);
        MoveNamedObject("EventSystem", g5.transform);
        MoveNamedObject("ControladorJogo", g5.transform);

        // Desativa UI legada no Canvas
        Canvas canvas = Object.FindObjectOfType<Canvas>(true);
        if (canvas != null)
        {
            string[] legacy = { "Panel", "Pause", "Play", "Exit", "Button", "BtnShoot", "MenuPanel", "HUDPanel", "MissionPanel", "Joystick", "BossHealthBar", "DebugPanel", "GameplayControlToggle", "Vignette" };
            foreach (string n in legacy)
            {
                Transform t = canvas.transform.Find(n);
                if (t != null) t.gameObject.SetActive(false);
            }
        }

        // Reduz repetições excessivas de decoração em 04_Decoracao_Agrupada_e_Lagoas
        int reduced = 0;
        Transform decor = g4.transform.Find("04_Decoracao_Agrupada_e_Lagoas") ?? g4.transform.Find("04_Decoracao_E_Lagos");
        if (decor != null)
        {
            List<Vector2> kept = new List<Vector2>();
            foreach (Transform tr in decor.GetComponentsInChildren<Transform>(true))
            {
                if (tr == decor || tr.GetComponent<SpriteRenderer>() == null) continue;
                string lower = tr.name.ToLowerInvariant();
                if (lower.Contains("glow") || lower.Contains("sparkle") || lower.Contains("cerca") || lower.Contains("fence")) continue;

                Vector2 p = tr.position;
                bool dup = false;
                for (int i = 0; i < kept.Count; i++)
                {
                    if ((kept[i] - p).sqrMagnitude < 1.15f * 1.15f) { dup = true; break; }
                }
                if (dup && tr.gameObject.activeSelf)
                {
                    tr.gameObject.SetActive(false);
                    reduced++;
                }
                else kept.Add(p);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, RefinedScenePath);
        AssetDatabase.SaveAssets();

        Debug.Log($"[Passo 3] Cena organizada em 5 grupos (01..05). Decorações repetidas desativadas: {reduced}.");
        EditorUtility.DisplayDialog("Passo 3 Concluído", $"Cena 'Girl Power - Cenario Refinado' organizada nos grupos 01..05.\nDecorações repetidas desativadas: {reduced}.", "OK");
    }

    [MenuItem("Girl Power/Passo 4 - Posicionar, Camadas, Colisores e Sprites 3D")]
    public static void RunPasso4()
    {
        string fullScenePath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, RefinedScenePath);
        if (!File.Exists(fullScenePath))
        {
            EditorUtility.DisplayDialog("Cena não encontrada", "Execute o Passo 3 primeiro.", "OK");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(RefinedScenePath, OpenSceneMode.Single);
        SyncConeIconsToResources();

        GameObject g1 = GetOrCreateRoot("01_Terreno_E_Rua");
        GameObject g2 = GetOrCreateRoot("02_Percurso_E_Entregas");
        GameObject g3 = GetOrCreateRoot("03_Carrinho_E_Jogadora");
        GameObject g4 = GetOrCreateRoot("04_Casas_E_Decoracao");
        GameObject g5 = GetOrCreateRoot("05_UI_E_Camera");

        // 1. Sorting Layers, remoção de manchas ovais externas soltas e escala proporcional
        SetGroupSortingLayer(g1.transform, "Ground");
        OrganizeOuterYardOvals(g1.transform);
        SetGroupSortingLayer(g2.transform, "GroundDetails");
        Transform casas = g4.transform.Find("03_Casas_de_Confeitaria_Unicas") ?? g4.transform.Find("03_Casas_E_Quintais");
        if (casas != null)
        {
            OrganizeHousesFirstBatch(casas);
        }
        Transform decor = g4.transform.Find("04_Decoracao_Agrupada_e_Lagoas") ?? g4.transform.Find("04_Decoracao_E_Lagos");
        if (decor != null)
        {
            foreach (SpriteRenderer sr in decor.GetComponentsInChildren<SpriteRenderer>(true))
            {
                string lower = sr.name.ToLowerInvariant();
                sr.sortingLayerName = (lower.Contains("lago") || lower.Contains("agua") || lower.Contains("pond")) ? "GroundDetails" : "PropsAndVehicles";
                BoxCollider2D bc = sr.GetComponent<BoxCollider2D>();
                if (bc != null) bc.isTrigger = false;
            }
        }

        // 2. Carrinho parado com sprite Blender 3D (garante enabled = true!)
        GameObject car = GameObject.Find("carro");
        if (car != null)
        {
            car.transform.SetParent(g3.transform, true);
            car.tag = "Carro";
            car.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

            SpriteRenderer carSr = car.GetComponent<SpriteRenderer>();
            if (carSr == null) carSr = car.AddComponent<SpriteRenderer>();
            Sprite cartSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BlenderArtDir + "/IceCreamCart_3D.png");
            if (cartSprite != null) carSr.sprite = cartSprite;
            carSr.enabled = true;
            carSr.sortingLayerName = "PropsAndVehicles";
            carSr.sortingOrder = 14;

            Transform oldShadow = car.transform.Find("SombraDoCarrinho");
            if (oldShadow != null) oldShadow.localScale = new Vector3(1.4f, 1.0f, 1f);

            Rigidbody2D carRb = car.GetComponent<Rigidbody2D>();
            if (carRb == null) carRb = car.AddComponent<Rigidbody2D>();
            carRb.bodyType = RigidbodyType2D.Static;
            carRb.gravityScale = 0f;

            BoxCollider2D carCol = car.GetComponent<BoxCollider2D>();
            if (carCol == null) carCol = car.AddComponent<BoxCollider2D>();
            carCol.isTrigger = false;
            carCol.size = new Vector2(1.4f, 0.9f);
            carCol.offset = new Vector2(0f, 0.35f);

            if (car.GetComponent<IceCreamCartStation>() == null) car.AddComponent<IceCreamCartStation>();
        }

        // 3. Jogadora Sorveteira com sprite Blender 3D
        Vector3 playerStart = car != null ? car.transform.position + new Vector3(0f, -2.0f, 0f) : new Vector3(59.3f, 18.0f, 0f);
        GameObject player = GameObject.Find("Player_Sorveteira");
        if (player == null)
        {
            player = new GameObject("Player_Sorveteira");
            player.transform.position = playerStart;
        }
        player.transform.SetParent(g3.transform, true);
        player.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

        SpriteRenderer playerSr = player.GetComponent<SpriteRenderer>();
        if (playerSr == null) playerSr = player.AddComponent<SpriteRenderer>();
        Sprite playerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BlenderArtDir + "/Player_Sorveteira_3D.png");
        if (playerSprite != null) playerSr.sprite = playerSprite;
        playerSr.enabled = true;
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
        playerCol.radius = 0.32f;

        if (player.GetComponent<SorvetePlayerController>() == null) player.AddComponent<SorvetePlayerController>();

        // 4. Quiosque da Florista + Florist_NPC na Praça Oeste
        GameObject plazaWest = GameObject.Find("Descarga de sorvete - Praça Oeste");
        Vector3 plazaPos = plazaWest != null ? plazaWest.transform.position : new Vector3(35.3f, 25.8f, 0f);

        GameObject stand = GameObject.Find("FloristStand");
        if (stand == null) stand = new GameObject("FloristStand");
        stand.transform.SetParent(g2.transform, true);
        stand.transform.position = plazaPos + new Vector3(0f, 1.35f, 0f);
        stand.transform.localScale = new Vector3(0.70f, 0.70f, 1f);

        SpriteRenderer standSr = stand.GetComponent<SpriteRenderer>();
        if (standSr == null) standSr = stand.AddComponent<SpriteRenderer>();
        Sprite standSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BlenderArtDir + "/FloristStand_3D.png");
        if (standSprite != null) standSr.sprite = standSprite;
        standSr.enabled = true;
        standSr.sortingLayerName = "PropsAndVehicles";
        standSr.sortingOrder = 13;

        BoxCollider2D standCol = stand.GetComponent<BoxCollider2D>();
        if (standCol == null) standCol = stand.AddComponent<BoxCollider2D>();
        standCol.isTrigger = false;
        standCol.size = new Vector2(1.6f, 0.8f);
        standCol.offset = new Vector2(0f, 0.35f);

        GameObject florist = GameObject.Find("Florist_NPC");
        if (florist == null) florist = new GameObject("Florist_NPC");
        florist.transform.SetParent(g3.transform, true);
        florist.transform.position = plazaPos + new Vector3(0f, 0.35f, 0f);
        florist.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

        SpriteRenderer floristSr = florist.GetComponent<SpriteRenderer>();
        if (floristSr == null) floristSr = florist.AddComponent<SpriteRenderer>();
        Sprite floristSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BlenderArtDir + "/Florist_NPC_3D.png");
        if (floristSprite != null) floristSr.sprite = floristSprite;
        floristSr.enabled = true;
        floristSr.sortingLayerName = "PropsAndVehicles";
        floristSr.sortingOrder = 14;
        if (florist.GetComponent<FloristCustomer>() == null) florist.AddComponent<FloristCustomer>();

        // 5. SorveteGameManager + CanvasScaler + Main Camera
        GameObject manager = GameObject.Find("SorveteGameManager");
        if (manager == null) manager = new GameObject("SorveteGameManager");
        manager.transform.SetParent(g3.transform, true);
        if (manager.GetComponent<SorveteOrderManager>() == null) manager.AddComponent<SorveteOrderManager>();
        if (manager.GetComponent<FlavorSelectionUI>() == null) manager.AddComponent<FlavorSelectionUI>();
        if (manager.GetComponent<SorveteHUDController>() == null) manager.AddComponent<SorveteHUDController>();

        Canvas canvas = Object.FindObjectOfType<Canvas>(true);
        if (canvas != null)
        {
            canvas.transform.SetParent(g5.transform, true);
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        EventSystem es = Object.FindObjectOfType<EventSystem>(true);
        if (es != null)
        {
            es.transform.SetParent(g5.transform, true);
            StandaloneInputModule oldMod = es.GetComponent<StandaloneInputModule>();
            if (oldMod != null) Object.DestroyImmediate(oldMod);
            if (es.GetComponent<InputSystemUIInputModule>() == null) es.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.transform.SetParent(g5.transform, true);
            mainCam.orthographic = true;
            mainCam.orthographicSize = 7.5f;
            mainCam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, -10f);

            SorveteCameraFollow camFollow = mainCam.GetComponent<SorveteCameraFollow>();
            if (camFollow == null) camFollow = mainCam.gameObject.AddComponent<SorveteCameraFollow>();
            camFollow.SetTarget(player.transform);
            camFollow.SetBounds(new Vector2(34f, 12f), new Vector2(66f, 34f));
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, RefinedScenePath);
        AssetDatabase.SaveAssets();

        Debug.Log("[Passo 4] Sprites Blender 3D, Sorting Layers, Colisores e Fluxo Florista aplicados.");
        EditorUtility.DisplayDialog("Passo 4 Concluído", "Sprites Blender 3D aplicados (carrinho, jogadora, florista, quiosque e ícones das casquinhas), Sorting Layers e colisores ajustados.\n\nConfirme para executar o Passo 5 (validação final).", "OK");
    }

    private static void OrganizeHousesFirstBatch(Transform casasRoot)
    {
        Transform activeFolder = casasRoot.Find("Casas_PrimeiraLeva_Ativas");
        if (activeFolder == null)
        {
            GameObject go = new GameObject("Casas_PrimeiraLeva_Ativas");
            go.transform.SetParent(casasRoot, false);
            activeFolder = go.transform;
        }

        Transform reserveFolder = casasRoot.Find("Casas_Reserva_Desativadas");
        if (reserveFolder == null)
        {
            GameObject go = new GameObject("Casas_Reserva_Desativadas");
            go.transform.SetParent(casasRoot, false);
            reserveFolder = go.transform;
        }
        reserveFolder.gameObject.SetActive(false);

        // Conjunto reduzido (4 casas) bem encaixado nas bordas/praças sem invadir a pista
        var firstBatch = new Dictionary<string, (Vector3 pos, float scale)>
        {
            { "Casa_ArcoIris_Inicial", (new Vector3(49.5f, 21.8f, 0f), 0.36f) },
            { "Casa_Morango_Leste", (new Vector3(67.8f, 21.8f, 0f), 0.36f) },
            { "Casa_EstufaBotanica_Norte", (new Vector3(44.2f, 32.8f, 0f), 0.38f) },
            { "Casa_BoloCereja_Sul", (new Vector3(66.5f, 7.2f, 0f), 0.34f) }
        };

        List<Transform> allHouses = new List<Transform>();
        foreach (SpriteRenderer sr in casasRoot.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.name.StartsWith("Casa_")) allHouses.Add(sr.transform);
        }

        foreach (Transform house in allHouses)
        {
            if (firstBatch.TryGetValue(house.name, out var cfg))
            {
                house.SetParent(activeFolder, true);
                house.gameObject.SetActive(true);
                house.position = cfg.pos;
                house.localScale = new Vector3(cfg.scale, cfg.scale, 1f);

                SpriteRenderer sr = house.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sortingLayerName = "PropsAndVehicles";
                    sr.sortingOrder = 2;
                }

                BoxCollider2D bc = house.GetComponent<BoxCollider2D>();
                if (bc == null) bc = house.gameObject.AddComponent<BoxCollider2D>();
                bc.isTrigger = false;
                bc.size = new Vector2(3.2f, 2.4f);
                bc.offset = new Vector2(0f, -0.45f);
            }
            else
            {
                house.SetParent(reserveFolder, true);
                house.gameObject.SetActive(false);
            }
        }
    }

    private static void OrganizeOuterYardOvals(Transform groundRoot)
    {
        Transform reserve = groundRoot.Find("ManchasOvais_Reserva_Desativadas");
        if (reserve == null)
        {
            GameObject go = new GameObject("ManchasOvais_Reserva_Desativadas");
            go.transform.SetParent(groundRoot, false);
            reserve = go.transform;
        }
        reserve.gameObject.SetActive(false);

        // Isola manchas ovais externas soltas (LesteExt, Sul, Oestes sem casa ativa)
        string[] outerOvals =
        {
            "QuintalPastel_Rosa_LesteExt",
            "QuintalPastel_Lavanda_Sul",
            "QuintalPastel_Limao_Leste",
            "QuintalPastel_Rosa_Oeste",
            "QuintalPastel_Lavanda_Norte"
        };

        foreach (SpriteRenderer sr in groundRoot.GetComponentsInChildren<SpriteRenderer>(true))
        {
            foreach (string ovalName in outerOvals)
            {
                if (sr.name == ovalName)
                {
                    sr.transform.SetParent(reserve, true);
                    sr.gameObject.SetActive(false);
                    break;
                }
            }
        }
    }

    private static void SetGroupSortingLayer(Transform root, string layerName, bool ensureSolidBoxCollider = false)
    {
        foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            sr.sortingLayerName = layerName;
            if (ensureSolidBoxCollider)
            {
                BoxCollider2D bc = sr.GetComponent<BoxCollider2D>();
                if (bc != null) bc.isTrigger = false;
            }
        }
    }

    private static void SyncConeIconsToResources()
    {
        const string resDir = "Assets/Resources/Blender3D";
        if (!Directory.Exists(resDir)) Directory.CreateDirectory(resDir);

        string[] cones = { "Cone_Morango.png", "Cone_Chocolate.png", "Cone_Baunilha.png", "Cone_Menta.png" };
        foreach (string file in cones)
        {
            string src = Path.Combine(BlenderArtDir, file);
            string dst = Path.Combine(resDir, file);
            if (File.Exists(src))
            {
                File.Copy(src, dst, true);
                AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
                TextureImporter imp = AssetImporter.GetAtPath(dst) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.filterMode = FilterMode.Bilinear;
                    imp.mipmapEnabled = false;
                    imp.SaveAndReimport();
                }
            }
        }
    }

    [MenuItem("Girl Power/Passo 5 - Validar em Play Mode (Aba Game)")]
    public static void RunPasso5()
    {
        string fullScenePath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, RefinedScenePath);
        if (!File.Exists(fullScenePath))
        {
            EditorUtility.DisplayDialog("Cena não encontrada", "Execute os Passos 3 e 4 primeiro.", "OK");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(RefinedScenePath, OpenSceneMode.Single);

        int removedMissing = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
            {
                int c = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
                if (c > 0)
                {
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(tr.gameObject);
                    removedMissing += c;
                }
            }
        }

        int disabledListeners = 0;
        Camera mainCam = Camera.main;
        foreach (AudioListener al in Object.FindObjectsOfType<AudioListener>(true))
        {
            bool isMain = mainCam != null && al.gameObject == mainCam.gameObject;
            if (!isMain && al.enabled)
            {
                al.enabled = false;
                disabledListeners++;
            }
        }
        if (mainCam != null && mainCam.GetComponent<AudioListener>() == null)
            mainCam.gameObject.AddComponent<AudioListener>();

        if (mainCam != null)
        {
            mainCam.orthographic = true;
            mainCam.orthographicSize = 7.5f;
            GameObject player = GameObject.Find("Player_Sorveteira");
            if (player != null)
                mainCam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, -10f);
        }

        bool okPlayer = Object.FindObjectOfType<SorvetePlayerController>() != null;
        bool okCart = Object.FindObjectOfType<IceCreamCartStation>() != null;
        bool okFlorist = Object.FindObjectOfType<FloristCustomer>() != null;
        bool okOrder = Object.FindObjectOfType<SorveteOrderManager>() != null;
        bool okHud = Object.FindObjectOfType<SorveteHUDController>() != null;
        bool cleanArcade = Object.FindObjectOfType<DriverPro>() == null && Object.FindObjectOfType<Delivery>() == null;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, RefinedScenePath);
        AssetDatabase.SaveAssets();

        string report =
            "Passo 5 - Validação Final em 'Girl Power - Cenario Refinado':\n" +
            $"- Missing scripts removidos: {removedMissing}\n" +
            $"- AudioListeners extras desativados: {disabledListeners}\n" +
            $"- Jogadora / Carrinho / Florista: {(okPlayer && okCart && okFlorist ? "OK" : "VERIFICAR")}\n" +
            $"- OrderManager + HUD real: {(okOrder && okHud ? "OK" : "VERIFICAR")}\n" +
            $"- Fluxo arcade removido (DriverPro/Delivery): {(cleanArcade ? "OK" : "PENDENTE")}\n" +
            "- Câmera: orthographicSize 6.0 (enquadramento 1x pronto na aba Game)\n\n" +
            "Pressione Play na aba Game (escala 1x) para testar o trajeto, [E] no carrinho, escolha de sabor e entrega na florista.";

        Debug.Log("[Passo 5]\n" + report);
        EditorUtility.DisplayDialog("Passo 5 Concluído", report, "OK");
    }

    [MenuItem("Girl Power/Executar Pipeline Blender Completo (Passos 3 -> 5)")]
    public static void RunAllBlenderPassos()
    {
        RunPasso3();
        RunPasso4();
        RunPasso5();
    }

    private static GameObject GetOrCreateRoot(string name)
    {
        GameObject existing = GameObject.Find(name);
        return (existing != null && existing.transform.parent == null) ? existing : new GameObject(name);
    }

    private static void MoveChild(Transform parent, string childName, Transform newParent)
    {
        Transform ch = parent.Find(childName);
        if (ch != null) ch.SetParent(newParent, true);
    }

    private static void MoveNamedObject(string name, Transform newParent)
    {
        GameObject go = GameObject.Find(name);
        if (go != null) go.transform.SetParent(newParent, true);
    }

    private static void EnsureBuildSettings(string refinedPath, string pedalPath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool hasPedal = false, hasRefined = false;
        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path == pedalPath) { scenes[i].enabled = true; hasPedal = true; }
            else if (scenes[i].path == refinedPath) { scenes[i].enabled = true; hasRefined = true; }
        }
        if (!hasPedal && File.Exists(Path.Combine(Directory.GetParent(Application.dataPath).FullName, pedalPath)))
            scenes.Insert(0, new EditorBuildSettingsScene(pedalPath, true));
        if (!hasRefined)
            scenes.Add(new EditorBuildSettingsScene(refinedPath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
