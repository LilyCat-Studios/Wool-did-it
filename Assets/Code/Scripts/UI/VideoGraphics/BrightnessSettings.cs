using UnityEngine;
using UnityEngine.UI;

public class BrightnessSettings : MonoBehaviour
{
    [SerializeField] private Slider _brightnessSlider;
    [SerializeField] private Image _brightnessOverlay;
    
    private const string _brightnessKey = "Brightness";

    private void Start()
    {
        LoadSettings();
    }

    public void SetBrightness(float value)
    {
        float alpha = 1f - (value / 2f);

        Color overlayColor = Color.black;
        overlayColor.a = alpha;
        
        _brightnessOverlay.color = overlayColor;
        
        PlayerPrefs.SetFloat(_brightnessKey, value);
        PlayerPrefs.Save();
        
        Debug.Log($"Brightness: {value}");
        
    }
    private void LoadSettings()
    {
        float savedBrightness = PlayerPrefs.GetFloat(_brightnessKey, 1f);
        
        savedBrightness = Mathf.Clamp(savedBrightness, 0f, 2f);
        _brightnessSlider.SetValueWithoutNotify(savedBrightness);
        
        _brightnessSlider.onValueChanged.RemoveListener(SetBrightness);
        _brightnessSlider.onValueChanged.AddListener(SetBrightness);
        
        SetBrightness(savedBrightness);
    }
}