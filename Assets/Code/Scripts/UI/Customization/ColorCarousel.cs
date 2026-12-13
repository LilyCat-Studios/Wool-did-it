
using UnityEngine;

public class ColorCarousel : MonoBehaviour
{
    [Header("Wool Materials")]
    [SerializeField] private Material[] _woolMaterials;

    [Header("Color Display")]
    [SerializeField] private Renderer _colorSphere;

    [Header("Sheep Preview")]
    [SerializeField] private GameObject _sheepPrefab;
    [SerializeField] private Transform _previewPosition;
    [SerializeField] private HatShopInteraction _hatShopInteraction;

    [Header("Selection")]
    [SerializeField] private int _selectedIndex = 0;

    private GameObject _previewSheep;
    private SheepSkinCustomiser _previewSkinCustomiser;

    private void Start()
    {
        CreateSheepPreview();

        if (_woolMaterials == null || _woolMaterials.Length == 0)
        {
            Debug.LogError("No wool materials assigned!");
            return;
        }

        SelectColor(_selectedIndex);
    }

    private void CreateSheepPreview()
    {
        if (_sheepPrefab == null || _previewPosition == null)
        {
            Debug.LogError("Sheep prefab or preview position is missing!");
            return;
        }

        // Create an independent preview sheep.
        _previewSheep = Instantiate(
            _sheepPrefab,
            _previewPosition.position,
            _previewPosition.rotation * Quaternion.Euler(0f, 90f, 0f)
        );

        // Find the skin customiser on the preview sheep.
        _previewSkinCustomiser =
            _previewSheep.GetComponentInChildren<SheepSkinCustomiser>(true);

        if (_previewSkinCustomiser == null)
        {
            Debug.LogError(
                "No SheepSkinCustomiser found on preview sheep!"
            );
            
        }
        if (_hatShopInteraction != null)
        {
            _hatShopInteraction.SetSheepPreview(_previewSheep);
        }
        else
        {
            Debug.LogError("HatShopInteraction is not assigned in HatCarousel!");
        }
    }

    public void NextColor()
    {
        if (_woolMaterials == null || _woolMaterials.Length == 0)
            return;

        _selectedIndex = (_selectedIndex + 1) % _woolMaterials.Length;

        SelectColor(_selectedIndex);
    }

    public void PreviousColor()
    {
        if (_woolMaterials == null || _woolMaterials.Length == 0)
            return;

        _selectedIndex =
            (_selectedIndex - 1 + _woolMaterials.Length) % _woolMaterials.Length;

        SelectColor(_selectedIndex);
    }

    public void SelectColor(int index)
    {
        if (_woolMaterials == null ||
            index < 0 ||
            index >= _woolMaterials.Length)
        {
            Debug.LogWarning("Invalid wool color index: " + index);
            return;
        }

        _selectedIndex = index;

        Material selectedMaterial = _woolMaterials[_selectedIndex];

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

        // Update the wool on the preview sheep.
        if (_previewSkinCustomiser != null)
        {
            _previewSkinCustomiser.SetWoolMaterial(selectedMaterial);
        }

        Debug.Log("Selected wool color: " + selectedMaterial.name);
    }

    private void OnDestroy()
    {
        // Clean up the preview sheep when this object is destroyed.
        if (_previewSheep != null)
        {
            Destroy(_previewSheep);
        }
    }
}
