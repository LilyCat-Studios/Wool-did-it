using UnityEngine;

public class NeckCarousel : MonoBehaviour
{
    [Header("Neck Accessories")]
    [SerializeField] private SheepNeckAccessoryData[] _neckAccessories;

    [Header("Display Positions")]
    [SerializeField] private Transform _leftPosition;
    [SerializeField] private Transform _centerPosition;
    [SerializeField] private Transform _rightPosition;

    [Header("Display Boxes")]
    [SerializeField] private BoxCollider _leftBox;
    [SerializeField] private BoxCollider _centerBox;
    [SerializeField] private BoxCollider _rightBox;

    [Header("Preview")]
    [SerializeField] private Transform _previewPosition;
    [SerializeField] private BoxCollider _previewBox;

    [Header("Scale Settings")]
    [SerializeField, Range(0.1f, 1f)]
    private float _boxFillPercentage = 0.85f;

    [SerializeField, Range(0.1f, 1f)]
    private float _sheepFillPercentage = 0.85f;

    [Header("Selection")]
    [SerializeField] private int _selectedIndex = 0;

    [Header("Sheep Preview")]
    [SerializeField] private GameObject _sheepPrefab;
    [SerializeField] private SheepCustomisationManager _customisationManager;
    [SerializeField] private HatShopInteraction _hatShopInteraction;

    [Header("Item Information")]
    [SerializeField] private CustomizationItemInfoUI _infoUI;

    [Header("Central Outfit Preview")]
    [SerializeField] private CentralOutfitPreview _centralOutfitPreview;

    private GameObject[] _displayedNecks = new GameObject[3];

    private GameObject _previewSheep;
    private SheepNeckAccessoryCustomiser _previewCustomiser;

    private void Start()
    {
        Debug.Log("NeckCarousel initialized");

        // Check if neck accessories are assigned.
        if (_neckAccessories == null || _neckAccessories.Length == 0)
        {
            Debug.LogError("No neck accessories assigned!", this);
            return;
        }

        // Make sure the selected index is valid.
        _selectedIndex = Mathf.Clamp(
            _selectedIndex, 0, _neckAccessories.Length - 1
        );

        CreateSheepPreview();
        RefreshCarousel();
        UpdateNeckInformation();
        UpdateCentralNeck();
    }

    // Select the next neck accessory.
    public void NextNeck()
    {
        if (_neckAccessories == null || _neckAccessories.Length == 0)
            return;

        _selectedIndex = (_selectedIndex + 1) % _neckAccessories.Length;

        RefreshCarousel();
        UpdatePreviewNeck();
        UpdateCentralNeck();
        UpdateNeckInformation();

        Debug.Log($"Next Neck: {_selectedIndex}");
    }

    // Select the previous neck accessory.
    public void PreviousNeck()
    {
        if (_neckAccessories == null || _neckAccessories.Length == 0)
            return;

        _selectedIndex =
            (_selectedIndex - 1 + _neckAccessories.Length)
            % _neckAccessories.Length;

        RefreshCarousel();
        UpdatePreviewNeck();
        UpdateCentralNeck();
        UpdateNeckInformation();

        Debug.Log($"Previous Neck: {_selectedIndex}");
    }

    // Refresh the information for the currently selected item.
    public void RefreshSelectedItemInfo()
    {
        UpdateNeckInformation();
    }

    // Update the neck accessory on the central outfit preview.
    private void UpdateCentralNeck()
    {
        if (_centralOutfitPreview == null)
        {
            Debug.LogWarning("Central Outfit Preview is not assigned!", this);
            return;
        }

        _centralOutfitPreview.SetNeckAccessory(
            _neckAccessories,
            _selectedIndex
        );
    }

    // Refresh all three carousel display positions.
    private void RefreshCarousel()
    {
        ClearDisplayedNeck();

        if (_neckAccessories == null || _neckAccessories.Length == 0)
            return;

        int leftIndex =
            (_selectedIndex - 1 + _neckAccessories.Length)
            % _neckAccessories.Length;

        int centerIndex = _selectedIndex;

        int rightIndex =
            (_selectedIndex + 1) % _neckAccessories.Length;

        DisplayNeck(leftIndex, _leftPosition, _leftBox, 0);
        DisplayNeck(centerIndex, _centerPosition, _centerBox, 1);
        DisplayNeck(rightIndex, _rightPosition, _rightBox, 2);
    }

    // Create and position a neck accessory in one carousel slot.
    private void DisplayNeck(
        int index,
        Transform position,
        BoxCollider displayBox,
        int slot)
    {
        if (position == null || displayBox == null)
            return;

        SheepNeckAccessoryData accessory = _neckAccessories[index];

        if (accessory == null || accessory.AccessoryPrefab == null)
        {
            Debug.LogWarning(
                $"Neck accessory or prefab missing at index {index}", this
            );
            return;
        }

        GameObject neck = Instantiate(
            accessory.AccessoryPrefab,
            position
        );

        neck.transform.localPosition = Vector3.zero;
        neck.transform.localRotation = Quaternion.identity;
        neck.transform.localScale = Vector3.one;

        FitNeckInBox(neck, displayBox);

        _displayedNecks[slot] = neck;
    }

