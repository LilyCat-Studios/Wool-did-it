using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(TextMeshProUGUI))]
public class SetTextColor : MonoBehaviour {
    [SerializeField] private TextMeshProUGUI _textComponent;
    [SerializeField] private List<Color> _colors;

    public void SetColor(int newColorIndex) {
        // float 
        _textComponent.color = _colors[newColorIndex];
        // _textComponent.alpha = 1f;
    }
}
