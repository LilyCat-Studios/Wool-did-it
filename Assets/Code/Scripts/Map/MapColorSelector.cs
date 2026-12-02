
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MapColorSelector : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MapDrawing _mapDrawing;
    [SerializeField] private Button _colorButtonPrefab;
    [SerializeField] private Transform _colorButtonContainer;

    [SerializeField] private Button _eraserButton;

    
    [Header("Color Settings")]
    // TODO: Get colors from the sheep in the lobby
    [SerializeField] private List<Color> _sheepColors = new List<Color>
    {
        new Color(0.90f, 0.10f, 0.10f), // Red
        new Color(0.10f, 0.35f, 0.90f), // Blue
        new Color(0.15f, 0.65f, 0.20f), // Green
        new Color(1.00f, 0.85f, 0.10f), // Yellow
        new Color(1.00f, 0.45f, 0.05f), // Orange
        new Color(0.55f, 0.20f, 0.75f), // Purple
        new Color(0.95f, 0.35f, 0.60f), // Pink
        new Color(0.00f, 0.70f, 0.75f)  // Cyan
    };

    private List<Button> _colorButtons = new List<Button>();
    private Button _selectedButton;

    public void SelectButton(Button button)
    {
        if (button == null)
        {
            Debug.LogError("SelectButton: Button reference is missing!");
            return;
        }

        if (_selectedButton != null)
        {
            Outline oldOutline = _selectedButton.GetComponent<Outline>();

            if (oldOutline != null)
            {
                if (Application.isPlaying)
                    Destroy(oldOutline);
                else
                    DestroyImmediate(oldOutline);
            }
        }

        _selectedButton = button;

        Outline outline = button.gameObject.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(4, 4);
    }
    
    public void SelectEraser()
    {
        SelectButton(_eraserButton);

        if (_mapDrawing != null)
            _mapDrawing.SetEraser();
    }
    
    private void Awake()
    {
        GenerateColorButtons();
    }

    private void GenerateColorButtons()
    {
        if (!_colorButtonPrefab || !_colorButtonContainer)
            return;

        foreach (Color color in _sheepColors)
        {
            Button button = Instantiate(
                _colorButtonPrefab,
                _colorButtonContainer
            );

            button.image.color = color;

            Color selectedColor = color;

            button.onClick.AddListener(
                () => SelectColor(button, selectedColor)
            );

            _colorButtons.Add(button);
        }

        if (_colorButtons.Count > 0)
        {
            SelectColor(_colorButtons[0], _sheepColors[0]);
        }
    }

    private void SelectColor(Button button, Color color)
    {
        SelectButton(button);

        if (_mapDrawing != null)
            _mapDrawing.SetDrawColor(color);
    }
}
