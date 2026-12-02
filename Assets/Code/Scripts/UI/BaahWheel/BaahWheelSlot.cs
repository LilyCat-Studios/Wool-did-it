public enum BaahWheelSlotKind
{
    Empty,
    Category,
    Word,
    Back
}

public readonly struct BaahWheelSlot
{
    public const string BackLabel = "Back";

    public BaahWheelSlotKind Kind { get; }
    public string Label { get; }
    public int Index { get; }

    private BaahWheelSlot(BaahWheelSlotKind kind, string label, int index)
    {
        Kind = kind;
        Label = label;
        Index = index;
    }

    public static BaahWheelSlot Empty => new BaahWheelSlot(BaahWheelSlotKind.Empty, string.Empty, -1);
    public static BaahWheelSlot Back => new BaahWheelSlot(BaahWheelSlotKind.Back, BackLabel, -1);

    public static BaahWheelSlot Category(int categoryIndex, string name) =>
        new BaahWheelSlot(BaahWheelSlotKind.Category, name, categoryIndex);
    
    public static BaahWheelSlot Word(int wordIndex, string word) =>
        new BaahWheelSlot(BaahWheelSlotKind.Word, word, wordIndex);

    public override string ToString() => $"{Kind} - '{Label}' ({Index})";
}