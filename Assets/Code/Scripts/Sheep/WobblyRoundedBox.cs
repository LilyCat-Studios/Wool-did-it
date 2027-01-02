using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Draws a rounded speech bubble with a Perlin-noise wobble and solid-color outline.
// The tail remains still and is filled with the outline color.
[RequireComponent(typeof(CanvasRenderer))]
public class WobblyRoundedBox : MaskableGraphic
{
    [Header("Shape Settings")]
    [Tooltip("Radius of the rounded corners in pixels.")]
    [SerializeField] private float _cornerRadius = 25f;
    [Tooltip("Base perimeter sample count. Higher values produce smoother curves and outlines.")]
    [Range(32, 250)]
    [SerializeField] private int _pointCount = 160;

    [Header("Speech Bubble Tail")]
    [Tooltip("Toggles the pointer tail on or off.")]
    [SerializeField] private bool _showTail = true;
    [Tooltip("Which edge of the bubble the pointer tail extends from.")]
    [SerializeField] private TailEdge _tailEdge = TailEdge.Bottom;
    [Tooltip("Normalized position along the chosen edge (0 to 1).")]
    [Range(0f, 1f)]
    [SerializeField] private float _tailPosition = 0.5f;
    [Tooltip("Width of the tail base in pixels.")]
    [Min(0f)]
    [SerializeField] private float _tailWidth = 24f;
    [Tooltip("Length of the tail extending toward the player in pixels.")]
    [Min(0f)]
    [SerializeField] private float _tailLength = 20f;
    [Tooltip("Radius used to soften the arrow tip in pixels.")]
    [Min(0f)]
    [SerializeField] private float _tailTipRadius = 3f;
    [Tooltip("Offset of the tail tip along its edge and outward from its base, in pixels.")]
    [SerializeField] private float _tailTipOffset = 0f;

    [Header("Outline Settings")]
    [Tooltip("Thickness of the outer border in pixels.")]
    [Min(0f)]
    [SerializeField] private float _outlineWidth = 4f;
    [Tooltip("Color of the outline and filled arrow tail.")]
    [SerializeField] private Color _outlineColor = Color.black;

    [Header("Wobble Animation")]
    [Tooltip("Maximum body-vertex displacement along its normal. The tail remains still.")]
    [SerializeField] private float _wobbleAmplitude = 4f;
    [Tooltip("Speed at which the organic wobble animation progresses over time.")]
    [SerializeField] private float _wobbleSpeed = 2.5f;
    [Tooltip("Spatial frequency of the Perlin noise. Higher values create tighter ripples.")]
    [SerializeField] private float _wobbleFrequency = 0.15f;

    public enum TailEdge
    {
        // Extends the tail from the lower edge.
        Bottom,
        // Extends the tail from the upper edge.
        Top,
        // Extends the tail from the left edge.
        Left,
        // Extends the tail from the right edge.
        Right
    }

    // Number of line segments used to approximate the rounded tail tip.
    private const int TailTipCurveSegments = 8;

    // These buffers are reused while rebuilding and animating the UI mesh.
    private readonly List<Vector2> _basePoints = new();
    private readonly List<Vector2> _normals = new();
    private readonly List<Vector2> _wobbledBuffer = new();
    private readonly List<bool> _wobbleEnabled = new();
    private readonly List<float> _perimeterDistances = new();
    private readonly List<Vector2> _tailFillPoints = new(TailTipCurveSegments + 4);
    private float _perimeterSampleSpacing;
    private float _tailStraight1Length;
    private float _tailCurveLength;
    private float _tailStraight2Length;
    private float _tailPathLength;
    private Vector2 _tailCurveStart;
    private Vector2 _tailCurveControl;
    private Vector2 _tailCurveEnd;
    private Vector2 _tailFillCenter;
    private int _builtPointCount;
    private int _tailBaseStartIndex = -1;
    private int _tailBaseEndIndex = -1;
    private bool _isPerimeterDirty = true;

    // Gets or sets whether the speech bubble pointer tail is visible.
    public bool ShowTail
    {
        get => _showTail;
        set
        {
            if (_showTail == value) return;
            _showTail = value;
            _isPerimeterDirty = true;
            SetVerticesDirty();
        }
    }

