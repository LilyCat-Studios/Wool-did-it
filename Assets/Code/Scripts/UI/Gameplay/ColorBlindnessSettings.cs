using UnityEngine;
using TMPro;

public class ColorBlindnessSettings : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown _colorBlindnessDropdown;
    private const string _colorBlindnessKey = "ColorBlindness";
    
    private void Start()
    {
        LoadSettings();
    }

    public void SetColorBlindness(int mode)
    {
        PlayerPrefs.SetInt(_colorBlindnessKey, mode);
        PlayerPrefs.Save();
        Debug.Log("ColorBlindness: " + mode);
    }

    private void LoadSettings()
    {
        int savedMode = PlayerPrefs.GetInt(_colorBlindnessKey, 0);
        
        _colorBlindnessDropdown.SetValueWithoutNotify(savedMode);
        _colorBlindnessDropdown.RefreshShownValue();
        
        _colorBlindnessDropdown.onValueChanged.RemoveListener(SetColorBlindness);
        _colorBlindnessDropdown.onValueChanged.AddListener(SetColorBlindness);
        
        SetColorBlindness(savedMode);
    }
}