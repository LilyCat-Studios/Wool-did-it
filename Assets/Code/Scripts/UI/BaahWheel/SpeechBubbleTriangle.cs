using UnityEngine;
using UnityEngine.UI;

public class SpeechBubbleTriangle : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = GetPixelAdjustedRect();
        Color32 vertexColor = color;

        vh.AddVert(new Vector3(rect.xMin, rect.yMin), vertexColor, Vector4.zero);
        vh.AddVert(new Vector3(rect.center.x, rect.yMax), vertexColor, Vector4.zero);
        vh.AddVert(new Vector3(rect.xMax, rect.yMin), vertexColor, Vector4.zero);

        vh.AddTriangle(0, 1, 2);
    }
}