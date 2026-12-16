using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class SheepFootstepsPlayTests
{
    private GameObject _managerObject;
    private GameObject _sheep;
    private AudioClip _clip;

    [SetUp]
    public void SetUp()
    {
        _managerObject = new GameObject("Test AudioManager");
        _managerObject.AddComponent<AudioManager>();

        _managerObject.AddComponent<AudioListener>();

        _clip = AudioClip.Create("Step", 88200, 1, 44100, false);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Object.Destroy(_sheep);
        Object.Destroy(_managerObject);
        Object.Destroy(_clip);

        yield return null;
    }

    [UnityTest]
    public IEnumerator WalkingSheep_PlaysFootstep()
    {
        _sheep = new GameObject("TestSheep");
        SheepMovement movement = _sheep.AddComponent<SheepMovement>();
        movement.InitializeForTest(Vector3.zero);

        GameObject child = new GameObject("Footsteps");
        child.transform.SetParent(_sheep.transform);
        SheepFootsteps footsteps = child.AddComponent<SheepFootsteps>();

        SoundSettings step = new SoundSettings();
        typeof(SoundSettings)
            .GetField("_clips", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(step, new[] { _clip });
        footsteps.SetSoundsForTest(step, step);

        for (int i = 0; i < 10; i++)
        {
            _sheep.transform.position += new Vector3(0f, 0f, 0.3f);
            yield return null;
        }

        Assert.That(AudioManager.Instance.IsPlaying(footsteps.LastStep), Is.True);
    }
}