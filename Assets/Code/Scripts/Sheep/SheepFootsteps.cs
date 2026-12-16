using UnityEngine;

public class SheepFootsteps : MonoBehaviour
{
    [SerializeField] private SoundSettings _walkStep;
    [SerializeField] private SoundSettings _sprintStep;

    [Tooltip("Off: steps follow the distance travelled. On: only Animation Events calling OnFootstep() play steps.")]
    [SerializeField] private bool _useAnimationEvents;

    [Tooltip("Distance the sheep must move before a footstep is registered")]
    [SerializeField, Min(0.1f)] private float _stepDistance = 0.8f;
    [Tooltip("Upper bound for step sound")]
    [SerializeField, Min(0.1f)] private float _teleportDistance = 1f;

    private SheepMovement _sheepMovement;
    private SheepStack _sheepStack;
    private Vector3 _lastPosition;
    private float _distanceSinceStep;

    private void Awake()
    {
        _sheepMovement = GetComponentInParent<SheepMovement>();
        _sheepStack = GetComponentInParent<SheepStack>();
    }

    private void OnEnable()
    {
        _lastPosition = transform.position;
        _distanceSinceStep = 0f;
    }

    private void Update()
    {
        Vector3 delta = transform.position - _lastPosition;
        _lastPosition = transform.position;

        if (_useAnimationEvents || !CanStep())
        {
            return;
        }

        delta.y = 0f;
        float distance = delta.magnitude;

        if (distance > _teleportDistance)
        {
            return;
        }

        _distanceSinceStep += distance;

        if (_distanceSinceStep >= _stepDistance)
        {
            _distanceSinceStep -= _stepDistance;
            OnFootstep();
        }
    }

    public void OnFootstep()
    {
        if (AudioManager.Instance == null || !CanStep())
        {
            return;
        }

        SoundSettings settings = _sheepMovement.IsSprinting ? _sprintStep : _walkStep;
        AudioManager.Instance.Play(settings, transform.position);
    }

    private bool CanStep() => _sheepMovement != null && _sheepMovement.IsGrounded && (_sheepStack == null || !_sheepStack.IsMounted);
}