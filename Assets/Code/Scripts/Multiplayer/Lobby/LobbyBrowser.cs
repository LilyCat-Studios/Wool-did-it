using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class LobbyBrowser : MonoBehaviour
{
    [SerializeField] private Transform _contentRoot;
    [SerializeField] private LobbyEntryUI _lobbyPrefab;
    [SerializeField] private TMP_InputField _roomCodeInput;

    private readonly List<GameObject> _spawnedEntries =
        new();

    private void Start()
    {
        MultiplayerManager.Instance.SetLobbyBrowser(this);
    }

    public void JoinByCode()
    {
        MultiplayerManager.Instance.JoinLobbyByRoomCode(
            _roomCodeInput.text
        );
    }

    public void RefreshRooms()
    {
        MultiplayerManager.Instance.RefreshLobbies();
    }

    public void HostRoom()
    {
        MultiplayerManager.Instance.CreateDefaultLobby();
    }

    // public void LeaveRoom()
    // {
    //     MultiplayerManager.Instance.LeaveCurrentLobby();
    // }

    public void ClearList()
    {
        foreach (GameObject obj in _spawnedEntries)
        {
            Destroy(obj);
        }

        _spawnedEntries.Clear();
    }

    public void AddLobby(
        string lobbyId,
        string lobbyName,
        string roomCode,
        int currentPlayers,
        int maxPlayers)
    {
        LobbyEntryUI entry =
            Instantiate(_lobbyPrefab, _contentRoot);

        entry.Setup(
            lobbyId,
            lobbyName,
            roomCode,
            currentPlayers,
            maxPlayers);

        _spawnedEntries.Add(entry.gameObject);
    }
}