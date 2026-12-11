using TMPro;
using UnityEngine;

public class BaahWheelSlotView : MonoBehaviour
{
    [SerializeField] internal RingSegment _background;
    [SerializeField] internal TMP_Text _label;

    public string LabelText => _label.text;
    public Color BackgroundColor => _background.color;
    public Color LabelColor => _label.color;

    public void SetShape(float innerRadius, float outerRadius, float startAngle, float sweepAngle)
    {
        _background.SetShape(innerRadius, outerRadius, startAngle, sweepAngle);
    }

    public void SetLabelPosition(Vector2 anchoredPosition)
    {
        _label.rectTransform.anchoredPosition = anchoredPosition;
    }

    public void SetContent(string label)
    {
        _label.text = label ?? string.Empty;
    }

    public void SetStyle(Color background, Color label)
    {
        _background.color = background;
        _label.color = label;
    }
}