using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class GameManagerTests
{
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
        if (_gameManagerObject != null)
            Object.DestroyImmediate(_gameManagerObject);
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
            "Player1",
            Task.CollectingEggs
        );

        InvokePrivateMethod(
            "RegisterTaskCompletedOnServer",
            "Player1",
            Task.CollectingEggs
        );

        Assert.AreEqual(
            2,
            _gameManager.GetTasksCompleted("Player1", Task.CollectingEggs)
        );
    }

    [Test]
    public void RegisterTaskCompleted_TracksPlayersSeparately()
    {
        InvokePrivateMethod(
            "RegisterTaskCompletedOnServer",
            "Player1",
            Task.CollectingEggs
        );

        InvokePrivateMethod(
            "RegisterTaskCompletedOnServer",
            "Player2",
            Task.CollectingEggs
        );

        Assert.AreEqual(1, _gameManager.GetTasksCompleted("Player1", Task.CollectingEggs));
        Assert.AreEqual(1, _gameManager.GetTasksCompleted("Player2", Task.CollectingEggs));
    }

    [Test]
    public void GetTasksCompleted_ReturnsZeroForUnknownPlayer()
    {
        Assert.AreEqual(
            0,
            _gameManager.GetTasksCompleted("UnknownPlayer", Task.CollectingEggs)
        );
    }

    [Test]
    public void RegisterTaskCompleted_TracksDifferentTasksSeparately()
    {
        InvokePrivateMethod(
            "RegisterTaskCompletedOnServer",
            "Player1",
            Task.CollectingEggs
        );

        InvokePrivateMethod(
            "RegisterTaskCompletedOnServer",
            "Player1",
            Task.CleaningTheBarn
        );

        Assert.AreEqual(1, _gameManager.GetTasksCompleted("Player1", Task.CollectingEggs));
        Assert.AreEqual(1, _gameManager.GetTasksCompleted("Player1", Task.CleaningTheBarn));
    }

    // Player statistics - Eggs
    [Test]
    public void RegisterEggDestroyed_IncreasesEggCount()
    {
        InvokePrivateMethod("RegisterEggDestroyedOnServer", "Player1");
        InvokePrivateMethod("RegisterEggDestroyedOnServer", "Player1");

        Assert.AreEqual(2, _gameManager.GetEggsDestroyed("Player1"));
    }

    [Test]
    public void RegisterEggDestroyed_TracksPlayersSeparately()
    {
        InvokePrivateMethod("RegisterEggDestroyedOnServer", "Player1");
        InvokePrivateMethod("RegisterEggDestroyedOnServer", "Player2");

        Assert.AreEqual(1, _gameManager.GetEggsDestroyed("Player1"));
        Assert.AreEqual(1, _gameManager.GetEggsDestroyed("Player2"));
    }

    [Test]
    public void GetEggsDestroyed_ReturnsZeroForUnknownPlayer()
    {
        Assert.AreEqual(0, _gameManager.GetEggsDestroyed("UnknownPlayer"));
    }

    [Test]
    public void RegisterEggDestroyed_IgnoresEmptyPlayerId()
    {
        InvokePrivateMethod("RegisterEggDestroyedOnServer", "");

        Assert.AreEqual(0, _gameManager.GetEggsDestroyed(""));
    }

    // Player statistics - Egg collecting
    [Test]
    public void RegisterEggPickUp_IncreasesPlayerEggCount()
    {
        InvokePrivateMethod("RegisterEggPickUpOnServer", "Player1");
        InvokePrivateMethod("RegisterEggPickUpOnServer", "Player1");

        Assert.AreEqual(2, _gameManager.GetEggsPickedUp("Player1"));
    }

    [Test]
    public void RegisterEggPickUp_TracksPlayersSeparately()
    {
        InvokePrivateMethod("RegisterEggPickUpOnServer", "Player1");
        InvokePrivateMethod("RegisterEggPickUpOnServer", "Player2");

        Assert.AreEqual(1, _gameManager.GetEggsPickedUp("Player1"));
        Assert.AreEqual(1, _gameManager.GetEggsPickedUp("Player2"));
    }

    [Test]
    public void RegisterEggPickUp_IgnoresEmptyPlayerId()
    {
        InvokePrivateMethod("RegisterEggPickUpOnServer", "");

        Assert.AreEqual(0, _gameManager.GetEggsPickedUp(""));
    }

    [Test]
    public void RegisterEggDeposit_AddsDepositedEggCount()
    {
        InvokePrivateMethod("RegisterEggDepositOnServer", "Player1", 3);
        InvokePrivateMethod("RegisterEggDepositOnServer", "Player1", 2);

        Assert.AreEqual(5, _gameManager.GetEggsDeposited("Player1"));
    }

    [Test]
    public void RegisterEggDeposit_TracksPlayersSeparately()
    {
        InvokePrivateMethod("RegisterEggDepositOnServer", "Player1", 3);
        InvokePrivateMethod("RegisterEggDepositOnServer", "Player2", 1);

        Assert.AreEqual(3, _gameManager.GetEggsDeposited("Player1"));
        Assert.AreEqual(1, _gameManager.GetEggsDeposited("Player2"));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void RegisterEggDeposit_IgnoresNonPositiveCounts(int eggCount)
    {
        InvokePrivateMethod("RegisterEggDepositOnServer", "Player1", eggCount);

        Assert.AreEqual(0, _gameManager.GetEggsDeposited("Player1"));
    }

    [Test]
    public void RegisterEggDeposit_IgnoresEmptyPlayerId()
    {
        InvokePrivateMethod("RegisterEggDepositOnServer", "", 3);

        Assert.AreEqual(0, _gameManager.GetEggsDeposited(""));
    }

    [Test]
    public void GetEggStatistics_ReturnZeroForUnknownPlayer()
    {
        Assert.AreEqual(0, _gameManager.GetEggsPickedUp("UnknownPlayer"));
        Assert.AreEqual(0, _gameManager.GetEggsDeposited("UnknownPlayer"));
    }

    // Player statistics - Dog
    [Test]
    public void RegisterDogDrag_IncreasesDogDragCount()
    {
        InvokePrivateMethod("RegisterDogDragOnServer", "Player1");
        InvokePrivateMethod("RegisterDogDragOnServer", "Player1");

        Assert.AreEqual(2, _gameManager.GetDogDragCount("Player1"));
    }

    [Test]
    public void RegisterDogDrag_TracksPlayersSeparately()
    {
        InvokePrivateMethod("RegisterDogDragOnServer", "Player1");
        InvokePrivateMethod("RegisterDogDragOnServer", "Player2");

        Assert.AreEqual(1, _gameManager.GetDogDragCount("Player1"));
        Assert.AreEqual(1, _gameManager.GetDogDragCount("Player2"));
    }

    [Test]
    public void GetDogDragCount_ReturnsZeroForUnknownPlayer()
    {
        Assert.AreEqual(0, _gameManager.GetDogDragCount("UnknownPlayer"));
    }

    // Clues
    [Test]
    public void RegisterCluePickup_StoresPickupHistory()
    {
        GameObject clue = new GameObject("Clue");

        _gameManager.RegisterCluePickup("Player1", clue, null);

        var history = _gameManager.GetCluePickupHistory(clue);

        Assert.AreEqual(1, history.Count);
        Assert.AreEqual("Player1", history[0].PlayerId);

        Object.DestroyImmediate(clue);
    }

    [Test]
    public void RegisterClueDrop_StoresDropHistory()
    {
        GameObject clue = new GameObject("Clue");

        _gameManager.RegisterClueDrop("Player1", clue, null);

        var history = _gameManager.GetClueDropHistory(clue);

        Assert.AreEqual(1, history.Count);
        Assert.AreEqual("Player1", history[0].PlayerId);

        Object.DestroyImmediate(clue);
    }

    [Test]
    public void RegisterCluePickup_AllowsMultiplePickups()
    {
        GameObject clue = new GameObject("Clue");

        _gameManager.RegisterCluePickup("Player1", clue, null);
        _gameManager.RegisterCluePickup("Player2", clue, null);

        var history = _gameManager.GetCluePickupHistory(clue);

        Assert.AreEqual(2, history.Count);
        Assert.AreEqual("Player1", history[0].PlayerId);
        Assert.AreEqual("Player2", history[1].PlayerId);

        Object.DestroyImmediate(clue);
    }

    [Test]
    public void RegisterClueDestroyed_StoresDestroyingPlayer()
    {
        GameObject clue = new GameObject("Clue");

        _gameManager.RegisterClueDestroyed("Player1", clue);

        var destroyedBy = _gameManager.GetClueDestroyedBy(clue);

        CollectionAssert.Contains(destroyedBy, "Player1");

        Object.DestroyImmediate(clue);
    }

    [Test]
    public void RegisterClueDestroyed_DoesNotStoreSamePlayerTwice()
    {
        GameObject clue = new GameObject("Clue");

        _gameManager.RegisterClueDestroyed("Player1", clue);
        _gameManager.RegisterClueDestroyed("Player1", clue);

        Assert.AreEqual(1, _gameManager.GetClueDestroyedBy(clue).Count);

        Object.DestroyImmediate(clue);
    }

    [Test]
    public void GetCluePickupHistory_ReturnsEmptyForUnknownClue()
    {
        GameObject clue = new GameObject("Clue");

        Assert.AreEqual(0, _gameManager.GetCluePickupHistory(clue).Count);

        Object.DestroyImmediate(clue);
    }

    // Votes
    [Test]
    public void RegisterVote_StoresPlayerVote()
    {
        InvokePrivateMethod(
            "RegisterVoteOnServer",
            "Player1",
            "Player2"
        );

        Assert.AreEqual("Player2", _gameManager.GetPlayerVote("Player1"));
    }

    [Test]
    public void RegisterVote_UpdatesExistingVote()
    {
        InvokePrivateMethod(
            "RegisterVoteOnServer",
            "Player1",
            "Player2"
        );

        InvokePrivateMethod(
            "RegisterVoteOnServer",
            "Player1",
            "Player3"
        );

        Assert.AreEqual("Player3", _gameManager.GetPlayerVote("Player1"));
    }

    [Test]
    public void GetPlayerVote_ReturnsNullForUnknownPlayer()
    {
        Assert.IsNull(_gameManager.GetPlayerVote("UnknownPlayer"));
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

        _gameManager.SetPathOwner(path, "Player1");

        Assert.AreEqual("Player1", _gameManager.GetPathOwner(path));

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
