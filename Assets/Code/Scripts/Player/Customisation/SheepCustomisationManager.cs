
using UnityEngine;

public class SheepCustomisationManager : MonoBehaviour
{
    [Header("Customization References")]
    [SerializeField] private SheepHatCustomiser _hatCustomiser;
    [SerializeField] private SheepSkinCustomiser _skinCustomiser;
    [SerializeField] private SheepNeckAccessoryCustomiser _neckAccessoryCustomiser;
    [SerializeField] private SheepCustomisationUnlocks _customisationUnlocks;

    [Header("Preview References")]
    [SerializeField] private SheepHatCustomiser _previewHatCustomiser;
    [SerializeField] private SheepSkinCustomiser _previewSkinCustomiser;
    [SerializeField] private SheepNeckAccessoryCustomiser _previewNeckAccessoryCustomiser;
    [SerializeField] private SheepWoolAdornmentCustomiser _previewWoolAdornmentCustomiser;
    
    [Header("Central Outfit Preview")]
    [SerializeField] private SheepHatCustomiser _centralHatCustomiser;
    [SerializeField] private SheepSkinCustomiser _centralSkinCustomiser;
    [SerializeField] private SheepNeckAccessoryCustomiser _centralNeckCustomiser;
    [SerializeField] private SheepWoolAdornmentCustomiser _centralAdornmentCustomiser;

    private Material _selectedWoolMaterial;
    

    public void NextHat()
    {
        if (_previewHatCustomiser == null)
        {
            Debug.LogError("Preview Hat Customiser is missing!");
            return;
        }

        _previewHatCustomiser.NextHat();
    }

    public void PreviousHat()
    {
        if (_previewHatCustomiser == null)
        {
            Debug.LogWarning("Preview Hat Customiser is missing!");
            return;
        }

        _previewHatCustomiser.PreviousHat();
    }

    public void BuySelectedHat()
    {
        if (_previewHatCustomiser == null || _customisationUnlocks == null)
        {
            Debug.LogWarning("Hat preview or unlock system is missing!");
            return;
        }

        _customisationUnlocks.RequestUnlockHat(
            _previewHatCustomiser.CurrentHatId
        );
    }

    public void SetPreviewHatCustomiser(SheepHatCustomiser customiser)
    {
        if (customiser == null)
        {
            Debug.LogError("Preview Hat Customiser is NULL!");
            return;
        }

        _previewHatCustomiser = customiser;

        Debug.Log("Preview Hat Customiser connected!");
    }

    // ---------------- SKINS ----------------

    public void NextSkin()
    {
        if (_skinCustomiser != null)
            _skinCustomiser.NextSkin();
    }

    public void PreviousSkin()
    {
        if (_skinCustomiser != null)
            _skinCustomiser.PreviousSkin();
    }

    public void BuySelectedSkin()
    {
        if (_skinCustomiser == null || _customisationUnlocks == null)
            return;

        _customisationUnlocks.RequestUnlockSkin(
            _skinCustomiser.CurrentSkinId
        );
    }

    public void SetPreviewSkinCustomiser(SheepSkinCustomiser customiser)
    {
        _previewSkinCustomiser = customiser;

        if (_previewSkinCustomiser != null &&
            _selectedWoolMaterial != null)
        {
            _previewSkinCustomiser.SetWoolMaterial(
                _selectedWoolMaterial
            );
        }
    }

    public void SelectWoolMaterial(Material material)
    {
        if (material == null)
            return;

        _selectedWoolMaterial = material;

        if (_previewSkinCustomiser == null)
        {
            Debug.LogWarning("Preview Skin Customiser is not connected yet!");
            return;
        }

        _previewSkinCustomiser.SetWoolMaterial(material);
    }

    // ---------------- NECK ACCESSORIES ----------------

    public void NextNeckAccessory()
    {
        if (_previewNeckAccessoryCustomiser == null)
        {
            Debug.LogError("Preview Neck Accessory Customiser is missing!");
            return;
        }

        _previewNeckAccessoryCustomiser.NextAccessory();
    }

    public void PreviousNeckAccessory()
    {
        if (_previewNeckAccessoryCustomiser == null)
        {
            Debug.LogError("Preview Neck Accessory Customiser is missing!");
            return;
        }

        _previewNeckAccessoryCustomiser.PreviousAccessory();
    }

    public void BuySelectedNeckAccessory()
    {
        if (_previewNeckAccessoryCustomiser == null ||
            _customisationUnlocks == null)
        {
            Debug.LogWarning("Neck accessory preview or unlock system is missing!");
            return;
        }

        _customisationUnlocks.RequestUnlockNeckAccessory(
            _previewNeckAccessoryCustomiser.CurrentAccessoryId
        );
    }

    public void SetPreviewNeckAccessoryCustomiser(
        SheepNeckAccessoryCustomiser customiser)
    {
        if (customiser == null)
        {
            Debug.LogError("Preview Neck Accessory Customiser is NULL!");
            return;
        }

        _previewNeckAccessoryCustomiser = customiser;

        Debug.Log("Preview Neck Accessory Customiser connected!");
    }

    public void NextWoolAdornment()
    {
        if (_previewWoolAdornmentCustomiser == null)
        {
            Debug.LogError("Preview Wool Adornment Customiser is missing!");
            return;
        }

        _previewWoolAdornmentCustomiser.NextAdornment();
    }

    public void PreviousWoolAdornment()
    {
        if (_previewWoolAdornmentCustomiser == null)
        {
            Debug.LogError("Preview Wool Adornment Customiser is missing!");
            return;
        }

        _previewWoolAdornmentCustomiser.PreviousAdornment();
    }

    public void BuySelectedWoolAdornment()
    {
        if (_previewWoolAdornmentCustomiser == null ||
            _customisationUnlocks == null)
        {
            Debug.LogWarning("Wool adornment preview or unlock system is missing!");
            return;
        }

        _customisationUnlocks.RequestUnlockWoolAdornment(
            _previewWoolAdornmentCustomiser.CurrentAdornmentId
        );
    }

    public void SetPreviewWoolAdornmentCustomiser(
        SheepWoolAdornmentCustomiser customiser)
    {
        if (customiser == null)
        {
            Debug.LogError("Preview Wool Adornment Customiser is NULL!");
            return;
        }

        _previewWoolAdornmentCustomiser = customiser;

        Debug.Log("Preview Wool Adornment Customiser connected!");
    }
}
