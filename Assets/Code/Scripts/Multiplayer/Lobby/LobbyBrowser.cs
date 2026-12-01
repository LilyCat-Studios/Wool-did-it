using System.Collections.Generic;
using UnityEngine;

public class LobbyBrowser : MonoBehaviour
{
    [SerializeField] private Transform _contentRoot;
    [SerializeField] private LobbyEntryUI _lobbyPrefab;

    private readonly List<GameObject> _spawnedEntries =
        new();

    private void Start()
    {
        MultiplayerManager.Instance.SetLobbyBrowser(this);
    }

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