
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;

public class SheepCustomisationUnlocks : MonoBehaviour
{
    [Header("Available Items")]
    [SerializeField] private SheepSkinData[] _availableSkins;
    [SerializeField] private SheepHatData[] _availableHats;
    [SerializeField] private SheepNeckAccessoryData[] _availableNeckAccessories;
    [SerializeField] private SheepWoolAdornmentData[] _availableWoolAdornments;

    private readonly List<string> _unlockedItemIds = new();

    private string _playerId;
    private bool _isInitialized;

    // Creates a unique save path for each player.
    private string SavePath
    {
        get
        {
            string safeId = Convert.ToBase64String(
                Encoding.UTF8.GetBytes(_playerId))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

            return Path.Combine(
                Application.persistentDataPath,
                "PlayerUnlocks_" + safeId + ".json"
            );
        }
    }

    [Serializable]
    private class UnlockSaveData
    {
        public string[] ItemIds;
    }

    // Initializes the player's unlock data.
    public void Initialize(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
        {
            Debug.LogError("Player ID cannot be empty.", this);
            return;
        }

        if (_isInitialized && _playerId == playerId)
            return;

        _playerId = playerId;
        _isInitialized = true;

        _unlockedItemIds.Clear();

        LoadUnlockedItems();
        UnlockFreeItems();

        Debug.Log(
            "INITIALIZED UNLOCKS INSTANCE: " + GetInstanceID() +
            " | No Hat unlocked: " + IsUnlocked("hat_none")
        );

        SaveUnlockedItems();

        Debug.Log(
            $"Initialized unlocks for player {playerId}. " +
            $"Unlocked items: {_unlockedItemIds.Count}"
        );
    }

    // Checks whether an item is unlocked.
    public bool IsUnlocked(string itemId)
    {
        return _unlockedItemIds.Contains(itemId);
    }

    // Requests to unlock a specific item.
    public void RequestUnlockSkin(string skinId)
    {
        TryUnlockItem(skinId);
    }

    public void RequestUnlockHat(string hatId)
    {
        TryUnlockItem(hatId);
    }

    public void RequestUnlockNeckAccessory(string accessoryId)
    {
        TryUnlockItem(accessoryId);
    }

    public void RequestUnlockWoolAdornment(string adornmentId)
    {
        TryUnlockItem(adornmentId);
    }

    // Purchases all selected outfit items in one transaction.
    public bool TryPurchaseOutfit(
        string hatId,
        string skinId,
        string neckAccessoryId,
        string woolAdornmentId)
    {
        if (!_isInitialized)
        {
            Debug.LogError("Unlocks are not initialized!", this);
            return false;
        }

        string[] itemIds =
        {
            hatId,
            skinId,
            neckAccessoryId,
            woolAdornmentId
        };

        int totalCost = 0;
        List<string> itemsToUnlock = new List<string>();

        foreach (string itemId in itemIds)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                continue;

            if (itemsToUnlock.Contains(itemId))
                continue;

            if (IsUnlocked(itemId))
                continue;

            int cost = GetItemCost(itemId);

            if (cost < 0)
            {
                Debug.LogError("Unknown or duplicate item ID: " + itemId, this);
                return false;
            }

            totalCost += cost;
            itemsToUnlock.Add(itemId);
        }

        // No purchase is needed if everything is already unlocked.
        if (itemsToUnlock.Count == 0)
        {
            Debug.Log("The complete outfit is already unlocked!");
            return true;
        }

        PlayerPoints playerPoints = GetComponent<PlayerPoints>();

        if (playerPoints == null || !playerPoints.IsInitialized)
        {
            Debug.LogError("PlayerPoints is not initialized!", this);
            return false;
        }

        // Checks whether the player can afford the complete outfit.
        if (totalCost > 0 &&
            !playerPoints.TrySpendPoints(totalCost))
        {
            Debug.Log("Not enough points for the complete outfit!");
            return false;
        }

        foreach (string itemId in itemsToUnlock)
        {
            _unlockedItemIds.Add(itemId);
        }

        // Reverts the purchase if saving fails.
        if (!SaveUnlockedItems())
        {
            foreach (string itemId in itemsToUnlock)
            {
                _unlockedItemIds.Remove(itemId);
            }

            if (totalCost > 0)
                playerPoints.TryAddPoints(totalCost);

            Debug.LogError("Outfit purchase failed. Changes were reverted!", this);
            return false;
        }

        Debug.Log(
            $"Complete outfit purchased! Items: {itemsToUnlock.Count}, " +
            $"Total cost: {totalCost}"
        );

