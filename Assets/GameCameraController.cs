using UnityEngine;

public class GameCameraController : MonoBehaviour
{
    public static GameCameraController Instance { get; private set; }

    [Header("Follow Settings")]
    [SerializeField] private Transform target;
    [SerializeField] private float followSpeed = 6f;
    [SerializeField] private float lookAheadDistance = 2.2f;
    [SerializeField] private float lookAheadSpeed = 4f;
    [SerializeField] private float orthographicSize = 5.5f;
    [SerializeField] private float minTargetScale = 0.45f;

    [Header("Shake Settings")]
    private float shakeDuration = 0f;
    private float shakeStrength = 0f;
    private Vector3 shakeOffset = Vector3.zero;

    [Header("World Bounds & Ground Backdrop")]
    [SerializeField] private float boundaryPadding = 2.5f;
    [SerializeField] private Color grassBaseColor = new Color(0.45f, 0.72f, 0.36f, 1f);
    private bool hasWorldBounds = false;
    private Bounds worldBounds;

    private Vector3 currentLookAhead = Vector3.zero;
    private float targetZ;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        targetZ = -10f;
        transform.position = new Vector3(transform.position.x, transform.position.y, targetZ);

        // Disable CinemachineBrain first so Virtual Camera cannot override Main Camera
        var brain = GetComponent("CinemachineBrain");
        if (brain != null)
        {
            (brain as MonoBehaviour).enabled = false;
        }

        // Deactivate any Cinemachine Virtual Camera in the scene
        GameObject vcam = GameObject.Find("Virtual Camera");
        if (vcam != null)
        {
            vcam.SetActive(false);
        }

