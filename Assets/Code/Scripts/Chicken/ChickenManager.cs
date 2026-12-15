using System;
using UnityEngine;

public class ChickenManager : MonoBehaviour
{
    [Header("Task")] [SerializeField] private TaskBase _taskBase;

    [Header("Chickens")] [SerializeField] private GameObject[] _chickens;

    private void Awake()
    {
        _taskBase.OnBecameChaotic += StartRoaming;
    }

    private void StartRoaming(TaskBase obj)
    {
        Debug.Log("StartRoaming:");
        throw new NotImplementedException();
    }
}