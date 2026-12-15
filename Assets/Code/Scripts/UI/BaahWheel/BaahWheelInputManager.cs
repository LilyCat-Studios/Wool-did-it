using System.Collections.Generic;
using PurrNet;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class BaahWheelInputManager : NetworkBehaviour
{
    [Header("Input actions")]
    [SerializeField] private string _openActionName = "SelectorWheel";
    [SerializeField] private string _selectActionName = "WheelSelect";
    [SerializeField] private string _scrollActionName = "WheelScroll";
    [SerializeField] private string _pointerActionName = "Look";
    [SerializeField] private string _undoActionName = "WheelUndo";
    [SerializeField] private string[] _blockedActionNames = { "Hold" };

    private readonly List<InputAction> _disabledActions = new List<InputAction>();

    private PlayerInput _playerInput;
    private PlayerMessage _playerMessage;
    private BaahWheelController _controller;
    private CinemachineInputAxisController _cameraInput;

    private InputAction _openAction;
    private InputAction _selectAction;
    private InputAction _scrollAction;
    private InputAction _pointerAction;
    private InputAction _undoAction;

    private bool _initialised;

    internal BaahWheelController Controller => _controller;

    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();
        _playerMessage = GetComponent<PlayerMessage>();
    }

    protected override void OnSpawned(bool asServer)
    {
        base.OnSpawned(asServer);

        // Only initialise if this is the owner and not already initialised
        if (!isOwner || _initialised)
        {
            return;
        }

        // The controller lives on the canvas of the BaahWheel
        _controller = FindAnyObjectByType<BaahWheelController>();    
        if (_controller == null)
        {
            return;
        }

        _cameraInput = FindAnyObjectByType<CinemachineInputAxisController>();

        InputActionAsset actions = _playerInput.actions;
        _openAction = actions.FindAction(_openActionName, true);
        _selectAction = actions.FindAction(_selectActionName, true);
        _scrollAction = actions.FindAction(_scrollActionName, true);
        _pointerAction = actions.FindAction(_pointerActionName, true);
        _undoAction = actions.FindAction(_undoActionName, true);

        _openAction.started += OnOpenStarted;
        _openAction.canceled += OnOpenCanceled;
        _selectAction.performed += OnSelectPerformed;
        _scrollAction.performed += OnScrollPerformed;
        _undoAction.performed += OnUndoPerformed;

        _controller.OpenStateChanged += OnWheelOpenStateChanged;
        _controller.SentenceConfirmed += OnSentenceConfirmed;

        _initialised = true;
    }

    protected override void OnDespawned(bool asServer)
    {
        if (_initialised)
        {
            if (_controller != null && _controller.IsOpen)
            {
                // Close the wheel without confirming the sentence
                _controller.Close(false);
            }

            _openAction.started -= OnOpenStarted;
            _openAction.canceled -= OnOpenCanceled;
            _selectAction.performed -= OnSelectPerformed;
            _scrollAction.performed -= OnScrollPerformed;
            _undoAction.performed -= OnUndoPerformed;

            if (_controller != null)
            {
                _controller.OpenStateChanged -= OnWheelOpenStateChanged;
                _controller.SentenceConfirmed -= OnSentenceConfirmed;
            }

            SetGameplayInputBlocked(false);
            _initialised = false;
        }

        base.OnDespawned(asServer);
    }

    private void Update()
    {
        if (!_initialised || !_controller.IsOpen)
        {
            return;
        }

        // Only move the pointer if the wheel is open
        _controller.MovePointer(_pointerAction.ReadValue<Vector2>() * MouseSensitivitySettings.MouseSensitivity);
    }

    private void OnOpenStarted(InputAction.CallbackContext context)
    {
        // Set the confirm key display name before opening the wheel
        string confirmKey = _openAction.GetBindingDisplayString(0, InputBinding.DisplayStringOptions.DontIncludeInteractions);
        string undoKey = _undoAction.GetBindingDisplayString(0, InputBinding.DisplayStringOptions.DontIncludeInteractions);
        _controller.SetPromptKeys(confirmKey, undoKey);
        _controller.Open();
    }

    private void OnOpenCanceled(InputAction.CallbackContext context)
    {
        _controller.Close(true);
    }

    private void OnSelectPerformed(InputAction.CallbackContext context)
    {
        _controller.Click();
    }

    private void OnUndoPerformed(InputAction.CallbackContext context)
    {
        _controller.UndoLastWord();
    }

    private void OnScrollPerformed(InputAction.CallbackContext context)
    {
        float scroll = context.ReadValue<float>();

        if (Mathf.Approximately(scroll, 0f))
        {
            return;
        }

        // Scrolling up = next page, scrolling down = previous page
        _controller.Scroll(scroll < 0f ? -1 : 1);
    }

    private void OnWheelOpenStateChanged(bool isOpen)
    {
        SetGameplayInputBlocked(isOpen);
    }

    private void OnSentenceConfirmed(string sentence)
    {
        _playerMessage.ShowMessage(sentence);
    }

    private void SetGameplayInputBlocked(bool blocked)
    {
        if (_cameraInput != null)
        {
            // Disable camera input when wheel is open
            _cameraInput.enabled = !blocked;
        }

        if (blocked)
        {
            foreach (string actionName in _blockedActionNames)
            {
                InputAction action = _playerInput.actions.FindAction(actionName);

                // Only remember actions we turned off ourselves so we can re-enable them later
                if (action != null && action.enabled)
                {
                    action.Disable();
                    _disabledActions.Add(action);
                }
            }
        }
        else
        {
            foreach (InputAction action in _disabledActions)
            {
                action.Enable();
            }

            _disabledActions.Clear();
        }
    }
}