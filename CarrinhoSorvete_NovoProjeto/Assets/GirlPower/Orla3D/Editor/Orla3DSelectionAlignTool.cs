using UnityEditor;
using UnityEngine;

/// <summary>
/// Ferramentas modulares de alinhamento rápido para a seleção na cena Orla 3D.
/// Preserva ajustes manuais e registra todas as alterações no sistema de Undo.
/// </summary>
public static class Orla3DSelectionAlignTool
{
    [MenuItem("Girl Power/Orla 3D/Alinhamento/Alinhar Seleção ao Solo", false, 10)]
    public static void SnapSelectionToGround()
    {
        GameObject[] selected = Selection.gameObjects;
        if (selected == null || selected.Length == 0)
        {
            EditorUtility.DisplayDialog("Alinhar ao Solo", "Selecione um ou mais objetos na Hierarquia ou Cena.", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Orla 3D: Alinhar Seleção ao Solo");
        int group = Undo.GetCurrentGroup();
        int aligned = 0;

        foreach (GameObject go in selected)
        {
            if (go == null) continue;
            Transform tr = go.transform;
            Undo.RecordObject(tr, "Alinhar ao Solo");

            float bottomOffset = ComputeBottomOffsetFromPivot(go);
            float groundY = SampleSurfaceY(go, tr.position);
            Vector3 p = tr.position;
            p.y = groundY + bottomOffset;
            tr.position = p;
            EditorUtility.SetDirty(tr);
            aligned++;
        }

        Undo.CollapseUndoOperations(group);
        Debug.Log($"[Orla 3D Alinhamento] {aligned} objeto(s) alinhado(s) ao solo com Undo.");
    }

    [MenuItem("Girl Power/Orla 3D/Alinhamento/Alinhar Rotação ao Eixo da Via (0° ou 90°)", false, 11)]
    public static void SnapRotationToRoadAxis()
    {
        SnapSelectionRotation(90f, "Orla 3D: Alinhar Rotação 0°/90°");
    }

    [MenuItem("Girl Power/Orla 3D/Alinhamento/Rotacionar Seleção +45°", false, 12)]
    public static void RotateSelectionPlus45()
    {
        RotateSelectionBy(45f, "Orla 3D: Rotacionar +45°");
    }

    [MenuItem("Girl Power/Orla 3D/Alinhamento/Rotacionar Seleção -45°", false, 13)]
    public static void RotateSelectionMinus45()
    {
        RotateSelectionBy(-45f, "Orla 3D: Rotacionar -45°");
    }

    [MenuItem("Girl Power/Orla 3D/Alinhamento/Alinhar Seleção ao Solo", true)]
    [MenuItem("Girl Power/Orla 3D/Alinhamento/Alinhar Rotação ao Eixo da Via (0° ou 90°)", true)]
    [MenuItem("Girl Power/Orla 3D/Alinhamento/Rotacionar Seleção +45°", true)]
    [MenuItem("Girl Power/Orla 3D/Alinhamento/Rotacionar Seleção -45°", true)]
    private static bool ValidateHasSelection()
    {
        return Selection.gameObjects != null && Selection.gameObjects.Length > 0;
    }

    private static void SnapSelectionRotation(float stepDeg, string undoLabel)
    {
        GameObject[] selected = Selection.gameObjects;
        if (selected == null || selected.Length == 0) return;

        Undo.SetCurrentGroupName(undoLabel);
        int group = Undo.GetCurrentGroup();
        foreach (GameObject go in selected)
        {
            if (go == null) continue;
            Undo.RecordObject(go.transform, undoLabel);
            Vector3 e = go.transform.eulerAngles;
            e.y = Mathf.Round(e.y / stepDeg) * stepDeg;
            go.transform.eulerAngles = e;
            EditorUtility.SetDirty(go.transform);
        }
        Undo.CollapseUndoOperations(group);
    }

    private static void RotateSelectionBy(float deltaDeg, string undoLabel)
    {
        GameObject[] selected = Selection.gameObjects;
        if (selected == null || selected.Length == 0) return;

        Undo.SetCurrentGroupName(undoLabel);
        int group = Undo.GetCurrentGroup();
        foreach (GameObject go in selected)
        {
            if (go == null) continue;
            Undo.RecordObject(go.transform, undoLabel);
            Vector3 e = go.transform.eulerAngles;
            e.y = Mathf.Repeat(e.y + deltaDeg, 360f);
            go.transform.eulerAngles = e;
            EditorUtility.SetDirty(go.transform);
        }
        Undo.CollapseUndoOperations(group);
    }

    private static float ComputeBottomOffsetFromPivot(GameObject go)
    {
        Renderer[] rends = go.GetComponentsInChildren<Renderer>(false);
        if (rends == null || rends.Length == 0) return 0f;

        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++)
            b.Encapsulate(rends[i].bounds);

        return Mathf.Max(0f, go.transform.position.y - b.min.y);
    }

    private static float SampleSurfaceY(GameObject self, Vector3 pos)
    {
        Ray ray = new Ray(new Vector3(pos.x, pos.y + 4.0f, pos.z), Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 16f);
        float bestY = float.MinValue;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null || col.isTrigger) continue;
            if (col.transform == self.transform || col.transform.IsChildOf(self.transform)) continue;
            if (hits[i].point.y > bestY)
                bestY = hits[i].point.y;
        }

        if (bestY > float.MinValue) return bestY;
        return SampleOrlaFallbackGroundY(pos.x, pos.z);
    }

    private static float SampleOrlaFallbackGroundY(float x, float z)
    {
        if (z >= 9.8f) return -0.26f;
        if (x >= 12.6f && x <= 18.6f && z >= 2.6f && z <= 9.8f)
        {
            if (z < 3.4f) return Mathf.Lerp(0f, 0.36f, (z - 2.6f) / 0.8f);
            if (z <= 7.4f) return 0.36f;
            return Mathf.Lerp(0.36f, -0.24f, Mathf.Clamp01((z - 7.4f) / 2.2f));
        }
        if (z < -3.75f) return -0.08f;
        if (z < -3.45f) return Mathf.Lerp(-0.08f, 0f, (z + 3.75f) / 0.30f);
        if (z <= 3.35f) return 0f;
        if (z < 4.10f) return Mathf.Sin(((z - 3.35f) / 0.75f) * Mathf.PI) * 0.48f;
        float beachT = Mathf.Clamp01((z - 4.10f) / 5.70f);
        return Mathf.Lerp(-0.04f, -0.32f, beachT);
    }
}
