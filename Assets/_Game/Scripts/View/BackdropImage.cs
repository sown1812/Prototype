using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Fills the viewport by cropping the sprite, keeping scenery proportions intact.</summary>
    public sealed class BackdropImage : Image
    {
        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            base.OnPopulateMesh(vertices);
            if (sprite == null || type != Type.Simple) return;
            var rect = rectTransform.rect;
            if (rect.width <= 0 || rect.height <= 0 || sprite.rect.height <= 0) return;

            float imageAspect = sprite.rect.width / sprite.rect.height;
            float viewAspect = rect.width / rect.height;
            var visible = viewAspect < imageAspect
                ? new Vector2(viewAspect / imageAspect, 1)
                : new Vector2(1, imageAspect / viewAspect);
            var uv = DataUtility.GetOuterUV(sprite);
            var center = new Vector2((uv.x + uv.z) * 0.5f, (uv.y + uv.w) * 0.5f);
            var vertex = new UIVertex();
            for (int i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                vertex.uv0 = new Vector2(
                    center.x + (vertex.uv0.x - center.x) * visible.x,
                    center.y + (vertex.uv0.y - center.y) * visible.y);
                vertices.SetUIVertex(vertex, i);
            }
        }
    }
}
