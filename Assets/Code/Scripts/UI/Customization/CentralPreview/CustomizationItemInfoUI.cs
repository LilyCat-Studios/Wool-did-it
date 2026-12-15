using TMPro;
using UnityEngine;

public class CustomizationItemInfoUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text _itemNameText;
    [SerializeField] private TMP_Text _itemCostText;
    [SerializeField] private TMP_Text _unlockStatusText;

    private SheepCustomisationUnlocks _customisationUnlocks;

    private string _currentItemName;
    private string _currentItemId;
    private int _currentItemCost;
    private bool _hasItem;

    // Connect the unlock system to the UI.
    public void SetUnlockSystem(SheepCustomisationUnlocks unlocks)
    {
        _customisationUnlocks = unlocks;

        Debug.Log(
            "UI received unlock system. Instance: " +
            (_customisationUnlocks != null
                ? _customisationUnlocks.GetInstanceID().ToString()
                : "NULL"),
            this
        );

        // Refresh the item if one is already selected.
        if (_hasItem)
        {
            RefreshItem();
        }
    }

    // Store the selected item's information.
    public void UpdateItem(string itemName, string itemId, int itemCost)
    {
        _currentItemName = itemName;
        _currentItemId = itemId;
        _currentItemCost = itemCost;
        _hasItem = true;

        RefreshItem();
    }

    // Update the UI with the current item information and unlock status.
    private void RefreshItem()
    {
        if (!_hasItem)
            return;

        if (_itemNameText != null)
            _itemNameText.text = _currentItemName;

        if (_itemCostText != null)
            _itemCostText.text = _currentItemCost + " points";

        if (_customisationUnlocks == null)
            return;

        bool isUnlocked =
            _customisationUnlocks.IsUnlocked(_currentItemId);

        if (_unlockStatusText != null)
        {
            _unlockStatusText.text =
                isUnlocked ? "Unlocked" : "Locked";
        }

        Debug.Log(
            "UI checking item: " + _currentItemId +
            " | Is unlocked: " + isUnlocked,
            this
        );
    }

    // Clear the item information from the UI.
    public void ClearItem()
    {
        _hasItem = false;

        _currentItemName = "";
        _currentItemId = "";
        _currentItemCost = 0;

        if (_itemNameText != null)
            _itemNameText.text = "";

        if (_itemCostText != null)
            _itemCostText.text = "";

        if (_unlockStatusText != null)
            _unlockStatusText.text = "";
    }
}