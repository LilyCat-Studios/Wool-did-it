using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RingSegment : MaskableGraphic
{
    [SerializeField, Min(0f)] private float _innerRadius = 100f;
    [SerializeField, Min(0f)] private float _outerRadius = 300f;

    [SerializeField] private float _startAngle;

    [SerializeField, Range(0f, 360f)] private float _sweepAngle = 45f;
    [SerializeField, Range(0.5f, 15f)] private float _degreesPerStep = 3f;

    [SerializeField, Min(0f)] private float _gapWidth;

    private readonly List<Vector2> _vertices = new List<Vector2>();
    private readonly List<int> _triangles = new List<int>();

    public float InnerRadius => _innerRadius;
    public float OuterRadius => _outerRadius;
    public float StartAngle => _startAngle;
    public float SweepAngle => _sweepAngle;

    public void SetShape(float innerRadius, float outerRadius, float startAngle, float sweepAngle)
    {
        _innerRadius = Mathf.Max(0f, innerRadius);
        _outerRadius = Mathf.Max(_innerRadius, outerRadius);
        _startAngle = startAngle;
        _sweepAngle = Mathf.Clamp(sweepAngle, 0f, 360f);
        // Marks the vertices as dirty so that the mesh will be regenerated with the new shape
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        RingSegmentGeometry.Build(_innerRadius, _outerRadius, _startAngle, _sweepAngle, _degreesPerStep, _vertices, _triangles, _gapWidth);

        Color32 vertexColor = color;

        foreach (Vector2 vertex in _vertices)
        {    
            // Adds each vertex to the VertexHelper with the current color and a default UV coordinate of zero
            vh.AddVert(vertex, vertexColor, Vector4.zero);
        }

        for (int i = 0; i < _triangles.Count; i += 3)
        {
            vh.AddTriangle(_triangles[i], _triangles[i + 1], _triangles[i + 2]);
        }
    }

// Only exists in the editor
#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();

        if (_outerRadius < _innerRadius)
        {
            _outerRadius = _innerRadius;
        }

        SetVerticesDirty();
    }
#endif
}