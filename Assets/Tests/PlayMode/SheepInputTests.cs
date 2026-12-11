using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

[Category("Player Input")]
public class SheepInputTests : InputTestFixture
{
    private const string _ScenePath = "Assets/Level/Scenes/TestSceneForMovement.unity";

    private Keyboard _keyboard;

    private SheepMovement _sheep;
    private const float _minimumMoveSpeed = 0.5f;
    private const float _timeoutSeconds = 2f;

    private IEnumerator Load()
    {
        _sheep = null;
        _keyboard = InputSystem.AddDevice<Keyboard>();

#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(_ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;

        // Wait for the sheep to spawn
        float timeout = Time.realtimeSinceStartup + 10f;
        while (_sheep == null && Time.realtimeSinceStartup < timeout)
        {
            _sheep = Object.FindAnyObjectByType<SheepMovement>();
            yield return null;
        }
        Assert.That(_sheep, Is.Not.Null, "Sheep never spawned.");
        Assert.That(_sheep.isOwner, Is.True, "Local client does not own the sheep.");

        PlayerInput pi = _sheep.GetComponent<PlayerInput>();
        InputUser.PerformPairingWithDevice(_keyboard, pi.user);

        // wait until the sheep lands on the ground
        yield return new WaitUntil(
            () => _sheep.IsGrounded,
            System.TimeSpan.FromSeconds(3),
            () => Assert.Fail("Sheep never landed on the ground.")
        );
    }

    [TearDown]
    public override void TearDown()
    {
        foreach (var pi in Object.FindObjectsByType<PlayerInput>(FindObjectsSortMode.None))
        {
            pi.enabled = false;
        }

        _sheep = null;
        _keyboard = null;

        base.TearDown(); // Crucial: resets InputSystem's internal state monitors and virtual devices
    }

    [UnityTearDown]
    public IEnumerator StopNetwork()
    {
        yield return NetworkTestCleanup.StopNetwork();
    }

    [UnityTest]
    public IEnumerator W_MovesForward()
    {
        yield return Load();
        Press(_keyboard.wKey);
        float endTime = Time.time + _timeoutSeconds;
        while (_sheep.ForwardSpeed <= _minimumMoveSpeed && Time.time < endTime)
        {
            yield return null;
        }
        Assert.That(_sheep.ForwardSpeed, Is.GreaterThan(_minimumMoveSpeed));
    }

    [UnityTest]
    public IEnumerator S_MovesBackward()
    {
        yield return Load();
        Press(_keyboard.sKey);
        float endTime = Time.time + _timeoutSeconds;
        while (_sheep.ForwardSpeed >= -_minimumMoveSpeed && Time.time < endTime)
        {
            yield return null;
        }
        Assert.That(_sheep.ForwardSpeed, Is.LessThan(-_minimumMoveSpeed));
    }

    [UnityTest]
    public IEnumerator D_StrafesRight()
    {
        yield return Load();
        Press(_keyboard.dKey);
        float endTime = Time.time + _timeoutSeconds;
        while (_sheep.SideSpeed <= _minimumMoveSpeed && Time.time < endTime)
        {
            yield return null;
        }
        Assert.That(_sheep.SideSpeed, Is.GreaterThan(_minimumMoveSpeed));
    }

    [UnityTest]
    public IEnumerator A_StrafesLeft()
    {
        yield return Load();
        Press(_keyboard.aKey);
        float endTime = Time.time + _timeoutSeconds;
        while (_sheep.SideSpeed >= -_minimumMoveSpeed && Time.time < endTime)
        {
            yield return null;
        }
        Assert.That(_sheep.SideSpeed, Is.LessThan(-_minimumMoveSpeed));
    }

    [UnityTest]
    public IEnumerator NoInput_StaysStill()
    {
        yield return Load();
        Vector3 start = _sheep.transform.position;
        float endTime = Time.time + _timeoutSeconds;
        while (Vector3.Distance(new Vector3(start.x, 0, start.z), new Vector3(_sheep.transform.position.x, 0, _sheep.transform.position.z)) >= 0.01f && Time.time < endTime)
        {
            yield return null;
        }
        Assert.That(Vector3.Distance(
            new Vector3(start.x, 0, start.z),
            new Vector3(_sheep.transform.position.x, 0, _sheep.transform.position.z)), Is.LessThan(0.01f));
    }

