using System;
using PurrNet;
using UnityEngine;
using UnityEngine.UI;

public class Clue : NetworkBehaviour, IInteractable
{
    [Header("Configuration")]
    [SerializeField] private ClueBase _clueBase;

    [Header("Hold Settings")]
    [SerializeField] private float _destroyHoldDuration = 3f;

    [Header("Hold UI")]
    [SerializeField] private Canvas _holdCanvas;
    [SerializeField] private Image _holdFillImage;

    [Header("Runtime")]
    [SerializeField] private int _clueId;

    // Server writes these. They synchronize to all clients.
    [SerializeField] private SyncVar<PlayerID> _firstFinderId = new();
    [SerializeField] private SyncVar<bool> _hasFirstFinder = new();
    [SerializeField] private SyncVar<SheepController> _carrier = new();
    [SerializeField] private SyncVar<PlayerID> _targetSheepId = new();
    [SerializeField] private SyncVar<bool> _hasTargetSheep = new();


    private NetworkTransform _networkTransform;
    private Rigidbody _rigidbody;
    private Collider[] _colliders;

    public ClueBase Data => _clueBase;
    public int ClueId => _clueId;
    public bool IsHeld => _carrier.value != null;
    public bool HasFirstFinder => _hasFirstFinder.value;
    public PlayerID? FirstFinderId => HasFirstFinder ? _firstFinderId.value : null;
    public bool HasTargetSheep => _hasTargetSheep.value;
    public PlayerID? TargetSheepId => HasTargetSheep ? _targetSheepId.value : null;

    public int InteractionPriority => 0;
    
    public bool InteractOnTap =>
        _clueBase != null && _clueBase.IsMovable && _clueBase.CanBeDestroyed;

    public float HoldDuration =>
        (_clueBase != null && _clueBase.CanBeDestroyed)
            ? _destroyHoldDuration
            : 0f;

    public event Action<PlayerID?> OnFirstFinderChanged;

    public void OnHoldProgress(float progress)
    {
        if (_holdCanvas == null) return;
        if (progress < 0.15f) return; // Don't show the UI until the player has held for a short time.

        if (!_holdCanvas.enabled) _holdCanvas.enabled = true;
        _holdFillImage.fillAmount = progress;
        _holdFillImage.color = Color.Lerp(Color.yellow, Color.red, progress);
    }

    public void OnHoldCancelled()
    {
        if (_holdCanvas == null) return;

        _holdFillImage.fillAmount = 0f;
        _holdCanvas.enabled = false;
    }

    private void Awake()
    {
        CacheComponents();
    }

    private void CacheComponents()
    {
        _networkTransform = GetComponent<NetworkTransform>();
        _rigidbody = GetComponent<Rigidbody>();
        _colliders = GetComponentsInChildren<Collider>();
    }

    protected override void OnSpawned(bool asServer)
    {
        base.OnSpawned(asServer);
        if (_holdCanvas != null) _holdCanvas.enabled = false;

        _firstFinderId.onChanged -= HandleFinderIdChanged;
        _hasFirstFinder.onChanged -= HandleHasFirstFinderChanged;
        _carrier.onChanged -= HandleCarrierChanged;

        _firstFinderId.onChanged += HandleFinderIdChanged;
        _hasFirstFinder.onChanged += HandleHasFirstFinderChanged;
        _carrier.onChanged += HandleCarrierChanged;

        // Apply initial state for Host and late joiners
        HandleFirstFinderChanged();
        HandleCarrierChanged(_carrier.value);
    }

    protected override void OnDespawned(bool asServer)
    {
        _firstFinderId.onChanged -= HandleFinderIdChanged;
        _hasFirstFinder.onChanged -= HandleHasFirstFinderChanged;
        _carrier.onChanged -= HandleCarrierChanged;

        if (asServer)
        {
            _carrier.value = null;
            _hasTargetSheep.value = false;
        }

        ApplyHeldState(null);
        base.OnDespawned(asServer);
    }

    private void LateUpdate()
    {
        if (_carrier.value != null && _carrier.value.CarryPoint != null)
        {
            Transform target = _carrier.value.CarryPoint;
            transform.SetPositionAndRotation(target.position, target.rotation);
        }

        if (_holdCanvas != null && _holdCanvas.enabled && Camera.main != null)
            _holdCanvas.transform.rotation = Camera.main.transform.rotation;

    }

    // Called by the server when a player discovers this clue.
    public void Check(PlayerID finderId)
    {
        if (!isServer || HasFirstFinder) return;

        _firstFinderId.value = finderId;
        _hasFirstFinder.value = true;
    }

    // Called by the server from SheepController when picked up or dropped.
    public void SetCarrierServer(SheepController sheep)
    {
        if (!isServer) return;
        _carrier.value = sheep;
    }

    internal void ApplyHeldState(SheepController carrier)
    {
        bool isHeld = carrier != null;

        if (_rigidbody == null || _colliders == null)
            CacheComponents();

        if (_networkTransform != null)
            _networkTransform.enabled = !isHeld;

        if (_rigidbody != null)
        {
            _rigidbody.isKinematic = isHeld;
            if (!isHeld)
            {
                _rigidbody.linearVelocity = Vector3.zero;
                _rigidbody.angularVelocity = Vector3.zero;
            }
        }

        if (_colliders != null)
        {
            foreach (var col in _colliders)
                col.enabled = !isHeld;
        }

        if (isHeld && carrier.CarryPoint != null)
        {
            transform.SetPositionAndRotation(carrier.CarryPoint.position, carrier.CarryPoint.rotation);
        }
    }

    private void HandleFinderIdChanged(PlayerID value) => HandleFirstFinderChanged();
    private void HandleHasFirstFinderChanged(bool value) => HandleFirstFinderChanged();
    private void HandleFirstFinderChanged() => OnFirstFinderChanged?.Invoke(FirstFinderId);
    private void HandleCarrierChanged(SheepController newCarrier) => ApplyHeldState(newCarrier);

    // Initialize before the network object is spawned.
    public void Initialize(int id, ClueBase data, PlayerID? targetSheepId = null)
    {
        _clueId = id;
        _clueBase = data;

        if (targetSheepId.HasValue)
        {
            _targetSheepId.value = targetSheepId.Value;
            _hasTargetSheep.value = true;
        }
        else
        {
            _hasTargetSheep.value = false;
        }
    }

    public void Interact(PlayerInteractor player)
    {
        if (_clueBase == null || player == null) return;

        if (_clueBase.IsMovable)
            player.Sheep.RequestPickupClue(this);
        else if (_clueBase.CanBeDestroyed)
            player.Sheep.RequestDestroyClue(this);
        else
            player.Sheep.RequestCheckClue(this);
    }

    public void InteractHold(PlayerInteractor player)
    {
        if (_clueBase == null || player == null) return;
            player.Sheep.RequestDestroyClue(this);
    }
}
