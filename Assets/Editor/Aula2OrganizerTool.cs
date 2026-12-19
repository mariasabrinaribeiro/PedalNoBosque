using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Organizes the Hierarchy of the active scene (such as aula 2) into clean top-level folders
/// and ensures the player car, camera, Canvas, and road are properly placed.
/// </summary>
public static class Aula2OrganizerTool
{
    [MenuItem("Tools/Carrinho de Sorvete/Organizar Cena Atual (Aula 2)")]
    public static void OrganizeActiveScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return;

        Transform camGroup = GetOrCreateRootFolder(scene, "01_Camera_e_UI");
        Transform playerGroup = GetOrCreateRootFolder(scene, "02_Jogador");
        Transform roadGroup = GetOrCreateRootFolder(scene, "03_Pista_e_Ambiente");
        Transform housesGroup = GetOrCreateRootFolder(scene, "04_Casas_e_Cercas");
        Transform treesGroup = GetOrCreateRootFolder(scene, "05_Arvores_e_Decoracao");
        Transform gameplayGroup = GetOrCreateRootFolder(scene, "06_Gameplay_e_Coletaveis");

        // 1. Detach Canvas and Virtual Camera from Main Camera so they aren't nested inside it
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            List<Transform> camChildren = new List<Transform>();
            foreach (Transform child in mainCam.transform)
            {
                camChildren.Add(child);
            }

            foreach (Transform child in camChildren)
            {
                if (child.name == "Canvas")
                {
                    child.SetParent(camGroup, true);
                }
                else if (child.name == "Virtual Camera")
                {
                    Undo.DestroyObjectImmediate(child.gameObject);
                }
            }

            mainCam.transform.SetParent(camGroup, true);
            mainCam.orthographic = true;
            mainCam.orthographicSize = 5.5f;
            mainCam.backgroundColor = new Color(0.45f, 0.72f, 0.36f, 1f);

