using System;
using UnityEngine;
using Random = UnityEngine.Random;

public enum SoundCategory
{
    SFX,
    Music,
    Ambiance
}

[Serializable]
public class SoundSettings
{
    // 0 stops playback and negative values play the clip in reverse
    private const float _minPitch = 0.1f;
    private const float _maxPitch = 3.0f;

    [Header("Clips")]
    [SerializeField] private AudioClip[] _clips;
    [SerializeField] private SoundCategory _category = SoundCategory.SFX;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float _volume = 1f;

    [Header("Pitch")]
    [SerializeField] private bool _randomizePitch;
    [SerializeField, Range(_minPitch, _maxPitch)] private float _pitchMulitplier = 1f;
    [SerializeField, Range(_minPitch, _maxPitch)] private float _pitchMin = _minPitch;
    [SerializeField, Range(_minPitch, _maxPitch)] private float _pitchMax = _maxPitch;

    [Header("Repeat")]
    [SerializeField] private bool _loop;
    [SerializeField, Min(0f)] private float _interval;

    [Header("Spatial")]
    [SerializeField] private bool _is3D;
    [SerializeField, Min(0f)] private float _minDistance = 1f;
    [SerializeField, Min(0f)] private float _maxDistance = 100f;
    [SerializeField] private AudioRolloffMode _rolloffMode = AudioRolloffMode.Logarithmic;

    public SoundCategory Category => _category;
    public float Volume => _volume;

    public bool Loops => _loop || _interval > 0f;
    public bool UsesInterval => _interval > 0f;
    public float Interval => _interval;

    public bool Is3D => _is3D;
    public float MinDistance => _minDistance;
    public float MaxDistance => Mathf.Max(_minDistance, _maxDistance);
    public AudioRolloffMode RolloffMode => _rolloffMode;

    public bool HasClips => _clips != null && _clips.Length > 0;

    public AudioClip GetClip()
    {
        if (!HasClips)
        {
            return null;
        }

        return _clips[Random.Range(0, _clips.Length)];
    }

    public float GetPitch()
    {
        if (!_randomizePitch)
        {
            return Mathf.Clamp(_pitchMulitplier, _minPitch, _maxPitch);
        }

        float low = Mathf.Min(_pitchMin, _pitchMax);
        float high = Mathf.Max(_pitchMin, _pitchMax);
        
        return Mathf.Clamp(Random.Range(low, high), _minPitch, _maxPitch);
    }
}