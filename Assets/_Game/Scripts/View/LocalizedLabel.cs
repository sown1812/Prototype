using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Refreshes presentation text, including labels on previously hidden screens.</summary>
    public sealed class LocalizedLabel : MonoBehaviour
    {
        private Text _text;
        private Func<string> _value;

        public static void Bind(Text text, Func<string> value)
        {
            var label = text.gameObject.AddComponent<LocalizedLabel>();
            label._text = text;
            label._value = value;
            label.Refresh();
        }

        private void OnEnable() { Localization.Changed += Refresh; Refresh(); }
        private void OnDisable() => Localization.Changed -= Refresh;
        private void Refresh() { if (_text != null && _value != null) _text.text = _value(); }
    }
}
