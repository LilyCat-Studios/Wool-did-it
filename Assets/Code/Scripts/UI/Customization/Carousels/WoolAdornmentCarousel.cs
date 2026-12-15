using UnityEngine;

public class WoolAdornmentCarousel : MonoBehaviour
{
    [Header("Wool Adornments")]
    [SerializeField] private SheepWoolAdornmentData[] _adornments;

    [Header("Display Positions")]
    [SerializeField] private Transform _leftPosition;
    [SerializeField] private Transform _centerPosition;
    [SerializeField] private Transform _rightPosition;

    [Header("Display Boxes")]
    [SerializeField] private BoxCollider _leftBox;
    [SerializeField] private BoxCollider _centerBox;
    [SerializeField] private BoxCollider _rightBox;

    [Header("Sheep Preview")]
    [SerializeField] private GameObject _sheepPrefab;
    [SerializeField] private Transform _previewPosition;
    [SerializeField] private BoxCollider _previewBox;

    [SerializeField] private SheepCustomisationManager _customisationManager;

    [Header("Item Information")]
    [SerializeField] private CustomizationItemInfoUI _infoUI;

    [Header("Scale Settings")]
    [SerializeField, Range(0.1f, 1f)]
    private float _boxFillPercentage = 0.85f;

    [SerializeField, Range(0.1f, 1f)]
    private float _sheepFillPercentage = 0.85f;

    [Header("Shop")]
    [SerializeField] private HatShopInteraction _shopInteraction;

    [Header("Central Outfit Preview")]
    [SerializeField] private CentralOutfitPreview _centralOutfitPreview;

    private int _selectedIndex;

    private GameObject[] _displayedAdornments = new GameObject[3];

    private GameObject _previewSheep;
    private SheepWoolAdornmentCustomiser _previewCustomiser;

    private void Start()
    {
        Debug.Log("WoolAdornmentCarousel initialized");

        // Check if wool adornments are assigned.
        if (_adornments == null || _adornments.Length == 0)
        {
            Debug.LogError("No wool adornments assigned!", this);
            return;
        }

        // Make sure the selected index is valid.
        _selectedIndex = Mathf.Clamp(
            _selectedIndex, 0, _adornments.Length - 1
        );

        CreateSheepPreview();
        RefreshCarousel();
        UpdateAdornmentInformation();
        UpdateCentralAdornment();
    }

    // Select the next wool adornment.
    public void NextAdornment()
    {
        if (_adornments == null || _adornments.Length == 0)
            return;

        _selectedIndex =
            (_selectedIndex + 1) % _adornments.Length;

        RefreshCarousel();
        UpdatePreviewAdornment();
        UpdateCentralAdornment();
        UpdateAdornmentInformation();

        Debug.Log($"Next Adornment: {_selectedIndex}");
    }

    // Select the previous wool adornment.
    public void PreviousAdornment()
    {
        if (_adornments == null || _adornments.Length == 0)
            return;

        _selectedIndex =
            (_selectedIndex - 1 + _adornments.Length)
            % _adornments.Length;

        RefreshCarousel();
        UpdatePreviewAdornment();
        UpdateCentralAdornment();
        UpdateAdornmentInformation();

        Debug.Log($"Previous Adornment: {_selectedIndex}");
    }

    // Update the selected adornment on the central outfit preview.
    private void UpdateCentralAdornment()
    {
        if (_centralOutfitPreview == null)
        {
            Debug.LogWarning("Central Outfit Preview is not assigned!", this);
            return;
        }

        _centralOutfitPreview.SetWoolAdornment(_adornments,
            _selectedIndex);
    }

    // Refresh all three carousel display positions.
    private void RefreshCarousel()
    {
        ClearDisplayedAdornments();

        if (_adornments == null || _adornments.Length == 0)
            return;

        int leftIndex =
            (_selectedIndex - 1 + _adornments.Length)
            % _adornments.Length;

        int centerIndex = _selectedIndex;

        int rightIndex =
            (_selectedIndex + 1) % _adornments.Length;

        DisplayAdornment(leftIndex, _leftPosition, _leftBox, 0);
        DisplayAdornment(centerIndex, _centerPosition, _centerBox, 1);
        DisplayAdornment(rightIndex, _rightPosition, _rightBox, 2);
    }

