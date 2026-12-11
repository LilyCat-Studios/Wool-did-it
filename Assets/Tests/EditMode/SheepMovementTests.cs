using NUnit.Framework;
using UnityEngine;

public class SheepMovementTests
{
    private const float _carrierMultiplier = 0.6f;

    private GameObject _sheepObject;
    private GameObject _riderObject;
    private SheepMovement _movement;

    [SetUp]
    public void SetUp()
    {
        _sheepObject = new GameObject("TestSheep");
        // CharacterController is required by [RequireComponent]
        _movement = _sheepObject.AddComponent<SheepMovement>();
        _movement.InitializeForTest(Vector3.zero);
    }

    [TearDown]
    public void TearDown()
    {
        if (_sheepObject != null)
        {
            Object.DestroyImmediate(_sheepObject);
        }

        if (_riderObject != null)
        {
            Object.DestroyImmediate(_riderObject);
        }
    }

    // Gives the test sheep a SheepStack that carries a rider (the sheep becomes the bottom sheep).
    private SheepStack AttachStackWithRider()
    {
        SheepStack stack = _sheepObject.AddComponent<SheepStack>();
        stack.SetCarrierSpeedMultiplierForTest(_carrierMultiplier);

        _riderObject = new GameObject("TestRider");
        SheepStack rider = _riderObject.AddComponent<SheepStack>();

        stack.SetStateForTest(carrier: null, rider: rider);
        _movement.SetStackForTest(stack);
        return stack;
    }

    // Gives the test sheep a SheepStack without a rider.
    private SheepStack AttachStackWithoutRider()
    {
        SheepStack stack = _sheepObject.AddComponent<SheepStack>();
        stack.SetCarrierSpeedMultiplierForTest(_carrierMultiplier);
        _movement.SetStackForTest(stack);
        return stack;
    }

    #region Target Velocity & Sprinting (Owner Logic)

    [Test]
    public void CalculateTargetVelocity_WalkForward_ReturnsWalkSpeedInCameraDirection()
    {
        Vector3 target = _movement.CalculateTargetVelocity(
            input: Vector2.up,
            sprintPressed: false,
            camForward: Vector3.forward,
            camRight: Vector3.right);

        Assert.That(_movement.IsSprinting, Is.False);
        Assert.That(target.z, Is.EqualTo(3f).Within(0.001f));
        Assert.That(target.x, Is.EqualTo(0f).Within(0.001f));
    }

    [Test]
    public void CalculateTargetVelocity_SprintWhileMovingForward_AppliesSprintMultiplier()
    {
        Vector3 target = _movement.CalculateTargetVelocity(
            input: Vector2.up,
            sprintPressed: true,
            camForward: Vector3.forward,
            camRight: Vector3.right);

        // Default _walkSpeed (3f) * _sprintMultiplier (1.8f) = 5.4f
        Assert.That(_movement.IsSprinting, Is.True);
        Assert.That(target.z, Is.EqualTo(5.4f).Within(0.001f));
    }

    [Test]
    public void CalculateTargetVelocity_SprintWhileStrafingOrBackward_DoesNotSprint()
    {
        // Alternate flow: Sprint button held while moving backward (y <= 0.1f)
        Vector3 target = _movement.CalculateTargetVelocity(
            input: Vector2.down,
            sprintPressed: true,
            camForward: Vector3.forward,
            camRight: Vector3.right);

        Assert.That(_movement.IsSprinting, Is.False);
        Assert.That(target.z, Is.EqualTo(-3f).Within(0.001f));
    }

    [Test]
    public void CalculateTargetVelocity_InputDisabled_ReturnsZeroVelocity()
    {
        // Alternate flow: Menu/map open
        _movement.InputEnabled = false;

        Vector3 target = _movement.CalculateTargetVelocity(
            input: Vector2.up,
            sprintPressed: true,
            camForward: Vector3.forward,
            camRight: Vector3.right);

        Assert.That(_movement.IsSprinting, Is.False);
        Assert.That(target, Is.EqualTo(Vector3.zero));
    }

