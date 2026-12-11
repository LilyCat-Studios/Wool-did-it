using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class SheepStackTests
{
    // Stack point sits 1m above the sheep's pivot.
    private const float _stackPointHeight = 1f;
    private const float _carrierMultiplier = 0.6f;

    private readonly List<GameObject> _created = new();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in _created)
        {
            if (go != null)
            {
                Object.DestroyImmediate(go);
            }
        }

        _created.Clear();
    }

    private SheepStack CreateSheep(string sheepName, Vector3 position)
    {
        GameObject sheep = new GameObject(sheepName);
        sheep.transform.position = position;

        // RequireComponent adds SheepMovement (and its CharacterController / PlayerInput).
        SheepStack stack = sheep.AddComponent<SheepStack>();
        stack.UseLocalStateForTest();
        stack.SetCarrierSpeedMultiplierForTest(_carrierMultiplier);

        GameObject point = new GameObject("StackPoint");
        point.transform.SetParent(sheep.transform);
        point.transform.localPosition = new Vector3(0f, _stackPointHeight, 0f);
        stack.SetStackPointForTest(point.transform);

        // Awake of SheepMovement ran before the SheepStack existed, so inject it.
        sheep.GetComponent<SheepMovement>().SetStackForTest(stack);

        _created.Add(sheep);
        return stack;
    }

    #region State & Speed Multiplier

    [Test]
    public void NewSheep_IsNotMountedAndHasNoRider()
    {
        SheepStack sheep = CreateSheep("Sheep", Vector3.zero);

        Assert.That(sheep.IsMounted, Is.False);
        Assert.That(sheep.HasRider, Is.False);
    }

    [Test]
    public void StackPoint_ReturnsAssignedTransform()
    {
        SheepStack sheep = CreateSheep("Sheep", new Vector3(2f, 0f, 3f));

        Assert.That(sheep.StackPoint, Is.Not.Null);
        Assert.That(sheep.StackPoint.position.y, Is.EqualTo(_stackPointHeight).Within(0.001f));
    }

    [Test]
    public void SpeedMultiplier_WithoutRider_IsOne()
    {
        SheepStack sheep = CreateSheep("Sheep", Vector3.zero);

        Assert.That(sheep.SpeedMultiplier, Is.EqualTo(1f).Within(0.001f));
    }

    [Test]
    public void SpeedMultiplier_WithRider_UsesCarrierMultiplier()
    {
        SheepStack bottom = CreateSheep("Bottom", Vector3.zero);
        SheepStack top = CreateSheep("Top", Vector3.zero);

        bottom.SetStateForTest(carrier: null, rider: top);

        Assert.That(bottom.HasRider, Is.True);
        Assert.That(bottom.SpeedMultiplier, Is.EqualTo(_carrierMultiplier).Within(0.001f));
    }

    [Test]
    public void SpeedMultiplier_CustomCarrierMultiplier_IsApplied()
    {
        SheepStack bottom = CreateSheep("Bottom", Vector3.zero);
        SheepStack top = CreateSheep("Top", Vector3.zero);
        bottom.SetCarrierSpeedMultiplierForTest(0.4f);

        bottom.SetStateForTest(carrier: null, rider: top);

        Assert.That(bottom.SpeedMultiplier, Is.EqualTo(0.4f).Within(0.001f));
    }

    [Test]
    public void SpeedMultiplier_OnRider_IsOne()
    {
        // Only the bottom sheep is slowed.
        SheepStack bottom = CreateSheep("Bottom", Vector3.zero);
        SheepStack top = CreateSheep("Top", Vector3.zero);

        top.TryMount(bottom);

        Assert.That(top.IsMounted, Is.True);
        Assert.That(top.SpeedMultiplier, Is.EqualTo(1f).Within(0.001f));
    }

    #endregion

    #region CanMount Validation

    [Test]
    public void CanMount_NearbySheep_ReturnsTrue()
    {
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack target = CreateSheep("Target", new Vector3(1f, 0f, 0f));

        Assert.That(rider.CanMount(target), Is.True);
    }

    [Test]
    public void CanMount_Null_ReturnsFalse()
    {
        SheepStack rider = CreateSheep("Rider", Vector3.zero);

        Assert.That(rider.CanMount(null), Is.False);
    }

    [Test]
    public void CanMount_Self_ReturnsFalse()
    {
        SheepStack rider = CreateSheep("Rider", Vector3.zero);

        Assert.That(rider.CanMount(rider), Is.False);
    }

    [Test]
    public void CanMount_TargetTooFarHorizontally_ReturnsFalse()
    {
        // Default _maxMountDistance is 2.5m.
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack target = CreateSheep("Target", new Vector3(5f, 0f, 0f));

        Assert.That(rider.CanMount(target), Is.False);
    }

    [Test]
    public void CanMount_TargetTooHigh_ReturnsFalse()
    {
        // Default _maxHeightDifference is 2.5m (stack point is 1m above the target pivot).
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack target = CreateSheep("Target", new Vector3(1f, 5f, 0f));

        Assert.That(rider.CanMount(target), Is.False);
    }

    [Test]
    public void CanMount_TargetTooLow_ReturnsFalse()
    {
        SheepStack rider = CreateSheep("Rider", new Vector3(0f, 10f, 0f));
        SheepStack target = CreateSheep("Target", new Vector3(1f, 0f, 0f));

        Assert.That(rider.CanMount(target), Is.False);
    }

    [Test]
    public void CanMount_RiderAlreadyMounted_ReturnsFalse()
    {
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack other = CreateSheep("Other", new Vector3(1f, 0f, 0f));
        SheepStack target = CreateSheep("Target", new Vector3(0f, 0f, 1f));
        rider.SetStateForTest(carrier: other, rider: null);

        Assert.That(rider.CanMount(target), Is.False);
    }

    [Test]
    public void CanMount_RiderAlreadyCarriesSomeone_ReturnsFalse()
    {
        // Max stack height 2: a bottom sheep cannot climb onto another sheep.
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack passenger = CreateSheep("Passenger", Vector3.zero);
        SheepStack target = CreateSheep("Target", new Vector3(1f, 0f, 0f));
        rider.SetStateForTest(carrier: null, rider: passenger);

        Assert.That(rider.CanMount(target), Is.False);
    }

    [Test]
    public void CanMount_TargetAlreadyMounted_ReturnsFalse()
    {
        // Max stack height 2: nobody can stand on a sheep that is itself on top.
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack target = CreateSheep("Target", new Vector3(1f, 0f, 0f));
        SheepStack bottom = CreateSheep("Bottom", new Vector3(2f, 0f, 0f));
        target.SetStateForTest(carrier: bottom, rider: null);

        Assert.That(rider.CanMount(target), Is.False);
    }

    [Test]
    public void CanMount_TargetAlreadyHasRider_ReturnsFalse()
    {
        // Only one rider per sheep.
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack target = CreateSheep("Target", new Vector3(1f, 0f, 0f));
        SheepStack existingRider = CreateSheep("ExistingRider", new Vector3(2f, 0f, 0f));
        target.SetStateForTest(carrier: null, rider: existingRider);

        Assert.That(rider.CanMount(target), Is.False);
    }

    #endregion

    #region TryMount (Server)

    [Test]
    public void TryMount_ValidTarget_LinksBothSheep()
    {
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack bottom = CreateSheep("Bottom", new Vector3(1f, 0f, 0f));

        bool result = rider.TryMount(bottom);

        Assert.That(result, Is.True);
        Assert.That(rider.IsMounted, Is.True);
        Assert.That(rider.HasRider, Is.False);
        Assert.That(bottom.HasRider, Is.True);
        Assert.That(bottom.IsMounted, Is.False);
    }

    [Test]
    public void TryMount_InvalidTarget_ChangesNothing()
    {
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack farAway = CreateSheep("FarAway", new Vector3(20f, 0f, 0f));

        bool result = rider.TryMount(farAway);

        Assert.That(result, Is.False);
        Assert.That(rider.IsMounted, Is.False);
        Assert.That(farAway.HasRider, Is.False);
    }

    [Test]
    public void TryMount_ThirdSheepOnTopOfStack_IsRejected()
    {
        SheepStack bottom = CreateSheep("Bottom", Vector3.zero);
        SheepStack top = CreateSheep("Top", new Vector3(1f, 0f, 0f));
        SheepStack third = CreateSheep("Third", new Vector3(0f, 0f, 1f));
        top.TryMount(bottom);

        // Neither the rider nor the bottom sheep accepts another sheep.
        Assert.That(third.TryMount(top), Is.False);
        Assert.That(third.TryMount(bottom), Is.False);
        Assert.That(third.IsMounted, Is.False);
    }

    [Test]
    public void TryMount_BottomSheepCannotClimbOnAnotherSheep()
    {
        SheepStack bottom = CreateSheep("Bottom", Vector3.zero);
        SheepStack top = CreateSheep("Top", new Vector3(1f, 0f, 0f));
        SheepStack other = CreateSheep("Other", new Vector3(0f, 0f, 1f));
        top.TryMount(bottom);

        Assert.That(bottom.TryMount(other), Is.False);
        Assert.That(bottom.IsMounted, Is.False);
        Assert.That(other.HasRider, Is.False);
    }

    [Test]
    public void TryMount_RiderAlreadyMounted_CannotMountSecondSheep()
    {
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack first = CreateSheep("First", new Vector3(1f, 0f, 0f));
        SheepStack second = CreateSheep("Second", new Vector3(0f, 0f, 1f));
        rider.TryMount(first);

        Assert.That(rider.TryMount(second), Is.False);
        Assert.That(second.HasRider, Is.False);
        Assert.That(first.HasRider, Is.True);
    }

    #endregion

    #region Dismount (Server)

    [Test]
    public void ClearCarrierServer_ClearsBothSides()
    {
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack bottom = CreateSheep("Bottom", new Vector3(1f, 0f, 0f));
        rider.TryMount(bottom);

        rider.ClearCarrierServer();

        Assert.That(rider.IsMounted, Is.False);
        Assert.That(bottom.HasRider, Is.False);
    }

    [Test]
    public void ClearCarrierServer_WhenNotMounted_DoesNothing()
    {
        SheepStack sheep = CreateSheep("Sheep", Vector3.zero);

        Assert.DoesNotThrow(() => sheep.ClearCarrierServer());
        Assert.That(sheep.IsMounted, Is.False);
    }

    [Test]
    public void ClearCarrierServer_RestoresBottomSheepSpeed()
    {
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack bottom = CreateSheep("Bottom", new Vector3(1f, 0f, 0f));
        rider.TryMount(bottom);
        Assert.That(bottom.SpeedMultiplier, Is.EqualTo(_carrierMultiplier).Within(0.001f));

        rider.ClearCarrierServer();

        Assert.That(bottom.SpeedMultiplier, Is.EqualTo(1f).Within(0.001f));
    }

    [Test]
    public void ClearCarrierServer_FreesBottomSheepForNewRider()
    {
        SheepStack first = CreateSheep("First", Vector3.zero);
        SheepStack bottom = CreateSheep("Bottom", new Vector3(1f, 0f, 0f));
        SheepStack second = CreateSheep("Second", new Vector3(0f, 0f, 1f));
        first.TryMount(bottom);
        Assert.That(second.TryMount(bottom), Is.False);

        first.ClearCarrierServer();

        Assert.That(second.TryMount(bottom), Is.True);
        Assert.That(bottom.HasRider, Is.True);
    }

    #endregion

    #region CanDismount (Grace Time)

    [Test]
    public void CanDismount_WhenNotMounted_ReturnsFalse()
    {
        SheepStack sheep = CreateSheep("Sheep", Vector3.zero);

        Assert.That(sheep.CanDismount, Is.False);
    }

    [Test]
    public void CanDismount_JustMounted_ReturnsFalseDuringGraceTime()
    {
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack bottom = CreateSheep("Bottom", new Vector3(1f, 0f, 0f));
        rider.TryMount(bottom);
        rider.SetMountedAtForTest(Time.time);

        Assert.That(rider.CanDismount, Is.False);
    }

    [Test]
    public void CanDismount_AfterGraceTime_ReturnsTrue()
    {
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack bottom = CreateSheep("Bottom", new Vector3(1f, 0f, 0f));
        rider.TryMount(bottom);
        rider.SetMountedAtForTest(Time.time - 10f);

        Assert.That(rider.CanDismount, Is.True);
    }

    #endregion

    #region Landing Detection

    [Test]
    public void FindLandingTarget_FeetAtStackPoint_ReturnsTarget()
    {
        SheepStack rider = CreateSheep("Rider", new Vector3(0.2f, _stackPointHeight, 0f));
        SheepStack bottom = CreateSheep("Bottom", Vector3.zero);

        Assert.That(rider.FindLandingTarget(new[] { bottom }), Is.SameAs(bottom));
    }

    [Test]
    public void FindLandingTarget_WalkingOnGroundNextToSheep_ReturnsNull()
    {
        // Feet on the ground (1m below the stack point): walking into a sheep must never mount.
        SheepStack walker = CreateSheep("Walker", new Vector3(0.2f, 0f, 0f));
        SheepStack other = CreateSheep("Other", Vector3.zero);

        Assert.That(walker.FindLandingTarget(new[] { other }), Is.Null);
    }

    [Test]
    public void FindLandingTarget_FeetFarAboveStackPoint_ReturnsNull()
    {
        SheepStack rider = CreateSheep("Rider", new Vector3(0f, _stackPointHeight + 2f, 0f));
        SheepStack bottom = CreateSheep("Bottom", Vector3.zero);

        Assert.That(rider.FindLandingTarget(new[] { bottom }), Is.Null);
    }

    [Test]
    public void FindLandingTarget_OutsideRadius_ReturnsNull()
    {
        SheepStack rider = CreateSheep("Rider", new Vector3(3f, _stackPointHeight, 0f));
        SheepStack bottom = CreateSheep("Bottom", Vector3.zero);

        Assert.That(rider.FindLandingTarget(new[] { bottom }), Is.Null);
    }

    [Test]
    public void FindLandingTarget_IgnoresSelfNullAndFullSheep()
    {
        SheepStack rider = CreateSheep("Rider", new Vector3(0f, _stackPointHeight, 0f));
        SheepStack mountedTarget = CreateSheep("MountedTarget", Vector3.zero);
        SheepStack carrierTarget = CreateSheep("CarrierTarget", Vector3.zero);
        SheepStack passenger = CreateSheep("Passenger", new Vector3(10f, 0f, 0f));
        SheepStack floor = CreateSheep("Floor", new Vector3(10f, 0f, 10f));
        mountedTarget.SetStateForTest(carrier: floor, rider: null);
        carrierTarget.SetStateForTest(carrier: null, rider: passenger);

        var candidates = new SheepStack[] { rider, null, mountedTarget, carrierTarget };

        Assert.That(rider.FindLandingTarget(candidates), Is.Null);
    }

    #endregion

    #region Integration With SheepMovement

    [Test]
    public void MountAndDismount_ChangesBottomSheepWalkSpeed()
    {
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack bottom = CreateSheep("Bottom", new Vector3(1f, 0f, 0f));
        SheepMovement bottomMovement = bottom.GetComponent<SheepMovement>();

        float before = WalkForwardSpeed(bottomMovement);
        rider.TryMount(bottom);
        float whileCarrying = WalkForwardSpeed(bottomMovement);
        rider.ClearCarrierServer();
        float after = WalkForwardSpeed(bottomMovement);

        Assert.That(before, Is.EqualTo(3f).Within(0.001f));
        Assert.That(whileCarrying, Is.EqualTo(3f * _carrierMultiplier).Within(0.001f));
        Assert.That(after, Is.EqualTo(3f).Within(0.001f));
    }

    [Test]
    public void Mount_DoesNotSlowTheRider()
    {
        SheepStack rider = CreateSheep("Rider", Vector3.zero);
        SheepStack bottom = CreateSheep("Bottom", new Vector3(1f, 0f, 0f));
        SheepMovement riderMovement = rider.GetComponent<SheepMovement>();

        rider.TryMount(bottom);

        Assert.That(WalkForwardSpeed(riderMovement), Is.EqualTo(3f).Within(0.001f));
    }

    private static float WalkForwardSpeed(SheepMovement movement)
    {
        return movement.CalculateTargetVelocity(
            input: Vector2.up,
            sprintPressed: false,
            camForward: Vector3.forward,
            camRight: Vector3.right).z;
    }

    #endregion
}