
using UnityEngine;

public class SheepHatCustomiser : MonoBehaviour
{
    [Header("Hat Settings")]
    [SerializeField] private Transform _hatHolder; // Where the hat is placed.
    [SerializeField] private SheepHatData[] _hats; // Available hats.

    private int _currentHatIndex = 0; // Currently selected hat.
    private GameObject _currentHat; // Current hat instance.

    // Returns the ID of the selected hat.
    public string CurrentHatId =>
        _hats != null &&
        _currentHatIndex >= 0 &&
        _currentHatIndex < _hats.Length &&
        _hats[_currentHatIndex] != null
            ? _hats[_currentHatIndex].HatId
            : null;

    // Selects a hat by index.
    public void SelectHat(int index)
    {
        if (_hats == null || _hats.Length == 0)
            return;

        if (index < 0 || index >= _hats.Length)
            return;

        _currentHatIndex = index;
        UpdateHat();
    }

    private void Start()
    {
        if (_hatHolder == null)
            return;

        UpdateHat();
    }

    // Selects the next hat.
    public void NextHat()
    {
        if (_hats == null || _hats.Length == 0)
            return;

        _currentHatIndex++;

        if (_currentHatIndex >= _hats.Length)
            _currentHatIndex = 0;

        UpdateHat();
    }

    // Selects the previous hat.
    public void PreviousHat()
    {
        if (_hats == null || _hats.Length == 0)
            return;

        _currentHatIndex--;

        if (_currentHatIndex < 0)
            _currentHatIndex = _hats.Length - 1;

        UpdateHat();
    }

    // Sets the transform where the hat should be placed.
    public void SetHeadHolder(Transform holder)
    {
        if (holder == null)
        {
            Debug.LogWarning("Hat Holder is NULL!");
            return;
        }

        _hatHolder = holder;
        UpdateHat();
    }

    // Replaces the current hat with the selected one.
    private void UpdateHat()
    {
        Debug.Log("Updating hat on: " + gameObject.name);

        if (_hatHolder == null)
        {
            Debug.LogError("Hat Holder is NULL!");
            return;
        }

        Debug.Log("Hat holder: " + _hatHolder.name);
        Debug.Log("Hat holder scene: " + _hatHolder.gameObject.scene.name);
        Debug.Log("Is prefab asset: " +
                  UnityEditor.PrefabUtility.IsPartOfPrefabAsset(_hatHolder));

        if (_hats == null || _hats.Length == 0)
        {
            Debug.LogWarning("No hats assigned!");
            return;
        }

        // Removes the previous hat.
        if (_currentHat != null)
        {
            Destroy(_currentHat);
            _currentHat = null;
        }

        if (_hats[_currentHatIndex] == null ||
            _hats[_currentHatIndex].HatPrefab == null)
        {
            Debug.LogWarning("Selected hat is missing!");
            return;
        }

        // Creates and positions the selected hat.
        _currentHat = Instantiate(_hats[_currentHatIndex].HatPrefab);
        _currentHat.transform.SetParent(_hatHolder, false);
        _currentHat.transform.localPosition = Vector3.zero;
        _currentHat.transform.localRotation = Quaternion.identity;
        _currentHat.transform.localScale = Vector3.one;
    }
}
