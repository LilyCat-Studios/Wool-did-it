using UnityEngine;

/// <summary>
/// Plays footstep sounds for a sheep locally on every client (no network traffic).
/// Steps follow the distance travelled, or Animation Events calling OnFootstep().
/// Sprinting uses separate, louder settings so the sheep can be heard from further away.
/// </summary>
public class SheepFootsteps : MonoBehaviour
{
    [SerializeField] private SoundSettings _walkStep;
    [SerializeField] private SoundSettings _sprintStep;

    [Tooltip("Off: steps follow the distance travelled. On: only Animation Events calling OnFootstep() play steps.")]
    [SerializeField] private bool _useAnimationEvents;

    [Tooltip("Distance the sheep must move before a footstep is registered")]
    [SerializeField, Min(0.1f)] private float _stepDistance = 0.8f;
    [Tooltip("Movement above this distance in one frame counts as a teleport and plays no step")]
    [SerializeField, Min(0.1f)] private float _teleportDistance = 1f;

    private SheepMovement _sheepMovement;
    private SheepStack _sheepStack;
    private Vector3 _lastPosition;
    private float _distanceSinceStep;

    internal SoundReference LastStep { get; private set; }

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

        if (AddDistance(delta.magnitude))
        {
            OnFootstep();
        }
    }

    public void OnFootstep()
    {
        if (AudioManager.Instance == null || !CanStep())
        {
            return;
        }

        LastStep = AudioManager.Instance.Play(GetStepSettings(), transform.position);
    }

    internal bool AddDistance(float distance)
    {
        if (distance > _teleportDistance)
        {
            return false;
        }

        _distanceSinceStep += distance;

        if (_distanceSinceStep < _stepDistance)
        {
            return false;
        }

        _distanceSinceStep -= _stepDistance;
        return true;
    }

    internal SoundSettings GetStepSettings() => _sheepMovement.IsSprinting ? _sprintStep : _walkStep;

    internal bool CanStep() => _sheepMovement != null && _sheepMovement.IsGrounded && (_sheepStack == null || !_sheepStack.IsMounted);

    internal void SetReferencesForTest(SheepMovement movement, SheepStack stack)
    {
        _sheepMovement = movement;
        _sheepStack = stack;
    }

    internal void SetSoundsForTest(SoundSettings walk, SoundSettings sprint)
    {
        _walkStep = walk;
        _sprintStep = sprint;
    }
}