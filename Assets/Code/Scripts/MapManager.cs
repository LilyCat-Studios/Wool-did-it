using UnityEngine;
using UnityEngine.InputSystem;

public class MapManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject _mapPanel;
    [SerializeField] private InputActionReference _openMapAction;

    private void OnEnable()
    {
        _openMapAction.action.performed += OnOpenMap;
        _openMapAction.action.Enable();
    }

    private void OnDisable()
    {
        _openMapAction.action.performed -= OnOpenMap;
        _openMapAction.action.Disable();
    }

    private void OnOpenMap(InputAction.CallbackContext context)
    {
        ToggleMap();
    }

    private void ToggleMap()
    {
        _mapPanel.SetActive(!_mapPanel.activeSelf);
    }
}