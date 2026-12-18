using System;
using UnityEngine;

[Serializable]
public class SessionSettings
{
    [Header("Task Settings")]
    [Min(1)]
    public float TaskTimeout = 60f;

    [Header("Chaos Settings")]
    [Min(0)]
    public float ChaosLevelThreshold = 100f;
    public float ChaosIncreasePerAppleRotted = 1f;

    [Header("Night Sheep & Weapons")]
    [Min(0)]
    public int NightSheepCount = 1;

    [Min(0)]
    public int WeaponCount = 5;

    [Header("Clue Settings")]
    [Min(0)]
    public int ClueCountPerSheepRoute = 10;

    [Header("Route Settings")]
    [Min(1)]
    public int MinimumRouteLength = 5;

    [Min(1)]
    public int MaximumRouteLength = 10;

    public void Validate()
    {
        TaskTimeout = Mathf.Max(1f, TaskTimeout);
        ChaosLevelThreshold = Mathf.Max(0f, ChaosLevelThreshold);

        NightSheepCount = Mathf.Max(0, NightSheepCount);
        WeaponCount = Mathf.Max(0, WeaponCount);
        ClueCountPerSheepRoute = Mathf.Max(0, ClueCountPerSheepRoute);

        MinimumRouteLength = Mathf.Max(1, MinimumRouteLength);
        MaximumRouteLength = Mathf.Max(MinimumRouteLength, MaximumRouteLength);
    }
}