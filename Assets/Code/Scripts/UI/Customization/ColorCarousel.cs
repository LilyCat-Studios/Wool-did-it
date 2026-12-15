using UnityEngine;

public class ColorCarousel : MonoBehaviour
{
    [Header("Skin Data")]
    [SerializeField] private SheepSkinData[] _skinData;

    [Header("Color Display")]
    [SerializeField] private Renderer _colorSphere;

    [Header("Sheep Preview")]
    [SerializeField] private GameObject _sheepPrefab;
    [SerializeField] private Transform _previewPosition;
    [SerializeField] private HatShopInteraction _hatShopInteraction;

    [Header("Selection")]
    [SerializeField] private int _selectedIndex = 0;

    [Header("Item Information")]
    [SerializeField] private CustomizationItemInfoUI _infoUI;

    [Header("Central Outfit Preview")]
    [SerializeField] private CentralOutfitPreview _centralOutfitPreview;

    private GameObject _previewSheep;
    private SheepSkinCustomiser _previewSkinCustomiser;

    // Create the preview sheep and select the starting color.
    private void Start()
    {
        CreateSheepPreview();

        if (_skinData == null || _skinData.Length == 0)
        {
            Debug.LogError("No skin data assigned!", this);
            return;
        }

        SelectColor(_selectedIndex);
    }

    // Create an independent sheep for the color preview.
    private void CreateSheepPreview()
    {
        if (_sheepPrefab == null || _previewPosition == null)
        {
            Debug.LogError("Sheep prefab or preview position is missing!");
            return;
        }

        _previewSheep = Instantiate(
            _sheepPrefab,
            _previewPosition.position,
            _previewPosition.rotation * Quaternion.Euler(0f, 90f, 0f)
        );

        _previewSkinCustomiser =
            _previewSheep.GetComponentInChildren<SheepSkinCustomiser>(true);

        if (_previewSkinCustomiser == null)
        {
            Debug.LogError("No SheepSkinCustomiser found on preview sheep!");
        }

        if (_hatShopInteraction != null)
        {
            _hatShopInteraction.SetSheepPreview(_previewSheep);
        }
        else
        {
            Debug.LogError("HatShopInteraction is not assigned!", this);
        }
    }

    // Select the next color in the list.
    public void NextColor()
    {
        if (_skinData == null || _skinData.Length == 0)
            return;

        _selectedIndex = (_selectedIndex + 1) % _skinData.Length;

        SelectColor(_selectedIndex);
    }

    // Select the previous color in the list.
    public void PreviousColor()
    {
        if (_skinData == null || _skinData.Length == 0)
            return;

        _selectedIndex =
            (_selectedIndex - 1 + _skinData.Length) % _skinData.Length;

        SelectColor(_selectedIndex);
    }

    // Apply the selected color to the previews and update the UI.
    public void SelectColor(int index)
    {
        if (_skinData == null ||
            index < 0 ||
            index >= _skinData.Length)
        {
            Debug.LogWarning("Invalid skin index: " + index);
            return;
        }

        _selectedIndex = index;

        SheepSkinData selectedSkin = _skinData[_selectedIndex];

        if (selectedSkin == null)
        {
            Debug.LogWarning("Selected skin data is missing!");
            return;
        }

        Material selectedMaterial = selectedSkin.WoolMaterial;

        if (selectedMaterial == null)
        {
            Debug.LogWarning("Selected wool material is missing!");
            return;
        }

        // Update the color sphere.
        if (_colorSphere != null)
        {
            _colorSphere.sharedMaterial = selectedMaterial;
        }

        // Update the independent preview sheep.
        if (_previewSkinCustomiser != null)
        {
            _previewSkinCustomiser.SetWoolMaterial(selectedMaterial);
        }

        // Update name, cost and unlock status.
        UpdateColorInformation();
        UpdateCentralColor();

        Debug.Log("Selected wool color: " + selectedSkin.SkinName);
    }

    // Send the selected color to the central outfit preview.
    private void UpdateCentralColor()
    {
        if (_centralOutfitPreview == null)
        {
            Debug.LogWarning(
                "Central Outfit Preview is not assigned in ColorCarousel!",
                this
            );
            return;
        }

        SheepSkinData selectedSkin = _skinData[_selectedIndex];

        _centralOutfitPreview.SetWoolColor(
            selectedSkin.SkinId,
            selectedSkin.WoolMaterial
        );
    }

    // Update the displayed item name, ID and cost.
    private void UpdateColorInformation()
    {
        if (_infoUI == null)
        {
            Debug.LogWarning("Color Info UI is not assigned!", this);
            return;
        }

        if (_skinData == null ||
            _selectedIndex < 0 ||
            _selectedIndex >= _skinData.Length)
            return;

        SheepSkinData selectedSkin = _skinData[_selectedIndex];

        if (selectedSkin == null)
            return;

        _infoUI.UpdateItem(
            selectedSkin.SkinName,
            selectedSkin.SkinId,
            selectedSkin.UnlockCost
        );
    }

    // Refresh the displayed information for the selected item.
    public void RefreshSelectedItemInfo()
    {
        UpdateColorInformation();
    }

    // Destroy the preview sheep when this object is destroyed.
    private void OnDestroy()
    {
        if (_previewSheep != null)
        {
            Destroy(_previewSheep);
        }
    }
}