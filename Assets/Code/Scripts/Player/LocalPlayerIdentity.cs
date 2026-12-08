using System;
using System.IO;
using UnityEngine;

public class LocalPlayerIdentity : MonoBehaviour
{
    [Serializable]
    private class PlayerIdentityData
    {
        public string PlayerId;
    }
    public static LocalPlayerIdentity Instance { get; private set; }

    public string PlayerId { get; private set; }
    
    private const string FileName = "PlayerIdentity.json";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadOrCreatePlayerId();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void LoadOrCreatePlayerId()
    {
        string path = Path.Combine(
            Application.persistentDataPath,
            FileName
        );

        if (File.Exists(path))
        {
            try
            {
                string json = File.ReadAllText(path);
                PlayerIdentityData data =
                    JsonUtility.FromJson<PlayerIdentityData>(json);

                if (data != null && !string.IsNullOrWhiteSpace(data.PlayerId))
                {
                    PlayerId = data.PlayerId;
                    Debug.Log($"Loaded Player ID: {PlayerId}");
                    return;
                }
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"Failed to load Player ID: {exception.Message}"
                );
            }
        }

        CreatePlayerId(path);
    }

    private void CreatePlayerId(string path)
    {
        PlayerId = Guid.NewGuid().ToString();

        PlayerIdentityData data = new PlayerIdentityData
        {
            PlayerId = PlayerId
        };

        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(path, json);

            Debug.Log($"Created new Player ID: {PlayerId}");
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Failed to save Player ID: {exception.Message}"
            );
        }
    }
}
