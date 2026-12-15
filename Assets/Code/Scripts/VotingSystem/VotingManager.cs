using System;
using System.Collections.Generic;
using PurrNet;
using UnityEngine;

public class VotingManager : NetworkBehaviour
{
    private Dictionary<PlayerID, Solution> _votes = new Dictionary<PlayerID, Solution>();

    private bool _hasVotedStarted;
    private bool _hasVotedEnded;

    public event Action<int, int> OnVoteReceived;
    public event Action OnAllVotesReceived;

    public void VoteHasStarted()
    {
        if (_hasVotedStarted)
            return;

        _votes.Clear();
        
        // TODO: Tell GameManager that the voting has started.
        _hasVotedStarted = true;
        _hasVotedEnded = false;

        Debug.Log("Voting has started!");
    }

    public void VoteHasEnded()
    {
        if (!_hasVotedStarted || _hasVotedEnded)
            return;

        // TODO: Tell GameManager that the voting has ended.
        _hasVotedEnded = true;

        Debug.Log("Voting has ended!");
    }

    public void SubmitVote(Solution solution)
    {
        if (!_hasVotedStarted || _hasVotedEnded)
            return;

        if (solution == null)
            return;

        SubmitVoteServerRpc(
            (int)solution.SheepColor,
            (int)solution.Weapon,
            (int)solution.Location
        );
    }

    [ServerRpc(requireOwnership: false)]
    private void SubmitVoteServerRpc(
        int sheepColor,
        int weapon,
        int location,
        RPCInfo info = default)
    {
        PlayerID playerID = info.sender;

        Solution solution = new Solution(
            (SheepColor)sheepColor,
            (Weapon)weapon,
            (MurderLocation)location
        );

        ReceiveVote(playerID, solution);
    }

    private void ReceiveVote(PlayerID playerID, Solution solution)
    {
        if (!_hasVotedStarted || _hasVotedEnded)
            return;

        if (HasPlayerVoted(playerID))
        {
            Debug.LogWarning($"Player {playerID} has already voted!");
            return;
        }

        _votes.Add(playerID, solution);

        Debug.Log($"Player {playerID} has voted!");

        OnVoteReceived?.Invoke(_votes.Count, PlayerID.All.Count);

        if (HaveAllPlayersVoted())
        {
            Debug.Log("All players have voted!");

            OnAllVotesReceived?.Invoke();
        }
    }

    public bool HasPlayerVoted(PlayerID playerID)
    {
        return _votes.ContainsKey(playerID);
    }

    public bool HaveAllPlayersVoted()
    {
        return _votes.Count >= PlayerID.All.Count;
    }

    public int GetVoteCount()
    {
        return _votes.Count;
    }
}
