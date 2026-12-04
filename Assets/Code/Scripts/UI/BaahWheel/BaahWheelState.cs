using System;
using System.Collections.Generic;

public class BaahWheelState
{
    public const int SlotCount = 8;
    // Slot 0 = north and the rest go clockwise
    public const int BackSlotIndex = 4;
    public const int WordsPerPage = SlotCount - 1;

    public enum WheelMode
    {
        Categories,
        Words
    }

    private readonly IReadOnlyList<BaahWheelCategory> _categories;
    private BaahWheelSlot[] _slots = new BaahWheelSlot[SlotCount];

    public WheelMode Mode { get; private set; }

    // -1 indicates main wheel (no category selected)
    public int CategoryIndex { get; private set; } = -1;

    public BaahWheelCategory CurrentCategory => Mode == WheelMode.Words ? _categories[CategoryIndex] : null;

    public int Page { get; private set; }
    public int PageCount { get; private set; } = 1;

    public IReadOnlyList<BaahWheelSlot> Slots => _slots;

    public BaahWheelState(IReadOnlyList<BaahWheelCategory> categories)
    {
        _categories = categories ?? throw new ArgumentNullException(nameof(categories));

        if (categories.Count > SlotCount)
        {
            throw new ArgumentException($"The main wheel has {SlotCount} slots, but {categories.Count} categories were given", nameof(categories));
        }

        ShowCategories();
    }

    public void ShowCategories()
    {
        Mode = WheelMode.Categories;
        CategoryIndex = -1;
        Page = 0;
        PageCount = 1;

        RefreshSlots();
    }

    public void ShowCategory(int categoryIndex)
    {
        if (categoryIndex < 0 || categoryIndex >= _categories.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(categoryIndex));
        }

        Mode = WheelMode.Words;
        CategoryIndex = categoryIndex;
        Page = 0;
        PageCount = GetPageCount(_categories[categoryIndex].Words.Count);
        RefreshSlots();
    }

    public BaahWheelSlot SelectSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= SlotCount)
        {
            throw new ArgumentOutOfRangeException(nameof(slotIndex));
        }

        BaahWheelSlot slot = _slots[slotIndex];

        switch (slot.Kind)
        {
            case BaahWheelSlotKind.Category:
                ShowCategory(slot.Index);
                break;
            case BaahWheelSlotKind.Back:
                ShowCategories();
                break;
        }
        return slot;
    }

    public bool Scroll(int steps)
    {
        if (Mode != WheelMode.Words || PageCount <= 1)
        {
            return false;
        }

        // Negative mod can result in a negative page number. Adding the mod and then taking mod again ensures it stays positive.
        int newPage = ((Page + steps) % PageCount + PageCount) % PageCount;

        if (newPage == Page)
        {
            return false;
        }

        Page = newPage;
        RefreshSlots();
        return true;
    }

    internal static int GetWordSlotIndex(int positionOnPage)
    {
        // Skips the back slot when calculating the word slot index
        return positionOnPage < BackSlotIndex ? positionOnPage : positionOnPage + 1;
    }

    internal static int GetPageCount(int wordCount)
    {
        // Calculates the number of pages and ensures at least one page exists
        return Math.Max(1, (wordCount + WordsPerPage - 1) / WordsPerPage);
    }

    private void RefreshSlots()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            _slots[i] = BaahWheelSlot.Empty;
        }

        if (Mode == WheelMode.Categories)
        {
            for (int i = 0; i < _categories.Count; i++)
            {
                _slots[i] = BaahWheelSlot.Category(i, _categories[i].Name);
            }

            return;
        }

        _slots[BackSlotIndex] = BaahWheelSlot.Back;

        IReadOnlyList<string> words = _categories[CategoryIndex].Words;
        int firstWordIndex = Page * WordsPerPage;

        for (int position = 0; position < WordsPerPage; position++)
        {
            int wordIndex = firstWordIndex + position;

            if (wordIndex >= words.Count)
            {
                break;
            }

            _slots[GetWordSlotIndex(position)] = BaahWheelSlot.Word(wordIndex, words[wordIndex]);
        }
    }
}