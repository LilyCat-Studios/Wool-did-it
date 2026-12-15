using System;
using System.Collections.Generic;

[Serializable]
public struct StatRowData
{
    public string Label;
    public string Amount;
    public string Points;
    public int RawPoints;

    public StatRowData(string label, string amount, string points, int rawPoints)
    {
        Label = label;
        Amount = amount;
        Points = points;
        RawPoints = rawPoints;
    }
}

[Serializable]
public struct StatEntry
{
    public string Label;
    public int Count;
    public int Points;

    public StatEntry(string label, int count, int pointsPerItem = 5)
    {
        Label = label;
        Count = count;
        Points = count * pointsPerItem;
    }
}

[Serializable]
public struct PersonalEndGameStats
{
    public StatEntry EggsDestroyed;
    public StatEntry TimesDraggedByDog;
    public StatEntry TasksCompleted;
    public StatEntry CluesPickedUp;

    public int TotalPoints =>
        EggsDestroyed.Points +
        TimesDraggedByDog.Points +
        TasksCompleted.Points +
        CluesPickedUp.Points;

    public IEnumerable<StatEntry> GetAllEntries()
    {
        yield return CluesPickedUp;
        yield return TasksCompleted;
        yield return EggsDestroyed;
        yield return TimesDraggedByDog;
    }
}










// [Serializable]
// public struct PlayerPuppetData
// {
//     public string PlayerName;
//     public int AppearanceId;
//     public bool IsKiller;
//     public bool WasVotedOut;
// }

// [Serializable]
// public struct EndGameResult
// {
//     public List<StatRowData> StatRows;
//     public string TotalPoints;
//     public List<PlayerPuppetData> Players;
// }

