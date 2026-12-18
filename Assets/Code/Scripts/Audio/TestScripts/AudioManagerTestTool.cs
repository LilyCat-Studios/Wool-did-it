using UnityEngine;

/// <summary>
/// Test scene helper: plays sounds through the AudioManager with on-screen buttons.
/// </summary>
public class AudioManagerTester : MonoBehaviour
{
    private const int _burstCount = 20;
    private const float _orbitRadius = 5f;
    private const float _orbitSpeed = 1f;

    [SerializeField] private SoundSettings[] _sounds;
    [SerializeField] private Transform _soundPosition;

    [SerializeField] private SoundSettings _variedSound;
    [SerializeField] private SoundSettings _randomClipSound;
    [SerializeField] private SoundSettings _intervalSound;
    [SerializeField] private SoundSettings _orbitSound;

    private SoundReference _lastSound;
    private SoundReference _intervalReference;
    private SoundReference _orbitReference;
    private Transform _orbitTarget;

    private Vector3? SoundPosition => _soundPosition != null ? _soundPosition.position : (Vector3?)null;

    private void Update()
    {
        if (_orbitTarget == null || Camera.main == null)
        {
            return;
        }

        float angle = Time.time * _orbitSpeed;
        Vector3 offset = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * _orbitRadius;
        _orbitTarget.position = Camera.main.transform.position + offset;
    }

    private void OnGUI()
    {
        AudioManager manager = AudioManager.Instance;

        if (manager == null)
        {
            GUILayout.Label("No AudioManager in the scene.");
            return;
        }

        GUILayout.BeginArea(new Rect(10, 10, 260, 600));

        for (int i = 0; i < _sounds.Length; i++)
        {
            if (GUILayout.Button($"Play sound {i + 1}"))
            {
                _lastSound = manager.Play(_sounds[i], SoundPosition);
            }
        }

        if (GUILayout.Button("Play all at once"))
        {
            foreach (SoundSettings sound in _sounds)
            {
                _lastSound = manager.Play(sound, SoundPosition);
            }
        }

        if (_sounds.Length > 0 && GUILayout.Button($"Play sound 1 x{_burstCount}"))
        {
            for (int i = 0; i < _burstCount; i++)
            {
                _lastSound = manager.Play(_sounds[0], SoundPosition);
            }
        }

        if (GUILayout.Button("Stop last"))
        {
            manager.Stop(_lastSound);
        }

        if (GUILayout.Button("Stop all"))
        {
            manager.StopAll();
        }

        if (GUILayout.Button("Play varied pitch"))
        {
            manager.Play(_variedSound);
        }

                if (GUILayout.Button("Play random clip"))
        {
            manager.Play(_randomClipSound);
        }

        if (GUILayout.Button(manager.IsPlaying(_intervalReference) ? "Stop interval" : "Start interval"))
        {
            if (manager.IsPlaying(_intervalReference))
            {
                manager.Stop(_intervalReference);
            }
            else
            {
                _intervalReference = manager.Play(_intervalSound);
            }
        }

        if (GUILayout.Button(manager.IsPlaying(_orbitReference) ? "Stop orbiting sound" : "Start orbiting sound"))
        {
            ToggleOrbit(manager);
        }

        GUILayout.Label($"Pool size: {manager.PoolSize}   Enabled: {manager.EnabledCount}");

        GUILayout.EndArea();
    }

    private void ToggleOrbit(AudioManager manager)
    {
        if (manager.IsPlaying(_orbitReference))
        {
            manager.Stop(_orbitReference);
            Destroy(_orbitTarget.gameObject);
            _orbitTarget = null;
            return;
        }

        _orbitTarget = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
        _orbitTarget.name = "Orbit Target";
        _orbitReference = manager.Play(_orbitSound, follow: _orbitTarget);
    }
}