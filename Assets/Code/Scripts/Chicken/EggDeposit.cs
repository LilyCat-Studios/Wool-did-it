using PurrNet;
using UnityEngine;

public class EggDeposit : NetworkBehaviour, IInteractable
{
    private SyncVar<int> _eggCount = new(0);

    
    public int InteractionPriority { get; }
    public void Interact(PlayerInteractor player)
    {
        if (player != null && player._activeHoldTarget is Basket && player.Sheep != null)
            player.Sheep.RequestDepositEggs(this);
    }

    internal void DepositServer(Basket basket)
    {
        if (!isServer || basket == null)
            return;

        _eggCount.value += basket.DepositEggs();
        Debug.Log("Egg deposit " + _eggCount.value);
    }
}
