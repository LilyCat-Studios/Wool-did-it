using PurrNet;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
[RequireComponent(typeof(SheepMovement))]
[RequireComponent(typeof(SheepController))]
public class PlayerInteractor : NetworkBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] internal float _interactRadius = 3f;
    [SerializeField] internal LayerMask _interactLayer;

    [Header("Camera Blend Settings")]
    [SerializeField] private float _vcamBlendDuration = 0.5f;

    internal PlayerInput _playerInput;
    internal SheepMovement _movement;
    internal CinemachineBrain _cinemachineBrain;
    internal CinemachineInputAxisController _camInputController;
    internal IInteractable _activeInteractable;

    // Public property so Clues can easily call SheepController methods
    public SheepController Sheep { get; private set; }

    public void SetCameraBlendSpeed(float duration)
    {
        if (_cinemachineBrain == null) return;

        var blend = _cinemachineBrain.DefaultBlend;
        blend.Time = duration;
        _cinemachineBrain.DefaultBlend = blend;
    }

    public void SetActiveInteractable(IInteractable interactable, bool lockPlayer)
    {
        _activeInteractable = lockPlayer ? interactable : null;

        _movement.InputEnabled = !lockPlayer;

        if (_camInputController != null)
            _camInputController.enabled = !lockPlayer;

        Cursor.lockState = lockPlayer ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = lockPlayer;

        _playerInput.SwitchCurrentActionMap(lockPlayer ? "UI" : "Player");
    }

    internal void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();
        _movement = GetComponent<SheepMovement>();
        Sheep = GetComponent<SheepController>();
    }

    protected override void OnSpawned(bool asServer)
    {
        base.OnSpawned(asServer);
        if (!isOwner) return;

        _playerInput.SwitchCurrentActionMap("Player");

        if (Camera.main != null)
        {
            _cinemachineBrain = Camera.main.GetComponent<CinemachineBrain>();
            SetCameraBlendSpeed(_vcamBlendDuration);
        }

        CinemachineCamera vcam = FindAnyObjectByType<CinemachineCamera>();
        if (vcam != null)
            _camInputController = vcam.GetComponent<CinemachineInputAxisController>();
    }

    protected override void OnDespawned(bool asServer)
    {
        if (isOwner && _camInputController != null)
            _camInputController.enabled = true;

        base.OnDespawned(asServer);
    }

    // Called automatically by PlayerInput (Send Messages) on "Interact" (E)
    private void OnInteract(InputValue value)
    {
        if (!isOwner || !value.isPressed) return;
        HandleInteractPressed();
    }

    internal void HandleInteractPressed()
    {
        // If currently locked onto a World Canvas, pressing E exits it
        if (_activeInteractable != null)
        {
            _activeInteractable.Interact(this);
            return;
        }

        // Find the closest interactable object around the player
        IInteractable closest = GetClosestInteractable();

        if (closest != null && closest.InteractionPriority > 0)
        {
            closest.Interact(this);
            return;
        }

        if (Sheep != null && Sheep.Carried != null)
        {
            Sheep.RequestDropClue();
            return;
        }

        // Otherwise interact with nearby clue or other default object
        closest?.Interact(this);
    }

    internal IInteractable GetClosestInteractable()
    {
        Collider[] hits = Physics.OverlapSphere(
            transform.position,
            _interactRadius,
            _interactLayer
        );

        IInteractable closestInteractable = null;
        int highestPriority = int.MinValue;
        float closestDistanceSqr = Mathf.Infinity;

        foreach (Collider hit in hits)
        {
            IInteractable interactable = hit.GetComponentInParent<IInteractable>();
            if (interactable == null) continue;

            int priority = interactable.InteractionPriority;
            float distSqr = (hit.transform.position - transform.position).sqrMagnitude;

            if (priority > highestPriority ||
                (priority == highestPriority && distSqr < closestDistanceSqr))
            {
                highestPriority = priority;
                closestDistanceSqr = distSqr;
                closestInteractable = interactable;
            }
        }

        return closestInteractable;
    }

    // Visualizes the interaction radius in the Scene view
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, _interactRadius);
    }
}
