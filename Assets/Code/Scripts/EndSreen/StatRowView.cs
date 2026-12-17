using TMPro;
using UnityEngine;

public class StatRowView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _labelText;
    [SerializeField] private TextMeshProUGUI _amountText;
    [SerializeField] private TextMeshProUGUI _pointsText;

    public void Set(string label, string amount, string points)
    {
        _labelText.text = label;
        _amountText.text = amount;
        _pointsText.text = points;
    }
}