    public Color OutlineColor
    {
        get => _outlineColor;
        set
        {
            _outlineColor = value;
            SetVerticesDirty();
        }
    }

    // Marks the graphic dirty while the wobble is moving; static shapes only rebuild when changed.
    private void Update()
    {
        if (_wobbleAmplitude > 0f && _wobbleSpeed != 0f)
        {
            SetVerticesDirty();
        }
    }

    protected override void OnRectTransformDimensionsChange()
    {
        base.OnRectTransformDimensionsChange();
        _isPerimeterDirty = true;
    }

    // Builds the current fill and outline mesh from the cached perimeter points.
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect rect = GetPixelAdjustedRect();
        if (rect.width <= 0f || rect.height <= 0f) return;

        if (_isPerimeterDirty || _builtPointCount != _pointCount)
        {
            BuildRoundedPerimeter(rect);
            _isPerimeterDirty = false;
        }

        int count = _basePoints.Count;
        if (count < 3) return;

        // Calculate wobbled positions once per frame
        _wobbledBuffer.Clear();
        bool applyWobble = _wobbleAmplitude != 0f;
        float time = applyWobble ? Time.time * _wobbleSpeed : 0f;

        for (int i = 0; i < count; i++)
        {
            Vector2 position = _basePoints[i];
            if (applyWobble && _wobbleEnabled[i])
            {
                float noise = Mathf.PerlinNoise(i * _wobbleFrequency, time) * 2f - 1f;
                position += _normals[i] * (noise * _wobbleAmplitude);
            }
            _wobbledBuffer.Add(position);
        }

        // 1. Center vertex (Index 0)
        UIVertex vert = UIVertex.simpleVert;
        vert.color = color;
        vert.position = rect.center;
        vh.AddVert(vert);

        // 2. Inner fill ring (Indices 1 to count)
        bool hasTail = _tailBaseStartIndex >= 0;
        for (int i = 0; i < count; i++)
        {
            vert.color = color;
            vert.position = _wobbledBuffer[i];
            vh.AddVert(vert);

            int current = i + 1;
            int next = (i + 1) % count + 1;
            // Excluding the concave tail edges lets the convex box fill close across the tail base.
            if (!hasTail || i < _tailBaseStartIndex || i >= _tailBaseEndIndex)
            {
                vh.AddTriangle(0, next, current);
            }
        }

        // Fill the tail separately so the box's center fan cannot spill outside its concave edges.
        if (_tailBaseStartIndex >= 0 && _tailBaseEndIndex >= 0)
        {
            vh.AddTriangle(0, _tailBaseEndIndex + 1, _tailBaseStartIndex + 1);

            int tailFillCenterIndex = vh.currentVertCount;
            vert.color = _outlineColor;
            vert.position = _tailFillCenter;
            vh.AddVert(vert);

            int tailFillStart = vh.currentVertCount;
            for (int i = 0; i < _tailFillPoints.Count; i++)
            {
                vert.color = _outlineColor;
                vert.position = _tailFillPoints[i];
                vh.AddVert(vert);
            }

            for (int i = 0; i < _tailFillPoints.Count; i++)
            {
                int current = tailFillStart + i;
                int next = tailFillStart + (i + 1) % _tailFillPoints.Count;
                vh.AddTriangle(tailFillCenterIndex, next, current);
            }
        }

