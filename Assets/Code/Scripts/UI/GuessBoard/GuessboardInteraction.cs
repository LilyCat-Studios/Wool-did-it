using UnityEngine;
using Unity.Cinemachine;

public class GuessboardInteraction : MonoBehaviour
{
    [Header("Cameras")]
    [SerializeField] private CinemachineCamera _playerCamera;
    [SerializeField] private CinemachineCamera _guessboardCamera;

    [Header("Movement")]
    [SerializeField] private SheepTestMovement _sheepMovement;

    [Header("Camera Transition")]
    [SerializeField] private float _blendDuration = 1.5f;

    [Header("Player Visibility")] 
    [SerializeField] private GameObject _playerPrefab;

    private bool _isAtGuessboard;

    private void Start()
    {
        _playerCamera.Priority = 10;
        _guessboardCamera.Priority = 0;

        CinemachineBrain brain =
            Camera.main.GetComponent<CinemachineBrain>();

        if (brain != null)
        {
            brain.DefaultBlend =
                new CinemachineBlendDefinition(
                    CinemachineBlendDefinition.Styles.EaseInOut,
                    _blendDuration
                );
        }
    }
    public void ExitGuessboard()
    {
        if (!_isAtGuessboard)
            return;

        _isAtGuessboard = false;
        
        _guessboardCamera.Priority = 0;
        _playerCamera.Priority = 10;
        
        _playerPrefab.SetActive(true);
        _sheepMovement.enabled = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || _isAtGuessboard)
            return;

        _isAtGuessboard = true;

        _guessboardCamera.Priority = 20;
        _sheepMovement.enabled = false;
        _playerPrefab.SetActive(false);
    }
    
}