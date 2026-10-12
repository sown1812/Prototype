using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Chữ bay lên rồi mờ dần (sát thương, buff, kỹ năng).</summary>
    public sealed class FloatingText : MonoBehaviour
    {
        private Text _text;
        private RectTransform _rt;
        private float _life;
        private float _age;
        private float _speed;

        public static void Spawn(Transform parent, Vector2 anchoredPos, string value, Color color, int size = 44, float life = 0.9f)
        {
            var t = Ui.Text("Float", parent, value, size, color);
            t.fontStyle = FontStyle.Bold;
            t.rectTransform.Place(0.5f, 0.5f, anchoredPos, new Vector2(520, 80));
            Ui.Outline(t);
            var f = t.gameObject.AddComponent<FloatingText>();
            f._text = t;
            f._rt = t.rectTransform;
            f._life = life;
            f._speed = 90f;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            _rt.anchoredPosition += Vector2.up * (_speed * Time.deltaTime);
            var c = _text.color;
            c.a = Mathf.Clamp01(1f - (_age / _life) * (_age / _life));
            _text.color = c;
            if (_age >= _life) Destroy(gameObject);
        }
    }
}
