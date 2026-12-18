using PurrNet;
using UnityEngine;

public class Apple : NetworkBehaviour
{
    private AppleManager _appleManager;

    public void Initialize(AppleManager appleManager)
    {
        _appleManager = appleManager;
    }
    
}
