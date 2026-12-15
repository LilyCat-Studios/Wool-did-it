using TMPro;
using UnityEngine;

public class OutfitItemRowUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text _itemNameText;
    [SerializeField] private TMP_Text _itemPriceText;

    public void SetItem(string itemName, int itemPrice)
    {
        _itemNameText.text = itemName;
        _itemPriceText.text = itemPrice + " Points";
    }
}