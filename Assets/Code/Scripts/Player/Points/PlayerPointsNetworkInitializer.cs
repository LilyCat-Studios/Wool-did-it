using UnityEngine;
using PurrNet;

public class PlayerPointsNetworkInitializer : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerPoints _playerPoints;
    [SerializeField] private SheepCustomisationUnlocks _customisationUnlocks;

    private bool _hasInitializedLocalPlayer;
    private ShopUIInitializer _shopUIInitializer;

    protected override void OnSpawned(bool asServer)
    {
        if (!isOwner)
            return;

        if (_hasInitializedLocalPlayer)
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

        _playerPoints.Initialize(playerId);

        if (!_playerPoints.IsInitialized)
        {
            Debug.LogError(
                "PlayerPoints initialization failed!",
                this
            );
            return;
        }

        _customisationUnlocks.Initialize(playerId);
        _shopUIInitializer = FindFirstObjectByType<ShopUIInitializer>();

        if (_shopUIInitializer != null)
        {
            _shopUIInitializer.InitializeShopUIs(_customisationUnlocks);
        }
        else
        {
            Debug.LogError("ShopUIInitializer was not found in the scene!");
        }
        

        _hasInitializedLocalPlayer = true;

        Debug.Log(
            $"Player progression initialized. " +
            $"Player ID: {playerId}, " +
            $"Points: {_playerPoints.CurrentPoints}",
            this
        );
    }
}