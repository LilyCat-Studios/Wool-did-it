using UnityEngine;
using Unity.Cinemachine;

public class WorldCanvasInteract : MonoBehaviour, IInteractable
{
    [Header("Cameras")]
    [SerializeField] internal CinemachineCamera _canvasCamera;
    [SerializeField] internal int _activePriority = 10;
    [SerializeField] internal int _inactivePriority = 0;

    [Header("Collider")]
    [SerializeField] internal Collider _interactionCollider;

    private bool _isInteracting = false;

    public int InteractionPriority => _activePriority;

    public void Interact(PlayerInteractor player)
    {
        _isInteracting = !_isInteracting;

        if (_canvasCamera != null)
        {
            _canvasCamera.gameObject.SetActive(_isInteracting);
            _canvasCamera.Priority = _isInteracting ? _activePriority : _inactivePriority;
        }

        // Disable raycast collider while zoomed in so mouse clicks reach UI buttons
        if (_interactionCollider != null)
            _interactionCollider.enabled = !_isInteracting;

        player.SetActiveInteractable(this, _isInteracting);
    }

    private void Start()
    {
        // Keep disabled at start so SheepMovement's FindAnyObjectByType always finds the Player Camera
        if (_canvasCamera != null)
            _canvasCamera.gameObject.SetActive(false);
    }
}
