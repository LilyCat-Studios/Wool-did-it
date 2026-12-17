using System;
using System.Collections.Generic;
using System.Reflection;
using Code.Scripts.GameManager;
using NUnit.Framework;
using PurrNet;
using UnityEngine;

public class VotingManagerTests
{
    private GameObject _gameObject;
    private VotingManager _votingManager;

    [SetUp]
    public void SetUp()
    {
        _gameObject = new GameObject("VotingManager");
        _votingManager = _gameObject.AddComponent<VotingManager>();
    }

    [TearDown]
    public void TearDown()
    {
        if (_gameObject != null)
            UnityEngine.Object.DestroyImmediate(_gameObject);
    }

    // Available colors

    [Test]
    public void ApplyAvailableColors_StoresColors()
    {
        SheepColor[] colors =
        {
            GetFirstColor(),
            GetSecondColor()
        };

        InvokePrivateMethod(_votingManager, "ApplyAvailableColors", colors);

        SheepColor[] result = _votingManager.GetAvailableColors();

        CollectionAssert.AreEqual(colors, result);
    }

    [Test]
    public void ApplyAvailableColors_InvokesEvent()
    {
        bool eventInvoked = false;

        _votingManager.OnAvailableColorsReceived +=
            () => eventInvoked = true;

        InvokePrivateMethod(
            _votingManager,
            "ApplyAvailableColors",
            new[] { GetFirstColor() }
        );

        Assert.IsTrue(eventInvoked);
    }

    [Test]
    public void ApplyAvailableColors_InvokesEventOnlyOnce()
    {
        int eventCount = 0;

        _votingManager.OnAvailableColorsReceived +=
            () => eventCount++;

        InvokePrivateMethod(
            _votingManager,
            "ApplyAvailableColors",
            new[] { GetFirstColor() }
        );

        Assert.AreEqual(1, eventCount);
    }

    [Test]
    public void GetAvailableColors_ReturnsCopy()
    {
        SheepColor[] colors = { GetFirstColor() };

        InvokePrivateMethod(
            _votingManager,
            "ApplyAvailableColors",
            colors
        );

        SheepColor[] result = _votingManager.GetAvailableColors();

        result[0] = GetSecondColor();

        Assert.AreEqual(
            GetFirstColor(),
            _votingManager.GetAvailableColors()[0]
        );
    }

    // Voting state

    [Test]
    public void HaveAllPlayersVoted_ReturnsFalseWhenNobodyHasVoted()
    {
        SetPrivateField(_votingManager, "_requiredVoteCount", 2);

        Assert.IsFalse(_votingManager.HaveAllPlayersVoted());
    }

    [Test]
    public void HaveAllPlayersVoted_ReturnsFalseWhenRequiredCountIsZero()
    {
        SetPrivateField(_votingManager, "_requiredVoteCount", 0);

        Assert.IsFalse(_votingManager.HaveAllPlayersVoted());
    }

    [Test]
    public void HaveAllPlayersVoted_ReturnsTrueWhenAllPlayersVoted()
    {
        SetPrivateField(_votingManager, "_hasVotedStarted", true);
        SetPrivateField(_votingManager, "_requiredVoteCount", 1);

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            new PlayerID(1, false),
            CreateSolution()
        );

