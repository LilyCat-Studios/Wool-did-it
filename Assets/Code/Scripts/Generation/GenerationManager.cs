using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using Random = UnityEngine.Random;

public class GenerationManager : MonoBehaviour
{
    private Node[] _nodes;
    // private NodePath[] _paths;

    private Node _bodyLocation;

    [SerializeField] private int minPathLength;
    [SerializeField] private int maxPathLength;

    private void Start()
    {
        _nodes = FindObjectsByType<Node>(FindObjectsSortMode.None);
        // _paths = FindObjectsByType<NodePath>(FindObjectsSortMode.None);

        _bodyLocation = _nodes[Random.Range(0, _nodes.Length)];

        if ( /* Random.Range(0, 1) == 0 */ true)
        {
            GeneratePathFromStart(_bodyLocation);
        }
        else
        {
            GeneratePathFromMiddle(_bodyLocation);
        }
    }

    private void GeneratePathFromStart(Node startLocation)
    {
        int pathLength = Random.Range(minPathLength, maxPathLength);

        Node destination =
            FindValidPaths(startLocation, pathLength)[Random.Range(0, maxPathLength)];

        List<List<Node>> possiblePaths = FindPossiblePaths(startLocation, destination, pathLength);

        List<Node> path = possiblePaths[Random.Range(0, possiblePaths.Count)];

        //TODO Remove debug checks
        foreach (Node n in _nodes)
        {
            n.GetComponentInChildren<MeshRenderer>().material.color = Color.gray;
        }

        foreach (Node n in path)
        {
            n.GetComponentInChildren<MeshRenderer>().material.color = Color.green;
        }

        startLocation.GetComponentInChildren<MeshRenderer>().material.color = Color.blue;
        destination.GetComponentInChildren<MeshRenderer>().material.color = Color.red;
    }

    // /// <summary>
    // /// Returns possible paths from a start location to a destination
    // /// </summary>
    // /// <param name="startLocation">Node that is the start location of the path</param>
    // /// <param name="destination">Node that is the destination of the path</param>
    // /// <param name="pathLength">Int that is the length of the path</param>
    // /// <returns></returns>
    // private List<List<Node>> FindPossiblePaths(Node startLocation, Node destination, int pathLength)
    // {
    //     var allPaths = new List<List<Node>>();
    //     var currentPath = new List<Node> { startLocation };
    //     var visited = new List<Node> { startLocation };
    //
    //     RecursivePathSearch(startLocation, destination, pathLength, currentPath, visited, allPaths);
    //     return allPaths;
    // }

    /// <summary>
    /// Returns possible paths from a start location to a destination through a specified Node  
    /// </summary>
    /// <param name="startLocation">Node that is the start location of the path</param>
    /// <param name="destination">Node that is the destination of the path</param>
    /// <param name="pathLength">Int that is the length of the path</param>
    /// <param name="waypoints">Node the path has to go through</param>
    /// <returns></returns>
    private List<List<Node>> FindPossiblePaths(Node startLocation, Node destination, int pathLength,
        List<Node> waypoints)
    {
        var allPaths = new List<List<Node>>();
        var currentPath = new List<Node> { startLocation };
        var visited = new List<Node> { startLocation };

        RecursivePathSearch(startLocation, destination, pathLength, currentPath, visited, allPaths, waypoints);
        return allPaths;
    }

    private void RecursivePathSearch(Node current, Node destination, int remainingSteps, List<Node> currentPath,
        List<Node> visited, List<List<Node>> allPaths, List<Node> waypoints)
    {
        if (remainingSteps == 0)
        {
            if (current == destination)
            {
                if (CheckWaypoints(currentPath, waypoints))
                {
                    allPaths.Add(new List<Node>(currentPath));
                }
            }

            return;
        }

        foreach (Node neighbor in current.connectedPaths)
        {
            if (visited.Contains(neighbor))
            {
                continue;
            }

            currentPath.Add(neighbor);
            visited.Add(neighbor);

            RecursivePathSearch(neighbor, destination, remainingSteps - 1, currentPath, visited, allPaths, waypoints);

            currentPath.RemoveAt(currentPath.Count - 1);
            visited.Remove(neighbor);
        }
    }

    private bool CheckWaypoints(List<Node> currentPath, List<Node> waypoints)
    {
        return waypoints.All(currentPath.Contains);
    }

    private void GeneratePathFromMiddle(Node startLocation)
    {
        Debug.Log(startLocation.connectedPaths.Length);
    }

    /// <summary>
    /// Returns the end nodes of all possible paths calculated from the starting location.
    /// </summary>
    /// <param name="startLocation"> Node the algorithm starts from </param>
    /// <param name="pathLength"> Int that defines the length of the path </param>
    private List<Node> FindValidPaths(Node startLocation, int pathLength)
    {
        Queue<(Node, int)> queue = new Queue<(Node, int)>();
        List<Node> exploredNodes = new List<Node>();
        List<Node> reachableNodes = new List<Node>();

        queue.Enqueue((startLocation, 0));
        exploredNodes.Add(startLocation);

        while (queue.Count > 0)
        {
            (Node currentNode, int steps) = queue.Dequeue();

            if (steps == pathLength)
            {
                reachableNodes.Add(currentNode);
            }

            if (steps < pathLength)
            {
                foreach (Node node in currentNode.connectedPaths)
                {
                    if (exploredNodes.Contains(node)) continue;
                    queue.Enqueue((node, steps + 1));
                }
            }
        }

        //Debug check
        foreach (Node n in reachableNodes)
        {
            n.GetComponentInChildren<MeshRenderer>().material.color = Color.red;
            startLocation.GetComponentInChildren<MeshRenderer>().material.color = Color.blue;
        }

        return reachableNodes;
    }
}