
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class MapDrawing : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RawImage _drawingLayer;
    [SerializeField] private Slider _brushSizeSlider;
    [SerializeField] private Image _brushPreview;

    [Header("Drawing Settings")]
    [SerializeField] private int _textureSize = 1024;
    [SerializeField] private int _brushSize = 5;
    [SerializeField] private int _minBrushSize = 1;
    [SerializeField] private int _maxBrushSize = 30;
    [SerializeField] private Color _drawColor = Color.red;

    private Texture2D _drawingTexture;
    private Vector2? _lastDrawPosition;

    public void SetDrawColor(Color color)
    {
        _drawColor = color;
    }

    public void SetEraser()
    {
        _drawColor = Color.clear;
    }

    public void SetEraseAll()
    {
        if (_drawingTexture != null)
            Destroy(_drawingTexture);

        CreateDrawingTexture();
    }

    public void SetBrushSize(float size)
    {
        _brushSize = Mathf.Clamp(
            Mathf.RoundToInt(size),
            _minBrushSize,
            _maxBrushSize
        );
    }

    private void Awake()
    {
        CreateDrawingTexture();

        if (_brushSizeSlider)
            _brushSizeSlider.value = _brushSize;
    }

    private void Update()
    {
        if (Mouse.current == null)
        {
            if (_brushPreview)
                _brushPreview.enabled = false;

            return;
        }

        if (!_drawingLayer || !_drawingLayer.isActiveAndEnabled)
        {
            if (_brushPreview)
                _brushPreview.enabled = false;

            return;
        }

        UpdateBrushPreview();

        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            _lastDrawPosition = null;
            return;
        }

        if (!Mouse.current.leftButton.isPressed)
            return;

        if (EventSystem.current &&
            EventSystem.current.IsPointerOverGameObject())
        {
            _lastDrawPosition = null;
            return;
        }

        Draw();
    }

    private void CreateDrawingTexture()
    {
        if (!_drawingLayer)
            return;

        _drawingTexture = new Texture2D(
            _textureSize,
            _textureSize,
            TextureFormat.RGBA32,
            false
        );

        _drawingTexture.filterMode = FilterMode.Bilinear;
        _drawingTexture.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[_textureSize * _textureSize];

        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32(0, 0, 0, 0);

        _drawingTexture.SetPixels32(pixels);
        _drawingTexture.Apply();

        _drawingLayer.texture = _drawingTexture;
    }

    private void Draw()
    {
        RectTransform rectTransform = _drawingLayer.rectTransform;

        Canvas canvas = _drawingLayer.canvas;

        Camera eventCamera = null;

        if (canvas != null &&
            canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            eventCamera = canvas.worldCamera;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform,
                Mouse.current.position.ReadValue(),
                eventCamera,
                out Vector2 localPosition))
        {
            return;
        }

        Rect rect = rectTransform.rect;

        if (!rect.Contains(localPosition))
        {
            _lastDrawPosition = null;
            return;
        }

        float normalizedX = (localPosition.x - rect.xMin) / rect.width;
        float normalizedY = (localPosition.y - rect.yMin) / rect.height;

        Vector2 drawPosition = new Vector2(
            normalizedX * _textureSize,
            normalizedY * _textureSize
        );

        if (_lastDrawPosition.HasValue)
        {
            DrawLine(_lastDrawPosition.Value, drawPosition);
        }
        else
        {
            DrawBrush(drawPosition);
        }

        _lastDrawPosition = drawPosition;

        _drawingTexture.Apply();
    }

    private void DrawLine(Vector2 start, Vector2 end)
    {
        float distance = Vector2.Distance(start, end);
        int steps = Mathf.CeilToInt(distance);

        for (int i = 0; i <= steps; i++)
        {
            float t = steps == 0 ? 0f : (float)i / steps;

            Vector2 position = Vector2.Lerp(start, end, t);

            DrawBrush(position);
        }
    }

    private void DrawBrush(Vector2 position)
    {
        int centerX = Mathf.RoundToInt(position.x);
        int centerY = Mathf.RoundToInt(position.y);

        float radius = _brushSize / 2f;
        float radiusSquared = radius * radius;

        int bounds = Mathf.CeilToInt(radius);

        for (int x = -bounds; x <= bounds; x++)
        {
            for (int y = -bounds; y <= bounds; y++)
            {
                if (x * x + y * y > radiusSquared)
                    continue;

                int pixelX = centerX + x;
                int pixelY = centerY + y;

                if (pixelX < 0 || pixelX >= _textureSize ||
                    pixelY < 0 || pixelY >= _textureSize)
                    continue;

                _drawingTexture.SetPixel(
                    pixelX,
                    pixelY,
                    _drawColor
                );
            }
        }
    }

    private void UpdateBrushPreview()
    {
        if (!_brushPreview || !_drawingLayer)
            return;

        RectTransform drawingRect = _drawingLayer.rectTransform;
        RectTransform previewRect = _brushPreview.rectTransform;

        Canvas canvas = _drawingLayer.canvas;

        Camera eventCamera = null;

        if (canvas != null &&
            canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            eventCamera = canvas.worldCamera;
        }

        bool isInsideMap =
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                drawingRect,
                Mouse.current.position.ReadValue(),
                eventCamera,
                out Vector2 localPosition
            );

        isInsideMap &= drawingRect.rect.Contains(localPosition);

        bool isOverUI = EventSystem.current &&
                        EventSystem.current.IsPointerOverGameObject();

        _brushPreview.enabled = isInsideMap && !isOverUI;

        if (!_brushPreview.enabled)
            return;

        previewRect.anchoredPosition = localPosition;

        float width = drawingRect.rect.width *
                      _brushSize / (float)_textureSize;

        float height = drawingRect.rect.height *
                       _brushSize / (float)_textureSize;

        previewRect.sizeDelta = new Vector2(width, height);
    }

    private void OnDestroy()
    {
        if (_drawingTexture != null)
            Destroy(_drawingTexture);
    }
}
