using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class OutfitPurchaseUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CentralOutfitPreview _centralPreview;
    [SerializeField] private SheepCustomisationUnlocks _unlockSystem;

    [Header("UI")]
    [SerializeField] private Transform _itemsContent;
    [SerializeField] private OutfitItemRowUI _itemRowPrefab;
    [SerializeField] private TMP_Text _totalPriceText;
    [SerializeField] private TMP_Text _feedbackText;
    [SerializeField] private TMP_Text _currentPoints;

    [Header("Wear Outfit")]
    [SerializeField] private SheepOutfitNetwork _outfitNetwork;
    [SerializeField] private TMP_Text _wearFeedbackText;

    private readonly List<GameObject> _createdRows = new();

    // Subscribe to outfit changes and refresh the UI when enabled.
    private void OnEnable()
    {
        if (_centralPreview != null)
            _centralPreview.OnOutfitChanged += RefreshItems;

        RefreshItems();
        ClearFeedback();
    }

    // Unsubscribe from outfit changes when disabled.
    private void OnDisable()
    {
        if (_centralPreview != null)
            _centralPreview.OnOutfitChanged -= RefreshItems;
    }

    // Connect the unlock system and refresh the displayed items.
    public void SetUnlockSystem(SheepCustomisationUnlocks unlocks)
    {
        if (unlocks == null)
        {
            Debug.LogError("Cannot set Unlock System: reference is null!", this);
            return;
        }

        _unlockSystem = unlocks;

        Debug.Log("OutfitPurchaseUI received initialized Unlock System!", this);

        RefreshItems();
    }

    // Display all selected outfit items that have not been unlocked yet.
    public void RefreshItems()
    {
        if (_centralPreview == null || _unlockSystem == null)
            return;

        ClearItems();

        int totalPrice = 0;

        string[] selectedIds =
        {
            _centralPreview.SelectedHatId,
            _centralPreview.SelectedSkinId,
            _centralPreview.SelectedNeckId,
            _centralPreview.SelectedAdornmentId
        };

        HashSet<string> addedIds = new HashSet<string>();

        foreach (string itemId in selectedIds)
        {
            if (string.IsNullOrEmpty(itemId))
                continue;

            if (!addedIds.Add(itemId))
                continue;

            if (_unlockSystem.IsUnlocked(itemId))
                continue;

            if (!_unlockSystem.TryGetItemInfo(
                itemId, out string itemName, out int itemCost))
                continue;

            OutfitItemRowUI row = Instantiate(
                _itemRowPrefab,
                _itemsContent
            );

            row.SetItem(itemName, itemCost);

            _createdRows.Add(row.gameObject);
            totalPrice += itemCost;
        }

        if (_totalPriceText != null)
            _totalPriceText.text = totalPrice + " Points";

        RefreshCurrentPoints();
    }

    // Purchase all currently selected outfit items.
    public void PurchaseOutfit()
    {
        if (_centralPreview == null || _unlockSystem == null)
        {
            ShowFeedback("Purchase system unavailable!");
            return;
        }

        if (_createdRows.Count == 0)
        {
            ShowFeedback("No items to purchase!");
            return;
        }

        bool success = _unlockSystem.TryPurchaseOutfit(
            _centralPreview.SelectedHatId,
            _centralPreview.SelectedSkinId,
            _centralPreview.SelectedNeckId,
            _centralPreview.SelectedAdornmentId
        );

        if (success)
        {
            ShowFeedback("Outfit purchased successfully!");

            RefreshItems();
        }
        else
        {
            ShowFeedback("Purchase failed! Not enough points or an error occurred.");
        }

        RefreshCurrentPoints();
    }

    // Check whether all selected items are unlocked and equip the outfit.
    public void WearOutfit()
    {
        if (_centralPreview == null || _unlockSystem == null)
        {
            ShowWearFeedback("Outfit system unavailable!");
            return;
        }

        string hatId = _centralPreview.SelectedHatId;
        string skinId = _centralPreview.SelectedSkinId;
        string neckId = _centralPreview.SelectedNeckId;
        string adornmentId = _centralPreview.SelectedAdornmentId;

        string[] selectedIds =
        {
            hatId,
            skinId,
            neckId,
            adornmentId
        };

        foreach (string id in selectedIds)
        {
            if (!string.IsNullOrEmpty(id) && !_unlockSystem.IsUnlocked(id))
            {
                ShowWearFeedback("You haven't unlocked all outfit items!");
                return;
            }
        }

        if (_outfitNetwork == null)
        {
            ShowWearFeedback("Player outfit network not found!");
            return;
        }

        bool success = _outfitNetwork.SetOutfit(
            hatId,
            skinId,
            neckId,
            adornmentId
        );

        if (success)
            ShowWearFeedback("Outfit equipped!");
        else
            ShowWearFeedback("Could not equip outfit!");
    }

    // Connect the local player's outfit network.
    public void SetOutfitNetwork(SheepOutfitNetwork outfitNetwork)
    {
        if (outfitNetwork == null)
        {
            Debug.LogError("Outfit Network is null!", this);
            return;
        }

        if (!outfitNetwork.IsOwner)
        {
            Debug.LogWarning("This is not the local player's outfit network!", this);
            return;
        }

        _outfitNetwork = outfitNetwork;

        Debug.Log("Local player's Outfit Network connected!", this);
    }

    // Display feedback related to equipping an outfit.
    private void ShowWearFeedback(string message)
    {
        if (_wearFeedbackText != null)
            _wearFeedbackText.text = message;
    }

    // Display feedback related to purchasing an outfit.
    private void ShowFeedback(string message)
    {
        if (_feedbackText != null)
            _feedbackText.text = message;
    }

    // Clear the purchase feedback text.
    private void ClearFeedback()
    {
        if (_feedbackText != null)
            _feedbackText.text = "";
    }

    // Remove all previously created item rows.
    private void ClearItems()
    {
        foreach (GameObject row in _createdRows)
        {
            Destroy(row);
        }

        _createdRows.Clear();
    }

    // Update the UI with the player's current points.
    private void RefreshCurrentPoints()
    {
        if (_currentPoints == null || _unlockSystem == null)
            return;

        PlayerPoints points = _unlockSystem.GetComponent<PlayerPoints>();

        if (points == null)
            return;

        _currentPoints.text = points.CurrentPoints + " Points";
    }
}