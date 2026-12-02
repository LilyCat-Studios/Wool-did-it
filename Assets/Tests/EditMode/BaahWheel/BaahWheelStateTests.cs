using System;
using System.Collections.Generic;
using NUnit.Framework;

[Category("Baah Wheel")]
public class BaahWheelStateTests
{
    private static BaahWheelCategory MakeCategory(string name, int wordCount)
    {
        string[] words = new string[wordCount];
        for (int i = 0; i < wordCount; i++)
            words[i] = $"w{i}";

        return new BaahWheelCategory(name, words);
    }

    private static List<BaahWheelCategory> MakeCategories(int count, int wordsPerCategory = 3)
    {
        List<BaahWheelCategory> categories = new List<BaahWheelCategory>();
        for (int i = 0; i < count; i++)
            categories.Add(MakeCategory($"c{i}", wordsPerCategory));

        return categories;
    }

    private static BaahWheelState OpenCategoryWithWords(int wordCount)
    {
        BaahWheelState state = new BaahWheelState(new List<BaahWheelCategory> { MakeCategory("c0", wordCount) });
        state.SelectSlot(0);
        return state;
    }

    [Test]
    public void New_StartsOnMainWheel()
    {
        BaahWheelState state = new BaahWheelState(MakeCategories(8));

        Assert.That(state.Mode, Is.EqualTo(BaahWheelState.WheelMode.Categories));
        Assert.That(state.CategoryIndex, Is.EqualTo(-1));
        Assert.That(state.CurrentCategory, Is.Null);
        Assert.That(state.Page, Is.EqualTo(0));
        Assert.That(state.PageCount, Is.EqualTo(1));
        Assert.That(state.Slots.Count, Is.EqualTo(BaahWheelState.SlotCount));
    }

