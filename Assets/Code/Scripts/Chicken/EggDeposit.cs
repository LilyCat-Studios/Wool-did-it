using PurrNet;
using UnityEngine;

public class EggDeposit : NetworkBehaviour, IInteractable
{
    private SyncVar<int> _eggCount = new(0);

    
    public int InteractionPriority { get; }
    public void Interact(PlayerInteractor player)
    {
        if (player._activeHoldTarget is Basket basket)
        {
            _eggCount.value += basket.DepositEggs();
            Debug.Log("Egg deposit " + _eggCount.value);
        }
    }
}