    #endregion

    #region Stack Speed Multiplier (Bottom Sheep)

    [Test]
    public void CalculateTargetVelocity_StackWithoutRider_KeepsFullSpeed()
    {
        AttachStackWithoutRider();

        Vector3 target = _movement.CalculateTargetVelocity(
            input: Vector2.up,
            sprintPressed: false,
            camForward: Vector3.forward,
            camRight: Vector3.right);

        Assert.That(target.z, Is.EqualTo(3f).Within(0.001f));
    }

    [Test]
    public void CalculateTargetVelocity_WithRider_WalkSpeedIsReduced()
    {
        AttachStackWithRider();

        Vector3 target = _movement.CalculateTargetVelocity(
            input: Vector2.up,
            sprintPressed: false,
            camForward: Vector3.forward,
            camRight: Vector3.right);

        // 3f * 0.6f = 1.8f
        Assert.That(target.z, Is.EqualTo(3f * _carrierMultiplier).Within(0.001f));
    }

    [Test]
    public void CalculateTargetVelocity_WithRider_SprintSpeedIsReduced()
    {
        AttachStackWithRider();

        Vector3 target = _movement.CalculateTargetVelocity(
            input: Vector2.up,
            sprintPressed: true,
            camForward: Vector3.forward,
            camRight: Vector3.right);

        // 3f * 1.8f * 0.6f = 3.24f
        Assert.That(_movement.IsSprinting, Is.True);
        Assert.That(target.z, Is.EqualTo(3f * 1.8f * _carrierMultiplier).Within(0.001f));
    }

    [Test]
    public void CalculateTargetVelocity_WithRider_StrafeSpeedIsReduced()
    {
        AttachStackWithRider();

        Vector3 target = _movement.CalculateTargetVelocity(
            input: Vector2.right,
            sprintPressed: false,
            camForward: Vector3.forward,
            camRight: Vector3.right);

        Assert.That(target.x, Is.EqualTo(3f * _carrierMultiplier).Within(0.001f));
    }

    [Test]
    public void CalculateTargetVelocity_RiderLeaves_SpeedReturnsToNormal()
    {
        SheepStack stack = AttachStackWithRider();
        stack.SetStateForTest(carrier: null, rider: null);

        Vector3 target = _movement.CalculateTargetVelocity(
            input: Vector2.up,
            sprintPressed: false,
            camForward: Vector3.forward,
            camRight: Vector3.right);

        Assert.That(target.z, Is.EqualTo(3f).Within(0.001f));
    }

    [Test]
    public void CalculateTargetVelocity_WithRiderAndInputDisabled_ReturnsZeroVelocity()
    {
        AttachStackWithRider();
        _movement.InputEnabled = false;

        Vector3 target = _movement.CalculateTargetVelocity(
            input: Vector2.up,
            sprintPressed: true,
            camForward: Vector3.forward,
            camRight: Vector3.right);

        Assert.That(target, Is.EqualTo(Vector3.zero));
    }

    #endregion

    #region Mounted State

    [Test]
    public void IsMounted_DefaultsToFalse()
    {
        Assert.That(_movement.IsMounted, Is.False);
    }

    [Test]
    public void SetMounted_OnNonOwner_OnlyUpdatesFlag()
    {
        // Not spawned and not initialised as owner: the CharacterController must stay untouched.
        CharacterController controller = _sheepObject.GetComponent<CharacterController>();

        _movement.SetMounted(true);
        Assert.That(_movement.IsMounted, Is.True);
        Assert.That(controller.enabled, Is.True);

        _movement.SetMounted(false);
        Assert.That(_movement.IsMounted, Is.False);
        Assert.That(controller.enabled, Is.True);
    }

    #endregion

    #region Jump & Gravity

