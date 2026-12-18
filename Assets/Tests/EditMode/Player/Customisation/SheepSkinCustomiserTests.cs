using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class SheepSkinCustomiserTests
{
    private GameObject _gameObject;
    private GameObject _bodyObject;
    private GameObject _woolObject;

    private SheepSkinCustomiser _skinCustomiser;

    private SheepSkinData _firstSkin;
    private SheepSkinData _secondSkin;
    private SheepCustomizationDatabase _database;

    private Material _firstBodyMaterial;
    private Material _firstWoolMaterial;
    private Material _secondBodyMaterial;
    private Material _secondWoolMaterial;

    [SetUp]
    public void SetUp()
    {
        _gameObject = new GameObject("SheepSkinCustomiser");
        _bodyObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        _woolObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);

        _bodyObject.transform.SetParent(_gameObject.transform);
        _woolObject.transform.SetParent(_gameObject.transform);

        _skinCustomiser = _gameObject.AddComponent<SheepSkinCustomiser>();
        _skinCustomiser._remoteSkinIndex.onChanged += _skinCustomiser.SetSkin;

        _firstBodyMaterial = CreateMaterial();
        _firstWoolMaterial = CreateMaterial();
        _secondBodyMaterial = CreateMaterial();
        _secondWoolMaterial = CreateMaterial();

        _firstSkin = CreateSkinData(
            "skin_first",
            _firstBodyMaterial,
            _firstWoolMaterial
        );

        _secondSkin = CreateSkinData(
            "skin_second",
            _secondBodyMaterial,
            _secondWoolMaterial
        );

        _database = ScriptableObject.CreateInstance<SheepCustomizationDatabase>();
        _database.Skins = new[] { _firstSkin, _secondSkin };

        SerializedObject serializedObject =
            new SerializedObject(_skinCustomiser);

        serializedObject.FindProperty("_bodyRenderer").objectReferenceValue =
            _bodyObject.GetComponent<Renderer>();

        serializedObject.FindProperty("_woolRenderer").objectReferenceValue =
            _woolObject.GetComponent<Renderer>();

        serializedObject.FindProperty("_database").objectReferenceValue =
            _database;

        serializedObject.ApplyModifiedProperties();
    }

    [TearDown]
    public void TearDown()
    {
        _skinCustomiser._remoteSkinIndex.onChanged -= _skinCustomiser.SetSkin;
        Object.DestroyImmediate(_gameObject);

        Object.DestroyImmediate(_firstSkin);
        Object.DestroyImmediate(_secondSkin);
        Object.DestroyImmediate(_database);

        Object.DestroyImmediate(_firstBodyMaterial);
        Object.DestroyImmediate(_firstWoolMaterial);
        Object.DestroyImmediate(_secondBodyMaterial);
        Object.DestroyImmediate(_secondWoolMaterial);
    }

    [Test]
    public void NextSkin_ChangesToNextSkin()
    {
        _skinCustomiser.NextSkin();

        Assert.AreEqual("skin_second", _skinCustomiser.CurrentSkinId);
    }

    [Test]
    public void NextSkin_LastSkin_ReturnsToFirstSkin()
    {
        _skinCustomiser.NextSkin();
        _skinCustomiser.NextSkin();

        Assert.AreEqual("skin_first", _skinCustomiser.CurrentSkinId);
    }

    [Test]
    public void PreviousSkin_FirstSkin_ReturnsToLastSkin()
    {
        _skinCustomiser.PreviousSkin();

        Assert.AreEqual("skin_second", _skinCustomiser.CurrentSkinId);
    }

    [Test]
    public void NextSkin_AppliesCorrectMaterials()
    {
        _skinCustomiser.NextSkin();

        Assert.AreSame(
            _secondBodyMaterial,
            _bodyObject.GetComponent<Renderer>().sharedMaterial
        );

        Assert.AreSame(
            _secondWoolMaterial,
            _woolObject.GetComponent<Renderer>().sharedMaterial
        );
    }

    private SheepSkinData CreateSkinData(
        string skinId,
        Material bodyMaterial,
        Material woolMaterial)
    {
        SheepSkinData skinData =
            ScriptableObject.CreateInstance<SheepSkinData>();

        SerializedObject serializedObject =
            new SerializedObject(skinData);

        serializedObject.FindProperty("_skinId").stringValue = skinId;
        serializedObject.FindProperty("_skinName").stringValue = skinId;
        serializedObject.FindProperty("_unlockCost").intValue = 0;

        serializedObject.FindProperty("_bodyMaterial").objectReferenceValue =
            bodyMaterial;

        serializedObject.FindProperty("_woolMaterial").objectReferenceValue =
            woolMaterial;

        serializedObject.ApplyModifiedProperties();

        return skinData;
    }

    private Material CreateMaterial()
    {
        Shader shader = Shader.Find("Standard");

        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Lit");

        Assert.IsNotNull(shader, "Could not find a supported test shader.");

        return new Material(shader);
    }
}
