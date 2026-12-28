using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class SheepHatCustomiserTests
{
    private GameObject _gameObject;
    private GameObject _hatHolder;
    private GameObject _firstHatPrefab;
    private GameObject _secondHatPrefab;

    private SheepHatCustomiser _hatCustomiser;

    private SheepHatData _firstHat;
    private SheepHatData _secondHat;
    private SheepCustomizationDatabase _database;

    [SetUp]
    public void SetUp()
    {
        _gameObject = new GameObject("SheepHatCustomiser");
        _hatHolder = new GameObject("HatHolder");

        _hatHolder.transform.SetParent(_gameObject.transform);

        _hatCustomiser = _gameObject.AddComponent<SheepHatCustomiser>();

        _firstHatPrefab = new GameObject("FirstHatPrefab");
        _secondHatPrefab = new GameObject("SecondHatPrefab");

        _firstHat = CreateHatData("hat_first", _firstHatPrefab);
        _secondHat = CreateHatData("hat_second", _secondHatPrefab);

        _database = ScriptableObject.CreateInstance<SheepCustomizationDatabase>();
        _database.Hats = new[] { _firstHat, _secondHat };

        SerializedObject serializedObject =
            new(_hatCustomiser);

        serializedObject.FindProperty("_hatHolder").objectReferenceValue =
            _hatHolder.transform;
        serializedObject.FindProperty("_database").objectReferenceValue =
            _database;

        _hatCustomiser.GetComponent<SheepHatCustomiser>()._remoteHatIndex.onChanged -= _hatCustomiser.SetHat;
        _hatCustomiser.GetComponent<SheepHatCustomiser>()._remoteHatIndex.onChanged += _hatCustomiser.SetHat;
        
        serializedObject.ApplyModifiedProperties();
        
    }

    [TearDown]
    public void TearDown()
    {
        _hatCustomiser.GetComponent<SheepHatCustomiser>()._remoteHatIndex.onChanged -= _hatCustomiser.SetHat;

        Object.DestroyImmediate(_gameObject);
        Object.DestroyImmediate(_firstHatPrefab);
        Object.DestroyImmediate(_secondHatPrefab);

        Object.DestroyImmediate(_firstHat);
        Object.DestroyImmediate(_secondHat);
        Object.DestroyImmediate(_database);
    }

    [Test]
    public void NextHat_ChangesToNextHat()
    {
        _hatCustomiser.NextHat();

        Assert.AreEqual("hat_second", _hatCustomiser.CurrentHatId);
    }

    [Test]
    public void NextHat_LastHat_ReturnsToFirstHat()
    {
        _hatCustomiser.NextHat();
        _hatCustomiser.NextHat();

        Assert.AreEqual("hat_first", _hatCustomiser.CurrentHatId);
    }

    [Test]
    public void PreviousHat_FirstHat_ReturnsToLastHat()
    {
        _hatCustomiser.PreviousHat();

        Assert.AreEqual("hat_second", _hatCustomiser.CurrentHatId);
    }

    [Test]
    public void NextHat_InstantiatesSelectedHatPrefab()
    {
        _hatCustomiser.NextHat();

        Assert.AreEqual(1, _hatHolder.transform.childCount);
        Assert.AreEqual(
            "SecondHatPrefab(Clone)",
            _hatHolder.transform.GetChild(0).name
        );
    }

    private SheepHatData CreateHatData(
        string hatId,
        GameObject hatPrefab)
    {
        SheepHatData hatData =
            ScriptableObject.CreateInstance<SheepHatData>();

        SerializedObject serializedObject =
            new SerializedObject(hatData);

        serializedObject.FindProperty("_hatId").stringValue = hatId;
        serializedObject.FindProperty("_hatName").stringValue = hatId;
        serializedObject.FindProperty("_unlockCost").intValue = 0;
        serializedObject.FindProperty("_hatPrefab").objectReferenceValue =
            hatPrefab;

        serializedObject.ApplyModifiedProperties();

        return hatData;
    }
}
