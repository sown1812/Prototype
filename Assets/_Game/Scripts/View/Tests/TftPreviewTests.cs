using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
            // Máy tính bảng 4:3 (desktop) và điện thoại 20:9 độ phân giải thấp (compact): hai tỉ lệ ngoài cùng.
            ("2048x1536", 2048, 1536),
            ("1600x720", 1600, 720),
        };

        private const int Seed = 20261101;

        private GameLanguage _language;
        private Func<Rect> _safeSource;
        private Func<Vector2> _safeScreen;
        private GameObject _canvasRoot;
        private GameObject _rig;
        private Camera _camera;
        private RenderTexture _target;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new EnterPlayMode();
            _language = Localization.Language;
            _safeSource = SafeArea.Source;
            _safeScreen = SafeArea.ScreenSize;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Teardown();
            SafeArea.Source = _safeSource;
            SafeArea.ScreenSize = _safeScreen;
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
            var ownRecords = new List<CombatRecord>();
            IReadOnlyList<CombatRecord> midCombats = AdvanceTo(mid, 8, ownRecords);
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
                // Màn 2400×1080 là màn điện thoại có tai thỏ: khoét 120 px mép trái (máy cầm ngang),
                // đúng thứ mục nghiệm thu C9.6 đòi. SafeArea đọc hai Func này lúc Create nên phải đặt trước Build().
                bool notch = size.Width == 2400;
                SafeArea.ScreenSize = notch ? (Func<Vector2>)(() => new Vector2(size.Width, size.Height)) : _safeScreen;
                SafeArea.Source = notch ? (Func<Rect>)(() => new Rect(120, 0, size.Width - 120, size.Height)) : _safeSource;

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
                    // Đóng bằng nút "Xong" như người chơi; bấm lại nút Cài đặt chỉ MỞ thêm lần nữa, nên bản cũ
                    // để bảng Cài đặt nằm sau ảnh Cẩm nang.
                    _canvasRoot.GetComponentsInChildren<Button>(true)
                        .FirstOrDefault(b => b.name == "Close" && b.GetComponentInParent<VerticalLayoutGroup>()?.name == "SettingsPanel")?.onClick.Invoke();
                }

                var guide = FindButton("Guide");
                if (guide != null)
                {
                    guide.onClick.Invoke();
                    yield return Capture(size.Name, tag + "-guide", size.Width, size.Height, written);
                    // Tab Tướng: lưới thẻ + ô tìm kiếm + chip lọc theo giá (UI_ROADMAP S3). Ảnh "-guide"
                    // chỉ chụp tab Cách chơi, vốn là danh sách dọc, nên không thấy phần lưới.
                    FindButton("Tab1")?.onClick.Invoke();
                    yield return Capture(size.Name, tag + "-guide-champions", size.Width, size.Height, written);
                    FindButton("Tab0")?.onClick.Invoke();
                    // Nút Cẩm nang chỉ MỞ, bấm lại không đóng – cùng cái bẫy đã ghi ở bảng Cài đặt.
                    // Không đóng thật thì Cẩm nang nằm sau mọi ảnh sau đó (thấy rõ ở ảnh Tạm dừng).
                    _canvasRoot.GetComponentsInChildren<Button>(true)
                        .FirstOrDefault(b => b.name == "Close" && b.GetComponentInParent<Mask>() == null
                            && b.transform.parent != null && b.transform.parent.name == "GuidePanel")?.onClick.Invoke();
                }
                // --- Khởi động (S0) và Tạm dừng (S11) ---
                var splash = _rig.AddComponent<TftSplashScreen>();
                splash.Build(SafeRoot());
                splash.SetProgress(0.62f);
                yield return Capture(size.Name, tag + "-splash", size.Width, size.Height, written);
                splash.Hide(); // Canvas order 200: còn hiện thì mọi ảnh sau đều chỉ thấy màn khởi động.

                var pause = _rig.AddComponent<TftPauseScreen>();
                pause.Build(SafeRoot(), () => { }, () => { }, () => { });
                pause.Show(true);
                yield return Capture(size.Name, tag + "-pause", size.Width, size.Height, written);
                pause.Show(false);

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

                // --- Đang kéo tướng: ô xanh/vàng/đỏ + thanh cửa hàng thành vùng bán ---
                yield return RenderPrep(size, tag + "-drag-champion", mid, 0, false, written, StageChampionDrag);

                // --- Đang kéo trang bị: bóng icon theo con trỏ + xem trước đồ ghép ---
                yield return RenderPrep(size, tag + "-drag-item", mid, 0, false, written, StageItemDrag);

                // --- Ba bong bóng thông tin: tướng, tộc/hệ, trang bị ---
                yield return RenderPrep(size, tag + "-bubble-champion", mid, 0, false, written, StageChampionBubble);
                yield return RenderPrep(size, tag + "-bubble-trait", mid, 0, false, written, StageTraitBubble);
                yield return RenderPrep(size, tag + "-bubble-item", mid, 0, false, written, StageItemBubble);

                // --- Băng-rôn: thắng PvP, thua PvP, PvE có đồ rơi ---
                CombatRecord won = ownRecords.FirstOrDefault(r => !r.IsPve && r.Result != null && r.Result.Winner == r.SideOf(0));
                CombatRecord lost = ownRecords.FirstOrDefault(r => !r.IsPve && r.Result != null && r.Result.Winner >= 0 && r.Result.Winner != r.SideOf(0));
                CombatRecord pve = ownRecords.FirstOrDefault(r => r.IsPve);
                if (won != null) yield return RenderBanner(size, tag + "-banner-win", mid, won, null, written);
                if (lost != null) yield return RenderBanner(size, tag + "-banner-lose", mid, lost, null, written);
                if (pve != null) yield return RenderBanner(size, tag + "-banner-pve", mid, pve, PveReward(), written);

                // --- Màn tổng kết ván (Bị loại thật / Top 4 / Chiến thắng) rồi bảng xếp hạng 8 người ---
                // Ván `mid` chưa kết thúc nhưng người chơi đã có đội hình: đặt hạng giả để chụp hàng icon đội hình.
                yield return RenderResult(size, tag + "-end-defeat", finished, written, false);
                int midPlace = mid.PlayerById(0).Placement;
                mid.PlayerById(0).Placement = 3;
                yield return RenderResult(size, tag + "-end-podium", mid, written, false);
                mid.PlayerById(0).Placement = 1;
                yield return RenderResult(size, tag + "-end-victory", mid, written, false);
                mid.PlayerById(0).Placement = midPlace;
                yield return RenderResult(size, tag + "-result", finished, written, true);
                yield return RenderToast(size, tag + "-toast", written);
            }

            Assert.That(written, Is.Not.Empty, "không chụp được ảnh nào");
            Debug.Log($"TftPreviewTests: {written.Count} ảnh trong {FolderRoot()}");
        }

        // ---------------- dựng trạng thái từ luật ----------------

        private static TftMatch BuildMatch() => new TftMatch(
            new TftMatchSettings { BotCount = 7, BotDifficulty = BotDifficulty.Normal, BrainForPlayer = BrainKind.Utility, BrainForBots = BrainKind.Utility },
            Seed) { RecordAllEvents = true };

        /// <summary>Chơi hộ người thật bằng cách mua những gì vừa ví, rồi sang vòng sau.</summary>
        private static IReadOnlyList<CombatRecord> AdvanceTo(TftMatch match, int round, List<CombatRecord> own = null)
        {
            IReadOnlyList<CombatRecord> combats = null;
            while (match.Phase != TftPhase.Ended && match.Round < round)
            {
                BuyWhatFits(match);
                combats = match.EndPrep();
                CombatRecord mine = combats?.FirstOrDefault(r => r.SideOf(0) >= 0);
                if (mine != null) own?.Add(mine);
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
            (string Name, int Width, int Height) size, string shot, TftMatch match, int playerId, bool spectating, List<string> written,
            Func<TftPrepController, TftPlayer, HexLayout, IEnumerator> stage = null)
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
            if (stage != null) yield return stage(prep, player, _rig.GetComponent<HexLayout>());
            yield return Capture(size.Name, shot, size.Width, size.Height, written);
            TftPrepController.PointerOverride = null;
            Teardown();
        }

        // ---------------- dựng các khoảnh khắc thao tác ----------------

        /// <summary>Màn hình của ô bàn cờ, để đặt con trỏ ảo đúng chỗ.</summary>
        private static Vector2 ScreenOf(HexLayout layout, Location location)
        {
            Vector3 world = location.Kind == LocationKind.Bench ? layout.BenchToWorld(location.Index) : layout.CellToWorld(location.Cell);
            return Camera.main.WorldToScreenPoint(world);
        }

        private static Location? FirstBoardChampion(TftPlayer player) =>
            player.Board.Count == 0 ? (Location?)null : Location.Board(player.Board.Keys.First());

        private static Location? FirstEmptyCell(TftPlayer player)
        {
            for (int row = 0; row < 4; row++)
            for (int col = 0; col < 7; col++)
            {
                var loc = Location.Board(new Cell(col, row));
                if (player.At(loc) == null) return loc;
            }
            return null;
        }

        private static IEnumerator StageChampionDrag(TftPrepController prep, TftPlayer player, HexLayout layout)
        {
            Location? from = FirstBoardChampion(player), to = FirstEmptyCell(player);
            if (from == null || to == null) yield break;
            TftPrepController.PointerOverride = () => ScreenOf(layout, to.Value);
            prep.BeginChampionDrag(from.Value);
            yield return null; yield return null; // Update phải chạy để tô ô và bật vùng bán
        }

        private static IEnumerator StageItemDrag(TftPrepController prep, TftPlayer player, HexLayout layout)
        {
            int slot = Array.FindIndex(player.ItemBench, item => item != null);
            Location? target = FirstBoardChampion(player);
            if (slot < 0 || target == null) yield break;
            TftPrepController.PointerOverride = () => ScreenOf(layout, target.Value);
            prep.BeginItemDrag(slot);
            yield return null; yield return null;
        }

        private static IEnumerator StageChampionBubble(TftPrepController prep, TftPlayer player, HexLayout layout)
        {
            Location? target = FirstBoardChampion(player);
            if (target != null) prep.Select(target.Value);
            yield return null;
        }

        private IEnumerator StageTraitBubble(TftPrepController prep, TftPlayer player, HexLayout layout)
        {
            Button row = _canvasRoot.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name.StartsWith("Trait_"));
            if (row != null) row.onClick.Invoke();
            yield return null;
        }

        private IEnumerator StageItemBubble(TftPrepController prep, TftPlayer player, HexLayout layout)
        {
            int slot = Array.FindIndex(player.ItemBench, item => item != null);
            Button cell = slot < 0 ? null : _canvasRoot.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Item_" + slot);
            if (cell != null) cell.onClick.Invoke();
            yield return null;
        }

        /// <summary>Băng-rôn cuối trận: tua hết nhật ký rồi chụp.</summary>
        private IEnumerator RenderBanner(
            (string Name, int Width, int Height) size, string shot, TftMatch match, CombatRecord record, string reward, List<string> written)
        {
            Build(size.Width, size.Height);
            var board = _rig.GetComponent<TftBoardView>();
            var combat = _rig.GetComponent<CombatPlayer>();
            var hud = _rig.AddComponent<TftMatchHud>();
            hud.Build(SafeRoot(), () => { }, _ => { }, () => { }, () => { }, () => { }, () => { });
            hud.SetMode(true, false, false);
            hud.Refresh(match, false, 0, record.SideOf(0) == 0 ? record.PlayerB : record.PlayerA, 0, 0, p => p.Hp);
            board.SetVisible(true, false); // giao tranh: ẩn hàng chờ
            int opponentId = record.SideOf(0) == 0 ? record.PlayerB : record.PlayerA;
            if (opponentId < 0) opponentId = record.GhostOf;
            combat.ConfigureHud(true, true, record.IsPve ? "" : TftMatchHud.DisplayName(Mathf.Max(0, opponentId)), reward);
            combat.Play(record.Result, record.SetupA, record.SetupB, record.SideOf(0) == 0, record.DamageToLoser);
            combat.Skip();
            yield return null; yield return null;
            yield return Capture(size.Name, shot, size.Width, size.Height, written);
            // S9: bảng Chi tiết trận mở từ nút trên băng-rôn (ván dựng sẵn chưa thắng PvP nào trước vòng 8 nên lấy
            // băng-rôn thua – luôn có).
            if (shot.EndsWith("-banner-lose"))
            {
                Button details = FindButton("Details");
                if (details != null)
                {
                    details.onClick.Invoke();
                    yield return Capture(size.Name, shot.Replace("-banner-lose", "-combat-details"), size.Width, size.Height, written);
                }
            }
            combat.Stop();
            Teardown();
        }

        /// <summary>Phần thưởng PvE lấy từ báo cáo vòng, viết như LocalTftSession.</summary>
        private static string PveReward() =>
            Localization.Get("item.sword") + " · 3 " + (Localization.Language == GameLanguage.Vietnamese ? "vàng" : "gold");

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
            board.SetVisible(true, false); // giao tranh: ẩn hàng chờ
            combat.SetSpeed(1f);
            // record.OpponentName là tên thô bên Logic (tiếng Anh). Màn thật đi qua TftMatchHud.DisplayName,
            // nếu không bản tiếng Việt sẽ hiện "vs Dwarf" trong khi danh sách bên phải ghi "Người Lùn".
            int opponentId = record.SideOf(0) == 0 ? record.PlayerB : record.PlayerA;
            if (opponentId < 0) opponentId = record.GhostOf;
            combat.ConfigureHud(true, true, TftMatchHud.DisplayName(Mathf.Max(0, opponentId)));
            combat.Play(record.Result, record.SetupA, record.SetupB, record.SideOf(0) == 0, record.DamageToLoser);
            // Để trận chạy tới lúc đã có đánh nhau rồi mới chụp.
            yield return WaitReal(2.2f);
            if (DumpOverlays) DumpSceneOverlays(shot);
            yield return Capture(size.Name, shot, size.Width, size.Height, written);
            combat.Stop();
            Teardown();
        }

        private IEnumerator RenderResult(
            (string Name, int Width, int Height) size, string shot, TftMatch match, List<string> written, bool standings)
        {
            Build(size.Width, size.Height);
            var hud = _rig.AddComponent<TftMatchHud>();
            hud.Build(SafeRoot(), () => { }, _ => { }, () => { }, () => { }, () => { }, () => { });
            hud.SetMode(true, false, true);
            hud.ShowResult(match, false); // không hoạt ảnh: ảnh nghiệm thu cần khung hình đầy đủ
            if (standings) hud.ShowStandings();
            yield return Capture(size.Name, shot, size.Width, size.Height, written);
            Teardown();
        }

        /// <summary>Thông báo nổi đầu giai đoạn (TftToast) trên HUD trận.</summary>
        private IEnumerator RenderToast((string Name, int Width, int Height) size, string shot, List<string> written)
        {
            Build(size.Width, size.Height);
            var hud = _rig.AddComponent<TftMatchHud>();
            hud.Build(SafeRoot(), () => { }, _ => { }, () => { }, () => { }, () => { }, () => { });
            hud.SetMode(true, true, false);
            bool vi = Localization.Language == GameLanguage.Vietnamese;
            hud.Announce(vi ? "GIAI ĐOẠN 3" : "STAGE 3", vi ? "Vòng 3-1 · Đấu người chơi" : "Round 3-1 · Versus players", TftToast.Tone.Info, "icon_pvp", false);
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
            // Scene test của Unity có sẵn một "Main Camera" 640×480. Còn nó thì Camera.main trỏ vào đó:
            // TftPrepController.FitCameraToHud dời nhầm camera và mọi ảnh nghiệm thu trước đây chụp bàn cờ
            // ở vị trí chưa canh HUD (hàng chờ nằm sau thanh cửa hàng) – game thật không bị.
            foreach (Camera other in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (other != _camera) { other.tag = "Untagged"; other.enabled = false; }
            // Gắn render texture đúng cỡ ngay từ đầu (không chỉ lúc chụp): Canvas và FitCameraToHud tính
            // theo pixelRect của camera, nên giữa hai lần chụp chúng phải thấy đúng khung sắp chụp.
            _target = new RenderTexture(width, height, 24);
            _camera.targetTexture = _target;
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

            // Phải nạp database TRƯỚC khi rig tồn tại: Awake của TftPrepController chạy ngay trong
            // new GameObject(...), và [SerializeField] database là null khi component sinh ra bằng
            // AddComponent. Thiếu dòng này thì TftArt.Ui/Real đều trả null và ảnh chụp ra toàn hình tạm
            // (ô vuông hai chữ cái, panel màu phẳng) – đúng thứ từng bị tưởng là "chưa có art".
            TftArt.Database = AssetDatabase.LoadAssetAtPath<TftDatabase>("Assets/_Game/Data/Tft/Resources/TftDatabase.asset");
            Assert.IsNotNull(TftArt.Database, "Không nạp được TftDatabase – ảnh nghiệm thu sẽ không có art.");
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
            if (_camera != null) { _camera.targetTexture = null; Object.DestroyImmediate(_camera.gameObject); }
            if (_target != null) { _target.Release(); Object.DestroyImmediate(_target); }
            _target = null;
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

        /// <summary>Bật tay khi cần truy một phần tử lạ trong ảnh nghiệm thu.</summary>
        private const bool DumpOverlays = false;

        /// <summary>
        /// Liệt kê mọi chữ và mọi đường đang hiện lúc chụp, kèm đường dẫn đối tượng và toạ độ.
        /// Đã dùng để tìm ra nhãn "Cung Thủ Hoàng Gia" là một `Float …` của FloatText (không phải
        /// SelectionBubble / thẻ cửa hàng / _opponent như ba lần đoán trước), và để xác nhận mọi
        /// đường lớp phủ AI đều đã ngắn ≤ 1.05. Giữ lại vì đoán bằng mắt trên ảnh rất dễ sai.
        /// </summary>
        private static void DumpSceneOverlays(string tag)
        {
            foreach (Text text in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
                if (text.isActiveAndEnabled && !string.IsNullOrWhiteSpace(text.text))
                    Debug.Log($"[DUMP {tag}] UIText '{text.text}' @ {NodePath(text.transform)} world={text.transform.position}");

            foreach (TextMesh mesh in Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
                if (mesh.gameObject.activeInHierarchy && !string.IsNullOrWhiteSpace(mesh.text))
                    Debug.Log($"[DUMP {tag}] TextMesh '{mesh.text}' @ {NodePath(mesh.transform)} world={mesh.transform.position}");

            foreach (LineRenderer line in Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None))
                if (line.enabled && line.gameObject.activeInHierarchy && line.positionCount >= 2)
                    Debug.Log($"[DUMP {tag}] Line @ {NodePath(line.transform)} p0={line.GetPosition(0)} p1={line.GetPosition(1)} " +
                              $"len={(line.GetPosition(1) - line.GetPosition(0)).magnitude:F2}");
        }

        private static string NodePath(Transform node)
        {
            var path = new System.Text.StringBuilder(node.name);
            for (Transform parent = node.parent; parent != null; parent = parent.parent) path.Insert(0, parent.name + "/");
            return path.ToString();
        }

        private static IEnumerator WaitReal(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        private IEnumerator Capture(string sizeName, string shot, int width, int height, List<string> written)
        {
            RenderTexture target = _target;
            RenderTexture previous = RenderTexture.active;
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
            }
        }
    }
}
