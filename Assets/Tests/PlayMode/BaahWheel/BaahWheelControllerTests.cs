using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

[Category("Baah Wheel")]
public class BaahWheelControllerTests
{
    private const string _PrefabPath = "Assets/Level/Prefabs/BaahWheel/BaahWheelCanvas.prefab";

    private GameObject _canvasInstance;
    private BaahWheelController _controller;
    private BaahWheelView _view;

    private readonly List<bool> _openStates = new List<bool>();
    private readonly List<string> _confirmedSentences = new List<string>();

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        GameObject prefab = null;
#if UNITY_EDITOR
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(_PrefabPath);
#endif
        Assert.That(prefab, Is.Not.Null, $"Prefab not found at {_PrefabPath}");

        _canvasInstance = Object.Instantiate(prefab);
        _controller = _canvasInstance.GetComponentInChildren<BaahWheelController>();
        _view = _canvasInstance.GetComponentInChildren<BaahWheelView>();

        Assert.That(_controller, Is.Not.Null, "No BaahWheelController on the prefab.");
        Assert.That(_controller.enabled, Is.True, "Controller disabled itself, check Phrases and View on the prefab.");

        _openStates.Clear();
        _confirmedSentences.Clear();
        _controller.OpenStateChanged += _openStates.Add;
        _controller.SentenceConfirmed += _confirmedSentences.Add;

        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Object.Destroy(_canvasInstance);
        yield return null;
    }

    private void PointAtCenter()
    {
        _controller.MovePointer(-_controller.Pointer + Vector2.up * _view.CenterRadius * 0.5f);
    }

    private void PointAtSlot(int slotIndex)
    {
        float middleOfRing = (_view._innerRadius + _view._outerRadius) * 0.5f;
        _controller.MovePointer(-_controller.Pointer + RadialSelection.GetSlotDirection(slotIndex) * middleOfRing);
    }

    private int FindSlot(BaahWheelSlotKind kind)
    {
        for (int i = 0; i < BaahWheelState.SlotCount; i++)
        {
            if (_controller.State.Slots[i].Kind == kind)
            {
                return i;
            }
        }

        return -1;
    }

    private int FindSelectableWordSlot()
    {
        for (int i = 0; i < BaahWheelState.SlotCount; i++)
        {
            BaahWheelSlot slot = _controller.State.Slots[i];

            if (slot.Kind == BaahWheelSlotKind.Word && _view.IsSlotSelectable(i) && !BaahSentence.IsPunctuation(slot.Label))
            {
                return i;
            }
        }

        return -1;
    }

    private void OpenFirstCategory()
    {
        _controller.Open();

        int categorySlot = FindSlot(BaahWheelSlotKind.Category);
        Assert.That(categorySlot, Is.Not.EqualTo(-1), "No categories in the phrases asset.");

        PointAtSlot(categorySlot);
        _controller.Click();
    }

    private string ClickFirstWord()
    {
        int wordSlot = FindSelectableWordSlot();
        Assert.That(wordSlot, Is.Not.EqualTo(-1), "First category has no selectable words.");

        string word = _controller.State.Slots[wordSlot].Label;
        PointAtSlot(wordSlot);
        _controller.Click();
        return word;
    }

    private bool OpenCategoryWithMultiplePages()
    {
        _controller.Open();

        for (int i = 0; i < BaahWheelState.SlotCount; i++)
        {
            if (_controller.State.Slots[i].Kind != BaahWheelSlotKind.Category)
            {
                continue;
            }

            PointAtSlot(i);
            _controller.Click();

            if (_controller.State.PageCount > 1)
            {
                return true;
            }

            PointAtCenter();
            _controller.Click();
        }

        return false;
    }

    [Test]
    public void BeforeOpen_WheelIsHidden()
    {
        Assert.That(_controller.IsOpen, Is.False);
        Assert.That(_view.IsVisible, Is.False);
    }

    [Test]
    public void Open_ShowsCategoriesWithCancelInCenter()
    {
        _controller.Open();

        Assert.That(_controller.IsOpen, Is.True);
        Assert.That(_view.IsVisible, Is.True);
        Assert.That(_controller.State.Mode, Is.EqualTo(BaahWheelState.WheelMode.Categories));
        Assert.That(_view._centerLabel.text, Is.EqualTo(_view._cancelText));
    }

    [Test]
    public void Open_Twice_RaisesOpenStateChangedOnce()
    {
        _controller.Open();
        _controller.Open();

        Assert.That(_openStates, Is.EqualTo(new[] { true }));
    }

    [Test]
    public void Close_HidesWheelAndRaisesOpenStateChanged()
    {
        _controller.Open();
        _controller.Close(true);

        Assert.That(_controller.IsOpen, Is.False);
        Assert.That(_view.IsVisible, Is.False);
        Assert.That(_openStates, Is.EqualTo(new[] { true, false }));
    }

    [Test]
    public void Close_WithEmptySentence_DoesNotConfirm()
    {
        _controller.Open();
        _controller.Close(true);

        Assert.That(_confirmedSentences, Is.Empty);
    }

    [Test]
    public void ClickCenter_OnMainWheel_CancelsAndCloses()
    {
        _controller.Open();
        PointAtCenter();

        Assert.That(_controller.CurrentTarget, Is.EqualTo(BaahWheelTarget.Center()));

        _controller.Click();

        Assert.That(_controller.IsOpen, Is.False);
        Assert.That(_confirmedSentences, Is.Empty);
    }

    [Test]
    public void MovePointer_FarOutside_IsClampedToWheelRadius()
    {
        _controller.Open();
        _controller.MovePointer(Vector2.right * 10000f);

        Assert.That(_controller.Pointer.magnitude, Is.EqualTo(_view.PointerRadius).Within(0.001f));
    }

    [Test]
    public void ClickCategory_ShowsWordsWithBackInCenter()
    {
        OpenFirstCategory();

        Assert.That(_controller.State.Mode, Is.EqualTo(BaahWheelState.WheelMode.Words));
        Assert.That(_view._centerLabel.text, Is.EqualTo(_view._backText));
    }

    [Test]
    public void ClickWord_AddsWordToSentenceAndPreview()
    {
        OpenFirstCategory();
        string word = ClickFirstWord();

        Assert.That(_controller.SentenceText, Is.EqualTo(BaahSentence.Build(new[] { word })));
        Assert.That(_view._sentenceText.text, Is.EqualTo(_controller.SentenceText));
    }

    [Test]
    public void ClickCenter_InCategory_GoesBackAndKeepsSentence()
    {
        OpenFirstCategory();
        ClickFirstWord();
        string sentence = _controller.SentenceText;

        PointAtCenter();
        _controller.Click();

        Assert.That(_controller.IsOpen, Is.True);
        Assert.That(_controller.State.Mode, Is.EqualTo(BaahWheelState.WheelMode.Categories));
        Assert.That(_controller.SentenceText, Is.EqualTo(sentence));
    }

    [Test]
    public void UndoLastWord_RemovesWordAndShowsEmptyPreview()
    {
        OpenFirstCategory();
        ClickFirstWord();

        _controller.UndoLastWord();

        Assert.That(_controller.SentenceText, Is.Empty);
        Assert.That(_view._sentenceText.text, Is.EqualTo(_view._emptySentenceText));
    }

    [Test]
    public void Close_WithWords_ConfirmsSentenceOnce()
    {
        OpenFirstCategory();
        ClickFirstWord();
        string sentence = _controller.SentenceText;

        _controller.Close(true);

        Assert.That(_confirmedSentences, Is.EqualTo(new[] { sentence }));
    }

    [Test]
    public void Reopen_AfterConfirm_StartsWithEmptySentence()
    {
        OpenFirstCategory();
        ClickFirstWord();
        _controller.Close(true);

        _controller.Open();

        Assert.That(_controller.SentenceText, Is.Empty);
        Assert.That(_controller.State.Mode, Is.EqualTo(BaahWheelState.WheelMode.Categories));
    }

    [Test]
    public void ClickCenter_OnMainWheel_WithWords_DoesNotConfirm()
    {
        OpenFirstCategory();
        ClickFirstWord();
        PointAtCenter();
        _controller.Click();

        PointAtCenter();
        _controller.Click();

        Assert.That(_controller.IsOpen, Is.False);
        Assert.That(_confirmedSentences, Is.Empty);
    }

    [Test]
    public void FullSentence_WordIsDisabledAndClickDoesNothing()
    {
        OpenFirstCategory();
        int wordSlot = FindSelectableWordSlot();
        Assert.That(wordSlot, Is.Not.EqualTo(-1), "First category has no selectable words.");

        PointAtSlot(wordSlot);

        for (int i = 0; i < 100 && _view.IsSlotSelectable(wordSlot); i++)
        {
            _controller.Click();
        }

        Assert.That(_view.IsSlotSelectable(wordSlot), Is.False, "Word never became disabled.");

        string fullSentence = _controller.SentenceText;
        _controller.Click();

        Assert.That(_controller.SentenceText, Is.EqualTo(fullSentence));
    }

    [Test]
    public void Scroll_OnMainWheel_DoesNothing()
    {
        _controller.Open();
        _controller.Scroll(1);

        Assert.That(_controller.State.Page, Is.EqualTo(0));
    }

    [Test]
    public void Scroll_CategoryWithMultiplePages_ChangesPageAndWrapsAround()
    {
        if (!OpenCategoryWithMultiplePages())
        {
            Assert.Ignore("No category with more words than fit on one page.");
        }

        int pageCount = _controller.State.PageCount;

        _controller.Scroll(1);
        Assert.That(_controller.State.Page, Is.EqualTo(1));
        Assert.That(_view._pageText.text, Is.EqualTo($"2 / {pageCount}"));

        _controller.Scroll(-2);
        Assert.That(_controller.State.Page, Is.EqualTo(pageCount - 1));
    }
}