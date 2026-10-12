using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Chữ bay lên rồi mờ dần (sát thương, buff, kỹ năng).</summary>
    public sealed class FloatingText : MonoBehaviour
    {
        private System.Func<float> _speedScale;
        private Text _text;
        private RectTransform _rt;
        private float _life;
        private float _age;
        private float _speed;

        public static void Spawn(Transform parent, Vector2 anchoredPos, string value, Color color, int size = 44, float life = 0.9f, System.Func<float> speedScale = null)
            => Create(parent, anchoredPos, value, color, size, life, speedScale);

        public static void SpawnLocalized(Transform parent, Vector2 anchoredPos, string key, Color color, int size = 32, float life = 0.9f, System.Func<float> speedScale = null)
        {
            var text = Create(parent, anchoredPos, Localization.Get(key), color, size, life, speedScale);
            LocalizedLabel.Bind(text, () => Localization.Get(key));
        }

        public static void SpawnGold(Transform parent, Vector2 pos, int amount)
        {
            var text = Create(parent, pos, "", Ui.Gold, 32, 1.1f);
            LocalizedLabel.Bind(text, () => "+" + amount + " " + Localization.Get("gold"));
        }

        private static Text Create(Transform parent, Vector2 anchoredPos, string value, Color color, int size, float life, System.Func<float> speedScale = null)
        {
            var t = Ui.Text("Float", parent, value, size, color);
            Ui.Emphasize(t);
            t.rectTransform.Place(0.5f, 0.5f, anchoredPos, new Vector2(520, 80));
            Ui.Outline(t);
            var f = t.gameObject.AddComponent<FloatingText>();
            f._text = t;
            f._rt = t.rectTransform;
            f._life = life;
            f._speedScale = speedScale;
            f._speed = 90f;
            return t;
        }

        private void Update()
        {
            float delta = Time.deltaTime * (_speedScale?.Invoke() ?? 1f);
            _age += delta;
            _rt.anchoredPosition += Vector2.up * (_speed * delta);
            var c = _text.color;
            c.a = Mathf.Clamp01(1f - (_age / _life) * (_age / _life));
            _text.color = c;
            if (_age >= _life) Destroy(gameObject);
        }
    }
}
