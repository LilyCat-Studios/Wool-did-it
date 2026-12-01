// public class Clue : NetworkBehaviour, IInteractable
// {
//     public int InteractionPriority => 0;

//     public void Interact(PlayerInteractor player)
//     {
//         if (Data.isMovable)
//             player.Sheep.RequestPickupClue(this);
//         else if (Data.canBeDestroyed)
//             player.Sheep.RequestDestroyClue(this);
//         else
//             player.Sheep.RequestCheckClue(this);
//     }
// }