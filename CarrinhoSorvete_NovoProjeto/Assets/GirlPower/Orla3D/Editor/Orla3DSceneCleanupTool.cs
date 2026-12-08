using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ferramenta modular de limpeza e auditoria para a cena aberta da Orla (Girl Power / Orla 3D),
/// com suporte completo a Undo, sem reconstruir a cena nem alterar os personagens principais.
/// </summary>
public static class Orla3DSceneCleanupTool
{
    private const string ExpectedSceneFragment = "Orla 3D";

    [MenuItem("Girl Power/Orla 3D/Limpeza/Limpar Cercas, Placas e Duplicações (Com Undo)", false, 25)]
    public static void CleanFencesSignsAndDuplicates()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.name.Contains(ExpectedSceneFragment))
        {
            EditorUtility.DisplayDialog(
                "Limpeza Orla 3D",
                "Abra a cena da Orla (Girl Power - Orla 3D) antes de executar esta limpeza.",
                "OK");
            return;
        }

        Undo.SetCurrentGroupName("Orla 3D: Limpeza de Cercas, Placas e Duplicações");
        int undoGroup = Undo.GetCurrentGroup();

        int fencesHidden = 0;
        int signsHidden = 0;
        int duplicatesHidden = 0;
        int groundedCount = 0;
        int renderersRestored = 0;

        Transform[] allTransforms = Object.FindObjectsOfType<Transform>(true);
        var seenDogPets = new List<Transform>();

        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform tr = allTransforms[i];
            if (tr == null) continue;
            GameObject go = tr.gameObject;
            if (go.scene != scene) continue;

            string n = go.name;
            string low = n.ToLowerInvariant();

            // 0. Disable Detective / Investigation system & actors in the Orla scene
            GirlPowerOrla3DThiefDetective detComp = go.GetComponent<GirlPowerOrla3DThiefDetective>();
            if (detComp != null)
            {
                Undo.RecordObject(detComp, "Desativar modo investigação");
                detComp.allowDetectiveInOrla = false;
                detComp.enableThiefRaids = false;
                if (go.activeSelf)
                {
                    Undo.RecordObject(go, "Desativar sistema de investigação");
                    go.SetActive(false);
                }
                continue;
            }
            if (n == "Ladrao de Rua - Baia"
                || n == "Policial Costeiro"
                || n == "Viatura Policia Costeira"
                || n.StartsWith("Protagonista_Anel_")
                || n.StartsWith("Mancha")
                || n.StartsWith("Poca")
                || n.StartsWith("BlueOval")
                || n.StartsWith("Sombra_Nuvem_Movel")
                || n.StartsWith("PinturaRua_")
                || n.StartsWith("Folha_Brisa_")
                || n == "Pote Agua - Entrada Horta"
                || n == "Pote Agua - Cafe das Fadas"
                || n == "Pote Agua - Florista Luna"
                || n == "Pet_Princesa_Gato")
            {
                if (go.activeSelf)
                {
                    Undo.RecordObject(go, "Ocultar marcador/mancha/item repetido");
                    go.SetActive(false);
                    duplicatesHidden++;
                }
                continue;
            }

            // Never touch the female protagonist
            if (low.Contains("protagonista") || low.Contains("char_protagonist"))
                continue;

            // 1. Artificial fences & green foreground bushes blocking crossings or camera sightlines
            if (n.StartsWith("Cerca_Horta_") || n.StartsWith("Cerca_Sul_") || n.StartsWith("Arbusto_Sul_"))
            {
                if (go.activeSelf)
                {
                    Undo.RecordObject(go, "Desativar cerca/arbusto bloqueante");
                    go.SetActive(false);
                    fencesHidden++;
                }
                continue;
            }

            // 2. Redundant directional signs & artificial ground markers
            bool isRedundantSign = n.StartsWith("Placa_Praia_")
                || n == "Placas_Sinalizacao_Praia"
                || n == "Placa da Bifurcacao"
                || n == "Placa Feira"
                || n == "Placa Orla"
                || n == "Placa Horta e Pomar Frente"
                || low.StartsWith("marcador_chao")
                || low.StartsWith("ground_disc");

            if (!isRedundantSign)
            {
                TMP_Text tmp = go.GetComponent<TMP_Text>();
                if (tmp != null && !string.IsNullOrEmpty(tmp.text))
                {
                    string txt = tmp.text.Trim();
                    if (txt == "LUNA →" || txt == "FEIRA →" || txt == "ORLA →" || txt == "PRAIA ↓" || txt == "PÍER →")
                        isRedundantSign = true;
                    else if (!tmp.enableAutoSizing || tmp.overflowMode != TextOverflowModes.Overflow)
                    {
                        Undo.RecordObject(tmp, "Corrigir truncamento de placa");
                        tmp.enableAutoSizing = true;
                        tmp.fontSizeMax = Mathf.Max(tmp.fontSize, 0.5f);
                        tmp.fontSizeMin = Mathf.Max(0.4f, tmp.fontSize * 0.55f);
                        tmp.overflowMode = TextOverflowModes.Overflow;
                    }
                }
            }

            if (isRedundantSign && go.activeSelf)
            {
                Undo.RecordObject(go, "Ocultar placa redundante");
                go.SetActive(false);
                signsHidden++;
                continue;
            }

            // 3. Duplicate nearby dogs (preserve primary "Cachorro Pipoca" & PlayerCustomizer's active pet)
            if (n.StartsWith("Pet_") && n.EndsWith("_Cachorro"))
            {
                if (go.activeSelf)
                {
                    Undo.RecordObject(go, "Ocultar cão duplicado");
                    go.SetActive(false);
                    duplicatesHidden++;
                }
                continue;
            }
            if (low.Contains("petdog") && n != "Cachorro Pipoca")
            {
                seenDogPets.Add(tr);
            }

            // 4. Visibility & grounding check for stalls, benches, merchants, and fairies
            bool isShopOrBench = n.StartsWith("Barraca - ")
                || n.StartsWith("Quiosque")
                || n.StartsWith("Banca ")
                || n.StartsWith("Restaurante ")
                || n.StartsWith("Banco da Orla");
            bool isMerchantOrFairy = n.StartsWith("Comerciante_")
                || n.StartsWith("Amiga ")
                || n.StartsWith("Fada Garconete");

            if (isShopOrBench || isMerchantOrFairy)
            {
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r != null && !r.enabled)
                    {
                        Undo.RecordObject(r, "Restaurar visibilidade do renderer");
                        r.enabled = true;
                        renderersRestored++;
                    }
                }

                // Ground static stalls, benches, and merchants (fairies hover intentionally)
                if (!n.StartsWith("Fada Garconete"))
                {
                    if (n.StartsWith("Comerciante_") && tr.position.z < -17.0f)
                    {
                        Undo.RecordObject(tr, "Mover comerciante para frente da barraca");
                        tr.position = new Vector3(tr.position.x, tr.position.y, -15.68f);
                        tr.rotation = Quaternion.Euler(0f, 0f, 0f);
                    }
                    if (TrySnapToGround(tr))
                        groundedCount++;
                }
            }
        }

        // Disable duplicate stray PetDog objects if more than one exists beyond Cachorro Pipoca
        for (int i = 0; i < seenDogPets.Count; i++)
        {
            GameObject dupGo = seenDogPets[i].gameObject;
            if (dupGo.activeSelf)
            {
                Undo.RecordObject(dupGo, "Ocultar cão duplicado");
                dupGo.SetActive(false);
                duplicatesHidden++;
            }
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);

        string summary =
            $"Limpeza concluída na cena '{scene.name}' (com suporte a Undo):\n\n" +
            $"• Cercas artificiais desativadas: {fencesHidden}\n" +
            $"• Placas/marcadores redundantes ocultados: {signsHidden}\n" +
            $"• Cães/entidades duplicadas ocultadas: {duplicatesHidden}\n" +
            $"• Renderers restaurados para visibilidade: {renderersRestored}\n" +
            $"• Barracas/bancos/comerciantes assentados ao solo: {groundedCount}";

        Debug.Log("[Orla3D Cleanup] " + summary.Replace("\n", " "));
        EditorUtility.DisplayDialog("Limpeza Orla 3D", summary, "OK");
    }

    private static bool TrySnapToGround(Transform tr)
    {
        Vector3 origin = tr.position + Vector3.up * 2.5f;
        RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 6.0f);
        float bestY = float.NegativeInfinity;
        bool found = false;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null || col.isTrigger) continue;
            if (col.transform == tr || col.transform.IsChildOf(tr)) continue;
            if (hits[i].point.y > bestY)
            {
                bestY = hits[i].point.y;
                found = true;
            }
        }

        if (!found) return false;
        if (Mathf.Abs(tr.position.y - bestY) < 0.015f) return false;

        Undo.RecordObject(tr, "Assentar objeto ao solo");
        tr.position = new Vector3(tr.position.x, bestY, tr.position.z);
        return true;
    }
}
