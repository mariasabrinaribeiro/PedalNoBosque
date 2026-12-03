using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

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
            MoveChild(world.transform, "03_Casas_E_Quintais", g4.transform);
            MoveChild(world.transform, "04_Decoracao_E_Lagos", g4.transform);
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

        // Reduz repetições excessivas de decoração em 04_Decoracao_E_Lagos
        int reduced = 0;
        Transform decor = g4.transform.Find("04_Decoracao_E_Lagos");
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
