using PurrNet;
using UnityEngine;

public class Clue : NetworkBehaviour, IInteractable
{
    [SerializeField] private ClueBase _clueBase;

    public ClueBase Data => _clueBase;
    public int InteractionPriority => 0;

    public void Interact(PlayerInteractor player)
    {
        if (_clueBase == null || player == null)
        {
            return;
        }

        if (_clueBase.IsMovable)
        {
            player._Sheep.RequestPickupClue(this);
        }
        else if (_clueBase.CanBeDestroyed)
        {
            player._Sheep.RequestDestroyClue(this);
        }
        else
        {
            player._Sheep.RequestCheckClue(this);
        }
    }
}
