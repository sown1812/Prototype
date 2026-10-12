using Game.Data;
using Game.Logic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Điểm vào của scene Game: dựng camera, UI, GameLoop và nối các màn hình với nhau.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private UnitDatabase database;
        [SerializeField] private UiSkin skin;
        [Tooltip("0 = ngẫu nhiên mỗi ván")]
        [SerializeField] private int seed;
        [Tooltip("Thời gian pha chuẩn bị (giây). 0 = không giới hạn.")]
        [SerializeField] private float prepSeconds = 30f;

        private GameLoop _loop;
        private HudView _hud;
        private PrepController _prep;
        private BattleView _battle;
        private GameOverView _gameOver;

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

            var rng = new SeededRandom(seed != 0 ? seed : System.Environment.TickCount);
            _loop = new GameLoop(database.ToDefs(), rng, abilities);

            _battle = BattleView.Create(canvas, database, abilities, skin);
            _hud = HudView.Create(canvas, skin);
            _prep = PrepController.Create(canvas, _loop, database, abilities, _hud, skin, prepSeconds);
            _hud.transform.SetAsLastSibling();
            _gameOver = GameOverView.Create(canvas, skin);
            LanguageSelector.Create(canvas, skin);

            _prep.EndTurnRequested += OnEndTurn;
            _battle.Finished += OnBattleFinished;
            _gameOver.RestartRequested += StartGame;

            StartGame();
        }

        private void StartGame()
        {
            _loop.StartGame();
            _gameOver.Hide();
            _battle.Hide();
            _prep.Show();
        }

        private void OnEndTurn()
        {
            var result = _loop.EndTurn();
            if (result == null) return;
            _prep.Hide();
            _hud.Refresh(_loop.Player, -1);
            _battle.Play(result, _loop.LastOutcome, _loop.LastHpLoss);
        }

        private void OnBattleFinished()
        {
            _battle.Hide();
            if (_loop.NextRound())
            {
                _prep.Show();
            }
            else
            {
                _hud.Refresh(_loop.Player, -1);
                _gameOver.Show(_loop);
            }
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
