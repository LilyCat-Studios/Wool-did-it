using PurrNet;
using UnityEngine;

public class EggManager : MonoBehaviour
{
    [Header("Egg Settings")]
    [SerializeField] private int _maxActiveEggCount = 20;

    [Header("Chicken Settings")]
    [SerializeField] private float _angerRadius = 10f;

    public int ActiveEggCount => _activeEggCount;
    public int TotalEggCount => _totalEggCount;
    public int MaxActiveEggCount => _maxActiveEggCount;

    private int _activeEggCount;
    private int _totalEggCount;

    public bool CanRegisterEgg()
    {
        return _activeEggCount < _maxActiveEggCount;
    }

    public void RegisterEgg()
    {
        if (!CanRegisterEgg())
            return;

        _activeEggCount++;
        _totalEggCount++;

        Debug.Log($"Active eggs: {_activeEggCount} | Total laid: {_totalEggCount}");
    }

    public void HandleEggStepped(Vector3 eggPosition, Transform player)
    {
        if (!player)
            return;

        if (_activeEggCount > 0)
            _activeEggCount--;

        Debug.Log($"Active eggs: {_activeEggCount}");

        ChickenAI[] chickens = FindObjectsByType<ChickenAI>(FindObjectsSortMode.None);

        // Get the PurrNet NetworkIdentity from the player.
        NetworkIdentity playerIdentity = player.GetComponentInParent<NetworkIdentity>();
        if (playerIdentity == null || !playerIdentity.owner.HasValue)
        {
            Debug.LogWarning("Could not retrieve the player's PurrNet PlayerID.");
            return;
        }
        string playerId = playerIdentity.owner.Value.ToString();
        
        // Register the destroyed egg in the GameManager.
        GameManager.Instance.RegisterEggDestroyed(playerId);
        
        foreach (ChickenAI chicken in chickens)
        {
            float distance = Vector3.Distance(eggPosition, chicken.transform.position);

            if (distance <= _angerRadius)
                chicken.BecomeAngry(player);
        }
    }
}