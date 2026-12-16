
using System;
using UnityEngine;

public class CentralOutfitPreview : MonoBehaviour
{
    [Header("Central Sheep Customisers")]
    [SerializeField] private SheepHatCustomiser _hatCustomiser;
    [SerializeField] private SheepSkinCustomiser _skinCustomiser;
    [SerializeField] private SheepNeckAccessoryCustomiser _neckAccessoryCustomiser;
    [SerializeField] private SheepWoolAdornmentCustomiser _woolAdornmentCustomiser;

    private string _selectedSkinId;
    private string _selectedNeckId;
    private string _selectedAdornmentId;

    // Notify listeners when the selected outfit changes.
    public event Action OnOutfitChanged;

    // Get the currently selected item IDs.
    public string SelectedHatId =>
        _hatCustomiser != null ? _hatCustomiser.CurrentHatId : null;

    public string SelectedSkinId => _selectedSkinId;
    public string SelectedNeckId => _selectedNeckId;
    public string SelectedAdornmentId => _selectedAdornmentId;

    // Apply the selected hat to the central preview sheep.
    public void SetHat(int selectedIndex)
    {
        if (_hatCustomiser == null)
            return;

        _hatCustomiser.SelectHat(selectedIndex);
        OnOutfitChanged?.Invoke();
    }

    // Apply both body and wool materials from the selected skin.
    public void SetSkin(SheepSkinData skin)
    {
        if (_skinCustomiser == null || skin == null)
            return;

        _selectedSkinId = skin.SkinId;
        _skinCustomiser.SetSkin(skin);

        OnOutfitChanged?.Invoke();
    }

    // Apply a wool material to the central preview sheep.
    public void SetWoolColor(Material woolMaterial)
    {
        if (_skinCustomiser == null || woolMaterial == null)
            return;

        _skinCustomiser.SetWoolMaterial(woolMaterial);
        OnOutfitChanged?.Invoke();
    }

    // Store the selected skin ID and apply its wool material.
    public void SetWoolColor(string skinId, Material woolMaterial)
    {
        if (_skinCustomiser == null || woolMaterial == null)
            return;

        _selectedSkinId = skinId;
        _skinCustomiser.SetWoolMaterial(woolMaterial);

        OnOutfitChanged?.Invoke();
    }

    // Apply the selected neck accessory and store its ID.
    public void SetNeckAccessory(
        SheepNeckAccessoryData[] accessories,
        int selectedIndex)
    {
        if (_neckAccessoryCustomiser == null)
        {
            Debug.LogError("Central Neck Customiser is missing!", this);
            return;
        }

        if (accessories == null ||
            selectedIndex < 0 ||
            selectedIndex >= accessories.Length ||
            accessories[selectedIndex] == null)
        {
            Debug.LogWarning("Invalid central neck accessory selection!", this);
            return;
        }

        _neckAccessoryCustomiser.SetAccessories(accessories);
        _neckAccessoryCustomiser.SelectAccessory(selectedIndex);

        _selectedNeckId = accessories[selectedIndex].AccessoryId;

        OnOutfitChanged?.Invoke();
    }

    // Apply the selected wool adornment and store its ID.
    public void SetWoolAdornment(
        SheepWoolAdornmentData[] adornments,
        int selectedIndex)
    {
        if (_woolAdornmentCustomiser == null)
        {
            Debug.LogError("Central Wool Adornment Customiser is missing!", this);
            return;
        }

        if (adornments == null ||
            selectedIndex < 0 ||
            selectedIndex >= adornments.Length ||
            adornments[selectedIndex] == null)
        {
            Debug.LogWarning("Invalid central wool adornment selection!", this);
            return;
        }

        _woolAdornmentCustomiser.SetAdornments(adornments);
        _woolAdornmentCustomiser.SelectAdornment(selectedIndex);

        _selectedAdornmentId = adornments[selectedIndex].AdornmentId;

        OnOutfitChanged?.Invoke();
    }
}
