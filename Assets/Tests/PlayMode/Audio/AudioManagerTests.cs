using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class AudioManagerTests
{
    private GameObject _managerObject;
    private AudioManager _manager;
    private AudioClip _shortClip;
    private AudioClip _longClip;

    [SetUp]
    public void SetUp()
    {
        _managerObject = new GameObject("Test AudioManager");
        _manager = _managerObject.AddComponent<AudioManager>();

        _shortClip = AudioClip.Create("Short", 4410, 1, 44100, false);  // 0.1 s
        _longClip = AudioClip.Create("Long", 88200, 1, 44100, false);   // 2 s
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Object.Destroy(_managerObject);
        Object.Destroy(_shortClip);
        Object.Destroy(_longClip);

        yield return null;
    }

    [Test]
    public void Play_ThreeSounds_PlayTogetherWithOwnPitchAndVolume()
    {
        _manager.Play(CreateSettings(_longClip, volume: 1f, pitch: 1f));
        _manager.Play(CreateSettings(_longClip, volume: 0.6f, pitch: 1.5f));
        _manager.Play(CreateSettings(_longClip, volume: 0.3f, pitch: 2f));

        AudioSource[] playing = GetPlayingSources();

        Assert.That(playing.Length, Is.EqualTo(3));
        Assert.That(playing.Select(source => source.pitch), Is.EquivalentTo(new[] { 1f, 1.5f, 2f }));
        Assert.That(playing.Select(source => source.volume), Is.EquivalentTo(new[] { 1f, 0.6f, 0.3f }));
    }

    [Test]
    public void Play_AboveMaxPool_DropsSound()
    {
        SoundSettings settings = CreateSettings(_longClip);

        for (int i = 0; i < 32; i++)
        {
            _manager.Play(settings);
        }

        SoundReference dropped = _manager.Play(settings);

        Assert.That(_manager.PoolSize, Is.EqualTo(32));
        Assert.That(dropped.IsValid, Is.False);
    }

    [UnityTest]
    public IEnumerator FinishedSounds_PoolShrinksBackToBaseSize()
    {
        SoundSettings settings = CreateSettings(_shortClip);

        for (int i = 0; i < 20; i++)
        {
            _manager.Play(settings);
        }

        yield return new WaitForSecondsRealtime(0.5f);

        Assert.That(_manager.EnabledCount, Is.EqualTo(16));
    }

    [Test]
    public void Stop_OldReference_DoesNotStopNewSound()
    {
        SoundSettings loop = CreateSettings(_longClip, loop: true);
        SoundReference old = _manager.Play(loop);
        _manager.Stop(old);
        SoundReference current = _manager.Play(loop);

        _manager.Stop(old);

        Assert.That(_manager.IsPlaying(current), Is.True);
    }

    [UnityTest]
    public IEnumerator Interval_StaysReservedDuringGap()
    {
        SoundReference reference = _manager.Play(CreateSettings(_shortClip, interval: 1f));

        yield return new WaitForSecondsRealtime(0.5f);

        Assert.That(_manager.IsPlaying(reference), Is.True);
    }

    [Test]
    public void Play3D_WithoutPosition_IsStillSpatial()
    {
        _manager.Play(CreateSettings(_longClip, is3D: true));

        Assert.That(GetPlayingSources()[0].spatialBlend, Is.EqualTo(1f));
    }

    [UnityTest]
    public IEnumerator Follow_TargetDestroyed_StopsLoop()
    {
        GameObject target = new GameObject("Follow Target");
        SoundReference reference = _manager.Play(
            CreateSettings(_longClip, loop: true, is3D: true), follow: target.transform);

        Object.Destroy(target);
        yield return null;
        yield return null;

        Assert.That(_manager.IsPlaying(reference), Is.False);
    }

    private SoundSettings CreateSettings(AudioClip clip, float volume = 1f, float pitch = 1f,
        bool loop = false, float interval = 0f, bool is3D = false)
    {
        SoundSettings settings = new SoundSettings();

        SetPrivateField(settings, "_clips", new[] { clip });
        SetPrivateField(settings, "_volume", volume);
        SetPrivateField(settings, "_pitchMultiplier", pitch);
        SetPrivateField(settings, "_loop", loop);
        SetPrivateField(settings, "_interval", interval);
        SetPrivateField(settings, "_is3D", is3D);

        return settings;
    }

    private AudioSource[] GetPlayingSources()
    {
        return _managerObject.GetComponentsInChildren<AudioSource>()
            .Where(source => source.isPlaying)
            .ToArray();
    }

    private void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(field, Is.Not.Null);

        field.SetValue(target, value);
    }
}