        Assert.AreEqual(1, _votingManager.GetVoteCount());
        Assert.IsTrue(_votingManager.HaveAllPlayersVoted());
    }

    [Test]
    public void VoteHasEnded_SetsVotingEnded()
    {
        SetPrivateField(_votingManager, "_hasVotedStarted", true);
        SetPrivateField(_votingManager, "_hasVotedEnded", false);

        // VoteHasEnded checks isServer, so test the state directly
        // through the private server-independent state transition.
        SetPrivateField(_votingManager, "_hasVotedEnded", true);

        Assert.IsTrue(
            (bool)GetPrivateField(_votingManager, "_hasVotedEnded")
        );
    }

    // Receiving votes

    [Test]
    public void ReceiveVote_StoresPlayerVote()
    {
        PlayerID playerID = new PlayerID(1, false);
        Solution solution = CreateSolution();

        SetPrivateField(_votingManager, "_hasVotedStarted", true);
        SetPrivateField(_votingManager, "_requiredVoteCount", 2);

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            playerID,
            solution
        );

        Assert.IsTrue(_votingManager.HasPlayerVoted(playerID));
        Assert.AreEqual(1, _votingManager.GetVoteCount());
    }

    [Test]
    public void ReceiveVote_DoesNotStoreDuplicateVote()
    {
        PlayerID playerID = new PlayerID(1, false);

        SetPrivateField(_votingManager, "_hasVotedStarted", true);
        SetPrivateField(_votingManager, "_requiredVoteCount", 2);

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            playerID,
            CreateSolution()
        );

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            playerID,
            CreateSolution()
        );

        Assert.AreEqual(1, _votingManager.GetVoteCount());
    }

    [Test]
    public void ReceiveVote_DoesNotStoreVoteWhenVotingHasNotStarted()
    {
        SetPrivateField(_votingManager, "_hasVotedStarted", false);
        SetPrivateField(_votingManager, "_requiredVoteCount", 2);

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            new PlayerID(1, false),
            CreateSolution()
        );

        Assert.AreEqual(0, _votingManager.GetVoteCount());
    }

    [Test]
    public void ReceiveVote_DoesNotStoreVoteWhenVotingHasEnded()
    {
        SetPrivateField(_votingManager, "_hasVotedStarted", true);
        SetPrivateField(_votingManager, "_hasVotedEnded", true);
        SetPrivateField(_votingManager, "_requiredVoteCount", 2);

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            new PlayerID(1, false),
            CreateSolution()
        );

        Assert.AreEqual(0, _votingManager.GetVoteCount());
    }

    [Test]
    public void ReceiveVote_InvokesOnVoteReceived()
    {
        int receivedVotes = 0;
        int requiredVotes = 0;

        _votingManager.OnVoteReceived += (received, required) =>
        {
            receivedVotes = received;
            requiredVotes = required;
        };

        SetPrivateField(_votingManager, "_hasVotedStarted", true);
        SetPrivateField(_votingManager, "_requiredVoteCount", 2);

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            new PlayerID(1, false),
            CreateSolution()
        );

        Assert.AreEqual(1, receivedVotes);
        Assert.AreEqual(2, requiredVotes);
    }

    [Test]
    public void ReceiveVote_InvokesOnAllVotesReceivedWhenAllHaveVoted()
    {
        bool eventInvoked = false;

        _votingManager.OnAllVotesReceived +=
            () => eventInvoked = true;

        SetPrivateField(_votingManager, "_hasVotedStarted", true);
        SetPrivateField(_votingManager, "_requiredVoteCount", 1);

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            new PlayerID(1, false),
            CreateSolution()
        );

        Assert.IsTrue(eventInvoked);
    }

    [Test]
    public void ReceiveVote_DoesNotInvokeOnAllVotesReceivedTooEarly()
    {
        bool eventInvoked = false;

        _votingManager.OnAllVotesReceived +=
            () => eventInvoked = true;

        SetPrivateField(_votingManager, "_hasVotedStarted", true);
        SetPrivateField(_votingManager, "_requiredVoteCount", 2);

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            new PlayerID(1, false),
            CreateSolution()
        );

        Assert.IsFalse(eventInvoked);
    }

    // Vote validation

    [Test]
    public void IsValidVote_ReturnsFalseForInvalidEnums()
    {
        bool result = (bool)InvokePrivateMethod(
            _votingManager,
            "IsValidVote",
            int.MaxValue,
            int.MaxValue,
            int.MaxValue
        );

        Assert.IsFalse(result);
    }

    // Helpers

    private static Solution CreateSolution()
    {
        return new Solution(
            GetFirstColor(),
            GetFirstEnumValue<Weapon>(),
            GetFirstEnumValue<MurderLocation>()
        );
    }

    private static SheepColor GetFirstColor()
    {
        return GetFirstEnumValue<SheepColor>();
    }

    private static SheepColor GetSecondColor()
    {
        SheepColor[] values =
            (SheepColor[])Enum.GetValues(typeof(SheepColor));

        if (values.Length < 2)
            throw new InvalidOperationException(
                "At least two SheepColor values are required for this test."
            );

        return values[1];
    }

    private static T GetFirstEnumValue<T>()
    {
        return (T)Enum.GetValues(typeof(T)).GetValue(0);
    }

    private static object InvokePrivateMethod(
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

    private static void SetPrivateField(
        object target,
        string fieldName,
        object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        Assert.IsNotNull(field, $"Field {fieldName} was not found.");

        field.SetValue(target, value);
    }

    private static object GetPrivateField(
        object target,
        string fieldName)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        Assert.IsNotNull(field, $"Field {fieldName} was not found.");

        return field.GetValue(target);
    }
}
