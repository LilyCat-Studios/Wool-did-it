using System;
using PurrNet;
using PurrNet.Packing;
using UnityEngine;

public class SheepHatCustomiser : NetworkBehaviour
{
    [Header("Hat Settings")]
    [SerializeField] private Transform _hatHolder;
    [SerializeField] private int _defaultHatIndex = 0;
    [SerializeField] private SheepCustomizationDatabase _database;
    [SerializeField] private LayerMask _hatLayer;


    public string CurrentHatId =>
        _database != null &&
        _database.Hats != null &&
        _currentHatIndex >= 0 &&
        _currentHatIndex < _database.Hats.Length &&
        _database.Hats[_currentHatIndex] != null
            ? _database.Hats[_currentHatIndex].HatId
            : null;

    public int CurrentHatIndex => _remoteHatIndex.value;

    private int _currentHatIndex = 0;
    internal SyncVar<int> _remoteHatIndex = new(0, ownerAuth: true);
    private GameObject _currentHat;

    protected override void OnSpawned(bool asServer)
    {
        base.OnSpawned();

        //add the SetHat method to the delegate so your hat will also change for other players
        _remoteHatIndex.onChanged -= SetHat;
        _remoteHatIndex.onChanged += SetHat;

        SetHat(_remoteHatIndex);
    }

    protected override void OnDespawned(bool asServer)
    {
        base.OnDespawned(asServer);

        _remoteHatIndex.onChanged -= SetHat;
    }

    //whenever a player joins, this function will run from you and will send the current hatindex to the other player
    protected override void OnSerialize(BitPacker packer)
    {
        base.OnSerialize(packer);
        packer.WriteInteger(_currentHatIndex, 32);
    }

    //whenever a player joins, this function will run on the joining client and receive the current hatindex for each player
    protected override void OnDeserialize(BitPacker packer)
    {
        base.OnDeserialize(packer);
        long readIndex = 0;
        packer.ReadInteger(ref readIndex, 32);
        _currentHatIndex = (int)readIndex;
        _remoteHatIndex.value = _currentHatIndex;
    }

    private void Start()
    {
        _currentHatIndex = _defaultHatIndex;
        SetHat(_currentHatIndex);
    }

    public void NextHat()
    {
        if (_database == null || _database.Hats == null || _database.Hats.Length == 0)
            return;

        _currentHatIndex++;

        if (_currentHatIndex >= _database.Hats.Length)
        {
            _currentHatIndex = 0;
        }

        UpdateHat();
    }

    public void PreviousHat()
    {
        if (_database == null || _database.Hats == null || _database.Hats.Length == 0)
            return;

        _currentHatIndex--;
        if (_currentHatIndex < 0)
        {
            _currentHatIndex = _database.Hats.Length - 1;
        }

        UpdateHat();
    }

    private void UpdateHat()
    {
        _remoteHatIndex.value = _currentHatIndex;
    }

    internal void SetHat(int index)
    {
        if (_currentHat)
        {
            if (Application.isPlaying)
            {
                Destroy(_currentHat);
            }
            else
            {
                DestroyImmediate(_currentHat);
            }
            _currentHat = null;
        }
        if (_database == null || _database.Hats == null || index < 0 || index >= _database.Hats.Length || _database.Hats[index] == null)
            return;

        SheepHatData hat = _database.Hats[index];
        if (hat.HatPrefab)
        {
            _currentHat = Instantiate(hat.HatPrefab, _hatHolder);

            int layerIndex = GetLayerFromMask(_hatLayer);
            if (layerIndex == -1)
            {
                layerIndex = LayerMask.NameToLayer("Sheep");
            }
            if (layerIndex != -1)
            {
                SetLayerRecursively(_currentHat, layerIndex);
            }

            if (hat.HatOffset)
            {
                _currentHat.transform.SetLocalPositionAndRotation(hat.HatOffset.position, hat.HatOffset.localRotation);
            }
        }
    }

    private int GetLayerFromMask(LayerMask mask)
    {
        int value = mask.value;
        if (value == 0) return -1;
        return Mathf.RoundToInt(Mathf.Log(value, 2));
    }

    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }
}