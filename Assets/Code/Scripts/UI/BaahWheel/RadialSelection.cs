using UnityEngine;

public static class RadialSelection
{
    public const float SlotAngle = 360f / BaahWheelState.SlotCount;

    private const float InitialDeadzone = 0.01f;

    public static BaahWheelTarget GetTarget(Vector2 pointer, float centerRadius)
    {
        float distanceSqr = pointer.sqrMagnitude;

        // Pointer is too close to the center, consider it as no selection
        if (distanceSqr < InitialDeadzone)
        {
            return BaahWheelTarget.None();
        }

        // Pointer is within the center radius, decide between undo and cancel based on horizontal direction
        if (distanceSqr <= centerRadius * centerRadius)
        {
            return pointer.x > 0f ? BaahWheelTarget.Undo() : BaahWheelTarget.Cancel();
        }

        return BaahWheelTarget.Slot(GetSlotIndex(pointer));
    }

    public static int GetSlotIndex(Vector2 direction)
    {
        float angle = GetClockwiseAngleFromNorth(direction);
        // Adjusts the angle so that slot 0 is centered at the top (north) and the rest go clockwise
        return Mathf.FloorToInt((angle + SlotAngle * 0.5f) / SlotAngle) % BaahWheelState.SlotCount;
    }

    public static float GetClockwiseAngleFromNorth(Vector2 direction)
    {
        // Atan2 x, y returns the angle in radians between the positive y-axis and the point (x, y) in a clockwise direction
        float angle = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
        // After converting rad to deg, it falls between -180 and 180, so we adjust it to be between 0 and 360
        return angle < 0f ? angle + 360f : angle;
    }

    public static Vector2 GetSlotDirection(int slotIndex)
    {
        float radians = slotIndex * SlotAngle * Mathf.Deg2Rad;
        // Swapped from normal (x = cos, y = sin) to match the clockwise angle calculation from north
        return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
    }
}