using System;
using System.Collections;
using PurrNet;
using PurrNet.Transports;
using PurrNet.EOSTransport;
using UnityEngine;

[RequireComponent(typeof(NetworkManager))]
[RequireComponent(typeof(LocalTransport))]
[RequireComponent(typeof(EOSTransport))]
public class TransportSwitcher : MonoBehaviour
{
    [Header("References (Auto-Resolved)")]
    [SerializeField] private NetworkManager _networkManager;
    [SerializeField] private LocalTransport _localTransport;
    [SerializeField] private EOSTransport _eosTransport;

    [Header("Settings")]
    [SerializeField] private float _shutdownTimeoutSeconds = 5f;

    public event Action OnConnected;
    public event Action OnDisconnected;
    public event Action<string> OnConnectionFailed;

    private bool _isSwitching;
    private bool _wasConnected;

    public bool IsUsingEOS =>
        _networkManager != null &&
        _networkManager.transport == _eosTransport;

    private void Awake()
    {
        ResolveComponents();
    }

    private void Reset()
    {
        ResolveComponents();
    }

    private void ResolveComponents()
    {
        if (_networkManager == null)
            _networkManager = GetComponent<NetworkManager>();

        if (_localTransport == null)
            _localTransport = GetComponent<LocalTransport>();

        if (_eosTransport == null)
            _eosTransport = GetComponent<EOSTransport>();
    }

    private void OnEnable()
    {
        if (_networkManager == null) return;
        _networkManager.onClientConnectionState += HandleClientConnectionState;
        _networkManager.onServerConnectionState += HandleServerConnectionState;
    }

    private void OnDisable()
    {
        if (_networkManager == null) return;
        _networkManager.onClientConnectionState -= HandleClientConnectionState;
        _networkManager.onServerConnectionState -= HandleServerConnectionState;
    }

    public void StartOffline()
    {
        if (_isSwitching) return;
        StartCoroutine(SwitchToLocal());
    }

    public void StartEOSHost()
    {
        if (_isSwitching) return;
        StartCoroutine(SwitchToEOS(true, null));
    }

    public void StartEOSClient(string hostProductUserId)
    {
        if (_isSwitching || string.IsNullOrWhiteSpace(hostProductUserId)) return;
        StartCoroutine(SwitchToEOS(false, hostProductUserId));
    }

    public void StopNetworking()
    {
        if (_isSwitching) return;
        StartCoroutine(StopNetworkingRoutine());
    }

    private IEnumerator SwitchToLocal()
    {
        _isSwitching = true;

        yield return ShutdownAndWait();

        // Only change transport if it is actually different.
        // Avoid assigning the same transport while PurrNet is using it.
        if (_networkManager.transport != _localTransport)
        {
            _networkManager.transport = _localTransport;
        }

        // Don't start another host if one is already running.
        if (_networkManager.serverState == ConnectionState.Disconnected &&
            _networkManager.clientState == ConnectionState.Disconnected)
        {
            _networkManager.StartHost();
        }

        _isSwitching = false;
    }

    private IEnumerator SwitchToEOS(bool host, string hostPuid)
    {
        _isSwitching = true;
        yield return ShutdownAndWait();

        _eosTransport.remoteProductUserId = host ? null : hostPuid;
        _networkManager.transport = _eosTransport;

        if (host)
            _networkManager.StartHost();
        else
            _networkManager.StartClient();

        _isSwitching = false;
    }

    private IEnumerator StopNetworkingRoutine()
    {
        _isSwitching = true;
        yield return ShutdownAndWait();
        _isSwitching = false;
    }

    private IEnumerator ShutdownAndWait()
    {
        bool clientActive = _networkManager.clientState != ConnectionState.Disconnected;
        bool serverActive = _networkManager.serverState != ConnectionState.Disconnected;

        if (!clientActive && !serverActive)
            yield break;

        if (clientActive)
            _networkManager.StopClient();

        if (serverActive)
            _networkManager.StopServer();

        float elapsed = 0f;
        while (_networkManager.clientState != ConnectionState.Disconnected ||
               _networkManager.serverState != ConnectionState.Disconnected)
        {
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= _shutdownTimeoutSeconds)
            {
                Debug.LogWarning($"[TransportSwitcher] Network shutdown timed out after {_shutdownTimeoutSeconds}s.");
                break;
            }
            yield return null;
        }
    }

    private void HandleClientConnectionState(ConnectionState state)
    {
        if (state == ConnectionState.Connected)
        {
            _wasConnected = true;
            OnConnected?.Invoke();
        }
        else if (state == ConnectionState.Disconnected)
        {
            if (_wasConnected)
            {
                _wasConnected = false;
                OnDisconnected?.Invoke();
            }
            else if (!_isSwitching)
            {
                OnConnectionFailed?.Invoke("Client disconnected before establishing a connection.");
            }
        }
    }

    private void HandleServerConnectionState(ConnectionState state)
    {
        if (state == ConnectionState.Disconnected && !_isSwitching && !_wasConnected)
        {
            OnConnectionFailed?.Invoke("Server failed to start or shut down unexpectedly.");
        }
    }
}