        Camera cam = GetComponent<Camera>();
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = orthographicSize;
        }
    }

    private void Start()
    {
        if (target == null)
        {
            DriverPro driverInstance = DriverPro.Instance;
            if (driverInstance != null) target = driverInstance.transform;
        }

        if (target != null && Mathf.Abs(target.localScale.x) < minTargetScale)
        {
            float signX = target.localScale.x < 0f ? -1f : 1f;
            float signY = target.localScale.y < 0f ? -1f : 1f;
            target.localScale = new Vector3(signX * minTargetScale, signY * minTargetScale, 1f);
        }

        if (target != null)
        {
            foreach (Transform child in target)
            {
                if (child.name == "Square" || child.name == "roda 2" || child.name == "roda 3" || child.name == "roda 4")
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        SetupWorldBackdropAndBounds();
    }

    private void FixedUpdate()
    {
        if (target == null) return;

        // 1. Calculate look-ahead target in front of the car (transform.up is the forward direction)
        Vector3 targetLookAhead = target.up * lookAheadDistance;
        // Interpolate the offset smoothly to prevent camera jerking
        currentLookAhead = Vector3.Lerp(currentLookAhead, targetLookAhead, lookAheadSpeed * Time.fixedDeltaTime);

        // 2. Target position is player position + look-ahead offset
        Vector3 desiredPosition = target.position + currentLookAhead;
        if (hasWorldBounds)
        {
            desiredPosition.x = Mathf.Clamp(desiredPosition.x, worldBounds.min.x, worldBounds.max.x);
            desiredPosition.y = Mathf.Clamp(desiredPosition.y, worldBounds.min.y, worldBounds.max.y);
        }
        desiredPosition.z = targetZ; // Keep original Z distance

        // 3. Smoothly follow the desired position
        Vector3 newPosition = Vector3.Lerp(transform.position, desiredPosition, followSpeed * Time.fixedDeltaTime);

        // 4. Apply camera shake if active
        if (shakeDuration > 0)
        {
            shakeOffset = (Vector3)Random.insideUnitCircle * shakeStrength;
            shakeDuration -= Time.fixedDeltaTime;
        }
        else
        {
            shakeOffset = Vector3.zero;
        }

        transform.position = newPosition + shakeOffset;
    }

    public void TriggerShake(float duration, float strength)
    {
        shakeDuration = duration;
        shakeStrength = strength;
    }

    /// <summary>
    /// Builds a wide grass backdrop behind the neighborhood and adds invisible perimeter
    /// colliders so the player and camera never leave the map into the empty blue void.
    /// </summary>
    private void SetupWorldBackdropAndBounds()
    {
        EnsurePistaAndCarInNeighborhood();

        Camera cam = GetComponent<Camera>();
        if (cam != null)
        {
            cam.backgroundColor = grassBaseColor;
        }

        SpriteRenderer[] renderers = FindObjectsOfType<SpriteRenderer>();
        bool initialized = false;
        Bounds envBounds = new Bounds();

        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];
            if (sr == null || !sr.enabled || sr.sprite == null) continue;
            if (sr.gameObject.name == "NeighborhoodGrassBackdrop") continue;
            if (sr.GetComponentInParent<DriverPro>() != null) continue;
            if (sr.GetComponentInParent<Enemy>() != null) continue;
            if (sr.GetComponentInParent<Bullet>() != null) continue;

            // Keep environment sprites on Z=0 so they never fall behind the backdrop or camera
            if (Mathf.Abs(sr.transform.position.z) > 0.6f && sr.gameObject.name != "pista")
            {
                Vector3 p = sr.transform.position;
                sr.transform.position = new Vector3(p.x, p.y, 0f);
            }

            if (!initialized)
            {
                envBounds = sr.bounds;
                initialized = true;
            }
            else
            {
                envBounds.Encapsulate(sr.bounds);
            }
        }

        if (!initialized) return;

        // If the car (or pista) is outside the active environment bounds (e.g. parented under RUA at 99.9, 28.3),
        // center both right inside the neighborhood so houses, fences, and roads are always visible.
        if (target != null)
        {
            Vector3 targetFlat = new Vector3(target.position.x, target.position.y, envBounds.center.z);
            if (!envBounds.Contains(targetFlat))
            {
                Vector3 centerPos = new Vector3(envBounds.center.x, envBounds.center.y, 0f);
                target.position = centerPos;
                Rigidbody2D targetRb = target.GetComponent<Rigidbody2D>();
                if (targetRb != null)
                {
                    targetRb.position = new Vector2(centerPos.x, centerPos.y);
                    targetRb.velocity = Vector2.zero;
                }
                transform.position = new Vector3(centerPos.x, centerPos.y, targetZ);
            }
        }

        GameObject pistaObj = GameObject.Find("pista");
        if (pistaObj != null)
        {
            pistaObj.transform.position = new Vector3(envBounds.center.x, envBounds.center.y, 0.5f);
            pistaObj.transform.localScale = new Vector3(8.5f, 8.5f, 1f);
            SpriteRenderer pistaSr = pistaObj.GetComponent<SpriteRenderer>();
            if (pistaSr != null) pistaSr.sortingOrder = -50;
        }

        envBounds.Expand(new Vector3(boundaryPadding * 2f, boundaryPadding * 2f, 0f));
        worldBounds = envBounds;
        hasWorldBounds = true;

        CreateGrassBackdrop(envBounds);
        CreateBoundaryWalls(envBounds);
    }

    private void EnsurePistaAndCarInNeighborhood()
    {
        GameObject pista = GameObject.Find("pista");
        if (pista != null && pista.transform.localScale.x < 5f)
        {
            pista.transform.localScale = new Vector3(8.5f, 8.5f, 1f);
            if (pista.transform.parent != null && pista.transform.parent.name == "Evironment")
            {
                pista.transform.localPosition = new Vector3(35f, -6f, 1.2750455f);
            }
        }

        GameObject casaa = GameObject.Find("CASAA");
        if (casaa != null && target != null)
        {
            SpriteRenderer[] houseRenderers = casaa.GetComponentsInChildren<SpriteRenderer>();
            bool hasHouses = false;
            Bounds casaaBounds = new Bounds();
            for (int i = 0; i < houseRenderers.Length; i++)
            {
                SpriteRenderer sr = houseRenderers[i];
                if (sr == null || !sr.enabled || sr.sprite == null) continue;
                if (!hasHouses)
                {
                    casaaBounds = sr.bounds;
                    hasHouses = true;
                }
                else
                {
                    casaaBounds.Encapsulate(sr.bounds);
                }
            }

            if (hasHouses && !casaaBounds.Contains(new Vector3(target.position.x, target.position.y, casaaBounds.center.z)))
            {
                target.position = new Vector3(casaaBounds.center.x, casaaBounds.center.y, 0f);
                transform.position = new Vector3(target.position.x, target.position.y, targetZ);
            }
        }
    }

    private void CreateGrassBackdrop(Bounds bounds)
    {
        if (GameObject.Find("NeighborhoodGrassBackdrop") != null) return;

        GameObject backdrop = new GameObject("NeighborhoodGrassBackdrop");
        backdrop.transform.position = new Vector3(bounds.center.x, bounds.center.y, 10f);

        SpriteRenderer sr = backdrop.AddComponent<SpriteRenderer>();
        sr.sortingOrder = -500;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.sprite = CreateGrassTileSprite();
        sr.size = new Vector2(bounds.size.x + 120f, bounds.size.y + 120f);
    }

    private Sprite CreateGrassTileSprite()
    {
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;

        Color32 baseC = grassBaseColor;
        Color32 lightC = Color.Lerp(grassBaseColor, new Color(0.56f, 0.82f, 0.44f, 1f), 0.35f);
        Color32 darkC = Color.Lerp(grassBaseColor, new Color(0.34f, 0.58f, 0.28f, 1f), 0.35f);

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int hash = (x * 73856093 ^ y * 19349663) & 0xFF;
                if (hash < 24) pixels[y * size + x] = lightC;
                else if (hash < 44) pixels[y * size + x] = darkC;
                else pixels[y * size + x] = baseC;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
    }

    private void CreateBoundaryWalls(Bounds bounds)
    {
        if (GameObject.Find("NeighborhoodWorldBounds") != null) return;

        GameObject parent = new GameObject("NeighborhoodWorldBounds");
        const float wallThickness = 4f;
        float width = bounds.size.x + wallThickness * 2f;
        float height = bounds.size.y + wallThickness * 2f;

        CreateWall(parent.transform, "Wall_Left", new Vector2(bounds.min.x - wallThickness * 0.5f, bounds.center.y), new Vector2(wallThickness, height));
        CreateWall(parent.transform, "Wall_Right", new Vector2(bounds.max.x + wallThickness * 0.5f, bounds.center.y), new Vector2(wallThickness, height));
        CreateWall(parent.transform, "Wall_Top", new Vector2(bounds.center.x, bounds.max.y + wallThickness * 0.5f), new Vector2(width, wallThickness));
        CreateWall(parent.transform, "Wall_Bottom", new Vector2(bounds.center.x, bounds.min.y - wallThickness * 0.5f), new Vector2(width, wallThickness));
    }

    private static void CreateWall(Transform parent, string wallName, Vector2 position, Vector2 size)
    {
        GameObject wall = new GameObject(wallName);
        wall.transform.SetParent(parent, false);
        wall.transform.position = new Vector3(position.x, position.y, 0f);
        BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
        col.size = size;
    }
}
