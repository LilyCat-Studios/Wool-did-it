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

    public bool IsUnlocked(string itemId)
    {

        return _unlockedItemIds.Contains(itemId);
    }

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
    
    foreach (string itemId in itemIds)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            continue;
    }
    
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

    private void AddUnlockedItem(string itemId)
    {
        if (string.IsNullOrEmpty(itemId))
            return;

        if (!_unlockedItemIds.Contains(itemId))
            _unlockedItemIds.Add(itemId);
    }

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

        if (matchingItems != 1 || itemCost < 0)
        {
            Debug.LogWarning(
                $"Invalid or duplicate item ID: {itemId}",
                this
            );

            return -1;
        }

        return itemCost;
    }
    public int GetUnlockCost(string itemId)
    {
        return GetItemCost(itemId);
    }
    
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
