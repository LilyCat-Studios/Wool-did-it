
using System;
using System.Collections.Generic;
using Code.Scripts.GameManager;
using PurrNet;
using UnityEngine;

public class VotingManager : NetworkBehaviour
{
    // Events
    public event Action<int, int> OnVoteReceived;
    public event Action OnAllVotesReceived;

    // Private variables
    private readonly Dictionary<PlayerID, Solution> _votes = new();

    private bool _hasVotedStarted;
    private bool _hasVotedEnded;

    private int _requiredVoteCount;

    // Public methods
    public void VoteHasStarted(int playerCount)
    {
        if (!isServer || _hasVotedStarted || playerCount <= 0)
            return;

        _votes.Clear();

        _requiredVoteCount = playerCount;
        _hasVotedStarted = true;
        _hasVotedEnded = false;

        Debug.Log($"Voting has started! Required votes: {playerCount}");
    }

    public void VoteHasEnded()
    {
        if (!isServer || !_hasVotedStarted || _hasVotedEnded)
            return;

        _hasVotedEnded = true;

        Debug.Log("Voting has ended!");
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

        PlayerID playerID = info.sender;

        Solution solution = new Solution(
            (SheepColor)sheepColor,
            (Weapon)weapon,
            (MurderLocation)location
        );

        ReceiveVote(playerID, solution);
    }

    // Private methods
    private void ReceiveVote(PlayerID playerID, Solution solution)
    {
        if (!_hasVotedStarted || _hasVotedEnded)
            return;

        if (HaveAllPlayersVoted())
            return;

        if (HasPlayerVoted(playerID))
        {
            Debug.LogWarning($"Player {playerID} has already voted!");
            return;
        }

        _votes.Add(playerID, solution);

        Debug.Log($"Player {playerID} has voted!");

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
}
