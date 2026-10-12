using Game.Data;
using Game.Logic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Điểm vào của scene Game: dựng camera, UI, phiên online và nối các màn hình với nhau.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private UnitDatabase database;
        [SerializeField] private UiSkin skin;
        private void Start()
        {
            Localization.Initialize();
            if (database == null)
            {
                Debug.LogError("GameBootstrap: chưa gán UnitDatabase.");
                return;
            }

            EnsureCamera();
            EnsureEventSystem();
            var canvas = BuildCanvas();

            var abilities = AbilityRegistry.CreateDefault();
            foreach (var def in database.ToDefs())
                if (!string.IsNullOrEmpty(def.AbilityId) && !abilities.Has(def.AbilityId))
                    Debug.LogWarning("Unit '" + def.Id + "' có abilityId không tồn tại: " + def.AbilityId);

            OnlineGameController.Create(canvas, database, skin);
            LanguageSelector.Create(canvas, skin);
            AudioSettingsView.Create(canvas, skin);
        }

        private static void EnsureCamera()
        {
            if (Camera.main != null) return;
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Ui.Dark;
            go.transform.position = new Vector3(0, 0, -10);
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        private RectTransform BuildCanvas()
        {
            var go = new GameObject("Canvas");
            go.layer = 5;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            // Keep at least the full reference area visible on tall or wide Game views.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            return (RectTransform)go.transform;
        }
    }
}
