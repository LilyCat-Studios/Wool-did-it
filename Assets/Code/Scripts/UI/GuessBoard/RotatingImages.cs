
using System;
using Code.Scripts.GameManager;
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

    [SerializeField] private Panel[] _panels;
    [SerializeField] private VotingManager _votingManager;

    private void Start()
    {
        foreach (Panel panel in _panels)
        {
            panel.Initialize();
        }
    }

    public void Confirm()
    {
        Solution solution = new Solution(
            (SheepColor)GetSelection(0),
            (Weapon)GetSelection(1),
            (MurderLocation)GetSelection(2)
        );

        _votingManager.SubmitVote(solution);
    }

    public int GetSelection(int panelIndex)
    {
        if (panelIndex < 0 || panelIndex >= _panels.Length)
            return -1;

        return _panels[panelIndex].Index;
    }
}
