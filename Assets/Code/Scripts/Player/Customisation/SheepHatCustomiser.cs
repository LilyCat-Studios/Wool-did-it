using UnityEngine;

public class SheepHatCustomiser : MonoBehaviour
{
    [Header("Hat Settings")]
    [SerializeField] private Transform _hatHolder;
    [SerializeField] private GameObject[] _hats;

    private int _currentHatIndex = 0;
    private GameObject _currentHat;

    private void Start()
    {
        UpdateHat();
    }

    public void NextHat()
    {
        _currentHatIndex++;

        if (_currentHatIndex >= _hats.Length)
        {
            _currentHatIndex = 0;
        }

        UpdateHat();
    }

    public void PreviousHat()
    {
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
            Destroy(_currentHat);
        }

        if (_hats[_currentHatIndex] == null)
        {
            return;
        }

        _currentHat = Instantiate(
            _hats[_currentHatIndex],
            _hatHolder.position,
            _hatHolder.rotation,
            _hatHolder
        );

        _currentHat.transform.localPosition = Vector3.zero;
        _currentHat.transform.localRotation = Quaternion.identity;
    }
}