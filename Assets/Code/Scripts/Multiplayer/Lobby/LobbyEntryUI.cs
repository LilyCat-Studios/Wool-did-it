using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyEntryUI : MonoBehaviour
{
    [SerializeField] private TMP_Text _lobbyNameText;
    [SerializeField] private TMP_Text _detailsText;
    [SerializeField] private Button _joinButton;

    public void Setup(
        string lobbyId,
        string lobbyName,
        string roomCode,
        int currentPlayers,
        int maxPlayers)
    {
        _lobbyNameText.text = lobbyName;

        _detailsText.text =
            $"Code: {roomCode} | {currentPlayers}/{maxPlayers}";

        _joinButton.onClick.RemoveAllListeners();

        _joinButton.onClick.AddListener(() =>
        {
            MultiplayerManager.Instance.JoinLobby(lobbyId);
        });
    }
}