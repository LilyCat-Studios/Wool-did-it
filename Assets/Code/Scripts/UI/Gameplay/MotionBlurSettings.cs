using UnityEngine;
using UnityEngine.UI;

public class MotionBlurSettings : MonoBehaviour
{
    [SerializeField] private Toggle _motionBlurToggle;
    private const string _motionBlurKey = "MotionBlur";

    private void Start()
    {
        LoadSettings();
    }

    public void SetMotionBlur(bool enabled)
    {
        // motionBlurEffect.enabled = enabled;
        PlayerPrefs.SetInt(_motionBlurKey, enabled ? 1 : 0);
        Debug.Log("Motion Blur: " + enabled);
    }

    private void LoadSettings()
    {
        bool motionBlurEnabled = PlayerPrefs.GetInt(_motionBlurKey, 0) == 1;
        _motionBlurToggle.SetIsOnWithoutNotify(motionBlurEnabled);
        
        _motionBlurToggle.onValueChanged.RemoveListener(SetMotionBlur);
        _motionBlurToggle.onValueChanged.AddListener(SetMotionBlur);
        
        SetMotionBlur(motionBlurEnabled);
    }
}