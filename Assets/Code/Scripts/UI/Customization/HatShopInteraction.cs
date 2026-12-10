using UnityEngine;
using Unity.Cinemachine;

public class HatShopInteraction : MonoBehaviour, IInteractable
{
    [Header("Cameras")]
    [SerializeField] internal CinemachineCamera _shopCamera;
    [SerializeField] internal int _activePriority = 10;
    [SerializeField] internal int _inactivePriority = 0;

    [Header("Collider")]
    [SerializeField] internal Collider _interactionCollider;
    
    private bool _isInteracting = false;


    public int InteractionPriority => _activePriority;

    public void Interact(PlayerInteractor player)
    {
        _isInteracting = !_isInteracting;

        if (_shopCamera != null)
        {
            _shopCamera.gameObject.SetActive(_isInteracting);
            _shopCamera.Priority = _isInteracting ? _activePriority : _inactivePriority;
        }
       
        if (_interactionCollider != null)
            _interactionCollider.enabled = !_isInteracting;
       
        player.SetActiveInteractable(this, _isInteracting);
    }

    private void Start()
    {
        if (_shopCamera != null)
            _shopCamera.gameObject.SetActive(false);
        
    }
}