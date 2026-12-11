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
    public void MainWheel_CenterActionIsCancel()
    {
        BaahWheelState state = new BaahWheelState(MakeCategories(8));

        Assert.That(state.CenterAction, Is.EqualTo(BaahWheelState.CenterButtonAction.Cancel));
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
    public void CategoryWheel_CenterActionIsBack()
    {
        BaahWheelState state = OpenCategoryWithWords(3);

        Assert.That(state.CenterAction, Is.EqualTo(BaahWheelState.CenterButtonAction.Back));
    }

    [Test]
    public void CategoryWheel_EightWords_FillAllSlots()
    {
        BaahWheelState state = OpenCategoryWithWords(8);

        for (int slot = 0; slot < BaahWheelState.SlotCount; slot++)
        {
            Assert.That(state.Slots[slot].Kind, Is.EqualTo(BaahWheelSlotKind.Word), $"Slot {slot}");
            Assert.That(state.Slots[slot].Label, Is.EqualTo($"w{slot}"), $"Slot {slot}");
            Assert.That(state.Slots[slot].Index, Is.EqualTo(slot), $"Slot {slot}");
        }
    }

    [Test]
    public void CategoryWheel_FewerWords_RestIsEmpty()
    {
        BaahWheelState state = OpenCategoryWithWords(3);

        for (int slot = 3; slot < BaahWheelState.SlotCount; slot++)
            Assert.That(state.Slots[slot].Kind, Is.EqualTo(BaahWheelSlotKind.Empty), $"Slot {slot}");
    }

    [Test]
    public void CategoryWheel_NoWords_AllSlotsEmpty()
    {
        BaahWheelState state = OpenCategoryWithWords(0);

        Assert.That(state.PageCount, Is.EqualTo(1));
        for (int slot = 0; slot < BaahWheelState.SlotCount; slot++)
            Assert.That(state.Slots[slot].Kind, Is.EqualTo(BaahWheelSlotKind.Empty), $"Slot {slot}");
    }

    [TestCase(0, ExpectedResult = 1)]
    [TestCase(1, ExpectedResult = 1)]
    [TestCase(8, ExpectedResult = 1)]
    [TestCase(9, ExpectedResult = 2)]
    [TestCase(16, ExpectedResult = 2)]
    [TestCase(17, ExpectedResult = 3)]
    public int GetPageCount_EightWordsPerPage(int wordCount)
    {
        return BaahWheelState.GetPageCount(wordCount);
    }

    [Test]
    public void Scroll_Next_ShowsNextWords()
    {
        BaahWheelState state = OpenCategoryWithWords(13);

        bool changed = state.Scroll(1);

        Assert.That(changed, Is.True);
        Assert.That(state.Page, Is.EqualTo(1));
        Assert.That(state.Slots[0].Label, Is.EqualTo("w8"));
        Assert.That(state.Slots[4].Label, Is.EqualTo("w12"));
        for (int slot = 5; slot < BaahWheelState.SlotCount; slot++)
            Assert.That(state.Slots[slot].Kind, Is.EqualTo(BaahWheelSlotKind.Empty), $"Slot {slot}");
    }

    [Test]
    public void Scroll_PastLastPage_WrapsToFirst()
    {
        BaahWheelState state = OpenCategoryWithWords(17); // 3 pages
        state.Scroll(1);
        state.Scroll(1);

        state.Scroll(1);

        Assert.That(state.Page, Is.EqualTo(0));
        Assert.That(state.Slots[0].Label, Is.EqualTo("w0"));
    }

    [Test]
    public void Scroll_BeforeFirstPage_WrapsToLast()
    {
        BaahWheelState state = OpenCategoryWithWords(17); // 3 pages

        state.Scroll(-1);

        Assert.That(state.Page, Is.EqualTo(2));
        Assert.That(state.Slots[0].Label, Is.EqualTo("w16"));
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
        BaahWheelState state = OpenCategoryWithWords(8);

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
        Assert.That(selected.Label, Is.EqualTo("w8"));
        Assert.That(state.Mode, Is.EqualTo(BaahWheelState.WheelMode.Words));
        Assert.That(state.CategoryIndex, Is.EqualTo(0));
        Assert.That(state.Page, Is.EqualTo(1));
    }

    [Test]
    public void Select_SameCategoryAgain_StartsOnFirstPage()
    {
        BaahWheelState state = OpenCategoryWithWords(13);
        state.Scroll(1);
        state.ShowCategories();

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
        Assert.That(state.CategoryIndex, Is.EqualTo(-1));
        Assert.That(state.Page, Is.EqualTo(0));
        Assert.That(state.PageCount, Is.EqualTo(1));
        Assert.That(state.CenterAction, Is.EqualTo(BaahWheelState.CenterButtonAction.Cancel));
        Assert.That(state.Slots[0].Kind, Is.EqualTo(BaahWheelSlotKind.Category));
    }
}