using UnityEngine;
using UnityEngine.Serialization;

public class EggManager : MonoBehaviour
{
    [Header("Chicken Settings")]
    [SerializeField] private float _angerRadius = 10f;
    
    [FormerlySerializedAs("_maxEggCount")]
    [Header("Egg Settings")]
    [SerializeField] private int _maxActiveEggCount = 20;
    
    public int ActiveEggCount => _activeEggCount;
    public int TotalEggCount => _totalEggCount;
    
    private int _activeEggCount;
    private int _totalEggCount;
    

    public void RegisterEgg()
    {
        if (_activeEggCount >= _maxActiveEggCount)
        {
            return;
        }
        
        _activeEggCount++;
        _totalEggCount++;

        Debug.Log($"Active eggs: {_activeEggCount} | Total laid: {_totalEggCount}");
    }

    public void HandleEggStepped(Vector3 eggPosition, Transform player)
    {
        if (!player)
            return;

        if (_activeEggCount > 0)
            _activeEggCount--;

        Debug.Log($"Active eggs: {_activeEggCount}");

        ChickenAI[] chickens = FindObjectsByType<ChickenAI>(FindObjectsSortMode.None);

        foreach (ChickenAI chicken in chickens)
        {
            float distance = Vector3.Distance(
                eggPosition,
                chicken.transform.position
            );

            if (distance <= _angerRadius)
            {
                chicken.BecomeAngry(player);
            }
        }
    }
}