using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class MapColorSelectorTests
{
    private GameObject _selectorObject;
    private GameObject _drawingObject;
    private GameObject _firstButtonObject;
    private GameObject _secondButtonObject;
    private GameObject _eraserButtonObject;

    private MapColorSelector _mapColorSelector;
    private MapDrawing _mapDrawing;

    private Button _firstButton;
    private Button _secondButton;
    private Button _eraserButton;

    [SetUp]
    public void SetUp()
    {
        _drawingObject = new GameObject("MapDrawing");
        _mapDrawing = _drawingObject.AddComponent<MapDrawing>();

        _selectorObject = new GameObject("MapColorSelector");
        _mapColorSelector = _selectorObject.AddComponent<MapColorSelector>();

        _firstButton = CreateButton("FirstColorButton", out _firstButtonObject);
        _secondButton = CreateButton("SecondColorButton", out _secondButtonObject);
        _eraserButton = CreateButton("EraserButton", out _eraserButtonObject);

        SetPrivateField(_mapColorSelector, "_mapDrawing", _mapDrawing);
        SetPrivateField(_mapColorSelector, "_eraserButton", _eraserButton);
    }

    [TearDown]
    public void TearDown()
    {
        if (_selectorObject != null)
            Object.DestroyImmediate(_selectorObject);

        if (_drawingObject != null)
            Object.DestroyImmediate(_drawingObject);

        if (_firstButtonObject != null)
            Object.DestroyImmediate(_firstButtonObject);

        if (_secondButtonObject != null)
            Object.DestroyImmediate(_secondButtonObject);

        if (_eraserButtonObject != null)
            Object.DestroyImmediate(_eraserButtonObject);
    }

    [Test]
    public void SelectButton_AddsOutlineToSelectedButton()
    {
        _mapColorSelector.SelectButton(_firstButton);

        Assert.IsNotNull(_firstButton.GetComponent<Outline>());
    }

    [Test]
    public void SelectButton_WhenAnotherButtonWasSelected_RemovesOldOutline()
    {
        _mapColorSelector.SelectButton(_firstButton);

        _mapColorSelector.SelectButton(_secondButton);

        Assert.IsNull(_firstButton.GetComponent<Outline>());
        Assert.IsNotNull(_secondButton.GetComponent<Outline>());
    }

    [Test]
    public void SelectEraser_SelectsEraserButton()
    {
        _mapColorSelector.SelectEraser();

        Assert.IsNotNull(_eraserButton.GetComponent<Outline>());
    }

    [Test]
    public void SelectEraser_SetsMapDrawingColorToClear()
    {
        _mapDrawing.SetDrawColor(Color.red);

        _mapColorSelector.SelectEraser();

        Assert.AreEqual(
            Color.clear,
            GetPrivateField(_mapDrawing, "_drawColor")
        );
    }

    [Test]
    public void SelectColor_SelectsButtonAndSetsDrawingColor()
    {
        Color expectedColor = Color.blue;

        InvokePrivateMethod(
            _mapColorSelector,
            "SelectColor",
            _firstButton,
            expectedColor
        );

        Assert.IsNotNull(_firstButton.GetComponent<Outline>());

        Assert.AreEqual(
            expectedColor,
            GetPrivateField(_mapDrawing, "_drawColor")
        );
    }

    private Button CreateButton(string objectName, out GameObject buttonObject)
    {
        buttonObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button)
        );

        Image image = buttonObject.GetComponent<Image>();
        Button button = buttonObject.GetComponent<Button>();

        button.targetGraphic = image;

        return button;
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

    private void InvokePrivateMethod(
        object target,
        string methodName,
        params object[] parameters)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.NonPublic | BindingFlags.Instance
        );

        Assert.IsNotNull(method, $"Method '{methodName}' was not found.");

        method.Invoke(target, parameters);
    }
}
