using System;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;

public class RotatingImagesTests
{
    private GameObject _votingManagerObject;
    private GameObject _rotatingImagesObject;
    private GameObject _textObject;

    private VotingManager _votingManager;
    private RotatingImages _rotatingImages;
    private TextMeshProUGUI _text;

    private string _saveKey;

    [SetUp]
    public void SetUp()
    {
        _saveKey = "RotatingImagesTest_" + Guid.NewGuid();

        _votingManagerObject = new GameObject("VotingManager");
        _votingManager =
            _votingManagerObject.AddComponent<VotingManager>();

        _rotatingImagesObject = new GameObject("RotatingImages");
        _rotatingImages =
            _rotatingImagesObject.AddComponent<RotatingImages>();

        _textObject = new GameObject("PanelText");
        _text = _textObject.AddComponent<TextMeshProUGUI>();

        SetPrivateField(
            _rotatingImages,
            "_votingManager",
            _votingManager
        );

        CreateWhoPanel();
    }

    [TearDown]
    public void TearDown()
    {
        PlayerPrefs.DeleteKey(_saveKey);

        if (_rotatingImagesObject != null)
            UnityEngine.Object.DestroyImmediate(_rotatingImagesObject);

        if (_votingManagerObject != null)
            UnityEngine.Object.DestroyImmediate(_votingManagerObject);

        if (_textObject != null)
            UnityEngine.Object.DestroyImmediate(_textObject);
    }

    [Test]
    public void RefreshWhoOptions_UpdatesWhoOptions()
    {
        SheepColor[] colors =
        {
            GetFirstColor(),
            GetSecondColor()
        };

        ApplyAvailableColors(colors);

        _rotatingImages.RefreshWhoOptions();

        SheepColor[] whoOptions =
            (SheepColor[])GetPrivateField(
                _rotatingImages,
                "_whoOptions"
            );

        CollectionAssert.AreEqual(colors, whoOptions);
    }

    [Test]
    public void RefreshWhoOptions_UpdatesPanelText()
    {
        SheepColor color = GetFirstColor();

        ApplyAvailableColors(new[] { color });

        _rotatingImages.RefreshWhoOptions();

        Assert.AreEqual(color.ToString(), _text.text);
    }

    [Test]
    public void RefreshWhoOptions_UsesOnlyAvailableColors()
    {
        SheepColor[] colors =
        {
            GetFirstColor()
        };

        ApplyAvailableColors(colors);

        _rotatingImages.RefreshWhoOptions();

        SheepColor[] whoOptions =
            (SheepColor[])GetPrivateField(
                _rotatingImages,
                "_whoOptions"
            );

        Assert.AreEqual(1, whoOptions.Length);
        Assert.AreEqual(colors[0], whoOptions[0]);
    }

    [Test]
    public void OnAvailableColorsReceived_RefreshesWhoOptions()
    {
        SheepColor[] colors =
        {
            GetFirstColor(),
            GetSecondColor()
        };

        // Subscribe to the VotingManager event.
        InvokePrivateMethod(_rotatingImages, "OnEnable");

        // Simulate the colors arriving from the server.
        ApplyAvailableColors(colors);

        SheepColor[] whoOptions =
            (SheepColor[])GetPrivateField(
                _rotatingImages,
                "_whoOptions"
            );

        CollectionAssert.AreEqual(colors, whoOptions);

        Assert.AreEqual(colors[0].ToString(), _text.text);
    }

    [Test]
    public void GetSelection_ReturnsCurrentPanelIndex()
    {
        int result = _rotatingImages.GetSelection(0);

        Assert.AreEqual(0, result);
    }

    [Test]
    public void GetSelection_ReturnsNegativeOneForInvalidPanel()
    {
        Assert.AreEqual(-1, _rotatingImages.GetSelection(-1));
        Assert.AreEqual(-1, _rotatingImages.GetSelection(3));
    }

    // Helpers

    private void ApplyAvailableColors(SheepColor[] colors)
    {
        InvokePrivateMethod(
            _votingManager,
            "ApplyAvailableColors",
            colors
        );
    }

    private void CreateWhoPanel()
    {
        Type panelType = typeof(RotatingImages).GetNestedType(
            "Panel",
            BindingFlags.NonPublic
        );

        Assert.IsNotNull(panelType);

        object panel = Activator.CreateInstance(panelType, true);

        SetPrivateField(panel, "_saveKey", _saveKey);
        SetPrivateField(panel, "_text", _text);
        SetPrivateField(
            panel,
            "_options",
            new[] { "InitialOption" }
        );

        Array panels = Array.CreateInstance(panelType, 3);

        panels.SetValue(panel, 0);

        SetPrivateField(_rotatingImages, "_panels", panels);
    }

    private static SheepColor GetFirstColor()
    {
        return GetEnumValue<SheepColor>(0);
    }

    private static SheepColor GetSecondColor()
    {
        return GetEnumValue<SheepColor>(1);
    }

    private static T GetEnumValue<T>(int index)
    {
        Array values = Enum.GetValues(typeof(T));

        if (values.Length <= index)
            throw new InvalidOperationException(
                $"Not enough values in enum {typeof(T).Name}."
            );

        return (T)values.GetValue(index);
    }

    private static void InvokePrivateMethod(
        object target,
        string methodName,
        params object[] parameters)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        Assert.IsNotNull(method, $"Method {methodName} was not found.");

        method.Invoke(target, parameters);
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
