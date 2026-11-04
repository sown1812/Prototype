using System;
using System.Collections;
using System.Linq;
using Game.Data;
using Game.Logic.Tft;
using Game.View.Tft;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.View.Tests
{
    /// <summary>
    /// Camera theo pha (TftPrepController.FitCameraToHud): ở cả ba kích thước màn, pha chuẩn bị phải để bàn + hàng chờ
    /// lọt giữa thanh cửa hàng và HUD trên; pha giao tranh phóng to bàn nhưng không chui dưới HUD, không ra ngoài màn,
    /// không lấn cột nút điều khiển hay danh sách người chơi; zoom đứng yên khi không đổi pha (không trôi).
    /// Dựng giống game thật: canvas Screen Space – Camera, camera có render texture đúng cỡ màn.
    /// </summary>
    public sealed class TftCameraFitTests
    {
        private Func<Rect> _safeSource;
        private Func<Vector2> _safeScreen;
        private GameLanguage _language;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new EnterPlayMode();
            _safeSource = SafeArea.Source;
            _safeScreen = SafeArea.ScreenSize;
            _language = Localization.Language;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SafeArea.Source = _safeSource;
            SafeArea.ScreenSize = _safeScreen;
            ScreenLayout.Override = null;
            ScreenLayout.PortraitOverride = null;
            Localization.SetLanguage(_language, false);
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BoardFitsItsSpaceInPrepAndCombat()
        {
            foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(2400, 1080), new Vector2Int(1280, 720), new Vector2Int(2048, 1536), new Vector2Int(1600, 720) })
            {
                Localization.SetLanguage(GameLanguage.Vietnamese, false);
                ScreenLayout.PortraitOverride = false;
                ScreenLayout.Override = size.x <= 1600;
                bool notch = size.x == 2400;
                SafeArea.ScreenSize = notch ? (Func<Vector2>)(() => new Vector2(size.x, size.y)) : _safeScreen;
                SafeArea.Source = notch ? (Func<Rect>)(() => new Rect(120, 0, size.x - 120, size.y)) : _safeSource;

                var target = new RenderTexture(size.x, size.y, 24);
                var camera = new GameObject("FitCamera", typeof(Camera)).GetComponent<Camera>();
                camera.tag = "MainCamera";
                foreach (Camera other in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                    if (other != camera) { other.tag = "Untagged"; other.enabled = false; }
                camera.orthographic = true;
                camera.transform.position = new Vector3(0, 0, -10);
                camera.targetTexture = target;
                var canvasGo = new GameObject("FitCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 5;
                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scaler.matchWidthOrHeight = .5f;
                TftArt.Database = AssetDatabase.LoadAssetAtPath<TftDatabase>("Assets/_Game/Data/Tft/Resources/TftDatabase.asset");

                var rig = new GameObject("FitRig", typeof(HexLayout), typeof(TftBoardView), typeof(TftPrepController), typeof(CombatPlayer));
                var layout = rig.GetComponent<HexLayout>();
                var prep = rig.GetComponent<TftPrepController>();
                var board = rig.GetComponent<TftBoardView>();
                Transform safe = canvasGo.transform.Find("TftSafeArea");
                var hud = rig.AddComponent<TftMatchHud>();
                hud.Build(safe, () => { }, _ => { }, () => { }, () => { }, () => { }, () => { });
                var match = new TftMatch(new TftMatchSettings { BotCount = 7 }, 20261101);
                hud.Refresh(match, true, 0, -1, 0, 0, p => p.Hp);
                string where = size.x + "x" + size.y;

                // --- Chuẩn bị ---
                hud.SetMode(true, true, false);
                prep.Bind(match.PlayerById(0), match.ShopFor(0));
                prep.SetVisible(true);
                board.SetVisible(true);
                yield return Frames(4);
                float prepOrtho = camera.orthographicSize;
                Rect hudTop = ScreenRect(camera, Find(safe, "TopHud"));
                Rect shop = ScreenRect(camera, Find(safe, "ShopBar"));
                float benchBottom = camera.WorldToScreenPoint(layout.BenchToWorld(0) + Vector3.down * 0.5f).y;
                float prepBoardTop = camera.WorldToScreenPoint(layout.CellToWorld(new Cell(0, HexLayout.Rows - 1)) + Vector3.up * HexLayout.CellHeight * .5f).y;
                Assert.That(benchBottom, Is.GreaterThanOrEqualTo(shop.yMax - 2), "hàng chờ chui dưới thanh cửa hàng " + where);
                Assert.That(prepBoardTop, Is.LessThanOrEqualTo(hudTop.yMin + 1), "hàng trên cùng chui dưới HUD trên (chuẩn bị) " + where);
                yield return AssertSteady(camera, "chuẩn bị " + where);

                // --- Giao tranh: chờ hết đoạn chuyển mượt ---
                prep.SetVisible(false);
                board.SetVisible(true, false);
                hud.SetMode(true, false, false);
                yield return WaitReal(0.6f);
                float combatOrtho = camera.orthographicSize;
                Debug.Log($"[CAMFIT] {where} prep ortho {prepOrtho:F3} → combat {combatOrtho:F3} (×{prepOrtho / combatOrtho:F2})");
                Assert.That(combatOrtho, Is.LessThanOrEqualTo(prepOrtho + 1e-3f), "giao tranh không được nhỏ hơn chuẩn bị " + where);
                hudTop = ScreenRect(camera, Find(safe, "TopHud"));
                Rect players = ScreenRect(camera, Find(safe, "PlayerList"));
                Rect controls = ScreenRect(camera, Find(safe, "TftCombatControls"));
                Vector3 topLeft = camera.WorldToScreenPoint(layout.CellToWorld(new Cell(0, HexLayout.Rows - 1)) + new Vector3(-.5f, HexLayout.CellHeight * .5f));
                Vector3 bottomRight = camera.WorldToScreenPoint(layout.CellToWorld(new Cell(HexLayout.Columns - 1, 1)) + new Vector3(.5f, -HexLayout.CellHeight * .5f - HexLayout.RowSpacing));
                Assert.That(topLeft.y, Is.LessThanOrEqualTo(hudTop.yMin + 1), "hàng trên cùng chui dưới HUD trên (giao tranh) " + where);
                Assert.That(bottomRight.y, Is.GreaterThanOrEqualTo(-1), "hàng dưới cùng ra ngoài mép dưới " + where);
                Assert.That(topLeft.x, Is.GreaterThanOrEqualTo(controls.xMax - 1), "bàn lấn cột nút điều khiển " + where);
                Assert.That(bottomRight.x, Is.LessThanOrEqualTo(players.xMin + 1), "bàn lấn danh sách người chơi " + where);
                yield return AssertSteady(camera, "giao tranh " + where);

                // --- Về lại chuẩn bị: đúng zoom cũ, không trôi sau một vòng ---
                prep.SetVisible(true);
                board.SetVisible(true);
                hud.SetMode(true, true, false);
                yield return WaitReal(0.6f);
                Assert.That(camera.orthographicSize, Is.EqualTo(prepOrtho).Within(1e-3f), "zoom chuẩn bị đổi sau một vòng " + where);

                foreach (ChampionView view in Object.FindObjectsByType<ChampionView>(FindObjectsSortMode.None)) Object.DestroyImmediate(view.gameObject);
                Object.DestroyImmediate(rig);
                Object.DestroyImmediate(canvasGo);
                camera.targetTexture = null;
                Object.DestroyImmediate(camera.gameObject);
                target.Release(); Object.DestroyImmediate(target);
            }
        }

        private static IEnumerator AssertSteady(Camera camera, string where)
        {
            float ortho = camera.orthographicSize, y = camera.transform.position.y;
            yield return Frames(5);
            Assert.That(camera.orthographicSize, Is.EqualTo(ortho).Within(1e-4f), "zoom trôi khi không đổi pha – " + where);
            Assert.That(camera.transform.position.y, Is.EqualTo(y).Within(1e-4f), "camera trôi khi không đổi pha – " + where);
        }

        private static RectTransform Find(Transform root, string name) =>
            root.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == name);

        private static Rect ScreenRect(Camera camera, RectTransform rect)
        {
            Assert.That(rect, Is.Not.Null);
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(camera, corners[0]), b = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private static IEnumerator Frames(int count) { for (int i = 0; i < count; i++) yield return null; }

        private static IEnumerator WaitReal(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }
    }
}
