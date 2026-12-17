using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class GameManagerPlayModeTests
{
    private GameObject _gameObject;
    private GameManager _gameManager;

    [SetUp]
    public void SetUp()
    {
        _gameObject = new GameObject("GameManager");
        _gameManager = _gameObject.AddComponent<GameManager>();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (_gameObject != null)
            UnityEngine.Object.Destroy(_gameObject);

        yield return null;
    }

    // Tasks

    [UnityTest]
    public IEnumerator RegisterTaskCompleted_IncreasesPlayerTaskCount()
    {
        Task task = GetFirstEnumValue<Task>();

        InvokePrivateMethod(
            _gameManager,
            "RegisterTaskCompletedOnServer",
            "Player001",
            task);

        Assert.AreEqual(1, _gameManager.GetTasksCompleted("Player001", task));

        yield return null;
    }

    [UnityTest]
    public IEnumerator RegisterTaskCompleted_MultipleTimes_IncreasesCount()
    {
        Task task = GetFirstEnumValue<Task>();

        InvokePrivateMethod(_gameManager, "RegisterTaskCompletedOnServer", "Player001", task);
        InvokePrivateMethod(_gameManager, "RegisterTaskCompletedOnServer", "Player001", task);
        InvokePrivateMethod(_gameManager, "RegisterTaskCompletedOnServer", "Player001", task);

        Assert.AreEqual(3, _gameManager.GetTasksCompleted("Player001", task));

        yield return null;
    }

    [UnityTest]
    public IEnumerator RegisterTaskCompleted_DifferentPlayers_TracksSeparately()
    {
        Task task = GetFirstEnumValue<Task>();

        InvokePrivateMethod(_gameManager, "RegisterTaskCompletedOnServer", "Player001", task);
        InvokePrivateMethod(_gameManager, "RegisterTaskCompletedOnServer", "Player002", task);
        InvokePrivateMethod(_gameManager, "RegisterTaskCompletedOnServer", "Player002", task);

        Assert.AreEqual(1, _gameManager.GetTasksCompleted("Player001", task));
        Assert.AreEqual(2, _gameManager.GetTasksCompleted("Player002", task));

        yield return null;
    }

    [UnityTest]
    public IEnumerator RegisterTaskCompleted_EmptyPlayerId_DoesNothing()
    {
        Task task = GetFirstEnumValue<Task>();

        InvokePrivateMethod(_gameManager, "RegisterTaskCompletedOnServer", "", task);

        Assert.AreEqual(0, _gameManager.GetTasksCompleted("", task));

        yield return null;
    }

    [UnityTest]
    public IEnumerator GetTasksCompleted_UnknownPlayer_ReturnsZero()
    {
        Task task = GetFirstEnumValue<Task>();

        Assert.AreEqual(0, _gameManager.GetTasksCompleted("UnknownPlayer", task));

        yield return null;
    }

    // Eggs

    [UnityTest]
    public IEnumerator RegisterEggDestroyed_IncreasesPlayerEggCount()
    {
        InvokePrivateMethod(_gameManager, "RegisterEggDestroyedOnServer", "Player001");

        Assert.AreEqual(1, _gameManager.GetEggsDestroyed("Player001"));

        yield return null;
    }

    [UnityTest]
    public IEnumerator RegisterEggDestroyed_MultipleTimes_IncreasesCount()
    {
        InvokePrivateMethod(_gameManager, "RegisterEggDestroyedOnServer", "Player001");
        InvokePrivateMethod(_gameManager, "RegisterEggDestroyedOnServer", "Player001");
        InvokePrivateMethod(_gameManager, "RegisterEggDestroyedOnServer", "Player001");

        Assert.AreEqual(3, _gameManager.GetEggsDestroyed("Player001"));

        yield return null;
    }

    [UnityTest]
    public IEnumerator RegisterEggDestroyed_DifferentPlayers_TracksSeparately()
    {
        InvokePrivateMethod(_gameManager, "RegisterEggDestroyedOnServer", "Player001");
        InvokePrivateMethod(_gameManager, "RegisterEggDestroyedOnServer", "Player002");
        InvokePrivateMethod(_gameManager, "RegisterEggDestroyedOnServer", "Player002");

        Assert.AreEqual(1, _gameManager.GetEggsDestroyed("Player001"));
        Assert.AreEqual(2, _gameManager.GetEggsDestroyed("Player002"));

        yield return null;
    }

    [UnityTest]
    public IEnumerator RegisterEggDestroyed_EmptyPlayerId_DoesNothing()
    {
        InvokePrivateMethod(_gameManager, "RegisterEggDestroyedOnServer", "");

        Assert.AreEqual(0, _gameManager.GetEggsDestroyed(""));

        yield return null;
    }

    // Dog drag

    [UnityTest]
    public IEnumerator RegisterDogDrag_IncreasesPlayerDragCount()
    {
        InvokePrivateMethod(_gameManager, "RegisterDogDragOnServer", "Player001");

        Assert.AreEqual(1, _gameManager.GetDogDragCount("Player001"));

        yield return null;
    }

    [UnityTest]
    public IEnumerator RegisterDogDrag_MultipleTimes_IncreasesCount()
    {
        InvokePrivateMethod(_gameManager, "RegisterDogDragOnServer", "Player001");
        InvokePrivateMethod(_gameManager, "RegisterDogDragOnServer", "Player001");
        InvokePrivateMethod(_gameManager, "RegisterDogDragOnServer", "Player001");

        Assert.AreEqual(3, _gameManager.GetDogDragCount("Player001"));

        yield return null;
    }

    [UnityTest]
    public IEnumerator RegisterDogDrag_EmptyPlayerId_DoesNothing()
    {
        InvokePrivateMethod(_gameManager, "RegisterDogDragOnServer", "");

        Assert.AreEqual(0, _gameManager.GetDogDragCount(""));

        yield return null;
    }

    // Chaos

    [UnityTest]
    public IEnumerator IncreaseChaosOnServer_IncreasesChaosLevel()
    {
        InvokePrivateMethod(_gameManager, "IncreaseChaosOnServer", 25f);

        Assert.AreEqual(25f, _gameManager.ChaosLevel);

        yield return null;
    }

    [UnityTest]
    public IEnumerator IncreaseChaosOnServer_MultipleTimes_AddsAmounts()
    {
        InvokePrivateMethod(_gameManager, "IncreaseChaosOnServer", 10f);
        InvokePrivateMethod(_gameManager, "IncreaseChaosOnServer", 15f);

        Assert.AreEqual(25f, _gameManager.ChaosLevel);

        yield return null;
    }

    [UnityTest]
    public IEnumerator IncreaseChaosOnServer_ZeroAmount_DoesNothing()
    {
        InvokePrivateMethod(_gameManager, "IncreaseChaosOnServer", 0f);

        Assert.AreEqual(0f, _gameManager.ChaosLevel);

        yield return null;
    }

    [UnityTest]
    public IEnumerator IncreaseChaosOnServer_NegativeAmount_DoesNothing()
    {
        InvokePrivateMethod(_gameManager, "IncreaseChaosOnServer", -10f);

        Assert.AreEqual(0f, _gameManager.ChaosLevel);

        yield return null;
    }

    [UnityTest]
    public IEnumerator DecreaseChaosOnServer_DecreasesChaosLevel()
    {
        InvokePrivateMethod(_gameManager, "IncreaseChaosOnServer", 30f);
        InvokePrivateMethod(_gameManager, "DecreaseChaosOnServer", 10f);

        Assert.AreEqual(20f, _gameManager.ChaosLevel);

        yield return null;
    }

    [UnityTest]
    public IEnumerator DecreaseChaosOnServer_DoesNotGoBelowZero()
    {
        InvokePrivateMethod(_gameManager, "IncreaseChaosOnServer", 10f);
        InvokePrivateMethod(_gameManager, "DecreaseChaosOnServer", 20f);

        Assert.AreEqual(0f, _gameManager.ChaosLevel);

        yield return null;
    }

    [UnityTest]
    public IEnumerator DecreaseChaosOnServer_NegativeAmount_DoesNothing()
    {
        InvokePrivateMethod(_gameManager, "IncreaseChaosOnServer", 10f);
        InvokePrivateMethod(_gameManager, "DecreaseChaosOnServer", -5f);

        Assert.AreEqual(10f, _gameManager.ChaosLevel);

        yield return null;
    }

    // Helpers

    private T GetFirstEnumValue<T>() where T : Enum
    {
        Array values = Enum.GetValues(typeof(T));
        return (T)values.GetValue(0);
    }

    private static object InvokePrivateMethod(
        object target,
        string methodName,
        params object[] parameters)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.IsNotNull(method, $"Method '{methodName}' was not found.");

        return method.Invoke(target, parameters);
    }
}