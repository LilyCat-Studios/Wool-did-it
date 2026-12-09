using UnityEngine;
using UnityEngine.InputSystem;

public class MapManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject _mapPanel;
    [SerializeField] private InputActionReference _openMapAction;

    private void OnEnable()
    {
        if (_openMapAction == null)
            return;

        _openMapAction.action.performed += OnOpenMap;
        _openMapAction.action.Enable();
    }

    private void OnDisable()
    {
        if (_openMapAction == null)
            return;

        _openMapAction.action.performed -= OnOpenMap;
        _openMapAction.action.Disable();
    }

    private void OnOpenMap(InputAction.CallbackContext context)
    {
        ToggleMap();
    }

    private void ToggleMap()
    {
        if (_mapPanel == null)
            return;

        _mapPanel.SetActive(!_mapPanel.activeSelf);
    }
}