using System;
using PurrNet;
using UnityEngine;

public class SheepOutfitNetwork : NetworkBehaviour
{
    [Header("Synchronized Outfit IDs")]
    // Sync outfit IDs across the network. Only the owner can change them.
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

    // Public access to the synchronized outfit IDs.
    public string HatId => _hatId.value;
    public string SkinId => _skinId.value;
    public string NeckId => _neckId.value;
    public string AdornmentId => _adornmentId.value;

    // Subscribe to changes and notify listeners when the object spawns.
    protected override void OnSpawned(bool asServer)
    {
        base.OnSpawned(asServer);

        _hatId.onChanged += OnAnyOutfitValueChanged;
        _skinId.onChanged += OnAnyOutfitValueChanged;
        _neckId.onChanged += OnAnyOutfitValueChanged;
        _adornmentId.onChanged += OnAnyOutfitValueChanged;

        NotifyOutfitChanged();
    }

    // Set the outfit IDs if this client owns the sheep.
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

    // Notify listeners when any synchronized outfit ID changes.
    private void OnAnyOutfitValueChanged(string value)
    {
        NotifyOutfitChanged();
    }

    // Send all current outfit IDs to subscribed components.
    private void NotifyOutfitChanged()
    {
        OnOutfitReceived?.Invoke(
            _hatId.value,
            _skinId.value,
            _neckId.value,
            _adornmentId.value
        );
    }
}