using PurrNet;
using UnityEngine;

public class Egg : NetworkBehaviour, IInteractable
{
    private EggManager _eggManager;
    private bool _hasBeenTriggered;

    public void Initialize(EggManager eggManager)
    {
        _eggManager = eggManager;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isSpawned && !isServer)
            return;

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

        DespawnServer();
    }

    public int InteractionPriority { get; }
    public void Interact(PlayerInteractor player)
    {
        if (player != null && player._activeHoldTarget is Basket && player.Sheep != null)
            player.Sheep.RequestCollectEgg(this);
    }

    internal void DespawnServer()
    {
        if (isSpawned)
        {
            if (!isServer)
                return;

            GetComponent<NetworkIdentity>().Despawn();
            return;
        }

        Destroy(gameObject);
    }

    internal void HandlePickupServer()
    {
        if (isSpawned && !isServer)
            return;

        if (_eggManager == null)
        {
            Debug.LogError("EggManager reference is missing!");
            return;
        }

        _eggManager.HandleEggPickUp(this);
    }
}