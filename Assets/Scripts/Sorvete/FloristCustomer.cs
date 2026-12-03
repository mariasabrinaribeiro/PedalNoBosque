using UnityEngine;

/// <summary>
/// NPC Florista que faz o pedido do sabor e recebe a casquinha entregue a pé.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(CircleCollider2D))]
public class FloristCustomer : MonoBehaviour, ISorveteInteractable
{
    [Header("Interação")]
    [SerializeField] private float interactionRadius = 2.4f;

    private SpriteRenderer sr;
    private CircleCollider2D triggerZone;
    private TextMesh bubbleText;
    private bool playerInRange;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr.sprite == null)
            sr.sprite = CreateFallbackFloristSprite();

        sr.sortingLayerName = "PropsAndVehicles";
        sr.sortingOrder = 10;

        SetupTriggerZone();
        CreateBubbleVisual();
    }

    private void Start()
    {
        if (SorveteOrderManager.Instance != null)
        {
            SorveteOrderManager.Instance.OnOrderChanged += _ => RefreshBubble();
            SorveteOrderManager.Instance.OnHeldConeChanged += (_, __) => RefreshBubble();
        }
        RefreshBubble();
    }

    private void SetupTriggerZone()
    {
        CircleCollider2D[] cols = GetComponents<CircleCollider2D>();
        foreach (CircleCollider2D c in cols)
        {
            if (c.isTrigger) { triggerZone = c; break; }
        }
        if (triggerZone == null) triggerZone = gameObject.AddComponent<CircleCollider2D>();
        triggerZone.isTrigger = true;
        triggerZone.radius = interactionRadius;
    }

    private void CreateBubbleVisual()
    {
        Transform existing = transform.Find("FloristBubble");
        GameObject bubbleObj = existing != null ? existing.gameObject : new GameObject("FloristBubble");
        if (existing == null)
        {
            bubbleObj.transform.SetParent(transform, false);
            bubbleObj.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        }

        bubbleText = bubbleObj.GetComponent<TextMesh>();
        if (bubbleText == null) bubbleText = bubbleObj.AddComponent<TextMesh>();
        bubbleText.fontSize = 26;
        bubbleText.characterSize = 0.08f;
        bubbleText.anchor = TextAnchor.MiddleCenter;
        bubbleText.alignment = TextAlignment.Center;
        bubbleText.color = new Color(0.24f, 0.12f, 0.34f, 1f);

        MeshRenderer mr = bubbleObj.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sortingLayerName = "PropsAndVehicles";
            mr.sortingOrder = 25;
        }
    }

    public void RefreshBubble()
    {
        if (bubbleText == null) return;
        bubbleText.text = GetInteractPrompt();
    }

    public string GetInteractPrompt()
    {
        SorveteOrderManager mgr = SorveteOrderManager.Instance;
        if (mgr == null || !mgr.HasOrder) return "Florista";

        string pedido = mgr.RequestedFlavor.ToDisplayName();
        if (!playerInRange) return $"Pedido: {pedido}";

        return mgr.HasCone
            ? $"[E] Entregar {mgr.HeldFlavor.ToDisplayName()}"
            : $"[E] Pedido: {pedido}";
    }

    public void Interact(SorvetePlayerController player)
    {
        if (SorveteOrderManager.Instance != null)
        {
            SorveteOrderManager.Instance.TryDeliverToFlorist();
            RefreshBubble();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        SorvetePlayerController player = other.GetComponent<SorvetePlayerController>();
        if (player == null) return;

        playerInRange = true;
        player.RegisterInteractable(this, transform);
        RefreshBubble();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        SorvetePlayerController player = other.GetComponent<SorvetePlayerController>();
        if (player == null) return;

        playerInRange = false;
        player.UnregisterInteractable(this);
        RefreshBubble();
    }

    private static Sprite CreateFallbackFloristSprite()
    {
        const int size = 24;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color hair = new Color(0.68f, 0.34f, 0.20f, 1f);
        Color skin = new Color(1.0f, 0.86f, 0.76f, 1f);
        Color dress = new Color(0.55f, 0.86f, 0.68f, 1f);
        Color flower = new Color(1.0f, 0.48f, 0.74f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color c = clear;
                float dx = x - 11.5f;
                if (dx * dx + (y - 16.5f) * (y - 16.5f) <= 20f) c = skin;
                if (dx * dx + (y - 18f) * (y - 18f) <= 22f && y >= 17) c = hair;
                if (Mathf.Abs(dx) <= 4.5f && y >= 5 && y <= 12) c = dress;
                if (x >= 14 && x <= 17 && y >= 19 && y <= 21) c = flower;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
    }
}
