using System.Collections.Generic;
using UnityEngine;

public static class RingSegmentGeometry
{
    public const float MinDegreesPerStep = 0.1f;
    public const float MinSegmentLength = 1f;

    private readonly struct Corner
    {
        public readonly Vector2 Center;
        public readonly Vector2 StraightEdge;
        public readonly Vector2 RoundedEdge;

        public Corner(Vector2 center, Vector2 straightEdge, Vector2 roundedEdge)
        {
            Center = center;
            StraightEdge = straightEdge;
            RoundedEdge = roundedEdge;
        }
    }
    
    public static Vector2 GetPoint(float radius, float angleDegrees)
    {
        // Converts the angle from degrees to radians and calculates the point on the circle at the given radius and angle
        float radians = angleDegrees * Mathf.Deg2Rad;
        // Sin for x and Cos for y to match the clockwise angle calculation from north
        return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * radius;
    }

    public static int GetStepCount(float sweepAngle, float degreesPerStep)
    {
        if (sweepAngle <= 0f)
        {
            return 0;
        }

        degreesPerStep = Mathf.Max(degreesPerStep, MinDegreesPerStep);
        // Ensures that the degrees per step is not smaller than the minimum allowed to avoid too many steps
        return Mathf.Max(1, Mathf.CeilToInt(sweepAngle / degreesPerStep));
    }

    public static void Build(float innerRadius, float outerRadius, float startAngle, float sweepAngle, float degreesPerStep, List<Vector2> vertices, List<int> triangles, float gapWidth = 0f)
    {
        vertices.Clear();
        triangles.Clear();

        innerRadius = Mathf.Max(0f, innerRadius);
        sweepAngle = Mathf.Clamp(sweepAngle, 0f, 360f);

        if (sweepAngle <= 0f || outerRadius <= innerRadius)
        {
            return;
        }

        int steps = GetStepCount(sweepAngle, degreesPerStep);

        // All segments can use the same inner point if the inner radius is zero, forming a fan shape
        if (innerRadius <= 0f)
        {
            BuildFan(outerRadius, startAngle, sweepAngle, steps, vertices, triangles);
            return;
        }

        float halfGap = Mathf.Max(0f, gapWidth) * 0.5f;
        float innerInset = Mathf.Asin(Mathf.Min(1f, halfGap / innerRadius)) * Mathf.Rad2Deg;
        float outerInset = Mathf.Asin(Mathf.Min(1f, halfGap / outerRadius)) * Mathf.Rad2Deg;

        if (sweepAngle - 2f * innerInset <= 0f)
        {
            return;
        }

        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            vertices.Add(GetPoint(innerRadius, startAngle + innerInset + (sweepAngle - 2f * innerInset) * t));
            vertices.Add(GetPoint(outerRadius, startAngle + outerInset + (sweepAngle - 2f * outerInset) * t));
        }

