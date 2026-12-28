using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class UIMapLineRenderer : Graphic
{
    [SerializeField] private float _lineThickness = 3f;
    private readonly List<Vector2> _points = new();
    private Color _lineColor = Color.white;

    public void SetLineData(List<Vector2> uiPoints, Color routeColor)
    {
        _points.Clear();
        _points.AddRange(uiPoints);
        _lineColor = routeColor;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_points.Count < 2) return;

        for (int i = 0; i < _points.Count - 1; i++)
        {
            Vector2 p1 = _points[i];
            Vector2 p2 = _points[i + 1];

            Vector2 dir = (p2 - p1).normalized;
            if (dir == Vector2.zero) continue;

            Vector2 normal = new Vector2(-dir.y, dir.x) * (_lineThickness * 0.5f);
            int startIndex = vh.currentVertCount;

            vh.AddVert(p1 - normal, _lineColor, Vector2.zero);
            vh.AddVert(p1 + normal, _lineColor, Vector2.zero);
            vh.AddVert(p2 + normal, _lineColor, Vector2.zero);
            vh.AddVert(p2 - normal, _lineColor, Vector2.zero);

            vh.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
            vh.AddTriangle(startIndex + 2, startIndex + 3, startIndex);
        }
    }
}