        // 3. Outline inner and outer rings
        if (_outlineWidth > 0f && _outlineColor.a > 0f)
        {
            int outlineInnerStart = vh.currentVertCount;
            for (int i = 0; i < count; i++)
            {
                vert.color = _outlineColor;
                vert.position = _wobbledBuffer[i];
                vh.AddVert(vert);
            }

            int outlineOuterStart = vh.currentVertCount;
            for (int i = 0; i < count; i++)
            {
                int prevIdx = (i - 1 + count) % count;
                int nextIdx = (i + 1) % count;

                // Compute smooth miter normal from adjacent wobbled edges so sharp tail tips stay clean
                Vector2 e1 = (_wobbledBuffer[i] - _wobbledBuffer[prevIdx]).normalized;
                Vector2 e2 = (_wobbledBuffer[nextIdx] - _wobbledBuffer[i]).normalized;

                // Clockwise perimeter outward normals
                Vector2 n1 = new Vector2(-e1.y, e1.x);
                Vector2 n2 = new Vector2(-e2.y, e2.x);
                Vector2 miter = (n1 + n2).normalized;

                float dot = Vector2.Dot(miter, n1);
                float miterLength = dot > 0.25f ? _outlineWidth / dot : _outlineWidth;

                vert.color = _outlineColor;
                vert.position = _wobbledBuffer[i] + miter * miterLength;
                vh.AddVert(vert);

                int innerCurrent = outlineInnerStart + i;
                int innerNext = outlineInnerStart + (i + 1) % count;
                int outerCurrent = outlineOuterStart + i;
                int outerNext = outlineOuterStart + (i + 1) % count;

                vh.AddTriangle(innerCurrent, innerNext, outerNext);
                vh.AddTriangle(innerCurrent, outerNext, outerCurrent);
            }
        }
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        _isPerimeterDirty = true;
    }
