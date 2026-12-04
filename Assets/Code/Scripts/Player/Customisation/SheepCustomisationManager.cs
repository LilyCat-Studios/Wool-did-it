using UnityEngine;

public class SheepCustomisationManager : MonoBehaviour
{
    [Header("Customization References")]
    [SerializeField] private SheepHatCustomiser _hatCustomiser;
    [SerializeField] private SheepModelCustomiser _modelCustomiser;
    
    public void NextHat()
    {
        _hatCustomiser.NextHat();
    }

    public void PreviousHat()
    {
        _hatCustomiser.PreviousHat();
    }

    public void NextModel()
    {
        _modelCustomiser.NextModel();
    }
    
    public void PreviousModel()
    {
        _modelCustomiser.PreviousModel();
    }
    
}
