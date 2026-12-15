using System;
using PurrNet;
using UnityEngine;

public class SheepOutfitNetwork : NetworkBehaviour
{
    [Header("Synchronized Outfit IDs")]
    private readonly SyncVar<string> _hatId =
        new(string.Empty, ownerAuth: true);

    private readonly SyncVar<string> _skinId =
        new(string.Empty, ownerAuth: true);

    private readonly SyncVar<string> _neckId =
        new(string.Empty, ownerAuth: true);

    private readonly SyncVar<string> _adornmentId =
        new(string.Empty, ownerAuth: true);

    public event Action<string, string, string, string> OnOutfitReceived;
    
    public bool IsOwner => isOwner;

    public string HatId => _hatId.value;
    public string SkinId => _skinId.value;
    public string NeckId => _neckId.value;
    public string AdornmentId => _adornmentId.value;

    protected override void OnSpawned(bool asServer)
    {
        base.OnSpawned(asServer);

        _hatId.onChanged += OnAnyOutfitValueChanged;
        _skinId.onChanged += OnAnyOutfitValueChanged;
        _neckId.onChanged += OnAnyOutfitValueChanged;
        _adornmentId.onChanged += OnAnyOutfitValueChanged;

        NotifyOutfitChanged();
    }

    private void OnAnyOutfitValueChanged(string value)
    {
        NotifyOutfitChanged();
    }

    private void NotifyOutfitChanged()
    {
        OnOutfitReceived?.Invoke(
            _hatId.value,
            _skinId.value,
            _neckId.value,
            _adornmentId.value
        );
    }

    public bool SetOutfit(
        string hatId,
        string skinId,
        string neckId,
        string adornmentId)
    {
        if (!isOwner)
        {
            Debug.LogWarning(
                "Only the owning player can change this outfit.",
                this
            );
            return false;
        }

        _hatId.value = hatId ?? string.Empty;
        _skinId.value = skinId ?? string.Empty;
        _neckId.value = neckId ?? string.Empty;
        _adornmentId.value = adornmentId ?? string.Empty;

        return true;
    }
}