using UnityEngine;
using UnityEngine.UI;

public class CameraSmoothnessSettings : MonoBehaviour
{
    [SerializeField] private Slider _cameraSmoothnessSlider;
   // [SerializeField] CameraController _cameraController;
   private const string _cameraSmoothnessKey = "CameraSmoothness";

   private void Start()
   {
       LoadSettings();
   }

   public void SetCameraSmoothness(float value)
   {
       //_cameraController.SetSmoothness(value);
       PlayerPrefs.SetFloat("CameraSmoothness", value);
       
       Debug.Log("Camera Smoothness set to: " + value);
   }

   private void LoadSettings()
   {
       float smoothness = PlayerPrefs.GetFloat(_cameraSmoothnessKey, 10f);
       
       smoothness = Mathf.Clamp(smoothness, 0f, 20f);
       _cameraSmoothnessSlider.SetValueWithoutNotify(smoothness);
       
       _cameraSmoothnessSlider.onValueChanged.RemoveListener(SetCameraSmoothness);
       _cameraSmoothnessSlider.onValueChanged.AddListener(SetCameraSmoothness);
       
       SetCameraSmoothness(smoothness);
       // _cameraController.SetSmoothness(smoothness);
   }
}