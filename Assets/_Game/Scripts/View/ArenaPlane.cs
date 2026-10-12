using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Trapezoid ground drawn by the existing uGUI renderer.</summary>
    public sealed class ArenaPlane : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            var rect = rectTransform.rect;
            vertices.AddVert(new Vector3(rect.xMin, rect.yMin), color, Vector2.zero);
            vertices.AddVert(new Vector3(rect.xMax, rect.yMin), color, Vector2.right);
            vertices.AddVert(new Vector3(rect.xMax * 0.88f, rect.yMax), color, Vector2.one);
            vertices.AddVert(new Vector3(rect.xMin * 0.88f, rect.yMax), color, Vector2.up);
            vertices.AddTriangle(0, 3, 2);
            vertices.AddTriangle(2, 1, 0);
        }
    }
}
