using UnityEngine;

[CreateAssetMenu(fileName = "New Sheep Skin", menuName = "Sheep/Skin")]
public class SheepSkinData : ScriptableObject
{
    [Header("Skin Settings")]
    [SerializeField] private string _skinName;

    [Header("Materials")]
    [SerializeField] private Material _bodyMaterial;
    [SerializeField] private Material _woolMaterial;

    public string SkinName => _skinName;
    public Material BodyMaterial => _bodyMaterial;
    public Material WoolMaterial => _woolMaterial;
}