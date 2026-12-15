using UnityEngine;
using Unity.Cinemachine;
using PurrNet;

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

    [Header("Shop UI")]
    [SerializeField] private GameObject _infoCanvas;
    [SerializeField] private GameObject _outfitPurchaseCanvas;

    [Header("Shop Carousel")]
    [SerializeField] private HatCarousel _hatCarousel;
    [SerializeField] private ColorCarousel _colorCarousel;
    [SerializeField] private NeckCarousel _neckCarousel;
    [SerializeField] private WoolAdornmentCarousel _woolAdornmentCarousel;

    private string _modelObjectName = "sheep";

    private GameObject _playerModel;
    private bool _isInteracting = false;

    public int InteractionPriority => _activePriority;

    // Set the camera and shop UI to inactive initially.
    private void Start()
    {
        if (_shopCamera != null)
        {
            _shopCamera.Priority = _inactivePriority;
            _shopCamera.gameObject.SetActive(false);
        }

        if (_infoCanvas != null)
            _infoCanvas.SetActive(false);

        if (_outfitPurchaseCanvas != null)
            _outfitPurchaseCanvas.SetActive(false);
    }

    // Toggle the shop when the player interacts.
    public void Interact(PlayerInteractor player)
    {
        _isInteracting = !_isInteracting;

        if (_isInteracting)
            FindLocalPlayerModel();

        SetPlayerModelVisible(!_isInteracting);

        if (_shopCamera != null)
        {
            _shopCamera.gameObject.SetActive(_isInteracting);
            _shopCamera.Priority = _isInteracting
                ? _activePriority
                : _inactivePriority;
        }

        if (_sheepPreview != null)
            _sheepPreview.SetActive(_isInteracting);

        if (_infoCanvas != null)
            _infoCanvas.SetActive(_isInteracting);

        if (_outfitPurchaseCanvas != null)
            _outfitPurchaseCanvas.SetActive(_isInteracting);

        if (_isInteracting)
            RefreshSelectedItemInfo();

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

            Transform model = sheep.transform.Find(_modelObjectName);

            if (model == null)
            {
                Debug.LogError(
                    "Player model not found: " + _modelObjectName,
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
    private void SetPlayerModelVisible(bool visible)
    {
        if (_playerModel != null)
            _playerModel.SetActive(visible);
    }

    // Refresh the information for the currently selected shop items.
    private void RefreshSelectedItemInfo()
    {
        if (_hatCarousel != null)
            _hatCarousel.RefreshSelectedItemInfo();

        if (_colorCarousel != null)
            _colorCarousel.RefreshSelectedItemInfo();

        if (_neckCarousel != null)
            _neckCarousel.RefreshSelectedItemInfo();

        if (_woolAdornmentCarousel != null)
            _woolAdornmentCarousel.RefreshSelectedItemInfo();
    }

    // Register the preview sheep and set its visibility.
    public void SetSheepPreview(GameObject preview)
    {
        _sheepPreview = preview;

        if (_sheepPreview != null)
            _sheepPreview.SetActive(_isInteracting);
    }
}