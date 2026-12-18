using System;
using PurrNet;
using UnityEngine;

public class Apple : NetworkBehaviour
{
    
    [Header("Apple Settings")]
    [SerializeField] private float _appleBrownTime = 10f;
    [SerializeField] private float _appleDestroyTime = 20f;
    
    [Header("References")]
    [SerializeField] private GameObject _apple;
    [SerializeField] private GameObject _appleRotten;
    
    private AppleManager _appleManager;
    
    private float _appleRotTimer;
    private bool _isRotten = false;


    public void Initialize(AppleManager appleManager)
    {
        _appleManager = appleManager;
        
        if (_appleManager == null)
        {
            Debug.LogError("AppleManager reference is missing!");
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        _appleRotTimer += Time.deltaTime;

        if (!_isRotten && _appleRotTimer >= _appleBrownTime)
        {
            _isRotten = true;
            _apple.SetActive(false);
            _appleRotten.SetActive(true);
        }
        
        if (_appleRotTimer >= _appleDestroyTime)
        {
            DestroyApple();
        }
    }
    
    private void DestroyApple()
    {
        _appleManager.DestroyApple();
        Destroy(gameObject);
    }
}
