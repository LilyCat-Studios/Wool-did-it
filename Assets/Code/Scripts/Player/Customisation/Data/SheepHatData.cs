using UnityEngine;

[CreateAssetMenu(
    fileName = "New Sheep Hat",
    menuName = "Sheep/Hat"
    )]
public class SheepHatData : ScriptableObject
{
    [Header("Hat Settings")]
    [SerializeField] private string _hatId;
    [SerializeField] private string _hatName;
    [SerializeField] private int _unlockCost;

    [Header("Hat Prefab")]
    [SerializeField] private GameObject _hatPrefab;

    public string HatId => _hatId;
    public string HatName => _hatName;
    public int UnlockCost => _unlockCost;
    public GameObject HatPrefab => _hatPrefab;
}