using UnityEngine;

public class SettingsMenuManager : MonoBehaviour
{
    [Header("Settings Panels")]
    [SerializeField]  private GameObject _videoPanel;
    [SerializeField]  private GameObject _audioPanel;
    [SerializeField]  private GameObject _controlsPanel;
    [SerializeField]  private GameObject _gameplayPanel;
    void Start()
    {
        OpenVideo();
    }

    public void OpenVideo()
    {
        ShowPanel(_videoPanel);
    }

    public void OpenAudio()
    {
        ShowPanel(_audioPanel);
    }

    public void OpenControls()
    {
        ShowPanel(_controlsPanel);
    }

    public void OpenGameplay()
    {
        ShowPanel(_gameplayPanel);
    }

    private void ShowPanel(GameObject selectedPanel)
    {
        _videoPanel.SetActive(selectedPanel == _videoPanel);
        _audioPanel.SetActive(selectedPanel == _audioPanel);
        _controlsPanel.SetActive(selectedPanel == _controlsPanel);
        _gameplayPanel.SetActive(selectedPanel == _gameplayPanel);
    }
}
