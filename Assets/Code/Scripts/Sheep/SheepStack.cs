using System;
using System.Collections.Generic;
using UnityEngine;
using PurrNet;
using TMPro;

// Lets a sheep stand on top of another sheep (max stack height 2).
// Mount on landing, dismount on move input.
// The bottom sheep is slowed while it carries a rider.
[DefaultExecutionOrder(100)] // run after movement and network transform interpolation
[RequireComponent(typeof(SheepMovement))]
public class SheepStack : NetworkBehaviour {
    private TextMeshProUGUI test;

    void func() {
        // test.color;
    }
    [Header("References")]
    [Tooltip("Point on this sheep's back where a rider stands.")]
    [SerializeField] private Transform _stackPoint;

    [Header("Validation")]
    [SerializeField] private float _maxMountDistance = 2.5f;
    [SerializeField] private float _maxHeightDifference = 2.5f;

    [Header("Tuning")]
    [Tooltip("Seconds after mounting before move input can dismount (avoids instant exit).")]
    [SerializeField] private float _dismountGraceTime = 0.5f;
    [SerializeField] private float _requestCooldown = 0.5f;
    [Tooltip("Seconds after dismounting before this sheep can mount again (prevents snapping back).")]
    [SerializeField] private float _remountLockTime = 0.75f;

    [Header("Landing")]
    [Tooltip("Horizontal radius around a stack point in which a falling sheep lands on it.")]
    [SerializeField] private float _landRadius = 0.6f;
    [Tooltip("How far the feet may be above the stack point and still count as landing.")]
    [SerializeField] private float _landHeightAbove = 0.4f;
    [Tooltip("How far the feet may be below the stack point and still count as landing.")]
    [SerializeField] private float _landHeightBelow = 0.2f;

    [Header("Carrier")]
    [Tooltip("Speed multiplier for the bottom sheep while it carries a rider (1 = no slowdown).")]
    [SerializeField, Range(0.1f, 1f)] private float _carrierSpeedMultiplier = 0.6f;

    // Server-authoritative: the sheep this sheep is standing on (null if none).
    [SerializeField] private SyncVar<SheepStack> _carrier = new();

    // Server-authoritative: the sheep currently standing on this sheep (null if none).
    [SerializeField] private SyncVar<SheepStack> _rider = new();

    public event Action<bool> OnMountedChanged; // everyone

    public bool IsMounted => Carrier != null;
    public bool HasRider => Rider != null;
    public Transform StackPoint => _stackPoint;

    // Applied by SheepMovement. Only the bottom sheep is slowed.
    public float SpeedMultiplier => HasRider ? _carrierSpeedMultiplier : 1f;

    public bool CanDismount => IsMounted && Time.time >= _mountedAt + _dismountGraceTime;

    private SheepMovement _movement;
    private NetworkTransform _netTransform;
    private float _nextRequestTime;
    private float _mountedAt;
    private bool _dismountPending;
    private bool _wasMounted;

    // All spawned sheep, used to find a sheep to land on (sheep do not collide with each other).
    private static readonly List<SheepStack> _instances = new();

    // Edit Mode tests cannot write SyncVars (PurrNet's Hasher is not registered there), so tests use these instead.
    private bool _useLocalState;
    private SheepStack _localCarrier;
    private SheepStack _localRider;

    // All reads and writes of the synced state go through these.
    private SheepStack Carrier
    {
        get => _useLocalState ? _localCarrier : _carrier.value;
        set
        {
            if (_useLocalState) _localCarrier = value;
            else _carrier.value = value;
        }
    }

    private SheepStack Rider
    {
        get => _useLocalState ? _localRider : _rider.value;
        set
        {
            if (_useLocalState) _localRider = value;
            else _rider.value = value;
        }
    }

    // Called by SheepMovement on the owner when the player moves/jumps while mounted.
    public void RequestDismount()
    {
        if (!isOwner || !CanDismount || _dismountPending) return;

        _dismountPending = true;
        DismountServer();
    }

    private void Awake()
    {
        _movement = GetComponent<SheepMovement>();
        _netTransform = GetComponent<NetworkTransform>();
    }

    protected override void OnSpawned(bool asServer)
    {
        base.OnSpawned(asServer);

        // "-=" first: a host receives OnSpawned twice and would otherwise subscribe twice.
        _carrier.onChanged -= HandleCarrierChanged;
        _carrier.onChanged += HandleCarrierChanged;

        // A host receives OnSpawned twice, so only register once.
        if (!_instances.Contains(this))
            _instances.Add(this);

        // Late joiners: onChanged does not fire for existing values.
        HandleCarrierChanged(Carrier);
    }

