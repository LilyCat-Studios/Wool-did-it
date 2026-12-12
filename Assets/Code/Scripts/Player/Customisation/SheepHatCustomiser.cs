using System;
using PurrNet;
using PurrNet.Packing;
using UnityEngine;

public class SheepHatCustomiser : NetworkBehaviour
{
    [Header("Hat Settings")]
    [SerializeField] private Transform _hatHolder;
    [SerializeField] private int _defaultHatIndex = 0; 
    [SerializeField] private SheepHatData[] _hats;
    
    public string CurrentHatId =>
        _hats != null &&
        _currentHatIndex >= 0 &&
        _currentHatIndex < _hats.Length &&
        _hats[_currentHatIndex] != null
            ? _hats[_currentHatIndex].HatId
            : null;
    
    private int _currentHatIndex = 0;
    private SyncVar<int> _remoteHatIndex = new(0, ownerAuth:true);
    private GameObject _currentHat;

    protected override void OnSpawned(bool asServer) {
        base.OnSpawned();

        _remoteHatIndex.onChanged -= SetHat;
        _remoteHatIndex.onChanged += SetHat;
        
        SetHat(_remoteHatIndex);
    }

    protected override void OnDespawned(bool asServer) {
        base.OnDespawned(asServer);

        _remoteHatIndex.onChanged -= SetHat;
    }

    protected override void OnSerialize(BitPacker packer) {
        base.OnSerialize(packer);
        packer.WriteInteger(_currentHatIndex, 32);
    }
    
    protected override void OnDeserialize(BitPacker packer) {
        base.OnDeserialize(packer);
        long readIndex = 0;
        packer.ReadInteger(ref readIndex, 4);
        _currentHatIndex = (int)readIndex;
        _remoteHatIndex.value = _currentHatIndex;
    }
    
    private void Start() {
        _currentHatIndex = _defaultHatIndex;
    }

    public void NextHat()
    {
        if (_hats == null || _hats.Length == 0)
            return;
        
        _currentHatIndex++;

        if (_currentHatIndex >= _hats.Length)
        {
            _currentHatIndex = 0;
        }

        UpdateHat();
    }

    public void PreviousHat()
    {
        if (_hats == null || _hats.Length == 0)
            return;
        
        _currentHatIndex--;
        if (_currentHatIndex < 0)
        {
            _currentHatIndex = _hats.Length - 1;
        }

        UpdateHat();
    }

    private void UpdateHat() {
        _remoteHatIndex.value = _currentHatIndex;
        // if (_currentHat != null)
        // {
        //     if (Application.isPlaying)
        //         Destroy(_currentHat);
        //     else
        //         DestroyImmediate(_currentHat);
        //
        //     _currentHat = null;
        // }
        //
        // SheepHatData selectedHat = _hats[_currentHatIndex];
        //
        // if (selectedHat == null || selectedHat.HatPrefab == null)
        //     return;
        //
        // _currentHat = Instantiate(selectedHat.HatPrefab, _hatHolder);
        // _currentHat.transform.localPosition = Vector3.zero;
        // _currentHat.transform.localRotation = Quaternion.identity;
    }

    private void SetHat(int index) {
        if(_currentHat) {
            Destroy(_currentHat);
            _currentHat = null;
        }
        if(_hats[index] && _hats[index].HatPrefab) {
            _currentHat = Instantiate(_hats[index].HatPrefab, _hatHolder);
            _currentHat.transform.localPosition = _hats[index].HatOffset.position;
            _currentHat.transform.localRotation = _hats[index].HatOffset.localRotation;
        }
    }
}