using UnityEngine;
using Unity.Cinemachine;
using PurrNet;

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
    private Renderer[] _playerRenderers;
    private GameObject _playerModel;

    public int InteractionPriority => _activePriority;

    // Set the preview camera and purchase UI to inactive initially.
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

    // Toggle the outfit preview when the player interacts.
    public void Interact(PlayerInteractor player)
    {
        _isInteracting = !_isInteracting;

        if (_isInteracting)
            FindLocalPlayerModel();

        SetPlayerVisualsVisible(!_isInteracting);

        if (_previewCamera != null)
        {
            _previewCamera.gameObject.SetActive(_isInteracting);
            _previewCamera.Priority = _isInteracting
                ? _activePriority
                : _inactivePriority;
        }

        if (_purchaseCanvas != null)
            _purchaseCanvas.SetActive(_isInteracting);

        if (_interactionCollider != null)
            _interactionCollider.enabled = !_isInteracting;

        player.SetActiveInteractable(this, _isInteracting);
    }

    // Find the local player's sheep model using network ownership.
    private void FindLocalPlayerModel()
    {
        SheepMovement[] players =
            FindObjectsByType<SheepMovement>(FindObjectsSortMode.None);

        foreach (SheepMovement sheep in players)
        {
            if (sheep == null || !sheep.isOwner)
                continue;

            // Find the model object under the Player Sheep.
            Transform model = sheep.transform.Find("sheep");

            if (model == null)
            {
                Debug.LogError(
                    "SheepModel was not found under the local Player Sheep!",
                    sheep
                );
                return;
            }

            _playerModel = model.gameObject;

            Debug.Log("Local player model found!", _playerModel);
            return;
        }

        Debug.LogError("Local player's sheep was not found!", this);
    }

    // Show or hide the local player's sheep model.
    private void SetPlayerVisualsVisible(bool visible)
    {
        if (_playerModel == null)
            return;

        _playerModel.SetActive(visible);
    }
}