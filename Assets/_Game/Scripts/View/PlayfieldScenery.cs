using Game.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Flat scenery and dirt lanes: decorative meshes, aligned with the playable rows.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PlayfieldScenery : MaskableGraphic
    {
        private bool _lane;
        private Texture2D _laneTexture;
        public override Texture mainTexture => _laneTexture != null ? _laneTexture : base.mainTexture;
        private static readonly Color Grass = new Color32(103, 166, 60, 255);
        private static readonly Color Leaves = new Color32(39, 113, 65, 255);

        public static Graphic Create(Transform parent, string name = "Background", UiSkin skin = null, bool battle = false)
        {
            var art = skin != null ? (battle ? skin.BattleBackdrop(ScreenLayout.Portrait) : skin.PrepBackdrop(ScreenLayout.Portrait)) : null;
            if (art != null)
            {
                var image = Ui.Background(name, parent, art, Grass);
                FullBleed.Apply(image.rectTransform);
                return image;
            }
            var scenery = Ui.Rect(name, parent).Stretch().gameObject.AddComponent<PlayfieldScenery>();
            scenery.raycastTarget = false;
            FullBleed.Apply(scenery.rectTransform);
            return scenery;
        }

        public static RectTransform Lane(string name, Transform parent, Vector2 anchor, Vector2 offset, float height, Sprite art = null)
        {
            var rect = Ui.Rect(name, parent);
            rect.anchorMin = new Vector2(0, anchor.y);
            rect.anchorMax = new Vector2(1, anchor.y);
            rect.sizeDelta = new Vector2(0, art != null ? height * 1.5f : height);
            rect.anchoredPosition = offset;
            var lane = rect.gameObject.AddComponent<PlayfieldScenery>();
            lane._lane = true;
            lane._laneTexture = art != null ? art.texture : null;
            lane.raycastTarget = false;
            return rect;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            if (_lane)
            {
                if (_laneTexture != null)
                {
                    // Repeat only horizontally; the alpha grass edges keep their natural silhouette.
                    float repeats = r.width / (r.height * _laneTexture.width / _laneTexture.height);
                    mesh.AddVert(new Vector2(r.xMin, r.yMin), Color.white, Vector2.zero);
                    mesh.AddVert(new Vector2(r.xMin, r.yMax), Color.white, Vector2.up);
                    mesh.AddVert(new Vector2(r.xMax, r.yMax), Color.white, new Vector2(repeats, 1));
                    mesh.AddVert(new Vector2(r.xMax, r.yMin), Color.white, new Vector2(repeats, 0));
                    mesh.AddTriangle(0, 1, 2); mesh.AddTriangle(0, 2, 3);
                    return;
                }
                Quad(mesh, r, new Color32(151, 132, 53, 255));
                Quad(mesh, new Rect(r.xMin, r.yMin + 6, r.width, r.height - 12), new Color32(239, 203, 99, 255));
                Quad(mesh, new Rect(r.xMin, r.yMax - 14, r.width, 7), new Color32(249, 218, 122, 255));
                for (float x = r.xMin - 30; x < r.xMax + 30; x += 58)
                {
                    Oval(mesh, new Vector2(x, r.yMax + 2), new Vector2(40, 8), Grass);
                    Oval(mesh, new Vector2(x + 24, r.yMin - 1), new Vector2(34, 7), Grass);
                }
                return;
            }
            Quad(mesh, r, new Color32(130, 216, 236, 255));
            for (int i = 0; i < 6; i++)
            {
                float x = r.xMin + r.width * (i + 0.3f) / 5;
                float y = r.yMin + r.height * (0.91f + Mathf.Sin(i * 3) * 0.035f);
                float cloud = Mathf.Min(r.width * 0.10f, 190);
                Oval(mesh, new Vector2(x, y), new Vector2(cloud, cloud * 0.25f), new Color32(218, 247, 245, 255));
                Oval(mesh, new Vector2(x + cloud * 0.22f, y + cloud * 0.17f), new Vector2(cloud * 0.55f, cloud * 0.35f), new Color32(218, 247, 245, 255));
            }
            for (int i = 0; i < 7; i++)
            {
                float x = r.xMin + r.width * i / 6;
                float baseY = r.yMin + r.height * 0.76f;
                var peak = new Vector2(x, baseY + r.width * (0.09f + 0.025f * Mathf.Sin(i * 2)));
                Triangle(mesh, new Vector2(x - r.width * 0.14f, baseY),
                    new Vector2(x + r.width * 0.16f, baseY), peak, new Color32(71, 160, 174, 255));
                Triangle(mesh, peak, new Vector2(x + r.width * 0.16f, baseY),
                    new Vector2(x + r.width * 0.025f, baseY), new Color32(92, 180, 189, 255));
            }
            Quad(mesh, new Rect(r.xMin, r.yMin, r.width, r.height * 0.78f), Grass);
            Quad(mesh, new Rect(r.xMin, r.yMin + r.height * 0.75f, r.width, r.height * 0.055f), Leaves);
            for (int i = 0; i < 38; i++)
            {
                float x = r.xMin + r.width * i / 37;
                float y = r.yMin + r.height * 0.79f;
                Oval(mesh, new Vector2(x, y), new Vector2(r.width / 26, r.height * (0.033f + 0.012f * Mathf.Sin(i * 7))), Leaves);
                Oval(mesh, new Vector2(x + 12, y - r.height * 0.03f), new Vector2(r.width / 42, r.height * 0.026f), new Color32(30, 99, 53, 255));
            }
            for (int i = 0; i < 42; i++)
            {
                float x = r.xMin + r.width * ((i * 0.618034f) % 1);
                float y = r.yMin + r.height * (0.16f + ((i * 0.381966f) % 1) * 0.53f);
                Triangle(mesh, new Vector2(x - 5, y), new Vector2(x + 3, y), new Vector2(x - 4, y + 8), new Color32(86, 149, 49, 255));
                Triangle(mesh, new Vector2(x, y), new Vector2(x + 7, y), new Vector2(x + 9, y + 6), new Color32(86, 149, 49, 255));
            }
            // A single quiet foreground silhouette leaves the buttons easy to read.
            var foreground = new Color32(32, 66, 38, 255);
            Quad(mesh, new Rect(r.xMin, r.yMin, r.width, r.height * 0.07f), foreground);
            for (int i = 0; i < 24; i++)
                Oval(mesh, new Vector2(r.xMin + r.width * i / 23, r.yMin + r.height * 0.065f),
                    new Vector2(r.width / 28, r.height * (0.016f + 0.01f * Mathf.Sin(i * 4))), foreground);
        }

        private static void Quad(VertexHelper mesh, Rect r, Color tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector2(r.xMin, r.yMin), tint, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin, r.yMax), tint, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax, r.yMax), tint, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax, r.yMin), tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        private static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero); mesh.AddVert(b, tint, Vector2.zero); mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 2, start + 1);
        }

        private static void Oval(VertexHelper mesh, Vector2 center, Vector2 radius, Color tint)
        {
            const int count = 16;
            int start = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i <= count; i++)
            {
                float angle = -i * Mathf.PI * 2 / count;
                mesh.AddVert(center + new Vector2(Mathf.Cos(angle) * radius.x, Mathf.Sin(angle) * radius.y), tint, Vector2.zero);
                if (i > 0) mesh.AddTriangle(start, start + i, start + i + 1);
            }
        }
    }
}
