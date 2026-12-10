using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class SheepCustomisationUnlocksTests
{
    private GameObject _gameObject;
    private PlayerPoints _playerPoints;
    private SheepCustomisationUnlocks _unlockSystem;

    private SheepSkinData _freeSkin;
    private SheepSkinData _paidSkin;

    private SheepHatData _freeHat;
    private SheepHatData _paidHat;

    private string _playerId;
    private string _savePath;

    [SetUp]
    public void SetUp()
    {
        _playerId = Guid.NewGuid().ToString();
        _savePath = GetSavePath(_playerId);

        _gameObject = new GameObject("UnlocksTest");

        _playerPoints = _gameObject.AddComponent<PlayerPoints>();
        _unlockSystem = _gameObject.AddComponent<SheepCustomisationUnlocks>();

        _freeSkin = CreateSkin("skin_free", 0);
        _paidSkin = CreateSkin("skin_paid", 100);

        _freeHat = CreateHat("hat_free", 0);
        _paidHat = CreateHat("hat_paid", 50);

        SetSerializedArray(
            _unlockSystem,
            "_availableSkins",
            new UnityEngine.Object[] { _freeSkin, _paidSkin }
        );

        SetSerializedArray(
            _unlockSystem,
            "_availableHats",
            new UnityEngine.Object[] { _freeHat, _paidHat }
        );

        _playerPoints.Initialize(_playerId);
        _unlockSystem.Initialize(_playerId);
    }

    [TearDown]
    public void TearDown()
    {
        if (_gameObject != null)
            UnityEngine.Object.DestroyImmediate(_gameObject);

        if (_freeSkin != null)
            UnityEngine.Object.DestroyImmediate(_freeSkin);

        if (_paidSkin != null)
            UnityEngine.Object.DestroyImmediate(_paidSkin);

        if (_freeHat != null)
            UnityEngine.Object.DestroyImmediate(_freeHat);

        if (_paidHat != null)
            UnityEngine.Object.DestroyImmediate(_paidHat);

        if (File.Exists(_savePath))
            File.Delete(_savePath);

        string pointsPath = GetPointsSavePath(_playerId);

        if (File.Exists(pointsPath))
            File.Delete(pointsPath);
    }

    [Test]
    public void Initialize_FreeItems_AutomaticallyUnlocksItems()
    {
        Assert.IsTrue(_unlockSystem.IsUnlocked("skin_free"));
        Assert.IsTrue(_unlockSystem.IsUnlocked("hat_free"));
    }

    [Test]
    public void RequestUnlockSkin_EnoughPoints_UnlocksSkin()
    {
        _playerPoints.TryAddPoints(200);

        _unlockSystem.RequestUnlockSkin("skin_paid");

        Assert.IsTrue(_unlockSystem.IsUnlocked("skin_paid"));
        Assert.AreEqual(100, _playerPoints.CurrentPoints);
    }

    [Test]
    public void RequestUnlockHat_EnoughPoints_UnlocksHat()
    {
        _playerPoints.TryAddPoints(100);

        _unlockSystem.RequestUnlockHat("hat_paid");

        Assert.IsTrue(_unlockSystem.IsUnlocked("hat_paid"));
        Assert.AreEqual(50, _playerPoints.CurrentPoints);
    }

    [Test]
    public void RequestUnlockSkin_InsufficientPoints_DoesNotUnlockSkin()
    {
        _playerPoints.TryAddPoints(50);

        _unlockSystem.RequestUnlockSkin("skin_paid");

        Assert.IsFalse(_unlockSystem.IsUnlocked("skin_paid"));
        Assert.AreEqual(50, _playerPoints.CurrentPoints);
    }

    [Test]
    public void RequestUnlockSkin_AlreadyUnlocked_DoesNotSpendPointsAgain()
    {
        _playerPoints.TryAddPoints(200);

        _unlockSystem.RequestUnlockSkin("skin_paid");

        int pointsAfterFirstPurchase = _playerPoints.CurrentPoints;

        _unlockSystem.RequestUnlockSkin("skin_paid");

        Assert.AreEqual(
            pointsAfterFirstPurchase,
            _playerPoints.CurrentPoints
        );

        Assert.IsTrue(_unlockSystem.IsUnlocked("skin_paid"));
    }

    [Test]
    public void RequestUnlockSkin_UnknownItem_DoesNotSpendPoints()
    {
        _playerPoints.TryAddPoints(200);

        _unlockSystem.RequestUnlockSkin("unknown_skin");

        Assert.AreEqual(200, _playerPoints.CurrentPoints);
        Assert.IsFalse(_unlockSystem.IsUnlocked("unknown_skin"));
    }

    [Test]
    public void Initialize_ExistingSave_LoadsPreviouslyUnlockedItems()
    {
        _playerPoints.TryAddPoints(200);
        _unlockSystem.RequestUnlockSkin("skin_paid");

        _unlockSystem.Initialize("temporary-id");
        _unlockSystem.Initialize(_playerId);

        Assert.IsTrue(_unlockSystem.IsUnlocked("skin_paid"));
    }

    private SheepSkinData CreateSkin(string id, int cost)
    {
        SheepSkinData skin = ScriptableObject.CreateInstance<SheepSkinData>();

        SerializedObject serializedSkin = new SerializedObject(skin);
        serializedSkin.FindProperty("_skinId").stringValue = id;
        serializedSkin.FindProperty("_skinName").stringValue = id;
        serializedSkin.FindProperty("_unlockCost").intValue = cost;
        serializedSkin.ApplyModifiedPropertiesWithoutUndo();

        return skin;
    }

    private SheepHatData CreateHat(string id, int cost)
    {
        SheepHatData hat = ScriptableObject.CreateInstance<SheepHatData>();

        SerializedObject serializedHat = new SerializedObject(hat);
        serializedHat.FindProperty("_hatId").stringValue = id;
        serializedHat.FindProperty("_hatName").stringValue = id;
        serializedHat.FindProperty("_unlockCost").intValue = cost;
        serializedHat.ApplyModifiedPropertiesWithoutUndo();

        return hat;
    }

    private void SetSerializedArray(
        UnityEngine.Object target,
        string propertyName,
        UnityEngine.Object[] values)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property =
            serializedObject.FindProperty(propertyName);

        property.arraySize = values.Length;

        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];

        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private string GetSavePath(string playerId)
    {
        return Path.Combine(
            Application.persistentDataPath,
            "PlayerUnlocks_" + GetSafeId(playerId) + ".json"
        );
    }

    private string GetPointsSavePath(string playerId)
    {
        return Path.Combine(
            Application.persistentDataPath,
            "PlayerPoints_" + GetSafeId(playerId) + ".json"
        );
    }

    private string GetSafeId(string playerId)
    {
        return Convert.ToBase64String(
            Encoding.UTF8.GetBytes(playerId))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}
