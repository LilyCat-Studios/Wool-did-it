using UnityEngine;

public class ShopUIInitializer : MonoBehaviour
{
    [Header("Shop UI References")]
    [SerializeField] private CustomizationItemInfoUI[] _shopInfoUIs;

    [Header("Outfit Purchase UI")]
    [SerializeField] private OutfitPurchaseUI[] _outfitPurchaseUIs;

    public void InitializeShopUIs(SheepCustomisationUnlocks unlocks)
    {
        if (unlocks == null)
        {
            Debug.LogError(
                "Cannot initialize shop UI: Unlock system is null!",
                this
            );

            return;
        }

        foreach (CustomizationItemInfoUI shopUI in _shopInfoUIs)
        {
            if (shopUI != null)
                shopUI.SetUnlockSystem(unlocks);
        }

        foreach (OutfitPurchaseUI purchaseUI in _outfitPurchaseUIs)
        {
            if (purchaseUI != null)
                purchaseUI.SetUnlockSystem(unlocks);
        }

        Debug.Log("All shop UIs initialized!", this);
    }
}