using System;
using UnityEngine;
using UnityEngine.UI;

public class RotatingImages : MonoBehaviour
{
    [Serializable]
    private class Panel
    {
        [SerializeField] private string _saveKey = "ImageNumber_Panel1";
        [SerializeField] private Image _image;
        [SerializeField] private Sprite[] _sprites;
        [SerializeField] private Button _previousButton;
        [SerializeField] private Button _nextButton;

        [NonSerialized] private int _index;

        public int Index => _index;

        public void Initialize()
        {
            _index = PlayerPrefs.GetInt(_saveKey, 0);

            if (_sprites == null || _sprites.Length == 0)
                return;

            _index = ((_index % _sprites.Length) + _sprites.Length) % _sprites.Length;

            _previousButton.onClick.AddListener(() => Step(-1));
            _nextButton.onClick.AddListener(() => Step(1));

            UpdateImage();
            Save();
        }

        private void Step(int direction)
        {
            if (_sprites == null || _sprites.Length == 0)
                return;

            _index += direction;
            _index = ((_index % _sprites.Length) + _sprites.Length) % _sprites.Length;

            UpdateImage();
            Save();
        }

        private void UpdateImage()
        {
            if (_image != null)
                _image.sprite = _sprites[_index];
        }

        public void Save()
        {
            PlayerPrefs.SetInt(_saveKey, _index);
            PlayerPrefs.Save();
        }
    }

    [SerializeField] private Panel[] panels;
    [SerializeField] private GuessingTestManager _guessingTestManager;

    private void Start()
    {
        foreach (Panel panel in panels)
        {
            panel.Initialize();
        }
    }

    public void Confirm()
    {
        foreach (Panel panel in panels)
        {
            panel.Save();
        }
        _guessingTestManager.CheckGuess(this);
    }

    public int GetSelection(int panelIndex)
    {
        if (panelIndex < 0 || panelIndex >= panels.Length)
            return -1;

        return panels[panelIndex].Index;
    }
}
