using UnityEngine;

// [CreateAssetMenu]
[CreateAssetMenu(fileName = "NewClue", menuName = "Game/Clue Data")]
public class ClueBase : ScriptableObject
{
    public int id;
    public int points;

    public string clueName;

    public bool CanBeDestroyed;
    public bool IsVisible;
    public bool IsMovable;
    public bool IsDirectional;
}