        for (int i = 0; i < steps; i++)
        {
            int inner0 = i * 2;
            int outer0 = inner0 + 1;
            int inner1 = inner0 + 2;
            int outer1 = inner0 + 3;

            // Defines the two triangles for the current segment using the inner and outer vertices
            triangles.Add(inner0);
            triangles.Add(inner1);
            triangles.Add(outer1);

            triangles.Add(inner0);
            triangles.Add(outer1);
            triangles.Add(outer0);
        }
    }

    public static void BuildRoundedOutline(float innerRadius, float outerRadius, float startAngle, float sweepAngle, float gapWidth, float cornerRadius, float maxSegmentLength, List<Vector2> outline, List<Vector2> normals)
    {
        outline.Clear();
        normals.Clear();

        float halfGap = Mathf.Max(0f, gapWidth) * 0.5f;

        if (sweepAngle <= 0f || sweepAngle >= 360f || innerRadius <= halfGap || outerRadius <= innerRadius)
        {
            return;
        }

        maxSegmentLength = Mathf.Max(MinSegmentLength, maxSegmentLength);

        float innerEdgeWidth = 2f * innerRadius * Mathf.Sin(sweepAngle * 0.5f * Mathf.Deg2Rad) - gapWidth;
        float maxCornerRadius = Mathf.Max(0f, Mathf.Min((outerRadius - innerRadius) * 0.5f, innerEdgeWidth * 0.5f));
        cornerRadius = Mathf.Clamp(cornerRadius, 0f, maxCornerRadius);

        float endAngle = startAngle + sweepAngle;

        Corner startOuter = GetCorner(startAngle, 1f, halfGap, outerRadius, cornerRadius, true);
        Corner endOuter = GetCorner(endAngle, -1f, halfGap, outerRadius, cornerRadius, true);
        Corner endInner = GetCorner(endAngle, -1f, halfGap, innerRadius, cornerRadius, false);
        Corner startInner = GetCorner(startAngle, 1f, halfGap, innerRadius, cornerRadius, false);

        // 1. Outer arc
        float fromRadians = GetAngleRadians(startOuter.RoundedEdge, Vector2.zero);
        float toRadians = GetAngleRadians(endOuter.RoundedEdge, Vector2.zero);
        AddArcPoints(outline, normals, Vector2.zero, outerRadius, fromRadians, GetClockwiseSweepRadians(fromRadians, toRadians), maxSegmentLength, 1f);

        // 2. Outer corner at the end edge
        fromRadians = GetAngleRadians(endOuter.RoundedEdge, endOuter.Center);
        toRadians = GetAngleRadians(endOuter.StraightEdge, endOuter.Center);
        AddArcPoints(outline, normals, endOuter.Center, cornerRadius, fromRadians, GetClockwiseSweepRadians(fromRadians, toRadians), maxSegmentLength, 1f);

        // 3. End edge, from outside to inside
        Vector2 endDirection = GetPoint(1f, endAngle);
        AddStraightEdgePoints(outline, normals, endOuter.StraightEdge, endInner.StraightEdge, new Vector2(endDirection.y, -endDirection.x), maxSegmentLength);

        // 4. Inner corner at the end edge
        fromRadians = GetAngleRadians(endInner.StraightEdge, endInner.Center);
        toRadians = GetAngleRadians(endInner.RoundedEdge, endInner.Center);
        AddArcPoints(outline, normals, endInner.Center, cornerRadius, fromRadians, GetClockwiseSweepRadians(fromRadians, toRadians), maxSegmentLength, 1f);

        // 5. Inner arc
        fromRadians = GetAngleRadians(endInner.RoundedEdge, Vector2.zero);
        toRadians = GetAngleRadians(startInner.RoundedEdge, Vector2.zero);
        AddArcPoints(outline, normals, Vector2.zero, innerRadius, fromRadians, GetCounterClockwiseSweepRadians(fromRadians, toRadians), maxSegmentLength, -1f);

        // 6. Inner corner at the start edge
        fromRadians = GetAngleRadians(startInner.RoundedEdge, startInner.Center);
        toRadians = GetAngleRadians(startInner.StraightEdge, startInner.Center);
        AddArcPoints(outline, normals, startInner.Center, cornerRadius, fromRadians, GetClockwiseSweepRadians(fromRadians, toRadians), maxSegmentLength, 1f);

        // 7. Start edge
        Vector2 startDirection = GetPoint(1f, startAngle);
        AddStraightEdgePoints(outline, normals, startInner.StraightEdge, startOuter.StraightEdge, new Vector2(-startDirection.y, startDirection.x), maxSegmentLength);

        // 8. Outer corner at the start edge
        fromRadians = GetAngleRadians(startOuter.StraightEdge, startOuter.Center);
        toRadians = GetAngleRadians(startOuter.RoundedEdge, startOuter.Center);
        AddArcPoints(outline, normals, startOuter.Center, cornerRadius, fromRadians, GetClockwiseSweepRadians(fromRadians, toRadians), maxSegmentLength, 1f);
    }

    public static Vector2 GetOutlineCenter(float innerRadius, float outerRadius, float startAngle, float sweepAngle)
    {
        return GetPoint((innerRadius + outerRadius) * 0.5f, startAngle + sweepAngle * 0.5f);
    }

    public static void BuildFanFromOutline(Vector2 center, IReadOnlyList<Vector2> outline, List<Vector2> vertices, List<int> triangles)
    {
        vertices.Clear();
        triangles.Clear();

        if (outline.Count < 3)
        {
            return;
        }

        vertices.Add(center);
        vertices.AddRange(outline);

        for (int i = 0; i < outline.Count; i++)
        {
            int nextIndex = (i + 1) % outline.Count;

            triangles.Add(0);
            triangles.Add(i + 1);
            triangles.Add(nextIndex + 1);
        }
    }

    private static void BuildFan(float radius, float startAngle, float sweepAngle, int steps, List<Vector2> vertices, List<int> triangles)
    {
        vertices.Add(Vector2.zero);

        for (int i = 0; i <= steps; i++)
        {
            vertices.Add(GetPoint(radius, startAngle + sweepAngle * i / steps));
        }

        for (int i = 0; i < steps; i++)
        {
            // Every triangle works from the center point and connects to two consecutive outer vertices
            triangles.Add(0);
            triangles.Add(i + 1);
            triangles.Add(i + 2);
        }
    }
    
    private static Corner GetCorner(float straightEdgeAngle, float rotationDirection /*1 = clockwise */, float halfGap, float roundedEdgeRadius, float cornerRadius, bool isOuter)
    {
        Vector2 directionAlongStraightEdge = GetPoint(1f, straightEdgeAngle);
        Vector2 inwardDirection = rotationDirection * new Vector2(directionAlongStraightEdge.y, -directionAlongStraightEdge.x);

        float centerDistanceFromOrigin = isOuter ? roundedEdgeRadius - cornerRadius : roundedEdgeRadius + cornerRadius;
        float offset = halfGap + cornerRadius;
        float distanceAlongEdge = Mathf.Sqrt(Mathf.Max(0f, centerDistanceFromOrigin * centerDistanceFromOrigin - offset * offset));

        Vector2 center = directionAlongStraightEdge * distanceAlongEdge + inwardDirection * offset;
        Vector2 straightEdge = directionAlongStraightEdge * distanceAlongEdge + inwardDirection * halfGap;
        Vector2 roundedEdge = center.normalized * roundedEdgeRadius;

        return new Corner(center, straightEdge, roundedEdge);
    }

    private static float GetAngleRadians(Vector2 point, Vector2 pivot)
    {
        return Mathf.Atan2(point.y - pivot.y, point.x - pivot.x);
    }

    private static float GetClockwiseSweepRadians(float fromRadians, float toRadians)
    {
        float sweep = toRadians - fromRadians;
        while (sweep > 0f)
        {
            sweep -= 2f * Mathf.PI;
        }

        return sweep;
    }

    private static float GetCounterClockwiseSweepRadians(float fromRadians, float toRadians)
    {
        float sweep = toRadians - fromRadians;
        while (sweep < 0f)
        {
            sweep += 2f * Mathf.PI;
        }

        return sweep;
    }

    private static void AddArcPoints(List<Vector2> outline, List<Vector2> normals, Vector2 arcCenter, float arcRadius, float startAngleRadians, float sweepRadians, float maxSegmentLength, float normalDirection)
    {
        if (arcRadius <= 0.0001f || Mathf.Abs(sweepRadians) <= 0.0001f)
        {
            return;
        }

        int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(sweepRadians) * arcRadius / maxSegmentLength));

        for (int i = 0; i < steps; i++)
        {
            float angle = startAngleRadians + sweepRadians * i / steps;
            Vector2 directionFromCenter = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            outline.Add(arcCenter + directionFromCenter * arcRadius);
            normals.Add(directionFromCenter * normalDirection);
        }
    }

    private static void AddStraightEdgePoints(List<Vector2> outline, List<Vector2> normals, Vector2 from, Vector2 to, Vector2 normalDirection, float maxSegmentLength)
    {
        int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) / maxSegmentLength));

        // Last point is left out because it will be added as the first point of the next segment
        for (int i = 0; i < steps; i++)
        {
            outline.Add(Vector2.Lerp(from, to, (float)i / steps));
            normals.Add(normalDirection);
        }
    }

    
}