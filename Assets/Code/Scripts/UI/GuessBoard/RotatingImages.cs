using System;
using Code.Scripts.GameManager;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RotatingImages : MonoBehaviour
{
    [Serializable]
    private class Panel
    {
        [SerializeField] private string _saveKey = "ImageNumber_Panel1";
        
        // [SerializeField] private Image _image;
        // [SerializeField] private Sprite[] _sprites;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private string[] _options;
        
        [SerializeField] private Button _previousButton;
        [SerializeField] private Button _nextButton;

        [NonSerialized] private int _index;

        public int Index => _index;
        // public int OptionCount => _sprites == null ? 0 : _sprites.Length;
        public int OptionCount => _options == null ? 0 : _options.Length;
        
        public void Initialize()
        {
            // if (_sprites == null || _sprites.Length == 0)
            if(_options == null || _options.Length == 0)
                return;
        
            _index = PlayerPrefs.GetInt(_saveKey, 0);
            // _index = ((_index % _sprites.Length) + _sprites.Length) % _sprites.Length;
            _index = ((_index % _options.Length) + _options.Length) % _options.Length;
        
            
            if (_previousButton != null)
                _previousButton.onClick.AddListener(() => Step(-1));
        
            if (_nextButton != null)
                _nextButton.onClick.AddListener(() => Step(1));
        
            UpdateImage();
            Save();
        }
        
        public void SetOptions(string[] options)
        {
            _options = options;

            if (_options == null || _options.Length == 0)
            {
                _index = 0;
                return;
            }

            _index = ((_index % _options.Length) + _options.Length) % _options.Length;

            UpdateImage();
            Save();
        }
        
        private void Step(int direction)
        {
            // if (_sprites == null || _sprites.Length == 0)
            if (_options == null || _options.Length == 0)
                return;

            _index += direction;
            // _index = ((_index % _sprites.Length) + _sprites.Length) % _sprites.Length;
            _index = ((_index % _options.Length) + _options.Length) % _options.Length;


            UpdateImage();
            Save();
        }

        // private void UpdateImage()
        // {
        //     if (_image != null)
        //         _image.sprite = _sprites[_index];
        // }
        
        private void UpdateImage()
        {
            if (_text != null)
                _text.text = _options[_index];
        }

        private void Save()
        {
            PlayerPrefs.SetInt(_saveKey, _index);
            PlayerPrefs.Save();
        }
    }

    [Header("Panels")]
    [SerializeField] private Panel[] _panels;

    [Header("Answer Options")]
    [SerializeField] private SheepColor[] _whoOptions;
    [SerializeField] private Weapon[] _whatOptions;
    [SerializeField] private MurderLocation[] _whereOptions;

    [Header("Voting")]
    [SerializeField] private VotingManager _votingManager;

    private bool _initialized;
    
    private void Start()
    {
        if (_panels == null || _panels.Length != 3)
        {
            Debug.LogError("RotatingImages requires exactly 3 panels!");
            return;
        }

        if (_votingManager == null)
        {
            Debug.LogError("VotingManager reference is missing!");
            return;
        }

        foreach (Panel panel in _panels)
            panel.Initialize();

        _initialized = true;
        
        if (_votingManager.GetAvailableColors().Length > 0)
            RefreshWhoOptions();

        ValidateOptions();
    }

    
    public void RefreshWhoOptions()
    {
        if (_votingManager == null || _panels == null || _panels.Length != 3)
            return;

        Debug.Log("Refreshing Who options...");

        SheepColor[] availableColors = _votingManager.GetAvailableColors();

        Debug.Log(
            $"Colors received from VotingManager: " +
            $"{(availableColors == null ? "NULL" : string.Join(", ", availableColors))}"
        );

        if (availableColors == null || availableColors.Length == 0)
        {
            Debug.LogWarning("No available sheep colors found yet!");
            return;
        }

        _whoOptions = availableColors;

        string[] whoLabels = Array.ConvertAll(
            _whoOptions,
            color => color.ToString()
        );

        _panels[0].SetOptions(whoLabels);

        Debug.Log($"Who options updated: {string.Join(", ", whoLabels)}");
    }
    
    public void Confirm()
    {
        if (_votingManager == null)
        {
            Debug.LogError("VotingManager reference is missing!");
            return;
        }

        if (!ValidateSelections())
            return;

        Solution solution = new Solution(
            _whoOptions[GetSelection(0)],
            _whatOptions[GetSelection(1)],
            _whereOptions[GetSelection(2)]
        );

        _votingManager.SubmitVote(solution);
    }

    public int GetSelection(int panelIndex)
    {
        if (_panels == null || panelIndex < 0 || panelIndex >= _panels.Length)
            return -1;

        return _panels[panelIndex].Index;
    }

    private bool ValidateSelections()
    {
        if (_panels == null || _panels.Length != 3)
            return false;

        for (int i = 0; i < _panels.Length; i++)
        {
            if (_panels[i].OptionCount == 0 || GetSelection(i) < 0)
            {
                Debug.LogError($"Panel {i} has no available options!");
                return false;
            }
        }

        if (_whoOptions == null || GetSelection(0) >= _whoOptions.Length ||
            _whatOptions == null || GetSelection(1) >= _whatOptions.Length ||
            _whereOptions == null || GetSelection(2) >= _whereOptions.Length)
        {
            Debug.LogError("The answer options do not match the panel sprites!");
            return false;
        }

        return true;
    }

    private void ValidateOptions()
    {
        if (_panels[1].OptionCount != _whatOptions.Length ||
            _panels[2].OptionCount != _whereOptions.Length)
        {
            Debug.LogError(
                "The number of What and Where options must match their enum options!"
            );
        }
    }
    
    private void OnEnable()
    {
        if (_votingManager != null)
            _votingManager.OnAvailableColorsReceived += RefreshWhoOptions;
    }

    private void OnDisable()
    {
        if (_votingManager != null)
            _votingManager.OnAvailableColorsReceived -= RefreshWhoOptions;
    }
}