using UnityEngine;
using Unity.Cinemachine;

public class WorldCanvasInteract : MonoBehaviour, IInteractable
{
    [Header("Cameras")]
    [SerializeField] private CinemachineCamera _canvasCamera;
    [SerializeField] private int _activePriority = 20;
    [SerializeField] private int _inactivePriority = 0;

    [Header("Collider")]
    [SerializeField] private Collider _interactionCollider;

    private bool _isInteracting = false;

    public int InteractionPriority => 20;

    private void Start()
    {
        // Keep disabled at start so SheepMovement's FindAnyObjectByType always finds the Player Camera
        if (_canvasCamera != null)
            _canvasCamera.gameObject.SetActive(false);
    }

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
}
