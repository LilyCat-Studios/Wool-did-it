using System;

public enum BaahWheelTargetKind
{
    None,
    Slot,
    Undo,
    Cancel
}

public readonly struct BaahWheelTarget : IEquatable<BaahWheelTarget>
{
    public BaahWheelTargetKind Kind { get; }
    public int SlotIndex { get; }

    private BaahWheelTarget(BaahWheelTargetKind kind, int slotIndex)
    {
        Kind = kind;
        SlotIndex = slotIndex;
    }

    public static BaahWheelTarget None() => new BaahWheelTarget(BaahWheelTargetKind.None, -1);
    public static BaahWheelTarget Undo() => new BaahWheelTarget(BaahWheelTargetKind.Undo, -1);
    public static BaahWheelTarget Cancel() => new BaahWheelTarget(BaahWheelTargetKind.Cancel, -1);

    public static BaahWheelTarget Slot(int slotIndex) => new BaahWheelTarget(BaahWheelTargetKind.Slot, slotIndex);

    public bool Equals(BaahWheelTarget other) => Kind == other.Kind && SlotIndex == other.SlotIndex;
    public override bool Equals(object obj) => obj is BaahWheelTarget other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Kind, SlotIndex);

    public static bool operator ==(BaahWheelTarget left, BaahWheelTarget right) => left.Equals(right);
    public static bool operator !=(BaahWheelTarget left, BaahWheelTarget right) => !left.Equals(right);

    public override string ToString() => Kind == BaahWheelTargetKind.Slot ? $"Slot({SlotIndex})" : Kind.ToString();
}