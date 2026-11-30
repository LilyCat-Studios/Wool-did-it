using UnityEngine;

public class Node : MonoBehaviour
{
    [SerializeField] public Node[] connectedPaths;
    [SerializeField] private bool isBodyNode;
}