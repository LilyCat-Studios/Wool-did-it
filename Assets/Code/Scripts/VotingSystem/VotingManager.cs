using System;
using System.Collections.Generic;
using System.Linq;
using Code.Scripts.GameManager;
using PurrNet;
using UnityEngine;

public class VotingManager : NetworkBehaviour
{
    // Events
    public event Action<int, int> OnVoteReceived;
    public event Action OnAllVotesReceived;
    public event Action OnAvailableColorsReceived;

    // Private variables
    private readonly Dictionary<PlayerID, Solution> _votes = new();
    private readonly HashSet<SheepColor> _availableColors = new();

    private SheepColor[] _receivedAvailableColors = Array.Empty<SheepColor>();

    private bool _hasVotedStarted;
    private bool _hasVotedEnded;

    private int _requiredVoteCount;

    // Public methods
    public bool VoteHasStarted(int playerCount)
    {
        if (!isServer || _hasVotedStarted || playerCount <= 0)
            return false;

        SheepColor[] availableColors = GetActivePlayerColors();

        if (availableColors.Length == 0)
        {
            Debug.LogWarning("Voting could not start: no active sheep colors were found!");
            return false;
        }

        _votes.Clear();
        _availableColors.Clear();

        foreach (SheepColor color in availableColors)
            _availableColors.Add(color);

        _requiredVoteCount = playerCount;
        _hasVotedStarted = true;
        _hasVotedEnded = false;

        // Update the server's local copy.
        ApplyAvailableColors(availableColors);

        // Send the available colors to all connected clients.
        SetAvailableColorsObserversRpc(availableColors);

        return true;
    }

    public void VoteHasEnded()
    {
        if (!isServer || !_hasVotedStarted || _hasVotedEnded)
            return;

        _hasVotedEnded = true;
    }
    
    public void LogAllVotes()
    {
        if (!isServer)
            return;

        Debug.Log("========== FINAL VOTING RESULTS ==========");

        if (_votes.Count == 0)
        {
            Debug.Log("No votes have been submitted.");
            return;
        }

        foreach (KeyValuePair<PlayerID, Solution> vote in _votes)
        {
            Debug.Log(
                $"Player {vote.Key} voted:\n" +
                $"Who: {vote.Value.SheepColor}; What: {vote.Value.Weapon}; Where: {vote.Value.Location}"
            );
        }

        Debug.Log($"Total votes: {_votes.Count}/{_requiredVoteCount}");
        Debug.Log("==========================================");
    }

    public void SubmitVote(Solution solution)
    {
        if (solution == null)
            return;

        SubmitVoteServerRpc(
            (int)solution.SheepColor,
            (int)solution.Weapon,
            (int)solution.Location
        );
    }

    public bool HasPlayerVoted(PlayerID playerID)
    {
        return _votes.ContainsKey(playerID);
    }

    public bool HaveAllPlayersVoted()
    {
        return _requiredVoteCount > 0 &&
               _votes.Count >= _requiredVoteCount;
    }

    public int GetVoteCount()
    {
        return _votes.Count;
    }

    public SheepColor[] GetAvailableColors()
    {
        return _receivedAvailableColors.ToArray();
    }

    // Server RPCs
    [ServerRpc(requireOwnership: false)]
    private void SubmitVoteServerRpc(
        int sheepColor,
        int weapon,
        int location,
        RPCInfo info = default)
    {
        if (!info.asServer)
            return;

        if (!IsValidVote(sheepColor, weapon, location))
        {
            Debug.LogWarning($"Player {info.sender} submitted an invalid vote!");
            return;
        }

        if (!_availableColors.Contains((SheepColor)sheepColor))
        {
            Debug.LogWarning(
                $"Player {info.sender} submitted a vote for an unavailable sheep color!"
            );
            return;
        }

        PlayerID playerID = info.sender;

        Solution solution = new Solution(
            (SheepColor)sheepColor,
            (Weapon)weapon,
            (MurderLocation)location
        );

        ReceiveVote(playerID, solution);
    }

    // Observers RPCs
    [ObserversRpc]
    private void SetAvailableColorsObserversRpc(SheepColor[] colors)
    {
        // The server already updated its own copy.
        if (isServer)
            return;

        ApplyAvailableColors(colors);
    }

    // Private methods
    private void ApplyAvailableColors(SheepColor[] colors)
    {
        _receivedAvailableColors = colors.ToArray();

        OnAvailableColorsReceived?.Invoke();
    }

    private void ReceiveVote(PlayerID playerId, Solution solution)
    {
        if (!_hasVotedStarted || _hasVotedEnded)
            return;

        if (HaveAllPlayersVoted())
            return;

        if (_votes.ContainsKey(playerId))
        {
            Debug.LogWarning($"Player {playerId} has already voted!");
            return;
        }

        _votes.Add(playerId, solution);

        Debug.Log($"Votes received: {_votes.Count}/{_requiredVoteCount}");

        OnVoteReceived?.Invoke(_votes.Count, _requiredVoteCount);

        if (HaveAllPlayersVoted())
        {
            Debug.Log("All players have voted!");
            OnAllVotesReceived?.Invoke();
        }
    }

    private bool IsValidVote(int sheepColor, int weapon, int location)
    {
        return Enum.IsDefined(typeof(SheepColor), sheepColor) &&
               Enum.IsDefined(typeof(Weapon), weapon) &&
               Enum.IsDefined(typeof(MurderLocation), location);
    }

    private SheepColor[] GetActivePlayerColors()
    {
        HashSet<SheepColor> colors = new();

        SheepController[] sheepControllers =
            FindObjectsByType<SheepController>(FindObjectsSortMode.None);

        foreach (SheepController sheepController in sheepControllers)
        {
            SheepSkinCustomiser skinCustomiser =
                sheepController.GetComponent<SheepSkinCustomiser>();

            if (skinCustomiser == null)
                continue;

            SheepSkinData activeSkin = skinCustomiser.CurrentSkinData;

            if (activeSkin == null)
                continue;

            colors.Add(activeSkin.SkinColor);
        }

        return colors.OrderBy(color => (int)color).ToArray();
    }
}