        return true;
    }

    // Handles the purchase of a single item.
    private void TryUnlockItem(string itemId)
    {
        if (!_isInitialized)
        {
            Debug.LogError("Unlocks are not initialized!", this);
            return;
        }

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

        PlayerPoints playerPoints = GetComponent<PlayerPoints>();

        if (playerPoints == null || !playerPoints.IsInitialized)
        {
            Debug.LogError("PlayerPoints is not initialized!", this);
            return;
        }

        if (unlockCost > 0 &&
            !playerPoints.TrySpendPoints(unlockCost))
        {
            Debug.Log("Not enough points to unlock: " + itemId);
            return;
        }

        _unlockedItemIds.Add(itemId);

        // Refunds the points if saving fails.
        if (!SaveUnlockedItems())
        {
            _unlockedItemIds.Remove(itemId);

            if (unlockCost > 0)
                playerPoints.TryAddPoints(unlockCost);

            Debug.LogError($"Failed to save unlock: {itemId}", this);
            return;
        }

        Debug.Log($"Successfully unlocked: {itemId}");
    }

    // Automatically unlocks all items with a cost of zero.
    private void UnlockFreeItems()
    {
        foreach (SheepHatData item in _availableHats)
        {
            if (item != null && item.UnlockCost == 0)
                AddUnlockedItem(item.HatId);
        }

        foreach (SheepSkinData item in _availableSkins)
        {
            if (item != null && item.UnlockCost == 0)
                AddUnlockedItem(item.SkinId);
        }

        foreach (SheepNeckAccessoryData item in _availableNeckAccessories)
        {
            if (item != null && item.UnlockCost == 0)
                AddUnlockedItem(item.AccessoryId);
        }

        foreach (SheepWoolAdornmentData item in _availableWoolAdornments)
        {
            if (item != null && item.UnlockCost == 0)
                AddUnlockedItem(item.AdornmentId);
        }

        // Logs the available hats for debugging.
        foreach (SheepHatData item in _availableHats)
        {
            if (item == null)
                continue;

            Debug.Log(
                "Checking hat: " + item.HatName +
                " | ID: " + item.HatId +
                " | Cost: " + item.UnlockCost
            );

            if (item.UnlockCost == 0)
            {
                AddUnlockedItem(item.HatId);
                Debug.Log("FREE HAT UNLOCKED: " + item.HatId);
            }
        }
    }

    // Adds an item without creating duplicate entries.
    private void AddUnlockedItem(string itemId)
    {
        if (string.IsNullOrEmpty(itemId))
            return;

        if (!_unlockedItemIds.Contains(itemId))
            _unlockedItemIds.Add(itemId);
    }

    // Finds the price of an item using its ID.
    private int GetItemCost(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            return -1;

        int matchingItems = 0;
        int itemCost = -1;

        if (_availableSkins != null)
        {
            foreach (SheepSkinData skin in _availableSkins)
            {
                if (skin == null || skin.SkinId != itemId)
                    continue;

                matchingItems++;
                itemCost = skin.UnlockCost;
            }
        }

        if (_availableHats != null)
        {
            foreach (SheepHatData hat in _availableHats)
            {
                if (hat == null || hat.HatId != itemId)
                    continue;

                matchingItems++;
                itemCost = hat.UnlockCost;
            }
        }

        if (_availableNeckAccessories != null)
        {
            foreach (SheepNeckAccessoryData accessory in _availableNeckAccessories)
            {
                if (accessory == null || accessory.AccessoryId != itemId)
                    continue;

                matchingItems++;
                itemCost = accessory.UnlockCost;
            }
        }

        if (_availableWoolAdornments != null)
        {
            foreach (SheepWoolAdornmentData adornment in _availableWoolAdornments)
            {
                if (adornment == null || adornment.AdornmentId != itemId)
                    continue;

                matchingItems++;
                itemCost = adornment.UnlockCost;
            }
        }

        // Each item ID must belong to exactly one item.
        if (matchingItems != 1 || itemCost < 0)
        {
            Debug.LogWarning($"Invalid or duplicate item ID: {itemId}", this);
            return -1;
        }

        return itemCost;
    }

    // Returns the unlock cost of an item.
    public int GetUnlockCost(string itemId)
    {
        return GetItemCost(itemId);
    }

    // Gets an item's name and price using its ID.
    public bool TryGetItemInfo(
        string itemId,
        out string itemName,
        out int itemCost)
    {
        itemName = "";
        itemCost = 0;

        foreach (SheepHatData item in _availableHats)
        {
            if (item.HatId == itemId)
            {
                itemName = item.HatName;
                itemCost = item.UnlockCost;
                return true;
            }
        }

        foreach (SheepSkinData item in _availableSkins)
        {
            if (item.SkinId == itemId)
            {
                itemName = item.SkinName;
                itemCost = item.UnlockCost;
                return true;
            }
        }

        foreach (SheepNeckAccessoryData item in _availableNeckAccessories)
        {
            if (item.AccessoryId == itemId)
            {
                itemName = item.AccessoryName;
                itemCost = item.UnlockCost;
                return true;
            }
        }

        foreach (SheepWoolAdornmentData item in _availableWoolAdornments)
        {
            if (item.AdornmentId == itemId)
            {
                itemName = item.AdornmentName;
                itemCost = item.UnlockCost;
                return true;
            }
        }

        return false;
    }

    // Loads previously unlocked items from the save file.
    private void LoadUnlockedItems()
    {
        if (!File.Exists(SavePath))
            return;

        try
        {
            string json = File.ReadAllText(SavePath);
            UnlockSaveData data =
                JsonUtility.FromJson<UnlockSaveData>(json);

            if (data == null || data.ItemIds == null)
                return;

            foreach (string itemId in data.ItemIds)
                AddUnlockedItem(itemId);

            Debug.Log($"Loaded {_unlockedItemIds.Count} unlocked items.");
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Failed to load unlocks: {exception.Message}",
                this
            );
        }
    }

    // Saves all unlocked item IDs to the player's save file.
    private bool SaveUnlockedItems()
    {
        try
        {
            UnlockSaveData data = new UnlockSaveData
            {
                ItemIds = _unlockedItemIds.ToArray()
            };

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SavePath, json);

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Failed to save unlocks: {exception.Message}",
                this
            );

            return false;
        }
    }
}
