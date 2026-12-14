using TMPro;
using UnityEngine;

public class CustomizationItemInfoUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text _itemNameText;
    [SerializeField] private TMP_Text _itemCostText;
    [SerializeField] private TMP_Text _unlockStatusText;

    private SheepCustomisationUnlocks _customisationUnlocks;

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
    }

    public void UpdateItem(string itemName, string itemId, int itemCost)
    {
        if (_itemNameText != null)
            _itemNameText.text = itemName;

        if (_itemCostText != null)
            _itemCostText.text = itemCost + " points";

        if (_customisationUnlocks == null)
        {
            Debug.LogWarning(
                "Customisation Unlocks reference is missing!",
                this
            );
            return;
        }

        bool isUnlocked = _customisationUnlocks.IsUnlocked(itemId);

        if (_unlockStatusText != null)
            _unlockStatusText.text = isUnlocked ? "Unlocked" : "Locked";

        Debug.Log(
            "UI checking item: " + itemId +
            " | Instance: " + _customisationUnlocks.GetInstanceID() +
            " | Is unlocked: " + isUnlocked,
            this
        );
    }

    public void ClearItem()
    {
        if (_itemNameText != null)
            _itemNameText.text = "";

        if (_itemCostText != null)
            _itemCostText.text = "";

        if (_unlockStatusText != null)
            _unlockStatusText.text = "";
    }
}