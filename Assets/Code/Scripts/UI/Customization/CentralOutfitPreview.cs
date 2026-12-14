using UnityEngine;

public class CentralOutfitPreview : MonoBehaviour
{
    [Header("Central Sheep Customisers")]
    [SerializeField] private SheepHatCustomiser _hatCustomiser;
    [SerializeField] private SheepSkinCustomiser _skinCustomiser;
    [SerializeField] private SheepNeckAccessoryCustomiser _neckAccessoryCustomiser;
    [SerializeField] private SheepWoolAdornmentCustomiser _woolAdornmentCustomiser;

    public void SetHat(int selectedIndex)
    {
        if (_hatCustomiser == null)
        {
            Debug.LogError("Central Hat Customiser is not assigned!", this);
            return;
        }

        _hatCustomiser.SelectHat(selectedIndex);
        Debug.Log("Central preview hat updated: " + selectedIndex);
    }

    public void SetWoolColor(Material woolMaterial)
    {
        if (_skinCustomiser == null)
        {
            Debug.LogError("Central Skin Customiser is not assigned!", this);
            return;
        }

        if (woolMaterial == null)
        {
            Debug.LogWarning("Selected wool material is null!", this);
            return;
        }

        _skinCustomiser.SetWoolMaterial(woolMaterial);
        Debug.Log("Central preview wool color updated!");
    }

    public void SetNeckAccessory(int selectedIndex)
    {
        if (_neckAccessoryCustomiser == null)
        {
            Debug.LogError("Central Neck Accessory Customiser is not assigned!", this);
            return;
        }

        _neckAccessoryCustomiser.SelectAccessory(selectedIndex);
        Debug.Log("Central preview neck accessory updated: " + selectedIndex);
    }

    public void SetWoolAdornment(int selectedIndex)
    {
        if (_woolAdornmentCustomiser == null)
        {
            Debug.LogError("Central Wool Adornment Customiser is not assigned!", this);
            return;
        }

        _woolAdornmentCustomiser.SelectAdornment(selectedIndex);
        Debug.Log("Central preview wool adornment updated: " + selectedIndex);
    }
}