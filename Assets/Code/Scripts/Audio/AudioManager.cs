using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    private class AudioSlot
    {
        public AudioSource Source { get; }
        public bool InUse { get; set; }
        public int SoundId { get; set; }

        public AudioSlot(AudioSource source)
        {
            Source = source;
        }
    }

    private const int _basePoolSize = 16;

    [Header("Mixer groups")]
    [SerializeField] private AudioMixerGroup _ambianceGroup;
    [SerializeField] private AudioMixerGroup _musicGroup;
    [SerializeField] private AudioMixerGroup _sfxGroup;

    public static AudioManager Instance { get; private set; }

    private readonly List<AudioSlot> _slots = new List<AudioSlot>();
    
    internal int PoolSize => _slots.Count;
    internal int EnabledCount { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        ValidateMixerGroups();
        CreateBasePool();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    internal AudioMixerGroup GetMixerGroup(SoundCategory category)
    {
        switch (category)
        {
            case SoundCategory.Music:
            {
                return _musicGroup;
            }
            case SoundCategory.Ambiance:
            {
                return _ambianceGroup;
            }
            default:
            {
                return _sfxGroup;
            }
        }
    }

    private void ValidateMixerGroups()
    {
        if (_sfxGroup == null || _ambianceGroup == null || _musicGroup == null)
        {
            Debug.LogWarning("One or more mixer groups are not assigned.");
        }
    }

    private void CreateBasePool()
    {
        for (int i = 0; i < _basePoolSize; i++)
        {
            _slots.Add(CreateSlot());
        }
    }

    private AudioSlot CreateSlot()
    {
        GameObject sourceObject = new GameObject($"AudioSource_{_slots.Count + 1}");
        sourceObject.transform.SetParent(transform, false);

        AudioSource source = sourceObject.AddComponent<AudioSource>();
        source.playOnAwake = false;

        EnabledCount++;
        return new AudioSlot(source);
    }
}