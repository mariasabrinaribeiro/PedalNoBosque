using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Fase A: Organiza hierarquia, limpa agrupamentos repetitivos de árvores/cercas,
/// cria percurso/calçada legível, padroniza Sorting Layers/orders, colisores e corrige a tag do carro.
/// </summary>
public static class SorvetePhaseAOrganizer
{
    private const string TargetSceneName = "Girl power 1- Sorvete";

    [MenuItem("Sorvete/Fase A - Organizar Cena")]
    public static void RunPhaseA()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.name != TargetSceneName)
        {
            EditorUtility.DisplayDialog(
                "Cena incorreta",
                $"Abra a cena '{TargetSceneName}.unity' antes de executar a Fase A.\nCena atual: '{activeScene.name}'.",
                "OK");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Fase A - Organizar Cena Sorvete");

        int removedEmptyChildren = RemoveEmptyUnnamedChildren(activeScene);
        int removedDuplicates = DeduplicateProps(activeScene);

        GameObject groundGroup = GetOrCreateRootGroup("01_Ground_And_Sidewalk");
        GameObject housesGroup = GetOrCreateRootGroup("02_Props_Houses");
        GameObject natureGroup = GetOrCreateRootGroup("03_Props_Nature");
        GameObject fencesGroup = GetOrCreateRootGroup("04_Fences_And_Bounds");
        GameObject actorsGroup = GetOrCreateRootGroup("05_Gameplay_Actors");

        OrganizeHierarchy(activeScene, groundGroup, housesGroup, natureGroup, fencesGroup, actorsGroup);
        int clearedNearActors = ClearBlockingPropsAroundKeyPoints(natureGroup, fencesGroup);
        CreateOrUpdateReadableSidewalk(groundGroup);
        CreateOrUpdateSceneBounds(fencesGroup);

        ApplySortingLayersAndColliders(groundGroup, housesGroup, natureGroup, fencesGroup, actorsGroup);
        FixCarTag();

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(activeScene);

        string summary =
            $"Fase A aplicada em '{activeScene.name}':\n" +
            $"- Objetos vazios sem nome removidos: {removedEmptyChildren}\n" +
            $"- Árvores/cercas duplicadas sobrepostas removidas: {removedDuplicates}\n" +
            $"- Árvores/cercas removidas por bloquearem carro/descarga: {clearedNearActors}\n" +
            "- Hierarquia organizada em grupos 01..05\n" +
            "- Calçada/percurso legível criado em 01_Ground_And_Sidewalk\n" +
            "- Sorting Layers (Ground, GroundDetails, PropsAndVehicles) e colisores padronizados\n" +
            "- Tag de 'carro' corrigida de 'package' para 'Carro'\n\n" +
            "Salve a cena (Ctrl+S) após conferir na Scene/Game.";

        Debug.Log("[SorvetePhaseAOrganizer]\n" + summary);
        EditorUtility.DisplayDialog("Fase A Concluída", summary, "OK");
    }

    private static GameObject GetOrCreateRootGroup(string groupName)
    {
        GameObject existing = GameObject.Find(groupName);
        if (existing != null && existing.transform.parent == null)
            return existing;

        GameObject go = new GameObject(groupName);
        Undo.RegisterCreatedObjectUndo(go, "Create Group " + groupName);
        return go;
    }

    private static int RemoveEmptyUnnamedChildren(Scene scene)
    {
        int removed = 0;
        List<GameObject> toDestroy = new List<GameObject>();

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr == null || tr.gameObject == root) continue;
                GameObject go = tr.gameObject;
                if (go.name == "GameObject" && go.transform.childCount == 0 && go.GetComponents<Component>().Length == 1)
                {
                    toDestroy.Add(go);
                }
            }
        }

        foreach (GameObject go in toDestroy)
        {
            if (go != null)
            {
                Undo.DestroyObjectImmediate(go);
                removed++;
            }
        }
        return removed;
    }

    private static int DeduplicateProps(Scene scene)
    {
        int removed = 0;
        List<Transform> keptTrees = new List<Transform>();
        List<Transform> keptFences = new List<Transform>();
        List<GameObject> toDestroy = new List<GameObject>();

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr == null) continue;
                string lower = tr.name.ToLowerInvariant();

                if (lower.StartsWith("tree"))
                {
                    if (IsNearAny(tr.position, keptTrees, 0.45f))
                        toDestroy.Add(tr.gameObject);
                    else
                        keptTrees.Add(tr);
                }
                else if (lower.StartsWith("fence") || lower.Contains("cerca"))
                {
                    if (tr.GetComponent<SpriteRenderer>() != null && IsNearAny(tr.position, keptFences, 0.35f))
                        toDestroy.Add(tr.gameObject);
                    else if (tr.GetComponent<SpriteRenderer>() != null)
                        keptFences.Add(tr);
                }
            }
        }

        foreach (GameObject go in toDestroy)
        {
            if (go != null)
            {
                Undo.DestroyObjectImmediate(go);
                removed++;
            }
        }
        return removed;
    }

    private static bool IsNearAny(Vector3 pos, List<Transform> list, float threshold)
    {
        float sqr = threshold * threshold;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == null) continue;
            Vector2 diff = (Vector2)pos - (Vector2)list[i].position;
            if (diff.sqrMagnitude <= sqr) return true;
        }
        return false;
    }

    private static void OrganizeHierarchy(
        Scene scene,
        GameObject groundGroup,
        GameObject housesGroup,
        GameObject natureGroup,
        GameObject fencesGroup,
        GameObject actorsGroup)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        foreach (GameObject root in roots)
        {
            if (root == groundGroup || root == housesGroup || root == natureGroup || root == fencesGroup || root == actorsGroup)
                continue;

            string lower = root.name.ToLowerInvariant();

            if (lower == "evironment" || lower == "environment")
            {
                // Move children out of misspelled Evironment container
                List<Transform> children = new List<Transform>();
                for (int i = 0; i < root.transform.childCount; i++)
                    children.Add(root.transform.GetChild(i));

                foreach (Transform ch in children)
                {
                    string chLower = ch.name.ToLowerInvariant();
                    if (chLower == "carro")
                        Undo.SetTransformParent(ch, actorsGroup.transform, "Move carro");
                    else if (chLower == "casaa" || chLower.Contains("house"))
                        Undo.SetTransformParent(ch, housesGroup.transform, "Move house");
                    else
                        Undo.SetTransformParent(ch, groundGroup.transform, "Move ground prop");
                }
                continue;
            }

            if (lower.Contains("camera") || lower == "canvas" || lower == "eventsystem")
                continue;

            if (lower == "rua" || lower.Contains("pista") || lower.Contains("512dirt") || lower.Contains("512grass"))
            {
                Undo.SetTransformParent(root.transform, groundGroup.transform, "Move ground");
            }
            else if (lower.Contains("house") || lower == "casaa")
            {
                Undo.SetTransformParent(root.transform, housesGroup.transform, "Move house");
            }
            else if (lower.StartsWith("tree") || lower.Contains("arvore") || lower.StartsWith("bush") || lower.Contains("arbusto") || lower.Contains("pedra") || lower.StartsWith("rock") || lower.Contains("tronco"))
            {
                Undo.SetTransformParent(root.transform, natureGroup.transform, "Move nature");
            }
            else if (lower.StartsWith("fence") || lower.Contains("cerca"))
            {
                Undo.SetTransformParent(root.transform, fencesGroup.transform, "Move fence");
            }
            else if (lower == "carro" || lower.Contains("descarga") || lower.Contains("tapete") || lower.StartsWith("pickup") || lower.Contains("boost") || lower.Contains("sorvete") || lower.Contains("monstro") || lower.Contains("tentaculo"))
            {
                Undo.SetTransformParent(root.transform, actorsGroup.transform, "Move actor");
            }
        }
    }

    private static int ClearBlockingPropsAroundKeyPoints(GameObject natureGroup, GameObject fencesGroup)
    {
        List<Vector2> keyPoints = new List<Vector2>();
        GameObject car = GameObject.Find("carro");
        if (car != null) keyPoints.Add(car.transform.position);
        GameObject descarga = GameObject.Find("Descarga");
        if (descarga != null) keyPoints.Add(descarga.transform.position);
        GameObject tapete = GameObject.Find("tapeteee descarga");
        if (tapete != null) keyPoints.Add(tapete.transform.position);

        if (keyPoints.Count == 0) return 0;

        int removed = 0;
        List<GameObject> toDestroy = new List<GameObject>();
        float clearRadiusSqr = 2.0f * 2.0f;

        foreach (Transform tr in natureGroup.GetComponentsInChildren<Transform>(true))
        {
            if (tr == natureGroup.transform || tr.GetComponent<SpriteRenderer>() == null) continue;
            foreach (Vector2 kp in keyPoints)
            {
                if (((Vector2)tr.position - kp).sqrMagnitude < clearRadiusSqr)
                {
                    toDestroy.Add(tr.gameObject);
                    break;
                }
            }
        }

        foreach (Transform tr in fencesGroup.GetComponentsInChildren<Transform>(true))
        {
            if (tr == fencesGroup.transform || tr.GetComponent<SpriteRenderer>() == null) continue;
            foreach (Vector2 kp in keyPoints)
            {
                if (((Vector2)tr.position - kp).sqrMagnitude < clearRadiusSqr)
                {
                    toDestroy.Add(tr.gameObject);
                    break;
                }
            }
        }

        foreach (GameObject go in toDestroy)
        {
            if (go != null)
            {
                Undo.DestroyObjectImmediate(go);
                removed++;
            }
        }
        return removed;
    }

    private static void CreateOrUpdateReadableSidewalk(GameObject groundGroup)
    {
        Transform existing = groundGroup.transform.Find("Calcada_Percurso");
        if (existing != null)
            Undo.DestroyObjectImmediate(existing.gameObject);

        GameObject sidewalkRoot = new GameObject("Calcada_Percurso");
        Undo.RegisterCreatedObjectUndo(sidewalkRoot, "Create Calcada_Percurso");
        sidewalkRoot.transform.SetParent(groundGroup.transform, false);

        Sprite whiteSprite = CreateSolidSprite(new Color(1f, 1f, 1f, 1f));

        // Base da praça/calçada principal conectando a região das casas/descarga até o carrinho
        CreatePathStrip(sidewalkRoot.transform, "Praca_Florista", whiteSprite, new Vector3(44f, 29f, 0f), new Vector2(24f, 12f), new Color(0.96f, 0.89f, 0.80f, 0.92f), 2);
        CreatePathStrip(sidewalkRoot.transform, "Calcada_Acesso_Carrinho", whiteSprite, new Vector3(42f, 8f, 0f), new Vector2(8f, 34f), new Color(0.94f, 0.86f, 0.76f, 0.92f), 2);
        CreatePathStrip(sidewalkRoot.transform, "Guia_Borda_Praca", whiteSprite, new Vector3(44f, 29f, 0f), new Vector2(24.6f, 12.6f), new Color(0.78f, 0.62f, 0.56f, 0.65f), 1);
    }

    private static void CreatePathStrip(Transform parent, string name, Sprite sprite, Vector3 pos, Vector2 size, Color color, int order)
    {
        GameObject strip = new GameObject(name);
        strip.transform.SetParent(parent, false);
        strip.transform.position = pos;
        strip.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = strip.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingLayerName = "GroundDetails";
        sr.sortingOrder = order;
    }

    private static Sprite CreateSolidSprite(Color color)
    {
        const string dir = "Assets/Sprites";
        const string assetPath = dir + "/CalcadaSolid4x4.png";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (existing != null) return existing;

        if (!System.IO.Directory.Exists(dir))
            System.IO.Directory.CreateDirectory(dir);

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        tex.SetPixels(pixels);
        tex.Apply();

        System.IO.File.WriteAllBytes(assetPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 4f;
            importer.filterMode = FilterMode.Point;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static void CreateOrUpdateSceneBounds(GameObject fencesGroup)
    {
        Transform existing = fencesGroup.transform.Find("Bounds_LimitesCenario");
        if (existing != null)
            Undo.DestroyObjectImmediate(existing.gameObject);

        GameObject bounds = new GameObject("Bounds_LimitesCenario");
        Undo.RegisterCreatedObjectUndo(bounds, "Create Bounds_LimitesCenario");
        bounds.transform.SetParent(fencesGroup.transform, false);

        AddBoundWall(bounds.transform, "Wall_Top", new Vector2(45f, 52f), new Vector2(90f, 2f));
        AddBoundWall(bounds.transform, "Wall_Bottom", new Vector2(45f, -16f), new Vector2(90f, 2f));
        AddBoundWall(bounds.transform, "Wall_Left", new Vector2(4f, 18f), new Vector2(2f, 70f));
        AddBoundWall(bounds.transform, "Wall_Right", new Vector2(86f, 18f), new Vector2(2f, 70f));
    }

    private static void AddBoundWall(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        GameObject wall = new GameObject(name);
        wall.transform.SetParent(parent, false);
        wall.transform.position = pos;
        BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
        col.size = size;
        col.isTrigger = false;
    }

    private static void ApplySortingLayersAndColliders(
        GameObject groundGroup,
        GameObject housesGroup,
        GameObject natureGroup,
        GameObject fencesGroup,
        GameObject actorsGroup)
    {
        foreach (SpriteRenderer sr in groundGroup.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.transform.parent != null && sr.transform.parent.name == "Calcada_Percurso") continue;
            Undo.RecordObject(sr, "Set Ground Sorting");
            sr.sortingLayerName = "Ground";
            sr.sortingOrder = sr.name.ToLowerInvariant().Contains("rua") ? 1 : 0;
        }

        foreach (SpriteRenderer sr in housesGroup.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Undo.RecordObject(sr, "Set House Sorting");
            sr.sortingLayerName = "PropsAndVehicles";
            sr.sortingOrder = 0;
            EnsureSolidBoxCollider(sr.gameObject);
        }

        foreach (SpriteRenderer sr in fencesGroup.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Undo.RecordObject(sr, "Set Fence Sorting");
            sr.sortingLayerName = "PropsAndVehicles";
            sr.sortingOrder = 1;
            EnsureSolidBoxCollider(sr.gameObject);
        }

        foreach (SpriteRenderer sr in natureGroup.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Undo.RecordObject(sr, "Set Nature Sorting");
            sr.sortingLayerName = "PropsAndVehicles";
            string lower = sr.name.ToLowerInvariant();
            sr.sortingOrder = lower.StartsWith("tree") ? 2 : 1;

            if (lower.StartsWith("tree"))
            {
                // Mantém colisão apenas na base/tronco da árvore para não travar corredores
                CircleCollider2D cc = sr.GetComponent<CircleCollider2D>();
                BoxCollider2D bc = sr.GetComponent<BoxCollider2D>();
                if (bc != null) Undo.DestroyObjectImmediate(bc);
                if (cc == null) cc = Undo.AddComponent<CircleCollider2D>(sr.gameObject);
                cc.isTrigger = false;
                cc.radius = 0.28f;
                cc.offset = new Vector2(0f, -0.35f);
            }
        }

        foreach (SpriteRenderer sr in actorsGroup.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Undo.RecordObject(sr, "Set Actor Sorting");
            string lower = sr.name.ToLowerInvariant();
            if (lower.Contains("tapete"))
            {
                sr.sortingLayerName = "GroundDetails";
                sr.sortingOrder = 3;
                Collider2D col = sr.GetComponent<Collider2D>();
                if (col != null) col.isTrigger = true;
            }
            else if (lower == "carro" || lower == "carro1")
            {
                sr.sortingLayerName = "PropsAndVehicles";
                sr.sortingOrder = lower == "carro" ? 10 : 11;
            }
            else
            {
                sr.sortingLayerName = "PropsAndVehicles";
                sr.sortingOrder = 5;
            }
        }
    }

    private static void EnsureSolidBoxCollider(GameObject go)
    {
        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        if (col == null) col = Undo.AddComponent<BoxCollider2D>(go);
        col.isTrigger = false;
    }

    private static void FixCarTag()
    {
        GameObject car = GameObject.Find("carro");
        if (car != null && car.CompareTag("package"))
        {
            Undo.RecordObject(car, "Fix carro Tag");
            car.tag = "Carro";
        }
    }
}
