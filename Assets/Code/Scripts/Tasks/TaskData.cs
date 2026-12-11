using UnityEngine;

// The fixed data of a task. Create assets via Assets > Create > Game > Task Definition.
// Never store changing state in here (it is shared between everything that uses the asset).
[CreateAssetMenu(fileName = "NewTask", menuName = "Game/Task Definition")]
public class TaskData : ScriptableObject
{
    [Tooltip("How much chaos this task adds to the game when it is not done in time.")]
    public float chaosAdded = 5f;

    [Tooltip("Seconds until the task needs to be done again.")]
    public float intervalSeconds = 120f;

    [Tooltip("Points granted to the players who completed the task.")]
    public int points = 10;
}
