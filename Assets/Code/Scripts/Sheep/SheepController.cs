using System;
using System.Collections.Generic;
using UnityEngine;
using PurrNet;

// Networked sheep: private clue list (owner only), one publicly visible carried clue.
public class SheepController : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private Transform _carryPoint;
    [SerializeField] private Transform _carryPointBasket;

    [Header("Validation")]
    [SerializeField] private float _maxInteractDistance = 3.5f;

    // Server-authoritative: the clue currently carried (null if none).
    [SerializeField] private SyncVar<Clue> _carried = new();

    // Only ever filled on the owning client (via TargetRpc).
    private readonly HashSet<int> _clues = new();
    private Clue _attached;

    public event Action<int> OnClueCollected;          // owner only
    public event Action<Clue> OnCarriedChanged;    // everyone


    public IReadOnlyCollection<int> ClueIds => _clues;
    public Clue Carried => _carried.value;
    public Transform CarryPoint => _carryPoint;
    public Transform CarryPointBasket => _carryPointBasket;

    protected override void OnSpawned(bool asServer)
    {
        base.OnSpawned(asServer);

        // "-=" first: a host receives OnSpawned twice and would otherwise subscribe twice.
        _carried.onChanged -= HandleCarriedChanged;
        _carried.onChanged += HandleCarriedChanged;

        // Late joiners: onChanged does not fire for values that already exist.
        HandleCarriedChanged(_carried.value);
    }

    protected override void OnDespawned(bool asServer)
    {
        if (asServer)
        {
            if (_carried.value != null)
                _carried.value.SetCarrierServer(null);
            _carried.value = null;
        }

        _carried.onChanged -= HandleCarriedChanged;

        base.OnDespawned(asServer);
    }

    #region Clues

    public bool HasClue(int clueId) => _clues.Contains(clueId);

    // Called the interaction script on the owner's client.
    public void RequestPickupClue(Clue clue)
    {
        if (isOwner && clue != null && clue.Data.IsMovable)
            PickupClueServer(clue);
    }

    public void RequestDestroyClue(Clue clue)
    {
        if (isOwner && clue != null && clue.Data.CanBeDestroyed)
            DestroyClueServer(clue);
    }

    // For clues that are neither movable nor destroyable.
    public void RequestCheckClue(Clue clue)
    {
        if (isOwner && clue != null)
            CheckClueServer(clue);
    }

    public void RequestDropItem()
    {
        if (isOwner && _carried.value != null)
            DropItemServer();
    }

    [ServerRpc(requireOwnership: true)]
    private void PickupClueServer(Clue clue)
    {
        if (!CanInteract(clue) || !clue.Data.IsMovable || clue.IsHeld) return;

        // Assigning replaces the old clue; HandleCarriedChanged drops it first.
        clue.SetCarrierServer(this);
        _carried.value = clue;
        Collect(clue);
    }

    [ServerRpc(requireOwnership: true)]
    private void DestroyClueServer(Clue clue)
    {
        if (!CanInteract(clue) || !clue.Data.CanBeDestroyed || clue.IsHeld) return;

        Collect(clue);
        Destroy(clue.gameObject); // on the server this despawns it for all clients
    }

    [ServerRpc(requireOwnership: true)]
    private void CheckClueServer(Clue clue)
    {
        if (CanInteract(clue))
            Collect(clue);
    }

    [ServerRpc(requireOwnership: true)]
    private void DropItemServer()
    {
        if (_carried.value != null)
            _carried.value.SetCarrierServer(null);

        _carried.value = null;
    }

    // Records the first finder and adds the clue to this player's list.
    private void Collect(Clue clue)
    {
        if (clue == null || !owner.HasValue)
        return;

        // This executes on the server inside the ServerRpc.
        // Only the first player is recorded.
        clue.Check(owner.Value);

        // Notify the discovering player's client.
        GiveClueTarget(owner.Value, clue.ClueId);
    }

    private bool CanInteract(Clue clue) =>
        clue != null && owner.HasValue && InRange(clue.transform.position);

    [TargetRpc]
    private void GiveClueTarget(PlayerID target, int clueId)
    {
        if (_clues.Add(clueId))
            OnClueCollected?.Invoke(clueId);
    }

    private void HandleCarriedChanged(Clue newClue)
    {
        OnCarriedChanged?.Invoke(newClue);
    }

    #endregion
    
    #region Basket
    // Called the interaction script on the owner's client.
    public void RequestPickupBasket(Basket basket)
    {
        if (isOwner && basket != null)
            PickupBasketServer(basket);
    }

    [ServerRpc(requireOwnership: true)]
    private void PickupBasketServer(Basket basket)
    {
        if (basket.IsHeld) return;
        
        basket.SetCarrierServer(this);
        
        PlayerInteractor player = GetComponent<PlayerInteractor>();
        player.SetActiveHoldTarget(basket);
        
    }
    
    public void RequestDropBasket(Basket basket)
    {
        if (isOwner && basket != null)
            DropBasketServer(basket);
    }

    [ServerRpc(requireOwnership: true)]
    private void DropBasketServer(Basket basket)
    {
        if (basket.IsHeld)
        {
            basket.SetCarrierServer(null);
            
            PlayerInteractor player = GetComponent<PlayerInteractor>();
            player.SetActiveHoldTarget(null);
        }
    }
    
    #endregion

    private bool InRange(Vector3 pos) =>
        (transform.position - pos).sqrMagnitude <= _maxInteractDistance * _maxInteractDistance;
}