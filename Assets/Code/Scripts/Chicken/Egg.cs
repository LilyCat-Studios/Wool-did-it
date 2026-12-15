using PurrNet;
using UnityEngine;

public class Egg : NetworkBehaviour, IInteractable
{
    private EggManager _eggManager;
    private bool _hasBeenTriggered;

    public bool CanBePickedUp => !_hasBeenTriggered;

    public void Initialize(EggManager eggManager)
    {
        _eggManager = eggManager;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_hasBeenTriggered)
            return;

        if (!other.CompareTag("Player"))
            return;

        if (_eggManager == null)
        {
            Debug.LogError("EggManager reference is missing!");
            return;
        }

        _hasBeenTriggered = true;

        _eggManager.HandleEggStepped(
            transform.position,
            other.transform
        );

        Destroy(gameObject);
    }

    public int InteractionPriority { get; }
    public void Interact(PlayerInteractor player)
    {
        if (player != null && player._activeHoldTarget is Basket basket)
            player.Sheep.RequestCollectEgg(basket, this);
    }

    internal bool PickUpServer()
    {
        if (!isServer || !CanBePickedUp)
            return false;

        _hasBeenTriggered = true;
        if (_eggManager != null)
            _eggManager.HandleEggPickUp();
        else
            Debug.LogError("EggManager reference is missing!");

        Destroy(gameObject);
        return true;
    }
}