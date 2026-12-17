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
    [SerializeField] private SheepCustomizationDatabase _database;

    public string CurrentSkinId =>
        _database != null &&
        _database.Skins != null &&
        _currentSkinIndex >= 0 &&
        _currentSkinIndex < _database.Skins.Length &&
        _database.Skins[_currentSkinIndex] != null
            ? _database.Skins[_currentSkinIndex].SkinId
            : null;

    public int CurrentSkinIndex => _remoteSkinIndex.value;

    private int _currentSkinIndex;
    internal SyncVar<int> _remoteSkinIndex = new(0, ownerAuth: true);

    protected override void OnSpawned(bool asServer) {
        base.OnSpawned(asServer);

        //add the SetSkin method to the delegate so your skin will also change for other players
        _remoteSkinIndex.onChanged -= SetSkin;
        _remoteSkinIndex.onChanged += SetSkin;

        SetSkin(_remoteSkinIndex);
    }

    //whenever a player joins, this function will run from you and will send the current skinindex to the other player
    protected override void OnDespawned(bool asServer) {
        base.OnDespawned(asServer);

        _remoteSkinIndex.onChanged -= SetSkin;
    }
    
    //whenever a player joins, this function will run on the joining client and receive the current skinindex for each player
    protected override void OnSerialize(BitPacker packer) {
        base.OnSerialize(packer);
        packer.WriteInteger(_currentSkinIndex, 32);
    }
    
    protected override void OnDeserialize(BitPacker packer) {
        base.OnDeserialize(packer);
        long readIndex = 0;
        packer.ReadInteger(ref readIndex, 32);
        _currentSkinIndex = (int)readIndex;
        _remoteSkinIndex.value = _currentSkinIndex;
    }

    private void Start()
    {
        _currentSkinIndex = _defaultSkinIndex;
        SetSkin(_currentSkinIndex);
    }
    
    public SheepSkinData CurrentSkinData
    {
        get
        {
            int skinIndex = _remoteSkinIndex.value;

            if (_skins == null ||
                skinIndex < 0 ||
                skinIndex >= _skins.Length)
            {
                return null;
            }

            return _skins[skinIndex];
        }
    }
    
    public void NextSkin()
    {
        if (_database == null || _database.Skins == null || _database.Skins.Length == 0) return;

        _currentSkinIndex++;

        if (_currentSkinIndex >= _database.Skins.Length)
        {
            _currentSkinIndex = 0;
        }
        UpdateSkin();
    }

    public void PreviousSkin()
    {
        if (_database == null || _database.Skins == null || _database.Skins.Length == 0) return;

        _currentSkinIndex--;

        if (_currentSkinIndex < 0)
        {
            _currentSkinIndex = _database.Skins.Length - 1;
        }
        UpdateSkin();
    }

    private void UpdateSkin() {
        _remoteSkinIndex.value = _currentSkinIndex;
        SheepSkinData activeSkin = CurrentSkinData;
    }
    
    internal void SetSkin(int index){
        if (_database == null ||
            _database.Skins == null ||
            index < 0 ||
            index >= _database.Skins.Length ||
            _bodyRenderer == null ||
            _woolRenderer == null)
        {
            return;
        }

        if(!_bodyRenderer || !_woolRenderer || _database.Skins.Length == 0) return;
        
        SheepSkinData skin = _database.Skins[index];

        if(!skin) return;

        _bodyRenderer.material = skin.BodyMaterial;
        _woolRenderer.material = skin.WoolMaterial;
    }
}