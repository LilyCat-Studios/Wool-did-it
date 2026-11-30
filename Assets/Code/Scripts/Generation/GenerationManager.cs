using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public class GenerationManager : MonoBehaviour
{
    private Node[] _nodes;
    private NodePath[] _paths;

    private Node _bodyLocation;

    [SerializeField] private int minPathLength;
    [SerializeField] private int maxPathLength;

    private void Start()
    {
        _nodes = FindObjectsByType<Node>(FindObjectsSortMode.None);
        _paths = FindObjectsByType<NodePath>(FindObjectsSortMode.None);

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
        FindValidPaths(startLocation, Random.Range(minPathLength, maxPathLength));
    }

    private void GeneratePathFromMiddle(Node startLocation)
    {
        Debug.Log(startLocation.connectedPaths.Length);
    }

    private void FindValidPaths(Node startLocation, int pathLength)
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
    }
}