/// <summary>
/// Contrato comum para estações interativas (carrinho parado, florista, etc.).
/// </summary>
public interface ISorveteInteractable
{
    string GetInteractPrompt();
    void Interact(SorvetePlayerController player);
}
