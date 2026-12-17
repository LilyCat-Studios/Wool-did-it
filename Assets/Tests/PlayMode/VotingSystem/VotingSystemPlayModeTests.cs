using System;
using System.Collections;
using System.Reflection;
using Code.Scripts.GameManager;
using NUnit.Framework;
using PurrNet;
using UnityEngine;
using UnityEngine.TestTools;

public class VotingManagerPlayModeTests
{
    private GameObject _gameObject;
    private VotingManager _votingManager;

    [SetUp]
    public void SetUp()
    {
        _gameObject = new GameObject("VotingManager");
        _votingManager = _gameObject.AddComponent<VotingManager>();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (_gameObject != null)
            UnityEngine.Object.Destroy(_gameObject);

        yield return null;
    }

    // Receiving votes

    [UnityTest]
    public IEnumerator ReceiveVote_StoresVote()
    {
        PrepareVoting(1);

        Solution solution = CreateTestSolution();

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            default(PlayerID),
            solution);

        Assert.AreEqual(1, _votingManager.GetVoteCount());
        Assert.IsTrue(_votingManager.HaveAllPlayersVoted());

        yield return null;
    }

    [UnityTest]
    public IEnumerator ReceiveVote_InvokesOnVoteReceived()
    {
        PrepareVoting(1);

        int receivedVoteCount = 0;
        int requiredVoteCount = 0;

        _votingManager.OnVoteReceived += (received, required) =>
        {
            receivedVoteCount = received;
            requiredVoteCount = required;
        };

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            default(PlayerID),
            CreateTestSolution());

        Assert.AreEqual(1, receivedVoteCount);
        Assert.AreEqual(1, requiredVoteCount);

        yield return null;
    }

    [UnityTest]
    public IEnumerator ReceiveVote_AllVotesReceived_InvokesOnAllVotesReceived()
    {
        PrepareVoting(1);

        bool eventInvoked = false;
        _votingManager.OnAllVotesReceived += () => eventInvoked = true;

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            default(PlayerID),
            CreateTestSolution());

        Assert.IsTrue(eventInvoked);

        yield return null;
    }

    [UnityTest]
    public IEnumerator ReceiveVote_WhenVotingHasEnded_DoesNotStoreVote()
    {
        PrepareVoting(1);
        SetPrivateField(_votingManager, "_hasVotedEnded", true);

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            default(PlayerID),
            CreateTestSolution());

        Assert.AreEqual(0, _votingManager.GetVoteCount());

        yield return null;
    }

    [UnityTest]
    public IEnumerator ReceiveVote_WhenVotingHasNotStarted_DoesNotStoreVote()
    {
        PrepareVoting(1);
        SetPrivateField(_votingManager, "_hasVotedStarted", false);

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            default(PlayerID),
            CreateTestSolution());

        Assert.AreEqual(0, _votingManager.GetVoteCount());

        yield return null;
    }

    // Vote counts

    [UnityTest]
    public IEnumerator GetVoteCount_WithoutVotes_ReturnsZero()
    {
        Assert.AreEqual(0, _votingManager.GetVoteCount());

        yield return null;
    }

    [UnityTest]
    public IEnumerator HaveAllPlayersVoted_WithoutRequiredVotes_ReturnsFalse()
    {
        Assert.IsFalse(_votingManager.HaveAllPlayersVoted());

        yield return null;
    }

    [UnityTest]
    public IEnumerator HaveAllPlayersVoted_BeforeAllVotes_ReturnsFalse()
    {
        PrepareVoting(2);

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            default(PlayerID),
            CreateTestSolution());

        Assert.IsFalse(_votingManager.HaveAllPlayersVoted());

        yield return null;
    }

    [UnityTest]
    public IEnumerator HasPlayerVoted_BeforeVoting_ReturnsFalse()
    {
        Assert.IsFalse(_votingManager.HasPlayerVoted(default(PlayerID)));

        yield return null;
    }

    [UnityTest]
    public IEnumerator HasPlayerVoted_AfterVote_ReturnsTrue()
    {
        PrepareVoting(1);

        PlayerID playerID = default;

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            playerID,
            CreateTestSolution());

        Assert.IsTrue(_votingManager.HasPlayerVoted(playerID));

        yield return null;
    }

    // Available sheep colors

    [UnityTest]
    public IEnumerator ApplyAvailableColors_StoresColors()
    {
        SheepColor[] colors = GetFirstTwoEnumValues<SheepColor>();

        InvokePrivateMethod(
            _votingManager,
            "ApplyAvailableColors",
            (object)colors);

        CollectionAssert.AreEqual(colors, _votingManager.GetAvailableColors());

        yield return null;
    }

    [UnityTest]
    public IEnumerator ApplyAvailableColors_InvokesOnAvailableColorsReceived()
    {
        bool eventInvoked = false;

        _votingManager.OnAvailableColorsReceived += () => eventInvoked = true;

        SheepColor[] colors = GetFirstTwoEnumValues<SheepColor>();

        InvokePrivateMethod(
            _votingManager,
            "ApplyAvailableColors",
            (object)colors);

        Assert.IsTrue(eventInvoked);

        yield return null;
    }

    [UnityTest]
    public IEnumerator GetAvailableColors_ReturnsEmptyArrayInitially()
    {
        Assert.IsEmpty(_votingManager.GetAvailableColors());

        yield return null;
    }

    [UnityTest]
    public IEnumerator GetAvailableColors_ReturnsCopyOfAvailableColors()
    {
        SheepColor[] colors = GetFirstTwoEnumValues<SheepColor>();

        InvokePrivateMethod(
            _votingManager,
            "ApplyAvailableColors",
            (object)colors);

        SheepColor[] receivedColors = _votingManager.GetAvailableColors();

        receivedColors[0] = GetDifferentEnumValue(colors[0]);

        CollectionAssert.AreEqual(colors, _votingManager.GetAvailableColors());

        yield return null;
    }

    // Helpers

    private void PrepareVoting(int requiredVoteCount)
    {
        SetPrivateField(_votingManager, "_hasVotedStarted", true);
        SetPrivateField(_votingManager, "_hasVotedEnded", false);
        SetPrivateField(_votingManager, "_requiredVoteCount", requiredVoteCount);
    }

    private Solution CreateTestSolution()
    {
        return new Solution(
            GetFirstEnumValue<SheepColor>(),
            GetFirstEnumValue<Weapon>(),
            GetFirstEnumValue<MurderLocation>());
    }

    private T GetFirstEnumValue<T>() where T : Enum
    {
        Array values = Enum.GetValues(typeof(T));
        return (T)values.GetValue(0);
    }

    private T[] GetFirstTwoEnumValues<T>() where T : Enum
    {
        Array values = Enum.GetValues(typeof(T));

        Assert.GreaterOrEqual(
            values.Length,
            2,
            $"Enum '{typeof(T).Name}' must contain at least two values.");

        return new[]
        {
            (T)values.GetValue(0),
            (T)values.GetValue(1)
        };
    }

    private T GetDifferentEnumValue<T>(T currentValue) where T : Enum
    {
        foreach (T value in Enum.GetValues(typeof(T)))
        {
            if (!value.Equals(currentValue))
                return value;
        }

        throw new InvalidOperationException(
            $"Enum '{typeof(T).Name}' does not contain another value.");
    }

    private void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.IsNotNull(field, $"Field '{fieldName}' was not found.");

        field.SetValue(target, value);
    }

    private object InvokePrivateMethod(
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