            var brain = mainCam.GetComponent("CinemachineBrain") as Component;
            if (brain != null) Undo.DestroyObjectImmediate(brain);
        }

        // 2. Move DriverPro (carro) out of ARVORE1 / RUA into 02_Jogador and remove black wheel squares
        DriverPro driver = Object.FindObjectOfType<DriverPro>(true);
        if (driver != null)
        {
            driver.transform.SetParent(playerGroup, true);
            driver.gameObject.SetActive(true);
            driver.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            SpriteRenderer carSr = driver.GetComponent<SpriteRenderer>();
            if (carSr != null)
            {
                carSr.enabled = true;
                carSr.sortingOrder = 10;
            }

            List<GameObject> wheelsToRemove = new List<GameObject>();
            foreach (Transform child in driver.transform)
            {
                if (child.name == "Square" || child.name == "roda 2" || child.name == "roda 3" || child.name == "roda 4")
                {
                    wheelsToRemove.Add(child.gameObject);
                }
            }
            foreach (GameObject wheel in wheelsToRemove)
            {
                Undo.DestroyObjectImmediate(wheel);
            }
        }

        // Remove inactive RUA objects anywhere in the scene
        foreach (GameObject go in Object.FindObjectsOfType<GameObject>(true))
        {
            if (go != null && go.scene == scene && go.name == "RUA" && !go.activeSelf)
            {
                Undo.DestroyObjectImmediate(go);
            }
        }

        // 3. Move loose root objects into their clean category folders
        GameObject[] roots = scene.GetRootGameObjects();
        int movedCount = 0;

        for (int i = 0; i < roots.Length; i++)
        {
            GameObject go = roots[i];
            if (go == null) continue;
            if (IsFolder(go.name)) continue;

            string lower = go.name.ToLowerInvariant();
            Transform targetFolder = null;

            if (lower == "canvas" || lower == "eventsystem" || lower.Contains("camera"))
            {
                targetFolder = camGroup;
            }
            else if (lower == "pista" || lower == "rua" || lower == "evironment" || lower == "environment")
            {
                targetFolder = roadGroup;
            }
            else if (lower.Contains("casa") || lower.Contains("house") || lower.Contains("cerca") || lower.Contains("fence"))
            {
                targetFolder = housesGroup;
            }
            else if (lower.Contains("tree") || lower.Contains("arvore") || lower.Contains("streetlight") || lower.Contains("stump"))
            {
                targetFolder = treesGroup;
            }
            else if (lower.Contains("pickup") || lower.Contains("delivery") || lower.Contains("slow") || lower.Contains("monster") || lower.Contains("enemy"))
            {
                targetFolder = gameplayGroup;
            }

            if (targetFolder != null && go.transform.parent != targetFolder)
            {
                go.transform.SetParent(targetFolder, true);
                movedCount++;
            }
        }

        // Order top-level folders nicely
        camGroup.SetSiblingIndex(0);
        playerGroup.SetSiblingIndex(1);
        roadGroup.SetSiblingIndex(2);
        housesGroup.SetSiblingIndex(3);
        treesGroup.SetSiblingIndex(4);
        gameplayGroup.SetSiblingIndex(5);

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"[Aula2Organizer] Cena '{scene.name}' organizada em 6 pastas ({movedCount} objetos raiz agrupados). Salve com Ctrl+S.");
    }

    [MenuItem("Tools/Carrinho de Sorvete/Passo 2: Ajustar Pista, Colisores e Coletáveis")]
    public static void ApplyStep2VisualAndColliders()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return;

        // 1. Compute CASAA bounds so pista centers cleanly on the neighborhood
        GameObject casaa = GameObject.Find("CASAA");
        Bounds houseBounds = new Bounds(new Vector3(51.2f, 22.1f, 0f), new Vector3(38f, 18f, 0f));
        if (casaa != null)
        {
            SpriteRenderer[] houseRenderers = casaa.GetComponentsInChildren<SpriteRenderer>();
            bool init = false;
            foreach (SpriteRenderer sr in houseRenderers)
            {
                if (sr == null || !sr.enabled || sr.sprite == null) continue;
                if (!init) { houseBounds = sr.bounds; init = true; }
                else houseBounds.Encapsulate(sr.bounds);
            }
        }

        // 2. Center and scale pista behind houses and above grass
        GameObject pista = GameObject.Find("pista");
        if (pista != null)
        {
            Undo.RecordObject(pista.transform, "Adjust Pista");
            pista.SetActive(true);
            pista.transform.position = new Vector3(houseBounds.center.x, houseBounds.center.y, 0.5f);
            pista.transform.localScale = new Vector3(8.5f, 8.5f, 1f);
            SpriteRenderer pistaSr = pista.GetComponent<SpriteRenderer>();
            if (pistaSr != null)
            {
                Undo.RecordObject(pistaSr, "Adjust Pista Sorting");
                pistaSr.enabled = true;
                pistaSr.sortingOrder = -50;
            }
        }

        // 3. Tighten oversized BoxCollider2D on houses (5.12x5.12 PNGs have transparent margins)
        int colliderFixes = 0;
        foreach (BoxCollider2D col in Object.FindObjectsOfType<BoxCollider2D>(true))
        {
            if (col == null || col.gameObject.scene != scene) continue;
            string lower = col.gameObject.name.ToLowerInvariant();
            if (lower.Contains("house") || lower.Contains("casa"))
            {
                if (col.size.x > 4.2f || col.size.y > 4.2f)
                {
                    Undo.RecordObject(col, "Tighten House Collider");
                    col.size = new Vector2(Mathf.Min(col.size.x, 3.6f), Mathf.Min(col.size.y, 3.6f));
                    colliderFixes++;
                }
            }
        }

        // 4. Ensure pickup items render above the road and use trigger colliders
        int pickupFixes = 0;
        foreach (GameObject go in Object.FindObjectsOfType<GameObject>(true))
        {
            if (go == null || go.scene != scene) continue;
            if (go.CompareTag("package") || go.name.ToLowerInvariant().Contains("pickup"))
            {
                SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sortingOrder < 5)
                {
                    Undo.RecordObject(sr, "Boost Pickup Sorting");
                    sr.sortingOrder = 5;
                    pickupFixes++;
                }
                Collider2D col = go.GetComponent<Collider2D>();
                if (col != null && !col.isTrigger)
                {
                    Undo.RecordObject(col, "Set Pickup Trigger");
                    col.isTrigger = true;
                }
            }
        }

        // 5. Tighten DriverPro collider for smooth steering between fences
        DriverPro driver = Object.FindObjectOfType<DriverPro>(true);
        if (driver != null)
        {
            BoxCollider2D carCol = driver.GetComponent<BoxCollider2D>();
            if (carCol != null)
            {
                Undo.RecordObject(carCol, "Tighten Car Collider");
                carCol.size = new Vector2(1.5f, 2.1f);
                carCol.offset = Vector2.zero;
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"[Passo 2] Pista ajustada, {colliderFixes} colisores de casas refinados e {pickupFixes} coletáveis destacados. Salve com Ctrl+S.");
    }

    [MenuItem("Tools/Carrinho de Sorvete/Corrigir e Reimportar Cena Aula 2 (Completo)")]
    public static void FixAndRefreshComplete()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        OrganizeActiveScene();
        ApplyStep2VisualAndColliders();

        Scene scene = SceneManager.GetActiveScene();
        int zFixed = 0;
        foreach (SpriteRenderer sr in Object.FindObjectsOfType<SpriteRenderer>(true))
        {
            if (sr == null || sr.gameObject.scene != scene) continue;
            if (sr.gameObject.name == "pista" || sr.gameObject.name == "NeighborhoodGrassBackdrop") continue;

            if (Mathf.Abs(sr.transform.position.z) > 0.01f)
            {
                Undo.RecordObject(sr.transform, "Normalize Sprite Z");
                Vector3 p = sr.transform.position;
                sr.transform.position = new Vector3(p.x, p.y, 0f);
                zFixed++;
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Aula2Completo] Assets reimportados, cena organizada e {zFixed} sprites normalizados em Z=0. Cena salva!");
    }

    private static Transform GetOrCreateRootFolder(Scene scene, string folderName)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == folderName) return roots[i].transform;
        }

        GameObject folder = new GameObject(folderName);
        SceneManager.MoveGameObjectToScene(folder, scene);
        return folder.transform;
    }

    private static bool IsFolder(string name)
    {
        return name == "01_Camera_e_UI"
            || name == "02_Jogador"
            || name == "03_Pista_e_Ambiente"
            || name == "04_Casas_e_Cercas"
            || name == "05_Arvores_e_Decoracao"
            || name == "06_Gameplay_e_Coletaveis";
    }
}
