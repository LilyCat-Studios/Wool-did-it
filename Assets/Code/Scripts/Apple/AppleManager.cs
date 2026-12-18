using UnityEngine;

public class AppleManager : MonoBehaviour
{
    
    [Header("Apple Settings")]
    [SerializeField] private int _maxAppleCount = 100;
    
    [Header("References")]
    [SerializeField] private GameManager _gameManager;
    
    private int _currentAppleCount = 0;
    
    public bool RequestSpawnApple()
    {
        if (_currentAppleCount >= _maxAppleCount)
            return false;

        _currentAppleCount++;
        Debug.Log($"Current apples: {_currentAppleCount}");
        return true;
    }
    
    public void DestroyApple()
    {
        if (_currentAppleCount > 0)
            _currentAppleCount--;
        
        _gameManager.RequestAppleRotted();

        Debug.Log($"Current apples: {_currentAppleCount}");
    }
}
