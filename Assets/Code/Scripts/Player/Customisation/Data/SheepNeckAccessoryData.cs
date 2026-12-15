using UnityEngine;

[CreateAssetMenu(
    fileName = "NewNeckAccessory",
    menuName = "Sheep/Neck Accessory"
)]
public class SheepNeckAccessoryData : ScriptableObject
{
    [Header("Accessory Information")]
    [SerializeField] private string _accessoryId;
    [SerializeField] private string _accessoryName;
    [SerializeField] private int _unlockCost;

    [Header("Accessory Prefab")]
    [SerializeField] private GameObject _accessoryPrefab;

    public string AccessoryId => _accessoryId;
    public string AccessoryName => _accessoryName;
    public int UnlockCost => _unlockCost;
    public GameObject AccessoryPrefab => _accessoryPrefab;
}