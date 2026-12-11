using System.Collections.Generic;
using System.Reflection;
using Code.Scripts.Generation;
using NUnit.Framework;
using UnityEngine;

public class ClueLocationTests
{
    private GameObject _clueObject;
    private GameObject _pathObject;
    private GameObject _secondPathObject;

    private ClueLocation _clueLocation;
    private PathConnection _pathConnection;
    private PathConnection _secondPathConnection;

    [SetUp]
    public void SetUp()
    {
        _clueObject = new GameObject("ClueLocation");
        _pathObject = new GameObject("PathConnection");
        _secondPathObject = new GameObject("SecondPathConnection");

        _clueLocation = _clueObject.AddComponent<ClueLocation>();
        _pathConnection = _pathObject.AddComponent<PathConnection>();
        _secondPathConnection =
            _secondPathObject.AddComponent<PathConnection>();

        SetField(
            _clueLocation,
            "_supportedClueTypes",
            new List<ClueType>
            {
                ClueType.FarmersBody,
                ClueType.NormalClue
            }
        );
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_clueObject);
        Object.DestroyImmediate(_pathObject);
        Object.DestroyImmediate(_secondPathObject);
    }

    [Test]
    public void SupportsClue_SupportedType_ReturnsTrue()
    {
        Assert.IsTrue(
            _clueLocation.SupportsClue(ClueType.FarmersBody)
        );
    }

    [Test]
    public void SupportsClue_UnsupportedType_ReturnsFalse()
    {
        Assert.IsFalse(
            _clueLocation.SupportsClue(ClueType.WeaponType1)
        );
    }

    [Test]
    public void TrySetClue_SupportedType_SetsCurrentClue()
    {
        bool result =
            _clueLocation.TrySetClue(ClueType.FarmersBody);

        Assert.IsTrue(result);
        Assert.AreEqual(
            ClueType.FarmersBody,
            _clueLocation.CurrentClueType
        );
    }

    [Test]
    public void TrySetClue_UnsupportedType_DoesNotSetClue()
    {
        bool result =
            _clueLocation.TrySetClue(ClueType.WeaponType1);

        Assert.IsFalse(result);
        Assert.AreEqual(
            ClueType.None,
            _clueLocation.CurrentClueType
        );
    }

    [Test]
    public void TrySetClue_None_DoesNotSetClue()
    {
        bool result =
            _clueLocation.TrySetClue(ClueType.None);

        Assert.IsFalse(result);
        Assert.AreEqual(
            ClueType.None,
            _clueLocation.CurrentClueType
        );
    }

    [Test]
    public void ClearClue_ExistingClue_SetsClueToNone()
    {
        _clueLocation.TrySetClue(ClueType.FarmersBody);

        _clueLocation.ClearClue();

        Assert.AreEqual(
            ClueType.None,
            _clueLocation.CurrentClueType
        );
    }

    [Test]
    public void Awake_OnePathConnection_RegistersClueLocation()
    {
        SetField(
            _clueLocation,
            "_pathConnections",
            new List<PathConnection> { _pathConnection }
        );

        InvokeAwake(_clueLocation);

        Assert.AreEqual(1, _pathConnection.ClueLocations.Count);
        Assert.AreSame(
            _clueLocation,
            _pathConnection.ClueLocations[0]
        );
    }

    [Test]
    public void Awake_MultiplePathConnections_RegistersWithAll()
    {
        SetField(
            _clueLocation,
            "_pathConnections",
            new List<PathConnection>
            {
                _pathConnection,
                _secondPathConnection
            }
        );

        InvokeAwake(_clueLocation);

        Assert.AreEqual(1, _pathConnection.ClueLocations.Count);
        Assert.AreEqual(1, _secondPathConnection.ClueLocations.Count);
    }

    private void InvokeAwake(ClueLocation clueLocation)
    {
        MethodInfo awakeMethod = typeof(ClueLocation).GetMethod(
            "Awake",
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        Assert.IsNotNull(awakeMethod, "Awake method was not found.");

        awakeMethod.Invoke(clueLocation, null);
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
