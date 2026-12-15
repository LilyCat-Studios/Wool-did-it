using UnityEngine;

public class AudioManagerTestTool : MonoBehaviour
{
    private const int _burstCount = 20;

    [SerializeField] private SoundSettings[] _sounds;
    [SerializeField] private Transform _soundPosition;

    private SoundReference _lastSound;

    private Vector3? SoundPosition => _soundPosition != null ? _soundPosition.position : (Vector3?)null;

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

        GUILayout.Label($"Pool size: {manager.PoolSize}   Enabled: {manager.EnabledCount}");

        GUILayout.EndArea();
    }
}