    [UnityTest]
    public IEnumerator Shift_WithW_Sprints()
    {
        yield return Load();
        Press(_keyboard.wKey);
        yield return null;
        Press(_keyboard.leftShiftKey);
        float endTime = Time.time + _timeoutSeconds;
        while (!_sheep.IsSprinting && Time.time < endTime)
        {
            yield return null;
        }
        Assert.That(_sheep.IsSprinting, Is.True,
            $"Owner: {_sheep.isOwner}, InputEnabled: {_sheep.InputEnabled}, ForwardSpeed: {_sheep.ForwardSpeed}");
    }

    [UnityTest]
    public IEnumerator Shift_Alone_DoesNotSprint()
    {
        yield return Load();
        Press(_keyboard.leftShiftKey);
        float endTime = Time.time + _timeoutSeconds;
        while (_sheep.IsSprinting && Time.time < endTime)
        {
            yield return null;
        }
        Assert.That(_sheep.IsSprinting, Is.False);
    }

    [UnityTest]
    public IEnumerator Space_Jumps()
    {
        yield return Load();

        Assert.That(_sheep.IsGrounded, Is.True, "Sheep isn't grounded before the jump.");

        float startY = _sheep.transform.position.y;
        float maxY = startY;

        Press(_keyboard.spaceKey);
        yield return null;
        Release(_keyboard.spaceKey);

        float endTime = Time.time + _timeoutSeconds;
        while (maxY - startY < 0.5f && Time.time < endTime)
        {
            maxY = Mathf.Max(maxY, _sheep.transform.position.y);
            yield return null;
        }
        Assert.That(maxY - startY, Is.GreaterThan(0.5f), "Sheep did not rise.");
    }

    [UnityTest]
    public IEnumerator ReleaseShift_WhileHoldingW_ReturnsToWalking()
    {
        yield return Load();

        // Start walking and then sprinting
        Press(_keyboard.wKey);
        yield return null;
        Press(_keyboard.leftShiftKey);

        // Wait until the sheep actually reaches sprint speed (max 2 sec)
        yield return new WaitUntil(
            () => _sheep.IsSprinting && _sheep.ForwardSpeed > 1.5f,
            System.TimeSpan.FromSeconds(2),
            () => Assert.Fail($"Sheep did not reach sprint speed (IsSprinting: {_sheep.IsSprinting}, Speed: {_sheep.ForwardSpeed}).")
        );

        // Release Shift while keeping W held
        Release(_keyboard.leftShiftKey);

        // Wacht tot het schaap weer is afgeremd naar normale loopsnelheid (max 2 sec)
        yield return new WaitUntil(
            () => !_sheep.IsSprinting && _sheep.ForwardSpeed <= 1.05f,
            System.TimeSpan.FromSeconds(2),
            () => Assert.Fail($"Sheep did not return to walking speed (IsSprinting: {_sheep.IsSprinting}, Speed: {_sheep.ForwardSpeed}).")
        );
    }

    [UnityTest]
    public IEnumerator WAndD_MovesDiagonallyForwardRight()
    {
        yield return Load();
        Vector3 startPos = _sheep.transform.position;

        Press(_keyboard.wKey);
        yield return null;
        Press(_keyboard.dKey);

        float endTime = Time.time + _timeoutSeconds;
        while ((_sheep.ForwardSpeed <= _minimumMoveSpeed || _sheep.SideSpeed <= _minimumMoveSpeed) && Time.time < endTime)
        {
            yield return null;
        }

        Assert.That(_sheep.ForwardSpeed, Is.GreaterThan(_minimumMoveSpeed), "Sheep did not move forward.");
        Assert.That(_sheep.SideSpeed, Is.GreaterThan(_minimumMoveSpeed), "Sheep did not move sideways.");

        yield return new WaitForSeconds(0.3f);

        // Check the actual movement on the X/Z plane
        Vector3 delta = _sheep.transform.position - startPos;
        delta.y = 0f;

        Assert.That(delta.magnitude, Is.GreaterThan(0.1f), "Sheep did not move significantly.");

        // Calculate the local movement direction relative to the sheep's orientation
        Vector3 localDirection = _sheep.transform.InverseTransformDirection(delta.normalized);

        // For diagonal movement, both x and z should be greater than 0 (ideally around ~0.707)
        Assert.That(localDirection.z, Is.GreaterThan(0.3f), "Movement should have a forward component.");
        Assert.That(localDirection.x, Is.GreaterThan(0.3f), "Movement should have a right component.");
    }

}