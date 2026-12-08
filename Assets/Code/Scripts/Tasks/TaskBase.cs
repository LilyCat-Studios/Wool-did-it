using System;
using PurrNet;
using UnityEngine;

// Server-authoritative task base for PurrNet (host acts as the server in P2P).
// Design goals: zero per-frame cost on clients, near-zero on the server, no allocations at runtime.
public abstract class TaskBase : NetworkBehaviour
{
    [SerializeField] private TaskData _definition;

    // Fired on the server AND every client, so each player's audio emitter plays the voiceline locally.
    public event Action<TaskBase> OnBecameChaotic;

    // Synced state. Only changes are sent over the network (event driven, nothing per frame).
    private readonly SyncVar<bool> _isChaotic = new(false);
    private readonly SyncList<PlayerID> _completedBy = new();

    // Cached so we never touch the ScriptableObject in hot paths.
    private float _interval;
    private int _points;

    // Server only: when the task becomes chaotic.
    private double _dueTime;

    public TaskData Definition => _definition;
    public bool IsChaotic => _isChaotic.value;

    // Any client (or the host) calls this. The server validates and uses the real sender,
    // so a client can't complete the task on behalf of someone else.
    [ServerRpc(requireOwnership: false)]
    public void CompleteServerRpc(RPCInfo info = default)
    {
        _completedBy.Add(info.sender);

        _dueTime = Time.timeAsDouble + _interval;
        _isChaotic.value = false;
        enabled = true; // restart the server timer
    }

    protected virtual void Awake()
    {
        _interval = _definition.intervalSeconds;
        _points = _definition.points;
        enabled = false; // Update stays off until the server starts the timer.
    }

    protected override void OnSpawned()
    {
        _isChaotic.onChanged += OnChaoticChanged;

        if (isServer)
        {
            _dueTime = Time.timeAsDouble + _interval;
            enabled = true; // server starts the timer
        }
    }

    protected override void OnDespawned()
    {
        _isChaotic.onChanged -= OnChaoticChanged;
    }

    // Server only. A single double comparison per frame, and the component disables itself once chaotic.
    private void Update()
    {
        if (Time.timeAsDouble < _dueTime) return;

        _isChaotic.value = true; // syncs to everyone, triggers the voiceline via OnChaoticChanged
        enabled = false;
    }

    private void OnChaoticChanged(bool chaotic)
    {
        if (chaotic)
            OnBecameChaotic?.Invoke(this);
    }
}