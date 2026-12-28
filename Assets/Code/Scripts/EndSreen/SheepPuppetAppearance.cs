using UnityEngine;

public class SheepPuppetAppearance : MonoBehaviour
{
    [Header("Database")]
    [SerializeField] private SheepCustomizationDatabase _database;

    [Header("Skin References")]
    [SerializeField] private Renderer _bodyRenderer;
    [SerializeField] private Renderer _woolRenderer;

    [Header("Hat References")]
    [SerializeField] private Transform _hatHolder;

    private GameObject _currentHat;

    public void ApplyAppearance(int skinIndex, int hatIndex)
    {
        ApplySkin(skinIndex);
        ApplyHat(hatIndex);
    }

    private void ApplySkin(int index)
    {
        if (_database == null || _database.Skins == null || _bodyRenderer == null || _woolRenderer == null)
            return;

        if (index < 0 || index >= _database.Skins.Length || _database.Skins[index] == null)
            return;

        SheepSkinData skin = _database.Skins[index];
        _bodyRenderer.material = skin.BodyMaterial;
        _woolRenderer.material = skin.WoolMaterial;
    }

    private void ApplyHat(int index)
    {
        if (_currentHat != null)
        {
            Destroy(_currentHat);
            _currentHat = null;
        }

        if (_database == null || _database.Hats == null || _hatHolder == null)
            return;

        if (index < 0 || index >= _database.Hats.Length || _database.Hats[index] == null)
            return;

        SheepHatData hat = _database.Hats[index];
        if (hat.HatPrefab != null)
        {
            _currentHat = Instantiate(hat.HatPrefab, _hatHolder);
            if (hat.HatOffset != null)
            {
                _currentHat.transform.localPosition = hat.HatOffset.position;
                _currentHat.transform.localRotation = hat.HatOffset.localRotation;
            }
        }
    }
}
