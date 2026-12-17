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

    private SheepMovement _movement;

    public event Action<Clue> OnCarriedChanged;

    public Clue Carried => _carried.value;
    public Transform CarryPoint => _carryPoint;
    public Transform CarryPointBasket => _carryPointBasket;

    public static SheepController Instance { get; private set; }

    protected override void OnSpawned(bool asServer)
    {
        base.OnSpawned(asServer);

        if (!asServer && isOwner)
            Instance = this;

        // "-=" first: a host receives OnSpawned twice and would otherwise subscribe twice.
        _carried.onChanged -= HandleCarriedChanged;
        _carried.onChanged += HandleCarriedChanged;

        // Late joiners: onChanged does not fire for values that already exist.
        HandleCarriedChanged(_carried.value);
    }

    protected override void OnDespawned(bool asServer)
    {
        if (!asServer && Instance == this)
            Instance = null;

        if (asServer)
        {
            if (_carried.value != null)
                _carried.value.SetCarrierServer(null);
            _carried.value = null;
        }

        _carried.onChanged -= HandleCarriedChanged;

        base.OnDespawned(asServer);
    }

    private void Awake() => _movement = GetComponent<SheepMovement>();

    public void Teleport(Vector3 pos, Quaternion rot) => _movement.Teleport(pos, rot);

    #region Clues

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
        clue.SetDestroyedServer();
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
        if (clue == null || !owner.HasValue) return;

        // Gives the gamemanger the clue id and the player id.
        // GameManager.Instance.RegisterClue(owner.Value, clue);
    }

    private bool CanInteract(Clue clue) =>
        clue != null && owner.HasValue && InRange(clue.transform.position);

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
        if (basket == null || basket.IsHeld || !InRange(basket.transform.position))
            return;

        basket.SetCarrierServer(this);
    }
    
    public void RequestDropBasket(Basket basket)
    {
        if (isOwner && basket != null)
            DropBasketServer(basket);
    }

    [ServerRpc(requireOwnership: true)]
    private void DropBasketServer(Basket basket)
    {
        if (basket != null && basket.IsCarriedBy(this))
            basket.SetCarrierServer(null);
    }

    public void RequestCollectEgg(Basket basket, Egg egg)
    {
        if (isOwner && basket != null && egg != null)
            CollectEggServer(basket, egg);
    }

    [ServerRpc(requireOwnership: true)]
    private void CollectEggServer(Basket basket, Egg egg, RPCInfo info = default)
    {
        if (!info.asServer ||
            basket == null ||
            egg == null ||
            !basket.IsCarriedBy(this) ||
            !basket.CanAddEgg ||
            !egg.CanBePickedUp ||
            !InRange(egg.transform.position))
            return;

        if (!egg.PickUpServer() || !basket.AddEggToBasketServer())
            return;

        GameManager.Instance?.RegisterEggPickUpFromServer(info.sender.ToString());
    }

    public void RequestDepositEggs(Basket basket, EggDeposit deposit)
    {
        if (isOwner && basket != null && deposit != null)
            DepositEggsServer(basket, deposit);
    }

    [ServerRpc(requireOwnership: true)]
    private void DepositEggsServer(Basket basket, EggDeposit deposit, RPCInfo info = default)
    {
        if (!info.asServer ||
            basket == null ||
            deposit == null ||
            !basket.IsCarriedBy(this) ||
            !InRange(deposit.transform.position))
            return;

        int depositedEggs = basket.DepositEggsServer();
        if (depositedEggs <= 0)
            return;

        deposit.AddEggsServer(depositedEggs);
        GameManager.Instance?.RegisterEggDepositFromServer(
            info.sender.ToString(),
            depositedEggs
        );
    }
    
    #endregion

    private bool InRange(Vector3 pos) =>
        (transform.position - pos).sqrMagnitude <= _maxInteractDistance * _maxInteractDistance;
}