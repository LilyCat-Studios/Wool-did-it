using NUnit.Framework;
using UnityEngine;

[Category("Baah Wheel")]
public class RadialSelectionTests
{
    private const float Tolerance = 0.0001f;
    private const float CenterRadius = 80f;

    private static Vector2 DirectionFromAngle(float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
    }

    [TestCase(0, 0f, 1f)]   // north
    [TestCase(2, 1f, 0f)]   // east
    [TestCase(4, 0f, -1f)]  // south (Back)
    [TestCase(6, -1f, 0f)]  // west
    public void GetSlotDirection_MainDirections(int slot, float expectedX, float expectedY)
    {
        Vector2 direction = RadialSelection.GetSlotDirection(slot);

        Assert.That(direction.x, Is.EqualTo(expectedX).Within(Tolerance));
        Assert.That(direction.y, Is.EqualTo(expectedY).Within(Tolerance));
    }

    [Test]
    public void GetSlotDirection_Slot1_IsNorthEast()
    {
        Vector2 direction = RadialSelection.GetSlotDirection(1);
        float expected = Mathf.Sqrt(0.5f);

        Assert.That(direction.x, Is.EqualTo(expected).Within(Tolerance));
        Assert.That(direction.y, Is.EqualTo(expected).Within(Tolerance));
    }

    [Test]
    public void GetSlotDirection_IsUnitLength()
    {
        for (int slot = 0; slot < BaahWheelState.SlotCount; slot++)
            Assert.That(RadialSelection.GetSlotDirection(slot).magnitude, Is.EqualTo(1f).Within(Tolerance), $"Slot {slot}");
    }

    [TestCase(0f, 1f, ExpectedResult = 0f)]
    [TestCase(1f, 1f, ExpectedResult = 45f)]
    [TestCase(1f, 0f, ExpectedResult = 90f)]
    [TestCase(0f, -1f, ExpectedResult = 180f)]
    [TestCase(-1f, 0f, ExpectedResult = 270f)]
    public float GetClockwiseAngleFromNorth_MainDirections(float x, float y)
    {
        return Mathf.Round(RadialSelection.GetClockwiseAngleFromNorth(new Vector2(x, y)));
    }

    [Test]
    public void GetClockwiseAngleFromNorth_IsNeverNegative()
    {
        float angle = RadialSelection.GetClockwiseAngleFromNorth(new Vector2(-0.01f, 1f));

        Assert.That(angle, Is.GreaterThanOrEqualTo(0f));
        Assert.That(angle, Is.LessThan(360f));
    }

    [Test]
    public void GetSlotIndex_SlotDirection_ReturnsSameSlot()
    {
        for (int slot = 0; slot < BaahWheelState.SlotCount; slot++)
            Assert.That(RadialSelection.GetSlotIndex(RadialSelection.GetSlotDirection(slot)), Is.EqualTo(slot), $"Slot {slot}");
    }

    [TestCase(22.4f, ExpectedResult = 0)]
    [TestCase(22.6f, ExpectedResult = 1)]
    [TestCase(157.4f, ExpectedResult = 3)]
    [TestCase(157.6f, ExpectedResult = 4)]
    [TestCase(337.4f, ExpectedResult = 7)]
    [TestCase(337.6f, ExpectedResult = 0)]
    [TestCase(359.9f, ExpectedResult = 0)]
    public int GetSlotIndex_NearBoundaries(float degrees)
    {
        return RadialSelection.GetSlotIndex(DirectionFromAngle(degrees));
    }

    [Test]
    public void GetSlotIndex_LengthDoesNotMatter()
    {
        Assert.That(RadialSelection.GetSlotIndex(new Vector2(0f, 0.5f)), Is.EqualTo(0));
        Assert.That(RadialSelection.GetSlotIndex(new Vector2(0f, 500f)), Is.EqualTo(0));
    }

    [Test]
    public void GetTarget_PointerOnCentre_ReturnsNone()
    {
        Assert.That(RadialSelection.GetTarget(Vector2.zero, CenterRadius), Is.EqualTo(BaahWheelTarget.None()));
    }

    [Test]
    public void GetTarget_InsideCentreLeft_ReturnsCancel()
    {
        Assert.That(RadialSelection.GetTarget(new Vector2(-20f, 10f), CenterRadius), Is.EqualTo(BaahWheelTarget.Cancel()));
    }

    [Test]
    public void GetTarget_InsideCentreRight_ReturnsUndo()
    {
        Assert.That(RadialSelection.GetTarget(new Vector2(20f, -10f), CenterRadius), Is.EqualTo(BaahWheelTarget.Undo()));
    }

    [Test]
    public void GetTarget_InsideCentreStraightUp_ReturnsCancel()
    {
        // x == 0 belongs to the left half.
        Assert.That(RadialSelection.GetTarget(new Vector2(0f, 20f), CenterRadius), Is.EqualTo(BaahWheelTarget.Cancel()));
    }

    [Test]
    public void GetTarget_OnCentreEdge_StillCentre()
    {
        Assert.That(RadialSelection.GetTarget(new Vector2(-CenterRadius, 0f), CenterRadius), Is.EqualTo(BaahWheelTarget.Cancel()));
    }

    [Test]
    public void GetTarget_JustOutsideCentre_ReturnsSlot()
    {
        BaahWheelTarget target = RadialSelection.GetTarget(new Vector2(0f, CenterRadius + 1f), CenterRadius);

        Assert.That(target, Is.EqualTo(BaahWheelTarget.Slot(0)));
    }

    [Test]
    public void GetTarget_FarSouth_ReturnsBackSlot()
    {
        BaahWheelTarget target = RadialSelection.GetTarget(new Vector2(0f, -200f), CenterRadius);

        Assert.That(target.Kind, Is.EqualTo(BaahWheelTargetKind.Slot));
        Assert.That(target.SlotIndex, Is.EqualTo(BaahWheelState.BackSlotIndex));
    }

    [Test]
    public void Target_Equality()
    {
        Assert.That(BaahWheelTarget.Slot(3) == BaahWheelTarget.Slot(3), Is.True);
        Assert.That(BaahWheelTarget.Slot(3) != BaahWheelTarget.Slot(4), Is.True);
        Assert.That(BaahWheelTarget.Undo() != BaahWheelTarget.Cancel(), Is.True);
        Assert.That(BaahWheelTarget.None().SlotIndex, Is.EqualTo(-1));
    }
}