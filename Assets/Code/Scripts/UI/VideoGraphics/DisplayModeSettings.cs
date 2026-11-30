using System;
using UnityEngine;
using TMPro;

public class DisplayModeSettings : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown _displayModeDropdown;
    private const string _displayModekey = "DisplayMode";

    private void Start()
    {
       LoadSettings();
    }

    public void SetDisplayMode(int index)
    {
        FullScreenMode mode;

        switch (index)
        {
            case 0:
                mode = FullScreenMode.ExclusiveFullScreen;
                break;
            case 1:
                mode = FullScreenMode.Windowed;
                break;
            case 2:
                mode = FullScreenMode.FullScreenWindow;
                break;
            default:
                mode = FullScreenMode.ExclusiveFullScreen;
                break;
        }
        Screen.fullScreenMode = mode;
        PlayerPrefs.SetInt(_displayModekey, index);
        PlayerPrefs.Save();
        
        Debug.Log("Changed display mode to: " + mode);
    }
    private void LoadSettings()
    {
        int savedMode = PlayerPrefs.GetInt(_displayModekey, 0);
        
        _displayModeDropdown.SetValueWithoutNotify(savedMode);
        _displayModeDropdown.RefreshShownValue();
        
        _displayModeDropdown.onValueChanged.RemoveListener(SetDisplayMode);
        _displayModeDropdown.onValueChanged.AddListener(SetDisplayMode);
        
        SetDisplayMode(savedMode);
    }
}