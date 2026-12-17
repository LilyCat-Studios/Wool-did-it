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

        // VotingHasStarted gebruikt isServer.
        // In EditMode-tests stellen we de benodigde state rechtstreeks in.
        SetPrivateField(_votingManager, "_hasVotedStarted", true);
        SetPrivateField(_votingManager, "_hasVotedEnded", false);
        SetPrivateField(_votingManager, "_requiredVoteCount", 2);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_gameObject);
    }

    [Test]
    public void ReceiveVote_StoresPlayerVote()
    {
        // Arrange
        PlayerID playerID = new PlayerID(1, false);
        Solution solution = CreateSolution();

        // Act
        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            playerID,
            solution
        );

        // Assert
        Assert.IsTrue(_votingManager.HasPlayerVoted(playerID));
        Assert.AreEqual(1, _votingManager.GetVoteCount());
    }

    [Test]
    public void ReceiveVote_IgnoresExistingVote()
    {
        // Arrange
        PlayerID playerID = new PlayerID(1, false);
        Solution solution = CreateSolution();

        // Act
        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            playerID,
            solution
        );

        InvokePrivateMethod(
            _votingManager,
            "ReceiveVote",
            playerID,
            solution
        );

        // Assert
        Assert.AreEqual(1, _votingManager.GetVoteCount());
        Assert.IsTrue(_votingManager.HasPlayerVoted(playerID));
    }

    [Test]
    public void HasPlayerVoted_ReturnsFalseForUnknownPlayer()
    {
        // Arrange
        PlayerID playerID = new PlayerID(99, false);

        // Act
        bool hasVoted = _votingManager.HasPlayerVoted(playerID);

        // Assert
        Assert.IsFalse(hasVoted);
    }

    private Solution CreateSolution()
    {
        return new Solution(
            SheepColor.White,
            Weapon.Axe,
            MurderLocation.Pond
        );
    }

    private void InvokePrivateMethod(
        object target,
        string methodName,
        params object[] parameters)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        Assert.IsNotNull(
            method,
            $"Method {methodName} was not found."
        );

        method.Invoke(target, parameters);
    }

    private void SetPrivateField(
        object target,
        string fieldName,
        object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        Assert.IsNotNull(
            field,
            $"Field {fieldName} was not found."
        );

        field.SetValue(target, value);
    }
}