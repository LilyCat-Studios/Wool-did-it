using System.Collections;
using UnityEngine;

public static class NetworkTestCleanup
{
    public static IEnumerator StopNetwork()
    {
        PurrNet.NetworkManager networkManager = Object.FindAnyObjectByType<PurrNet.NetworkManager>();
        if (networkManager != null)
        {
            networkManager.StopClient();
            networkManager.StopServer();
            Object.Destroy(networkManager.gameObject);
        }

        // Process a few frames to ensure PurrNet shutdown fully
        yield return null;
        yield return null;
        yield return null;
    }
}