    protected override void OnDespawned(bool asServer)
    {
        if (asServer)
        {
            // This sheep is a rider: free the sheep below.
            ClearCarrierServer();

            // This sheep is a carrier: release the sheep on top.
            if (Rider != null)
                Rider.ClearCarrierServer();
        }

        _instances.Remove(this);
        _carrier.onChanged -= HandleCarrierChanged;
        base.OnDespawned(asServer);
    }

    // After all movement for the frame, so the carrier's position is up to date.
    private void LateUpdate()
    {
        if (!IsMounted) return;

        Transform point = Carrier.StackPoint;
        if (point == null) return;

        transform.SetPositionAndRotation(point.position, point.rotation);
    }

    // Mount by landing: only while airborne and falling, so walking into a sheep never mounts.
    private void Update()
    {
        if (!isOwner || IsMounted || HasRider || Time.time < _nextRequestTime) return;
        if (_movement.IsGrounded || _movement.VerticalSpeed > 0f) return;

        SheepStack target = FindLandingTarget(_instances);
        if (target == null) return;

        _nextRequestTime = Time.time + _requestCooldown;
        MountServer(target);
    }

    [ServerRpc(requireOwnership: true)]
    private void MountServer(SheepStack target)
    {
        TryMount(target);
    }

    // Server-side mount: validates and links both sheep.
    internal bool TryMount(SheepStack target)
    {
        if (!CanMount(target)) return false;

        target.Rider = this;
        Carrier = target;
        return true;
    }

    [ServerRpc(requireOwnership: true)]
    private void DismountServer()
    {
        ClearCarrierServer();
    }

    internal bool CanMount(SheepStack target)
    {
        if (target == null || target == this) return false;

        // Max stack height 2: neither sheep may be part of a stack already.
        if (IsMounted || HasRider) return false;
        if (target.IsMounted || target.HasRider) return false;

        Vector3 delta = target.StackPoint.position - transform.position;
        if (Mathf.Abs(delta.y) > _maxHeightDifference) return false;

        delta.y = 0f;
        return delta.sqrMagnitude <= _maxMountDistance * _maxMountDistance;
    }

    internal void ClearCarrierServer()
    {
        if (Carrier == null) return;

        Carrier.Rider = null;
        Carrier = null;
    }

    // Finds a sheep whose stack point this sheep's feet are touching (feet at stack point height, within the radius).
    internal SheepStack FindLandingTarget(IReadOnlyList<SheepStack> candidates)
    {
        Vector3 feet = transform.position;

        for (int i = 0; i < candidates.Count; i++)
        {
            SheepStack other = candidates[i];
            if (other == null || other == this || other.IsMounted || other.HasRider) continue;

            Vector3 delta = feet - other.StackPoint.position;
            if (delta.y < -_landHeightBelow || delta.y > _landHeightAbove) continue;

            delta.y = 0f;
            if (delta.sqrMagnitude <= _landRadius * _landRadius)
                return other;
        }

        return null;
    }

    private void HandleCarrierChanged(SheepStack carrier)
    {
        bool mounted = carrier != null;

        if (mounted) _mountedAt = Time.time;
        _dismountPending = false;

        // Block instantly re-mounting the sheep we just left.
        if (!mounted && _wasMounted)
            _nextRequestTime = Time.time + _remountLockTime;
        _wasMounted = mounted;

        if (_netTransform != null) _netTransform.enabled = !mounted;

        if (isOwner)
            _movement.SetMounted(mounted);

        OnMountedChanged?.Invoke(mounted);
    }

    // ---- Unit Test Helpers ----
    internal void SetStackPointForTest(Transform point) => _stackPoint = point;
    internal void SetCarrierSpeedMultiplierForTest(float multiplier) => _carrierSpeedMultiplier = multiplier;
    internal void SetMountedAtForTest(float time) => _mountedAt = time;

    // Switches this sheep to plain fields instead of SyncVars. Call before any state change in Edit Mode tests.
    internal void UseLocalStateForTest() => _useLocalState = true;

    internal void SetStateForTest(SheepStack carrier, SheepStack rider)
    {
        _useLocalState = true;
        Carrier = carrier;
        Rider = rider;
    }
}