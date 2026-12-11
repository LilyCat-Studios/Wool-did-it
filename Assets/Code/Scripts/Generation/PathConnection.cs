using System.Collections.Generic;
using UnityEngine;

public class PathConnection : MonoBehaviour
{
    [Header("Connected Nodes")]
    [SerializeField] private Node[] _connectedNodes;

    [Header("Clue Locations")]
    [SerializeField] private List<ClueLocation> _clueLocations = new();

    public IReadOnlyList<Node> ConnectedNodes => _connectedNodes;
    public IReadOnlyList<ClueLocation> ClueLocations => _clueLocations;
    
    
    public void AddClueLocation(ClueLocation clueLocation)
    {
        if (clueLocation == null)
            return;

        if (_clueLocations.Contains(clueLocation))
            return;

        _clueLocations.Add(clueLocation);
    }

    public void RemoveClueLocation(ClueLocation clueLocation)
    {
        if (clueLocation == null)
            return;

        _clueLocations.Remove(clueLocation);
    }
}
