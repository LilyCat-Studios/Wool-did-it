using UnityEngine;

// [CreateAssetMenu]
[CreateAssetMenu(fileName = "NewClue", menuName = "Game/Clue Data")]
public class ClueBase : ScriptableObject
{
    [Header("Information")]
    public string clueName;
    [TextArea] public string description;

    [Header("Behaviour")]
    public bool IsMovable;
    public bool CanBeDestroyed;
    public bool IsVisible;
    public bool IsDirectional;

    [Header("Scoring")]
    public int points;
}