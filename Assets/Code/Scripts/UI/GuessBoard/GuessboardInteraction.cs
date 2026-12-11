using UnityEngine;
using Unity.Cinemachine;

public class GuessboardInteraction : MonoBehaviour, IInteractable
{
    [Header("Cameras")]
    [SerializeField] internal CinemachineCamera _guessboardCamera;
    [SerializeField] internal int _activePriority = 10;
    [SerializeField] internal int _inactivePriority = 0;

    [Header("Collider")]
    [SerializeField] internal Collider _interactionCollider;
    
    private bool _isInteracting = false;


    public int InteractionPriority => _activePriority;

    public void Interact(PlayerInteractor player)
    {
       _isInteracting = !_isInteracting;

       if (_guessboardCamera != null)
       {
           _guessboardCamera.gameObject.SetActive(_isInteracting);
           _guessboardCamera.Priority = _isInteracting ? _activePriority : _inactivePriority;
       }
       
       if (_interactionCollider != null)
           _interactionCollider.enabled = !_isInteracting;
       
       player.SetActiveInteractable(this, _isInteracting);
    }

    private void Start()
    {
        if (_guessboardCamera != null)
            _guessboardCamera.gameObject.SetActive(false);
        
    }
}