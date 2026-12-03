using UnityEngine;


public class ChoicePanelOpen : MonoBehaviour
{
    [Header("Settings Panels")] 
    [SerializeField] private GameObject _hatsPanel;
    [SerializeField] private GameObject _hoofprintPanel;
    [SerializeField] private GameObject _woolColorPanel;
    [SerializeField] private GameObject _tagPanel;

    void Start()
    {
        OpenHats();
    }

    public void OpenHats()
    {
        ShowPanel(_hatsPanel);
    }

    public void OpenHoofprint()
    {
        ShowPanel(_hoofprintPanel);
    }

    public void OpenWoolColor()
    {
        ShowPanel(_woolColorPanel);
    }

    public void OpenTag()
    {
        ShowPanel(_tagPanel);
    }

    private void ShowPanel(GameObject selectedPanel)
    {
        _hatsPanel.SetActive(selectedPanel == _hatsPanel);
        _hoofprintPanel.SetActive(selectedPanel == _hoofprintPanel);
        _woolColorPanel.SetActive(selectedPanel == _woolColorPanel);
        _tagPanel.SetActive(selectedPanel == _tagPanel);
        Debug.Log("Opened: " + selectedPanel);
    }
}
