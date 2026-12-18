using PurrNet;
using UnityEngine;

public class EggDeposit : NetworkBehaviour, IInteractable
{
    private SyncVar<int> _eggCount = new(0);

    public int EggCount => _eggCount.value;

    public int InteractionPriority { get; }
    public void Interact(PlayerInteractor player)
    {
        if (player == null || player.Sheep == null)
            return;

        if (player._activeHoldTarget is Basket basket)
            player.Sheep.RequestDepositEggs(basket, this);
    }

    internal void AddEggsServer(int eggCount)
    {
        if (!isServer || eggCount <= 0)
            return;

        _eggCount.value += eggCount;
        Debug.Log("There are now " + _eggCount.value + " eggs in the deposit.");
    }
}
