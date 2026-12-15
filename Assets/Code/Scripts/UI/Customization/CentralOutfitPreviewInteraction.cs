using UnityEngine;
using Unity.Cinemachine;

public class CentralOutfitPreviewInteraction : MonoBehaviour, IInteractable
{
    [Header("Camera")]
    [SerializeField] private CinemachineCamera _previewCamera;
    [SerializeField] private int _activePriority = 20;
    [SerializeField] private int _inactivePriority = 0;

    [Header("UI")]
    [SerializeField] private GameObject _purchaseCanvas;
    [SerializeField] private OutfitPurchaseUI _purchaseUI;

    [Header("Collider")]
    [SerializeField] private Collider _interactionCollider;

    private bool _isInteracting;

    public int InteractionPriority => _activePriority;

    private void Start()
    {
        if (_previewCamera != null)
        {
            _previewCamera.Priority = _inactivePriority;
            _previewCamera.gameObject.SetActive(false);
        }

        if (_purchaseCanvas != null)
            _purchaseCanvas.SetActive(false);
    }

    public void Interact(PlayerInteractor player)
    {
        Debug.Log("CENTER PREVIEW INTERACT aangeroepen!");

        _isInteracting = !_isInteracting;

        Debug.Log("Interacting: " + _isInteracting);

        if (_previewCamera != null)
        {
            _previewCamera.gameObject.SetActive(_isInteracting);
            _previewCamera.Priority = _isInteracting
                ? _activePriority
                : _inactivePriority;

            Debug.Log("Preview camera actief: " + _previewCamera.gameObject.activeSelf);
        }
        else
        {
            Debug.LogError("Preview Camera is NIET gekoppeld!");
        }

        if (_purchaseCanvas != null)
            _purchaseCanvas.SetActive(_isInteracting);

        if (_interactionCollider != null)
            _interactionCollider.enabled = !_isInteracting;

        player.SetActiveInteractable(this, _isInteracting);
    }
}