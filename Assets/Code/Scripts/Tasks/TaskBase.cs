using System;
using PurrNet;
using UnityEngine;

public abstract class TaskBase : NetworkBehaviour
{
    [SerializeField] private TaskData _definition;

    // Fired on the server AND every client, so each player's audio emitter can plays the voiceline locally.
    public event Action<TaskBase> OnBecameChaotic;

    private readonly SyncVar<bool> _isChaotic = new();
    private readonly SyncList<PlayerID> _completedBy = new();

    private float _interval;
    private double _dueTime;

    public TaskData Definition => _definition;
    public bool IsChaotic => _isChaotic.value;
    public int Points => _definition.points;

    [ServerRpc(requireOwnership: false)]
    public void CompleteServerRpc(RPCInfo info = default)
    {
        _completedBy.Add(info.sender);

        _dueTime = Time.timeAsDouble + _interval;
        _isChaotic.value = false;
        enabled = true; // Restart the timer
    }

    protected virtual void Awake()
    {
        _interval = _definition.intervalSeconds;
        enabled = false; // Update stays off until the server starts the timer.
    }

    protected override void OnSpawned()
    {
        _isChaotic.onChanged += OnChaoticChanged;

        if (isServer)
        {
            _dueTime = Time.timeAsDouble + _interval;
            enabled = true; // Server starts the timer
        }
    }

    protected override void OnDespawned()
    {
        _isChaotic.onChanged -= OnChaoticChanged;
    }

    // Server only. A double comparison per frame and the component disables itself once its chaotic.
    private void Update()
    {
        if (Time.timeAsDouble < _dueTime) return;

        _isChaotic.value = true;
        enabled = false;
    }

    private void OnChaoticChanged(bool chaotic)
    {
        if (chaotic)
            OnBecameChaotic?.Invoke(this);
    }
}
