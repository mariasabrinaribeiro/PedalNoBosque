using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gerencia a escolha do personagem jogável (Mulher / Homem) e de 1 único animal
/// companheiro ativo entre 6 opções: Cachorro, Gato, Dinossauro, Sapo, Arara e Calopsita.
/// </summary>
public sealed class GirlPowerOrla3DPlayerCustomizer : MonoBehaviour
{
    public enum PlayerGender
    {
        Mulher = 0,
        Homem = 1
    }

    public enum CompanionKind
    {
        Cachorro = 0,
        Gato = 1,
        Dinossauro = 2,
        Sapo = 3,
        Arara = 4,
        Calopsita = 5
    }

    private const string PrefGenderKey = "Orla3D_PlayerGender_v1";
    private const string PrefPetKey = "Orla3D_CompanionKind_v1";

    public PlayerGender CurrentGender { get; private set; } = PlayerGender.Mulher;
    public CompanionKind CurrentCompanion { get; private set; } = CompanionKind.Cachorro;

    private GirlPowerOrla3DFirstDelivery storyController;
    private GirlPowerOrla3DLifeActivities lifeActivities;
    private GirlPowerOrla3DCharacterAnimator characterAnimator;
    private GirlPowerOrla3DContactShadows contactShadows;

    private Transform femaleVisualRoot;
    private Transform maleVisualRoot;

    private readonly Dictionary<CompanionKind, GirlPowerOrla3DPetCompanion> companions =
        new Dictionary<CompanionKind, GirlPowerOrla3DPetCompanion>();

    private bool initialized;

    private void Awake()
    {
        CurrentGender = (PlayerGender)Mathf.Clamp(PlayerPrefs.GetInt(PrefGenderKey, 0), 0, 1);
        CurrentCompanion = (CompanionKind)Mathf.Clamp(PlayerPrefs.GetInt(PrefPetKey, 0), 0, 5);
    }

    private void Start()
    {
        EnsureInitialized();
        ApplySelection(savePrefs: false);
    }

    public void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        storyController = FindObjectOfType<GirlPowerOrla3DFirstDelivery>();
        lifeActivities = FindObjectOfType<GirlPowerOrla3DLifeActivities>();
        contactShadows = FindObjectOfType<GirlPowerOrla3DContactShadows>();

        Transform playerTr = storyController != null ? storyController.player : null;
        if (playerTr != null)
        {
            characterAnimator = playerTr.GetComponent<GirlPowerOrla3DCharacterAnimator>();
            if (characterAnimator != null)
                femaleVisualRoot = characterAnimator.visualRoot;
        }

        if (lifeActivities != null)
        {
            if (lifeActivities.petDog != null)
                companions[CompanionKind.Cachorro] = lifeActivities.petDog;
            if (lifeActivities.petCat != null)
                companions[CompanionKind.Gato] = lifeActivities.petCat;
        }

