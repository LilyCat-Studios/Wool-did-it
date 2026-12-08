using System.Collections.Generic;
using UnityEngine;

public static class RingSegmentGeometry
{
    public const float MinDegreesPerStep = 0.1f;
    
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
}