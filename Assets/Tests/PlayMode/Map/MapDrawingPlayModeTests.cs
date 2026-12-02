using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class MapDrawingPlayModeTests
{
    private GameObject _rootObject;
    private GameObject _drawingLayerObject;
    private GameObject _sliderObject;

    private MapDrawing _mapDrawing;
    private RawImage _drawingLayer;
    private Slider _brushSizeSlider;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        _rootObject = new GameObject("MapDrawingTestRoot");
        _rootObject.SetActive(false);

        _drawingLayerObject = new GameObject(
            "DrawingLayer",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(RawImage)
        );

        _drawingLayerObject.transform.SetParent(_rootObject.transform);

        _drawingLayer = _drawingLayerObject.GetComponent<RawImage>();

        _sliderObject = new GameObject(
            "BrushSizeSlider",
            typeof(RectTransform),
            typeof(Slider)
        );

        _sliderObject.transform.SetParent(_rootObject.transform);

        _brushSizeSlider = _sliderObject.GetComponent<Slider>();
        _brushSizeSlider.minValue = 1;
        _brushSizeSlider.maxValue = 30;

        _mapDrawing = _rootObject.AddComponent<MapDrawing>();

        SetPrivateField(_mapDrawing, "_drawingLayer", _drawingLayer);
        SetPrivateField(_mapDrawing, "_brushSizeSlider", _brushSizeSlider);
        SetPrivateField(_mapDrawing, "_textureSize", 16);
        SetPrivateField(_mapDrawing, "_brushSize", 8);

        _rootObject.SetActive(true);

        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (_rootObject != null)
            Object.Destroy(_rootObject);

        yield return null;
    }

    [UnityTest]
    public IEnumerator Awake_CreatesDrawingTexture()
    {
        Texture2D texture = GetDrawingTexture();

        Assert.IsNotNull(texture);
        Assert.AreEqual(16, texture.width);
        Assert.AreEqual(16, texture.height);

        yield return null;
    }

    [UnityTest]
    public IEnumerator Awake_AssignsTextureToDrawingLayer()
    {
        Texture2D texture = GetDrawingTexture();

        Assert.AreSame(texture, _drawingLayer.texture);

        yield return null;
    }

    [UnityTest]
    public IEnumerator Awake_SetsBrushSizeSliderValue()
    {
        Assert.AreEqual(8f, _brushSizeSlider.value);

        yield return null;
    }

    [UnityTest]
    public IEnumerator SetEraseAll_CreatesNewEmptyTexture()
    {
        Texture2D oldTexture = GetDrawingTexture();

        oldTexture.SetPixel(5, 5, Color.red);
        oldTexture.Apply();

        _mapDrawing.SetEraseAll();

        Texture2D newTexture = GetDrawingTexture();

        Assert.IsNotNull(newTexture);
        Assert.AreNotSame(oldTexture, newTexture);
        Assert.AreSame(newTexture, _drawingLayer.texture);
        Assert.AreEqual(0f, newTexture.GetPixel(5, 5).a);

        yield return null;
    }

    private Texture2D GetDrawingTexture()
    {
        return (Texture2D)GetPrivateField(
            _mapDrawing,
            "_drawingTexture"
        );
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
