using PurrNet;
using PurrNet.Packing;
using UnityEngine;

public class SheepSkinCustomiser : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private Renderer _bodyRenderer;
    [SerializeField] private Renderer _woolRenderer;

    [Header("Available Skins")]
    [SerializeField] private int _defaultSkinIndex = 0; 
    [SerializeField] private SheepSkinData[] _skins;

    public string CurrentSkinId =>
        _skins != null &&
        _currentSkinIndex >= 0 &&
        _currentSkinIndex < _skins.Length &&
        _skins[_currentSkinIndex] != null
            ? _skins[_currentSkinIndex].SkinId
            : null;

    private int _currentSkinIndex;
    private SyncVar<int> _remoteSkinIndex = new(0, ownerOnly: false);

    protected override void OnSpawned(bool asServer) {
        base.OnSpawned(asServer);

        _remoteSkinIndex.onChanged -= SetSkin;
        _remoteSkinIndex.onChanged += SetSkin;

        UpdateSkin();
    }

    protected override void OnDespawned(bool asServer) {
        base.OnDespawned(asServer);

        _remoteSkinIndex.onChanged -= SetSkin;
    }

    protected override void OnDeserialize(BitPacker packer) {
        base.OnDeserialize(packer);
        
        UpdateSkin();
    }

    private void Start()
    {
        _currentSkinIndex = _defaultSkinIndex;
    }

    public void NextSkin()
    {
        if (_skins.Length == 0) return;

        _currentSkinIndex++;

        if (_currentSkinIndex >= _skins.Length)
        {
            _currentSkinIndex = 0;
        }
        UpdateSkin();
    }

    public void PreviousSkin()
    {
        if (_skins.Length == 0) return;

        _currentSkinIndex--;

        if (_currentSkinIndex < 0)
        {
            _currentSkinIndex = _skins.Length - 1;
        }
        UpdateSkin();
    }

    private void UpdateSkin() {
        _remoteSkinIndex.value = _currentSkinIndex;
    }
    
    private void SetSkin(int index){
        if (_skins == null ||
        _skins.Length == 0 ||
            _bodyRenderer == null ||
            _woolRenderer == null)
        {
            return;
        }

        if(!_bodyRenderer || !_woolRenderer || _skins.Length == 0) return;

        SheepSkinData skin = _skins[index];

        if(!skin) return;

        _bodyRenderer.material = skin.BodyMaterial;
        _woolRenderer.material = skin.WoolMaterial;
    }
}