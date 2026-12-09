using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyBrowser : MonoBehaviour
{
    [SerializeField] private Transform _contentRoot;
    [SerializeField] private LobbyEntryUI _lobbyPrefab;
    [SerializeField] private TMP_InputField _roomCodeInput;
    [SerializeField] private Button _leaveLobbyButton;

    private MultiplayerManager _manager;
    private readonly List<GameObject> _spawnedEntries = new();

    public void JoinByCode()
    {
        _manager.JoinLobbyByRoomCode(
            _roomCodeInput.text
        );
    }

    public void RefreshRooms()
    {
        _manager.RefreshLobbies();
    }

    public void HostRoom()
    {
        _manager.CreateDefaultLobby();
    }

    public void LeaveRoom()
    {
        if (_manager == null ||
            !_manager.IsInLobby)
            return;

        _manager.LeaveCurrentLobby();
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

    private void Start()
    {
        _manager = MultiplayerManager.Instance;

        if (_manager != null)
        {
            _manager.SetLobbyBrowser(this);
            _manager.OnLobbyStateChanged += UpdateLeaveButton;
        }

        UpdateLeaveButton();
    }

    private void OnDestroy()
    {
        if (_manager  != null)
        {
            _manager.OnLobbyStateChanged -= UpdateLeaveButton;
        }
    }

    private void UpdateLeaveButton()
    {
        if (_leaveLobbyButton == null)
            return;

        _leaveLobbyButton.interactable =
            _manager != null &&
            _manager.IsInLobby;
    }
}