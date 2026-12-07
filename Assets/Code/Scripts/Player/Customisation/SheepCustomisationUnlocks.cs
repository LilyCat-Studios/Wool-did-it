
using UnityEngine;
using PurrNet;

public class SheepCustomisationUnlocks : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerPoints _playerPoints;

    [Header("Available Items")]
    [SerializeField] private SheepSkinData[] _availableSkins;
    [SerializeField] private SheepHatData[] _availableHats;

    // Only the server can modify this list.
    private readonly SyncList<string> _unlockedItemIds = new(false);

    public bool IsUnlocked(string itemId)
    {
        if (string.IsNullOrEmpty(itemId))
            return false;

        return _unlockedItemIds.Contains(itemId);
    }

    public void RequestUnlockSkin(string skinId)
    {
        UnlockItemServerRpc(skinId);
    }

    public void RequestUnlockHat(string hatId)
    {
        UnlockItemServerRpc(hatId);
    }

    protected override void OnSpawned(bool asServer)
    {
        if (!asServer)
            return;

        if (_playerPoints == null)
        {
            Debug.LogError("PlayerPoints reference is missing!", this);
            return;
        }

        UnlockFreeItems();
    }

    [ServerRpc]
    private void UnlockItemServerRpc(string itemId)
    {
        if (string.IsNullOrEmpty(itemId))
            return;

        if (IsUnlocked(itemId))
        {
            Debug.Log($"Item already unlocked: {itemId}");
            return;
        }

        int unlockCost = GetItemCost(itemId);

        if (unlockCost < 0)
        {
            Debug.LogWarning($"Unknown item ID: {itemId}");
            return;
        }

        if (unlockCost > 0 && !_playerPoints.TrySpendPoints(unlockCost))
        {
            Debug.Log($"Not enough points for: {itemId}");
            return;
        }

        _unlockedItemIds.Add(itemId);

        Debug.Log($"Successfully unlocked: {itemId}");
    }

    private void UnlockFreeItems()
    {
        foreach (SheepSkinData skin in _availableSkins)
        {
            if (skin == null || skin.UnlockCost != 0)
                continue;

            if (!IsUnlocked(skin.SkinId))
                _unlockedItemIds.Add(skin.SkinId);
        }

        foreach (SheepHatData hat in _availableHats)
        {
            if (hat == null || hat.UnlockCost != 0)
                continue;

            if (!IsUnlocked(hat.HatId))
                _unlockedItemIds.Add(hat.HatId);
        }
    }

    private int GetItemCost(string itemId)
    {
        if (_availableSkins != null)
        {
            foreach (SheepSkinData skin in _availableSkins)
            {
                if (skin != null && skin.SkinId == itemId)
                    return skin.UnlockCost;
            }
        }

        if (_availableHats != null)
        {
            foreach (SheepHatData hat in _availableHats)
            {
                if (hat != null && hat.HatId == itemId)
                    return hat.UnlockCost;
            }
        }

        return -1;
    }
}
