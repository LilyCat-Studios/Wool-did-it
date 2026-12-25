using NUnit.Framework;
using UnityEngine;

public class SheepFootstepsTests
{
    private GameObject _sheep;
    private SheepMovement _movement;
    private SheepFootsteps _footsteps;
    private SoundSettings _walkStep;
    private SoundSettings _sprintStep;

    [SetUp]
    public void SetUp()
    {
        _sheep = new GameObject("TestSheep");
        _movement = _sheep.AddComponent<SheepMovement>();
        _movement.InitializeForTest(Vector3.zero);

        _walkStep = new SoundSettings();
        _sprintStep = new SoundSettings();

        _footsteps = _sheep.AddComponent<SheepFootsteps>();
        _footsteps.SetReferencesForTest(_movement, null);
        _footsteps.SetSoundsForTest(_walkStep, _sprintStep);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_sheep);

    private void Move(Vector3 offset)
    {
        _sheep.transform.position += offset;
        _movement.SimulateRemoteStep(0.1f);
    }

    [Test]
    public void AddDistance_ShortMove_NoStep()
    {
        Assert.That(_footsteps.AddDistance(0.5f), Is.False);
    }

    [Test]
    public void AddDistance_ReachesStepDistance_Step()
    {
        _footsteps.AddDistance(0.5f);

        Assert.That(_footsteps.AddDistance(0.5f), Is.True);
    }

    [Test]
    public void AddDistance_Teleport_NoStep()
    {
        Assert.That(_footsteps.AddDistance(5f), Is.False);
    }

    [Test]
    public void GetStepSettings_Walking_ReturnsWalkStep()
    {
        Move(new Vector3(0f, 0f, 0.3f));

        Assert.That(_footsteps.GetStepSettings(), Is.SameAs(_walkStep));
    }

    [Test]
    public void GetStepSettings_Sprinting_ReturnsSprintStep()
    {
        Move(new Vector3(0f, 0f, 0.6f));

        Assert.That(_footsteps.GetStepSettings(), Is.SameAs(_sprintStep));
    }

    [Test]
    public void CanStep_InAir_ReturnsFalse()
    {
        Move(new Vector3(0f, 0.2f, 0f));

        Assert.That(_footsteps.CanStep(), Is.False);
    }
}