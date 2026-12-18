using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class SheepCustomisationPlayModeTests
{
    private GameObject _rootObject;
    private readonly List<Object> _testAssets = new();
    
    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (_rootObject != null)
            Object.Destroy(_rootObject);

        foreach (Object testAsset in _testAssets)
        {
            if (testAsset != null)
                Object.Destroy(testAsset);
        }

        _testAssets.Clear();

        yield return null;
    }

    [UnityTest]
    public IEnumerator HatCustomiser_NextHat_ReplacesPreviousHat()
    {
        CreateRootObject();

        Transform hatHolder = CreateChild("HatHolder").transform;

        GameObject firstHatPrefab = CreateChild("FirstHatPrefab");
        GameObject secondHatPrefab = CreateChild("SecondHatPrefab");

        SheepHatData firstHat = CreateHatData(
            "hat_first",
            firstHatPrefab
        );

        SheepHatData secondHat = CreateHatData(
            "hat_second",
            secondHatPrefab
        );

        SheepCustomizationDatabase database =
            ScriptableObject.CreateInstance<SheepCustomizationDatabase>();
        _testAssets.Add(database);
        database.Hats = new[] { firstHat, secondHat };

        SheepHatCustomiser hatCustomiser =
            _rootObject.AddComponent<SheepHatCustomiser>();
        hatCustomiser._remoteHatIndex.onChanged += hatCustomiser.SetHat;

        SetField(hatCustomiser, "_hatHolder", hatHolder);
        SetField(hatCustomiser, "_database", database);

        yield return null;

        Assert.AreEqual("hat_first", hatCustomiser.CurrentHatId);
        Assert.AreEqual(1, hatHolder.childCount);

        hatCustomiser.NextHat();

        Assert.AreEqual("hat_second", hatCustomiser.CurrentHatId);

        yield return null;

        Assert.AreEqual(1, hatHolder.childCount);

        Assert.AreEqual(
            "SecondHatPrefab(Clone)",
            hatHolder.GetChild(0).name
        );
        hatCustomiser._remoteHatIndex.onChanged -= hatCustomiser.SetHat;
    }

    [UnityTest]
    public IEnumerator SkinCustomiser_NextSkin_AppliesNewMaterials()
    {
        CreateRootObject();

        GameObject bodyObject = CreateChild("Body");
        GameObject woolObject = CreateChild("Wool");

        Renderer bodyRenderer =
            bodyObject.AddComponent<MeshRenderer>();

        bodyObject.AddComponent<MeshFilter>().sharedMesh =
            CreateTestMesh();

        Renderer woolRenderer =
            woolObject.AddComponent<MeshRenderer>();

        woolObject.AddComponent<MeshFilter>().sharedMesh =
            CreateTestMesh();

        Material firstBodyMaterial = CreateTestMaterial();
        Material firstWoolMaterial = CreateTestMaterial();

        Material secondBodyMaterial = CreateTestMaterial();
        Material secondWoolMaterial = CreateTestMaterial();

        SheepSkinData firstSkin = CreateSkinData(
            "skin_first",
            firstBodyMaterial,
            firstWoolMaterial
        );

        SheepSkinData secondSkin = CreateSkinData(
            "skin_second",
            secondBodyMaterial,
            secondWoolMaterial
        );

        SheepCustomizationDatabase database =
            ScriptableObject.CreateInstance<SheepCustomizationDatabase>();
        _testAssets.Add(database);
        database.Skins = new[] { firstSkin, secondSkin };

        SheepSkinCustomiser skinCustomiser =
            _rootObject.AddComponent<SheepSkinCustomiser>();
        skinCustomiser._remoteSkinIndex.onChanged += skinCustomiser.SetSkin;

        SetField(skinCustomiser, "_bodyRenderer", bodyRenderer);
        SetField(skinCustomiser, "_woolRenderer", woolRenderer);

        SetField(skinCustomiser, "_database", database);

        yield return null;

        Assert.AreEqual("skin_first", skinCustomiser.CurrentSkinId);

        Assert.AreSame(
            firstBodyMaterial,
            bodyRenderer.sharedMaterial
        );

        Assert.AreSame(
            firstWoolMaterial,
            woolRenderer.sharedMaterial
        );

        skinCustomiser.NextSkin();

        yield return null;

        Assert.AreEqual("skin_second", skinCustomiser.CurrentSkinId);

        Assert.AreSame(
            secondBodyMaterial,
            bodyRenderer.sharedMaterial
        );

        Assert.AreSame(
            secondWoolMaterial,
            woolRenderer.sharedMaterial
        );
        skinCustomiser._remoteSkinIndex.onChanged -= skinCustomiser.SetSkin;
    }

    private void CreateRootObject()
    {
        _rootObject = new GameObject("TestSheep");
    }

    private GameObject CreateChild(string objectName)
    {
        GameObject child = new GameObject(objectName);
        child.transform.SetParent(_rootObject.transform);

        return child;
    }

    private SheepHatData CreateHatData(
        string hatId,
        GameObject hatPrefab)
    {
        SheepHatData hatData =
            ScriptableObject.CreateInstance<SheepHatData>();
        
        _testAssets.Add(hatData);

        SetField(hatData, "_hatId", hatId);
        SetField(hatData, "_hatName", hatId);
        SetField(hatData, "_unlockCost", 0);
        SetField(hatData, "_hatPrefab", hatPrefab);

        return hatData;
    }

    private SheepSkinData CreateSkinData(
        string skinId,
        Material bodyMaterial,
        Material woolMaterial)
    {
        SheepSkinData skinData =
            ScriptableObject.CreateInstance<SheepSkinData>();

        _testAssets.Add(skinData);

        SetField(skinData, "_skinId", skinId);
        SetField(skinData, "_skinName", skinId);
        SetField(skinData, "_unlockCost", 0);
        SetField(skinData, "_bodyMaterial", bodyMaterial);
        SetField(skinData, "_woolMaterial", woolMaterial);

        return skinData;
    }

    private Material CreateTestMaterial()
    {
        Shader shader = Shader.Find("Standard");

        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        Assert.IsNotNull(shader, "No supported test shader found.");

        Material material = new Material(shader);
        _testAssets.Add(material);

        return material;
    }

    private Mesh CreateTestMesh()
    {
        Mesh mesh = new Mesh();
        _testAssets.Add(mesh);

        return mesh;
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

        Assert.IsNotNull(
            field,
            $"Could not find private field: {fieldName}"
        );

        field.SetValue(target, value);
    }
}
