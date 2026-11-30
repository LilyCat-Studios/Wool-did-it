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
    public string roomName = "My Room";
    public RoomVisibility visibility = RoomVisibility.Public;
    [Range(2, 8)]
    public int maxPlayers = 8;

    [Header("Gameplay Settings")]
    public GameDifficulty difficulty = GameDifficulty.Normal;
    public int startingSheep = 5;
}
