using UnityEngine;
using TMPro;

public class MaxFPSSettings : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown maxFPSDropdown;

    private const string _maxFPSKey = "MaxFPS";
    private readonly int[] _fpsOptions = { 30, 60, 120, 144, 240, 0 };

    private void Start()
    {
        LoadSettings();
    }

    public void SetMaxFPS(int index)
    {
        if (index < 0 || index >= _fpsOptions.Length)
            return;
        
        int fps =  _fpsOptions[index];
        
        Application.targetFrameRate = fps;
        
        PlayerPrefs.SetInt(_maxFPSKey, fps);
        PlayerPrefs.Save();
        
        Debug.Log("Max FPS set to: " + (fps == 0 ? "Unlimited" : fps.ToString()));
    }
    private void LoadSettings()
    {
        int savedFPS = PlayerPrefs.GetInt(_maxFPSKey, 60);
        int selectedIndex = 1;

        for (int i = 0; i < _fpsOptions.Length; i++)
        {
            if (_fpsOptions[i] == savedFPS)
            {
                selectedIndex = i;
                break;
            }
        }
        
        maxFPSDropdown.SetValueWithoutNotify(selectedIndex);
        maxFPSDropdown.RefreshShownValue();
        
        maxFPSDropdown.onValueChanged.RemoveListener(SetMaxFPS);
        maxFPSDropdown.onValueChanged.AddListener(SetMaxFPS);
        
        SetMaxFPS(selectedIndex);
    }

}