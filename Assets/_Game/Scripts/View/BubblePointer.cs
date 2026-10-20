using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Đuôi tam giác của bong bóng; vẽ bằng mesh để giữ đầu nhọn ở mọi kích thước.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BubblePointer : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            mesh.AddVert(new Vector3(rect.xMin, rect.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMax, rect.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(rect.center.x, rect.yMin), color, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
        }
    }
}
