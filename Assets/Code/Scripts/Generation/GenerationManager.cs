using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

public class GenerationManager : MonoBehaviour
{
    private Node[] _nodes;

    private Node _bodyLocation;

    [SerializeField] private int minPathLength;
    [SerializeField] private int maxPathLength;

    private void Start()
    {
        _nodes = FindObjectsByType<Node>(FindObjectsSortMode.None);

        _bodyLocation = _nodes[Random.Range(0, _nodes.Length)];

        // Generate Killer Path
        GeneratePathFromStart(_nodes[Random.Range(0, _nodes.Length)], Color.red, _bodyLocation);

        // Generate Suspect Paths
        GeneratePathFromStart(_bodyLocation, Color.yellow, _bodyLocation);
        GeneratePathFromStart(_nodes[Random.Range(0, _nodes.Length)], Color.purple, _bodyLocation);

        // GeneratePathFromStart(_nodes[Random.Range(0, _nodes.Length)], Color.orange);
        // GeneratePathFromStart(_nodes[Random.Range(0, _nodes.Length)], Color.darkGreen);
    }

    private void GeneratePathFromStart(Node startLocation, Color color, Node waypoint)
    {
        int pathLength = Random.Range(minPathLength, maxPathLength);

        Node destination =
            FindValidPaths(startLocation, pathLength)[Random.Range(0, maxPathLength)];

        List<List<Node>> possiblePaths = FindPossiblePaths(startLocation, destination, pathLength, waypoint);

        List<Node> path = possiblePaths[Random.Range(0, possiblePaths.Count)];

        //TODO Remove debug checks
        // foreach (Node n in _nodes)
        // {
        //     n.GetComponentInChildren<MeshRenderer>().material.color = Color.gray;
        // }

        foreach (Node n in path)
        {
            n.GetComponentInChildren<MeshRenderer>().material.color = color;
        }

        // startLocation.GetComponentInChildren<MeshRenderer>().material.color = Color.blue;
        // destination.GetComponentInChildren<MeshRenderer>().material.color = Color.red;
    }

    private void GeneratePathFromStart(Node startLocation, Color color, List<Node> waypoints)
    {
        int pathLength = Random.Range(minPathLength, maxPathLength);

        Node destination =
            FindValidPaths(startLocation, pathLength)[Random.Range(0, maxPathLength)];

        List<List<Node>> possiblePaths = FindPossiblePaths(startLocation, destination, pathLength, waypoints);

        List<Node> path = possiblePaths[Random.Range(0, possiblePaths.Count)];

        //TODO Remove debug checks
        // foreach (Node n in _nodes)
        // {
        //     n.GetComponentInChildren<MeshRenderer>().material.color = Color.gray;
        // }

        foreach (Node n in path)
        {
            n.GetComponentInChildren<MeshRenderer>().material.color = color;
        }

        // startLocation.GetComponentInChildren<MeshRenderer>().material.color = Color.blue;
        // destination.GetComponentInChildren<MeshRenderer>().material.color = Color.red;
    }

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
        List<List<Node>> allPaths = new List<List<Node>>();
        List<Node> currentPath = new List<Node> { startLocation };
        List<Node> visited = new List<Node> { startLocation };

        RecursivePathSearch(startLocation, destination, pathLength, currentPath, visited, allPaths, waypoints);
        return allPaths;
    }

    private List<List<Node>> FindPossiblePaths(Node startLocation, Node destination, int pathLength, Node waypoint)
    {
        List<List<Node>> allPaths = new List<List<Node>>();
        List<Node> currentPath = new List<Node> { startLocation };
        List<Node> visited = new List<Node> { startLocation };

        RecursivePathSearch(startLocation, destination, pathLength, currentPath, visited, allPaths, waypoint);
        return allPaths;
    }


    private void RecursivePathSearch(Node current, Node destination, int remainingSteps, List<Node> currentPath,
        List<Node> visited, List<List<Node>> allPaths, List<Node> waypoints)
    {
        if (remainingSteps == 0)
        {
            if (current != destination) return;
            if (waypoints.All(currentPath.Contains) || waypoints.Count == 0)
            {
                allPaths.Add(new List<Node>(currentPath));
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

    private void RecursivePathSearch(Node current, Node destination, int remainingSteps, List<Node> currentPath,
        List<Node> visited, List<List<Node>> allPaths, Node waypoint)
    {
        if (remainingSteps == 0)
        {
            if (current != destination) return;
            if (currentPath.Contains(waypoint) || waypoint is null)
            {
                allPaths.Add(new List<Node>(currentPath));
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

            RecursivePathSearch(neighbor, destination, remainingSteps - 1, currentPath, visited, allPaths, waypoint);

            currentPath.RemoveAt(currentPath.Count - 1);
            visited.Remove(neighbor);
        }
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

            if (steps >= pathLength) continue;
            foreach (Node node in currentNode.connectedPaths)
            {
                if (exploredNodes.Contains(node)) continue;
                queue.Enqueue((node, steps + 1));
            }
        }

        //TODO Remove debug check
        // foreach (Node n in reachableNodes)
        // {
        //     n.GetComponentInChildren<MeshRenderer>().material.color = Color.red;
        //     startLocation.GetComponentInChildren<MeshRenderer>().material.color = Color.blue;
        // }

        return reachableNodes;
    }
}