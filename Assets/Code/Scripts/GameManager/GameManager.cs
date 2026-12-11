using System.Collections.Generic;
using Code.Scripts.GameManager;
using PurrNet;
using UnityEngine;

public class GameManager : NetworkBehaviour
{
    [Header("Session Settings")]
    [SerializeField] private SessionSettings _sessionSettings = new();

    public SessionSettings Settings => _sessionSettings;
    
    public static GameManager Instance { get; private set; }

    public GameState CurrentGameState { get; private set; }

    public Solution CorrectSolution { get; private set; }

    public float ChaosLevel => _chaosLevel;

    // Data classes

    public class CluePickupEvent
    {
        public string PlayerId { get; }
        public Vector3 Position { get; }
        public ClueLocation Location { get; }

        public CluePickupEvent(string playerId, Vector3 position, ClueLocation location)
        {
            PlayerId = playerId;
            Position = position;
            Location = location;
        }
    }

    public class ClueDropEvent
    {
        public string PlayerId { get; }
        public Vector3 Position { get; }
        public ClueLocation Location { get; }

        public ClueDropEvent(string playerId, Vector3 position, ClueLocation location)
        {
            PlayerId = playerId;
            Position = position;
            Location = location;
        }
    }

    private class PlayerStatistics
    {
        public Dictionary<Task, int> TasksCompleted = new();
        public int EggsDestroyed;
        public int TimesDraggedByDog;
    }

    private class CluePickupData
    {
        public List<CluePickupEvent> PickupHistory = new();
        public List<ClueDropEvent> DropHistory = new();
        public List<string> DestroyedBy = new();
    }

    private class PathData
    {
        public string OwnerSheepId;
        public List<ClueLocation> Clues = new();
    }

    // Private variables

    private float _chaosLevel;

    private Dictionary<string, PlayerStatistics> _playerStatistics = new();
    private Dictionary<GameObject, CluePickupData> _cluePickupData = new();
    private Dictionary<string, string> _playerVotes = new();
    private Dictionary<PathConnection, PathData> _pathData = new();

    // Game state

    public void SetGameState(GameState newState)
    {
        CurrentGameState = newState;
    }

    public void SetCorrectSolution(Solution solution)
    {
        if (solution == null)
            return;

        CorrectSolution = solution;
    }

    // Player tasks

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

    // Eggs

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

    // Clues

    public void RegisterCluePickup(
        string playerId,
        GameObject clueObject,
        ClueLocation location)
    {
        if (string.IsNullOrWhiteSpace(playerId) || clueObject == null)
            return;

        CluePickupData data = GetOrCreateClueData(clueObject);

        CluePickupEvent pickupEvent = new CluePickupEvent(
            playerId,
            clueObject.transform.position,
            location
        );

        data.PickupHistory.Add(pickupEvent);
    }

    public void RegisterClueDrop(
        string playerId,
        GameObject clueObject,
        ClueLocation location)
    {
        if (string.IsNullOrWhiteSpace(playerId) || clueObject == null)
            return;

        CluePickupData data = GetOrCreateClueData(clueObject);

        ClueDropEvent dropEvent = new ClueDropEvent(
            playerId,
            clueObject.transform.position,
            location
        );

        data.DropHistory.Add(dropEvent);
    }

    public void RegisterClueDestroyed(string playerId, GameObject clueObject)
    {
        if (string.IsNullOrWhiteSpace(playerId) || clueObject == null)
            return;

        CluePickupData data = GetOrCreateClueData(clueObject);

        if (!data.DestroyedBy.Contains(playerId))
            data.DestroyedBy.Add(playerId);
    }

    public IReadOnlyList<CluePickupEvent> GetCluePickupHistory(GameObject clueObject)
    {
        if (!_cluePickupData.TryGetValue(clueObject, out CluePickupData data))
            return new List<CluePickupEvent>();

        return data.PickupHistory;
    }

    public IReadOnlyList<ClueDropEvent> GetClueDropHistory(GameObject clueObject)
    {
        if (!_cluePickupData.TryGetValue(clueObject, out CluePickupData data))
            return new List<ClueDropEvent>();

        return data.DropHistory;
    }

    public IReadOnlyList<string> GetClueDestroyedBy(GameObject clueObject)
    {
        if (!_cluePickupData.TryGetValue(clueObject, out CluePickupData data))
            return new List<string>();

        return data.DestroyedBy;
    }

    // Votes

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

    // Paths

    public void SetPathOwner(PathConnection path, string sheepId)
    {
        if (path == null || string.IsNullOrWhiteSpace(sheepId))
            return;

        GetOrCreatePathData(path).OwnerSheepId = sheepId;
    }

    public string GetPathOwner(PathConnection path)
    {
        if (!_pathData.TryGetValue(path, out PathData data))
            return null;

        return data.OwnerSheepId;
    }

    public void RegisterClueOnPath(PathConnection path, ClueLocation clue)
    {
        if (path == null || clue == null)
            return;

        PathData data = GetOrCreatePathData(path);

        if (!data.Clues.Contains(clue))
            data.Clues.Add(clue);
    }

    public void RemoveClueFromPath(PathConnection path, ClueLocation clue)
    {
        if (path == null || clue == null)
            return;

        if (!_pathData.TryGetValue(path, out PathData data))
            return;

        data.Clues.Remove(clue);
    }

    public IReadOnlyList<ClueLocation> GetCluesOnPath(PathConnection path)
    {
        if (!_pathData.TryGetValue(path, out PathData data))
            return new List<ClueLocation>();

        return data.Clues;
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
    
    public bool HasReachedChaosThreshold()
    {
        return _chaosLevel >= _sessionSettings.ChaosLevelThreshold;
    }

    // Unity methods

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        CurrentGameState = GameState.InLobby;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // Private helper methods

    private PlayerStatistics GetOrCreatePlayerStatistics(string playerId)
    {
        if (!_playerStatistics.ContainsKey(playerId))
            _playerStatistics[playerId] = new PlayerStatistics();

        return _playerStatistics[playerId];
    }

    private CluePickupData GetOrCreateClueData(GameObject clueObject)
    {
        if (!_cluePickupData.ContainsKey(clueObject))
            _cluePickupData[clueObject] = new CluePickupData();

        return _cluePickupData[clueObject];
    }

    private PathData GetOrCreatePathData(PathConnection path)
    {
        if (!_pathData.ContainsKey(path))
            _pathData[path] = new PathData();

        return _pathData[path];
    }
}