    [Test]
    public void CalculateVerticalVelocity_JumpWhenGrounded_AppliesUpwardVelocity()
    {
        float dt = 0.02f;
        // Expected jump velocity: Sqrt(1.2 * -2 * -20) = Sqrt(48) ≈ 6.9282, minus gravity * dt (-0.4)
        float expected = Mathf.Sqrt(1.2f * -2f * -20f) + (-20f * dt);

        float result = _movement.CalculateVerticalVelocity(
            currentVertical: -2f,
            isGrounded: true,
            jumpPressed: true,
            dt: dt);

        Assert.That(result, Is.EqualTo(expected).Within(0.001f));
    }

    [Test]
    public void CalculateVerticalVelocity_JumpWhileAirborne_IgnoresJumpAndAppliesGravity()
    {
        // Alternate flow: Mid-air jump press
        float dt = 0.02f;
        float initialVertical = 2f;

        float result = _movement.CalculateVerticalVelocity(
            currentVertical: initialVertical,
            isGrounded: false,
            jumpPressed: true,
            dt: dt);

        Assert.That(result, Is.EqualTo(initialVertical + (-20f * dt)).Within(0.001f));
    }

    [Test]
    public void CalculateVerticalVelocity_JumpWhileInputDisabled_IgnoresJumpButAppliesGravity()
    {
        _movement.InputEnabled = false;
        float dt = 0.02f;

        float result = _movement.CalculateVerticalVelocity(
            currentVertical: -5f,
            isGrounded: true,
            jumpPressed: true,
            dt: dt);

        // Clamps to _groundStick (-2f) then applies gravity (-0.4f)
        Assert.That(result, Is.EqualTo(-2.4f).Within(0.001f));
    }

    [Test]
    public void CalculateVerticalVelocity_JumpWithRider_JumpHeightIsNotAffectedBySlowdown()
    {
        // The carrier multiplier only slows horizontal movement.
        AttachStackWithRider();
        float dt = 0.02f;
        float expected = Mathf.Sqrt(1.2f * -2f * -20f) + (-20f * dt);

        float result = _movement.CalculateVerticalVelocity(
            currentVertical: -2f,
            isGrounded: true,
            jumpPressed: true,
            dt: dt);

        Assert.That(result, Is.EqualTo(expected).Within(0.001f));
    }

    #endregion

    #region Animation Values

    [Test]
    public void UpdateAnimationValues_NormalizedToWalkSpeed()
    {
        // Rotate sheep 90 degrees right (facing +X)
        _sheepObject.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

        // Moving +X (forward for sheep) at 3f, +Z (left for sheep) at 1.5f
        _movement.UpdateAnimationValuesInternal(new Vector3(3f, 0f, 1.5f), vertical: -2f);

        Assert.That(_movement.ForwardSpeed, Is.EqualTo(1f).Within(0.001f));
        Assert.That(_movement.SideSpeed, Is.EqualTo(-0.5f).Within(0.001f));
        Assert.That(_movement.VerticalSpeed, Is.EqualTo(-2f).Within(0.001f));
    }

    [Test]
    public void UpdateAnimationValues_WithRider_StillNormalizedToBaseWalkSpeed()
    {
        // The slowed sheep plays a slower walk blend (1.8 / 3 = 0.6).
        AttachStackWithRider();

        _movement.UpdateAnimationValuesInternal(new Vector3(0f, 0f, 1.8f), vertical: 0f);

        Assert.That(_movement.ForwardSpeed, Is.EqualTo(_carrierMultiplier).Within(0.001f));
    }

    #endregion

    #region Remote Smoothing & Teleport Guard

    [Test]
    public void SimulateRemoteStep_NormalMovement_UpdatesVelocityAndAnimation()
    {
        // Move 0.3m forward in 0.1s -> measured speed = 3 m/s (walk speed)
        // Blend = Clamp01(10f * 0.1f) = 1.0f
        _sheepObject.transform.position = new Vector3(0f, 0f, 0.3f);

        _movement.SimulateRemoteStep(0.1f);

        Assert.That(_movement.ForwardSpeed, Is.EqualTo(1f).Within(0.001f));
        Assert.That(_movement.IsSprinting, Is.False);
        Assert.That(_movement.IsGrounded, Is.True);
    }

