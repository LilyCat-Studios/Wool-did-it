using System;
using UnityEngine;

public class BaahWheelController : MonoBehaviour
{
    [SerializeField] internal BaahWheelPhrases _phrases;
    [SerializeField] internal BaahWheelView _view;
    [SerializeField, Min(1)] internal int _maxWordCount = BaahSentence.DefaultMaxWordCount;
    [SerializeField, Min(1)] internal int _maxCharacterCount = BaahSentence.DefaultMaxCharacterCount;

    private BaahSentence _sentence;
    private BaahWheelState _state;
    private Predicate<BaahWheelSlot> _canSelectSlot;
    private Vector2 _pointer;
    private bool _hasMoved;

    public bool IsOpen { get; private set; }
    public string SentenceText => _sentence.Text;
    public Vector2 Pointer => _pointer;
    // Nothing is targeted until the pointer has moved, so a click right after opening can't cancel the wheel
    public BaahWheelTarget CurrentTarget => _hasMoved ? RadialSelection.GetTarget(_pointer, _view.CenterRadius) : BaahWheelTarget.None();
    internal BaahWheelState State => _state;
    internal BaahSentence Sentence => _sentence;

    public event Action<string> SentenceConfirmed;
    public event Action<bool> OpenStateChanged;

    private void Awake()
    {
        if (_phrases == null || _view == null)
        {
            enabled = false;
            return;
        }

        _sentence = new BaahSentence(_maxWordCount, _maxCharacterCount);
        _state = new BaahWheelState(_phrases.Categories);

        // Initializes the predicate used to determine if a slot can be selected
        _canSelectSlot = CanSelectSlot;
    }

    public void SetPromptKeys(string confirmKey, string undoKey)
    {
        _view.SetPromptKeys(confirmKey, undoKey);
    }

    public void Open()
    {
        if (IsOpen || !enabled)
        {
            return;
        }

        IsOpen = true;
        _sentence.Clear();
        _state.ShowCategories();
        _pointer = Vector2.zero;
        _hasMoved = false;

        RefreshView();
        _view.Show();

        OpenStateChanged?.Invoke(true);
    }

    public void MovePointer(Vector2 delta)
    {
        if (!IsOpen)
        {
            return;
        }

        // Keep the cursor inside the wheel radius
        _pointer = Vector2.ClampMagnitude(_pointer + delta, _view.PointerRadius);

        if (delta != Vector2.zero)
        {
            _hasMoved = true;
        }

        _view.SetCurrentTarget(CurrentTarget);
    }

    public void Click()
    {
        if (!IsOpen)
        {
            return;
        }

        BaahWheelTarget target = CurrentTarget;

        switch (target.Kind)
        {
            case BaahWheelTargetKind.Center:
            {
                ClickCenter();
                break;
            }
            case BaahWheelTargetKind.Slot:
            {
                SelectSlot(target.SlotIndex);
                break;
            }
        }
    }

    public void Scroll(int steps)
    {
        if (!IsOpen)
        {
            return;
        }

        if (_state.Scroll(steps))
        {
            RefreshView();
        }
    }

    public void Close(bool confirm)
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        _view.Hide();

        string text = _sentence.Text;
        _sentence.Clear();

        OpenStateChanged?.Invoke(false);

        // Only confirm if cancel was not pressed and there is text to confirm
        if (confirm && !string.IsNullOrEmpty(text))
        {
            SentenceConfirmed?.Invoke(text);
        }
    }

    public void UndoLastWord()
    {
        if (!IsOpen)
        {
            return;
        }

        if (_sentence.UndoLastWord())
        {
            RefreshView();
        }
    }

    private void ClickCenter()
    {
        if (_state.CenterAction == BaahWheelState.CenterButtonAction.Cancel)
        {
            Close(false);
            return;
        }

        _state.ShowCategories();
        RefreshView();
    }

    private void SelectSlot(int slotIndex)
    {
        BaahWheelSlot slot = _state.Slots[slotIndex];

        if (slot.Kind == BaahWheelSlotKind.Empty || !CanSelectSlot(slot))
        {
            return;
        }

        BaahWheelSlot selected = _state.SelectSlot(slotIndex);

        if (selected.Kind == BaahWheelSlotKind.Word)
        {
            _sentence.TryAddWord(selected.Label);
        }

        RefreshView();
    }

    private bool CanSelectSlot(BaahWheelSlot slot)
    {
        return slot.Kind != BaahWheelSlotKind.Word || _sentence.CanAddWord(slot.Label);
    }

    private void RefreshView()
    {
        _view.SetSlots(_state.Slots, _canSelectSlot);
        _view.SetSentence(_sentence.Text);
        _view.SetPages(_state.Page, _state.PageCount);
        _view.SetCenterAction(_state.CenterAction);
        _view.SetCurrentTarget(CurrentTarget);
    }
}