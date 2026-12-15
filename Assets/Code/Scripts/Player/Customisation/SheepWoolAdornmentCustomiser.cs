
using UnityEngine;

public class SheepWoolAdornmentCustomiser : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform _adornmentHolder; // Where the adornment is placed.

    [Header("Available Adornments")]
    [SerializeField] private SheepWoolAdornmentData[] _adornments; // Available adornments.

    private int _currentIndex;
    private GameObject _currentAdornment;
    private bool _isConfigured;

    // Returns the ID of the selected adornment.
    public string CurrentAdornmentId =>
        _adornments != null &&
        _currentIndex >= 0 &&
        _currentIndex < _adornments.Length &&
        _adornments[_currentIndex] != null
            ? _adornments[_currentIndex].AdornmentId
            : null;

    private void Start()
    {
        if (!_isConfigured)
            UpdateAdornment();
    }

    // Receives adornments from the carousel.
    public void SetAdornments(SheepWoolAdornmentData[] adornments)
    {
        _adornments = adornments;
        _isConfigured = true;
        _currentIndex = 0;

        UpdateAdornment();
    }

    // Selects the next adornment.
    public void NextAdornment()
    {
        if (_adornments == null || _adornments.Length == 0)
            return;

        _currentIndex = (_currentIndex + 1) % _adornments.Length;
        UpdateAdornment();
    }

    // Selects the previous adornment.
    public void PreviousAdornment()
    {
        if (_adornments == null || _adornments.Length == 0)
            return;

        _currentIndex =
            (_currentIndex - 1 + _adornments.Length)
            % _adornments.Length;

        UpdateAdornment();
    }

    // Selects an adornment by index.
    public void SelectAdornment(int index)
    {
        if (_adornments == null ||
            index < 0 ||
            index >= _adornments.Length)
            return;

        _currentIndex = index;
        UpdateAdornment();
    }

    // Replaces the current adornment with the selected one.
    private void UpdateAdornment()
    {
        if (_adornmentHolder == null)
        {
            Debug.LogError("Adornment Holder is missing!", this);
            return;
        }

        // Removes the previous adornment.
        if (_currentAdornment != null)
        {
            Destroy(_currentAdornment);
            _currentAdornment = null;
        }

        if (_adornments == null ||
            _adornments.Length == 0 ||
            _adornments[_currentIndex] == null)
            return;

        SheepWoolAdornmentData data = _adornments[_currentIndex];

        if (data.AdornmentPrefab == null)
        {
            Debug.LogWarning("Adornment prefab is missing!", this);
            return;
        }

        // Creates and positions the selected adornment.
        _currentAdornment = Instantiate(
            data.AdornmentPrefab,
            _adornmentHolder
        );

        _currentAdornment.transform.localPosition = data.LocalPosition;
        _currentAdornment.transform.localRotation =
            Quaternion.Euler(data.LocalRotation);
        _currentAdornment.transform.localScale = data.LocalScale;
    }
}
