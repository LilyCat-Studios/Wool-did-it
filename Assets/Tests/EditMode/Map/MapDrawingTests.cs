using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class MapDrawingTests
{
    private GameObject _drawingObject;
    private RawImage _drawingLayer;
    private MapDrawing _mapDrawing;
    private Texture2D _drawingTexture;


    [SetUp]
    public void SetUp()
    {
        _drawingObject = new GameObject("DrawingLayer");
        _drawingLayer = _drawingObject.AddComponent<RawImage>();
        _mapDrawing = _drawingObject.AddComponent<MapDrawing>();

        SetPrivateField(_mapDrawing, "_drawingLayer", _drawingLayer);

        SetPrivateField(_mapDrawing, "_textureSize", 16);
        SetPrivateField(_mapDrawing, "_brushSize", 3);

        InvokePrivateMethod(_mapDrawing, "CreateDrawingTexture");

        _drawingTexture = (Texture2D)GetPrivateField(
            _mapDrawing,
            "_drawingTexture"
        );

        Assert.IsNotNull(_drawingTexture, "Drawing texture was not created!");
    }


    [TearDown]
    public void TearDown()
    {
        if (_mapDrawing != null)
            SetPrivateField(_mapDrawing, "_drawingTexture", null);

        if (_drawingTexture != null)
            Object.DestroyImmediate(_drawingTexture);

        if (_drawingObject != null)
            Object.DestroyImmediate(_drawingObject);
    }

    [Test]
    public void SetDrawColor_ChangesDrawingColor()
    {
        Color expectedColor = Color.blue;

        _mapDrawing.SetDrawColor(expectedColor);

        Assert.AreEqual(
            expectedColor,
            GetPrivateField(_mapDrawing, "_drawColor")
        );
    }

    [Test]
    public void SetEraser_SetsDrawingColorToClear()
    {
        _mapDrawing.SetDrawColor(Color.red);

        _mapDrawing.SetEraser();

        Assert.AreEqual(
            Color.clear,
            GetPrivateField(_mapDrawing, "_drawColor")
        );
    }

    [Test]
    public void SetBrushSize_WithValidValue_ChangesBrushSize()
    {
        _mapDrawing.SetBrushSize(10f);

        Assert.AreEqual(10, GetPrivateField(_mapDrawing, "_brushSize"));
    }

    [Test]
    public void SetBrushSize_BelowMinimum_UsesMinimumSize()
    {
        _mapDrawing.SetBrushSize(0f);

        Assert.AreEqual(1, GetPrivateField(_mapDrawing, "_brushSize"));
    }

    [Test]
    public void SetBrushSize_AboveMaximum_UsesMaximumSize()
    {
        _mapDrawing.SetBrushSize(100f);

        Assert.AreEqual(30, GetPrivateField(_mapDrawing, "_brushSize"));
    }

    [Test]
    public void SetBrushSize_WithDecimalValue_RoundsToNearestInteger()
    {
        _mapDrawing.SetBrushSize(5.7f);

        Assert.AreEqual(6, GetPrivateField(_mapDrawing, "_brushSize"));
    }

    [Test]
    public void DrawBrush_DrawsPixelsAtPosition()
    {
        SetPrivateField(_mapDrawing, "_drawColor", Color.red);

        InvokePrivateMethod(
            _mapDrawing,
            "DrawBrush",
            new Vector2(8, 8)
        );

        _drawingTexture.Apply();

        Assert.AreEqual(Color.red, _drawingTexture.GetPixel(8, 8));
    }

    [Test]
    public void DrawBrush_DoesNotDrawOutsideTexture()
    {
        SetPrivateField(_mapDrawing, "_drawColor", Color.red);

        Assert.DoesNotThrow(
            () => InvokePrivateMethod(
                _mapDrawing,
                "DrawBrush",
                new Vector2(0, 0)
            )
        );

        _drawingTexture.Apply();

        Assert.AreEqual(Color.red, _drawingTexture.GetPixel(0, 0));
    }

    [Test]
    public void DrawLine_DrawsPixelsBetweenStartAndEnd()
    {
        SetPrivateField(_mapDrawing, "_brushSize", 1);
        SetPrivateField(_mapDrawing, "_drawColor", Color.green);

        InvokePrivateMethod(
            _mapDrawing,
            "DrawLine",
            new Vector2(2, 5),
            new Vector2(10, 5)
        );

        _drawingTexture.Apply();

        Assert.AreEqual(Color.green, _drawingTexture.GetPixel(2, 5));
        Assert.AreEqual(Color.green, _drawingTexture.GetPixel(6, 5));
        Assert.AreEqual(Color.green, _drawingTexture.GetPixel(10, 5));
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
