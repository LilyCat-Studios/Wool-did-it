
using UnityEngine;

public class SheepSkinCustomiser : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Renderer _bodyRenderer; // Renderer of the sheep's body.
    [SerializeField] private Renderer[] _woolRenderer; // Renderers of the wool.

    [Header("Available Skins")]
    [SerializeField] private SheepSkinData[] _skins; // Available skins.

    private int _currentSkinIndex = 0;
    private Material _selectedWoolMaterial;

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

    // Applies the selected skin and wool material.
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

        if (_bodyRenderer != null)
            _bodyRenderer.material = skin.BodyMaterial;

        // Uses the selected color or the default skin material.
        Material woolMaterial = _selectedWoolMaterial != null
            ? _selectedWoolMaterial
            : skin.WoolMaterial;

        ApplyWoolMaterial(woolMaterial);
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
