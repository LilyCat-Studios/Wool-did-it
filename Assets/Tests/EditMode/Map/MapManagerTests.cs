using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class MapManagerTests
{
    private GameObject _managerObject;
    private GameObject _mapPanel;
    private MapManager _mapManager;

    [SetUp]
    public void SetUp()
    {
        _managerObject = new GameObject("MapManager");
        _mapManager = _managerObject.AddComponent<MapManager>();

        _mapPanel = new GameObject("MapPanel");
        _mapPanel.SetActive(false);

        SetPrivateField(_mapManager, "_mapPanel", _mapPanel);
    }

    [TearDown]
    public void TearDown()
    {
        if (_managerObject != null)
            Object.DestroyImmediate(_managerObject);

        if (_mapPanel != null)
            Object.DestroyImmediate(_mapPanel);
    }

    [Test]
    public void ToggleMap_WhenPanelIsClosed_OpensPanel()
    {
        InvokePrivateMethod(_mapManager, "ToggleMap");

        Assert.IsTrue(_mapPanel.activeSelf);
    }

    [Test]
    public void ToggleMap_WhenPanelIsOpen_ClosesPanel()
    {
        _mapPanel.SetActive(true);

        InvokePrivateMethod(_mapManager, "ToggleMap");

        Assert.IsFalse(_mapPanel.activeSelf);
    }

    [Test]
    public void ToggleMap_WhenPanelIsMissing_DoesNotThrowException()
    {
        SetPrivateField(_mapManager, "_mapPanel", null);

        Assert.DoesNotThrow(
            () => InvokePrivateMethod(_mapManager, "ToggleMap")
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

    private void InvokePrivateMethod(object target, string methodName)
    {
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.NonPublic | BindingFlags.Instance
        );

        Assert.IsNotNull(method, $"Method '{methodName}' was not found.");

        method.Invoke(target, null);
    }
}
