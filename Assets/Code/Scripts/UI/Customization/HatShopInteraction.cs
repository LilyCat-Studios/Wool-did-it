using UnityEngine;
using Unity.Cinemachine;

public class HatShopInteraction : MonoBehaviour, IInteractable
{
    [Header("Cameras")]
    [SerializeField] private CinemachineCamera _shopCamera;
    [SerializeField] private int _activePriority = 10;
    [SerializeField] private int _inactivePriority = 0;

    [Header("Collider")]
    [SerializeField] private Collider _interactionCollider;

    [Header("Sheep Preview")]
    private GameObject _sheepPreview;

    private bool _isInteracting = false;

    public int InteractionPriority => _activePriority;

    public void Interact(PlayerInteractor player)
    {
        _isInteracting = !_isInteracting;

        if (_shopCamera != null)
        {
            _shopCamera.gameObject.SetActive(_isInteracting);
            _shopCamera.Priority = _isInteracting
                ? _activePriority
                : _inactivePriority;
        }

        if (_sheepPreview != null)
            _sheepPreview.SetActive(_isInteracting);

        if (_interactionCollider != null)
            _interactionCollider.enabled = !_isInteracting;

        player.SetActiveInteractable(this, _isInteracting);
    }

    public void SetSheepPreview(GameObject preview)
    {
        _sheepPreview = preview;

        if (_sheepPreview != null)
            _sheepPreview.SetActive(_isInteracting);
    }

    private void Start()
    {
        if (_shopCamera != null)
        {
            _shopCamera.Priority = _inactivePriority;
            _shopCamera.gameObject.SetActive(false);
        }

        if (_sheepPreview != null)
            _sheepPreview.SetActive(false);
    }
}