using UnityEngine;
using PurrNet;

public class PlayerPointsNetworkInitializer : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerPoints _playerPoints;
    [SerializeField] private SheepCustomisationUnlocks _customisationUnlocks;

    protected override void OnSpawned(bool asServer)
    {
        // Alleen de lokale eigenaar initialiseert zijn eigen opslag.
        if (asServer || !isOwner)
            return;

        InitializeLocalPlayer();
    }

    private void InitializeLocalPlayer()
    {
        if (_playerPoints == null || _customisationUnlocks == null)
        {
            Debug.LogError(
                "Player progression references are missing!",
                this
            );
            return;
        }

        if (LocalPlayerIdentity.Instance == null)
        {
            Debug.LogError(
                "LocalPlayerIdentity was not found!",
                this
            );
            return;
        }

        string playerId = LocalPlayerIdentity.Instance.PlayerId;

        if (string.IsNullOrWhiteSpace(playerId))
        {
            Debug.LogError("Local Player ID is empty!", this);
            return;
        }

        // Eerst punten laden, daarna unlocks.
        _playerPoints.Initialize(playerId);
        _customisationUnlocks.Initialize(playerId);

        Debug.Log($"Player progression initialized: {playerId}");
    }
}