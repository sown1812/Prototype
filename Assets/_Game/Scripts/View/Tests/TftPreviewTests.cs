using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Logic.Tft;
using Game.View.Tft;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.View.Tests
{
    /// <summary>
    /// C9.6 – ảnh nghiệm thu màn TFT. Mọi trạng thái dựng từ <see cref="TftMatch"/> với seed cố định
    /// (không dùng dữ liệu giả), chụp ở 1920×1080, 2400×1080 và 1280×720 cho cả tiếng Việt và English.
    /// Ảnh ghi vào <c>.utmp/tft-screens/&lt;kích thước&gt;/&lt;ngôn ngữ&gt;-&lt;trạng thái&gt;.png</c>.
    /// Explicit – chạy bằng <c>-testFilter Game.View.Tests.TftPreviewTests</c>.
    /// </summary>
    [Explicit]
    public sealed class TftPreviewTests
    {
        private static readonly (string Name, int Width, int Height)[] Sizes =
        {
            ("1920x1080", 1920, 1080),
            ("2400x1080", 2400, 1080),
            ("1280x720", 1280, 720),
        };

        private const int Seed = 20261101;

        private GameLanguage _language;
        private GameObject _canvasRoot;
        private GameObject _rig;
        private Camera _camera;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new EnterPlayMode();
            _language = Localization.Language;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Teardown();
            ScreenLayout.Override = null;
            ScreenLayout.PortraitOverride = null;
            Localization.SetLanguage(_language, false);
            Time.timeScale = 1;
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator RenderTftScreens()
        {
            // Luật chạy trước, không cần hiển thị: một ván dở (để chụp prep/giao tranh) và một ván đã xong (màn kết quả).
            TftMatch mid = BuildMatch();
            IReadOnlyList<CombatRecord> midCombats = AdvanceTo(mid, 8);
            TftMatch finished = BuildMatch();
            PlayToEnd(finished);

            var written = new List<string>();
            foreach (var size in Sizes)
            foreach (GameLanguage language in new[] { GameLanguage.Vietnamese, GameLanguage.English })
            {
                string tag = language == GameLanguage.Vietnamese ? "vi" : "en";
                Localization.SetLanguage(language, false);
                ScreenLayout.PortraitOverride = false;
                ScreenLayout.Override = size.Width <= 1600;

                // --- Menu, Cài đặt, Cẩm nang ---
                Build(size.Width, size.Height);
                var menu = _rig.AddComponent<TftMenuScreen>();
                menu.Build(SafeRoot(), () => { });
                menu.SetContinueAvailable(true);
                yield return Capture(size.Name, tag + "-menu", size.Width, size.Height, written);

                var settings = FindButton("Settings");
                if (settings != null)
                {
                    settings.onClick.Invoke();
                    yield return Capture(size.Name, tag + "-settings", size.Width, size.Height, written);
                    settings.onClick.Invoke();
                }

                var guide = FindButton("Guide");
                if (guide != null)
                {
                    guide.onClick.Invoke();
                    yield return Capture(size.Name, tag + "-guide", size.Width, size.Height, written);
                    guide.onClick.Invoke();
                }
                menu.SetVisible(false);
                Teardown();

                // --- Chuẩn bị: vòng đầu (bàn trống) và giữa ván (có tướng, đồ, tộc/hệ) ---
                TftMatch fresh = BuildMatch();
                yield return RenderPrep(size, tag + "-prep-round1", fresh, 0, false, written);
                yield return RenderPrep(size, tag + "-prep-mid", mid, 0, false, written);

                // --- Xem bàn người khác ---
                int other = mid.Players.First(p => p.Id != 0).Id;
                yield return RenderPrep(size, tag + "-spectate", mid, other, true, written);

                // --- Giao tranh giữa trận ---
                CombatRecord record = midCombats?.FirstOrDefault(r => r.SideOf(0) >= 0);
                if (record != null) yield return RenderCombat(size, tag + "-combat", mid, record, written);

                // --- Màn kết quả hạng 1–8 ---
                yield return RenderResult(size, tag + "-result", finished, written);
            }

            Assert.That(written, Is.Not.Empty, "không chụp được ảnh nào");
            Debug.Log($"TftPreviewTests: {written.Count} ảnh trong {FolderRoot()}");
        }

        // ---------------- dựng trạng thái từ luật ----------------

        private static TftMatch BuildMatch() => new TftMatch(
            new TftMatchSettings { BotCount = 7, BotDifficulty = BotDifficulty.Normal, BrainForPlayer = BrainKind.Utility, BrainForBots = BrainKind.Utility },
            Seed) { RecordAllEvents = true };

        /// <summary>Chơi hộ người thật bằng cách mua những gì vừa ví, rồi sang vòng sau.</summary>
        private static IReadOnlyList<CombatRecord> AdvanceTo(TftMatch match, int round)
        {
            IReadOnlyList<CombatRecord> combats = null;
            while (match.Phase != TftPhase.Ended && match.Round < round)
            {
                BuyWhatFits(match);
                combats = match.EndPrep();
                if (match.Round >= round) break;
                match.FinishRound();
            }
            return combats;
        }

        private static void PlayToEnd(TftMatch match)
        {
            for (int guard = 0; guard < 200 && match.Phase != TftPhase.Ended; guard++)
            {
                BuyWhatFits(match);
                match.EndPrep();
                match.FinishRound();
            }
        }

        private static void BuyWhatFits(TftMatch match)
        {
            TftShop shop = match.ShopFor(0);
            if (shop == null) return;
            shop.BuyXp();
            for (int slot = 0; slot < TftRules.ShopSize; slot++) shop.Buy(slot);
        }

        // ---------------- chụp từng màn ----------------

        private IEnumerator RenderPrep(
            (string Name, int Width, int Height) size, string shot, TftMatch match, int playerId, bool spectating, List<string> written)
        {
            Build(size.Width, size.Height);
            TftPlayer player = match.PlayerById(playerId);
            var prep = _rig.GetComponent<TftPrepController>();
            var board = _rig.GetComponent<TftBoardView>();
            var hud = _rig.AddComponent<TftMatchHud>();
            hud.Build(SafeRoot(), () => { }, _ => { }, () => { }, () => { }, () => { }, () => { });
            hud.SetMode(true, true, false);
            hud.Refresh(match, true, playerId, -1, 0, 0, p => p.Hp);
            board.SetVisible(true);
            prep.Bind(player, match.ShopFor(playerId), spectating);
            prep.SetSpectating(spectating);
            prep.SetVisible(true);
            yield return Capture(size.Name, shot, size.Width, size.Height, written);
            Teardown();
        }

        private IEnumerator RenderCombat(
            (string Name, int Width, int Height) size, string shot, TftMatch match, CombatRecord record, List<string> written)
        {
            Build(size.Width, size.Height);
            var board = _rig.GetComponent<TftBoardView>();
            var combat = _rig.GetComponent<CombatPlayer>();
            var hud = _rig.AddComponent<TftMatchHud>();
            hud.Build(SafeRoot(), () => { }, _ => { }, () => { }, () => { }, () => { }, () => { });
            hud.SetMode(true, false, false);
            hud.Refresh(match, false, 0, record.SideOf(0) == 0 ? record.PlayerB : record.PlayerA, 0, 0, p => p.Hp);
            board.SetVisible(true);
            combat.SetSpeed(1f);
            combat.ConfigureHud(true, true, record.OpponentName);
            combat.Play(record.Result, record.SetupA, record.SetupB, record.SideOf(0) == 0, record.DamageToLoser);
            // Để trận chạy tới lúc đã có đánh nhau rồi mới chụp.
            yield return WaitReal(2.2f);
            yield return Capture(size.Name, shot, size.Width, size.Height, written);
            combat.Stop();
            Teardown();
        }

        private IEnumerator RenderResult(
            (string Name, int Width, int Height) size, string shot, TftMatch match, List<string> written)
        {
            Build(size.Width, size.Height);
            var hud = _rig.AddComponent<TftMatchHud>();
            hud.Build(SafeRoot(), () => { }, _ => { }, () => { }, () => { }, () => { }, () => { });
            hud.SetMode(true, false, true);
            hud.ShowResult(match);
            yield return Capture(size.Name, shot, size.Width, size.Height, written);
            Teardown();
        }

        // ---------------- hạ tầng ----------------

        /// <summary>Canvas + camera + rig giống scene Tft.unity, cỡ đúng khung sắp chụp.</summary>
        private void Build(int width, int height)
        {
            Teardown();
            var cameraRoot = new GameObject("TftPreviewCamera", typeof(Camera));
            cameraRoot.tag = "MainCamera";
            _camera = cameraRoot.GetComponent<Camera>();
            _camera.orthographic = true;
            _camera.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.transform.position = new Vector3(0, 0, -10);
            float aspect = width / (float)height;
            _camera.orthographicSize = Mathf.Max(TftCameraFit.DesignHeight * 0.5f, TftCameraFit.DesignWidth * 0.5f / aspect);

            _canvasRoot = new GameObject("TftPreviewCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = _canvasRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 5;
            var scaler = _canvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _rig = new GameObject("TftPreviewRig", typeof(HexLayout), typeof(TftBoardView), typeof(TftPrepController), typeof(CombatPlayer));
            // TftPrepController.Awake dựng và bật HUD chuẩn bị ngay; ngoài pha chuẩn bị phải tắt đi,
            // đúng như LocalTftSession làm – nếu không thì thanh cửa hàng lọt vào ảnh giao tranh/kết quả.
            _rig.GetComponent<TftPrepController>().SetVisible(false);
            _rig.GetComponent<TftBoardView>().SetVisible(false);
        }

        private void Teardown()
        {
            // TftPrepController tạo ChampionView ở gốc scene (không làm con của rig) nên huỷ rig không đủ:
            // còn sót lại thì tướng của màn trước sẽ nằm đè lên ảnh màn sau.
            foreach (ChampionView view in Object.FindObjectsByType<ChampionView>(FindObjectsSortMode.None))
                if (view != null) Object.DestroyImmediate(view.gameObject);
            if (_rig != null) Object.DestroyImmediate(_rig);
            if (_canvasRoot != null) Object.DestroyImmediate(_canvasRoot);
            if (_camera != null) Object.DestroyImmediate(_camera.gameObject);
            _rig = null;
            _canvasRoot = null;
            _camera = null;
        }

        /// <summary>TftSafeArea do các màn tự tạo trong Awake; lấy lại để gắn thêm HUD/menu.</summary>
        private Transform SafeRoot()
        {
            Transform safe = _canvasRoot.transform.Find("TftSafeArea");
            if (safe == null)
            {
                var area = SafeArea.Create(_canvasRoot.transform);
                area.name = "TftSafeArea";
                safe = area;
            }
            return safe;
        }

        private Button FindButton(string name) =>
            _canvasRoot.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == name);

        private static string FolderRoot() =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "../.utmp/tft-screens"));

        private static IEnumerator WaitReal(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        private IEnumerator Capture(string sizeName, string shot, int width, int height, List<string> written)
        {
            var target = new RenderTexture(width, height, 24);
            RenderTexture previous = RenderTexture.active;
            _camera.targetTexture = target;
            try
            {
                foreach (Text text in _canvasRoot.GetComponentsInChildren<Text>(true)) text.SetAllDirty();
                yield return null;
                Canvas.ForceUpdateCanvases();
                yield return null;
                Canvas.ForceUpdateCanvases();
                _camera.Render();

                RenderTexture.active = target;
                var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                string folder = Path.Combine(FolderRoot(), sizeName);
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, shot + ".png");
                File.WriteAllBytes(path, texture.EncodeToPNG());
                written.Add(path);
                Object.DestroyImmediate(texture);
            }
            finally
            {
                RenderTexture.active = previous;
                _camera.targetTexture = null;
                target.Release();
                Object.DestroyImmediate(target);
            }
        }
    }
}
