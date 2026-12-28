using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using PurrNet;
using UnityEngine;

public class GameManagerTests
{
    private static readonly PlayerID _playerOne = new(1, false);
    private static readonly PlayerID _playerTwo = new(2, false);
    private static readonly PlayerID _playerThree = new(3, false);

    private readonly List<GameObject> _createdClueObjects = new();
    private GameObject _gameManagerObject;
    private GameManager _gameManager;

    [SetUp]
    public void SetUp()
    {
        _gameManagerObject = new GameObject("GameManager");
        _gameManager = _gameManagerObject.AddComponent<GameManager>();
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject clueObject in _createdClueObjects)
        {
            if (clueObject != null)
                Object.DestroyImmediate(clueObject);
        }

        _createdClueObjects.Clear();

        if (_gameManagerObject != null)
            Object.DestroyImmediate(_gameManagerObject);
    }

    private Clue CreateClue()
    {
        GameObject clueObject = new("TestClue");
        _createdClueObjects.Add(clueObject);
        return clueObject.AddComponent<Clue>();
    }

    // Helper to test private host-side methods without requiring a network session.
    private void InvokePrivateMethod(string methodName, params object[] parameters)
    {
        MethodInfo method = typeof(GameManager).GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        Assert.IsNotNull(method, $"Method {methodName} was not found.");

        method.Invoke(_gameManager, parameters);
    }

    // Player statistics - Tasks
    [Test]
    public void RegisterTaskCompleted_IncreasesTaskCount()
    {
        InvokePrivateMethod(
            "RegisterTaskCompletedOnServer",
            _playerOne,
            Task.CollectingEggs
        );

        InvokePrivateMethod(
            "RegisterTaskCompletedOnServer",
            _playerOne,
            Task.CollectingEggs
        );

        Assert.AreEqual(
            2,
            _gameManager.GetTasksCompleted(_playerOne, Task.CollectingEggs)
        );
    }

    [Test]
    public void RegisterTaskCompleted_TracksPlayersSeparately()
    {
        InvokePrivateMethod(
            "RegisterTaskCompletedOnServer",
            _playerOne,
            Task.CollectingEggs
        );

        InvokePrivateMethod(
            "RegisterTaskCompletedOnServer",
            _playerTwo,
            Task.CollectingEggs
        );

        Assert.AreEqual(1, _gameManager.GetTasksCompleted(_playerOne, Task.CollectingEggs));
        Assert.AreEqual(1, _gameManager.GetTasksCompleted(_playerTwo, Task.CollectingEggs));
    }

    [Test]
    public void GetTasksCompleted_ReturnsZeroForUnknownPlayer()
    {
        Assert.AreEqual(
            0,
            _gameManager.GetTasksCompleted(_playerThree, Task.CollectingEggs)
        );
    }

    [Test]
    public void RegisterTaskCompleted_TracksDifferentTasksSeparately()
    {
        InvokePrivateMethod(
            "RegisterTaskCompletedOnServer",
            _playerOne,
            Task.CollectingEggs
        );

        InvokePrivateMethod(
            "RegisterTaskCompletedOnServer",
            _playerOne,
            Task.CleaningTheBarn
        );

        Assert.AreEqual(1, _gameManager.GetTasksCompleted(_playerOne, Task.CollectingEggs));
        Assert.AreEqual(1, _gameManager.GetTasksCompleted(_playerOne, Task.CleaningTheBarn));
    }

    // Player statistics - Eggs
    [Test]
    public void RegisterEggDestroyed_IncreasesEggCount()
    {
        InvokePrivateMethod("RegisterEggDestroyedOnServer", _playerOne);
        InvokePrivateMethod("RegisterEggDestroyedOnServer", _playerOne);

        Assert.AreEqual(2, _gameManager.GetEggsDestroyed(_playerOne));
    }

    [Test]
    public void RegisterEggDestroyed_TracksPlayersSeparately()
    {
        InvokePrivateMethod("RegisterEggDestroyedOnServer", _playerOne);
        InvokePrivateMethod("RegisterEggDestroyedOnServer", _playerTwo);

        Assert.AreEqual(1, _gameManager.GetEggsDestroyed(_playerOne));
        Assert.AreEqual(1, _gameManager.GetEggsDestroyed(_playerTwo));
    }

    [Test]
    public void GetEggsDestroyed_ReturnsZeroForUnknownPlayer()
    {
        Assert.AreEqual(0, _gameManager.GetEggsDestroyed(_playerThree));
    }

    [Test]
    public void RegisterEggDestroyed_IgnoresDefaultPlayerId()
    {
        InvokePrivateMethod("RegisterEggDestroyedOnServer", default(PlayerID));

        Assert.AreEqual(0, _gameManager.GetEggsDestroyed(default));
    }

    // Player statistics - Dog
    [Test]
    public void RegisterDogDrag_IncreasesDogDragCount()
    {
        InvokePrivateMethod("RegisterDogDragOnServer", _playerOne);
        InvokePrivateMethod("RegisterDogDragOnServer", _playerOne);

        Assert.AreEqual(2, _gameManager.GetDogDragCount(_playerOne));
    }

    [Test]
    public void RegisterDogDrag_TracksPlayersSeparately()
    {
        InvokePrivateMethod("RegisterDogDragOnServer", _playerOne);
        InvokePrivateMethod("RegisterDogDragOnServer", _playerTwo);

        Assert.AreEqual(1, _gameManager.GetDogDragCount(_playerOne));
        Assert.AreEqual(1, _gameManager.GetDogDragCount(_playerTwo));
    }

    [Test]
    public void GetDogDragCount_ReturnsZeroForUnknownPlayer()
    {
        Assert.AreEqual(0, _gameManager.GetDogDragCount(_playerThree));
    }

    [Test]
    public void GetPersonalStatsForPlayer_AggregatesPlayerStatisticsAndCluePickups()
    {
        InvokePrivateMethod("RegisterTaskCompletedOnServer", _playerOne, Task.CollectingEggs);
        InvokePrivateMethod("RegisterTaskCompletedOnServer", _playerOne, Task.CleaningTheBarn);
        InvokePrivateMethod("RegisterEggDestroyedOnServer", _playerOne);
        InvokePrivateMethod("RegisterDogDragOnServer", _playerOne);

        Clue clue = CreateClue();

        _gameManager.RegisterCluePickup(_playerOne, clue);
        _gameManager.RegisterCluePickup(_playerOne, clue);

        PersonalEndGameStats stats = _gameManager.GetPersonalStatsForPlayer(_playerOne);

        Assert.AreEqual(2, stats.TasksCompleted.Count);
        Assert.AreEqual(10, stats.TasksCompleted.Points);
        Assert.AreEqual(1, stats.EggsDestroyed.Count);
        Assert.AreEqual(1, stats.TimesDraggedByDog.Count);
        Assert.AreEqual(2, stats.CluesPickedUp.Count);
        Assert.AreEqual(30, stats.TotalPoints);
    }

    // Clues
    [Test]
    public void RegisterCluePickup_StoresPickupHistory()
    {
        Clue clue = CreateClue();

        _gameManager.RegisterCluePickup(_playerOne, clue);

        var history = _gameManager.GetCluePickupHistory(clue);

        Assert.AreEqual(1, history.Count);
        Assert.AreEqual(_playerOne, history[0].PlayerId);
    }

    [Test]
    public void RegisterClueDrop_StoresDropHistory()
    {
        Clue clue = CreateClue();

        _gameManager.RegisterClueDrop(_playerOne, clue);

        var history = _gameManager.GetClueDropHistory(clue);

        Assert.AreEqual(1, history.Count);
        Assert.AreEqual(_playerOne, history[0].PlayerId);
    }

    [Test]
    public void RegisterCluePickup_AllowsMultiplePickups()
    {
        Clue clue = CreateClue();

        _gameManager.RegisterCluePickup(_playerOne, clue);
        _gameManager.RegisterCluePickup(_playerTwo, clue);

        var history = _gameManager.GetCluePickupHistory(clue);

        Assert.AreEqual(2, history.Count);
        Assert.AreEqual(_playerOne, history[0].PlayerId);
        Assert.AreEqual(_playerTwo, history[1].PlayerId);
    }

    [Test]
    public void RegisterClueDestroyed_StoresDestroyingPlayer()
    {
        Clue clue = CreateClue();

        _gameManager.RegisterClueDestroyed(_playerOne, clue);

        var destroyedBy = _gameManager.GetClueDestroyedBy(clue);

        CollectionAssert.Contains(destroyedBy, _playerOne);
    }

    [Test]
    public void RegisterClueDestroyed_DoesNotStoreSamePlayerTwice()
    {
        Clue clue = CreateClue();

        _gameManager.RegisterClueDestroyed(_playerOne, clue);
        _gameManager.RegisterClueDestroyed(_playerOne, clue);

        Assert.AreEqual(1, _gameManager.GetClueDestroyedBy(clue).Count);
    }

    [Test]
    public void GetCluePickupHistory_ReturnsEmptyForUnknownClue()
    {
        Clue clue = CreateClue();

        Assert.AreEqual(0, _gameManager.GetCluePickupHistory(clue).Count);
    }

    // Votes
    [Test]
    public void RegisterVote_StoresPlayerVote()
    {
        InvokePrivateMethod(
            "RegisterVoteOnServer",
            _playerOne,
            _playerTwo
        );

        Assert.AreEqual(_playerTwo, _gameManager.GetPlayerVote(_playerOne));
    }

    [Test]
    public void RegisterVote_UpdatesExistingVote()
    {
        InvokePrivateMethod(
            "RegisterVoteOnServer",
            _playerOne,
            _playerTwo
        );

        InvokePrivateMethod(
            "RegisterVoteOnServer",
            _playerOne,
            _playerThree
        );

        Assert.AreEqual(_playerThree, _gameManager.GetPlayerVote(_playerOne));
    }

    [Test]
    public void GetPlayerVote_ReturnsDefaultForUnknownPlayer()
    {
        Assert.AreEqual(default(PlayerID), _gameManager.GetPlayerVote(_playerThree));
    }

    // Chaos
    [Test]
    public void IncreaseChaos_IncreasesChaosLevel()
    {
        InvokePrivateMethod("IncreaseChaosOnServer", 10f);

        Assert.AreEqual(10f, _gameManager.ChaosLevel);
    }

    [Test]
    public void DecreaseChaos_DoesNotGoBelowZero()
    {
        InvokePrivateMethod("IncreaseChaosOnServer", 5f);
        InvokePrivateMethod("DecreaseChaosOnServer", 10f);

        Assert.AreEqual(0f, _gameManager.ChaosLevel);
    }

    [Test]
    public void IncreaseChaos_IgnoresNegativeAmount()
    {
        InvokePrivateMethod("IncreaseChaosOnServer", -10f);

        Assert.AreEqual(0f, _gameManager.ChaosLevel);
    }

    [Test]
    public void DecreaseChaos_IgnoresNegativeAmount()
    {
        InvokePrivateMethod("IncreaseChaosOnServer", 10f);
        InvokePrivateMethod("DecreaseChaosOnServer", -5f);

        Assert.AreEqual(10f, _gameManager.ChaosLevel);
    }

    [Test]
    public void HasReachedChaosThreshold_ReturnsTrueWhenThresholdReached()
    {
        _gameManager.Settings.ChaosLevelThreshold = 10f;

        InvokePrivateMethod("IncreaseChaosOnServer", 10f);

        Assert.IsTrue(_gameManager.HasReachedChaosThreshold());
    }

    [Test]
    public void HasReachedChaosThreshold_ReturnsFalseBelowThreshold()
    {
        _gameManager.Settings.ChaosLevelThreshold = 10f;

        InvokePrivateMethod("IncreaseChaosOnServer", 5f);

        Assert.IsFalse(_gameManager.HasReachedChaosThreshold());
    }

    // Paths
    [Test]
    public void SetPathOwner_StoresOwner()
    {
        GameObject pathObject = new GameObject("Path");
        PathConnection path = pathObject.AddComponent<PathConnection>();

        _gameManager.SetPathOwner(path, _playerOne);

        Assert.AreEqual(_playerOne, _gameManager.GetPathOwner(path));

        Object.DestroyImmediate(pathObject);
    }

    [Test]
    public void RegisterClueOnPath_StoresClue()
    {
        GameObject pathObject = new GameObject("Path");
        GameObject clueObject = new GameObject("Clue");

        PathConnection path = pathObject.AddComponent<PathConnection>();
        ClueLocation clue = clueObject.AddComponent<ClueLocation>();

        _gameManager.RegisterClueOnPath(path, clue);

        Assert.AreEqual(1, _gameManager.GetCluesOnPath(path).Count);
        Assert.AreSame(clue, _gameManager.GetCluesOnPath(path)[0]);

        Object.DestroyImmediate(pathObject);
        Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RemoveClueFromPath_RemovesClue()
    {
        GameObject pathObject = new GameObject("Path");
        GameObject clueObject = new GameObject("Clue");

        PathConnection path = pathObject.AddComponent<PathConnection>();
        ClueLocation clue = clueObject.AddComponent<ClueLocation>();

        _gameManager.RegisterClueOnPath(path, clue);
        _gameManager.RemoveClueFromPath(path, clue);

        Assert.AreEqual(0, _gameManager.GetCluesOnPath(path).Count);

        Object.DestroyImmediate(pathObject);
        Object.DestroyImmediate(clueObject);
    }
}
