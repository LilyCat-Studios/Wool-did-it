using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public readonly struct SoundReference
{
    internal readonly int SlotIndex;
    internal readonly int SoundId;

    public bool IsValid => SoundId > 0;

    internal SoundReference(int slotIndex, int soundId)
    {
        SlotIndex = slotIndex;
        SoundId = soundId;
    }
}

public class AudioManager : MonoBehaviour
{
    private class AudioSlot
    {
        public AudioSource Source { get; }
        public bool InUse { get; set; }
        public int SoundId { get; set; }
        public SoundSettings Settings { get; set; }
        public float NextPlayTime { get; set; } = -1f;
        public Transform FollowTarget { get; set; }
        public bool IsFollowing { get; set; }

        public AudioSlot(AudioSource source)
        {
            Source = source;
        }
    }

    private const int _basePoolSize = 16;
    private const int _maxPoolSize = 32;

    [Header("Mixer groups")]
    [SerializeField] private AudioMixerGroup _ambianceGroup;
    [SerializeField] private AudioMixerGroup _musicGroup;
    [SerializeField] private AudioMixerGroup _sfxGroup;

    public static AudioManager Instance { get; private set; }

    private readonly List<AudioSlot> _slots = new List<AudioSlot>();
    // ID 0 is reserved for invalid sounds
    private int _nextSoundId = 1;
    private float _audioTime;
    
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

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void LateUpdate()
    {
        _audioTime += Time.unscaledDeltaTime;

        foreach (AudioSlot slot in _slots)
        {
            if (!slot.InUse)
            {
                continue;
            }

            if (slot.IsFollowing)
            {
                UpdateFollow(slot);
            }

            if (!slot.InUse || slot.Source.isPlaying)
            {
                continue;
            }

            if (slot.Settings.UsesInterval)
            {
                UpdateInterval(slot);
            }
            else
            {
                ReleaseSlot(slot);
            }
        }
    }

    public SoundReference Play(SoundSettings settings, Vector3? position = null, Transform follow = null)
    {
        AudioClip clip = settings?.GetClip();

        if (clip == null)
        {
            Debug.LogWarning("Failed to play sound: clip is null.");
            return default;
        }

        int index = GetFreeSlotIndex();

        if (index < 0)
        {
            Debug.LogWarning("Failed to play sound: no free audio slots available.");
            return default;
        }

        AudioSlot slot = _slots[index];
        slot.InUse = true;
        slot.SoundId = _nextSoundId++;
        slot.Settings = settings;
        slot.NextPlayTime = -1f;
        slot.FollowTarget = follow;
        slot.IsFollowing = follow != null && settings.Is3D;

        if (position == null && follow != null)
        {
            position = follow.position;
        }

        ApplySettings(slot.Source, settings, clip, position);
        slot.Source.Play();

        return new SoundReference(index, slot.SoundId);
    }

    public void Stop(SoundReference reference)
    {
        if (IsPlaying(reference))
        {
            ReleaseSlot(_slots[reference.SlotIndex]);
        }
    }

    public void StopAll()
    {
        foreach (AudioSlot slot in _slots)
        {
            if (slot.InUse)
            {
                ReleaseSlot(slot);
            }
        }
    }

    public bool IsPlaying(SoundReference reference)
    {
        if (!reference.IsValid || reference.SlotIndex >= _slots.Count)
        {
            return false;
        }

        AudioSlot slot = _slots[reference.SlotIndex];
        return slot.InUse && slot.SoundId == reference.SoundId;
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

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopAll();
    }

    private void UpdateInterval(AudioSlot slot)
    {
        if (slot.NextPlayTime < 0f)
        {
            slot.NextPlayTime = _audioTime + slot.Settings.Interval;
            return;
        }

        if (_audioTime < slot.NextPlayTime)
        {
            return;
        }

        AudioClip clip = slot.Settings.GetClip();

        if (clip == null)
        {
            ReleaseSlot(slot);
            return;
        }

        slot.Source.clip = clip;
        slot.Source.pitch = slot.Settings.GetPitch();
        slot.Source.Play();
        slot.NextPlayTime = -1f;
    }

    private void UpdateFollow(AudioSlot slot)
    {
        if (slot.FollowTarget != null)
        {
            slot.Source.transform.position = slot.FollowTarget.position;
            return;
        }

        slot.IsFollowing = false;

        if (slot.Settings.Loops)
        {
            ReleaseSlot(slot);
        }
    }

    private void ApplySettings(AudioSource source, SoundSettings settings, AudioClip clip, Vector3? position)
    {
        source.clip = clip;
        source.volume = settings.Volume;
        source.pitch = settings.GetPitch();
        source.loop = settings.Loops && !settings.UsesInterval;
        source.outputAudioMixerGroup = GetMixerGroup(settings.Category);

        if (!settings.Is3D)
        {
            source.spatialBlend = 0f;
            return;
        }

        if (position == null)
        {
            Debug.LogWarning("3D sound requires a position.");
        }

        source.spatialBlend = 1f;
        source.minDistance = settings.MinDistance;
        source.maxDistance = settings.MaxDistance;
        source.rolloffMode = settings.RolloffMode;
        source.transform.position = position ?? transform.position;
    }

    private int GetFreeSlotIndex()
    {
        int disabledIndex = -1;

        for (int i = 0; i < _slots.Count; i++)
        {
            AudioSlot slot = _slots[i];

            if (slot.InUse)
            {
                continue;
            }

            if (slot.Source.enabled)
            {
                return i;
            }

            if (disabledIndex < 0)
            {
                disabledIndex = i;
            }
        }

        if (disabledIndex >= 0)
        {
            _slots[disabledIndex].Source.enabled = true;
            EnabledCount++;
            return disabledIndex;
        }

        if (_slots.Count < _maxPoolSize)
        {
            _slots.Add(CreateSlot());
            return _slots.Count - 1;
        }

        return -1;
    }

    private void ReleaseSlot(AudioSlot slot)
    {
        slot.Source.Stop();
        slot.Source.clip = null;
        slot.InUse = false;
        slot.Settings = null;
        slot.NextPlayTime = -1f;
        slot.FollowTarget = null;
        slot.IsFollowing = false;

        if (EnabledCount > _basePoolSize)
        {
            slot.Source.enabled = false;
            EnabledCount--;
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
        source.Stop();

        EnabledCount++;
        return new AudioSlot(source);
    }
}