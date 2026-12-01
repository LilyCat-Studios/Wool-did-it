using System;
using UnityEngine;
using UnityEngine.UI;

public class RotatingImages : MonoBehaviour
{
    [Serializable]
    private class Panel
    {
        public string saveKey = "ImageNumber_Panel1"; 
        public Image image;
        public Sprite[] sprites;
        public Button previousButton;
        public Button nextButton;
        [NonSerialized] public int index;
    }

    [SerializeField] private Panel[] _panels;
    [SerializeField] private Button _confirmButton;

    private void Start()
    {
        for (int i = 0; i < _panels.Length; i++)
        {
            Panel panel = _panels[i]; 

            panel.index = PlayerPrefs.GetInt(panel.saveKey, 0);
            panel.previousButton.onClick.AddListener(() => Step(panel, -1));
            panel.nextButton.onClick.AddListener(() => Step(panel, 1));
            UpdateImage(panel);
        }

        if (_confirmButton != null)
            _confirmButton.onClick.AddListener(Save);
    }

    private void Step(Panel panel, int direction)
    {
        panel.index += direction;
        UpdateImage(panel);
    }

    private void UpdateImage(Panel panel)
    {
        if (panel.sprites == null || panel.sprites.Length == 0) return;

        int length = panel.sprites.Length;
        panel.index = ((panel.index % length) + length) % length;
        panel.image.sprite = panel.sprites[panel.index];
    }

    private void Save()
    {
        foreach (Panel panel in _panels)
            PlayerPrefs.SetInt(panel.saveKey, panel.index);

        PlayerPrefs.Save();
    }
}