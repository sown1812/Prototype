using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.View
{
    /// <summary>Short unscaled fade and Escape dismissal for the topmost modal.</summary>
    public sealed class UiEntrance : MonoBehaviour
    {
        private CanvasGroup _group;
        private Action _close;

        public static void Apply(GameObject root, Action close = null)
        {
            var effect = root.GetComponent<UiEntrance>() ?? root.AddComponent<UiEntrance>();
            effect._group = root.GetComponent<CanvasGroup>() ?? root.AddComponent<CanvasGroup>();
            effect._close = close;
        }

        private void OnEnable()
        {
            if (_group != null && Application.isPlaying) StartCoroutine(Appear());
        }

        private IEnumerator Appear()
        {
            _group.alpha = 0;
            for (float t = 0; t < 0.16f; t += Time.unscaledDeltaTime)
            {
                _group.alpha = Mathf.SmoothStep(0, 1, t / 0.16f);
                yield return null;
            }
            _group.alpha = 1;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (_group != null) _group.alpha = 1;
        }

        private void Update()
        {
            if (_close == null || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            var modals = canvas.rootCanvas.GetComponentsInChildren<UiEntrance>();
            for (int i = modals.Length - 1; i >= 0; i--)
            {
                if (modals[i]._close == null) continue;
                if (modals[i] == this) _close();
                return;
            }
        }
    }
}
