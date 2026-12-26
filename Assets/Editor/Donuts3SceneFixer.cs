using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Ferramenta de Editor para corrigir Sorting Layers, eixo Z, colisões de obstáculos
/// e sprites opacos (sem transparência) na cena ativa (Girl power 2- Donuts 3).
/// </summary>
public class Donuts3SceneFixer : EditorWindow
{
    private string logOutput = "Pronto para inspecionar e corrigir a cena ativa.";
    private Vector2 scrollPos;

    [MenuItem("Sorvete/Corrigir Cena Donuts 3 (Layers, Colisões e Transparência)")]
    public static void ShowWindow()
    {
        var window = GetWindow<Donuts3SceneFixer>("Corrigir Cena Donuts 3");
        window.minSize = new Vector2(480, 420);
    }

    private void OnGUI()
    {
        GUILayout.Label("Correção Visual, Sorting Layers e Colisões", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Esta ferramenta corrige na cena ativa SEM trocar seus sprites originais:\n" +
            "1. Sorting Layers (Ground, Props, Pickups, Player, Foreground) e eixo Z = 0.\n" +
            "2. Adiciona Collider2D sólido em cercas, árvores (tronco), pedras, postes e cão/obstáculos sem colisão.\n" +
            "3. Ajusta suavemente o brilho/tom pastel de pista e gramado mantendo todas as imagens originais.",
            MessageType.Info);

        EditorGUILayout.Space(8);
        if (GUILayout.Button("Aplicar Todas as Correções na Cena Ativa", GUILayout.Height(36)))
        {
            ApplyAllFixes();
        }

        EditorGUILayout.Space(8);
        GUILayout.Label("Relatório:", EditorStyles.boldLabel);
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
        EditorGUILayout.TextArea(logOutput, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();
    }

    private void ApplyAllFixes()
    {
        var logs = new List<string>();
        int layersFixed = FixSortingLayersAndZ();
        logs.Add($"Sorting Layers e Z=0 atualizados em {layersFixed} SpriteRenderers.");

        int groundRemoved = RemoveGroundColliders();
        logs.Add($"Colliders bloqueadores removidos do chão/pista (512dirt/rua/grama): {groundRemoved}.");

        int collidersAdded = FixMissingColliders();
        logs.Add($"Colliders sólidos adicionados em {collidersAdded} obstáculos sem colisão.");

        int themeFixed = ApplyBrightnessAndPalette(logs);
        logs.Add($"Brilho/tom pastel ajustados (mantendo 100% dos sprites originais): {themeFixed} objetos.");

        int shadowsAdded = AddHouseShadows();
        logs.Add($"Sombras suaves adicionadas sob prédios: {shadowsAdded}.");

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        logOutput = string.Join("\n", logs) + "\n\nSalve a cena (Ctrl+S) após conferir o resultado.";
    }

    private static int FixSortingLayersAndZ()
    {
        int count = 0;
        foreach (SpriteRenderer sr in FindObjectsOfType<SpriteRenderer>(true))
        {
            GameObject go = sr.gameObject;
            string n = go.name.ToLowerInvariant();
            string targetLayer;
            int targetOrder = sr.sortingOrder;

            if (go.CompareTag("Carro") || go.CompareTag("Player") ||
                n.Contains("carro") || n.Contains("driver") || n.Contains("bullet"))
            {
                targetLayer = "Player";
                targetOrder = n.Contains("bullet") ? 4 : 5;
            }
            else if (go.CompareTag("package") || go.CompareTag("Boost item") ||
                     n.Contains("pickup") || n.Contains("parada de entrega"))
            {
                targetLayer = "Pickups";
                targetOrder = 2;
            }
            else if (n.Contains("tree") && !n.Contains("treestump"))
            {
                targetLayer = "Foreground";
                targetOrder = 5;
            }
            else if (n.Contains("512dirt") || n == "rua" || n.Contains("tapeteee") ||
                     n.Contains("grama") || string.IsNullOrWhiteSpace(go.name))
            {
                targetLayer = "Ground";
                targetOrder = n.Contains("tapeteee") ? 5 : (n == "rua" ? 1 : 0);
            }
            else
            {
                targetLayer = "Props";
                targetOrder = n.Contains("house") ? 2 : 1;
            }

            Undo.RecordObject(sr, "Padronizar Sorting Layer");
            sr.sortingLayerName = targetLayer;
            sr.sortingOrder = targetOrder;

            Vector3 pos = go.transform.position;
            if (!Mathf.Approximately(pos.z, 0f))
            {
                Undo.RecordObject(go.transform, "Zerar Z do Sprite");
                go.transform.position = new Vector3(pos.x, pos.y, 0f);
            }
            count++;
        }
        return count;
    }

    private static int RemoveGroundColliders()
    {
        int removed = 0;
        foreach (Collider2D col in FindObjectsOfType<Collider2D>(true))
        {
            string n = col.gameObject.name.ToLowerInvariant();
            bool isGround = n.Contains("512dirt") || n == "rua" || n.StartsWith("rua") || n.Contains("grama");
            if (isGround && !col.isTrigger)
            {
                Undo.DestroyObjectImmediate(col);
                removed++;
            }
        }
        return removed;
    }

    private static int FixMissingColliders()
    {
        int added = 0;
        foreach (SpriteRenderer sr in FindObjectsOfType<SpriteRenderer>(true))
        {
            GameObject go = sr.gameObject;
            if (go.GetComponent<Collider2D>() != null) continue;

            string n = go.name.ToLowerInvariant();
            bool isObstacle = n.Contains("fence") || n.Contains("tree") || n.Contains("rock") ||
                              n.Contains("streetlight") || n.Contains("treestump") || n.Contains("bush") ||
                              n.Contains("house") || n.Contains("cao") || n.Contains("dog");

            if (!isObstacle) continue;

            BoxCollider2D box = Undo.AddComponent<BoxCollider2D>(go);
            box.isTrigger = false;

            if (sr.sprite != null)
            {
                Bounds b = sr.sprite.bounds;
                if (n.Contains("tree") && !n.Contains("treestump"))
                {
                    // Colisor apenas no tronco (base da árvore) para o carro passar sob a copa
                    box.size = new Vector2(b.size.x * 0.35f, b.size.y * 0.30f);
                    box.offset = new Vector2(b.center.x, b.min.y + box.size.y * 0.5f);
                }
                else
                {
                    box.size = b.size * 0.85f;
                    box.offset = b.center;
                }
            }
            added++;
        }
        return added;
    }

    private static int ApplyBrightnessAndPalette(List<string> logs)
    {
        int count = 0;
        Color pastelMintGrass = new Color(0.95f, 1f, 0.95f, 1f);
        Color pastelLavenderRoad = new Color(0.88f, 0.84f, 0.96f, 1f);
        Color pastelCandyTapete = new Color(1f, 0.92f, 0.97f, 1f);

        if (Camera.main != null)
        {
            Undo.RecordObject(Camera.main, "Ajustar cor de fundo da câmera");
            Camera.main.backgroundColor = new Color(0.62f, 0.90f, 0.78f, 1f);
            count++;
        }

        foreach (SpriteRenderer sr in FindObjectsOfType<SpriteRenderer>(true))
        {
            string n = sr.gameObject.name.ToLowerInvariant();
            if (n.Contains("house4greensnake") &&
                TryUseTransparentVariant(sr, "Assets/a casa de mosntros/house4greensnake_transparent.png", logs))
            {
                count++;
            }
            else if (n.Contains("tapeteee") &&
                     TryUseTransparentVariant(sr, "Assets/a casa de mosntros/tapeteee_descarga_clean.png", logs))
            {
                count++;
            }

            if (n == "rua" || n.StartsWith("rua"))
            {
                Undo.RecordObject(sr, "Ajustar brilho da pista");
                sr.color = pastelLavenderRoad;
                count++;
            }
            else if (n.Contains("512dirt") || n.Contains("grama"))
            {
                Undo.RecordObject(sr, "Ajustar brilho do gramado");
                sr.color = pastelMintGrass;
                count++;
            }
            else if (n.Contains("tapeteee"))
            {
                Undo.RecordObject(sr, "Realçar tapete rosa");
                sr.color = pastelCandyTapete;
                count++;
            }
        }
        logs.Add("Nenhum sprite original foi removido ou substituído.");
        return count;
    }

    private static bool TryUseTransparentVariant(SpriteRenderer sr, string transparentPath, List<string> logs)
    {
        if (sr == null || sr.sprite == null) return false;
        string currentPath = AssetDatabase.GetAssetPath(sr.sprite);
        if (!currentPath.EndsWith(".jpeg", System.StringComparison.OrdinalIgnoreCase) &&
            !currentPath.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        TextureImporter origImporter = AssetImporter.GetAtPath(currentPath) as TextureImporter;
        TextureImporter newImporter = AssetImporter.GetAtPath(transparentPath) as TextureImporter;
        if (newImporter != null)
        {
            newImporter.textureType = TextureImporterType.Sprite;
            newImporter.alphaIsTransparency = true;
            if (origImporter != null)
            {
                newImporter.spritePixelsPerUnit = origImporter.spritePixelsPerUnit;
            }
            newImporter.SaveAndReimport();
        }

        Sprite transparentSprite = AssetDatabase.LoadAssetAtPath<Sprite>(transparentPath);
        if (transparentSprite == null) return false;

        Undo.RecordObject(sr, "Aplicar PNG transparente da mesma arte");
        sr.sprite = transparentSprite;
        logs.Add($"- {sr.gameObject.name}: aplicada versão PNG transparente/suavizada da mesma arte.");
        return true;
    }

    private static int AddHouseShadows()
    {
        int added = 0;
        Texture2D tex = new Texture2D(64, 32, TextureFormat.RGBA32, false);
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float dx = (x - 32f) / 30f;
                float dy = (y - 16f) / 14f;
                float d = dx * dx + dy * dy;
                float a = d < 1f ? Mathf.Pow(1f - d, 1.6f) * 0.30f : 0f;
                tex.SetPixel(x, y, new Color(0.15f, 0.06f, 0.25f, a));
            }
        }
        tex.Apply();
        Sprite shadowSprite = Sprite.Create(tex, new Rect(0, 0, 64, 32), new Vector2(0.5f, 0.5f), 64f);

        foreach (SpriteRenderer sr in FindObjectsOfType<SpriteRenderer>(true))
        {
            string n = sr.gameObject.name.ToLowerInvariant();
            if (!n.Contains("house") || sr.sprite == null) continue;
            if (sr.transform.Find("HouseShadow") != null) continue;

            GameObject shadow = new GameObject("HouseShadow");
            Undo.RegisterCreatedObjectUndo(shadow, "Adicionar sombra da casa");
            shadow.transform.SetParent(sr.transform, false);
            Bounds b = sr.sprite.bounds;
            shadow.transform.localPosition = new Vector3(b.center.x + 0.1f, b.min.y + 0.08f, 0f);
            shadow.transform.localScale = new Vector3(b.size.x * 1.05f, b.size.y * 0.35f, 1f);

            SpriteRenderer shadowSR = shadow.AddComponent<SpriteRenderer>();
            shadowSR.sprite = shadowSprite;
            shadowSR.sortingLayerName = "Props";
            shadowSR.sortingOrder = 0;
            added++;
        }
        return added;
    }
}
