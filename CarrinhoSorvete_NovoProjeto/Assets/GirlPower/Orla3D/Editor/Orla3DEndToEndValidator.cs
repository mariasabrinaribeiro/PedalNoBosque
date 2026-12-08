using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Validador automatizado ponta a ponta para a cena "Girl Power - Orla 3D (Animal Crossing)".
/// Verifica integridade da cena (missing scripts, AudioListeners, parâmetros serializados)
/// e exercita o fluxo Menu -> Jogo -> Pausa -> Vitória -> Reinício -> Derrota -> Menu.
/// </summary>
public static class Orla3DEndToEndValidator
{
    private const string ScenePath = "Assets/Scenes/Girl Power - Orla 3D (Animal Crossing).unity";

    [MenuItem("Girl Power/Validar Fluxo Ponta a Ponta (Orla 3D)")]
    public static void RunEditorValidation()
    {
        RunValidationInternal(exitWhenDone: false);
    }

    public static void RunBatchValidation()
    {
        RunValidationInternal(exitWhenDone: true);
    }

    private static void RunValidationInternal(bool exitWhenDone)
    {
        try
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                throw new Exception("Falha ao abrir a cena: " + ScenePath);

            // 1. Missing Scripts
            int missingScripts = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
                {
                    missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
                }
            }
            if (missingScripts > 0)
                throw new Exception($"Encontrados {missingScripts} Missing Scripts na cena.");

            // 2. AudioListeners ativos
            int activeListeners = 0;
            foreach (AudioListener al in UnityEngine.Object.FindObjectsOfType<AudioListener>(true))
            {
                if (al.enabled && al.gameObject.activeInHierarchy) activeListeners++;
            }
            if (activeListeners != 1)
                throw new Exception($"Esperado exatamente 1 AudioListener ativo na cena, encontrado: {activeListeners}.");

            // 3. Parâmetros serializados de câmera e raio curto em FirstDelivery
            GirlPowerOrla3DFirstDelivery story = UnityEngine.Object.FindObjectOfType<GirlPowerOrla3DFirstDelivery>();
            if (story == null)
                throw new Exception("GirlPowerOrla3DFirstDelivery não encontrado na cena.");
            if (story.interactionRadius > 2.1f)
                throw new Exception($"interactionRadius serializado ainda alto: {story.interactionRadius} (esperado <= 2.1).");
            if (story.cameraPitch < 35.0f || story.cameraPitch > 42.5f)
                throw new Exception($"cameraPitch fora da faixa 35-42.5: {story.cameraPitch}.");

            // 4. Fluxo de estados em GirlPowerOrla3DGameFlow
            GirlPowerOrla3DGameFlow flow = UnityEngine.Object.FindObjectOfType<GirlPowerOrla3DGameFlow>();
            if (flow == null)
                throw new Exception("GirlPowerOrla3DGameFlow não encontrado na cena.");

            flow.EnterTitleMenu();
            Assert(flow.CurrentState == GirlPowerOrla3DGameFlow.GameState.TitleMenu, "Estado inicial deve ser TitleMenu.");
            Assert(Mathf.Approximately(Time.timeScale, 1f), "Time.timeScale deve ser 1 no TitleMenu.");

            flow.StartChapter(1);
            Assert(flow.CurrentState == GirlPowerOrla3DGameFlow.GameState.Playing, "StartChapter(1) deve ir para Playing.");
            Assert(Mathf.Approximately(Time.timeScale, 1f), "Time.timeScale deve ser 1 em Playing.");

            flow.TogglePause();
            Assert(flow.CurrentState == GirlPowerOrla3DGameFlow.GameState.Paused, "TogglePause() deve ir para Paused.");
            Assert(Mathf.Approximately(Time.timeScale, 0f), "Time.timeScale deve ser 0 em Paused.");

            flow.ResumeGame();
            Assert(flow.CurrentState == GirlPowerOrla3DGameFlow.GameState.Playing, "ResumeGame() deve voltar para Playing.");
            Assert(Mathf.Approximately(Time.timeScale, 1f), "Time.timeScale deve voltar a 1 após ResumeGame().");

            flow.TriggerChapterVictory(1, "A Encomenda da Florista", 3, 15);
            Assert(flow.CurrentState == GirlPowerOrla3DGameFlow.GameState.ChapterVictory, "TriggerChapterVictory deve ir para ChapterVictory.");

            flow.RestartChapter(1);
            Assert(flow.CurrentState == GirlPowerOrla3DGameFlow.GameState.Playing, "RestartChapter(1) após vitória deve ir para Playing.");
            Assert(Mathf.Approximately(Time.timeScale, 1f), "Time.timeScale deve ser 1 após RestartChapter.");

            flow.TriggerGameOver("Tempo esgotado no teste ponta a ponta.");
            Assert(flow.CurrentState == GirlPowerOrla3DGameFlow.GameState.GameOver, "TriggerGameOver deve ir para GameOver.");
            Assert(Mathf.Approximately(Time.timeScale, 0f), "Time.timeScale deve ser 0 em GameOver.");

            flow.RestartChapter(1);
            Assert(flow.CurrentState == GirlPowerOrla3DGameFlow.GameState.Playing, "RestartChapter(1) após GameOver deve ir para Playing.");
            Assert(Mathf.Approximately(Time.timeScale, 1f), "Time.timeScale deve ser 1 após Retry.");

            flow.EnterTitleMenu();
            Assert(flow.CurrentState == GirlPowerOrla3DGameFlow.GameState.TitleMenu, "Retorno ao TitleMenu falhou.");
            Assert(Mathf.Approximately(Time.timeScale, 1f), "Time.timeScale deve ser 1 ao retornar ao Menu.");

            Debug.Log("[Orla3DEndToEndValidator] PASSOU: 0 missing scripts, 1 AudioListener, raio=" + story.interactionRadius + ", pitch=" + story.cameraPitch + ", fluxo ponta a ponta OK.");
            if (exitWhenDone) EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogError("[Orla3DEndToEndValidator] FALHOU: " + ex);
            if (exitWhenDone) EditorApplication.Exit(1);
        }
    }

    private static void Assert(bool cond, string message)
    {
        if (!cond) throw new Exception(message);
    }
}
