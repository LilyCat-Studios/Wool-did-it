using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BaahWheelView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] internal Canvas _canvas;
    [SerializeField] internal RectTransform _slotContainer;
    [SerializeField] internal BaahWheelSlotView _slotPrefab;
    [SerializeField] internal RingSegment _center;
    [SerializeField] internal TMP_Text _centerLabel;
    [SerializeField] internal TMP_Text _sentenceText;
    [SerializeField] internal TMP_Text _pageText;
    [SerializeField] internal TMP_Text _promptText;

    [Header("Layout")]
    [SerializeField, Min(0f)] internal float _innerRadius = 100f;
    [SerializeField, Min(0f)] internal float _outerRadius = 300f;
    [SerializeField, Min(0f)] internal float _labelRadius = 200f;
    [SerializeField, Min(0f)] internal float _centerRadius = 80f;
    [SerializeField, Min(0f)] internal float _dividerWidth = 2f;

    [Header("Slot colors")]
    [SerializeField] internal Color _slotColor;
    [SerializeField] internal Color _highlightColor;
    [SerializeField] internal Color _backColor;
    [SerializeField] internal Color _disabledColor;
    [SerializeField] internal Color _cancelHighlightColor;
    [SerializeField] internal Color _dividerColor;

    [Header("Labels")]
    [SerializeField] internal Color _labelColor;
    [SerializeField] internal Color _highlightLabelColor;
    [SerializeField] internal Color _disabledLabelColor;
    [SerializeField] internal string _emptySentenceText = "...";
    [SerializeField] internal string _cancelText = "Cancel";
    [SerializeField] internal string _backText = "Back";
    [SerializeField] internal string _promptFormat = "Release [{0}] to confirm  [{1}] Undo";

    private readonly BaahWheelSlot[] _currentSlots = new BaahWheelSlot[BaahWheelState.SlotCount];
    private readonly bool [] _selectable = new bool[BaahWheelState.SlotCount];
    private BaahWheelSlotView[] _slotViews;
    private BaahWheelTarget _currentTarget = BaahWheelTarget.None();

    public float CenterRadius => _centerRadius;
    public float PointerRadius => _outerRadius;

    public bool IsVisible => _canvas != null && _canvas.enabled;
    public BaahWheelTarget CurrentTarget => _currentTarget;

    internal IReadOnlyList<BaahWheelSlot> CurrentSlots => _currentSlots;

    private void Awake()
    {
        for (int i = 0; i < _currentSlots.Length; i++)
        {
            _currentSlots[i] = BaahWheelSlot.Empty;
        }

        CreateSlots();
        CreateDividers();
        ApplyStyles();

        Hide();
    }

    public void Show()
    {
        // Uses canvas enable to not have to rebuild everything from scratch each time the wheel is shown
        _canvas.enabled = true;
    }

    public void Hide()
    {
        // Disables the canvas to hide the wheel without destroying its elements
        _canvas.enabled = false;
    }
    
    public void SetSlots(IReadOnlyList<BaahWheelSlot> slots, Predicate<BaahWheelSlot> isSelectable)
    {
        for (int i = 0; i < BaahWheelState.SlotCount; i++)
        {
            BaahWheelSlot slot = slots[i];
            _currentSlots[i] = slot;
            _selectable[i] = slot.Kind != BaahWheelSlotKind.Empty && isSelectable(slot);
            _slotViews[i].SetContent(slot.Label);
        }

        ApplyStyles();
    }

    public void SetCurrentTarget(BaahWheelTarget target)
    {
        if (target == _currentTarget)
        {
            return;
        }

        _currentTarget = target;
        ApplyStyles();
    }

    public void SetCenterAction(BaahWheelState.CenterButtonAction action)
    {
        _centerLabel.text = action == BaahWheelState.CenterButtonAction.Cancel ? _cancelText : _backText;
    }

    public void SetSentence(string text)
    {
        _sentenceText.text = string.IsNullOrEmpty(text) ? _emptySentenceText : text;
    }

    public void SetPages(int page, int pageCount)
    {
        bool showPage = pageCount > 1;
        _pageText.gameObject.SetActive(showPage);

        if (showPage)
        {
            _pageText.text = string.Format($"{page + 1} / {pageCount}");
        }
    }

    public void SetPromptKeys(string confirmKey, string undoKey)
    {
        _promptText.text = string.Format(_promptFormat, confirmKey, undoKey);
    }

    public bool IsSlotSelectable(int index)
    {
        return index >= 0 && index < BaahWheelState.SlotCount && _selectable[index];
    }

    private void CreateSlots()
    {
        if (_slotPrefab == null || _slotContainer == null)
        {
            return;
        }

        _slotViews = new BaahWheelSlotView[BaahWheelState.SlotCount];

        for (int i = 0; i < BaahWheelState.SlotCount; i++)
        {
            BaahWheelSlotView slotView = Instantiate(_slotPrefab, _slotContainer);
            slotView.name = $"Slot_{i}";

            // Start half a slot earlier so that the slot is centered around its angle
            float startAngle = i * RadialSelection.SlotAngle - RadialSelection.SlotAngle / 2f;
            slotView.SetShape(_innerRadius, _outerRadius, startAngle, RadialSelection.SlotAngle);
            slotView.SetLabelPosition(RadialSelection.GetSlotDirection(i) * _labelRadius);
            slotView.SetContent(string.Empty);
            
            _slotViews[i] = slotView;
        }
    }

    private void CreateDividers()
    {
        if (_slotContainer == null)
        {
            return;
        }

        for (int i = 0; i < BaahWheelState.SlotCount; i++)
        {
            // Start half a slot later so that the divider aligns with the edge of the slot
            float angle = i * RadialSelection.SlotAngle + RadialSelection.SlotAngle / 2f;

            GameObject divider = new GameObject($"Divider_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

            RectTransform rectTransform = divider.GetComponent<RectTransform>();
            rectTransform.SetParent(_slotContainer, false);
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            // Sets the pivot to the bottom center so that the divider rotates around its base
            rectTransform.pivot = new Vector2(0.5f, 0f);
            rectTransform.sizeDelta = new Vector2(_dividerWidth, _outerRadius - _innerRadius);
            rectTransform.anchoredPosition = RingSegmentGeometry.GetPoint(_innerRadius, angle);

            // Negative to rotate clockwise around the base of the divider
            rectTransform.localRotation = Quaternion.Euler(0f, 0f, -angle);

            Image image = divider.GetComponent<Image>();
            image.color = _dividerColor;
            image.raycastTarget = false;
        }
    }

    private void ApplyStyles()
    {
        if (_slotViews == null)
        {
            return;
        }

        for (int i = 0; i < _slotViews.Length; i++)
        {
            BaahWheelSlotKind kind = _currentSlots[i].Kind;
            // Determines if the current slot is the current target slot and is selectable
            bool currentTarget = _currentTarget.Kind == BaahWheelTargetKind.Slot && _currentTarget.SlotIndex == i && _selectable[i];
            bool isDisabled = kind == BaahWheelSlotKind.Word && !_selectable[i];

            Color background;
            Color label;

            if (currentTarget)
            {
                background = _highlightColor;
                label = _highlightLabelColor;
            }
            else if (isDisabled)
            {
                background = _disabledColor;
                label = _disabledLabelColor;
            }
            else
            {
                background = _slotColor;
                label = _labelColor;
            }

            _slotViews[i].SetStyle(background, label);
        }

        bool centerIsHighlighted = _currentTarget.Kind == BaahWheelTargetKind.Center;
        _center.color = centerIsHighlighted ? _highlightColor : _slotColor;
        _centerLabel.color = centerIsHighlighted ? _highlightLabelColor : _labelColor;
    }


}