using System;
using UnityEngine;

public enum RoomVisibility
{
    Public,
    Private
}

public enum GameDifficulty
{
    Easy,
    Normal,
    Hard
}

[Serializable]
public class RoomConfiguration
{
    [Header("Lobby Settings")]
    public string RoomName = "My Room";
    public RoomVisibility Visibility = RoomVisibility.Public;
    [Range(2, 8)]
    public int MaxPlayers = 8;

    [Header("Gameplay Settings")]
    public GameDifficulty Difficulty = GameDifficulty.Normal;
    public int StartingSheep = 5;
}
