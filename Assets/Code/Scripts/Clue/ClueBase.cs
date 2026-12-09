using UnityEngine;

public enum ClueType
{
    Location,
    Murder,
    Weapon
}

// [CreateAssetMenu]
[CreateAssetMenu(fileName = "NewClue", menuName = "Game/Clue Data")]
public class ClueBase : ScriptableObject
{
    [Header("Information")]
    public string clueName;
    [TextArea] public string description;
    public ClueType clueType;

    [Header("Visuals")]
    public Sprite clueImage;

    [Header("Behaviour")]
    public bool IsMovable;
    public bool CanBeDestroyed;
    public bool IsVisible;
    public bool IsDirectional;

    [Header("Scoring")]
    public int points;
}