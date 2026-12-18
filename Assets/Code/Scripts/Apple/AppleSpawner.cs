using PurrNet;
using UnityEngine;

public class AppleSpawner : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject _applePrefab;
    [SerializeField] private Transform _appleSpawnPoint;
    [SerializeField] private AppleManager _appleManager;

    [Header("Apple Settings")]
    [SerializeField] private float _appleSpawnInterval = 10f;

    private float _appleSpawnTimer;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (_appleSpawnInterval <= 0f)
            return;

        _appleSpawnTimer += Time.deltaTime;

        if (_appleSpawnTimer >= _appleSpawnInterval)
        {
            _appleSpawnTimer = 0f;
            if (_appleManager.RequestSpawnApple())
            {
                SpawnApple();
            }
        }
    }
    
    private void SpawnApple()
    {
        if (!_applePrefab || !_appleSpawnPoint || !_appleManager)
        {
            Debug.LogError($"Missing reference on AppleSpawner: {gameObject.name}");
            return;
        }
        
        // add small random offset to the spawn position
        Vector3 randomOffset = new Vector3(
            Random.Range(-0.1f, 0.1f),
            0f,
            Random.Range(-0.1f, 0.1f)
        );

        GameObject appleObject = Instantiate(
            _applePrefab,
            _appleSpawnPoint.position + randomOffset,
            _appleSpawnPoint.rotation
        );

        Apple apple = appleObject.GetComponent<Apple>();

        if (!apple)
        {
            Debug.LogError("Apple prefab is missing the Apple component!");
            Destroy(appleObject);
            return;
        }

        apple.Initialize(_appleManager);
    }
    
}
