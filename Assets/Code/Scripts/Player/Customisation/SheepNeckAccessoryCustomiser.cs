
using UnityEngine;

public class SheepNeckAccessoryCustomiser : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform _neckAccessoryHolder;

    [Header("Available Accessories")]
    [SerializeField] private SheepNeckAccessoryData[] _accessories;

    private int _currentAccessoryIndex = 0;
    private GameObject _currentAccessory;
    private bool _isConfigured;

    public string CurrentAccessoryId =>
        _accessories != null &&
        _currentAccessoryIndex >= 0 &&
        _currentAccessoryIndex < _accessories.Length &&
        _accessories[_currentAccessoryIndex] != null
            ? _accessories[_currentAccessoryIndex].AccessoryId
            : null;

    private void Start()
    {
        if (!_isConfigured)
            UpdateAccessory();
    }

    // Receive accessories from the carousel.
    public void SetAccessories(SheepNeckAccessoryData[] accessories)
    {
        _accessories = accessories;
        _isConfigured = true;

        SelectAccessory(0);
    }

    public void NextAccessory()
    {
        if (_accessories == null || _accessories.Length == 0)
            return;

        _currentAccessoryIndex =
            (_currentAccessoryIndex + 1) % _accessories.Length;

        UpdateAccessory();
    }

    public void PreviousAccessory()
    {
        if (_accessories == null || _accessories.Length == 0)
            return;

        _currentAccessoryIndex =
            (_currentAccessoryIndex - 1 + _accessories.Length)
            % _accessories.Length;

        UpdateAccessory();
    }

    public void SelectAccessory(int index)
    {
        if (_accessories == null ||
            index < 0 ||
            index >= _accessories.Length)
        {
            Debug.LogWarning("Invalid neck accessory index: " + index);
            return;
        }

        _currentAccessoryIndex = index;
        UpdateAccessory();
    }

    private void UpdateAccessory()
    {
        if (_neckAccessoryHolder == null)
        {
            Debug.LogError("Neck Accessory Holder is missing!", this);
            return;
        }

        if (_accessories == null || _accessories.Length == 0)
        {
            Debug.LogError("No neck accessories assigned!", this);
            return;
        }

        SheepNeckAccessoryData accessory =
            _accessories[_currentAccessoryIndex];

        if (accessory == null || accessory.AccessoryPrefab == null)
        {
            Debug.LogWarning(
                "Accessory or accessory prefab is missing!",
                this
            );
            return;
        }

        if (_currentAccessory != null)
            Destroy(_currentAccessory);

        _currentAccessory = Instantiate(
            accessory.AccessoryPrefab,
            _neckAccessoryHolder
        );

        _currentAccessory.transform.localPosition = Vector3.zero;
        _currentAccessory.transform.localRotation = Quaternion.identity;
        _currentAccessory.transform.localScale = Vector3.one;

        Debug.Log("Selected neck accessory: " + accessory.AccessoryName);
    }
}
