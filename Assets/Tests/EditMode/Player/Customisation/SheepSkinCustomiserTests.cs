
using System.Reflection;
using NUnit.Framework;
using PurrNet;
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

        SerializedObject serializedObject =
            new SerializedObject(_skinCustomiser);

        serializedObject.FindProperty("_bodyRenderer").objectReferenceValue =
            _bodyObject.GetComponent<Renderer>();

        serializedObject.FindProperty("_woolRenderer").objectReferenceValue =
            _woolObject.GetComponent<Renderer>();

        SerializedProperty skinsProperty =
            serializedObject.FindProperty("_skins");

        skinsProperty.arraySize = 2;

        skinsProperty.GetArrayElementAtIndex(0).objectReferenceValue =
            _firstSkin;

        skinsProperty.GetArrayElementAtIndex(1).objectReferenceValue =
            _secondSkin;

        serializedObject.ApplyModifiedProperties();

        // Zorg dat de test begint met skin index 0.
        SetPrivateField(
            _skinCustomiser,
            "_currentSkinIndex",
            0
        );

        _skinCustomiser._remoteSkinIndex.value = 0;
        _skinCustomiser.SetSkin(0);
    }

    [TearDown]
    public void TearDown()
    {
        if (_skinCustomiser != null)
            _skinCustomiser._remoteSkinIndex.onChanged -= _skinCustomiser.SetSkin;

        if (_gameObject != null)
            Object.DestroyImmediate(_gameObject);

        if (_firstSkin != null)
            Object.DestroyImmediate(_firstSkin);

        if (_secondSkin != null)
            Object.DestroyImmediate(_secondSkin);

        if (_firstBodyMaterial != null)
            Object.DestroyImmediate(_firstBodyMaterial);

        if (_firstWoolMaterial != null)
            Object.DestroyImmediate(_firstWoolMaterial);

        if (_secondBodyMaterial != null)
            Object.DestroyImmediate(_secondBodyMaterial);

        if (_secondWoolMaterial != null)
            Object.DestroyImmediate(_secondWoolMaterial);
    }

    // Next skin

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

    [Test]
    public void NextSkin_WithEmptySkinArray_DoesNothing()
    {
        SetPrivateField(_skinCustomiser, "_skins", new SheepSkinData[0]);

        _skinCustomiser.NextSkin();

        Assert.AreEqual(0, _skinCustomiser.CurrentSkinIndex);
    }

    [Test]
    public void NextSkin_WithSingleSkin_StaysOnSameSkin()
    {
        SetPrivateField(_skinCustomiser, "_skins", new[] { _firstSkin });

        _skinCustomiser.NextSkin();

        Assert.AreEqual(0, _skinCustomiser.CurrentSkinIndex);
        Assert.AreEqual("skin_first", _skinCustomiser.CurrentSkinId);
    }

    // Previous skin

    [Test]
    public void PreviousSkin_FirstSkin_ReturnsToLastSkin()
    {
        _skinCustomiser.PreviousSkin();

        Assert.AreEqual("skin_second", _skinCustomiser.CurrentSkinId);
    }

    [Test]
    public void PreviousSkin_ChangesToPreviousSkin()
    {
        _skinCustomiser.NextSkin();
        _skinCustomiser.PreviousSkin();

        Assert.AreEqual("skin_first", _skinCustomiser.CurrentSkinId);
    }

    [Test]
    public void PreviousSkin_UpdatesMaterials()
    {
        _skinCustomiser.PreviousSkin();

        Assert.AreSame(
            _secondBodyMaterial,
            _bodyObject.GetComponent<Renderer>().sharedMaterial
        );

        Assert.AreSame(
            _secondWoolMaterial,
            _woolObject.GetComponent<Renderer>().sharedMaterial
        );
    }

    [Test]
    public void PreviousSkin_WithEmptySkinArray_DoesNothing()
    {
        SetPrivateField(_skinCustomiser, "_skins", new SheepSkinData[0]);

        _skinCustomiser.PreviousSkin();

        Assert.AreEqual(0, _skinCustomiser.CurrentSkinIndex);
    }

    [Test]
    public void PreviousSkin_WithSingleSkin_StaysOnSameSkin()
    {
        SetPrivateField(_skinCustomiser, "_skins", new[] { _firstSkin });

        _skinCustomiser.PreviousSkin();

        Assert.AreEqual(0, _skinCustomiser.CurrentSkinIndex);
        Assert.AreEqual("skin_first", _skinCustomiser.CurrentSkinId);
    }

    // Current skin data

    [Test]
    public void CurrentSkinData_ReturnsFirstSkinByDefault()
    {
        Assert.AreSame(_firstSkin, _skinCustomiser.CurrentSkinData);
    }

    [Test]
    public void CurrentSkinData_ReturnsSecondSkinAfterNextSkin()
    {
        _skinCustomiser.NextSkin();

        Assert.AreSame(_secondSkin, _skinCustomiser.CurrentSkinData);
    }

    [Test]
    public void CurrentSkinData_ReturnsNullForInvalidIndex()
    {
        _skinCustomiser._remoteSkinIndex.value = 5;

        Assert.IsNull(_skinCustomiser.CurrentSkinData);
    }

    [Test]
    public void CurrentSkinData_ReturnsNullForNegativeIndex()
    {
        _skinCustomiser._remoteSkinIndex.value = -1;

        Assert.IsNull(_skinCustomiser.CurrentSkinData);
    }

    [Test]
    public void CurrentSkinId_ReturnsCorrectSkinId()
    {
        Assert.AreEqual("skin_first", _skinCustomiser.CurrentSkinId);

        _skinCustomiser.NextSkin();

        Assert.AreEqual("skin_second", _skinCustomiser.CurrentSkinId);
    }

    // Set skin

    [Test]
    public void SetSkin_AppliesFirstSkinMaterials()
    {
        _skinCustomiser.SetSkin(0);

        Assert.AreSame(
            _firstBodyMaterial,
            _bodyObject.GetComponent<Renderer>().sharedMaterial
        );

        Assert.AreSame(
            _firstWoolMaterial,
            _woolObject.GetComponent<Renderer>().sharedMaterial
        );
    }

    [Test]
    public void SetSkin_AppliesSecondSkinMaterials()
    {
        _skinCustomiser.SetSkin(1);

        Assert.AreSame(
            _secondBodyMaterial,
            _bodyObject.GetComponent<Renderer>().sharedMaterial
        );

        Assert.AreSame(
            _secondWoolMaterial,
            _woolObject.GetComponent<Renderer>().sharedMaterial
        );
    }

    [Test]
    public void SetSkin_WithNullSkin_DoesNotChangeMaterials()
    {
        Material originalBodyMaterial =
            _bodyObject.GetComponent<Renderer>().sharedMaterial;

        Material originalWoolMaterial =
            _woolObject.GetComponent<Renderer>().sharedMaterial;

        SetPrivateField(
            _skinCustomiser,
            "_skins",
            new SheepSkinData[] { null }
        );

        _skinCustomiser.SetSkin(0);

        Assert.AreSame(
            originalBodyMaterial,
            _bodyObject.GetComponent<Renderer>().sharedMaterial
        );

        Assert.AreSame(
            originalWoolMaterial,
            _woolObject.GetComponent<Renderer>().sharedMaterial
        );
    }

    [Test]
    public void SetSkin_WithEmptySkinArray_DoesNotChangeMaterials()
    {
        Material originalBodyMaterial =
            _bodyObject.GetComponent<Renderer>().sharedMaterial;

        Material originalWoolMaterial =
            _woolObject.GetComponent<Renderer>().sharedMaterial;

        SetPrivateField(_skinCustomiser, "_skins", new SheepSkinData[0]);

        _skinCustomiser.SetSkin(0);

        Assert.AreSame(
            originalBodyMaterial,
            _bodyObject.GetComponent<Renderer>().sharedMaterial
        );

        Assert.AreSame(
            originalWoolMaterial,
            _woolObject.GetComponent<Renderer>().sharedMaterial
        );
    }

    [Test]
    public void SetSkin_WithNullBodyRenderer_DoesNotThrow()
    {
        SetPrivateField(_skinCustomiser, "_bodyRenderer", null);

        Assert.DoesNotThrow(() => _skinCustomiser.SetSkin(0));
    }

    [Test]
    public void SetSkin_WithNullWoolRenderer_DoesNotThrow()
    {
        SetPrivateField(_skinCustomiser, "_woolRenderer", null);

        Assert.DoesNotThrow(() => _skinCustomiser.SetSkin(0));
    }

    // Helpers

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