#endif

    // Samples the body and optional tail. Called only when the rect or shape settings change.
    private void BuildRoundedPerimeter(Rect rect)
    {
        _basePoints.Clear();
        _normals.Clear();
        _wobbleEnabled.Clear();
        _perimeterDistances.Clear();
        _tailFillPoints.Clear();
        _tailBaseStartIndex = -1;
        _tailBaseEndIndex = -1;

        float r = Mathf.Clamp(_cornerRadius, 0f, Mathf.Min(rect.width, rect.height) * 0.5f);
        float w = rect.width - 2f * r;
        float h = rect.height - 2f * r;
        float arc = 0.5f * Mathf.PI * r;

        bool hasTail = _showTail && _tailWidth > 0f && _tailLength > 0f;
        float edgeLen = (_tailEdge == TailEdge.Top || _tailEdge == TailEdge.Bottom) ? w : h;
        float clampedTailW = hasTail ? Mathf.Min(_tailWidth, edgeLen) : 0f;

        float tailStart = 0f;
        float tailEnd = 0f;
        float tailExtraLen = 0f;
        _tailStraight1Length = 0f;
        _tailCurveLength = 0f;
        _tailStraight2Length = 0f;
        _tailPathLength = 0f;

        if (clampedTailW > 0f)
        {
            float halfW = clampedTailW * 0.5f;
            float center = Mathf.Lerp(halfW, edgeLen - halfW, _tailPosition);
            tailStart = center - halfW;
            tailEnd = center + halfW;

            Vector2 tipOffset = new Vector2(_tailTipOffset, _tailLength);
            float leg1 = Vector2.Distance(new Vector2(-halfW, 0f), tipOffset);
            float leg2 = Vector2.Distance(new Vector2(halfW, 0f), tipOffset);
            float tipRadius = Mathf.Max(_tailTipRadius, 0f);
            float halfAngleTangent = Mathf.Tan(Vector2.Angle(
                new Vector2(-halfW, 0f) - tipOffset,
                new Vector2(halfW, 0f) - tipOffset) * 0.5f * Mathf.Deg2Rad);
            float cutDistance = Mathf.Min(
                tipRadius / Mathf.Max(halfAngleTangent, 0.0001f),
                Mathf.Min(leg1, leg2) * 0.45f);

            // Trim both straight sides and join them with a curve tangent at each end.
            _tailCurveControl = tipOffset;
            _tailCurveStart = tipOffset + (new Vector2(-halfW, 0f) - tipOffset).normalized * cutDistance;
            _tailCurveEnd = tipOffset + (new Vector2(halfW, 0f) - tipOffset).normalized * cutDistance;
            _tailStraight1Length = leg1 - cutDistance;
            _tailStraight2Length = leg2 - cutDistance;
            _tailCurveLength = GetQuadraticCurveLength(
                _tailCurveStart, _tailCurveControl, _tailCurveEnd, TailTipCurveSegments);
            _tailPathLength = _tailStraight1Length + _tailCurveLength + _tailStraight2Length;
            tailExtraLen = _tailPathLength - clampedTailW;
        }

        float perimeter = 2f * (w + h) + 4f * arc + tailExtraLen;
        if (perimeter <= 0f) return;
        _perimeterSampleSpacing = perimeter / Mathf.Max(_pointCount, 1);

        Vector2 tr = new Vector2(rect.xMax - r, rect.yMax - r);
        Vector2 br = new Vector2(rect.xMax - r, rect.yMin + r);
        Vector2 bl = new Vector2(rect.xMin + r, rect.yMin + r);
        Vector2 tl = new Vector2(rect.xMin + r, rect.yMax - r);

        float topLen = w + (clampedTailW > 0f && _tailEdge == TailEdge.Top ? tailExtraLen : 0f);
        float rightLen = h + (clampedTailW > 0f && _tailEdge == TailEdge.Right ? tailExtraLen : 0f);
        float bottomLen = w + (clampedTailW > 0f && _tailEdge == TailEdge.Bottom ? tailExtraLen : 0f);
        float tailEdgeOffset = _tailEdge switch
        {
            TailEdge.Right => topLen + arc,
            TailEdge.Bottom => topLen + arc + rightLen + arc,
            TailEdge.Left => topLen + arc + rightLen + arc + bottomLen + arc,
            _ => 0f,
        };
        for (int i = 0; i < _pointCount; i++)
        {
            _perimeterDistances.Add((i / (float)_pointCount) * perimeter);
        }

        float tailStartDistance = 0f;
        float tailEndDistance = 0f;
        if (clampedTailW > 0f)
        {
            // Keep tail corners and curve samples exact even when the base samples do not land on them.
            tailStartDistance = tailEdgeOffset + tailStart;
            tailEndDistance = tailStartDistance + _tailPathLength;
            _perimeterDistances.Add(tailStartDistance);
            _perimeterDistances.Add(tailStartDistance + _tailStraight1Length);
            _perimeterDistances.Add(tailStartDistance + _tailStraight1Length + _tailCurveLength);
            for (int i = 1; i < TailTipCurveSegments; i++)
            {
                _perimeterDistances.Add(tailStartDistance + _tailStraight1Length +
                    _tailCurveLength * (i / (float)TailTipCurveSegments));
            }
            _perimeterDistances.Add(tailEndDistance);

            Vector2 edgeStart;
            Vector2 tangent;
            Vector2 outward;
            switch (_tailEdge)
            {
                case TailEdge.Top:
                    edgeStart = new Vector2(tl.x, tl.y + r);
                    tangent = Vector2.right;
                    outward = Vector2.up;
                    break;
                case TailEdge.Right:
                    edgeStart = new Vector2(tr.x + r, tr.y);
                    tangent = Vector2.down;
                    outward = Vector2.right;
                    break;
                case TailEdge.Bottom:
                    edgeStart = new Vector2(br.x, br.y - r);
                    tangent = Vector2.left;
                    outward = Vector2.down;
                    break;
                default:
                    edgeStart = new Vector2(bl.x - r, bl.y);
                    tangent = Vector2.up;
                    outward = Vector2.left;
                    break;
            }

            Vector2 p1 = edgeStart + tangent * tailStart;
            Vector2 p2 = edgeStart + tangent * tailEnd;
            Vector2 tip = (p1 + p2) * 0.5f + outward * _tailLength + tangent * _tailTipOffset;
            Vector2 tailCenter = (p1 + p2) * 0.5f;
            _tailFillCenter = (p1 + p2 + tip) / 3f;
            _tailFillPoints.Add(p1);
            Vector2 curveStart = tailCenter + tangent * _tailCurveStart.x + outward * _tailCurveStart.y;
            Vector2 curveEnd = tailCenter + tangent * _tailCurveEnd.x + outward * _tailCurveEnd.y;
            _tailFillPoints.Add(curveStart);
            if (_tailCurveLength > 0f)
            {
                for (int i = 1; i <= TailTipCurveSegments; i++)
                {
                    float t = i / (float)TailTipCurveSegments;
                    Vector2 curvePoint = GetQuadraticCurvePoint(_tailCurveStart, _tailCurveControl, _tailCurveEnd, t);
                    _tailFillPoints.Add(tailCenter + tangent * curvePoint.x + outward * curvePoint.y);
                }
            }
            else
            {
                _tailFillPoints.Add(curveEnd);
            }
            _tailFillPoints.Add(p2);
        }

        _perimeterDistances.Sort();
        bool hasPreviousDistance = false;
        float previousDistance = 0f;
        foreach (float d in _perimeterDistances)
        {
            if (hasPreviousDistance && Mathf.Approximately(d, previousDistance)) continue;
            previousDistance = d;
            hasPreviousDistance = true;
            int pointIndex = _basePoints.Count;
            EvaluatePerimeterPoint(d, r, w, h, arc, tr, br, bl, tl,
                clampedTailW > 0f, tailStart, tailEnd,
                out Vector2 pos, out Vector2 norm, out bool wobbleEnabled);
            _basePoints.Add(pos);
            _normals.Add(norm);
            _wobbleEnabled.Add(wobbleEnabled);
            if (clampedTailW > 0f && Mathf.Approximately(d, tailStartDistance))
            {
                _tailBaseStartIndex = pointIndex;
            }
            if (clampedTailW > 0f && Mathf.Approximately(d, tailEndDistance))
            {
                _tailBaseEndIndex = pointIndex;
            }
        }

        _builtPointCount = _pointCount;
    }

    // Converts a clockwise perimeter distance into a point, outward normal, and wobble flag.
    private void EvaluatePerimeterPoint(
        float d, float r, float w, float h, float arc,
        Vector2 tr, Vector2 br, Vector2 bl, Vector2 tl,
        bool hasTail, float tailStart, float tailEnd,
        out Vector2 pos, out Vector2 norm, out bool wobbleEnabled)
    {
        float topLen = w + (hasTail && _tailEdge == TailEdge.Top ? (_tailPathLength - (tailEnd - tailStart)) : 0f);
        if (d < topLen)
        {
            EvaluateEdgeWithTail(d, new Vector2(tl.x, tl.y + r), Vector2.right, Vector2.up,
                hasTail && _tailEdge == TailEdge.Top, tailStart, tailEnd,
                out pos, out norm, out wobbleEnabled);
            return;
        }
        d -= topLen;

        if (d < arc) { GetArcPoint(tr, r, Mathf.PI * 0.5f, d / arc, out pos, out norm); wobbleEnabled = true; return; }
        d -= arc;

        float rightLen = h + (hasTail && _tailEdge == TailEdge.Right ? (_tailPathLength - (tailEnd - tailStart)) : 0f);
        if (d < rightLen)
        {
            EvaluateEdgeWithTail(d, new Vector2(tr.x + r, tr.y), Vector2.down, Vector2.right,
                hasTail && _tailEdge == TailEdge.Right, tailStart, tailEnd,
                out pos, out norm, out wobbleEnabled);
            return;
        }
        d -= rightLen;

        if (d < arc) { GetArcPoint(br, r, 0f, d / arc, out pos, out norm); wobbleEnabled = true; return; }
        d -= arc;

        float bottomLen = w + (hasTail && _tailEdge == TailEdge.Bottom ? (_tailPathLength - (tailEnd - tailStart)) : 0f);
        if (d < bottomLen)
        {
            EvaluateEdgeWithTail(d, new Vector2(br.x, br.y - r), Vector2.left, Vector2.down,
                hasTail && _tailEdge == TailEdge.Bottom, tailStart, tailEnd,
                out pos, out norm, out wobbleEnabled);
            return;
        }
        d -= bottomLen;

        if (d < arc) { GetArcPoint(bl, r, -Mathf.PI * 0.5f, d / arc, out pos, out norm); wobbleEnabled = true; return; }
        d -= arc;

        float leftLen = h + (hasTail && _tailEdge == TailEdge.Left ? (_tailPathLength - (tailEnd - tailStart)) : 0f);
        if (d < leftLen)
        {
            EvaluateEdgeWithTail(d, new Vector2(bl.x - r, bl.y), Vector2.up, Vector2.left,
                hasTail && _tailEdge == TailEdge.Left, tailStart, tailEnd,
                out pos, out norm, out wobbleEnabled);
            return;
        }
        d -= leftLen;
        GetArcPoint(tl, r, Mathf.PI, d / Mathf.Max(arc, 0.0001f), out pos, out norm);
        wobbleEnabled = true;
    }

    // Evaluates a straight body edge or its attached, non-wobbling tail path.
    private void EvaluateEdgeWithTail(
    float d, Vector2 start, Vector2 tangent, Vector2 outward,
    bool isTailEdge, float tailStart, float tailEnd,
    out Vector2 pos, out Vector2 norm, out bool wobbleEnabled)
    {
        if (!isTailEdge || d < tailStart)
        {
            pos = start + tangent * d;
            norm = outward;
            wobbleEnabled = !isTailEdge || d < tailStart - _perimeterSampleSpacing;
            return;
        }
        Vector2 p1 = start + tangent * tailStart;
        Vector2 p2 = start + tangent * tailEnd;
        Vector2 baseCenter = (p1 + p2) * 0.5f;
        Vector2 curveStart = baseCenter + tangent * _tailCurveStart.x + outward * _tailCurveStart.y;
        Vector2 curveEnd = baseCenter + tangent * _tailCurveEnd.x + outward * _tailCurveEnd.y;
        float dTail = d - tailStart;
        if (dTail < _tailStraight1Length)
        {
            float t = dTail / Mathf.Max(_tailStraight1Length, 0.0001f);
            pos = Vector2.Lerp(p1, curveStart, t);
            Vector2 dir = (curveStart - p1).normalized;
            norm = new Vector2(-dir.y, dir.x);
            wobbleEnabled = false;
            return;
        }
        dTail -= _tailStraight1Length;
        if (_tailCurveLength > 0f && dTail < _tailCurveLength)
        {
            float t = dTail / _tailCurveLength;
            Vector2 curvePoint = GetQuadraticCurvePoint(_tailCurveStart, _tailCurveControl, _tailCurveEnd, t);
            pos = baseCenter + tangent * curvePoint.x + outward * curvePoint.y;
            Vector2 curveDirection = (1f - t) * (_tailCurveControl - _tailCurveStart) +
                t * (_tailCurveEnd - _tailCurveControl);
            Vector2 dir = (tangent * curveDirection.x + outward * curveDirection.y).normalized;
            norm = new Vector2(-dir.y, dir.x);
            wobbleEnabled = false;
            return;
        }
        dTail -= _tailCurveLength;
        if (dTail < _tailStraight2Length)
        {
            float t = dTail / Mathf.Max(_tailStraight2Length, 0.0001f);
            pos = Vector2.Lerp(curveEnd, p2, t);
            Vector2 dir = (p2 - curveEnd).normalized;
            norm = new Vector2(-dir.y, dir.x);
            wobbleEnabled = false;
            return;
        }
        float remaining = dTail - _tailStraight2Length;
        pos = p2 + tangent * remaining;
        norm = outward;
        wobbleEnabled = remaining > _perimeterSampleSpacing;
    }

    // Returns a point on a quadratic Bezier curve.
    private static Vector2 GetQuadraticCurvePoint(Vector2 start, Vector2 control, Vector2 end, float t)
    {
        Vector2 first = Vector2.Lerp(start, control, t);
        Vector2 second = Vector2.Lerp(control, end, t);
        return Vector2.Lerp(first, second, t);
    }

    // Approximates a quadratic Bezier's arc length with evenly spaced line segments.
    private static float GetQuadraticCurveLength(Vector2 start, Vector2 control, Vector2 end, int segments)
    {
        float length = 0f;
        Vector2 previous = start;
        for (int i = 1; i <= segments; i++)
        {
            Vector2 current = GetQuadraticCurvePoint(start, control, end, i / (float)segments);
            length += Vector2.Distance(previous, current);
            previous = current;
        }
        return length;
    }

    // Returns a point and outward normal on one rounded rectangle corner.
    private void GetArcPoint(Vector2 center, float radius, float startAngle, float t, out Vector2 pos, out Vector2 norm)
    {
        float angle = startAngle - t * (Mathf.PI * 0.5f);
        norm = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        pos = center + norm * radius;
    }
}