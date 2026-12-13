using Unity.VisualScripting;
using UnityEngine;

public class SheepCustomisationManager : MonoBehaviour
{
    [Header("Customization References")]
    [SerializeField] private SheepHatCustomiser _hatCustomiser;
    [SerializeField] private SheepSkinCustomiser _skinCustomiser;
    [SerializeField] private SheepCustomisationUnlocks _customisationUnlocks;
    
    [Header("Preview References")]
    [SerializeField] private SheepHatCustomiser _previewHatCustomiser;
    [SerializeField] private SheepSkinCustomiser _previewSkinCustomiser;
    
    private Material _selectedWoolMaterial;
    

    
    public void NextHat()
    {
        if (_previewHatCustomiser == null)
        {
            Debug.LogError("Preview Hat Customiser is missing!");
            return;
        }

        Debug.Log(
            "NEXT HAT BUTTON | Manager: " + gameObject.name +
            " | Target: " + _previewHatCustomiser.gameObject.name
        );

        _previewHatCustomiser.NextHat();
    }

    public void PreviousHat()
    {
        if (_previewHatCustomiser == null)
        {
            Debug.LogWarning("Preview hat customiser is missing");
            return;
        }
        _previewHatCustomiser.PreviousHat();
    }

    public void NextSkin()
    {
        _skinCustomiser.NextSkin();
    }
    
    public void PreviousSkin()
    {
        _skinCustomiser.PreviousSkin();
    }
    
    public void BuySelectedHat()
    {
        if (_previewHatCustomiser == null)
        {
            Debug.LogWarning("Preview hat customiser is missing");
            return;
        }
        _customisationUnlocks.RequestUnlockHat(_previewHatCustomiser.CurrentHatId);
    }

    public void BuySelectedSkin()
    {
        _customisationUnlocks.RequestUnlockSkin(_skinCustomiser.CurrentSkinId);
    }

    public void SetPreviewHatCustomiser(SheepHatCustomiser customiser)
    {
        if (customiser == null)
        {
            Debug.LogError("Preview customiser is NULL!");
            return;
        }

        _previewHatCustomiser = customiser;

        Debug.Log(
            "PREVIEW CONNECTED: " +
            _previewHatCustomiser.gameObject.name +
            " | Manager: " + gameObject.name
        );
    }
    public void SetPreviewSkinCustomiser(SheepSkinCustomiser customiser)
    {
        _previewSkinCustomiser = customiser;

        if (_previewSkinCustomiser != null &&
            _selectedWoolMaterial != null)
        {
            _previewSkinCustomiser.SetWoolMaterial(_selectedWoolMaterial);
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
    
    
}
