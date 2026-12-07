using UnityEngine;

public class SheepCustomisationManager : MonoBehaviour
{
    [Header("Customization References")]
    [SerializeField] private SheepHatCustomiser _hatCustomiser;
    [SerializeField] private SheepSkinCustomiser _skinCustomiser;
    [SerializeField] private SheepCustomisationUnlocks _customisationUnlocks;

    
    public void NextHat()
    {
        _hatCustomiser.NextHat();
    }

    public void PreviousHat()
    {
        _hatCustomiser.PreviousHat();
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
        _customisationUnlocks.RequestUnlockHat(_hatCustomiser.CurrentHatId);
    }

    public void BuySelectedSkin()
    {
        _customisationUnlocks.RequestUnlockSkin(_skinCustomiser.CurrentSkinId);
    }
    
}
