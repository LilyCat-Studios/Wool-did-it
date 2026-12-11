using System.Collections.Generic;
using UnityEngine;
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

        //Place Body
        _bodyLocation =
            _nodes
                [Random.Range(0, _nodes.Length)]; //Once the ClueLocation is implemented this randomization needs to be restricted to Nodes that can have a body

        // Generate Killer Path
        int pathLength = Random.Range(minPathLength, maxPathLength);
        List<Node> validStartNodes = FindValidStartNodes(pathLength, new List<Node>() { _bodyLocation });

        if (validStartNodes.Count == 0) return;
        GeneratePathFromStart(pathLength, validStartNodes[Random.Range(0, validStartNodes.Count)], Color.darkRed,
            new List<Node>() { _bodyLocation });

        // Generate Suspect Paths
        // GeneratePathFromStart(_bodyLocation, Color.yellow, new List<Node>() { _bodyLocation });
        // GeneratePathFromStart(_nodes[Random.Range(0, _nodes.Length)], Color.purple, new List<Node>() { _bodyLocation });
    }

    /// <summary>
    /// Generate a path with a specific Node as the start position.
    /// </summary>
    /// <param name="pathLength"></param>
    /// <param name="startLocation">Node the path will start from</param>
    /// <param name="color">Color of the path</param>
    /// <param name="waypoints">Node(s) the path must pass through</param>
    private void GeneratePathFromStart(int pathLength, Node startLocation, Color color, List<Node> waypoints)
    {
        List<Node> path = FindRandomPath(startLocation, pathLength, waypoints);
        if (path == null) return;

        foreach (Node n in path)
        {
            n.GetComponentInChildren<MeshRenderer>().material.color = color;
        }

        startLocation.GetComponentInChildren<MeshRenderer>().material.color = Color.blue;
        path[^1].GetComponentInChildren<MeshRenderer>().material.color = Color.red;
    }

    /// <summary>
    /// Returns possible paths from a start location to a destination through a specified Node.
    /// </summary>
    /// <param name="startLocation">Node that is the start location of the path</param>
    /// <param name="pathLength">Int that is the length of the path</param>
    /// <param name="waypoints">Node(s) the path has to go through</param>
    /// <returns></returns>
    private List<Node> FindRandomPath(Node startLocation, int pathLength, List<Node> waypoints)
    {
        List<Node> path = new List<Node> { startLocation };
        HashSet<Node> visited = new HashSet<Node> { startLocation };
        HashSet<Node> remainingWaypoints = new HashSet<Node>(waypoints);
        remainingWaypoints.Remove(startLocation);

        return TryExtendPath(startLocation, pathLength, path, visited, remainingWaypoints) ? path : null;
    }

    /// <summary>Randomized depth-first search that stops at the first valid path.</summary>
    private bool TryExtendPath(Node current, int remainingSteps, List<Node> path, HashSet<Node> visited,
        HashSet<Node> remainingWaypoints)
    {
        if (remainingSteps == 0)
        {
            return remainingWaypoints.Count == 0;
        }

        List<Node> neighbors = new List<Node>(current.connectedPaths);
        for (int i = neighbors.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (neighbors[i], neighbors[j]) = (neighbors[j], neighbors[i]);
        }

        foreach (Node neighbor in neighbors)
        {
            if (!visited.Add(neighbor)) continue;

            bool wasWaypoint = remainingWaypoints.Remove(neighbor);
            path.Add(neighbor);
            if (TryExtendPath(neighbor, remainingSteps - 1, path, visited, remainingWaypoints)) return true;

            visited.Remove(neighbor);
            path.RemoveAt(path.Count - 1);
            if (wasWaypoint) remainingWaypoints.Add(neighbor);
        }

        return false;
    }

    private List<Node> FindValidStartNodes(int pathLength, List<Node> waypoints)
    {
        HashSet<Node> startNodes = null;

        foreach (Node node in waypoints)
        {
            HashSet<Node> waypointStartNodes = new HashSet<Node>();
            Queue<(Node, int)> queue = new Queue<(Node, int)>();
            HashSet<Node> exploredNodes = new HashSet<Node> { node };

            queue.Enqueue((node, 0));

            while (queue.Count > 0)
            {
                (Node currentNode, int steps) = queue.Dequeue();

                if (steps > 0 && steps <= pathLength)
                {
                    waypointStartNodes.Add(currentNode);
                }

                if (steps >= pathLength) continue;
                foreach (Node node2 in currentNode.connectedPaths)
                {
                    if (!exploredNodes.Add(node2)) continue;
                    queue.Enqueue((node2, steps + 1));
                }
            }

            if (startNodes == null)
            {
                startNodes = waypointStartNodes;
            }
            else
            {
                startNodes.IntersectWith(waypointStartNodes);
            }
        }

        return startNodes == null ? new List<Node>() : new List<Node>(startNodes);
    }
}