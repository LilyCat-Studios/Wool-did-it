using UnityEngine;

public class SheepHatCustomiser : MonoBehaviour
{
    [Header("Hat Settings")]
    [SerializeField] private Transform _hatHolder;
    [SerializeField] private SheepHatData[] _hats;
    
    public string CurrentHatId =>
        _hats != null &&
        _currentHatIndex >= 0 &&
        _currentHatIndex < _hats.Length &&
        _hats[_currentHatIndex] != null
            ? _hats[_currentHatIndex].HatId
            : null;
    
    private int _currentHatIndex = 0;
    private GameObject _currentHat;

    private void Start()
    {
        UpdateHat();
    }

    public void NextHat()
    {
        if (_hats == null || _hats.Length == 0)
            return;
        
        _currentHatIndex++;

        if (_currentHatIndex >= _hats.Length)
        {
            _currentHatIndex = 0;
        }

        UpdateHat();
    }

    public void PreviousHat()
    {
        if (_hats == null || _hats.Length == 0)
            return;
        
        _currentHatIndex--;

        if (_currentHatIndex < 0)
        {
            _currentHatIndex = _hats.Length - 1;
        }

        UpdateHat();
    }

    private void UpdateHat()
    {
        if (_currentHat != null)
        {
            if (Application.isPlaying)
                Destroy(_currentHat);
            else
                DestroyImmediate(_currentHat);

            _currentHat = null;
        }

        SheepHatData selectedHat = _hats[_currentHatIndex];

        if (selectedHat == null || selectedHat.HatPrefab == null)
            return;

        _currentHat = Instantiate(selectedHat.HatPrefab, _hatHolder);
        _currentHat.transform.localPosition = Vector3.zero;
        _currentHat.transform.localRotation = Quaternion.identity;
    }
}