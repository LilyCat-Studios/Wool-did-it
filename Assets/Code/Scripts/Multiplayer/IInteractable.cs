public interface IInteractable
{
    int InteractionPriority { get; }
    void Interact(PlayerInteractor player);

    // 0 = instant. Anything above 0 = must hold the button this many seconds.
    float HoldDuration => 0f;

    // If true, releasing before the hold completes calls Interact() (tap),
    // and a completed hold calls InteractHold() instead.
    bool InteractOnTap => false;

    // Called when the hold completes. Defaults to Interact() so existing
    // hold-only objects behave exactly as before.
    void InteractHold(PlayerInteractor player) => Interact(player);


    void OnHoldProgress(float progress, bool showUI) { }
    void OnHoldCancelled() { }
}
