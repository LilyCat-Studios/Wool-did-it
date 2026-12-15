using UnityEngine;

public class HatCarousel : MonoBehaviour
{
    [Header("Hat Prefabs")]
    [SerializeField] private GameObject[] hatPrefabs;

    [Header("Display Positions")]
    [SerializeField] private Transform leftPosition;
    [SerializeField] private Transform centerPosition;
    [SerializeField] private Transform rightPosition;

    [Header("Display Boxes")]
    [SerializeField] private BoxCollider leftBox;
    [SerializeField] private BoxCollider centerBox;
    [SerializeField] private BoxCollider rightBox;

    [Header("Preview")]
    [SerializeField] private Transform previewPosition;
    [SerializeField] private BoxCollider previewBox;

    [Header("Scale Settings")]
    [SerializeField, Range(0.1f, 1f)]
    private float boxFillPercentage = 0.85f;

    [Header("Selection")]
    [SerializeField] private int selectedIndex = 0;

    [Header("Sheep Preview")]
    [SerializeField] private GameObject _sheepPrefab;
    [SerializeField] private SheepCustomisationManager _customisationManager;
    [SerializeField] private HatShopInteraction _hatShopInteraction;

    [Header("Sheep Preview Scale")]
    [SerializeField, Range(0.1f, 1f)] private float sheepFillPercentage = 0.85f;

    [Header("Item Information")]
    [SerializeField] private SheepHatData[] _hatData;
    [SerializeField] private CustomizationItemInfoUI _infoUI;

    [Header("Central Outfit Preview")]
    [SerializeField] private CentralOutfitPreview _centralOutfitPreview;

    private GameObject[] displayedHats = new GameObject[3];
    private GameObject _previewSheep;
    private SheepHatCustomiser _previewCustomiser;

    // Initialize the carousel and create the sheep preview.
    private void Start()
    {
        Debug.Log("HatCarousel initialized");

        CreateSheepPreview();
        RefreshCarousel();
        UpdateHatInformation();
        UpdateCentralHat();
    }

    // Select the next hat in the carousel.
    public void NextHat()
    {
        if (hatPrefabs == null || hatPrefabs.Length == 0)
            return;

        selectedIndex = (selectedIndex + 1) % hatPrefabs.Length;

        RefreshCarousel();
        UpdatePreviewHat();
        UpdateCentralHat();
        UpdateHatInformation();

        Debug.Log($"Next hat: {selectedIndex}");
    }

    // Select the previous hat in the carousel.
    public void PreviousHat()
    {
        if (hatPrefabs == null || hatPrefabs.Length == 0)
            return;

        selectedIndex--;

        if (selectedIndex < 0)
            selectedIndex = hatPrefabs.Length - 1;

        RefreshCarousel();
        UpdatePreviewHat();
        UpdateCentralHat();
        UpdateHatInformation();

        Debug.Log($"Previous hat: {selectedIndex}");
    }

    // Refresh the information for the selected hat.
    public void RefreshSelectedItemInfo()
    {
        UpdateHatInformation();
    }

    // Update the three displayed hats around the selection.
    private void RefreshCarousel()
    {
        ClearDisplayedHats();

        if (hatPrefabs == null || hatPrefabs.Length == 0)
            return;

        int leftIndex = (selectedIndex - 1 + hatPrefabs.Length)
                        % hatPrefabs.Length;

        int centerIndex = selectedIndex;

        int rightIndex = (selectedIndex + 1)
                         % hatPrefabs.Length;

        DisplayHat(leftIndex, leftPosition, leftBox, 0);
        DisplayHat(centerIndex, centerPosition, centerBox, 1);
        DisplayHat(rightIndex, rightPosition, rightBox, 2);
    }

    // Instantiate and position a hat in one of the carousel slots.
    private void DisplayHat(
        int index,
        Transform position,
        BoxCollider displayBox,
        int slot)
    {
        if (hatPrefabs == null || hatPrefabs.Length == 0)
            return;

        if (position == null || displayBox == null)
            return;

        if (hatPrefabs[index] == null)
        {
            Debug.LogWarning($"Hat prefab missing at index {index}");
            return;
        }

        GameObject hat = Instantiate(
            hatPrefabs[index],
            position
        );

        hat.transform.localPosition = Vector3.zero;
        hat.transform.localRotation = Quaternion.identity;

        FitHatInBox(hat, displayBox);

        displayedHats[slot] = hat;
    }

    // Scale and center a hat inside its display box.
    private void FitHatInBox(GameObject hat, BoxCollider box)
    {
        Renderer[] renderers = hat.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0 || box == null)
            return;

