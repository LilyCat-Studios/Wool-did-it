using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class SubtitleSettings : MonoBehaviour
{
    [SerializeField] private Toggle _subtitleToggle;
    private const string _subtitlesKey = "Subtitles";

    private void Start()
    {
        LoadSettings();
    }

    public void SetSubtitles(bool enabled)
    {
        // subtitleManager.SetSubtitlesEnabled(enabled);
        PlayerPrefs.SetInt(_subtitlesKey, enabled ? 1 : 0);
        Debug.Log("Subtitles: " + enabled);
    }

    private void LoadSettings()
    {
        bool subtitlesSaved = PlayerPrefs.GetInt(_subtitlesKey, 0) == 1;
        _subtitleToggle.SetIsOnWithoutNotify(subtitlesSaved);
        
        _subtitleToggle.onValueChanged.RemoveListener(SetSubtitles);
        _subtitleToggle.onValueChanged.AddListener(SetSubtitles);
        
        SetSubtitles(subtitlesSaved);
    }
}