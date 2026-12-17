using PurrNet;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public class SheepNotebook : NetworkBehaviour {
    [Header("Visuals")]
    [SerializeField] private GameObject _notebookPrefab;
    [SerializeField] private Transform _notebookParent;
    
    [Header("UI settings")]
    [SerializeField] private GameObject _notebookUIPrefab;
    [SerializeField] private Camera _playerCam;

    private CinemachineInputAxisController _cameraInput;
    private UniversalAdditionalCameraData _playerCamData;
    private GameObject _notebookInstance;
    private GameObject _notebookUIInstance;
    private SyncVar<bool> _notebookOpen = new(false, ownerAuth:true);
    
    public void ToggleNotebook() => OnOpenNotebook();
    
    protected override void OnSpawned(bool asServer) {
        base.OnSpawned(asServer);
        
        _notebookOpen.onChanged -= UpdateRemoteVisualNotebookState;
        _notebookOpen.onChanged += UpdateRemoteVisualNotebookState;

        if(!_notebookInstance && !isOwner) {
            _notebookInstance = Instantiate(_notebookPrefab, _notebookParent);
            _notebookInstance.SetActive(false);
        }
        if(!_notebookUIInstance && isOwner) {
            _notebookUIInstance = Instantiate(_notebookUIPrefab);
            _notebookUIInstance.transform.position = new Vector3(0, -10000, 0); //move notebook out of view
            _notebookUIInstance.SetActive(false);
            _notebookUIInstance.GetComponent<NotebookManager>().Initialize();
            _cameraInput = FindAnyObjectByType<CinemachineInputAxisController>();
            if(!_playerCam) {
                // _playerCam = transform.gameObject.GetComponentInChildren<Camera>();
                _playerCam = FindAnyObjectByType<Camera>();
            }
            _playerCamData = _playerCam.GetUniversalAdditionalCameraData();
            _playerCamData.cameraStack.Add(_notebookUIInstance.GetComponentInChildren<Camera>());
        }
    }

    private void OnOpenNotebook() {
        _notebookOpen.value = !_notebookOpen.value;
        if(_notebookOpen.value) {
            Cursor.lockState = CursorLockMode.None;
        } else {
            Cursor.lockState = CursorLockMode.Locked;
        }

        _cameraInput.enabled = !_notebookOpen.value;

        Cursor.visible = _notebookOpen.value;
        _notebookUIInstance.SetActive(_notebookOpen.value);
    }
    
    private void UpdateRemoteVisualNotebookState(bool newState) {
        if(!_notebookOpen.isOwner) {
            _notebookInstance.SetActive(newState);
        }
    }
}
