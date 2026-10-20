using System.Collections;
using System.Linq;
using Game.Data;
using Game.Net;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.View.Tests
{
    /// <summary>
    /// Ảnh duyệt giao diện: chơi một ván thật với bot (LocalMatchSession) và chụp menu, chuẩn bị, giữa trận, kết quả
    /// vào <c>.utmp/screens/</c>. Explicit – chỉ chạy khi gọi tên: <c>-testFilter VisualPreviewTests</c>.
    /// </summary>
    [Explicit]
    public sealed class VisualPreviewTests
    {
        private GameObject _root;
        private bool _tutorialDone;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new EnterPlayMode();
            _tutorialDone = TutorialView.Completed;
            TutorialView.Completed = true;
            Localization.SetLanguage(GameLanguage.Vietnamese, false);
            _root = new GameObject("Preview", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = _root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1;
            ScreenLayout.Override = null;
            ScreenLayout.PortraitOverride = null;
            TutorialView.Completed = _tutorialDone;
            Object.DestroyImmediate(_root);
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator RenderScreens()
        {
            var db = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
            var balance = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Game/Data/Balance/balance.json").text;
            LocalMatchSession session = null;
            var view = OnlineGameController.Create((RectTransform)_root.transform, db, skin, botFactory: () => session = LocalMatchSession.Create(db, 7, balance));
            LanguageSelector.Create((RectTransform)_root.transform, skin);
            view.Menu.NameInput.text = "Sơn";
            yield return Capture("menu");
            Button(view.Menu, "PlayBots").onClick.Invoke();
            yield return null;

            for (int round = 1; round <= 4; round++)
            {
                while (!view.Prep.gameObject.activeSelf) yield return null;
                Time.timeScale = 1;
                if (round == 1) yield return Capture("prep-empty");
                BuyWhatFits(session.Shop);
                view.Prep.Refresh();
                if (round == 4)
                {
                    Button(view.Prep, "Shop0").onClick.Invoke();
                    yield return Capture("prep");
                    Button(view.Prep, "Shop0").onClick.Invoke();
                }
                Button(view.Prep, "Ready").onClick.Invoke();
                while (!view.Battle.gameObject.activeSelf) yield return null;
                if (round == 4)
                {
                    yield return WaitReal(1.8f);
                    yield return Capture("battle");
                    break;
                }
                Time.timeScale = 8;
                while (!view.Prep.gameObject.activeSelf) yield return null;
            }
            Time.timeScale = 1;

            // Kết quả dựng từ dữ liệu mẫu – chơi hết ván với bot mất vài phút thời gian thật.
            view.Battle.Hide();
            view.Prep.Hide();
            foreach (int placement in new[] { 1, 3 })
            {
                var standings = new[]
                {
                    new PlayerSummaryDto { id = "local", name = "Sơn", hp = placement == 1 ? 4 : 0, wins = placement == 1 ? 9 : 4, placement = placement, eliminated = placement != 1 },
                    new PlayerSummaryDto { id = "bot_0", name = "Bot Tý", hp = placement == 1 ? 0 : 3, wins = 6, placement = placement == 1 ? 2 : 1, eliminated = placement == 1, isBot = true },
                    new PlayerSummaryDto { id = "bot_1", name = "Bot Sửu", hp = 0, wins = 5, placement = placement == 1 ? 3 : 2, eliminated = true, isBot = true },
                    new PlayerSummaryDto { id = "bot_2", name = "Bot Dần", hp = 0, wins = 2, placement = 4, eliminated = true, isBot = true },
                }.OrderBy(p => p.placement).ToArray();
                view.Result.Show(new ResultDto { placement = placement, standings = standings }, "local", true);
                yield return WaitReal(0.6f);
                yield return Capture("result-" + placement);
            }
            Localization.SetLanguage(GameLanguage.English, false);
            yield return Capture("result-3-English");
        }

        /// <summary>Bố cục điện thoại: canvas ~1820×840 (tỉ lệ 19.5:9) – menu, chuẩn bị, giữa trận.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator RenderCompactScreens()
        {
            ScreenLayout.Override = true;
            var db = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
            var balance = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Game/Data/Balance/balance.json").text;
            LocalMatchSession session = null;
            var view = OnlineGameController.Create((RectTransform)_root.transform, db, skin, botFactory: () => session = LocalMatchSession.Create(db, 7, balance));
            LanguageSelector.Create((RectTransform)_root.transform, skin);
            view.Menu.NameInput.text = "Sơn";
            yield return Capture("phone-menu", 1820, 840);
            Button(view.Menu, "PlayBots").onClick.Invoke();
            for (int round = 1; round <= 3; round++)
            {
                while (!view.Prep.gameObject.activeSelf) yield return null;
                Time.timeScale = 1;
                BuyWhatFits(session.Shop);
                view.Prep.Refresh();
                if (round == 3) yield return Capture("phone-prep", 1820, 840);
                Button(view.Prep, "Ready").onClick.Invoke();
                while (!view.Battle.gameObject.activeSelf) yield return null;
                if (round == 3)
                {
                    yield return WaitReal(1.8f);
                    yield return Capture("phone-battle", 1820, 840);
                    break;
                }
                Time.timeScale = 8;
                while (!view.Prep.gameObject.activeSelf) yield return null;
            }
        }

        /// <summary>Bố cục dọc: canvas 900×1950 (iPhone 19.5:9) – menu, chuẩn bị, giữa trận.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator RenderPortraitScreens()
        {
            ScreenLayout.Override = true;
            ScreenLayout.PortraitOverride = true;
            var db = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
            var balance = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Game/Data/Balance/balance.json").text;
            LocalMatchSession session = null;
            var view = OnlineGameController.Create((RectTransform)_root.transform, db, skin, botFactory: () => session = LocalMatchSession.Create(db, 7, balance));
            LanguageSelector.Create((RectTransform)_root.transform, skin);
            AudioSettingsView.Create((RectTransform)_root.transform, skin);
            view.Menu.NameInput.text = "Sơn";
            yield return Capture("portrait-menu", 900, 1950);
            Button(view.Menu, "PlayBots").onClick.Invoke();
            for (int round = 1; round <= 3; round++)
            {
                while (!view.Prep.gameObject.activeSelf) yield return null;
                Time.timeScale = 1;
                BuyWhatFits(session.Shop);
                view.Prep.Refresh();
                if (round == 3)
                {
                    yield return Capture("portrait-prep", 900, 1950);
                    yield return Capture("portrait-prep-16x9", 900, 1600);
                    Button(view.Prep, "Shop0").onClick.Invoke();
                    yield return Capture("portrait-prep-selected", 900, 1950);
                    Button(view.Prep, "Shop0").onClick.Invoke();
                }
                Button(view.Prep, "Ready").onClick.Invoke();
                while (!view.Battle.gameObject.activeSelf) yield return null;
                if (round == 3)
                {
                    yield return WaitReal(1.8f);
                    yield return Capture("portrait-battle", 900, 1950);
                    break;
                }
                Time.timeScale = 8;
                while (!view.Prep.gameObject.activeSelf) yield return null;
            }
            Time.timeScale = 1;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator RenderTutorialPortrait() => RenderTutorial(true, 900, 1950);

        [UnityTest, Timeout(600000)]
        public IEnumerator RenderTutorialLandscape() => RenderTutorial(false, 1820, 840);

        /// <summary>Hướng dẫn tương tác: chụp từng bước của vòng 1 và trận đầu.</summary>
        private IEnumerator RenderTutorial(bool portrait, int width, int height)
        {
            ScreenLayout.Override = true;
            ScreenLayout.PortraitOverride = portrait;
            TutorialView.Completed = false;
            string prefix = portrait ? "tutorial-portrait-" : "tutorial-phone-";
            var db = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
            var balance = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Game/Data/Balance/balance.json").text;
            var view = OnlineGameController.Create((RectTransform)_root.transform, db, skin, botFactory: () => LocalMatchSession.Create(db, 7, balance));
            LanguageSelector.Create((RectTransform)_root.transform, skin);
            AudioSettingsView.Create((RectTransform)_root.transform, skin);
            Button(view.Menu, "PlayBots").onClick.Invoke();
            while (!view.Prep.gameObject.activeSelf) yield return null;
            var next = Button(view.Tutorial, "TutorialNext");
            yield return Capture(prefix + "1-welcome", width, height);
            next.onClick.Invoke();
            yield return Capture(prefix + "2-gold", width, height);
            next.onClick.Invoke();
            yield return Capture(prefix + "3-pick", width, height);
            Button(view.Prep, "Shop0").onClick.Invoke();
            yield return null;
            yield return Capture(prefix + "4-place", width, height);
            Button(view.Prep, "Board0").onClick.Invoke();
            yield return null;
            yield return Capture(prefix + "5-stats", width, height);
            next.onClick.Invoke();
            yield return Capture(prefix + "6-more", width, height);
            next.onClick.Invoke();
            yield return Capture(prefix + "7-ready", width, height);
            Assert.That(view.Tutorial.Running, Is.True);
            Button(view.Prep, "Ready").onClick.Invoke();
            while (!view.Battle.gameObject.activeSelf) yield return null;
            yield return WaitReal(0.6f);
            yield return Capture(prefix + "8-battle", width, height);
        }

        /// <summary>Mua quân shop vào ô trống hoặc gộp được, tới khi hết vàng.</summary>
        private static void BuyWhatFits(Game.Logic.IShopActions shop)
        {
            for (int s = 0; s < shop.State.Shop.Length; s++)
                for (int b = 0; b < shop.State.Board.Length; b++)
                    if (shop.CheckBuy(s, b) == Game.Logic.ShopResult.Ok) { shop.Buy(s, b); break; }
        }

        /// <summary>EditMode test bỏ qua WaitForSeconds (chỉ chờ 1 frame) – chờ theo đồng hồ thật.</summary>
        /// <summary>
        /// Dải chuyển động: mỗi hàng 7 con cùng loại, con sau bắt đầu trễ hơn một nhịp nên một khung hình cho thấy
        /// cả đường cong – hàng 1 trúng đòn/tiếp đất (bẹt trước), hàng 2 lao lên (vươn trước), hàng 3 thở + đang chọn.
        /// </summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator RenderMotionStrip()
        {
            var db = AssetDatabase.LoadAssetAtPath<UnitDatabase>("Assets/_Game/Data/UnitDatabase.asset");
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>("Assets/_Game/Data/UiSkin.asset");
            var bg = Ui.Background("Bg", _root.transform, skin.battleBackground, Color.gray);
            var rows = new[] { "duck", "ant", "otter" };
            var views = new UnitView[3, 7];
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 7; c++)
                {
                    var data = db.Find(rows[r]);
                    var v = UnitView.Create(_root.transform, skin);
                    v.Set(data.ToDef(), data.attack, data.health, data);
                    v.Rect.Place(0.5f, 0.5f, new Vector2(-780 + c * 260, 300 - r * 320), new Vector2(UnitView.Size, UnitView.Size));
                    views[r, c] = v;
                }
            yield return null;
            views[2, 6].SetSelected(true);
            for (int c = 0; c < 7; c++)
            {
                views[0, 6 - c].Squash(0.28f, 0.32f);
                views[1, 6 - c].Squash(-0.2f, 0.26f);
                yield return WaitReal(0.035f);
            }
            yield return Capture("motion-strip");
        }

        private static IEnumerator WaitReal(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static Button Button(Component root, string name) => root.GetComponentsInChildren<Button>(true).First(b => b.name == name);

        private IEnumerator Capture(string name) => Capture(name, 1920, 1080);

        private IEnumerator Capture(string name, int width, int height)
        {
            var canvas = _root.GetComponent<Canvas>(); var scaler = _root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 1; canvas.scaleFactor = 1;
            var cameraRoot = new GameObject("Capture", typeof(Camera));
            var camera = cameraRoot.GetComponent<Camera>(); camera.orthographic = true; camera.transform.position = new Vector3(0, 0, -10);
            var target = new RenderTexture(width, height, 24); var previous = RenderTexture.active;
            camera.targetTexture = target; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5;
            try
            {
                foreach (var t in _root.GetComponentsInChildren<Text>()) t.SetAllDirty();
                yield return null; Canvas.ForceUpdateCanvases(); yield return null; Canvas.ForceUpdateCanvases(); camera.Render();
                RenderTexture.active = target;
                var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply();
                var folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../.utmp/screens"));
                System.IO.Directory.CreateDirectory(folder);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
            }
            finally
            {
                RenderTexture.active = previous; canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; camera.targetTexture = null; target.Release();
                Object.DestroyImmediate(target); Object.DestroyImmediate(cameraRoot);
            }
        }
    }
}
