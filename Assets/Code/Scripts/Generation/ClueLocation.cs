using System.Collections.Generic;
using Code.Scripts.Generation;
using UnityEngine;

public class ClueLocation : MonoBehaviour
{
    [Header("Path Connections")]
    [SerializeField] private List<PathConnection> _pathConnections = new();

    [Header("Supported Clues")]
    [SerializeField] private List<ClueType> _supportedClueTypes = new();

    [Header("Current Clue")]
    [SerializeField] private ClueType _currentClueType = ClueType.None;

    public IReadOnlyList<PathConnection> PathConnections => _pathConnections;
    public IReadOnlyList<ClueType> SupportedClueTypes => _supportedClueTypes;
    public ClueType CurrentClueType => _currentClueType;

    private void Awake()
    {
        foreach (PathConnection pathConnection in _pathConnections)
        {
            if (pathConnection != null)
                pathConnection.AddClueLocation(this);
        }
    }

    public bool SupportsClue(ClueType clueType)
    {
        return _supportedClueTypes.Contains(clueType);
    }

    public bool TrySetClue(ClueType clueType)
    {
        if (clueType == ClueType.None)
            return false;

        if (!SupportsClue(clueType))
            return false;

        _currentClueType = clueType;
        return true;
    }

    public void ClearClue()
    {
        _currentClueType = ClueType.None;
    }
}