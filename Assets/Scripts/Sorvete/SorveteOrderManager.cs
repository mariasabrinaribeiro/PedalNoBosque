using System;
using UnityEngine;

/// <summary>
/// Gerencia o fluxo real do jogo do carrinho de sorvete:
/// Pedido da florista -> Escolha do sabor no carrinho -> Entrega da casquinha.
/// Substitui a coleta/entrega genérica por colisão e pontuações de 250k/1M.
/// </summary>
public class SorveteOrderManager : MonoBehaviour
{
    public static SorveteOrderManager Instance { get; private set; }

    [Header("Pontuação")]
    [SerializeField] private int pointsPerDelivery = 100;

    public IceCreamFlavor RequestedFlavor { get; private set; }
    public bool HasOrder { get; private set; }
    public bool HasCone { get; private set; }
    public IceCreamFlavor HeldFlavor { get; private set; }
    public int Score { get; private set; }
    public int DeliveriesCompleted { get; private set; }

    public event Action<IceCreamFlavor> OnOrderChanged;
    public event Action<bool, IceCreamFlavor> OnHeldConeChanged;
    public event Action<int, int> OnScoreChanged;
    public event Action<string, bool> OnDeliveryFeedback;

    private FlavorSelectionUI flavorUI;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        flavorUI = GetComponent<FlavorSelectionUI>();
    }

    private void Start()
    {
        IceCreamCartStation cart = FindObjectOfType<IceCreamCartStation>();
        if (cart != null)
        {
            cart.OnCartInteracted += HandleCartInteracted;
        }

        GenerateNextOrder();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void GenerateNextOrder()
    {
        IceCreamFlavor previous = RequestedFlavor;
        int count = Enum.GetValues(typeof(IceCreamFlavor)).Length;
        IceCreamFlavor next = (IceCreamFlavor)UnityEngine.Random.Range(0, count);
        if (HasOrder && count > 1 && next == previous)
        {
            next = (IceCreamFlavor)(((int)previous + 1) % count);
        }

        RequestedFlavor = next;
        HasOrder = true;
        OnOrderChanged?.Invoke(RequestedFlavor);
    }

    public void HandleCartInteracted(SorvetePlayerController player)
    {
        if (flavorUI == null) flavorUI = GetComponent<FlavorSelectionUI>();
        if (flavorUI == null) flavorUI = gameObject.AddComponent<FlavorSelectionUI>();

        flavorUI.Open(player, SelectFlavorFromCart);
    }

    public void SelectFlavorFromCart(IceCreamFlavor chosenFlavor)
    {
        HeldFlavor = chosenFlavor;
        HasCone = true;
        OnHeldConeChanged?.Invoke(true, HeldFlavor);
        OnDeliveryFeedback?.Invoke($"Casquinha de {HeldFlavor.ToDisplayName()} pronta! Leve para a florista.", true);
    }

    public void TryDeliverToFlorist()
    {
        if (!HasOrder)
        {
            GenerateNextOrder();
            OnDeliveryFeedback?.Invoke($"A florista pediu sorvete de {RequestedFlavor.ToDisplayName()}!", true);
            return;
        }

        if (!HasCone)
        {
            OnDeliveryFeedback?.Invoke($"Pedido da florista: {RequestedFlavor.ToDisplayName()}. Vá ao carrinho pegar!", false);
            return;
        }

        if (HeldFlavor == RequestedFlavor)
        {
            HasCone = false;
            Score += pointsPerDelivery;
            DeliveriesCompleted++;

            OnHeldConeChanged?.Invoke(false, HeldFlavor);
            OnScoreChanged?.Invoke(Score, DeliveriesCompleted);
            OnDeliveryFeedback?.Invoke($"Entrega perfeita de {RequestedFlavor.ToDisplayName()}! +{pointsPerDelivery} pts", true);

            GenerateNextOrder();
        }
        else
        {
            OnDeliveryFeedback?.Invoke(
                $"Ops! Ela pediu {RequestedFlavor.ToDisplayName()}, não {HeldFlavor.ToDisplayName()}. Troque no carrinho.",
                false);
        }
    }
}
