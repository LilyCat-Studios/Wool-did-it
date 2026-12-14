using UnityEngine;

public class ShopUIInitializer : MonoBehaviour
{
    [Header("Shop UI References")]
    [SerializeField] private CustomizationItemInfoUI[] _shopInfoUIs;

    public void InitializeShopUIs(SheepCustomisationUnlocks unlocks)
    {
        foreach (CustomizationItemInfoUI shopUI in _shopInfoUIs)
        {
            if (shopUI != null)
            {
                shopUI.SetUnlockSystem(unlocks);
            }
        }
    }
}