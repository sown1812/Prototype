using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Three reusable dots; no allocations while the waiting screen animates.</summary>
    public sealed class BusyIndicator : MonoBehaviour
    {
        private readonly Image[] _dots = new Image[3];

        public static BusyIndicator Create(Transform parent)
        {
            var root = Ui.Rect("BusyIndicator", parent);
            root.sizeDelta = new Vector2(100, 28);
            var view = root.gameObject.AddComponent<BusyIndicator>();
            for (int i = 0; i < 3; i++)
            {
                view._dots[i] = Ui.Ellipse("Dot" + i, root, Ui.Accent);
                view._dots[i].rectTransform.Place(0.5f, 0.5f, new Vector2((i - 1) * 28, 0), new Vector2(16, 16));
            }
            return view;
        }

        private void Update()
        {
            for (int i = 0; i < 3; i++)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5 - i * 0.8f);
                var color = Ui.Accent;
                color.a = 0.35f + pulse * 0.65f;
                _dots[i].color = color;
                _dots[i].transform.localScale = Vector3.one * (0.7f + pulse * 0.3f);
            }
        }
    }
}
