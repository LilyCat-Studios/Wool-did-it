public interface IInteractable
{
    int InteractionPriority { get; }
    void Interact(PlayerInteractor player);

    // 0 = instant. Anything above 0 = must hold the button this many seconds.
    float HoldDuration => 0f;

    void OnHoldProgress(float progress) { }
    void OnHoldCancelled() { }
}
