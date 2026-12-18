using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class SoundSettingsTests
{
    private const int _randomIterations = 100;

    private SoundSettings _settings;
    private AudioClip _clipA;
    private AudioClip _clipB;

    [SetUp]
    public void SetUp()
    {
        _settings = new SoundSettings();
        _clipA = AudioClip.Create("Test Clip A", 44100, 1, 44100, false);
        _clipB = AudioClip.Create("Test Clip B", 44100, 1, 44100, false);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_clipA);
        Object.DestroyImmediate(_clipB);
    }

    [Test]
    public void GetPitch_RandomizeOff_ReturnsPitchMultiplier()
    {
        SetPrivateField(_settings, "_randomizePitch", false);
        SetPrivateField(_settings, "_pitchMultiplier", 1.5f);

        Assert.That(_settings.GetPitch(), Is.EqualTo(1.5f));
    }

    [Test]
    public void GetPitch_RandomizeOn_StaysWithinBoundsAndIgnoresMultiplier()
    {
        SetPrivateField(_settings, "_randomizePitch", true);
        SetPrivateField(_settings, "_pitchMultiplier", 2f);
        SetPrivateField(_settings, "_pitchMin", 0.8f);
        SetPrivateField(_settings, "_pitchMax", 1.2f);

        for (int i = 0; i < _randomIterations; i++)
        {
            Assert.That(_settings.GetPitch(), Is.InRange(0.8f, 1.2f));
        }
    }

    [Test]
    public void GetPitch_RandomizeOnWithSwappedBounds_StaysWithinBounds()
    {
        SetPrivateField(_settings, "_randomizePitch", true);
        SetPrivateField(_settings, "_pitchMin", 1.2f);
        SetPrivateField(_settings, "_pitchMax", 0.8f);

        for (int i = 0; i < _randomIterations; i++)
        {
            Assert.That(_settings.GetPitch(), Is.InRange(0.8f, 1.2f));
        }
    }

    [Test]
    public void GetPitch_RandomizeOnWithBoundsOutsideRange_StaysWithinPitchLimits()
    {
        SetPrivateField(_settings, "_randomizePitch", true);
        SetPrivateField(_settings, "_pitchMin", 0f);
        SetPrivateField(_settings, "_pitchMax", 5f);

        for (int i = 0; i < _randomIterations; i++)
        {
            Assert.That(_settings.GetPitch(), Is.InRange(0.1f, 3f));
        }
    }

    [Test]
    public void GetPitch_MultiplierOutsideRange_IsClamped()
    {
        SetPrivateField(_settings, "_randomizePitch", false);

        SetPrivateField(_settings, "_pitchMultiplier", 0f);
        Assert.That(_settings.GetPitch(), Is.EqualTo(0.1f));

        SetPrivateField(_settings, "_pitchMultiplier", 5f);
        Assert.That(_settings.GetPitch(), Is.EqualTo(3f));
    }

    [Test]
    public void GetClip_NoClips_ReturnsNull()
    {
        Assert.That(_settings.HasClips, Is.False);
        Assert.That(_settings.GetClip(), Is.Null);
    }

    [Test]
    public void GetClip_MultipleClips_ReturnsClipFromList()
    {
        SetPrivateField(_settings, "_clips", new[] { _clipA, _clipB });

        for (int i = 0; i < _randomIterations; i++)
        {
            Assert.That(_settings.GetClip(), Is.EqualTo(_clipA).Or.EqualTo(_clipB));
        }
    }

    [Test]
    public void Loops_IntervalAboveZeroWithoutLoop_IsTrue()
    {
        SetPrivateField(_settings, "_loop", false);
        SetPrivateField(_settings, "_interval", 2f);

        Assert.That(_settings.Loops, Is.True);
        Assert.That(_settings.UsesInterval, Is.True);
    }

    [Test]
    public void Loops_NoLoopAndNoInterval_IsFalse()
    {
        SetPrivateField(_settings, "_loop", false);
        SetPrivateField(_settings, "_interval", 0f);

        Assert.That(_settings.Loops, Is.False);
    }

    [Test]
    public void MaxDistance_BelowMinDistance_ReturnsMinDistance()
    {
        SetPrivateField(_settings, "_minDistance", 10f);
        SetPrivateField(_settings, "_maxDistance", 5f);

        Assert.That(_settings.MaxDistance, Is.EqualTo(10f));
    }

    private void SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        Assert.That(field, Is.Not.Null);

        field.SetValue(target, value);
    }
}