using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using PurrNet;

public class GuessboardInteraction : MonoBehaviour
{
    [Header("Cameras")]
    [SerializeField] private CinemachineCamera _guessboardCamera;

    [Header("Camera Transition")]
    [SerializeField] private float _blendDuration = 1.5f;

    [Header("Player model")] 
    [SerializeField] private GameObject _sheepModel;
    
    [Header("Input")]
    [SerializeField] private string _playerActionMap = "Player";
    [SerializeField] private string _uiActionMap = "UI";
    
    private CinemachineCamera _playerCamera;
    private SheepMovement _sheepMovement;
    private PlayerInput _playerInput;
    private bool _isAtGuessboard;

    private void Start()
    {
        if (_guessboardCamera != null)
            _guessboardCamera.Priority = 0;

        CinemachineBrain brain =
            Camera.main != null
                ? Camera.main.GetComponent<CinemachineBrain>()
                : null;
        
        if (brain != null)
        {
            brain.DefaultBlend =
                new CinemachineBlendDefinition(
                    CinemachineBlendDefinition.Styles.EaseInOut,
                    _blendDuration
                );
        }
    }
    public void ExitGuessboard()
    {
        if (!_isAtGuessboard)
            return;

        _isAtGuessboard = false;
        
        _guessboardCamera.Priority = 0;
        _playerCamera.Priority = 10;
        
        if (_sheepModel != null)
            _sheepModel.SetActive(true);
        
        _sheepMovement.enabled = true;
        
        _playerInput.SwitchCurrentActionMap(_playerActionMap);
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || _isAtGuessboard)
            return;
        
        SheepMovement sheepMovement =
            other.GetComponentInParent<SheepMovement>();
        
        if (!sheepMovement.isOwner)
            return;

        _sheepMovement = sheepMovement;
        Transform sheepTransform = _sheepMovement.transform.root;
        
        _playerCamera = 
            sheepTransform.GetComponentInChildren<CinemachineCamera>(true);

        if (_playerCamera == null)
        {
            Debug.Log("Player camera not found");
            return;
        }
        
        _playerInput =
            sheepTransform.GetComponentInChildren<PlayerInput>(true);

        if (_playerInput == null)
        {
            Debug.Log("Player input not found");
            return;
        }

        _isAtGuessboard = true;
        
        _playerCamera.Priority = 0;
        _guessboardCamera.Priority = 10;
        
        _sheepMovement.enabled = false;
        
        _playerInput.SwitchCurrentActionMap(_uiActionMap);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        
        if (_sheepModel != null)
            _sheepModel.SetActive(false);
        
        
    }
}