using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using PurrNet;
using PurrNet.EOSTransport;
using PurrNet.Transports;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class TransportSwitcherTests
{
    private const float _timeoutSeconds = 3f;

    private GameObject _networkObject;
    private NetworkRules _networkRules;
    private NetworkManager _networkManager;

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return NetworkTestCleanup.StopNetwork();

        if (_networkObject != null)
            Object.Destroy(_networkObject);

        if (_networkRules != null)
            Object.Destroy(_networkRules);

        yield return null;
    }

    [UnityTest]
    public IEnumerator ClientDisconnect_WaitsForCleanup_ThenStartsLocalHost()
    {
        _networkRules = ScriptableObject.CreateInstance<NetworkRules>();
        _networkObject = new GameObject("TransportSwitcher test");
        _networkObject.SetActive(false);

        TransportSwitcher switcher = _networkObject.AddComponent<TransportSwitcher>();
        _networkManager = _networkObject.GetComponent<NetworkManager>();
        LocalTransport localTransport = _networkObject.GetComponent<LocalTransport>();
        EOSTransport eosTransport = _networkObject.GetComponent<EOSTransport>();

        Assert.NotNull(_networkManager);
        Assert.NotNull(localTransport);
        Assert.NotNull(eosTransport);

        SetPrivateField(_networkManager, "_networkRules", _networkRules);
        SetPrivateField(_networkManager, "_transport", eosTransport);
        SetPrivateEnumField(_networkManager, "_startServerFlags", 0);
        SetPrivateEnumField(_networkManager, "_startClientFlags", 0);

        _networkObject.SetActive(true);
        yield return null;

        switcher.OnDisconnected += switcher.StartOffline;
        bool disconnectedRaised = false;
        switcher.OnDisconnected += () => disconnectedRaised = true;

        InvokeClientStateHandler(switcher, ConnectionState.Connected);
        SetPrivateField(switcher, "_isSwitching", true);
        InvokeClientStateHandler(switcher, ConnectionState.Disconnected);
        Assert.IsFalse(disconnectedRaised,
            "An intentional transport shutdown was reported as a remote disconnect.");

        SetPrivateField(switcher, "_isSwitching", false);
        InvokeClientStateHandler(switcher, ConnectionState.Connected);
        InvokeClientStateHandler(switcher, ConnectionState.Disconnected);

        // PurrNet sets this after raising the disconnect event.
        SetPrivateField(_networkManager, "_isCleaningClient", true);
        Assert.AreEqual(ConnectionState.Disconnecting, _networkManager.clientState);

        // Hold cleanup pending so the switcher must wait, not just pass because
        // PurrNet happened to finish cleanup during the next frame.
        _networkManager.enabled = false;
        yield return null;

        Assert.AreSame(eosTransport, _networkManager.transport,
            "Transport changed before PurrNet finished disconnect cleanup.");
        Assert.IsFalse(_networkManager.isServer,
            "The local host started before disconnect cleanup finished.");

        SetPrivateField(_networkManager, "_isCleaningClient", false);
        _networkManager.enabled = true;

        float deadline = Time.realtimeSinceStartup + _timeoutSeconds;
        while ((!_networkManager.isServer ||
                !_networkManager.isClient ||
                _networkManager.transport != localTransport) &&
               Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.AreSame(localTransport, _networkManager.transport);
        Assert.IsTrue(_networkManager.isServer, "The local server did not start.");
        Assert.IsTrue(_networkManager.isClient, "The local host client did not start.");
        Assert.AreEqual(ConnectionState.Connected, _networkManager.serverState);
        Assert.AreEqual(ConnectionState.Connected, _networkManager.clientState);
    }

    private static void InvokeClientStateHandler(TransportSwitcher switcher, ConnectionState state)
    {
        MethodInfo handler = typeof(TransportSwitcher).GetMethod(
            "HandleClientConnectionState",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(handler);
        handler.Invoke(switcher, new object[] { state });
    }

    private static void SetPrivateEnumField(object target, string fieldName, int value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        field.SetValue(target, Enum.ToObject(field.FieldType, value));
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        field.SetValue(target, value);
    }
}
