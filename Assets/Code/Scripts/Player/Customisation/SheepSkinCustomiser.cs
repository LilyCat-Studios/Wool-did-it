using PurrNet;
using UnityEngine;

public class SheepSkinCustomiser : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Renderer _bodyRenderer;
    [SerializeField] private Renderer _woolRenderer;

    [Header("Available Skins")]
    [SerializeField] private SheepSkinData[] _skins;

    public string CurrentSkinId =>
        _skins != null &&
        _currentSkinIndex >= 0 &&
        _currentSkinIndex < _skins.Length &&
        _skins[_currentSkinIndex] != null
            ? _skins[_currentSkinIndex].SkinId
            : null;
    
    private SyncVar<int> _currentSkinIndex = new();

    private void Start()
    {
        UpdateSkin();
        _currentSkinIndex.value = 0;
    }

    public void NextSkin()
    {
        if (_skins.Length == 0) return;

        _currentSkinIndex.value++;

        if (_currentSkinIndex >= _skins.Length)
        {
            _currentSkinIndex.value = 0;
        }
        UpdateSkin();
    }

    public void PreviousSkin()
    {
        if (_skins.Length == 0) return;

        _currentSkinIndex.value--;

        if (_currentSkinIndex < 0)
        {
            _currentSkinIndex.value = _skins.Length - 1;
        }
        UpdateSkin();
    }

    private void UpdateSkin()
    {
        if (_skins == null ||
            _skins.Length == 0 ||
            _bodyRenderer == null ||
            _woolRenderer == null)
        {
            return;
        }
        
        if (!_bodyRenderer || !_woolRenderer || _skins.Length == 0) return;

        SheepSkinData skin = _skins[_currentSkinIndex];

        if (!skin) return;

        _bodyRenderer.material = skin.BodyMaterial;
        _woolRenderer.material = skin.WoolMaterial;
    }
}