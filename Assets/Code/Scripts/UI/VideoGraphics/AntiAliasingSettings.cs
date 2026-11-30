using UnityEngine;
using TMPro;

public class AntiAliasingSettings : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown _antiAliasingDropdown;
    
    private const string AntiAliasingKey = "AntiAliasing";
    private readonly int[] _antiAliasingOptions = { 0, 2, 4, 8 };

    private void Start()
    {
        LoadSettings();
    }

    public void SetAntiAliasing(int index)
    {
        if (index < 0 || index >= _antiAliasingOptions.Length)
            return;
        
        int samples = _antiAliasingOptions[index];
        
        QualitySettings.antiAliasing = samples;
        
        PlayerPrefs.SetInt(AntiAliasingKey, samples);
        PlayerPrefs.Save();
        
        Debug.Log("Anti Aliasing set to: " + (samples == 0 ? "off" : samples + "x MSAA"));
        
    }
    private void LoadSettings()
    {
        int savedValue = PlayerPrefs.GetInt(AntiAliasingKey, 4);

        int selectedIndex = 2;

        for (int i = 0; i < _antiAliasingOptions.Length; i++)
        {
            if (_antiAliasingOptions[i] == savedValue)
            {
                selectedIndex = i;
                break;
            }
        }
        
        _antiAliasingDropdown.SetValueWithoutNotify(selectedIndex);
        _antiAliasingDropdown.RefreshShownValue();
        
        _antiAliasingDropdown.onValueChanged.RemoveListener(SetAntiAliasing);
        _antiAliasingDropdown.onValueChanged.AddListener(SetAntiAliasing);
        
        SetAntiAliasing(selectedIndex);
    }
}