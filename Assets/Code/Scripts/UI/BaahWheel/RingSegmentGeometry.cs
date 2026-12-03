using System.Collections.Generic;
using UnityEngine;

public static class RingSegmentGeometry
{
    public const float MinDegreesPerStep = 0.1f;
    
    public static Vector2 GetPoint(float radius, float angleDegrees)
    {
        float radians = angleDegrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * radius;
    }

    public static int GetStepCount(float sweepAngle, float degreesPerStep)
    {
        if (sweepAngle <= 0f)
        {
            return 0;
        }

        degreesPerStep = Mathf.Max(degreesPerStep, MinDegreesPerStep);
        return Mathf.Max(1, Mathf.CeilToInt(sweepAngle / degreesPerStep));
    }

    public static void Build(float innerRadius, float outerRadius, float startAngle, float sweepAngle, float degreesPerStep, List<Vector2> vertices, List<int> triangles)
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

        if (innerRadius <= 0f)
        {
            BuildFan(outerRadius, startAngle, sweepAngle, steps, vertices, triangles);
            return;
        }

        for (int i = 0; i <= steps; i++)
        {
            float angle = startAngle + sweepAngle * i / steps;
            vertices.Add(GetPoint(innerRadius, angle));
            vertices.Add(GetPoint(outerRadius, angle));
        }

        for (int i = 0; i < steps; i++)
        {
            int inner0 = i * 2;
            int outer0 = inner0 + 1;
            int inner1 = inner0 + 2;
            int outer1 = inner0 + 3;

            triangles.Add(inner0);
            triangles.Add(inner1);
            triangles.Add(outer1);

            triangles.Add(inner0);
            triangles.Add(outer1);
            triangles.Add(outer0);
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
            triangles.Add(0);
            triangles.Add(i + 1);
            triangles.Add(i + 2);
        }
    }
}