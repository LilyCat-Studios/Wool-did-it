using PurrNet;
using UnityEngine;

public class Basket : NetworkBehaviour, IInteractable
{
    
    // Server writes these. They synchronize to all clients.
    [SerializeField] private SyncVar<SheepController> _carrier = new();
    [SerializeField] private int maxEggs = 5;

    private NetworkTransform _networkTransform;
    private Rigidbody _rigidbody;
    private Collider[] _colliders;
    private SyncVar<int> _eggCount = new(0);
    private SheepController _activeCarrier;

    public bool IsHeld => _carrier.value != null;
    public int EggCount => _eggCount.value;
    public int InteractionPriority => 0;
    

    
    //public int InteractionPriority { get; }
    
    public void Interact(PlayerInteractor player)
    {
        if (player == null || player.Sheep == null)
            return;

        if (!IsHeld)
        {
            player.Sheep.RequestPickupBasket(this);
        }
        else if (IsCarriedBy(player.Sheep))
        {
            player.Sheep.RequestDropBasket(this);
        }

    }

    private void Awake()
    {
        CacheComponents();
    }

    protected override void OnSpawned(bool asServer)
    {
        base.OnSpawned(asServer);

        _carrier.onChanged -= HandleCarrierChanged;
        _carrier.onChanged += HandleCarrierChanged;
        HandleCarrierChanged(_carrier.value);
    }

    protected override void OnDespawned(bool asServer)
    {
        _carrier.onChanged -= HandleCarrierChanged;

        if (asServer)
            _carrier.value = null;

        HandleCarrierChanged(null);
        base.OnDespawned(asServer);
    }

    private void CacheComponents()
    {
        _networkTransform = GetComponent<NetworkTransform>();
        _rigidbody = GetComponent<Rigidbody>();
        _colliders = GetComponentsInChildren<Collider>();
    }

    private void LateUpdate()
    {
        if (_carrier.value != null && _carrier.value.CarryPointBasket != null)
        {
            Transform target = _carrier.value.CarryPointBasket;
            transform.SetPositionAndRotation(target.position, target.rotation);
        }

    }

    // Called by the server from SheepController when picked up or dropped.
    public void SetCarrierServer(SheepController sheep)
    {
        if (!isServer) return;
        _carrier.value = sheep;
        HandleCarrierChanged(sheep);
    }

    private void HandleCarrierChanged(SheepController carrier)
    {
        if (_activeCarrier != null && _activeCarrier.isOwner)
        {
            PlayerInteractor previousInteractor = _activeCarrier.GetComponent<PlayerInteractor>();
            if (previousInteractor != null && previousInteractor._activeHoldTarget == this)
                previousInteractor.SetActiveHoldTarget(null);
        }

        _activeCarrier = carrier;
        ApplyHeldState(carrier);

        if (carrier != null && carrier.isOwner)
        {
            PlayerInteractor interactor = carrier.GetComponent<PlayerInteractor>();
            if (interactor != null)
                interactor.SetActiveHoldTarget(this);
        }
    }

    public bool IsCarriedBy(SheepController sheep) =>
        sheep != null && _carrier.value == sheep;
    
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

        if (isHeld && carrier.CarryPointBasket != null)
        {
            transform.SetPositionAndRotation(carrier.CarryPointBasket.position, carrier.CarryPointBasket.rotation);
        }
    }
    
    public bool CanAddEgg => _eggCount.value < maxEggs;

    internal bool AddEggToBasketServer()
    {
        if (!isServer)
            return false;

        if (CanAddEgg)
        {
            _eggCount.value++;
            Debug.Log($"Egg added to basket. Total eggs: {_eggCount.value}");
            return true;
        }
        Debug.Log($"Basket is full: {_eggCount.value}/{maxEggs}");
        return false;
    }
    
    internal int DepositEggsServer()
    {
        if (!isServer)
            return 0;

        if (_eggCount.value > 0)
        {
            Debug.Log($"Deposited {_eggCount.value} eggs.");
            int depositedEggs = _eggCount.value;
            _eggCount.value = 0;
            return depositedEggs;
        }
        Debug.Log("No eggs to deposit.");
        return 0;
    }
}
