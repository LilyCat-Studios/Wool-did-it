using PurrNet;
using UnityEngine;
using UnityEngine.InputSystem;

public class TestHatAndMaterialSwitching : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private SheepCustomisationManager _customisationManager;
    [SerializeField] private SheepCustomisationUnlocks _customisationUnlocks;
    [SerializeField] private PlayerPoints _playerPoints;

    private void Update()
    {
        if (!isOwner)
            return;
        
        if (Keyboard.current == null)
            return;

        // Hat selection
        if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
            _customisationManager.NextHat();

        if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
            _customisationManager.PreviousHat();

        // Skin selection
        if (Keyboard.current.upArrowKey.wasPressedThisFrame)
            _customisationManager.NextSkin();

        if (Keyboard.current.downArrowKey.wasPressedThisFrame)
            _customisationManager.PreviousSkin();

        // Purchases
        if (Keyboard.current.hKey.wasPressedThisFrame)
            _customisationManager.BuySelectedHat();

        if (Keyboard.current.kKey.wasPressedThisFrame)
            _customisationManager.BuySelectedSkin();

        // Points
        if (Keyboard.current.pKey.wasPressedThisFrame)
            Debug.Log($"Current points: {_playerPoints.CurrentPoints}");
        
        // Give Points
        if (Keyboard.current.gKey.wasPressedThisFrame)
            _playerPoints.TryAddPoints(100);
    }
}