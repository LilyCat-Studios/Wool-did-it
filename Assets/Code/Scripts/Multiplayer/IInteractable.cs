public interface IInteractable
{
    int InteractionPriority { get; }
    void Interact(PlayerInteractor player);
}
