using System.Collections.Generic;
using Code.Scripts.GameManager;
using PurrNet;
using UnityEngine;

public class GameManager : NetworkBehaviour
{
    [Header("Session Settings")]
    [SerializeField] private SessionSettings _sessionSettings = new();

    [Header("Managers")]
    [SerializeField] private VotingManager _votingManager;
    
    public SessionSettings Settings => _sessionSettings;

    public static GameManager Instance { get; private set; }

    public GameState CurrentGameState => _currentGameState.value;
    public Solution CorrectSolution { get; private set; }
    public float ChaosLevel => _chaosLevel.value;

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
        public int EggsPickedUp;
        public int EggsDeposited;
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

    // NEEDS TO BE INLOBBY AT THE START, THIS WAS FOR TESTING
    private SyncVar<GameState> _currentGameState = new(GameState.Playing);
    private SyncVar<float> _chaosLevel = new(0f);
    
    private Dictionary<string, PlayerStatistics> _playerStatistics = new();
    private Dictionary<GameObject, CluePickupData> _cluePickupData = new();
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

        string playerId = info.sender.ToString();

        RegisterTaskCompletedOnServer(playerId, taskType);
    }

    private void RegisterTaskCompletedOnServer(string playerId, Task taskType)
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
        if (string.IsNullOrWhiteSpace(playerId))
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

        string playerId = info.sender.ToString();

        RegisterEggDestroyedOnServer(playerId);
    }

    private void RegisterEggDestroyedOnServer(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
            return;

        PlayerStatistics statistics = GetOrCreatePlayerStatistics(playerId);
        statistics.EggsDestroyed++;

        Debug.Log($"Player {playerId} destroyed an egg. Total: {statistics.EggsDestroyed}");
    }

    public int GetEggsDestroyed(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
            return 0;

        return _playerStatistics.TryGetValue(playerId, out PlayerStatistics statistics)
            ? statistics.EggsDestroyed
            : 0;
    }

    // Egg collecting task

    [ServerRpc(requireOwnership: false)]
    public void RequestEggPickUp(RPCInfo info = default)
    {
        if (!info.asServer)
            return;

        RegisterEggPickUpOnServer(info.sender.ToString());
    }

    private void RegisterEggPickUpOnServer(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
            return;

        GetOrCreatePlayerStatistics(playerId).EggsPickedUp++;
    }

    internal void RegisterEggPickUpFromServer(string playerId)
    {
        if (isServer)
            RegisterEggPickUpOnServer(playerId);
    }

    [ServerRpc(requireOwnership: false)]
    public void RequestEggDeposit(int eggCount, RPCInfo info = default)
    {
        if (!info.asServer || eggCount <= 0)
            return;

        RegisterEggDepositOnServer(info.sender.ToString(), eggCount);
    }

    private void RegisterEggDepositOnServer(string playerId, int eggCount)
    {
        if (string.IsNullOrWhiteSpace(playerId) || eggCount <= 0)
            return;

        GetOrCreatePlayerStatistics(playerId).EggsDeposited += eggCount;
    }

    internal void RegisterEggDepositFromServer(string playerId, int eggCount)
    {
        if (isServer)
            RegisterEggDepositOnServer(playerId, eggCount);
    }

    public int GetEggsPickedUp(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
            return 0;

        return _playerStatistics.TryGetValue(playerId, out PlayerStatistics statistics)
            ? statistics.EggsPickedUp
            : 0;
    }

    public int GetEggsDeposited(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
            return 0;

        return _playerStatistics.TryGetValue(playerId, out PlayerStatistics statistics)
            ? statistics.EggsDeposited
            : 0;
    }

    // Dog drag
    [ServerRpc(requireOwnership: false)]
    public void RequestDogDrag(RPCInfo info = default)
    {
        if (!info.asServer)
            return;

        string playerId = info.sender.ToString();

        RegisterDogDragOnServer(playerId);
    }

    private void RegisterDogDragOnServer(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
            return;

        GetOrCreatePlayerStatistics(playerId).TimesDraggedByDog++;
    }

    public int GetDogDragCount(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
            return 0;

        return _playerStatistics.TryGetValue(playerId, out PlayerStatistics statistics)
            ? statistics.TimesDraggedByDog
            : 0;
    }

    // Clue pickup, drop and destruction
    // These methods currently operate on host-side Unity references.
    public void RegisterCluePickup(string playerId, GameObject clueObject, ClueLocation location)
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

    public void RegisterClueDrop(string playerId, GameObject clueObject, ClueLocation location)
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

    public IReadOnlyList<string> GetClueDestroyedBy(GameObject clueObject)
    {
        if (clueObject == null)
            return new List<string>();

        if (!_cluePickupData.TryGetValue(clueObject, out CluePickupData data))
            return new List<string>();

        return data.DestroyedBy;
    }

    // Voting
    public void StartVoting()
    {
        if (!isServer)
        {
            Debug.LogWarning("Cannot start voting: this player is not the server!");
            return;
        }

        if (CurrentGameState != GameState.Playing)
        {
            Debug.LogWarning($"Cannot start voting: game state is {CurrentGameState}!");
            return;
        }

        int playerCount = networkManager.players.Count;
        
        if (playerCount <= 0)
        {
            Debug.LogWarning("Cannot start voting: no players found!");
            return;
        }

        if (!_votingManager.VoteHasStarted(playerCount))
        {
            Debug.LogWarning("Voting could not start!");
            return;
        }

        SetGameState(GameState.Voting); 

        Debug.Log($"Voting phase has started! Players: {playerCount}");
    }

    public void EndVoting()
    {
        if (!isServer || CurrentGameState != GameState.Voting)
            return;

        _votingManager.VoteHasEnded();
        
        _votingManager.LogAllVotes();
        
        Debug.Log("Voting phase has ended!");
    }

    public void FinishGame()
    {
        if (!isServer)
            return;

        SetGameState(GameState.Finished);

        Debug.Log("Game has finished!");
    }

    // Paths
    // These methods currently operate on host-side Unity references.
    public void SetPathOwner(PathConnection path, string sheepId)
    {
        if (path == null || string.IsNullOrWhiteSpace(sheepId))
            return;

        GetOrCreatePathData(path).OwnerSheepId = sheepId;
    }

    public string GetPathOwner(PathConnection path)
    {
        if (path == null)
            return null;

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

    private void IncreaseChaosOnServer(float amount)
    {
        if (amount <= 0f)
            return;

        _chaosLevel.value += amount;
    }

    private void DecreaseChaosOnServer(float amount)
    {
        if (amount <= 0f)
            return;

        _chaosLevel.value = Mathf.Max(0f, _chaosLevel.value - amount);
    }

    public bool HasReachedChaosThreshold()
    {
        return _chaosLevel.value >= _sessionSettings.ChaosLevelThreshold;
    }

    // Unity methods
    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void OnValidate()
    {
        if (_sessionSettings != null)
            _sessionSettings.Validate();
    }

    // Private helpers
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
    
    private void OnEnable()
    {
        if (_votingManager != null)
            _votingManager.OnAllVotesReceived += EndVoting;
    }

    private void OnDisable()
    {
        if (_votingManager != null)
            _votingManager.OnAllVotesReceived -= EndVoting;
    }
}
