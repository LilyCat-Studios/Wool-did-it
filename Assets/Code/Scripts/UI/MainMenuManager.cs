using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
  [SerializeField] private GameObject _noteBookPrefab;
  [SerializeField] private Image _canvasBackground;
  [SerializeField] private List<Sprite> _backgrounds;
  [SerializeField] private string _playLobbyScene;

  private GameObject _noteBookInstance;
  
  private void Start() {
      _noteBookInstance = Instantiate(_noteBookPrefab);
      _noteBookInstance.SetActive(false);
      _canvasBackground.sprite = _backgrounds[Random.Range(0,_backgrounds.Count)];
  }

  public void StartGame() {
      SceneManager.LoadScene(_playLobbyScene);
  }

    public void OpenSettings()
    {
    //    mainMenuPanel.SetActive(false);
    //    settingsPanel.SetActive(true);
        // SceneManager.LoadScene("GameSettingsMenu");
        _noteBookInstance.SetActive(true);
        _noteBookInstance.GetComponent<NotebookManager>().AllowedToFlip = false;
    }

    public void BackToMainMenu()
    {
     //   settingsPanel.SetActive(false);
     //   mainMenuPanel.SetActive(true);
    }

    public void QuitGame()
    {
        Debug.Log("Quit Game");
        Application.Quit();
    }
}