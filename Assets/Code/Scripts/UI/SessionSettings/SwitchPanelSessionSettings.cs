using System;
using UnityEngine;

public class SwitchPanelSessionSettings : MonoBehaviour
{
    [Header("Guessboard panels")] 
    [SerializeField] private GameObject _guessboardPanel;
    [SerializeField] private GameObject _sessionSettingsPanel;

    private void Start()
    {
        _guessboardPanel.SetActive(true);
        _sessionSettingsPanel.SetActive(false);
    }

    public void OpenSessionSettings()
    {
        _guessboardPanel.SetActive(false);
        _sessionSettingsPanel.SetActive(true);
    }

    public void CloseSessionSettings()
    {
        _guessboardPanel.SetActive(true);
        _sessionSettingsPanel.SetActive(false);
    }
}