    [Test]
    public void SimulateRemoteStep_TeleportExceedingThreshold_IgnoresSpike()
    {
        // Alternate flow: Distance > _teleportDistance (3f)
        _sheepObject.transform.position = new Vector3(0f, 0f, 10f);

        _movement.SimulateRemoteStep(0.1f);

        Assert.That(_movement.ForwardSpeed, Is.EqualTo(0f).Within(0.001f));
        Assert.That(_movement.IsSprinting, Is.False);
    }

    [Test]
    public void SimulateRemoteStep_MountSnap_IsTreatedAsTeleport()
    {
        // A rider snapping onto the stack point jumps further than _teleportDistance.
        _sheepObject.transform.position = new Vector3(4f, 1f, 0f);

        _movement.SimulateRemoteStep(0.1f);

        Assert.That(_movement.ForwardSpeed, Is.EqualTo(0f).Within(0.001f));
        Assert.That(_movement.SideSpeed, Is.EqualTo(0f).Within(0.001f));
    }

    [Test]
    public void SimulateRemoteStep_ZeroDeltaTime_IgnoresStepAndPreservesState()
    {
        // Arrange: Give the object an initial valid movement state
        _movement.transform.position = new Vector3(0f, 0f, 5f);
        _movement.SimulateRemoteStep(1f); // Establish a known non-zero speed
        float initialSpeed = _movement.ForwardSpeed;

        // Move the object again before the 0f step
        _movement.transform.position = new Vector3(0f, 0f, 10f);

        // Act: Simulate a zero-time step
        _movement.SimulateRemoteStep(0f);

        // Assert: State was not corrupted with NaN/Infinity and remained unchanged
        Assert.That(_movement.ForwardSpeed, Is.EqualTo(initialSpeed).Within(0.001f));
        Assert.That(float.IsNaN(_movement.ForwardSpeed), Is.False);
    }

    [Test]
    public void SimulateRemoteStep_WithRiderSprintSpeed_IsDetectedAsSprinting()
    {
        // Sprint speed of a slowed sheep: 3 * 1.8 * 0.6 = 3.24 m/s.
        // Threshold with rider: 3 * 0.6 * (1 + 1.8) * 0.5 = 2.52 m/s (without the multiplier it would be 4.2).
        AttachStackWithRider();
        _sheepObject.transform.position = new Vector3(0f, 0f, 0.324f);

        _movement.SimulateRemoteStep(0.1f);

        Assert.That(_movement.IsSprinting, Is.True);
        Assert.That(_movement.ForwardSpeed, Is.EqualTo(3.24f / 3f).Within(0.001f));
    }

    [Test]
    public void SimulateRemoteStep_WithRiderWalkSpeed_IsNotSprinting()
    {
        // Walk speed of a slowed sheep: 3 * 0.6 = 1.8 m/s, below the 2.52 m/s threshold.
        AttachStackWithRider();
        _sheepObject.transform.position = new Vector3(0f, 0f, 0.18f);

        _movement.SimulateRemoteStep(0.1f);

        Assert.That(_movement.IsSprinting, Is.False);
        Assert.That(_movement.ForwardSpeed, Is.EqualTo(_carrierMultiplier).Within(0.001f));
    }

    [Test]
    public void SimulateRemoteStep_WithoutRiderAtSlowedSprintSpeed_IsNotSprinting()
    {
        // Control: the same 3.24 m/s is below the normal 4.2 m/s threshold when no rider is carried.
        AttachStackWithoutRider();
        _sheepObject.transform.position = new Vector3(0f, 0f, 0.324f);

        _movement.SimulateRemoteStep(0.1f);

        Assert.That(_movement.IsSprinting, Is.False);
    }

    #endregion
}
