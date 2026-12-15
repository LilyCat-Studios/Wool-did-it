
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

    public void NextSkin()
    {
        if (_skins == null || _skins.Length == 0)
            return;

        _currentSkinIndex =
            (_currentSkinIndex + 1) % _skins.Length;

        UpdateSkin();
    }

    public void PreviousSkin()
    {
        if (_skins == null || _skins.Length == 0)
            return;

        _currentSkinIndex =
            (_currentSkinIndex - 1 + _skins.Length) % _skins.Length;

        UpdateSkin();
    }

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

        // Use the selected color if one was chosen.
        // Otherwise use the default skin wool material.
        Material woolMaterial = _selectedWoolMaterial != null
            ? _selectedWoolMaterial
            : skin.WoolMaterial;

        ApplyWoolMaterial(woolMaterial);
    }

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