    // Scale and center the accessory inside its display box.
    private void FitNeckInBox(GameObject neck, BoxCollider box)
    {
        Renderer[] renderers =
            neck.GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0 || box == null)
            return;

        Bounds bounds = GetCombinedBounds(neck);

        Vector3 boxSize = box.bounds.size;
        Vector3 neckSize = bounds.size;

        if (neckSize.x <= 0 || neckSize.y <= 0 || neckSize.z <= 0)
            return;

        float scaleFactor = Mathf.Min(
            boxSize.x / neckSize.x,
            boxSize.y / neckSize.y,
            boxSize.z / neckSize.z
        );

        scaleFactor *= _boxFillPercentage;

        neck.transform.localScale *= scaleFactor;

        bounds = GetCombinedBounds(neck);

        neck.transform.position += box.bounds.center - bounds.center;
    }

    // Calculate the combined bounds of all child renderers.
    private Bounds GetCombinedBounds(GameObject target)
    {
        Renderer[] renderers =
            target.GetComponentsInChildren<Renderer>(true);

        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);

        return bounds;
    }

    // Remove the currently displayed accessories.
    private void ClearDisplayedNeck()
    {
        for (int i = 0; i < _displayedNecks.Length; i++)
        {
            if (_displayedNecks[i] != null)
            {
                Destroy(_displayedNecks[i]);
                _displayedNecks[i] = null;
            }
        }
    }

    // Return the index of the selected neck accessory.
    public int GetSelectedNeck()
    {
        return _selectedIndex;
    }

    // Create the preview sheep and connect its customiser.
    private void CreateSheepPreview()
    {
        if (_sheepPrefab == null || _previewPosition == null)
        {
            Debug.LogError("Sheep prefab or preview position is missing!", this);
            return;
        }

        _previewSheep = Instantiate(
            _sheepPrefab,
            _previewPosition.position,
            _previewPosition.rotation * Quaternion.Euler(0f, -90f, 0f)
        );

        if (_hatShopInteraction != null)
            _hatShopInteraction.SetSheepPreview(_previewSheep);

        _previewCustomiser =
            _previewSheep.GetComponentInChildren<SheepNeckAccessoryCustomiser>(true);

        if (_previewCustomiser == null)
        {
            Debug.LogError(
                "SheepNeckAccessoryCustomiser not found on preview sheep!",
                this
            );
            return;
        }

        _previewCustomiser.SetAccessories(_neckAccessories);

        // Connect the preview customiser to the customization manager.
        if (_customisationManager != null)
        {
            _customisationManager.SetPreviewNeckAccessoryCustomiser(
                _previewCustomiser
            );
        }

        FitSheepInPreviewBox(_previewSheep, _previewBox);

        UpdatePreviewNeck();

        Debug.Log("Neck sheep preview successfully created!");
    }

    // Apply the selected accessory to the preview sheep.
    private void UpdatePreviewNeck()
    {
        if (_previewCustomiser == null)
            return;

        _previewCustomiser.SelectAccessory(_selectedIndex);
    }

    // Scale and center the preview sheep inside its preview box.
    private void FitSheepInPreviewBox(GameObject sheep, BoxCollider box)
    {
        if (sheep == null || box == null)
            return;

        Renderer[] renderers =
            sheep.GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0)
            return;

        Bounds bounds = GetCombinedBounds(sheep);

        Vector3 boxSize = box.bounds.size;
        Vector3 sheepSize = bounds.size;

        if (sheepSize.x <= 0 || sheepSize.y <= 0 || sheepSize.z <= 0)
            return;

        float scaleFactor = Mathf.Min(
            boxSize.x / sheepSize.x,
            boxSize.y / sheepSize.y,
            boxSize.z / sheepSize.z
        );

        scaleFactor *= _sheepFillPercentage;

        sheep.transform.localScale *= scaleFactor;

        bounds = GetCombinedBounds(sheep);

        sheep.transform.position += box.bounds.center - bounds.center;
    }

    // Update the name, ID and cost of the selected accessory.
    private void UpdateNeckInformation()
    {
        if (_infoUI == null)
        {
            Debug.LogWarning("Neck Info UI is not assigned!", this);
            return;
        }

        if (_neckAccessories == null ||
            _selectedIndex < 0 ||
            _selectedIndex >= _neckAccessories.Length)
            return;

        SheepNeckAccessoryData selectedNeck =
            _neckAccessories[_selectedIndex];

        if (selectedNeck == null)
            return;

        _infoUI.UpdateItem(
            selectedNeck.AccessoryName,
            selectedNeck.AccessoryId,
            selectedNeck.UnlockCost
        );
    }

    // Clean up the preview sheep and displayed accessories.
    private void OnDestroy()
    {
        if (_previewSheep != null)
            Destroy(_previewSheep);

        ClearDisplayedNeck();
    }
}