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

        SaveUnlockedItems();

        Debug.Log(
            $"Initialized unlocks for player {playerId}. " +
            $"Unlocked items: {_unlockedItemIds.Count}"
        );
    }

    public bool IsUnlocked(string itemId)
    {
        if (!_isInitialized || string.IsNullOrEmpty(itemId))
            return false;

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
        if (_availableSkins != null)
        {
            foreach (SheepSkinData skin in _availableSkins)
            {
                if (skin == null || skin.UnlockCost != 0)
                    continue;

                AddUnlockedItem(skin.SkinId);
            }
        }

        if (_availableHats != null)
        {
            foreach (SheepHatData hat in _availableHats)
            {
                if (hat == null || hat.UnlockCost != 0)
                    continue;

                AddUnlockedItem(hat.HatId);
            }
        }

        if (_availableNeckAccessories != null)
        {
            foreach (SheepNeckAccessoryData accessory in _availableNeckAccessories)
            {
                if (accessory == null || accessory.UnlockCost != 0)
                    continue;

                AddUnlockedItem(accessory.AccessoryId);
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
