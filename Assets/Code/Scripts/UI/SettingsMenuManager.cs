using System.Collections.Generic;
using UnityEngine;

public class SettingsMenuManager : MonoBehaviour
{
    [Header("Settings Panels")]
    [SerializeField]  private GameObject _videoPanel;
    [SerializeField]  private GameObject _audioPanel;
    [SerializeField]  private GameObject _controlsPanel;
    [SerializeField]  private GameObject _gameplayPanel;

    private readonly List<GameObject> _pages = new List<GameObject>();
    void Start()
    {
        _pages.AddRange(new []{_videoPanel, _audioPanel, _controlsPanel, _gameplayPanel,});
        ShowPages(new List<GameObject>(new []{_videoPanel, _audioPanel}));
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

    public void ShowPages(List<GameObject> pages) {
        foreach(GameObject page in _pages) {
            page.SetActive(false);
        }
        foreach(GameObject page in pages) {
            page.SetActive(true);
        }
    }

    public void ShowSettingPage1() {
        ShowPages(new List<GameObject>(new []{_videoPanel, _audioPanel}));
    }
    
    public void ShowSettingPage2() {
        ShowPages(new List<GameObject>(new []{_controlsPanel, _gameplayPanel}));
    } 
    
    private void ShowPanel(GameObject selectedPanel)
    {
        _videoPanel.SetActive(selectedPanel == _videoPanel);
        _audioPanel.SetActive(selectedPanel == _audioPanel);
        _controlsPanel.SetActive(selectedPanel == _controlsPanel);
        _gameplayPanel.SetActive(selectedPanel == _gameplayPanel);
    }
}
