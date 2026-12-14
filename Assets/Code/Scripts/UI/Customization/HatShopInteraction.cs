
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

    [Header("Shop UI")]
    [SerializeField] private GameObject _infoCanvas;

    [Header("Shop Carousel")]
    [SerializeField] private HatCarousel _hatCarousel;
    [SerializeField] private ColorCarousel _colorCarousel;
    [SerializeField] private NeckCarousel _neckCarousel;
    [SerializeField] private WoolAdornmentCarousel _woolAdornmentCarousel;

    [Header("Player Visibility")]
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private LayerMask _normalCullingMask;
    [SerializeField] private LayerMask _shopCullingMask;

    private Renderer[] _playerRenderers;
    private bool _isInteracting = false;

    public int InteractionPriority => _activePriority;

    private void Start()
    {
        if (_shopCamera != null)
        {
            _shopCamera.Priority = _inactivePriority;
            _shopCamera.gameObject.SetActive(false);
        }

        if (_infoCanvas != null)
            _infoCanvas.SetActive(false);

        SetPlayerVisualsVisible(true);
    }

    public void Interact(PlayerInteractor player)
    {
        _isInteracting = !_isInteracting;

        // Shopcamera aan/uit.
        if (_shopCamera != null)
        {
            _shopCamera.gameObject.SetActive(_isInteracting);
            _shopCamera.Priority = _isInteracting
                ? _activePriority
                : _inactivePriority;
        }

        // Preview-schaap aan/uit.
        if (_sheepPreview != null)
            _sheepPreview.SetActive(_isInteracting);

        // Informatie-Canvas aan/uit.
        if (_infoCanvas != null)
            _infoCanvas.SetActive(_isInteracting);

        // Informatie van het geselecteerde item verversen.
        if (_isInteracting)
            RefreshSelectedItemInfo();

        // Spelermodel verbergen of tonen.
        SetPlayerVisualsVisible(!_isInteracting);

        // Interactiecollider aan/uit.
        if (_interactionCollider != null)
            _interactionCollider.enabled = !_isInteracting;

        // Cameralagen aanpassen.
        if (_mainCamera != null)
        {
            _mainCamera.cullingMask = _isInteracting
                ? _shopCullingMask
                : _normalCullingMask;
        }

        player.SetActiveInteractable(this, _isInteracting);
    }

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

    public void SetSheepPreview(GameObject preview)
    {
        _sheepPreview = preview;

        if (_sheepPreview != null)
            _sheepPreview.SetActive(_isInteracting);
    }

    private void SetPlayerVisualsVisible(bool visible)
    {
        if (_playerRenderers == null)
            return;

        foreach (Renderer playerRenderer in _playerRenderers)
        {
            if (playerRenderer != null)
                playerRenderer.enabled = visible;
        }
    }
}
