using UnityEngine;
using UnityEngine.SceneManagement;

public class BottomPanelSettings : MonoBehaviour {
    [SerializeField] private string _mainMenuSceneName = "MainMenuUI"; 

    public void BackToGame()
    {
        SceneManager.LoadScene(_mainMenuSceneName);
    }

    public void SetResetAll()
    {
        PlayerPrefs.DeleteAll();
        Debug.Log("Reset All");
        // SceneManager.LoadScene("GameSettingsMenu");
    }
}