using UnityEngine;

[CreateAssetMenu(
    fileName = "NewWoolAdornment",
    menuName = "Sheep/Wool Adornment"
)]
public class SheepWoolAdornmentData : ScriptableObject
{
    [Header("Adornment Information")]
    [SerializeField] private string _adornmentId;
    [SerializeField] private string _adornmentName;
    [SerializeField] private int _unlockCost;

    [Header("Prefab")]
    [SerializeField] private GameObject _adornmentPrefab;

    [Header("Position on Sheep")]
    [SerializeField] private Vector3 _localPosition;
    [SerializeField] private Vector3 _localRotation;
    [SerializeField] private Vector3 _localScale = Vector3.one;

    public string AdornmentId => _adornmentId;
    public string AdornmentName => _adornmentName;
    public int UnlockCost => _unlockCost;
    public GameObject AdornmentPrefab => _adornmentPrefab;

    public Vector3 LocalPosition => _localPosition;
    public Vector3 LocalRotation => _localRotation;
    public Vector3 LocalScale => _localScale;
}
