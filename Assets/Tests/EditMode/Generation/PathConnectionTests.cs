using NUnit.Framework;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class PathConnectionTests
{
    private GameObject _pathObject;
    private GameObject _clueObject;
    private GameObject _nodeObject;

    private PathConnection _pathConnection;
    private ClueLocation _clueLocation;
    private Node _node;

    [SetUp]
    public void SetUp()
    {
        _pathObject = new GameObject("PathConnection");
        _clueObject = new GameObject("ClueLocation");
        _nodeObject = new GameObject("Node");

        _pathConnection = _pathObject.AddComponent<PathConnection>();
        _clueLocation = _clueObject.AddComponent<ClueLocation>();
        _node = _nodeObject.AddComponent<Node>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_pathObject);
        Object.DestroyImmediate(_clueObject);
        Object.DestroyImmediate(_nodeObject);
    }

    [Test]
    public void AddClueLocation_ValidLocation_AddsLocation()
    {
        _pathConnection.AddClueLocation(_clueLocation);

        Assert.Contains(_clueLocation,
            (System.Collections.ICollection)_pathConnection.ClueLocations);
    }

    [Test]
    public void AddClueLocation_DuplicateLocation_DoesNotAddTwice()
    {
        _pathConnection.AddClueLocation(_clueLocation);
        _pathConnection.AddClueLocation(_clueLocation);

        Assert.AreEqual(1, _pathConnection.ClueLocations.Count);
    }

    [Test]
    public void AddClueLocation_NullLocation_DoesNotAddLocation()
    {
        _pathConnection.AddClueLocation(null);

        Assert.AreEqual(0, _pathConnection.ClueLocations.Count);
    }

    [Test]
    public void RemoveClueLocation_ExistingLocation_RemovesLocation()
    {
        _pathConnection.AddClueLocation(_clueLocation);

        _pathConnection.RemoveClueLocation(_clueLocation);

        Assert.AreEqual(0, _pathConnection.ClueLocations.Count);
    }

    [Test]
    public void RemoveClueLocation_NullLocation_DoesNotRemoveAnything()
    {
        _pathConnection.AddClueLocation(_clueLocation);

        _pathConnection.RemoveClueLocation(null);

        Assert.AreEqual(1, _pathConnection.ClueLocations.Count);
    }

    [Test]
    public void ConnectedNodes_ConfiguredNodes_ReturnsNodes()
    {
        SetField(
            _pathConnection,
            "_connectedNodes",
            new[] { _node }
        );

        Assert.AreEqual(1, _pathConnection.ConnectedNodes.Count);
        Assert.AreSame(_node, _pathConnection.ConnectedNodes[0]);
    }

    private void SetField(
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
}
