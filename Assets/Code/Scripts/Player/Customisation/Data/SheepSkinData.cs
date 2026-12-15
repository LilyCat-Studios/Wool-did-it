using UnityEngine;

[CreateAssetMenu(
    fileName = "New Sheep Skin", 
    menuName = "Sheep/Skin"
    )]
public class SheepSkinData : ScriptableObject
{
    [Header("Skin Settings")]
    [SerializeField] private string _skinId;
    [SerializeField] private string _skinName;
    [SerializeField] private int _unlockCost;

    [Header("Materials")]
    [SerializeField] private Material _bodyMaterial;
    [SerializeField] private Material _woolMaterial;

    public string SkinId => _skinId;
    public string SkinName => _skinName;
    public int UnlockCost => _unlockCost;
    public Material BodyMaterial => _bodyMaterial;
    public Material WoolMaterial => _woolMaterial;
}