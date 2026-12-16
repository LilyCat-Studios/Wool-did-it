using UnityEngine;

public class SheepSkinCustomiser : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Renderer _bodyRenderer;
    [SerializeField] private Renderer[] _woolRenderer;

    [Header("Available Skins")]
    [SerializeField] private SheepSkinData[] _skins;

    private int _currentSkinIndex = 0;
    private Material _selectedWoolMaterial;
    private Material _selectedBodyMaterial;

    // Returns the ID of the selected skin.
    public string CurrentSkinId =>
        _skins != null &&
        _currentSkinIndex >= 0 &&
        _currentSkinIndex < _skins.Length &&
        _skins[_currentSkinIndex] != null
            ? _skins[_currentSkinIndex].SkinId
            : null;

    private void Start()
    {
        UpdateSkin();
    }

    // Selects the next skin.
    public void NextSkin()
    {
        if (_skins == null || _skins.Length == 0)
            return;

        _currentSkinIndex =
            (_currentSkinIndex + 1) % _skins.Length;

        UpdateSkin();
    }

    // Selects the previous skin.
    public void PreviousSkin()
    {
        if (_skins == null || _skins.Length == 0)
            return;

        _currentSkinIndex =
            (_currentSkinIndex - 1 + _skins.Length) % _skins.Length;

        UpdateSkin();
    }

    // Selects a skin by index.
    public void SelectSkin(int index)
    {
        if (_skins == null || index < 0 || index >= _skins.Length)
        {
            Debug.LogWarning("Invalid skin index: " + index);
            return;
        }

        _currentSkinIndex = index;
        UpdateSkin();
    }

    // Applies both the body and wool materials from a skin.
    public void SetSkin(SheepSkinData skin)
    {
        if (skin == null)
        {
            Debug.LogWarning("Skin data is missing!");
            return;
        }

        _selectedBodyMaterial = skin.BodyMaterial;
        _selectedWoolMaterial = skin.WoolMaterial;

        // Keep the current index in sync with the selected skin.
        if (_skins != null)
        {
            for (int i = 0; i < _skins.Length; i++)
            {
                if (_skins[i] != null && _skins[i].SkinId == skin.SkinId)
                {
                    _currentSkinIndex = i;
                    break;
                }
            }
        }

        ApplyBodyMaterial(_selectedBodyMaterial);
        ApplyWoolMaterial(_selectedWoolMaterial);
    }

    // Sets a custom wool material.
    public void SetWoolMaterial(Material material)
    {
        if (material == null)
        {
            Debug.LogWarning("Wool material is missing!");
            return;
        }

        _selectedWoolMaterial = material;
        ApplyWoolMaterial(material);
    }

    // Applies the selected skin and its materials.
    private void UpdateSkin()
    {
        if (_skins == null ||
            _skins.Length == 0 ||
            _currentSkinIndex >= _skins.Length)
        {
            return;
        }

        SheepSkinData skin = _skins[_currentSkinIndex];

        if (skin == null)
            return;

        Material bodyMaterial = _selectedBodyMaterial != null
            ? _selectedBodyMaterial
            : skin.BodyMaterial;

        Material woolMaterial = _selectedWoolMaterial != null
            ? _selectedWoolMaterial
            : skin.WoolMaterial;

        ApplyBodyMaterial(bodyMaterial);
        ApplyWoolMaterial(woolMaterial);
    }

    // Applies the material to the sheep's body.
    private void ApplyBodyMaterial(Material material)
    {
        if (_bodyRenderer != null && material != null)
            _bodyRenderer.material = material;
    }

    // Applies the material to all wool renderers.
    private void ApplyWoolMaterial(Material material)
    {
        if (material == null || _woolRenderer == null)
            return;

        foreach (Renderer renderer in _woolRenderer)
        {
            if (renderer != null)
                renderer.material = material;
        }
    }
}
