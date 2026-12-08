using System;
using System.IO;
using System.Text;
using UnityEngine;

public class PlayerPoints : MonoBehaviour
{
    public int CurrentPoints { get; private set; }
    public string PlayerId => _playerId;
    public bool IsInitialized => _isInitialized;

    public event Action<int> OnPointsChanged;

    private const int MinPoints = 0;
    private const int MaxPoints = 10000;

    private string _playerId;
    private bool _isInitialized;

    private string SavePath
    {
        get
        {
            string safeId = Convert.ToBase64String(
                Encoding.UTF8.GetBytes(_playerId))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

            return Path.Combine(
                Application.persistentDataPath,
                "PlayerPoints_" + safeId + ".json"
            );
        }
    }

    [Serializable]
    private class PointSaveData
    {
        public int Points;
    }

    public void Initialize(string playerId)
    {
        if (string.IsNullOrWhiteSpace(playerId))
        {
            Debug.LogError("Player ID cannot be empty.", this);
            return;
        }

        if (_isInitialized && _playerId == playerId)
            return;

        _playerId = playerId;
        _isInitialized = true;

        LoadPoints();
        OnPointsChanged?.Invoke(CurrentPoints);

        Debug.Log(
            $"Initialized points for player {playerId}. Balance: {CurrentPoints}"
        );
    }

    public bool TryAddPoints(int pointsToAdd)
    {
        if (!_isInitialized || pointsToAdd <= 0)
            return false;

        if ((long)CurrentPoints + pointsToAdd > MaxPoints)
            return false;

        int previousPoints = CurrentPoints;
        CurrentPoints += pointsToAdd;

        if (!SavePoints())
        {
            CurrentPoints = previousPoints;
            return false;
        }

        OnPointsChanged?.Invoke(CurrentPoints);
        return true;
    }

    public bool TrySpendPoints(int pointsToSpend)
    {
        if (!_isInitialized || pointsToSpend <= 0)
            return false;

        if (CurrentPoints - (long)pointsToSpend < MinPoints)
            return false;

        int previousPoints = CurrentPoints;
        CurrentPoints -= pointsToSpend;

        if (!SavePoints())
        {
            CurrentPoints = previousPoints;
            return false;
        }

        OnPointsChanged?.Invoke(CurrentPoints);
        return true;
    }

    private bool SavePoints()
    {
        PointSaveData data = new PointSaveData
        {
            Points = CurrentPoints
        };

        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SavePath, json);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Failed to save points: {exception.Message}",
                this
            );

            return false;
        }
    }

    private void LoadPoints()
    {
        if (!File.Exists(SavePath))
        {
            CurrentPoints = MinPoints;

            if (!SavePoints())
            {
                Debug.LogError(
                    "Failed to create initial PlayerPoints save file!",
                    this
                );
            }

            return;
        }

        try
        {
            string json = File.ReadAllText(SavePath);
            PointSaveData data = JsonUtility.FromJson<PointSaveData>(json);

            if (data == null)
            {
                CurrentPoints = MinPoints;
                SavePoints();
                return;
            }

            CurrentPoints = Mathf.Clamp(
                data.Points,
                MinPoints,
                MaxPoints
            );
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Failed to load points: {exception.Message}",
                this
            );

            CurrentPoints = MinPoints;
        }
    }
}
