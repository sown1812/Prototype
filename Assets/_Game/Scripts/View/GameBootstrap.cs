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
        /// <summary><c>Data/Balance/balance.json</c> – bản cân bằng cho chế độ chơi với máy (online thì server gửi xuống).</summary>
        [SerializeField] private TextAsset balance;
        private void Start()
        {
            Localization.Initialize();
            if (database == null)
            {
                Debug.LogError("GameBootstrap: chưa gán UnitDatabase.");
                return;
            }

            ScreenLayout.ChooseOrientation();
            EnsureCamera();
            EnsureEventSystem();
            var canvas = SafeArea.Create(BuildCanvas());

            var abilities = AbilityRegistry.CreateDefault();
            foreach (var def in database.ToDefs())
                if (!string.IsNullOrEmpty(def.AbilityId) && !abilities.Has(def.AbilityId))
                    Debug.LogWarning("Unit '" + def.Id + "' có abilityId không tồn tại: " + def.AbilityId);

            var game = OnlineGameController.Create(canvas, database, skin, balanceJson: balance != null ? balance.text : null);
            LanguageSelector.Create(canvas, skin);
            var settings = AudioSettingsView.Create(canvas, skin);
            var help = HelpView.Create(canvas, skin);
            game.Menu.HelpRequested += help.Show;
            settings.HelpRequested += help.Show;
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
            ScreenLayout.ConfigureScaler(go.AddComponent<CanvasScaler>(), ScreenLayout.Compact);
            go.AddComponent<GraphicRaycaster>();
            return (RectTransform)go.transform;
        }
    }
}
