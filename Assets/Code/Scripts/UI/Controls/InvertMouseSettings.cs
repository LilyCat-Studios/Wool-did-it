using UnityEngine;
using UnityEngine.UI;

public class InvertMouseSettings : MonoBehaviour
{
    [SerializeField] private Toggle _invertXToggle;
    [SerializeField] private Toggle _invertYToggle;
    
    private const string _invertXKey = "InvertX";
    private const string _invertYKey = "InvertY";

    public static bool InvertX { get; private set; } = false;
    public static bool InvertY { get; private set; } = false;

    private void Start()
    {
        LoadSettings();
    }

    public void SetInvertX(bool isEnabled)
    {
        InvertX = isEnabled;

        PlayerPrefs.SetInt(_invertXKey, isEnabled ? 1 : 0);
        PlayerPrefs.Save();

        Debug.Log("Invert X: " + isEnabled);
    }

    public void SetInvertY(bool isEnabled)
    {
        InvertY = isEnabled;
        
        PlayerPrefs.SetInt(_invertYKey, isEnabled ? 1 : 0);
        PlayerPrefs.Save();
        
        Debug.Log("Invert Y: " + isEnabled);
    }
    private void LoadSettings()
    {
        bool savedInvertX = PlayerPrefs.GetInt(_invertXKey, 0) == 1;
        bool savedInvertY = PlayerPrefs.GetInt(_invertYKey, 0) == 1;
        
        _invertXToggle.SetIsOnWithoutNotify(savedInvertX);
        _invertYToggle.SetIsOnWithoutNotify(savedInvertY);

        _invertXToggle.onValueChanged.RemoveListener(SetInvertX);
        _invertXToggle.onValueChanged.AddListener(SetInvertX);
        
        _invertYToggle.onValueChanged.RemoveListener(SetInvertY);
        _invertYToggle.onValueChanged.AddListener(SetInvertY);
        
        SetInvertX(savedInvertX);
        SetInvertY(savedInvertY);
    }
}