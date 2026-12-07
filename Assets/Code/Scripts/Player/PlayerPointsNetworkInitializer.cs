using UnityEngine;
using PurrNet;

public class PlayerPointsNetworkInitializer : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerPoints _playerPoints;

    protected override void OnSpawned(bool asServer)
    {
        if (!asServer)
            return;

        if (_playerPoints == null)
        {
            Debug.LogError("PlayerPoints reference is missing!", this);
            return;
        }

        if (!owner.HasValue)
        {
            Debug.LogError("Player has no network owner!", this);
            return;
        }

        string playerId = owner.Value.ToString();

        _playerPoints.Initialize(playerId);

        Debug.Log($"Initialized PlayerPoints for player: {playerId}");
    }
}