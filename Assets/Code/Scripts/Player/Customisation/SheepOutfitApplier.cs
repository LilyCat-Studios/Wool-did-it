using UnityEngine;

public class SheepOutfitApplier : MonoBehaviour
{
    [Header("Network")]
    [SerializeField] private SheepOutfitNetwork _outfitNetwork;

    [Header("Real Sheep Customisers")]
    [SerializeField] private SheepHatCustomiser _hatCustomiser;
    [SerializeField] private SheepSkinCustomiser _skinCustomiser;
    [SerializeField] private SheepNeckAccessoryCustomiser _neckCustomiser;
    [SerializeField] private SheepWoolAdornmentCustomiser _adornmentCustomiser;

    [Header("Available Outfit Data")]
    [SerializeField] private SheepHatData[] _hats;
    [SerializeField] private SheepSkinData[] _skins;
    [SerializeField] private SheepNeckAccessoryData[] _neckAccessories;
    [SerializeField] private SheepWoolAdornmentData[] _adornments;

    // Subscribe to outfit updates and apply the current outfit.
    private void Start()
    {
        if (_outfitNetwork == null)
            _outfitNetwork = GetComponent<SheepOutfitNetwork>();

        if (_outfitNetwork == null)
        {
            Debug.LogError("SheepOutfitNetwork is missing!", this);
            return;
        }

        _outfitNetwork.OnOutfitReceived += ApplyOutfit;

        // Apply the current outfit, including when this player
        // joins after another player has already equipped items.
        ApplyOutfit(
            _outfitNetwork.HatId,
            _outfitNetwork.SkinId,
            _outfitNetwork.NeckId,
            _outfitNetwork.AdornmentId
        );
    }

    // Unsubscribe when the object is destroyed.
    private void OnDestroy()
    {
        if (_outfitNetwork != null)
            _outfitNetwork.OnOutfitReceived -= ApplyOutfit;
    }

    // Apply all received outfit items to the sheep.
    private void ApplyOutfit(
        string hatId,
        string skinId,
        string neckId,
        string adornmentId)
    {
        ApplyHat(hatId);
        ApplySkin(skinId);
        ApplyNeckAccessory(neckId);
        ApplyWoolAdornment(adornmentId);
    }

    // Find and equip the hat matching the received ID.
    private void ApplyHat(string id)
    {
        if (string.IsNullOrEmpty(id) || _hatCustomiser == null)
            return;

        for (int i = 0; i < _hats.Length; i++)
        {
            if (_hats[i] != null && _hats[i].HatId == id)
            {
                _hatCustomiser.SelectHat(i);
                return;
            }
        }

        Debug.LogWarning("Hat ID not found: " + id, this);
    }

    // Find and apply the skin and its wool material.
    private void ApplySkin(string id)
    {
        if (string.IsNullOrEmpty(id) || _skinCustomiser == null)
            return;

        for (int i = 0; i < _skins.Length; i++)
        {
            if (_skins[i] != null && _skins[i].SkinId == id)
            {
                _skinCustomiser.SelectSkin(i);
                _skinCustomiser.SetWoolMaterial(_skins[i].WoolMaterial);
                return;
            }
        }

        Debug.LogWarning("Skin ID not found: " + id, this);
    }

    // Find and equip the neck accessory matching the received ID.
    private void ApplyNeckAccessory(string id)
    {
        if (string.IsNullOrEmpty(id) || _neckCustomiser == null)
            return;

        _neckCustomiser.SetAccessories(_neckAccessories);

        for (int i = 0; i < _neckAccessories.Length; i++)
        {
            if (_neckAccessories[i] != null &&
                _neckAccessories[i].AccessoryId == id)
            {
                _neckCustomiser.SelectAccessory(i);
                return;
            }
        }

        Debug.LogWarning("Neck accessory ID not found: " + id, this);
    }

    // Find and equip the wool adornment matching the received ID.
    private void ApplyWoolAdornment(string id)
    {
        if (string.IsNullOrEmpty(id) || _adornmentCustomiser == null)
            return;

        _adornmentCustomiser.SetAdornments(_adornments);

        for (int i = 0; i < _adornments.Length; i++)
        {
            if (_adornments[i] != null &&
                _adornments[i].AdornmentId == id)
            {
                _adornmentCustomiser.SelectAdornment(i);
                return;
            }
        }

        Debug.LogWarning("Wool adornment ID not found: " + id, this);
    }
}