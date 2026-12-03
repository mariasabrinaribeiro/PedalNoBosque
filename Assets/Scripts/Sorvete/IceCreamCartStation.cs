using System;
using UnityEngine;

/// <summary>
/// Estação do carrinho de sorvete parado na cena Girl power 1- Sorvete.
/// Detecta a aproximação do jogador a pé e dispara a interação (sem movimentação de veículo).
/// </summary>
[RequireComponent(typeof(CircleCollider2D))]
public class IceCreamCartStation : MonoBehaviour, ISorveteInteractable
{
    [Header("Interação")]
    [SerializeField] private float interactionRadius = 2.2f;
    [SerializeField] private string promptMessage = "[E] Pegar Sorvete";

    public bool PlayerInRange { get; private set; }
    public event Action<SorvetePlayerController> OnCartInteracted;

    private CircleCollider2D triggerZone;
    private GameObject promptObj;
    private TextMesh promptText;
    private Vector3 baseScale;
    private float pulseTimer;

    private void Awake()
    {
        baseScale = transform.localScale;
        EnsureStationaryBody();
        SetupTriggerZone();
        CreatePromptVisual();
    }

    private void EnsureStationaryBody()
    {
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Static;
        }
    }

    private void SetupTriggerZone()
    {
        CircleCollider2D[] circles = GetComponents<CircleCollider2D>();
        foreach (CircleCollider2D c in circles)
        {
            if (c.isTrigger)
            {
                triggerZone = c;
                break;
            }
        }

        if (triggerZone == null)
            triggerZone = gameObject.AddComponent<CircleCollider2D>();

        triggerZone.isTrigger = true;
        triggerZone.radius = interactionRadius;
    }

    private void CreatePromptVisual()
    {
        Transform existing = transform.Find("CartInteractPrompt");
        if (existing != null)
        {
            promptObj = existing.gameObject;
            promptText = promptObj.GetComponent<TextMesh>();
            promptObj.SetActive(false);
            return;
        }

        promptObj = new GameObject("CartInteractPrompt");
        promptObj.transform.SetParent(transform, false);
        promptObj.transform.localPosition = new Vector3(0f, 1.45f, 0f);

        promptText = promptObj.AddComponent<TextMesh>();
        promptText.text = promptMessage;
        promptText.fontSize = 28;
        promptText.characterSize = 0.08f;
        promptText.anchor = TextAnchor.MiddleCenter;
        promptText.alignment = TextAlignment.Center;
        promptText.color = new Color(0.24f, 0.12f, 0.34f, 1f);

        MeshRenderer mr = promptObj.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sortingLayerName = "PropsAndVehicles";
            mr.sortingOrder = 25;
        }

        promptObj.SetActive(false);
    }

    private void Update()
    {
        if (pulseTimer > 0f)
        {
            pulseTimer -= Time.deltaTime;
            float s = 1f + Mathf.Sin(pulseTimer * 24f) * 0.05f;
            transform.localScale = baseScale * s;
            if (pulseTimer <= 0f) transform.localScale = baseScale;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        SorvetePlayerController player = other.GetComponent<SorvetePlayerController>();
        if (player == null) return;

        PlayerInRange = true;
        player.RegisterInteractable(this, transform);
        if (promptObj != null) promptObj.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        SorvetePlayerController player = other.GetComponent<SorvetePlayerController>();
        if (player == null) return;

        PlayerInRange = false;
        player.UnregisterInteractable(this);
        if (promptObj != null) promptObj.SetActive(false);
    }

    public string GetInteractPrompt() => promptMessage;

    public void Interact(SorvetePlayerController player)
    {
        pulseTimer = 0.25f;
        Debug.Log("[IceCreamCartStation] Interação com o carrinho parado realizada por " + player.name);
        OnCartInteracted?.Invoke(player);
    }
}
