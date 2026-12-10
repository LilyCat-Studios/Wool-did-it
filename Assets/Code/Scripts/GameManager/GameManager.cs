using System.Collections.Generic;
using Code.Scripts.GameManager;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    
    public GameState CurrentGameState { get; private set; }
    
    public Solution CorrectSolution { get; private set; }

    public float ChaosLevel => _chaosLevel;
    
    private class PlayerStatistics
    {
        public Dictionary<Task, int> TasksCompleted = new();
        public int EggsDestroyed;
        public int TimesDraggedByDog;
    }
    
    private class CluePickupData
    {
        public List<string> PickedUpBy = new();
        // waar opgepakt, en waar neergelegd
        public List<string> DestroyedBy = new();
    }
    
    private class PathData
    {
        public string OwnerSheepId;
        public List<ClueLocation> Clues = new();
    }
    
    private float _chaosLevel;

    private Dictionary<string, PlayerStatistics> _playerStatistics = new();

    private Dictionary<ClueLocation, CluePickupData> _cluePickupData = new();

    private Dictionary<string, string> _playerVotes = new();

    private Dictionary<PathConnection, PathData> _pathData = new();
    
    public void SetGameState(GameState newState)
    {
        CurrentGameState = newState;
    }

    public void SetCorrectSolution(Solution solution)
    {
        CorrectSolution = solution;
    }
    
    
    // Tasks
    public void RegisterTaskCompleted(string playerId, Task taskType)
    {
        if (string.IsNullOrWhiteSpace(playerId))
            return;

        PlayerStatistics statistics = GetOrCreatePlayerStatistics(playerId);

        if (!statistics.TasksCompleted.ContainsKey(taskType))
            statistics.TasksCompleted[taskType] = 0;

        statistics.TasksCompleted[taskType]++;
    }

    public int GetTasksCompleted(string playerId, Task taskType)
    {
        if (!_playerStatistics.TryGetValue(playerId, out PlayerStatistics statistics))
            return 0;

        return statistics.TasksCompleted.TryGetValue(taskType, out int amount)
            ? amount
            : 0;
    }
    
    
    // Egg
    public void RegisterEggDestroyed(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
            return;

        GetOrCreatePlayerStatistics(playerId).EggsDestroyed++;
    }

    public int GetEggsDestroyed(string playerId)
    {
        return _playerStatistics.TryGetValue(playerId, out PlayerStatistics statistics)
            ? statistics.EggsDestroyed
            : 0;
    }
    
    
    // Dog
    public void RegisterDogDrag(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
            return;

        GetOrCreatePlayerStatistics(playerId).TimesDraggedByDog++;
    }

    public int GetDogDragCount(string playerId)
    {
        return _playerStatistics.TryGetValue(playerId, out PlayerStatistics statistics)
            ? statistics.TimesDraggedByDog
            : 0;
    }
    
    
    // Clue
    public void RegisterCluePickup(string playerId, ClueLocation clue)
    {
        if (string.IsNullOrWhiteSpace(playerId) || clue == null)
            return;

        CluePickupData data = GetOrCreateClueData(clue);

        if (!data.PickedUpBy.Contains(playerId))
            data.PickedUpBy.Add(playerId);
    }

    public void RegisterClueDestroyed(string playerId, ClueLocation clue)
    {
        if (string.IsNullOrWhiteSpace(playerId) || clue == null)
            return;

        CluePickupData data = GetOrCreateClueData(clue);

        if (!data.DestroyedBy.Contains(playerId))
            data.DestroyedBy.Add(playerId);
    }
    
    
    // Vote
    public void RegisterVote(string playerId, string votedSheepId)
    {
        if (string.IsNullOrWhiteSpace(playerId) ||
            string.IsNullOrWhiteSpace(votedSheepId))
            return;

        _playerVotes[playerId] = votedSheepId;
    }

    public string GetPlayerVote(string playerId)
    {
        return _playerVotes.TryGetValue(playerId, out string votedSheepId)
            ? votedSheepId
            : null;
    }
    
    
    // Path
    public void SetPathOwner(PathConnection path, string sheepId)
    {
        if (path == null || string.IsNullOrWhiteSpace(sheepId))
            return;

        GetOrCreatePathData(path).OwnerSheepId = sheepId;
    }

    public void RegisterClueOnPath(PathConnection path, ClueLocation clue)
    {
        if (path == null || clue == null)
            return;

        PathData data = GetOrCreatePathData(path);

        if (!data.Clues.Contains(clue))
            data.Clues.Add(clue);
    }
    
    
    // Chaos
    public void IncreaseChaos(float amount)
    {
        if (amount <= 0)
            return;

        _chaosLevel += amount;
    }

    public void DecreaseChaos(float amount)
    {
        if (amount <= 0)
            return;

        _chaosLevel = Mathf.Max(0, _chaosLevel - amount);
    }
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private PlayerStatistics GetOrCreatePlayerStatistics(string playerId)
    {
        if (!_playerStatistics.ContainsKey(playerId))
            _playerStatistics[playerId] = new PlayerStatistics();

        return _playerStatistics[playerId];
    }

    private CluePickupData GetOrCreateClueData(ClueLocation clue)
    {
        if (!_cluePickupData.ContainsKey(clue))
            _cluePickupData[clue] = new CluePickupData();

        return _cluePickupData[clue];
    }

    private PathData GetOrCreatePathData(PathConnection path)
    {
        if (!_pathData.ContainsKey(path))
            _pathData[path] = new PathData();

        return _pathData[path];
    }
    
}
