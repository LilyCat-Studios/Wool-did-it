using PurrNet;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;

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

    private IInteractable _holdTarget;
    private float _holdTimer;

    internal PlayerInput _playerInput;
    internal SheepMovement _movement;
    internal CinemachineBrain _cinemachineBrain;
    internal CinemachineInputAxisController _camInputController;
    internal IInteractable _activeCanvas;
    internal IInteractable _activeHoldTarget;

    // Public property so Clues can easily call SheepController methods
    public SheepController Sheep { get; private set; }

    public void SetCameraBlendSpeed(float duration)
    {
        if (_cinemachineBrain == null) return;

        var blend = _cinemachineBrain.DefaultBlend;
        blend.Time = duration;
        _cinemachineBrain.DefaultBlend = blend;
    }

    public void SetActiveCanvas(IInteractable interactable, bool lockPlayer)
    {
        CancelHold();

        _activeCanvas = lockPlayer ? interactable : null;

        _movement.InputEnabled = !lockPlayer;

        if (_camInputController != null)
            _camInputController.enabled = !lockPlayer;

        Cursor.lockState = lockPlayer ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = lockPlayer;

        _playerInput.SwitchCurrentActionMap(lockPlayer ? "UI" : "Player");
    }
    
    public void SetActiveHoldTarget(IInteractable interactable)
    {
        _activeHoldTarget = interactable;
    }

    // Called by the end-sequence manager on the local player.
    public void SetCinematic(bool active)
    {
        CancelHold();

        // Standing in a world canvas when the match ends: leave it the same way pressing E does.
        if (active && _activeCanvas != null)
            _activeCanvas.Interact(this);

        _movement.InputEnabled = !active;
        if (_camInputController != null) _camInputController.enabled = !active;

        _playerInput.SwitchCurrentActionMap(active ? "Cinematic" : "Player");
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

        if(isOwner) {
            _playerInput.SwitchCurrentActionMap("Player");
        }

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

        CancelHold();

        base.OnDespawned(asServer);
    }

    private void Update()
    {
        if (!isOwner || _holdTarget == null) return;

        // Target destroyed (e.g. by another player) or we walked away
        if (IsDestroyed(_holdTarget) || !IsStillInRange(_holdTarget))
        {
            CancelHold();
            return;
        }

        _holdTimer += Time.deltaTime;
        bool showUI = _holdTimer >= 0.15f;
        float duration = _holdTarget.HoldDuration;
        float progress = Mathf.Clamp01(_holdTimer / duration);

        _holdTarget.OnHoldProgress(progress, showUI);

        if (_holdTimer >= duration)
        {
            IInteractable target = _holdTarget;
            CancelHold();
            target.InteractHold(this);
        }
    }

    private void StartHold(IInteractable target)
    {
        _holdTarget = target;
        _holdTimer = 0f;
    }

    internal void CancelHold()
    {
        if (_holdTarget != null && !IsDestroyed(_holdTarget))
            _holdTarget.OnHoldCancelled();

        _holdTarget = null;
        _holdTimer = 0f;
    }

    private void ReleaseHold()
    {
        IInteractable target = _holdTarget;
        bool wasTap = target != null
                      && !IsDestroyed(target)
                      && target.InteractOnTap
                      && _holdTimer < target.HoldDuration;

        CancelHold();

        if (wasTap && IsStillInRange(target))
            target.Interact(this);
    }

    private bool IsStillInRange(IInteractable target)
    {
        if (target is not Component c) return false;
        return (c.transform.position - transform.position).sqrMagnitude
               <= _interactRadius * _interactRadius;
    }

    // Interface refs don't use Unity's overloaded == null, so check manually
    private static bool IsDestroyed(IInteractable target) =>
        target is UnityEngine.Object o && o == null;

    // Called automatically by PlayerInput (Send Messages) on "Interact" (E)
    private void OnInteract(InputValue value)
    {
        if (!isOwner) return;

        if (!value.isPressed)
        {
            ReleaseHold();
            return;
        }

        HandleInteractPressed();
    }

    private void OnSkip(InputValue value)
    {
        if (!isOwner) return;
        EndCinematicController.SetSkipPressed(value.isPressed);
    }

    internal void HandleInteractPressed()
    {
        // If currently locked onto a World Canvas, pressing E exits it
        if (_activeCanvas != null)
        {
            if (IsTypingInInputField()) return;

            _activeCanvas.Interact(this);
            return;
        }

        // Find the closest interactable object around the player
        IInteractable closest = GetClosestInteractable();

        if (closest != null && closest.InteractionPriority > 0)
        {
            closest.Interact(this);
            return;
        }

        // If currently holding a clue or basket, pressing E interacts with it (drops it)
        if (_activeHoldTarget != null)
        {
            Debug.Log($"Interacting with active hold target: {_activeHoldTarget}");
            if (_activeHoldTarget is Basket basket)
            {
                Debug.Log($"You are holding a basket.");
                //pick up closest egg. If none, drop basket.
                Debug.Log($"Closest interactable: {closest?.GetType()}");
                if (closest != null && closest?.GetType() == typeof(Egg))
                {
                    Debug.Log($"Closest interactable is an egg. Trying to add egg to basket.");
                    if (basket.addEggToBasket())
                    {
                        Debug.Log($"Egg added to basket.");
                        closest.Interact(this);
                        return;
                    }
                    else
                    {
                        Debug.Log("Basket is full");
                    }
                    return;
                }
                else
                {
                    Debug.Log("Closest interactable is not an egg. Dropping basket.");
                    _activeHoldTarget.Interact(this);
                    return;
                }
                
            }
            
        }

        if (Sheep != null && Sheep.Carried != null)
        {
            Sheep.RequestDropItem(Sheep.Carried);
            return;
        }

        if (closest == null) return;

        if (closest.HoldDuration > 0f)
            StartHold(closest);
        else
            closest.Interact(this);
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

    private bool IsTypingInInputField()
    {
        if (EventSystem.current == null) return false;

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected == null) return false;

        if (selected.TryGetComponent(out TMP_InputField tmpInput))
            return tmpInput.isFocused;

        if (selected.TryGetComponent(out InputField legacyInput))
            return legacyInput.isFocused;

        return false;
    }

    // Visualizes the interaction radius in the Scene view
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, _interactRadius);
    }
}
