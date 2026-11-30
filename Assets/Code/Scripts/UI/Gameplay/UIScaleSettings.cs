using UnityEngine;
using UnityEngine.UI;

public class UIScaleSettings : MonoBehaviour
{
    [SerializeField] Slider _uiScaleSlider;
   // [SerializeField] RectTransform _uiRoot;

    private void Start()
    {
        LoadSettings();
    }

    public void SetUIScale(float value)
    {
     //   _uiRoot.localScale =  Vector3.one * value;
        PlayerPrefs.SetFloat("UIScale", value);
        PlayerPrefs.Save();
        Debug.Log("UI Scale: " + value);
    }

    private void LoadSettings()
    {
        float uiScale = PlayerPrefs.GetFloat("UIScale", 1f);
        uiScale = Mathf.Clamp(uiScale, 0.75f, 1.5f);
        _uiScaleSlider.SetValueWithoutNotify(uiScale);
        
        _uiScaleSlider.onValueChanged.RemoveListener(SetUIScale);
        _uiScaleSlider.onValueChanged.AddListener(SetUIScale);
    //    _uiRoot.localScale = Vector3.one * uiScale;
    SetUIScale(uiScale);
    }
}