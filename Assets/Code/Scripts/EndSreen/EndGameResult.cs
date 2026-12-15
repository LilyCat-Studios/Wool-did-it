using System;
using System.Collections.Generic;

[Serializable]
public struct StatRowData
{
    public string Label;
    public string Amount;
    public string Points;
}

[Serializable]
public struct PlayerPuppetData
{
    public string PlayerName;
    public int AppearanceId;
    public bool IsKiller;
    public bool WasVotedOut;
}

[Serializable]
public struct EndGameResult
{
    public List<StatRowData> StatRows;
    public string TotalPoints;
    public List<PlayerPuppetData> Players;
}
