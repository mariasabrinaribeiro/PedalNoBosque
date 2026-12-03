using UnityEngine;

/// <summary>
/// Sabores disponíveis para a casquinha no jogo do carrinho de sorvete.
/// </summary>
public enum IceCreamFlavor
{
    Morango = 0,
    Chocolate = 1,
    Baunilha = 2,
    Menta = 3
}

public static class IceCreamFlavorExtensions
{
    public static string ToDisplayName(this IceCreamFlavor flavor)
    {
        switch (flavor)
        {
            case IceCreamFlavor.Morango: return "Morango";
            case IceCreamFlavor.Chocolate: return "Chocolate";
            case IceCreamFlavor.Baunilha: return "Baunilha";
            case IceCreamFlavor.Menta: return "Menta";
            default: return flavor.ToString();
        }
    }

    public static Color ToColor(this IceCreamFlavor flavor)
    {
        switch (flavor)
        {
            case IceCreamFlavor.Morango: return new Color(1.00f, 0.48f, 0.72f, 1f);
            case IceCreamFlavor.Chocolate: return new Color(0.45f, 0.27f, 0.19f, 1f);
            case IceCreamFlavor.Baunilha: return new Color(1.00f, 0.93f, 0.72f, 1f);
            case IceCreamFlavor.Menta: return new Color(0.52f, 0.90f, 0.73f, 1f);
            default: return Color.white;
        }
    }
}
