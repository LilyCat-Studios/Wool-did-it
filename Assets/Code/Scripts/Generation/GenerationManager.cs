using System.Collections.Generic;
using System.Linq;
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
        List<Node> validStartNodes = FindValidStartNodes(5, new List<Node>() { _bodyLocation });
        GeneratePathFromStart(validStartNodes[Random.Range(0, validStartNodes.Count) - 1], Color.darkRed,
            new List<Node>() { _bodyLocation });

        // Generate Suspect Paths
        // GeneratePathFromStart(_bodyLocation, Color.yellow, new List<Node>() { _bodyLocation });
        // GeneratePathFromStart(_nodes[Random.Range(0, _nodes.Length)], Color.purple, new List<Node>() { _bodyLocation });
    }

    /// <summary>
    /// Generate a path with a specific Node as the start position.
    /// </summary>
    /// <param name="startLocation">Node the path will start from</param>
    /// <param name="color">Color of the path</param>
    /// <param name="waypoints">Node(s) the path must pass through</param>
    private void GeneratePathFromStart(Node startLocation, Color color, List<Node> waypoints)
    {
        int pathLength = Random.Range(minPathLength, maxPathLength);

        List<List<Node>> possiblePaths = FindPossiblePaths(startLocation, pathLength, waypoints);

        List<Node> path = possiblePaths[Random.Range(0, possiblePaths.Count - 1)];

        foreach (Node n in path)
        {
            n.GetComponentInChildren<MeshRenderer>().material.color = color;
        }

        startLocation.GetComponentInChildren<MeshRenderer>().material.color = Color.blue;
        path[^1].GetComponentInChildren<MeshRenderer>().material.color = Color.red;
    }

    /// <summary>
    /// Generate a path with a specific Node as the middle (WIP).
    /// </summary>
    /// <param name="middleLocation">Node that will be in the middle of the path</param>
    /// <param name="color">Color of the path</param>
    /// <param name="waypoints">Node(s) the path must pass through</param>
    private void GeneratePathFromMiddle(Node middleLocation, Color color, List<Node> waypoints)
    {
        int pathLength = Random.Range(minPathLength, maxPathLength);
        int directionLength = Random.Range(0, pathLength - 1);
        int otherDirectionLength = pathLength - directionLength;

        Node destination = FindReachableEndNodes(middleLocation, directionLength)[Random.Range(0, maxPathLength)];
        Node otherDestination =
            FindReachableEndNodes(middleLocation, otherDirectionLength)[Random.Range(0, maxPathLength)];

        List<List<Node>> possiblePaths = FindPossiblePaths(middleLocation, directionLength, waypoints);
        List<List<Node>> otherPossiblePaths =
            FindPossiblePaths(middleLocation, otherDirectionLength, waypoints);

        List<Node> path = possiblePaths[Random.Range(0, possiblePaths.Count)];
        List<Node> otherPath = otherPossiblePaths[Random.Range(0, otherPossiblePaths.Count)];
    }

    /// <summary>
    /// Returns possible paths from a start location to a destination through a specified Node.
    /// </summary>
    /// <param name="startLocation">Node that is the start location of the path</param>
    /// <param name="pathLength">Int that is the length of the path</param>
    /// <param name="waypoints">Node(s) the path has to go through</param>
    /// <returns></returns>
    private List<List<Node>> FindPossiblePaths(Node startLocation, int pathLength,
        List<Node> waypoints)
    {
        List<List<Node>> allPaths = new List<List<Node>>();
        List<Node> currentPath = new List<Node> { startLocation };
        List<Node> visited = new List<Node> { startLocation };

        RecursivePathSearch(startLocation, pathLength, currentPath, visited, allPaths, waypoints);

        if (allPaths.Count == 0) Debug.Log("No paths found.");

        return allPaths;
    }

    /// <summary>
    /// Recursively search through the Node graph for valid paths.
    /// </summary>
    /// <param name="current">Node being checked</param>
    /// <param name="remainingSteps">Int counting the remaining length of the path</param>
    /// <param name="currentPath">List&lt;Node&gt; of Nodes that are part of the current path</param>
    /// <param name="visited">List&lt;Node&gt; of every Node that has been checked</param>
    /// <param name="allPaths">List&lt;List&lt;Node&gt;&gt; that valid paths will be added to</param>
    /// <param name="waypoints">List&lt;Node&gt; of Nodes a valid path must pass through</param>
    private void RecursivePathSearch(Node current, int remainingSteps, List<Node> currentPath,
        List<Node> visited, List<List<Node>> allPaths, List<Node> waypoints)
    {
        if (remainingSteps == 0)
        {
            if (CheckWaypoints(currentPath, waypoints) || waypoints.Count == 0)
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

            RecursivePathSearch(neighbor, remainingSteps - 1, currentPath, visited, allPaths, waypoints);

            currentPath.RemoveAt(currentPath.Count - 1);
            visited.Remove(neighbor);
        }
    }

    /// <summary>
    /// Returns the end nodes of all possible paths calculated from the starting location.
    /// </summary>
    /// <param name="startLocation"> Node the algorithm starts from </param>
    /// <param name="pathLength"> Int that defines the length of the path </param>
    private List<Node> FindReachableEndNodes(Node startLocation, int pathLength)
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

        return reachableNodes;
    }

    /// <summary>
    /// Check if every waypoint the path should go through is reached by the path.
    /// </summary>
    /// <param name="currentPath">List&lt;Node&gt; containing the Nodes to be checked</param>
    /// <param name="waypoints">List&lt;Node&gt; containing the waypoints to be checked against</param>
    /// <returns>true if all waypoints are in the currentPath</returns>
    private bool CheckWaypoints(List<Node> currentPath, List<Node> waypoints)
    {
        return waypoints.All(currentPath.Contains);
    }

    private List<Node> FindValidStartNodes(int pathLength, List<Node> waypoints)
    {
        List<Node> reachableNodes = new List<Node>();

        foreach (Node node in waypoints)
        {
            Queue<(Node, int)> queue = new Queue<(Node, int)>();
            List<Node> exploredNodes = new List<Node>();

            queue.Enqueue((node, 0));
            exploredNodes.Add(node);

            while (queue.Count > 0)
            {
                (Node currentNode, int steps) = queue.Dequeue();

                if (steps <= pathLength)
                {
                    reachableNodes.Add(currentNode);
                }

                if (steps >= pathLength) continue;
                foreach (Node node2 in currentNode.connectedPaths)
                {
                    if (exploredNodes.Contains(node2)) continue;
                    queue.Enqueue((node2, steps + 1));
                }
            }
        }

        return reachableNodes;
    }
}