        // Disable any stray extra dog followers not registered as primary Pipoca
        GirlPowerOrla3DPetCompanion[] allPets = FindObjectsOfType<GirlPowerOrla3DPetCompanion>(true);
        for (int i = 0; i < allPets.Length; i++)
        {
            GirlPowerOrla3DPetCompanion p = allPets[i];
            if (p == null) continue;
            if (p != (companions.ContainsKey(CompanionKind.Cachorro) ? companions[CompanionKind.Cachorro] : null)
                && p != (companions.ContainsKey(CompanionKind.Gato) ? companions[CompanionKind.Gato] : null)
                && p.followTarget == playerTr)
            {
                p.followTarget = null;
                p.gameObject.SetActive(false);
            }
        }
    }

    public void SetGender(PlayerGender gender)
    {
        EnsureInitialized();
        CurrentGender = gender;
        ApplySelection(savePrefs: true);
    }

    public void SetCompanion(CompanionKind kind)
    {
        EnsureInitialized();
        CurrentCompanion = kind;
        ApplySelection(savePrefs: true);
    }

    public void ApplySelection(bool savePrefs)
    {
        EnsureInitialized();
        if (savePrefs)
        {
            PlayerPrefs.SetInt(PrefGenderKey, (int)CurrentGender);
            PlayerPrefs.SetInt(PrefPetKey, (int)CurrentCompanion);
            PlayerPrefs.Save();
        }

        ApplyGenderVisual();
        ApplyActiveCompanion();
    }

    public string GetGenderLabel()
    {
        return CurrentGender == PlayerGender.Homem
            ? GirlPowerOrla3DLocalization.T("Homem", "Man", "Hombre")
            : GirlPowerOrla3DLocalization.T("Mulher", "Woman", "Mujer");
    }

    public static string GetCompanionLabel(CompanionKind kind)
    {
        switch (kind)
        {
            case CompanionKind.Cachorro: return GirlPowerOrla3DLocalization.T("Cachorro", "Dog", "Perro");
            case CompanionKind.Gato: return GirlPowerOrla3DLocalization.T("Gato", "Cat", "Gato");
            case CompanionKind.Dinossauro: return GirlPowerOrla3DLocalization.T("Dinossauro", "Dinosaur", "Dinosaurio");
            case CompanionKind.Sapo: return GirlPowerOrla3DLocalization.T("Sapo", "Frog", "Rana");
            case CompanionKind.Arara: return GirlPowerOrla3DLocalization.T("Arara", "Macaw", "Guacamayo");
            case CompanionKind.Calopsita: return GirlPowerOrla3DLocalization.T("Calopsita", "Cockatiel", "Cacatúa");
            default: return kind.ToString();
        }
    }

    private void ApplyGenderVisual()
    {
        if (characterAnimator == null || femaleVisualRoot == null) return;

        if (CurrentGender == PlayerGender.Homem)
        {
            if (maleVisualRoot == null)
                maleVisualRoot = BuildMaleVisualFromFemale(femaleVisualRoot);

            femaleVisualRoot.gameObject.SetActive(false);
            if (maleVisualRoot != null)
            {
                maleVisualRoot.gameObject.SetActive(true);
                characterAnimator.RebindVisualRoot(maleVisualRoot);
            }
        }
        else
        {
            if (maleVisualRoot != null)
                maleVisualRoot.gameObject.SetActive(false);
            femaleVisualRoot.gameObject.SetActive(true);
            characterAnimator.RebindVisualRoot(femaleVisualRoot);
        }
    }

    private void ApplyActiveCompanion()
    {
        Transform playerTr = storyController != null ? storyController.player : null;
        if (!companions.ContainsKey(CurrentCompanion) || companions[CurrentCompanion] == null)
        {
            GirlPowerOrla3DPetCompanion created = CreateProceduralCompanion(CurrentCompanion, playerTr);
            if (created != null) companions[CurrentCompanion] = created;
        }

        Vector3 spawnPos = playerTr != null
            ? playerTr.position + new Vector3(-1.15f, 0f, -0.75f)
            : new Vector3(-2.4f, 0f, -2.5f);

        foreach (KeyValuePair<CompanionKind, GirlPowerOrla3DPetCompanion> kv in companions)
        {
            if (kv.Value == null) continue;
            bool isSelected = kv.Key == CurrentCompanion;
            kv.Value.gameObject.SetActive(isSelected);
            kv.Value.enabled = isSelected;
            if (isSelected)
            {
                kv.Value.followTarget = playerTr;
                if (Vector3.Distance(kv.Value.transform.position, spawnPos) > 6.0f)
                    kv.Value.transform.position = spawnPos;
                if (contactShadows != null)
                    contactShadows.RegisterDynamicShadow(kv.Value.transform, new Vector2(0.78f, 0.70f));
            }
        }
    }

    private static Transform BuildMaleVisualFromFemale(Transform female)
    {
        GameObject maleGo = Instantiate(female.gameObject, female.parent);
        maleGo.name = "Protagonista_Homem_Visual";
        maleGo.transform.localPosition = female.localPosition;
        maleGo.transform.localRotation = female.localRotation;
        maleGo.transform.localScale = female.localScale;

        Material shirtMat = MakeCozyMat(new Color(0.16f, 0.62f, 0.78f));
        Material shortsMat = MakeCozyMat(new Color(0.86f, 0.78f, 0.60f));
        Material hairMat = MakeCozyMat(new Color(0.22f, 0.14f, 0.10f));

        // Hide long hair / bow / skirt parts and recolor torso/legs for a crisp coastal guy look
        foreach (Transform tr in maleGo.GetComponentsInChildren<Transform>(true))
        {
            string low = tr.name.ToLowerInvariant();
            if (low.Contains("bow") || low.Contains("laco") || low.Contains("ponytail")
                || low.Contains("skirt") || low.Contains("saia") || low.Contains("longhair"))
            {
                tr.gameObject.SetActive(false);
                continue;
            }

            Renderer r = tr.GetComponent<Renderer>();
            if (r == null) continue;
            if (low.Contains("torso") || low.Contains("shirt") || low.Contains("dress"))
                r.sharedMaterial = shirtMat;
            else if (low.Contains("leg") || low.Contains("short"))
                r.sharedMaterial = shortsMat;
            else if (low.Contains("hair") || low.Contains("cabelo"))
                r.sharedMaterial = hairMat;
        }

        // Ensure a clean short hair cap on Protag_Head
        Transform head = FindRecursive(maleGo.transform, "Protag_Head");
        if (head != null)
        {
            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cap.name = "Male_ShortHair_Cap";
            Destroy(cap.GetComponent<Collider>());
            cap.transform.SetParent(head, false);
            cap.transform.localPosition = new Vector3(0f, 0.11f, -0.02f);
            cap.transform.localScale = new Vector3(0.46f, 0.30f, 0.46f);
            cap.GetComponent<Renderer>().sharedMaterial = hairMat;
        }

        return maleGo.transform;
    }

    private GirlPowerOrla3DPetCompanion CreateProceduralCompanion(CompanionKind kind, Transform playerTr)
    {
        if (kind == CompanionKind.Cachorro || kind == CompanionKind.Gato) return null;

        GameObject root = new GameObject("Pet_" + kind);
        Vector3 startPos = playerTr != null
            ? playerTr.position + new Vector3(-1.15f, 0f, -0.75f)
            : new Vector3(-2.4f, 0f, -2.5f);
        root.transform.position = startPos;

        Material bodyMat;
        Material accentMat;
        Material beakOrCrestMat = MakeCozyMat(new Color(0.98f, 0.78f, 0.22f));
        Material eyeMat = MakeCozyMat(new Color(0.10f, 0.08f, 0.12f));

        switch (kind)
        {
            case CompanionKind.Dinossauro:
                bodyMat = MakeCozyMat(new Color(0.38f, 0.78f, 0.44f));
                accentMat = MakeCozyMat(new Color(0.95f, 0.72f, 0.26f));
                BuildQuadrupedPetMesh(root.transform, bodyMat, accentMat, eyeMat, isDino: true);
                break;
            case CompanionKind.Sapo:
                bodyMat = MakeCozyMat(new Color(0.32f, 0.80f, 0.36f));
                accentMat = MakeCozyMat(new Color(0.84f, 0.94f, 0.62f));
                BuildFrogMesh(root.transform, bodyMat, accentMat, eyeMat);
                break;
            case CompanionKind.Arara:
                bodyMat = MakeCozyMat(new Color(0.14f, 0.56f, 0.92f));
                accentMat = MakeCozyMat(new Color(0.94f, 0.28f, 0.30f));
                BuildBirdMesh(root.transform, bodyMat, accentMat, beakOrCrestMat, eyeMat, isMacaw: true);
                break;
            default: // Calopsita
                bodyMat = MakeCozyMat(new Color(0.96f, 0.92f, 0.72f));
                accentMat = MakeCozyMat(new Color(0.96f, 0.52f, 0.40f));
                BuildBirdMesh(root.transform, bodyMat, accentMat, beakOrCrestMat, eyeMat, isMacaw: false);
                break;
        }

        GirlPowerOrla3DPetCompanion comp = root.AddComponent<GirlPowerOrla3DPetCompanion>();
        comp.isCat = (kind == CompanionKind.Arara || kind == CompanionKind.Calopsita);
        comp.followTarget = playerTr;
        return comp;
    }

    private static void BuildQuadrupedPetMesh(Transform root, Material bodyMat, Material accentMat, Material eyeMat, bool isDino)
    {
        AddPart(root, PrimitiveType.Sphere, "Body", new Vector3(0f, 0.30f, 0f), new Vector3(0.46f, 0.38f, 0.66f), bodyMat);
        Transform head = AddPart(root, PrimitiveType.Sphere, "Pipoca_Head", new Vector3(0f, 0.52f, 0.32f), new Vector3(0.36f, 0.32f, 0.38f), bodyMat);
        AddPart(head, PrimitiveType.Sphere, "EyeL", new Vector3(-0.11f, 0.06f, 0.15f), Vector3.one * 0.07f, eyeMat);
        AddPart(head, PrimitiveType.Sphere, "EyeR", new Vector3(0.11f, 0.06f, 0.15f), Vector3.one * 0.07f, eyeMat);
        Transform tail = AddPart(root, PrimitiveType.Cube, "Pipoca_Tail", new Vector3(0f, 0.30f, -0.38f), new Vector3(0.14f, 0.14f, 0.36f), bodyMat);
        if (isDino)
        {
            AddPart(root, PrimitiveType.Cube, "Spine1", new Vector3(0f, 0.52f, 0.05f), new Vector3(0.08f, 0.12f, 0.12f), accentMat);
            AddPart(root, PrimitiveType.Cube, "Spine2", new Vector3(0f, 0.48f, -0.14f), new Vector3(0.08f, 0.12f, 0.12f), accentMat);
            AddPart(tail, PrimitiveType.Cube, "TailTip", new Vector3(0f, 0.06f, -0.12f), new Vector3(0.08f, 0.10f, 0.10f), accentMat);
        }
        AddPart(root, PrimitiveType.Cylinder, "Pipoca_LegFL", new Vector3(-0.14f, 0.12f, 0.18f), new Vector3(0.10f, 0.12f, 0.10f), bodyMat);
        AddPart(root, PrimitiveType.Cylinder, "Pipoca_LegFR", new Vector3(0.14f, 0.12f, 0.18f), new Vector3(0.10f, 0.12f, 0.10f), bodyMat);
        AddPart(root, PrimitiveType.Cylinder, "Pipoca_LegBL", new Vector3(-0.14f, 0.12f, -0.18f), new Vector3(0.10f, 0.12f, 0.10f), bodyMat);
        AddPart(root, PrimitiveType.Cylinder, "Pipoca_LegBR", new Vector3(0.14f, 0.12f, -0.18f), new Vector3(0.10f, 0.12f, 0.10f), bodyMat);
    }

    private static void BuildFrogMesh(Transform root, Material bodyMat, Material bellyMat, Material eyeMat)
    {
        AddPart(root, PrimitiveType.Sphere, "Body", new Vector3(0f, 0.22f, 0f), new Vector3(0.46f, 0.30f, 0.48f), bodyMat);
        AddPart(root, PrimitiveType.Sphere, "Belly", new Vector3(0f, 0.16f, 0.04f), new Vector3(0.36f, 0.18f, 0.38f), bellyMat);
        Transform head = AddPart(root, PrimitiveType.Sphere, "Pipoca_Head", new Vector3(0f, 0.32f, 0.14f), new Vector3(0.40f, 0.24f, 0.34f), bodyMat);
        AddPart(head, PrimitiveType.Sphere, "EyeL", new Vector3(-0.13f, 0.13f, 0.08f), Vector3.one * 0.11f, eyeMat);
        AddPart(head, PrimitiveType.Sphere, "EyeR", new Vector3(0.13f, 0.13f, 0.08f), Vector3.one * 0.11f, eyeMat);
        AddPart(root, PrimitiveType.Sphere, "Pipoca_LegBL", new Vector3(-0.22f, 0.12f, -0.12f), new Vector3(0.16f, 0.16f, 0.24f), bodyMat);
        AddPart(root, PrimitiveType.Sphere, "Pipoca_LegBR", new Vector3(0.22f, 0.12f, -0.12f), new Vector3(0.16f, 0.16f, 0.24f), bodyMat);
    }

    private static void BuildBirdMesh(Transform root, Material bodyMat, Material accentMat, Material beakMat, Material eyeMat, bool isMacaw)
    {
        float yBase = isMacaw ? 0.56f : 0.48f;
        AddPart(root, PrimitiveType.Sphere, "Body", new Vector3(0f, yBase, 0f), new Vector3(0.34f, 0.38f, 0.42f), bodyMat);
        Transform head = AddPart(root, PrimitiveType.Sphere, "Cat_Head", new Vector3(0f, yBase + 0.24f, 0.14f), new Vector3(0.28f, 0.26f, 0.28f), isMacaw ? accentMat : bodyMat);
        AddPart(head, PrimitiveType.Cube, "Beak", new Vector3(0f, -0.02f, 0.16f), new Vector3(0.08f, 0.08f, 0.14f), beakMat);
        AddPart(head, PrimitiveType.Sphere, "EyeL", new Vector3(-0.09f, 0.04f, 0.10f), Vector3.one * 0.055f, eyeMat);
        AddPart(head, PrimitiveType.Sphere, "EyeR", new Vector3(0.09f, 0.04f, 0.10f), Vector3.one * 0.055f, eyeMat);
        if (!isMacaw)
        {
            // Calopsita crest & rosy cheeks
            AddPart(head, PrimitiveType.Cube, "Crest", new Vector3(0f, 0.16f, -0.02f), new Vector3(0.04f, 0.16f, 0.08f), beakMat);
            AddPart(head, PrimitiveType.Sphere, "CheekL", new Vector3(-0.12f, -0.02f, 0.07f), Vector3.one * 0.07f, accentMat);
            AddPart(head, PrimitiveType.Sphere, "CheekR", new Vector3(0.12f, -0.02f, 0.07f), Vector3.one * 0.07f, accentMat);
        }
        // Wings & Tail
        AddPart(root, PrimitiveType.Cube, "Cat_LegFL", new Vector3(-0.22f, yBase + 0.04f, 0f), new Vector3(0.18f, 0.06f, 0.28f), accentMat);
        AddPart(root, PrimitiveType.Cube, "Cat_LegFR", new Vector3(0.22f, yBase + 0.04f, 0f), new Vector3(0.18f, 0.06f, 0.28f), accentMat);
        AddPart(root, PrimitiveType.Cube, "Cat_Tail", new Vector3(0f, yBase - 0.08f, -0.28f), new Vector3(0.10f, 0.05f, isMacaw ? 0.42f : 0.28f), isMacaw ? bodyMat : accentMat);
    }

    private static Transform AddPart(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    private static Transform FindRecursive(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform hit = FindRecursive(root.GetChild(i), name);
            if (hit != null) return hit;
        }
        return null;
    }

    private static Material MakeCozyMat(Color color)
    {
        Shader sh = Shader.Find("GirlPower/OrlaACNHCozy");
        if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_CurveStrength")) m.SetFloat("_CurveStrength", 0.0008f);
        return m;
    }
}
