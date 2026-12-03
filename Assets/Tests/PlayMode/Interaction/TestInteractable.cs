using UnityEngine;

/// <summary>
/// Minimal IInteractable for tests. Records how often and by whom it was interacted with.
/// </summary>
public class TestInteractable : MonoBehaviour, IInteractable
{
    public int Priority;

    public int InteractionPriority => Priority;
    public int InteractCount { get; private set; }
    public PlayerInteractor LastPlayer { get; private set; }

    public void Interact(PlayerInteractor player)
    {
        InteractCount++;
        LastPlayer = player;
    }
}