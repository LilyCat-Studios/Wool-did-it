using UnityEngine;
using UnityEngine.InputSystem;

public class TestTest : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SheepCustomisationManager _customisationManager;

    private void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
        {
            _customisationManager.NextHat();
        }

        if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
        {
            _customisationManager.PreviousHat();
        }

        if (Keyboard.current.upArrowKey.wasPressedThisFrame)
        {
            _customisationManager.NextModel();
        }
        
        if (Keyboard.current.downArrowKey.wasPressedThisFrame)
        {
            _customisationManager.PreviousModel();
        }
    }
}