    [Test]
    public void New_NullCategories_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new BaahWheelState(null));
    }

    [Test]
    public void New_MoreCategoriesThanSlots_Throws()
    {
        Assert.Throws<ArgumentException>(() => new BaahWheelState(MakeCategories(9)));
    }

    [Test]
    public void MainWheel_ShowsCategoriesInOrderStartingNorth()
    {
        BaahWheelState state = new BaahWheelState(MakeCategories(8));

        for (int i = 0; i < 8; i++)
        {
            Assert.That(state.Slots[i].Kind, Is.EqualTo(BaahWheelSlotKind.Category), $"Slot {i}");
            Assert.That(state.Slots[i].Label, Is.EqualTo($"c{i}"), $"Slot {i}");
            Assert.That(state.Slots[i].Index, Is.EqualTo(i), $"Slot {i}");
        }
    }

    [Test]
    public void MainWheel_FewerCategories_RestIsEmpty()
    {
        BaahWheelState state = new BaahWheelState(MakeCategories(3));

        for (int i = 3; i < 8; i++)
            Assert.That(state.Slots[i].Kind, Is.EqualTo(BaahWheelSlotKind.Empty), $"Slot {i}");
    }

    [Test]
    public void MainWheel_HasNoBackSlot()
    {
        BaahWheelState state = new BaahWheelState(MakeCategories(8));

        foreach (BaahWheelSlot slot in state.Slots)
            Assert.That(slot.Kind, Is.Not.EqualTo(BaahWheelSlotKind.Back));
    }

    [Test]
    public void Select_Category_OpensThatCategoryOnFirstPage()
    {
        BaahWheelState state = new BaahWheelState(MakeCategories(8));

        BaahWheelSlot selected = state.SelectSlot(2);

        Assert.That(selected.Kind, Is.EqualTo(BaahWheelSlotKind.Category));
        Assert.That(state.Mode, Is.EqualTo(BaahWheelState.WheelMode.Words));
        Assert.That(state.CategoryIndex, Is.EqualTo(2));
        Assert.That(state.CurrentCategory.Name, Is.EqualTo("c2"));
        Assert.That(state.Page, Is.EqualTo(0));
    }

    [Test]
    public void CategoryWheel_SouthSlotIsBack()
    {
        BaahWheelState state = OpenCategoryWithWords(3);

        Assert.That(state.Slots[BaahWheelState.BackSlotIndex].Kind, Is.EqualTo(BaahWheelSlotKind.Back));
        Assert.That(state.Slots[BaahWheelState.BackSlotIndex].Label, Is.EqualTo(BaahWheelSlot.BackLabel));
    }

    [Test]
    public void CategoryWheel_SevenWords_FillAllSlotsExceptSouth()
    {
        BaahWheelState state = OpenCategoryWithWords(7);
        int[] expectedSlots = { 0, 1, 2, 3, 5, 6, 7 };

        for (int word = 0; word < expectedSlots.Length; word++)
        {
            BaahWheelSlot slot = state.Slots[expectedSlots[word]];
            Assert.That(slot.Kind, Is.EqualTo(BaahWheelSlotKind.Word), $"Slot {expectedSlots[word]}");
            Assert.That(slot.Label, Is.EqualTo($"w{word}"), $"Slot {expectedSlots[word]}");
            Assert.That(slot.Index, Is.EqualTo(word), $"Slot {expectedSlots[word]}");
        }
    }

    [Test]
    public void CategoryWheel_FewerWords_RestIsEmpty()
    {
        BaahWheelState state = OpenCategoryWithWords(3);

        foreach (int slot in new[] { 3, 5, 6, 7 })
            Assert.That(state.Slots[slot].Kind, Is.EqualTo(BaahWheelSlotKind.Empty), $"Slot {slot}");
    }

    [Test]
    public void CategoryWheel_NoWords_OnlyBack()
    {
        BaahWheelState state = OpenCategoryWithWords(0);

        Assert.That(state.PageCount, Is.EqualTo(1));
        for (int i = 0; i < BaahWheelState.SlotCount; i++)
        {
            BaahWheelSlotKind expected = i == BaahWheelState.BackSlotIndex
                ? BaahWheelSlotKind.Back
                : BaahWheelSlotKind.Empty;

            Assert.That(state.Slots[i].Kind, Is.EqualTo(expected), $"Slot {i}");
        }
    }

    [TestCase(0, ExpectedResult = 1)]
    [TestCase(1, ExpectedResult = 1)]
    [TestCase(7, ExpectedResult = 1)]
    [TestCase(8, ExpectedResult = 2)]
    [TestCase(13, ExpectedResult = 2)]
    [TestCase(14, ExpectedResult = 2)]
    [TestCase(15, ExpectedResult = 3)]
    public int GetPageCount_SevenWordsPerPage(int wordCount)
    {
        return BaahWheelState.GetPageCount(wordCount);
    }

    [TestCase(0, ExpectedResult = 0)]
    [TestCase(3, ExpectedResult = 3)]
    [TestCase(4, ExpectedResult = 5)]
    [TestCase(6, ExpectedResult = 7)]
    public int GetWordSlotIndex_SkipsSouth(int positionOnPage)
    {
        return BaahWheelState.GetWordSlotIndex(positionOnPage);
    }

    [Test]
    public void Scroll_Next_ShowsNextWords()
    {
        BaahWheelState state = OpenCategoryWithWords(13);

        bool changed = state.Scroll(1);

        Assert.That(changed, Is.True);
        Assert.That(state.Page, Is.EqualTo(1));
        Assert.That(state.Slots[0].Label, Is.EqualTo("w7"));
        Assert.That(state.Slots[3].Label, Is.EqualTo("w10"));
        Assert.That(state.Slots[5].Label, Is.EqualTo("w11"));
        Assert.That(state.Slots[6].Label, Is.EqualTo("w12"));
        Assert.That(state.Slots[7].Kind, Is.EqualTo(BaahWheelSlotKind.Empty));
        Assert.That(state.Slots[BaahWheelState.BackSlotIndex].Kind, Is.EqualTo(BaahWheelSlotKind.Back));
    }

    [Test]
    public void Scroll_PastLastPage_WrapsToFirst()
    {
        BaahWheelState state = OpenCategoryWithWords(15); // 3 pages
        state.Scroll(1);
        state.Scroll(1);

        state.Scroll(1);

        Assert.That(state.Page, Is.EqualTo(0));
        Assert.That(state.Slots[0].Label, Is.EqualTo("w0"));
    }

    [Test]
    public void Scroll_BeforeFirstPage_WrapsToLast()
    {
        BaahWheelState state = OpenCategoryWithWords(15); // 3 pages

        state.Scroll(-1);

        Assert.That(state.Page, Is.EqualTo(2));
        Assert.That(state.Slots[0].Label, Is.EqualTo("w14"));
    }

    [Test]
    public void Scroll_OnMainWheel_ReturnsFalse()
    {
        BaahWheelState state = new BaahWheelState(MakeCategories(8));

        Assert.That(state.Scroll(1), Is.False);
        Assert.That(state.Page, Is.EqualTo(0));
    }

    [Test]
    public void Scroll_SinglePage_ReturnsFalse()
    {
        BaahWheelState state = OpenCategoryWithWords(7);

        Assert.That(state.Scroll(1), Is.False);
        Assert.That(state.Page, Is.EqualTo(0));
    }

    [TestCase(0)]
    [TestCase(2)]
    public void Scroll_EndingOnSamePage_ReturnsFalse(int steps)
    {
        BaahWheelState state = OpenCategoryWithWords(13); // 2 pages

        Assert.That(state.Scroll(steps), Is.False);
    }

    [Test]
    public void Select_Word_ReturnsWordAndStaysInCategory()
    {
        BaahWheelState state = OpenCategoryWithWords(13);
        state.Scroll(1);

        BaahWheelSlot selected = state.SelectSlot(0);

        Assert.That(selected.Kind, Is.EqualTo(BaahWheelSlotKind.Word));
        Assert.That(selected.Label, Is.EqualTo("w7"));
        Assert.That(state.Mode, Is.EqualTo(BaahWheelState.WheelMode.Words));
        Assert.That(state.CategoryIndex, Is.EqualTo(0));
        Assert.That(state.Page, Is.EqualTo(1));
    }

    [Test]
    public void Select_Back_ReturnsToMainWheel()
    {
        BaahWheelState state = new BaahWheelState(MakeCategories(8));
        state.SelectSlot(3);

        BaahWheelSlot selected = state.SelectSlot(BaahWheelState.BackSlotIndex);

        Assert.That(selected.Kind, Is.EqualTo(BaahWheelSlotKind.Back));
        Assert.That(state.Mode, Is.EqualTo(BaahWheelState.WheelMode.Categories));
        Assert.That(state.CategoryIndex, Is.EqualTo(-1));
        Assert.That(state.Slots[3].Label, Is.EqualTo("c3"));
    }

    [Test]
    public void Select_SameCategoryAgain_StartsOnFirstPage()
    {
        BaahWheelState state = OpenCategoryWithWords(13);
        state.Scroll(1);
        state.SelectSlot(BaahWheelState.BackSlotIndex);

        state.SelectSlot(0);

        Assert.That(state.Page, Is.EqualTo(0));
        Assert.That(state.Slots[0].Label, Is.EqualTo("w0"));
    }

    [Test]
    public void Select_EmptySlot_ReturnsEmptyAndChangesNothing()
    {
        BaahWheelState state = OpenCategoryWithWords(3);

        BaahWheelSlot selected = state.SelectSlot(7);

        Assert.That(selected.Kind, Is.EqualTo(BaahWheelSlotKind.Empty));
        Assert.That(state.Mode, Is.EqualTo(BaahWheelState.WheelMode.Words));
        Assert.That(state.CategoryIndex, Is.EqualTo(0));
    }

    [TestCase(-1)]
    [TestCase(8)]
    public void Select_OutOfRange_Throws(int slotIndex)
    {
        BaahWheelState state = new BaahWheelState(MakeCategories(8));

        Assert.Throws<ArgumentOutOfRangeException>(() => state.SelectSlot(slotIndex));
    }

    [Test]
    public void ShowCategories_FromCategoryWheel_ResetsToMainWheel()
    {
        BaahWheelState state = OpenCategoryWithWords(13);
        state.Scroll(1);

        state.ShowCategories();

        Assert.That(state.Mode, Is.EqualTo(BaahWheelState.WheelMode.Categories));
        Assert.That(state.Page, Is.EqualTo(0));
        Assert.That(state.PageCount, Is.EqualTo(1));
    }
}