        // Get combined bounds before scaling.
        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }

        // Get the available box dimensions.
        Vector3 boxSize = box.bounds.size;

        // Get the original dimensions of the hat.
        Vector3 hatSize = bounds.size;

        if (hatSize.x <= 0 || hatSize.y <= 0 || hatSize.z <= 0)
            return;

        // Calculate scale while preserving proportions.
        float scaleFactor = Mathf.Min(
            boxSize.x / hatSize.x,
            boxSize.y / hatSize.y,
            boxSize.z / hatSize.z);

        scaleFactor *= boxFillPercentage;

        // Apply uniform scaling.
        hat.transform.localScale = hat.transform.localScale * scaleFactor;

        // Recalculate bounds.
        bounds = GetCombinedBounds(hat);

        // Center hat inside box.
        Vector3 offset = box.bounds.center - bounds.center;

        hat.transform.position += offset;
    }

    // Calculate the combined bounds of all renderers.
    private Bounds GetCombinedBounds(GameObject hat)
    {
        Renderer[] renderers = hat.GetComponentsInChildren<Renderer>();

        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }

        return bounds;
    }

    // Remove the currently displayed hats.
    private void ClearDisplayedHats()
    {
        for (int i = 0; i < displayedHats.Length; i++)
        {
            if (displayedHats[i] != null)
            {
                Destroy(displayedHats[i]);
                displayedHats[i] = null;
            }
        }
    }

    // Return the index of the currently selected hat.
    public int GetSelectedHat()
    {
        return selectedIndex;
    }

    // Create and configure the independent sheep preview.
    private void CreateSheepPreview()
    {
        // Check whether the required references are assigned.
        if (_sheepPrefab == null)
        {
            Debug.LogError("Sheep Prefab is not assigned in HatCarousel!");
            return;
        }

        if (previewPosition == null)
        {
            Debug.LogError("Preview Position is not assigned in HatCarousel!");
            return;
        }

        if (_customisationManager == null)
        {
            Debug.LogError("Customisation Manager is not assigned!");
            return;
        }

        // Remove an existing preview, if present.
        if (_previewSheep != null)
        {
            Destroy(_previewSheep);
        }

        // Create the preview sheep.
        _previewSheep = Instantiate(
            _sheepPrefab,
            previewPosition,
            false
        );

        _previewSheep.transform.localPosition = Vector3.zero;
        _previewSheep.transform.localRotation = Quaternion.identity;

        if (_hatShopInteraction != null)
        {
            _hatShopInteraction.SetSheepPreview(_previewSheep);
        }
        else
        {
            Debug.LogError("HatShopInteraction is not assigned in HatCarousel!");
        }

        FitSheepInPreviewBox(_previewSheep, previewBox);

        // Find the hat customiser on the preview sheep.
        SheepHatCustomiser previewCustomiser =
            _previewSheep.GetComponentInChildren<SheepHatCustomiser>(true);

        if (previewCustomiser == null)
        {
            Debug.LogError(
                "SheepHatCustomiser was not found on the preview sheep!"
            );
            return;
        }

        Transform hatAnchor = previewCustomiser.transform.transform.Find("sheep/HatHolder");

        if (hatAnchor == null)
        {
            Debug.Log("Hatanchor was not found on preview sheep!");
            return;
        }

        previewCustomiser.SetHeadHolder(hatAnchor);

        // Connect the preview customiser to the manager.
        _previewCustomiser = previewCustomiser;

        _customisationManager.SetPreviewHatCustomiser(previewCustomiser);
        UpdatePreviewHat();
        UpdateHatInformation();

        Debug.Log("Sheep preview successfully created!");
    }

    // Apply the selected hat to the preview sheep.
    private void UpdatePreviewHat()
    {
        if (_previewCustomiser == null)
        {
            Debug.LogWarning("Preview Customiser is not connected!");
            return;
        }

        _previewCustomiser.SelectHat(selectedIndex);
    }

    // Update the selected hat in the central outfit preview.
    private void UpdateCentralHat()
    {
        if (_centralOutfitPreview == null)
        {
            Debug.LogWarning(
                "Central Outfit Preview is not assigned in HatCarousel!",
                this
            );
            return;
        }

        _centralOutfitPreview.SetHat(selectedIndex);
    }

    // Scale and center the preview sheep inside its box.
    private void FitSheepInPreviewBox(GameObject sheep, BoxCollider box)
    {
        if (sheep == null || box == null)
            return;

        Renderer[] renderers = sheep.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogWarning("No renderers found on preview sheep!");
            return;
        }

        // Combine all renderer bounds.
        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }

        Vector3 boxSize = box.bounds.size;
        Vector3 sheepSize = bounds.size;

        if (sheepSize.x <= 0 || sheepSize.y <= 0 || sheepSize.z <= 0)
            return;

        // Calculate scale while preserving proportions.
        float scaleFactor = Mathf.Min(
            boxSize.x / sheepSize.x,
            boxSize.y / sheepSize.y,
            boxSize.z / sheepSize.z
        );

        scaleFactor *= sheepFillPercentage;

        // Apply scale.
        sheep.transform.localScale *= scaleFactor;

        // Recalculate bounds after scaling.
        bounds = GetCombinedBounds(sheep);

        // Center the sheep inside the preview box.
        Vector3 offset = box.bounds.center - bounds.center;

        sheep.transform.position += offset;
    }

    // Update the displayed name, ID and cost of the selected hat.
    private void UpdateHatInformation()
    {
        if (_infoUI == null)
        {
            Debug.LogWarning("Hat Info UI is not assigned!", this);
            return;
        }

        if (_hatData == null ||
            selectedIndex < 0 ||
            selectedIndex >= _hatData.Length)
        {
            Debug.LogWarning("Hat Data is missing or index is invalid!", this);
            return;
        }

        SheepHatData selectedHat = _hatData[selectedIndex];

        if (selectedHat == null)
        {
            Debug.LogWarning("Selected Hat Data is null!", this);
            return;
        }

        _infoUI.UpdateItem(
            selectedHat.HatName,
            selectedHat.HatId,
            selectedHat.UnlockCost
        );
    }
}