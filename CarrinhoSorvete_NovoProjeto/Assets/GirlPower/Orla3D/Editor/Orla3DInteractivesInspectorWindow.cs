using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Janela de inspeção de alvos interativos, raios de ativação e sobreposições de prompts
/// para a cena Orla 3D. Permite ajuste pontual com Undo sem reconstruir a cena.
/// </summary>
public sealed class Orla3DInteractivesInspectorWindow : EditorWindow
{
    private struct TargetEntry
    {
        public string label;
        public Transform target;
        public float radius;
        public float distToPlayer;
        public string overlapInfo;
    }

    private readonly List<TargetEntry> entries = new List<TargetEntry>();
    private Vector2 scroll;
    private GirlPowerOrla3DFirstDelivery story;

    [MenuItem("Girl Power/Orla 3D/Inspetor de Interativos e Prompts", false, 30)]
    public static void OpenWindow()
    {
        Orla3DInteractivesInspectorWindow win = GetWindow<Orla3DInteractivesInspectorWindow>("Orla 3D • Interativos");
        win.minSize = new Vector2(520f, 380f);
        win.RefreshScan();
    }

    private void OnEnable()
    {
        RefreshScan();
    }

    private void RefreshScan()
    {
        entries.Clear();
        story = Object.FindObjectOfType<GirlPowerOrla3DFirstDelivery>();
        Transform player = story != null ? story.player : null;

        if (story != null)
        {
            float r = story.interactionRadius;
            AddIfValid("Carrinho de Sorvete (História)", story.cart, r, player);
            AddIfValid("Florista Luna (Entrega)", story.florist, r, player);
            AddIfValid("Marina (Irmã da Florista)", story.sisterMarina, r, player);
            AddIfValid("Vaso de Manjericão", story.basilPot, 1.95f, player);
            AddIfValid("Pavilhão da Orla", story.pavilion, r, player);
            AddIfValid("Nina (Quiosque)", story.friendNina, 2.5f, player);
            AddIfValid("Bia (Praça)", story.friendBia, 2.7f, player);
        }

        GirlPowerOrla3DMegaSystems mega = Object.FindObjectOfType<GirlPowerOrla3DMegaSystems>();
        if (mega != null)
        {
            AddIfValid("Horta & Plantação", mega.gardenBed, 2.0f, player);
            AddIfValid("Píer de Pesca", mega.fishingPier, 2.2f, player);
            AddIfValid("Mural de Avisos", mega.noticeBoard, 2.0f, player);
            AddIfValid("Cozinha Batata & Mar", mega.restaurantKitchen, 2.0f, player);
        }

        GirlPowerOrla3DTouchTarget[] touchTargets = Object.FindObjectsOfType<GirlPowerOrla3DTouchTarget>(true);
        for (int i = 0; i < touchTargets.Length; i++)
        {
            GirlPowerOrla3DTouchTarget tt = touchTargets[i];
            if (tt == null) continue;
            AddIfValid("TouchTarget: " + tt.role + " (" + tt.name + ")", tt.transform, 1.6f, player);
        }

        // Detect overlapping radii between targets
        for (int i = 0; i < entries.Count; i++)
        {
            TargetEntry a = entries[i];
            List<string> overlaps = new List<string>();
            for (int j = 0; j < entries.Count; j++)
            {
                if (i == j) continue;
                TargetEntry b = entries[j];
                if (a.target == null || b.target == null || a.target == b.target) continue;
                float d = Vector2.Distance(
                    new Vector2(a.target.position.x, a.target.position.z),
                    new Vector2(b.target.position.x, b.target.position.z));
                if (d < (a.radius + b.radius))
                    overlaps.Add($"{b.label} ({d:0.0}m)");
            }
            a.overlapInfo = overlaps.Count > 0 ? ("Sobrepõe: " + string.Join(", ", overlaps)) : "Sem sobreposição";
            entries[i] = a;
        }
    }

    private void AddIfValid(string label, Transform target, float radius, Transform player)
    {
        if (target == null) return;
        float dist = player != null
            ? Vector2.Distance(new Vector2(player.position.x, player.position.z), new Vector2(target.position.x, target.position.z))
            : -1f;
        entries.Add(new TargetEntry
        {
            label = label,
            target = target,
            radius = radius,
            distToPlayer = dist,
            overlapInfo = ""
        });
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Inspetor de Alvos Interativos e Raios (Orla 3D)", EditorStyles.boldLabel);
        if (GUILayout.Button("Atualizar Lista", GUILayout.Width(130)))
            RefreshScan();
        EditorGUILayout.EndHorizontal();

        if (story != null)
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUI.BeginChangeCheck();
            float newRadius = EditorGUILayout.Slider("Raio Global de História (m)", story.interactionRadius, 1.2f, 4.0f);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(story, "Ajustar Raio de Interação Orla 3D");
                story.interactionRadius = newRadius;
                EditorUtility.SetDirty(story);
                RefreshScan();
            }
            EditorGUILayout.EndVertical();
        }

        EditorGUILayout.Space(4);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        for (int i = 0; i < entries.Count; i++)
        {
            TargetEntry e = entries[i];
            bool hasOverlap = e.overlapInfo.StartsWith("Sobrepõe");
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(e.label, EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField($"Raio: {e.radius:0.00}m", GUILayout.Width(88));
            if (e.distToPlayer >= 0f)
                EditorGUILayout.LabelField($"Dist: {e.distToPlayer:0.0}m", GUILayout.Width(82));
            if (GUILayout.Button("Selecionar", GUILayout.Width(86)) && e.target != null)
            {
                Selection.activeTransform = e.target;
                EditorGUIUtility.PingObject(e.target);
                if (SceneView.lastActiveSceneView != null)
                    SceneView.lastActiveSceneView.LookAt(e.target.position);
            }
            EditorGUILayout.EndHorizontal();

            GUIStyle st = new GUIStyle(EditorStyles.miniLabel);
            st.normal.textColor = hasOverlap ? new Color(0.95f, 0.55f, 0.20f) : new Color(0.55f, 0.85f, 0.55f);
            EditorGUILayout.LabelField(e.overlapInfo, st);
            EditorGUILayout.EndVertical();
        }
        EditorGUILayout.EndScrollView();
    }
}