    // Create and position an adornment in one carousel slot.
    private void DisplayAdornment(
        int index,
        Transform position,
        BoxCollider displayBox,
        int slot)
    {
        if (position == null || displayBox == null)
            return;

        SheepWoolAdornmentData data = _adornments[index];

        if (data == null || data.AdornmentPrefab == null)
        {
            Debug.LogWarning(
                $"Adornment prefab missing at index {index}", this
            );
            return;
        }

        GameObject adornment = Instantiate(
            data.AdornmentPrefab,
            position
        );

        adornment.transform.localPosition = Vector3.zero;
        adornment.transform.localRotation = Quaternion.identity;
        adornment.transform.localScale = Vector3.one;

        FitAdornmentInBox(adornment, displayBox);

        _displayedAdornments[slot] = adornment;
    }

    // Scale and center the adornment inside its display box.
    private void FitAdornmentInBox(GameObject adornment, BoxCollider box)
    {
        if (adornment == null || box == null)
            return;

        Renderer[] renderers =
            adornment.GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0)
            return;

        Bounds bounds = GetCombinedBounds(adornment);

        Vector3 boxSize = box.bounds.size;
        Vector3 adornmentSize = bounds.size;

        if (adornmentSize.x <= 0 ||
            adornmentSize.y <= 0 ||
            adornmentSize.z <= 0)
            return;

        float scaleFactor = Mathf.Min(
            boxSize.x / adornmentSize.x,
            boxSize.y / adornmentSize.y,
            boxSize.z / adornmentSize.z
        );

        scaleFactor *= _boxFillPercentage;

        adornment.transform.localScale *= scaleFactor;

        bounds = GetCombinedBounds(adornment);

        adornment.transform.position +=
            box.bounds.center - bounds.center;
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

    // Remove the currently displayed adornments.
    private void ClearDisplayedAdornments()
    {
        for (int i = 0; i < _displayedAdornments.Length; i++)
        {
            if (_displayedAdornments[i] != null)
            {
                Destroy(_displayedAdornments[i]);
                _displayedAdornments[i] = null;
            }
        }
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
            _previewPosition.rotation * Quaternion.Euler(0f, 0f, 0f)
        );

        _previewCustomiser =
            _previewSheep.GetComponentInChildren
            <SheepWoolAdornmentCustomiser>(true);

        if (_previewCustomiser == null)
        {
            Debug.LogError(
                "SheepWoolAdornmentCustomiser not found on preview sheep!",
                this
            );
            return;
        }

        _previewCustomiser.SetAdornments(_adornments);

        // Connect the preview customiser to the customization manager.
        if (_customisationManager != null)
        {
            _customisationManager.SetPreviewWoolAdornmentCustomiser(
                _previewCustomiser
            );
        }

        // Register the preview sheep with the shop.
        if (_shopInteraction != null)
            _shopInteraction.SetSheepPreview(_previewSheep);

        FitSheepInPreviewBox(_previewSheep, _previewBox);

        UpdatePreviewAdornment();

        Debug.Log("Wool Adornment sheep preview created!");
    }

    // Apply the selected adornment to the preview sheep.
    private void UpdatePreviewAdornment()
    {
        if (_previewCustomiser == null)
            return;

        _previewCustomiser.SelectAdornment(_selectedIndex);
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

        if (sheepSize.x <= 0 ||
            sheepSize.y <= 0 ||
            sheepSize.z <= 0)
            return;

        float scaleFactor = Mathf.Min(
            boxSize.x / sheepSize.x,
            boxSize.y / sheepSize.y,
            boxSize.z / sheepSize.z
        );

        scaleFactor *= _sheepFillPercentage;

        sheep.transform.localScale *= scaleFactor;

        bounds = GetCombinedBounds(sheep);

        sheep.transform.position +=
            box.bounds.center - bounds.center;
    }

    // Update the name, ID and cost of the selected adornment.
    private void UpdateAdornmentInformation()
    {
        if (_infoUI == null)
        {
            Debug.LogWarning("Wool Adornment Info UI is not assigned!", this);
            return;
        }

        if (_adornments == null ||
            _selectedIndex < 0 ||
            _selectedIndex >= _adornments.Length)
            return;

        SheepWoolAdornmentData selectedAdornment =
            _adornments[_selectedIndex];

        if (selectedAdornment == null)
            return;

        _infoUI.UpdateItem(
            selectedAdornment.AdornmentName,
            selectedAdornment.AdornmentId,
            selectedAdornment.UnlockCost
        );
    }

    // Refresh the information for the currently selected item.
    public void RefreshSelectedItemInfo()
    {
        UpdateAdornmentInformation();
    }

    // Clean up the preview sheep and displayed adornments.
    private void OnDestroy()
    {
        if (_previewSheep != null)
            Destroy(_previewSheep);

        ClearDisplayedAdornments();
    }
}