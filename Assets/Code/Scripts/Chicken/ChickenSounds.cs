using UnityEngine;

public class ChickenSounds : MonoBehaviour
{
    private enum Mood { Calm, Angry, Settling }

    [Header("References")]
    [SerializeField] private ChickenAttack _attack;
    [SerializeField] private AudioSource _calmSource;
    [SerializeField] private AudioSource _angrySource;
    [SerializeField] private AudioSource _peckSource;

    [Header("Calm")]
    [SerializeField] private AudioClip[] _chillClips;
    [SerializeField] private Vector2 _calmDelayRange = new Vector2(4f, 12f);

    [Header("Attack")]
    [SerializeField] private AudioClip[] _aggressiveClips;
    [SerializeField] private AudioClip[] _peckScreeches;

    [Header("Cooling down")]
    [SerializeField] private AudioClip _aggressiveToCalmClip;
    [SerializeField] private AudioClip[] _inBetweenClips;
    [SerializeField] private float _settleDuration = 8f;
    [SerializeField] private Vector2 _settleDelayRange = new Vector2(2f, 4f);

    [Header("Variation")]
    [SerializeField] private Vector2 _pitchRange = new Vector2(0.92f, 1.08f);

    private Mood _mood = Mood.Calm;
    private float _timer;
    private float _settleTimer;
    private int _lastAggressiveIndex = -1;

    private void Awake()
    {
        if (_attack == null) _attack = GetComponentInParent<ChickenAttack>();
        if (_calmSource == null) _calmSource = GetComponent<AudioSource>();

        SetupSource(_calmSource);
        SetupSource(_angrySource);
        SetupSource(_peckSource);
        ResetTimer(_calmDelayRange);
    }

    private void OnEnable()
    {
        if (_attack != null) _attack.Pecked += OnPecked;
    }

    private void OnDisable()
    {
        if (_attack != null) _attack.Pecked -= OnPecked;
    }

    private static void SetupSource(AudioSource source)
    {
        if (source == null) return;
        source.playOnAwake = false;
        source.loop = false;
    }

    private void Update()
    {
        bool attacking = _attack != null && _attack.IsAttacking;

        if (attacking && _mood != Mood.Angry) BecomeAngry();
        else if (!attacking && _mood == Mood.Angry) BecomeSettling();

        _timer -= Time.deltaTime;

        switch (_mood)
        {
            case Mood.Angry:
                // Long aggressive clips play back to back for the whole attack.
                if (_angrySource != null && !_angrySource.isPlaying)
                    PlayAggressive();
                break;

            case Mood.Settling:
                _settleTimer -= Time.deltaTime;
                if (_settleTimer <= 0f)
                {
                    _mood = Mood.Calm;
                    ResetTimer(_calmDelayRange);
                }
                else if (_timer <= 0f)
                {
                    PlayRandom(_calmSource, _inBetweenClips);
                    ResetTimer(_settleDelayRange);
                }
                break;

            default:
                if (_timer <= 0f)
                {
                    PlayRandom(_calmSource, _chillClips);
                    ResetTimer(_calmDelayRange);
                }
                break;
        }
    }

    private void OnPecked()
    {
        PlayRandom(_peckSource, _peckScreeches);
    }

    private void BecomeAngry()
    {
        _mood = Mood.Angry;
        if (_calmSource != null) _calmSource.Stop();
        PlayAggressive();
    }

    private void BecomeSettling()
    {
        _mood = Mood.Settling;
        _settleTimer = _settleDuration;

        if (_angrySource != null) _angrySource.Stop();

        if (_calmSource != null && _aggressiveToCalmClip != null)
        {
            _calmSource.pitch = 1f;
            _calmSource.PlayOneShot(_aggressiveToCalmClip);
            _timer = _aggressiveToCalmClip.length + 0.5f;
        }
        else
        {
            ResetTimer(_settleDelayRange);
        }
    }

    private void PlayAggressive()
    {
        if (_angrySource == null || _aggressiveClips == null || _aggressiveClips.Length == 0) return;

        int index = Random.Range(0, _aggressiveClips.Length);
        if (_aggressiveClips.Length > 1 && index == _lastAggressiveIndex)
            index = (index + 1) % _aggressiveClips.Length;
        _lastAggressiveIndex = index;

        _angrySource.clip = _aggressiveClips[index];
        _angrySource.pitch = Random.Range(_pitchRange.x, _pitchRange.y);
        _angrySource.Play();
    }

    private void PlayRandom(AudioSource source, AudioClip[] clips)
    {
        if (source == null || clips == null || clips.Length == 0) return;

        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip == null) return;

        source.pitch = Random.Range(_pitchRange.x, _pitchRange.y);
        source.PlayOneShot(clip);
    }

    private void ResetTimer(Vector2 range)
    {
        _timer = Random.Range(range.x, range.y);
    }
}