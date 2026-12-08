using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grounds every dynamic character, pet, cart, bench, stall, umbrella, and prop in Baía do Avesso
/// with soft, Animal Crossing-style contact/blob shadows so nothing ever appears to float!
/// </summary>
public sealed class GirlPowerOrla3DContactShadows : MonoBehaviour
{
    [Serializable]
    public struct ShadowEntry
    {
        public Transform target;
        public Vector2 sizeXZ;
        public float yOffset;
        public bool isDynamic;
    }

    public ShadowEntry[] entries;
    public Material serializedBlobMat;
    public Color shadowColor = new Color(0.20f, 0.11f, 0.22f, 0.64f);

    private sealed class ShadowInstance
    {
        public Transform target;
        public Transform quad;
        public Vector2 baseSize;
        public float yOffset;
        public bool isDynamic;
    }

    private readonly List<ShadowInstance> instances = new List<ShadowInstance>();
    private Material blobMat;
    private Mesh quadMesh;

    private void Start()
    {
        if (serializedBlobMat != null)
        {
            blobMat = serializedBlobMat;
        }
        else
        {
            Shader sh = Shader.Find("GirlPower/OrlaBlobShadow");
            if (sh == null) return; // Never fall back to flat opaque white quad!
            blobMat = new Material(sh);
        }
        if (blobMat.HasProperty("_Color")) blobMat.SetColor("_Color", shadowColor);
        if (blobMat.HasProperty("_CurveStrength")) blobMat.SetFloat("_CurveStrength", 0.0008f);

        quadMesh = CreateGroundQuadMesh();

        GameObject container = new GameObject("Sombras_Contato_Container");
        container.transform.SetParent(transform, false);

        if (entries != null)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].target == null) continue;
                SpawnShadow(container.transform, entries[i]);
            }
        }

        AutoRegisterMissingKeyActors(container.transform);
    }

    private void AutoRegisterMissingKeyActors(Transform parent)
    {
        var existing = new HashSet<Transform>();
        for (int i = 0; i < instances.Count; i++)
        {
            if (instances[i].target != null) existing.Add(instances[i].target);
        }

        GirlPowerOrla3DFirstDelivery story = FindObjectOfType<GirlPowerOrla3DFirstDelivery>();
        if (story != null)
        {
            EnsureShadow(parent, existing, story.player, new Vector2(1.05f, 0.92f), 0f, true);
            EnsureShadow(parent, existing, story.cart, new Vector2(2.35f, 1.85f), 0f, false);
            EnsureShadow(parent, existing, story.florist, new Vector2(1.00f, 0.88f), 0f, false);
            EnsureShadow(parent, existing, story.sisterMarina, new Vector2(1.00f, 0.88f), 0f, false);
            EnsureShadow(parent, existing, story.friendNina, new Vector2(1.00f, 0.88f), 0f, false);
            EnsureShadow(parent, existing, story.friendBia, new Vector2(1.00f, 0.88f), 0f, false);
            EnsureShadow(parent, existing, story.basilPot, new Vector2(1.10f, 1.00f), 0f, false);
            EnsureShadow(parent, existing, story.pavilion, new Vector2(4.60f, 4.20f), 0f, false);
        }

        GirlPowerOrla3DFairBusinesses fair = FindObjectOfType<GirlPowerOrla3DFairBusinesses>();
        if (fair != null)
        {
            EnsureShadow(parent, existing, fair.juiceStall, new Vector2(3.10f, 2.50f), 0f, false);
            EnsureShadow(parent, existing, fair.candyStall, new Vector2(3.10f, 2.50f), 0f, false);
            EnsureShadow(parent, existing, fair.craftStall, new Vector2(3.10f, 2.50f), 0f, false);
        }

        GirlPowerOrla3DMegaSystems mega = FindObjectOfType<GirlPowerOrla3DMegaSystems>();
        if (mega != null)
        {
            EnsureShadow(parent, existing, mega.gardenBed, new Vector2(2.80f, 2.20f), 0f, false);
            EnsureShadow(parent, existing, mega.noticeBoard, new Vector2(1.40f, 1.10f), 0f, false);
            EnsureShadow(parent, existing, mega.restaurantKitchen, new Vector2(3.20f, 2.60f), 0f, false);
        }

        GirlPowerOrla3DPetCompanion[] pets = FindObjectsOfType<GirlPowerOrla3DPetCompanion>();
        for (int i = 0; i < pets.Length; i++)
        {
            if (pets[i] != null)
                EnsureShadow(parent, existing, pets[i].transform, new Vector2(0.76f, 0.68f), 0f, true);
        }

        // Ensure all market stalls, benches, trees, and merchants have firm contact shadows even in pre-saved scenes
        GirlPowerOrla3DLifeActivities life = FindObjectOfType<GirlPowerOrla3DLifeActivities>();
        if (life != null && life.shops != null)
        {
            for (int i = 0; i < life.shops.Length; i++)
            {
                if (life.shops[i].stallTransform != null)
                    EnsureShadow(parent, existing, life.shops[i].stallTransform, new Vector2(3.15f, 2.55f), 0f, false);
            }
        }

        foreach (Transform tr in FindObjectsOfType<Transform>())
        {
            if (tr == null || !tr.gameObject.activeInHierarchy || existing.Contains(tr)) continue;
            string n = tr.name;
            if (n.StartsWith("Comerciante_") || n.StartsWith("Barista") || n.StartsWith("Chef Pet"))
                EnsureShadow(parent, existing, tr, new Vector2(1.02f, 0.90f), 0f, false);
            else if (n.StartsWith("Banco da Orla"))
                EnsureShadow(parent, existing, tr, new Vector2(2.25f, 1.05f), 0f, false);
            else if (n.StartsWith("Arvore ") || n.StartsWith("Limoeiro") || n.StartsWith("Laranjeira"))
                EnsureShadow(parent, existing, tr, new Vector2(2.40f, 2.20f), 0f, false);
        }
    }

    private void EnsureShadow(Transform parent, HashSet<Transform> existing, Transform target, Vector2 sizeXZ, float yOffset, bool isDynamic)
    {
        if (target == null || existing.Contains(target)) return;
        existing.Add(target);
        SpawnShadow(parent, new ShadowEntry
        {
            target = target,
            sizeXZ = sizeXZ,
            yOffset = yOffset,
            isDynamic = isDynamic
        });
    }

    public void RegisterDynamicShadow(Transform target, Vector2 sizeXZ)
    {
        if (target == null || quadMesh == null || blobMat == null) return;
        for (int i = 0; i < instances.Count; i++)
        {
            if (instances[i].target == target) return;
        }
        Transform parent = instances.Count > 0 && instances[0].quad != null ? instances[0].quad.parent : transform;
        SpawnShadow(parent, new ShadowEntry
        {
            target = target,
            sizeXZ = sizeXZ,
            yOffset = 0f,
            isDynamic = true
        });
    }

    private void SpawnShadow(Transform parent, ShadowEntry e)
    {
        GameObject go = new GameObject("BlobShadow_" + e.target.name);
        go.transform.SetParent(parent, false);
        MeshFilter mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = quadMesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = blobMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        Vector2 sz = e.sizeXZ.sqrMagnitude > 0.01f ? e.sizeXZ : new Vector2(1.1f, 1.1f);
        go.transform.localScale = new Vector3(sz.x, 1f, sz.y);

        ShadowInstance inst = new ShadowInstance
        {
            target = e.target,
            quad = go.transform,
            baseSize = sz,
            yOffset = e.yOffset,
            isDynamic = e.isDynamic
        };
        PositionShadow(inst);
        instances.Add(inst);
    }

    private void LateUpdate()
    {
        for (int i = 0; i < instances.Count; i++)
        {
            ShadowInstance inst = instances[i];
            if (inst.target == null || inst.quad == null) continue;
            bool visible = inst.target.gameObject.activeInHierarchy;
            if (inst.quad.gameObject.activeSelf != visible)
                inst.quad.gameObject.SetActive(visible);
            if (!visible) continue;
            if (inst.isDynamic)
                PositionShadow(inst);
        }
    }

    private static void PositionShadow(ShadowInstance inst)
    {
        Vector3 p = inst.target.position;
        float groundY = SampleGroundY(p.x, p.z);
        float heightAbove = Mathf.Max(0f, p.y - groundY);
        float shrink = Mathf.Clamp(1f - heightAbove * 0.25f, 0.52f, 1.05f);

        float shadowY = groundY + 0.032f + inst.yOffset;
        inst.quad.position = new Vector3(p.x, shadowY, p.z);
        inst.quad.localScale = new Vector3(inst.baseSize.x * shrink, 1f, inst.baseSize.y * shrink);
    }

    private static float SampleGroundY(float x, float z)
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

    private static Mesh CreateGroundQuadMesh()
    {
        Mesh m = new Mesh { name = "BlobShadowQuad" };
        m.vertices = new[]
        {
            new Vector3(-0.5f, 0f, -0.5f),
            new Vector3( 0.5f, 0f, -0.5f),
            new Vector3(-0.5f, 0f,  0.5f),
            new Vector3( 0.5f, 0f,  0.5f)
        };
        m.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f)
        };
        m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        m.RecalculateNormals();
        return m;
    }
}
