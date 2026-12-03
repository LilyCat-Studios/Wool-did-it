using UnityEngine;
using UnityEngine.SceneManagement;

public class BottomPanelSettings : MonoBehaviour
{

    public void BackToGame()
    {
        SceneManager.LoadScene("MainScene");
    }

    public void SetResetAll()
    {
        PlayerPrefs.DeleteAll();
        Debug.Log("Reset All");
        SceneManager.LoadScene("GameSettingsMenu");
    }
}