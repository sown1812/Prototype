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

        /// <summary>Khung hình gần nhất một hộp thoại đã dùng phím Esc để đóng – phím Esc đó không còn cho ai khác.</summary>
        public static int EscapeConsumedFrame { get; private set; } = -1;

        /// <summary>Có hộp thoại đóng-được-bằng-Esc nào đang mở, hoặc vừa ăn phím Esc trong khung hình này.</summary>
        public static bool EscapeTaken
        {
            get
            {
                if (EscapeConsumedFrame == Time.frameCount) return true;
                foreach (var modal in FindObjectsByType<UiEntrance>(FindObjectsSortMode.None))
                    if (modal._close != null && modal.isActiveAndEnabled) return true;
                return false;
            }
        }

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
                if (modals[i] == this) { EscapeConsumedFrame = Time.frameCount; _close(); }
                return;
            }
        }
    }
}
