using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class MapColorSelectorPlayModeTests
{
    private GameObject _selectorRoot;
    private GameObject _drawingRoot;
    private GameObject _buttonPrefabObject;

    private Transform _colorButtonContainer;
    private MapColorSelector _mapColorSelector;
    private MapDrawing _mapDrawing;

    private List<Color> _testColors;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        _drawingRoot = new GameObject("MapDrawingRoot");
        _drawingRoot.SetActive(false);

        GameObject drawingLayerObject = new GameObject(
            "DrawingLayer",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(RawImage)
        );

        drawingLayerObject.transform.SetParent(_drawingRoot.transform);

        RawImage drawingLayer = drawingLayerObject.GetComponent<RawImage>();

        _mapDrawing = _drawingRoot.AddComponent<MapDrawing>();

        SetPrivateField(_mapDrawing, "_drawingLayer", drawingLayer);
        SetPrivateField(_mapDrawing, "_textureSize", 16);

        _drawingRoot.SetActive(true);

        _buttonPrefabObject = CreateButton("ColorButtonPrefab");

        _selectorRoot = new GameObject("MapColorSelectorRoot");
        _selectorRoot.SetActive(false);

        GameObject containerObject = new GameObject(
            "ColorButtonContainer",
            typeof(RectTransform)
        );

        containerObject.transform.SetParent(_selectorRoot.transform);
        _colorButtonContainer = containerObject.transform;

        _mapColorSelector = _selectorRoot.AddComponent<MapColorSelector>();

        _testColors = new List<Color>
        {
            Color.red,
            Color.blue,
            Color.green
        };

        SetPrivateField(_mapColorSelector, "_mapDrawing", _mapDrawing);
        SetPrivateField(
            _mapColorSelector,
            "_colorButtonPrefab",
            _buttonPrefabObject.GetComponent<Button>()
        );
        SetPrivateField(
            _mapColorSelector,
            "_colorButtonContainer",
            _colorButtonContainer
        );
        SetPrivateField(_mapColorSelector, "_sheepColors", _testColors);

        _selectorRoot.SetActive(true);

        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (_selectorRoot != null)
            Object.Destroy(_selectorRoot);

        if (_drawingRoot != null)
            Object.Destroy(_drawingRoot);

        if (_buttonPrefabObject != null)
            Object.Destroy(_buttonPrefabObject);

        yield return null;
    }

    [UnityTest]
    public IEnumerator Awake_GeneratesOneButtonForEachColor()
    {
        Assert.AreEqual(_testColors.Count, _colorButtonContainer.childCount);

        yield return null;
    }

    [UnityTest]
    public IEnumerator Awake_AssignsCorrectColorToEachButton()
    {
        for (int i = 0; i < _testColors.Count; i++)
        {
            Button button = _colorButtonContainer.GetChild(i).GetComponent<Button>();

            Assert.IsNotNull(button);
            Assert.AreEqual(_testColors[i], button.image.color);
        }

        yield return null;
    }

    [UnityTest]
    public IEnumerator Awake_SelectsFirstColorButton()
    {
        Button firstButton = _colorButtonContainer
            .GetChild(0)
            .GetComponent<Button>();

        Assert.IsNotNull(firstButton.GetComponent<Outline>());

        yield return null;
    }

    [UnityTest]
    public IEnumerator ClickingColorButton_ChangesMapDrawingColor()
    {
        Button secondButton = _colorButtonContainer
            .GetChild(1)
            .GetComponent<Button>();

        secondButton.onClick.Invoke();

        Color drawingColor = (Color)GetPrivateField(
            _mapDrawing,
            "_drawColor"
        );

        Assert.AreEqual(Color.blue, drawingColor);

        yield return null;
    }

    private GameObject CreateButton(string objectName)
    {
        GameObject buttonObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button)
        );

        Image image = buttonObject.GetComponent<Image>();
        Button button = buttonObject.GetComponent<Button>();

        button.targetGraphic = image;

        return buttonObject;
    }

    private void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.NonPublic | BindingFlags.Instance
        );

        Assert.IsNotNull(field, $"Field '{fieldName}' was not found.");

        field.SetValue(target, value);
    }

    private object GetPrivateField(object target, string fieldName)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.NonPublic | BindingFlags.Instance
        );

        Assert.IsNotNull(field, $"Field '{fieldName}' was not found.");

        return field.GetValue(target);
    }
}
