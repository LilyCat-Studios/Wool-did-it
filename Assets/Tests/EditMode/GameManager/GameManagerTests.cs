using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class GameManagerTests
{
    private GameObject _gameObject;
    private GameManager _gameManager;

    [SetUp]
    public void SetUp()
    {
        _gameObject = new GameObject("GameManager");
        _gameManager = _gameObject.AddComponent<GameManager>();
    }

    [TearDown]
    public void TearDown()
    {
        if (_gameObject != null)
            UnityEngine.Object.DestroyImmediate(_gameObject);
    }

    // Singleton

    [Test]
    public void Awake_SetsInstance()
    {
        InvokePrivateMethod(_gameManager, "Awake");

        Assert.AreSame(_gameManager, GameManager.Instance);
    }

    [Test]
    public void OnDestroy_ClearsInstance()
    {
        InvokePrivateMethod(_gameManager, "Awake");

        Assert.AreSame(_gameManager, GameManager.Instance);

        InvokePrivateMethod(_gameManager, "OnDestroy");

        Assert.IsNull(GameManager.Instance);
    }

    // Player statistics - Tasks

    [Test]
    public void RegisterTaskCompleted_IncreasesTaskCount()
    {
        string playerId = "Player1";
        Task task = GetFirstEnumValue<Task>();

        InvokePrivateMethod(
            _gameManager,
            "RegisterTaskCompletedOnServer",
            playerId,
            task
        );

        Assert.AreEqual(1, _gameManager.GetTasksCompleted(playerId, task));
    }

    [Test]
    public void RegisterTaskCompleted_CanRegisterMultipleTasks()
    {
        string playerId = "Player1";
        Task task = GetFirstEnumValue<Task>();

        InvokePrivateMethod(
            _gameManager,
            "RegisterTaskCompletedOnServer",
            playerId,
            task
        );

        InvokePrivateMethod(
            _gameManager,
            "RegisterTaskCompletedOnServer",
            playerId,
            task
        );

        Assert.AreEqual(2, _gameManager.GetTasksCompleted(playerId, task));
    }

    [Test]
    public void RegisterTaskCompleted_TracksDifferentPlayersSeparately()
    {
        Task task = GetFirstEnumValue<Task>();

        InvokePrivateMethod(
            _gameManager,
            "RegisterTaskCompletedOnServer",
            "Player1",
            task
        );

        InvokePrivateMethod(
            _gameManager,
            "RegisterTaskCompletedOnServer",
            "Player2",
            task
        );

        Assert.AreEqual(1, _gameManager.GetTasksCompleted("Player1", task));
        Assert.AreEqual(1, _gameManager.GetTasksCompleted("Player2", task));
    }

    [Test]
    public void RegisterTaskCompleted_IgnoresEmptyPlayerId()
    {
        Task task = GetFirstEnumValue<Task>();

        InvokePrivateMethod(
            _gameManager,
            "RegisterTaskCompletedOnServer",
            "",
            task
        );

        Assert.AreEqual(0, _gameManager.GetTasksCompleted("", task));
    }

    [Test]
    public void GetTasksCompleted_ReturnsZeroForUnknownPlayer()
    {
        Task task = GetFirstEnumValue<Task>();

        Assert.AreEqual(0, _gameManager.GetTasksCompleted("UnknownPlayer", task));
    }

    [Test]
    public void GetTasksCompleted_ReturnsZeroForNullPlayerId()
    {
        Task task = GetFirstEnumValue<Task>();

        Assert.AreEqual(0, _gameManager.GetTasksCompleted(null, task));
    }

    // Player statistics - Eggs

    [Test]
    public void RegisterEggDestroyed_IncreasesEggCount()
    {
        InvokePrivateMethod(
            _gameManager,
            "RegisterEggDestroyedOnServer",
            "Player1"
        );

        Assert.AreEqual(1, _gameManager.GetEggsDestroyed("Player1"));
    }

    [Test]
    public void RegisterEggDestroyed_CanRegisterMultipleEggs()
    {
        InvokePrivateMethod(
            _gameManager,
            "RegisterEggDestroyedOnServer",
            "Player1"
        );

        InvokePrivateMethod(
            _gameManager,
            "RegisterEggDestroyedOnServer",
            "Player1"
        );

        Assert.AreEqual(2, _gameManager.GetEggsDestroyed("Player1"));
    }

    [Test]
    public void RegisterEggDestroyed_TracksDifferentPlayersSeparately()
    {
        InvokePrivateMethod(
            _gameManager,
            "RegisterEggDestroyedOnServer",
            "Player1"
        );

        InvokePrivateMethod(
            _gameManager,
            "RegisterEggDestroyedOnServer",
            "Player2"
        );

        Assert.AreEqual(1, _gameManager.GetEggsDestroyed("Player1"));
        Assert.AreEqual(1, _gameManager.GetEggsDestroyed("Player2"));
    }

    [Test]
    public void RegisterEggDestroyed_IgnoresEmptyPlayerId()
    {
        InvokePrivateMethod(
            _gameManager,
            "RegisterEggDestroyedOnServer",
            ""
        );

        Assert.AreEqual(0, _gameManager.GetEggsDestroyed(""));
    }

    [Test]
    public void GetEggsDestroyed_ReturnsZeroForUnknownPlayer()
    {
        Assert.AreEqual(0, _gameManager.GetEggsDestroyed("UnknownPlayer"));
    }

    // Player statistics - Dog drag

    [Test]
    public void RegisterDogDrag_IncreasesDragCount()
    {
        InvokePrivateMethod(
            _gameManager,
            "RegisterDogDragOnServer",
            "Player1"
        );

        Assert.AreEqual(1, _gameManager.GetDogDragCount("Player1"));
    }

    [Test]
    public void RegisterDogDrag_CanRegisterMultipleDrags()
    {
        InvokePrivateMethod(
            _gameManager,
            "RegisterDogDragOnServer",
            "Player1"
        );

        InvokePrivateMethod(
            _gameManager,
            "RegisterDogDragOnServer",
            "Player1"
        );

        Assert.AreEqual(2, _gameManager.GetDogDragCount("Player1"));
    }

    [Test]
    public void RegisterDogDrag_TracksDifferentPlayersSeparately()
    {
        InvokePrivateMethod(
            _gameManager,
            "RegisterDogDragOnServer",
            "Player1"
        );

        InvokePrivateMethod(
            _gameManager,
            "RegisterDogDragOnServer",
            "Player2"
        );

        Assert.AreEqual(1, _gameManager.GetDogDragCount("Player1"));
        Assert.AreEqual(1, _gameManager.GetDogDragCount("Player2"));
    }

    [Test]
    public void RegisterDogDrag_IgnoresEmptyPlayerId()
    {
        InvokePrivateMethod(
            _gameManager,
            "RegisterDogDragOnServer",
            ""
        );

        Assert.AreEqual(0, _gameManager.GetDogDragCount(""));
    }

    [Test]
    public void GetDogDragCount_ReturnsZeroForUnknownPlayer()
    {
        Assert.AreEqual(0, _gameManager.GetDogDragCount("UnknownPlayer"));
    }

    // Clue pickup

    [Test]
    public void RegisterCluePickup_StoresPickupEvent()
    {
        GameObject clueObject = new GameObject("Clue");
        ClueLocation location = clueObject.AddComponent<ClueLocation>();

        _gameManager.RegisterCluePickup("Player1", clueObject, location);

        IReadOnlyList<GameManager.CluePickupEvent> history =
            _gameManager.GetCluePickupHistory(clueObject);

        Assert.AreEqual(1, history.Count);
        Assert.AreEqual("Player1", history[0].PlayerId);
        Assert.AreSame(location, history[0].Location);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterCluePickup_StoresPickupPosition()
    {
        GameObject clueObject = new GameObject("Clue");
        clueObject.transform.position = new Vector3(1f, 2f, 3f);

        ClueLocation location = clueObject.AddComponent<ClueLocation>();

        _gameManager.RegisterCluePickup("Player1", clueObject, location);

        GameManager.CluePickupEvent pickup =
            _gameManager.GetCluePickupHistory(clueObject)[0];

        Assert.AreEqual(new Vector3(1f, 2f, 3f), pickup.Position);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterCluePickup_CanRegisterMultiplePickups()
    {
        GameObject clueObject = new GameObject("Clue");
        ClueLocation location = clueObject.AddComponent<ClueLocation>();

        _gameManager.RegisterCluePickup("Player1", clueObject, location);
        _gameManager.RegisterCluePickup("Player2", clueObject, location);

        Assert.AreEqual(2, _gameManager.GetCluePickupHistory(clueObject).Count);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterCluePickup_IgnoresNullPlayerId()
    {
        GameObject clueObject = new GameObject("Clue");
        ClueLocation location = clueObject.AddComponent<ClueLocation>();

        _gameManager.RegisterCluePickup(null, clueObject, location);

        Assert.AreEqual(0, _gameManager.GetCluePickupHistory(clueObject).Count);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterCluePickup_IgnoresNullClueObject()
    {
        GameObject clueObject = new GameObject("Clue");

        _gameManager.RegisterCluePickup("Player1", null, null);

        Assert.AreEqual(0, _gameManager.GetCluePickupHistory(clueObject).Count);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void GetCluePickupHistory_ReturnsEmptyListForUnknownClue()
    {
        GameObject clueObject = new GameObject("Clue");

        Assert.AreEqual(0, _gameManager.GetCluePickupHistory(clueObject).Count);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void GetCluePickupHistory_ReturnsEmptyListForNullClue()
    {
        Assert.AreEqual(0, _gameManager.GetCluePickupHistory(null).Count);
    }

    // Clue drop

    [Test]
    public void RegisterClueDrop_StoresDropEvent()
    {
        GameObject clueObject = new GameObject("Clue");
        ClueLocation location = clueObject.AddComponent<ClueLocation>();

        _gameManager.RegisterClueDrop("Player1", clueObject, location);

        IReadOnlyList<GameManager.ClueDropEvent> history =
            _gameManager.GetClueDropHistory(clueObject);

        Assert.AreEqual(1, history.Count);
        Assert.AreEqual("Player1", history[0].PlayerId);
        Assert.AreSame(location, history[0].Location);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterClueDrop_StoresDropPosition()
    {
        GameObject clueObject = new GameObject("Clue");
        clueObject.transform.position = new Vector3(4f, 5f, 6f);

        ClueLocation location = clueObject.AddComponent<ClueLocation>();

        _gameManager.RegisterClueDrop("Player1", clueObject, location);

        GameManager.ClueDropEvent drop =
            _gameManager.GetClueDropHistory(clueObject)[0];

        Assert.AreEqual(new Vector3(4f, 5f, 6f), drop.Position);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterClueDrop_CanRegisterMultipleDrops()
    {
        GameObject clueObject = new GameObject("Clue");
        ClueLocation location = clueObject.AddComponent<ClueLocation>();

        _gameManager.RegisterClueDrop("Player1", clueObject, location);
        _gameManager.RegisterClueDrop("Player2", clueObject, location);

        Assert.AreEqual(2, _gameManager.GetClueDropHistory(clueObject).Count);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterClueDrop_IgnoresNullPlayerId()
    {
        GameObject clueObject = new GameObject("Clue");
        ClueLocation location = clueObject.AddComponent<ClueLocation>();

        _gameManager.RegisterClueDrop(null, clueObject, location);

        Assert.AreEqual(0, _gameManager.GetClueDropHistory(clueObject).Count);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterClueDrop_IgnoresNullClueObject()
    {
        GameObject clueObject = new GameObject("Clue");

        _gameManager.RegisterClueDrop("Player1", null, null);

        Assert.AreEqual(0, _gameManager.GetClueDropHistory(clueObject).Count);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void GetClueDropHistory_ReturnsEmptyListForUnknownClue()
    {
        GameObject clueObject = new GameObject("Clue");

        Assert.AreEqual(0, _gameManager.GetClueDropHistory(clueObject).Count);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void GetClueDropHistory_ReturnsEmptyListForNullClue()
    {
        Assert.AreEqual(0, _gameManager.GetClueDropHistory(null).Count);
    }

    // Clue destruction

    [Test]
    public void RegisterClueDestroyed_StoresPlayerId()
    {
        GameObject clueObject = new GameObject("Clue");

        _gameManager.RegisterClueDestroyed("Player1", clueObject);

        IReadOnlyList<string> destroyedBy =
            _gameManager.GetClueDestroyedBy(clueObject);

        Assert.AreEqual(1, destroyedBy.Count);
        Assert.AreEqual("Player1", destroyedBy[0]);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterClueDestroyed_DoesNotStoreDuplicatePlayer()
    {
        GameObject clueObject = new GameObject("Clue");

        _gameManager.RegisterClueDestroyed("Player1", clueObject);
        _gameManager.RegisterClueDestroyed("Player1", clueObject);

        Assert.AreEqual(1, _gameManager.GetClueDestroyedBy(clueObject).Count);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterClueDestroyed_AllowsDifferentPlayers()
    {
        GameObject clueObject = new GameObject("Clue");

        _gameManager.RegisterClueDestroyed("Player1", clueObject);
        _gameManager.RegisterClueDestroyed("Player2", clueObject);

        Assert.AreEqual(2, _gameManager.GetClueDestroyedBy(clueObject).Count);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterClueDestroyed_IgnoresNullPlayerId()
    {
        GameObject clueObject = new GameObject("Clue");

        _gameManager.RegisterClueDestroyed(null, clueObject);

        Assert.AreEqual(0, _gameManager.GetClueDestroyedBy(clueObject).Count);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterClueDestroyed_IgnoresNullClueObject()
    {
        _gameManager.RegisterClueDestroyed("Player1", null);
    }

    [Test]
    public void GetClueDestroyedBy_ReturnsEmptyListForUnknownClue()
    {
        GameObject clueObject = new GameObject("Clue");

        Assert.AreEqual(0, _gameManager.GetClueDestroyedBy(clueObject).Count);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void GetClueDestroyedBy_ReturnsEmptyListForNullClue()
    {
        Assert.AreEqual(0, _gameManager.GetClueDestroyedBy(null).Count);
    }

    // Paths

    [Test]
    public void SetPathOwner_StoresOwner()
    {
        GameObject pathObject = new GameObject("Path");
        PathConnection path = pathObject.AddComponent<PathConnection>();

        _gameManager.SetPathOwner(path, "Player1");

        Assert.AreEqual("Player1", _gameManager.GetPathOwner(path));

        UnityEngine.Object.DestroyImmediate(pathObject);
    }

    [Test]
    public void SetPathOwner_CanChangeOwner()
    {
        GameObject pathObject = new GameObject("Path");
        PathConnection path = pathObject.AddComponent<PathConnection>();

        _gameManager.SetPathOwner(path, "Player1");
        _gameManager.SetPathOwner(path, "Player2");

        Assert.AreEqual("Player2", _gameManager.GetPathOwner(path));

        UnityEngine.Object.DestroyImmediate(pathObject);
    }

    [Test]
    public void SetPathOwner_IgnoresNullPath()
    {
        _gameManager.SetPathOwner(null, "Player1");

        Assert.IsNull(_gameManager.GetPathOwner(null));
    }

    [Test]
    public void SetPathOwner_IgnoresEmptySheepId()
    {
        GameObject pathObject = new GameObject("Path");
        PathConnection path = pathObject.AddComponent<PathConnection>();

        _gameManager.SetPathOwner(path, "");

        Assert.IsNull(_gameManager.GetPathOwner(path));

        UnityEngine.Object.DestroyImmediate(pathObject);
    }

    [Test]
    public void GetPathOwner_ReturnsNullForUnknownPath()
    {
        GameObject pathObject = new GameObject("Path");
        PathConnection path = pathObject.AddComponent<PathConnection>();

        Assert.IsNull(_gameManager.GetPathOwner(path));

        UnityEngine.Object.DestroyImmediate(pathObject);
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

        UnityEngine.Object.DestroyImmediate(pathObject);
        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterClueOnPath_DoesNotAddDuplicateClue()
    {
        GameObject pathObject = new GameObject("Path");
        GameObject clueObject = new GameObject("Clue");

        PathConnection path = pathObject.AddComponent<PathConnection>();
        ClueLocation clue = clueObject.AddComponent<ClueLocation>();

        _gameManager.RegisterClueOnPath(path, clue);
        _gameManager.RegisterClueOnPath(path, clue);

        Assert.AreEqual(1, _gameManager.GetCluesOnPath(path).Count);

        UnityEngine.Object.DestroyImmediate(pathObject);
        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterClueOnPath_IgnoresNullPath()
    {
        GameObject clueObject = new GameObject("Clue");
        ClueLocation clue = clueObject.AddComponent<ClueLocation>();

        _gameManager.RegisterClueOnPath(null, clue);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RegisterClueOnPath_IgnoresNullClue()
    {
        GameObject pathObject = new GameObject("Path");
        PathConnection path = pathObject.AddComponent<PathConnection>();

        _gameManager.RegisterClueOnPath(path, null);

        Assert.AreEqual(0, _gameManager.GetCluesOnPath(path).Count);

        UnityEngine.Object.DestroyImmediate(pathObject);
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

        UnityEngine.Object.DestroyImmediate(pathObject);
        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RemoveClueFromPath_DoesNotRemoveOtherClues()
    {
        GameObject pathObject = new GameObject("Path");
        GameObject firstClueObject = new GameObject("FirstClue");
        GameObject secondClueObject = new GameObject("SecondClue");

        PathConnection path = pathObject.AddComponent<PathConnection>();
        ClueLocation firstClue = firstClueObject.AddComponent<ClueLocation>();
        ClueLocation secondClue = secondClueObject.AddComponent<ClueLocation>();

        _gameManager.RegisterClueOnPath(path, firstClue);
        _gameManager.RegisterClueOnPath(path, secondClue);

        _gameManager.RemoveClueFromPath(path, firstClue);

        Assert.AreEqual(1, _gameManager.GetCluesOnPath(path).Count);
        Assert.AreSame(secondClue, _gameManager.GetCluesOnPath(path)[0]);

        UnityEngine.Object.DestroyImmediate(pathObject);
        UnityEngine.Object.DestroyImmediate(firstClueObject);
        UnityEngine.Object.DestroyImmediate(secondClueObject);
    }

    [Test]
    public void RemoveClueFromPath_IgnoresNullPath()
    {
        GameObject clueObject = new GameObject("Clue");
        ClueLocation clue = clueObject.AddComponent<ClueLocation>();

        _gameManager.RemoveClueFromPath(null, clue);

        UnityEngine.Object.DestroyImmediate(clueObject);
    }

    [Test]
    public void RemoveClueFromPath_IgnoresNullClue()
    {
        GameObject pathObject = new GameObject("Path");
        PathConnection path = pathObject.AddComponent<PathConnection>();

        _gameManager.RemoveClueFromPath(path, null);

        UnityEngine.Object.DestroyImmediate(pathObject);
    }

    [Test]
    public void GetCluesOnPath_ReturnsEmptyListForUnknownPath()
    {
        GameObject pathObject = new GameObject("Path");
        PathConnection path = pathObject.AddComponent<PathConnection>();

        Assert.AreEqual(0, _gameManager.GetCluesOnPath(path).Count);

        UnityEngine.Object.DestroyImmediate(pathObject);
    }

    [Test]
    public void GetCluesOnPath_ReturnsEmptyListForNullPath()
    {
        Assert.AreEqual(0, _gameManager.GetCluesOnPath(null).Count);
    }

    // Chaos

    [Test]
    public void IncreaseChaosOnServer_IncreasesChaosLevel()
    {
        InvokePrivateMethod(
            _gameManager,
            "IncreaseChaosOnServer",
            10f
        );

        Assert.AreEqual(10f, _gameManager.ChaosLevel);
    }

    [Test]
    public void IncreaseChaosOnServer_CanIncreaseChaosMultipleTimes()
    {
        InvokePrivateMethod(_gameManager, "IncreaseChaosOnServer", 10f);
        InvokePrivateMethod(_gameManager, "IncreaseChaosOnServer", 5f);

        Assert.AreEqual(15f, _gameManager.ChaosLevel);
    }

    [Test]
    public void IncreaseChaosOnServer_IgnoresZero()
    {
        InvokePrivateMethod(
            _gameManager,
            "IncreaseChaosOnServer",
            0f
        );

        Assert.AreEqual(0f, _gameManager.ChaosLevel);
    }

    [Test]
    public void IncreaseChaosOnServer_IgnoresNegativeAmount()
    {
        InvokePrivateMethod(
            _gameManager,
            "IncreaseChaosOnServer",
            -5f
        );

        Assert.AreEqual(0f, _gameManager.ChaosLevel);
    }

    [Test]
    public void DecreaseChaosOnServer_DecreasesChaosLevel()
    {
        InvokePrivateMethod(_gameManager, "IncreaseChaosOnServer", 20f);

        InvokePrivateMethod(
            _gameManager,
            "DecreaseChaosOnServer",
            5f
        );

        Assert.AreEqual(15f, _gameManager.ChaosLevel);
    }

    [Test]
    public void DecreaseChaosOnServer_DoesNotGoBelowZero()
    {
        InvokePrivateMethod(_gameManager, "IncreaseChaosOnServer", 5f);

        InvokePrivateMethod(
            _gameManager,
            "DecreaseChaosOnServer",
            10f
        );

        Assert.AreEqual(0f, _gameManager.ChaosLevel);
    }

    [Test]
    public void DecreaseChaosOnServer_IgnoresZero()
    {
        InvokePrivateMethod(_gameManager, "IncreaseChaosOnServer", 10f);

        InvokePrivateMethod(
            _gameManager,
            "DecreaseChaosOnServer",
            0f
        );

        Assert.AreEqual(10f, _gameManager.ChaosLevel);
    }

    [Test]
    public void DecreaseChaosOnServer_IgnoresNegativeAmount()
    {
        InvokePrivateMethod(_gameManager, "IncreaseChaosOnServer", 10f);

        InvokePrivateMethod(
            _gameManager,
            "DecreaseChaosOnServer",
            -5f
        );

        Assert.AreEqual(10f, _gameManager.ChaosLevel);
    }

    // Helpers

    private T GetFirstEnumValue<T>() where T : Enum
    {
        Array values = Enum.GetValues(typeof(T));

        Assert.IsTrue(values.Length > 0, $"Enum {typeof(T).Name} has no values.");

        return (T)values.GetValue(0);
    }

    private object InvokePrivateMethod(
        object target,
        string methodName,
        params object[] parameters)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        Assert.IsNotNull(method, $"Method {methodName} was not found.");

        return method.Invoke(target, parameters);
    }
}
