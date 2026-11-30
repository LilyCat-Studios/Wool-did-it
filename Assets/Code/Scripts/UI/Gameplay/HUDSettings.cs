using UnityEngine;
using UnityEngine.UI;

public class HUDSettings : MonoBehaviour
{
     [SerializeField] private Toggle _hudToggle;
     [SerializeField] private Toggle _crossHairToggle;

    // [SerializeField] private GameObject _hudObject;
    // [SerializeField] private GameObject _crossHairObject;
     
     private const string HUDKey = "HUD";
     private const string CrossHair = "Crosshair";

     private void Start()
     {
      LoadSettings();    
     }

     public void SetHUD(bool enabled)
     {
          // _hudObject.SetActive(enabled);
          PlayerPrefs.SetInt(HUDKey, enabled ? 1 : 0);
          Debug.Log("HUD: " + enabled);
     }

     public void SetCrossHair(bool enabled)
     {
         //_crosshairObject.SetActive(enabled);
         PlayerPrefs.SetInt(CrossHair, enabled ? 1 : 0);
         Debug.Log( "Crosshair: " + enabled);
     }

     private void LoadSettings()
     {
          bool hudEnabled = PlayerPrefs.GetInt(HUDKey, 0) == 1;
          bool crossHairEnabled = PlayerPrefs.GetInt(CrossHair, 0) == 1;
          
          _hudToggle.SetIsOnWithoutNotify(hudEnabled);
          _crossHairToggle.SetIsOnWithoutNotify(crossHairEnabled);
          
          _hudToggle.onValueChanged.RemoveListener(SetHUD);
          _crossHairToggle.onValueChanged.RemoveListener(SetCrossHair);
          
          _hudToggle.onValueChanged.AddListener(SetHUD);
          _crossHairToggle.onValueChanged.AddListener(SetCrossHair);
          
          SetHUD(hudEnabled);
          SetCrossHair(crossHairEnabled);
          
     }
}
