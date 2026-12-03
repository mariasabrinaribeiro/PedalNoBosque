using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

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

        // 3. Limpar objetos residuais/desativados herdados (ex: Carro1 desabilitado)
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
