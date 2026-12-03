using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class AudioSettings : MonoBehaviour
{
    [Header("Audio Mixer")] [SerializeField]
    private AudioMixer mixer;

    [Header("Sliders")]
    [SerializeField] private Slider _masterSlider;
    [SerializeField] private Slider _musicSlider;
    [SerializeField] private Slider _sfxSlider;
    [SerializeField] private Slider _ambianceSlider;
    [SerializeField] private Slider _proximityChatSlider;

    private void Start()
    {
        LoadSettings();
    }

    public void SetMasterVolume()
    {
        SetVolume(_masterSlider, "MasterVolume");
    }

    public void SetMusicVolume()
    {
        SetVolume(_musicSlider, "MusicVolume");
    }

    public void SetSfxVolume()
    {
        SetVolume(_sfxSlider, "SFXVolume");
    }

    public void SetAmbianceVolume()
    {
        SetVolume(_ambianceSlider, "AmbianceVolume");
    }

    public void SetProximityChatVolume()
    {
        SetVolume(_proximityChatSlider, "ProximityChatVolume");
    }
    private void SetVolume(Slider slider, string parameter)
    {
       float sliderValue = slider.value;
       float volume = Mathf.Log10(sliderValue) * 20f;
       mixer.SetFloat(parameter, volume);
       PlayerPrefs.SetFloat(parameter, sliderValue);
    }

    private void LoadSettings()
    {
        _masterSlider.value = PlayerPrefs.GetFloat("MasterVolume", 0.75f);
        _musicSlider.value = PlayerPrefs.GetFloat("MusicVolume", 0.75f);
        _sfxSlider.value = PlayerPrefs.GetFloat("SFXVolume", 0.75f);
        _ambianceSlider.value = PlayerPrefs.GetFloat("AmbianceVolume", 0.75f);
        _proximityChatSlider.value = PlayerPrefs.GetFloat("ProximityChatVolume", 0.75f);
    }

    private void LoadVolume(Slider slider, string parameter)
    {
        float savedValue = PlayerPrefs.GetFloat(parameter, 0.75f);
        slider.SetValueWithoutNotify(savedValue);
        SetVolume(slider, parameter);
    }
}
