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

    public GameState CurrentGameState => _currentGameState.value;
    public Solution CorrectSolution { get; private set; }
    public float ChaosLevel => _chaosLevel.value;

    public class CluePickupEvent
    {
        public PlayerID PlayerId { get; }
        public Vector3 Position { get; }
        public ClueLocation Location { get; }

        public CluePickupEvent(PlayerID playerId, Vector3 position, ClueLocation location)
        {
            PlayerId = playerId;
            Position = position;
            Location = location;
        }
    }

    public class ClueDropEvent
    {
        public PlayerID PlayerId { get; }
        public Vector3 Position { get; }
        public ClueLocation Location { get; }

        public ClueDropEvent(PlayerID playerId, Vector3 position, ClueLocation location)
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
        public List<PlayerID> DestroyedBy = new();
    }

    private class PathData
    {
        public PlayerID OwnerSheepId;
        public List<ClueLocation> Clues = new();
    }

    private SyncVar<GameState> _currentGameState = new(GameState.InLobby);
    private SyncVar<float> _chaosLevel = new(0f);

    private Dictionary<PlayerID, PlayerStatistics> _playerStatistics = new();
    private Dictionary<GameObject, CluePickupData> _cluePickupData = new();
    private Dictionary<PlayerID, PlayerID> _playerVotes = new();
    private Dictionary<PathConnection, PathData> _pathData = new();

    // Game state and solution
    public void SetGameState(GameState newState)
    {
        if (!isServer)
            return;

        _currentGameState.value = newState;
    }

    public void SetCorrectSolution(Solution solution)
    {
        if (!isServer || solution == null)
            return;

        CorrectSolution = solution;
    }

    // Tasks
    // Call this from a client when a task is completed.
    [ServerRpc(requireOwnership: false)]
    public void RequestTaskCompleted(Task taskType, RPCInfo info = default)
    {
        if (!info.asServer)
            return;

        RegisterTaskCompletedOnServer(info.sender, taskType);
    }

    private void RegisterTaskCompletedOnServer(PlayerID playerId, Task taskType)
    {
        if (playerId == default)
            return;

        PlayerStatistics statistics = GetOrCreatePlayerStatistics(playerId);

        if (!statistics.TasksCompleted.ContainsKey(taskType))
            statistics.TasksCompleted[taskType] = 0;

        statistics.TasksCompleted[taskType]++;
    }

    public int GetTasksCompleted(PlayerID playerId, Task taskType)
    {
        if (playerId == default)
            return 0;

        if (!_playerStatistics.TryGetValue(playerId, out PlayerStatistics statistics))
            return 0;

        return statistics.TasksCompleted.TryGetValue(taskType, out int amount)
            ? amount
            : 0;
    }

    // Eggs
    [ServerRpc(requireOwnership: false)]
    public void RequestEggDestroyed(RPCInfo info = default)
    {
        if (!info.asServer)
            return;

        RegisterEggDestroyedOnServer(info.sender);
    }

    private void RegisterEggDestroyedOnServer(PlayerID playerId)
    {
        if (playerId == default)
            return;

        PlayerStatistics statistics = GetOrCreatePlayerStatistics(playerId);
        statistics.EggsDestroyed++;

        Debug.Log($"Player {playerId} destroyed an egg. Total: {statistics.EggsDestroyed}");
    }

    public int GetEggsDestroyed(PlayerID playerId)
    {
        if (playerId == default)
            return 0;

        return _playerStatistics.TryGetValue(playerId, out PlayerStatistics statistics)
            ? statistics.EggsDestroyed
            : 0;
    }

    // Dog drag
    [ServerRpc(requireOwnership: false)]
    public void RequestDogDrag(RPCInfo info = default)
    {
        if (!info.asServer)
            return;

        RegisterDogDragOnServer(info.sender);
    }

    private void RegisterDogDragOnServer(PlayerID playerId)
    {
        if (playerId == default)
            return;

        GetOrCreatePlayerStatistics(playerId).TimesDraggedByDog++;
    }

    public int GetDogDragCount(PlayerID playerId)
    {
        if (playerId == default)
            return 0;

        return _playerStatistics.TryGetValue(playerId, out PlayerStatistics statistics)
            ? statistics.TimesDraggedByDog
            : 0;
    }

    // Clue pickup, drop and destruction
    public void RegisterCluePickup(PlayerID playerId, GameObject clueObject, ClueLocation location)
    {
        if (playerId == default || clueObject == null)
            return;

        CluePickupData data = GetOrCreateClueData(clueObject);

        CluePickupEvent pickupEvent = new CluePickupEvent(
            playerId,
            clueObject.transform.position,
            location
        );

        data.PickupHistory.Add(pickupEvent);
    }

    public void RegisterClueDrop(PlayerID playerId, GameObject clueObject, ClueLocation location)
    {
        if (playerId == default || clueObject == null)
            return;

        CluePickupData data = GetOrCreateClueData(clueObject);

        ClueDropEvent dropEvent = new ClueDropEvent(
            playerId,
            clueObject.transform.position,
            location
        );

        data.DropHistory.Add(dropEvent);
    }

    public void RegisterClueDestroyed(PlayerID playerId, GameObject clueObject)
    {
        if (playerId == default || clueObject == null)
            return;

        CluePickupData data = GetOrCreateClueData(clueObject);

        if (!data.DestroyedBy.Contains(playerId))
            data.DestroyedBy.Add(playerId);
    }

    public IReadOnlyList<CluePickupEvent> GetCluePickupHistory(GameObject clueObject)
    {
        if (clueObject == null)
            return new List<CluePickupEvent>();

        if (!_cluePickupData.TryGetValue(clueObject, out CluePickupData data))
            return new List<CluePickupEvent>();

        return data.PickupHistory;
    }

    public IReadOnlyList<ClueDropEvent> GetClueDropHistory(GameObject clueObject)
    {
        if (clueObject == null)
            return new List<ClueDropEvent>();

        if (!_cluePickupData.TryGetValue(clueObject, out CluePickupData data))
            return new List<ClueDropEvent>();

        return data.DropHistory;
    }

    public IReadOnlyList<PlayerID> GetClueDestroyedBy(GameObject clueObject)
    {
        if (clueObject == null)
            return new List<PlayerID>();

        if (!_cluePickupData.TryGetValue(clueObject, out CluePickupData data))
            return new List<PlayerID>();

        return data.DestroyedBy;
    }

    // Voting
    [ServerRpc(requireOwnership: false)]
    public void RequestVote(PlayerID votedSheepId, RPCInfo info = default)
    {
        if (!info.asServer)
            return;

        RegisterVoteOnServer(info.sender, votedSheepId);
    }

    private void RegisterVoteOnServer(PlayerID playerId, PlayerID votedSheepId)
    {
        if (playerId == default || votedSheepId == default)
            return;

        _playerVotes[playerId] = votedSheepId;
    }

    public PlayerID GetPlayerVote(PlayerID playerId)
    {
        if (playerId == default)
            return default;

        return _playerVotes.TryGetValue(playerId, out PlayerID votedSheepId)
            ? votedSheepId
            : default;
    }

    public PlayerID GetVotedOutSheepId()
    {
        if (_playerVotes.Count == 0)
            return default;

        Dictionary<PlayerID, int> voteCounts = new();
        foreach (PlayerID votedSheepId in _playerVotes.Values)
        {
            if (votedSheepId == default)
                continue;

            if (!voteCounts.ContainsKey(votedSheepId))
                voteCounts[votedSheepId] = 0;

            voteCounts[votedSheepId]++;
        }

        PlayerID highestVotedId = default;
        int maxVotes = 0;
        bool isTie = false;

        foreach (var entry in voteCounts)
        {
            if (entry.Value > maxVotes)
            {
                maxVotes = entry.Value;
                highestVotedId = entry.Key;
                isTie = false;
            }
            else if (entry.Value == maxVotes)
            {
                isTie = true;
            }
        }

        return isTie ? default : highestVotedId;
    }

    // Paths
    public void SetPathOwner(PathConnection path, PlayerID sheepId)
    {
        if (path == null || sheepId == default)
            return;

        GetOrCreatePathData(path).OwnerSheepId = sheepId;
    }

    public PlayerID GetPathOwner(PathConnection path)
    {
        if (path == null)
            return default;

        if (!_pathData.TryGetValue(path, out PathData data))
            return default;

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
        if (path == null)
            return new List<ClueLocation>();

        if (!_pathData.TryGetValue(path, out PathData data))
            return new List<ClueLocation>();

        return data.Clues;
    }

    // Chaos
    public void IncreaseChaos(float amount)
    {
        if (amount <= 0f)
            return;

        if (isServer)
        {
            IncreaseChaosOnServer(amount);
            return;
        }

        RequestIncreaseChaos(amount);
    }

    public void DecreaseChaos(float amount)
    {
        if (amount <= 0f)
            return;

        if (isServer)
        {
            DecreaseChaosOnServer(amount);
            return;
        }

        RequestDecreaseChaos(amount);
    }

    [ServerRpc(requireOwnership: false)]
    public void RequestIncreaseChaos(float amount, RPCInfo info = default)
    {
        if (!info.asServer || amount <= 0f)
            return;

        IncreaseChaosOnServer(amount);
    }

    [ServerRpc(requireOwnership: false)]
    public void RequestDecreaseChaos(float amount, RPCInfo info = default)
    {
        if (!info.asServer || amount <= 0f)
            return;

        DecreaseChaosOnServer(amount);
    }

    public PersonalEndGameStats GetPersonalStatsForPlayer(PlayerID playerId)
    {
        int totalTasks = 0;
        int eggsDestroyed = 0;
        int timesDragged = 0;

        if (_playerStatistics.TryGetValue(playerId, out PlayerStatistics stats))
        {
            eggsDestroyed = stats.EggsDestroyed;
            timesDragged = stats.TimesDraggedByDog;

            foreach (int count in stats.TasksCompleted.Values)
            {
                totalTasks += count;
            }
        }

        int cluesPickedUp = 0;
        foreach (CluePickupData clueData in _cluePickupData.Values)
        {
            foreach (CluePickupEvent pickup in clueData.PickupHistory)
            {
                if (pickup.PlayerId == playerId)
                {
                    cluesPickedUp++;
                }
            }
        }

        return new PersonalEndGameStats
        {
            TasksCompleted = new StatEntry("Tasks Completed", totalTasks, 5),
            EggsDestroyed = new StatEntry("Eggs Destroyed", eggsDestroyed, 5),
            TimesDraggedByDog = new StatEntry("Dragged by Dog", timesDragged, 5),
            CluesPickedUp = new StatEntry("Clues Picked Up", cluesPickedUp, 5)
        };
    }

    private void IncreaseChaosOnServer(float amount)
    {
        if (amount <= 0f) return;
        _chaosLevel.value += amount;
    }
    
    private void DecreaseChaosOnServer(float amount)
    {
        if (amount <= 0f) return;
        _chaosLevel.value = Mathf.Max(0f, _chaosLevel.value - amount);
    }

    public bool HasReachedChaosThreshold()
    {
        return _chaosLevel.value >= _sessionSettings.ChaosLevelThreshold;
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
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (Instance == this) Instance = null;
    }

    private void OnValidate()
    {
        _sessionSettings?.Validate();
    }

    // Private helpers
    private PlayerStatistics GetOrCreatePlayerStatistics(PlayerID playerId)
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
