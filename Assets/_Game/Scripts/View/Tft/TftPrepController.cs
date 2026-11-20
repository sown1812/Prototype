using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Logic.Tft;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>C2 preparation screen. All mutations are delegated to TftShop.</summary>
    [RequireComponent(typeof(HexLayout))]
    public sealed class TftPrepController : MonoBehaviour
    {
        public event Action<TftSavedCommand> CommandSucceeded;
        [SerializeField] private TftDatabase database;
        private readonly Dictionary<int, ChampionView> _views = new Dictionary<int, ChampionView>();
        private readonly Dictionary<SpriteRenderer, Color> _tileColors = new Dictionary<SpriteRenderer, Color>();
        private HexLayout _layout;
        private TftPlayer _player;
        private TftShop _shop;
        private RectTransform _hud;
        private RectTransform _shopBar;
        private Image _shopPanel;
        private RectTransform _traitPanel;
        private RectTransform _itemBench;
        private Text _gold;
        private Text _level, _xpText;
        private Text _interest;
        private Text _odds;
        private Image _xpFill;
        private Text _boardLimit;
        private Text _toast;
        private RectTransform _sellZone;
        private Image _sellZoneImage;
        private Text _sellZoneLabel;
        private Text _dragHint;
        private Button _lockButton;
        private Button _rerollButton;
        private Button _xpButton;
        private Image _itemGhost;
        private Text _combinePreview;
        private string _highlightTrait;
        private SelectionBubble _bubble;
        private RectTransform _bubbleAnchor;
        private Location? _dragFrom;
        private Location? _pressedLocation;
        private Vector2 _pressScreen;
        private float _pressStarted;
        private bool _draggingChampion;
        private float _toastUntil;
        private ChampionView _selected;
        private Location? _hoverLocation;
        private float _hoverSince;
        private SpriteRenderer _cursor;
        private int _dragItemSlot = -1;
        private bool _readOnly;
        private bool _economyIcon;

        private void Awake()
        {
            _layout = GetComponent<HexLayout>();
            // Giá trị [SerializeField] chỉ đến từ scene/prefab; harness dựng rig bằng AddComponent nên
            // database là null ở đó. Thứ tự: giá trị serialize > thứ ai đã nạp sẵn vào TftArt > Resources.
            // Trước đây đường lui Resources là code chết (asset không nằm trong thư mục Resources nào) và
            // trả null không tiếng động, khiến 48 ảnh nghiệm thu được chụp khi không hề có art.
            if (database == null) database = TftArt.Database;
            if (database == null) database = Resources.Load<TftDatabase>("TftDatabase");
            if (database != null) TftArt.Database = database;
            else Debug.LogWarning("TftPrepController: không nạp được TftDatabase – toàn bộ tướng và UI sẽ rơi về hình tạm.");
            PixelUi.ApplySkin();
            EnsureEventSystem();
            CreateDemoShop();
            BuildUi();
            Refresh();
            Localization.Changed += Refresh;
        }

        private void OnDestroy() => Localization.Changed -= Refresh;

        /// <summary>
        /// Vị trí con trỏ dùng cho kéo-thả. Mặc định đọc chuột/chạm; harness dựng ảnh nghiệm thu đặt trực tiếp
        /// để tái hiện đúng một khoảnh khắc kéo (cùng lối tiêm với <see cref="SafeArea.Source"/>).
        /// </summary>
        public static Func<Vector2> PointerOverride;

        private void Update()
        {
            UpdateToast();
            HandleHotkeys();
            var pointer = Pointer.current;
            // Không có thiết bị trỏ (batchmode, harness) vẫn phải chạy nếu có con trỏ tiêm vào: trước đây thoát ngay
            // nên quân đang kéo không bao giờ đi theo con trỏ trong ảnh nghiệm thu. Mọi lần đọc nút nhấn bên dưới
            // đều kiểm pointer != null.
            if ((pointer == null && PointerOverride == null) || Camera.main == null || _player == null) return;
            Vector2 screen = PointerOverride != null ? PointerOverride() : pointer.position.ReadValue();
            bool touch = pointer != null && Touchscreen.current != null && pointer == Touchscreen.current;
            bool pressed = pointer != null && pointer.press.isPressed;
            bool pressedNow = pointer != null && pointer.press.wasPressedThisFrame;
            bool releasedNow = pointer != null && pointer.press.wasReleasedThisFrame;
            float pad = touch ? PickPaddingTouch : PickPaddingMouse;
            if (!_pressedLocation.HasValue && !pressed && Mouse.current != null)
            {
                if (!PointerOverUi() && TryPickChampion(screen, pad, out Location hovered))
                {
                    if (!_hoverLocation.HasValue || !_hoverLocation.Value.Equals(hovered))
                    {
                        _hoverLocation = hovered;
                        _hoverSince = Time.unscaledTime;
                    }
                    else if (Time.unscaledTime - _hoverSince >= 0.35f &&
                             (_selected == null || !_selected.Location.Equals(hovered))) Select(hovered);
                }
                else _hoverLocation = null;
            }
            if (!_readOnly && pressedNow)
            {
                if (TryPickChampion(screen, pad, out Location pressedLocation))
                {
                    _pressedLocation = pressedLocation;
                    _pressScreen = screen;
                    _pressStarted = Time.unscaledTime;
                }
                // Chạm vào ô trống (không phải giao diện) thì bỏ chọn và đóng bong bóng – trước đây bong bóng chỉ đóng
                // khi chọn tướng khác nên trên điện thoại nó kẹt lại che bàn.
                else if (TryScreenLocation(screen, out _) && !PointerOverUi()) ClearSelection();
            }
            // Chuột: kéo quá 6 px là kéo. Chạm: kéo ngay khi ngón trượt quá ngưỡng (đo theo DPI) hoặc giữ ≥ 0,25 s –
            // bản cũ chỉ nhận giữ yên 0,25 s nên vuốt nhanh một con tướng không bao giờ kéo được.
            if (_pressedLocation.HasValue && pressed && !_draggingChampion &&
                (touch ? Time.unscaledTime - _pressStarted >= 0.25f || (screen - _pressScreen).sqrMagnitude >= TouchSlopPx * TouchSlopPx
                       : (screen - _pressScreen).sqrMagnitude >= 36f))
            {
                BeginChampionDrag(_pressedLocation.Value);
            }
            if (_draggingChampion && _dragFrom.HasValue)
            {
                ChampionView dragged = ViewAt(_dragFrom.Value);
                if (dragged != null)
                {
                    Vector3 world = ScreenToWorld(screen);
                    dragged.transform.position = new Vector3(world.x, world.y + 0.3f, -0.5f);
                }
                UpdateSellZone(screen);
                UpdateDragHint(screen);
            }
            else if (_dragItemSlot >= 0) UpdateDragHint(screen);
            if (_dragItemSlot >= 0 && _itemGhost != null)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_hud, screen, HudCamera, out Vector2 local);
                _itemGhost.rectTransform.anchoredPosition = local + new Vector2(24, 28);
                UpdateCombinePreview(screen);
            }
            if (_pressedLocation.HasValue && releasedNow)
            {
                Location origin = _pressedLocation.Value;
                if (_draggingChampion) EndChampionDrag(origin, screen);
                else Select(origin);
                _pressedLocation = null;
            }
            UpdateCursor(screen, pad);
        }

        // ---------------- chọn tướng dễ hơn + con trỏ ô ----------------
        //
        // Hộp chạm của tướng là cả thân hình (cộng đệm), không chỉ ô lục giác dưới chân: sprite cao hơn ô nên chạm vào
        // đầu/vai trước đây rơi sang ô hàng trên hoặc khe giữa các ô và "không trúng". Ngón tay cần đệm lớn hơn chuột.

        private const float PickPaddingMouse = 0.1f, PickPaddingTouch = 0.28f;
        /// <summary>Quãng ngón phải trượt (px) để coi là kéo: ~2 mm theo DPI, tối thiểu 18 px.</summary>
        private static float TouchSlopPx => Mathf.Max(18f, Screen.dpi > 0f ? Screen.dpi * 0.08f : 18f);

        private static bool PointerOverUi()
        {
            var events = EventSystem.current;
            return events != null && events.IsPointerOverGameObject();
        }

        /// <summary>
        /// Tướng của người chơi dưới điểm chạm: thân hình trước (gần tâm nhất nếu chồng nhau), rồi đúng ô, rồi tướng gần
        /// nhất trong 0,4 đơn vị (khe giữa ô). Chỉ trả vị trí CÓ tướng.
        /// </summary>
        private bool TryPickChampion(Vector2 screen, float padding, out Location location)
        {
            location = default;
            if (_player == null || Camera.main == null) return false;
            Vector3 world = ScreenToWorld(screen);
            float best = float.MaxValue;
            bool found = false;
            foreach (var entry in _player.AllChampions())
            {
                ChampionView view = ViewAt(entry.Where);
                if (view == null || !view.gameObject.activeInHierarchy || !view.TryGetBounds(out Bounds box)) continue;
                box.Expand(padding * 2f);
                var point = new Vector3(world.x, world.y, box.center.z);
                if (!box.Contains(point)) continue;
                float d = ((Vector2)(point - box.center)).sqrMagnitude;
                if (d < best) { best = d; location = entry.Where; found = true; }
            }
            if (found) return true;
            if (TryScreenLocation(screen, out Location cell) && _player.At(cell) != null) { location = cell; return true; }
            float near = 0.4f * 0.4f;
            foreach (var entry in _player.AllChampions())
            {
                float d = ((Vector2)(world - LocationWorld(entry.Where))).sqrMagnitude;
                if (d < near) { near = d; location = entry.Where; found = true; }
            }
            return found;
        }

        private void ClearSelection()
        {
            if (_selected != null) _selected.SetSelected(false);
            _selected = null;
            _hoverLocation = null;
            if (_bubble != null) _bubble.Hide();
        }

        /// <summary>
        /// Viền sáng quanh ô đang trỏ (chuột) / đang chạm / đang kéo tới. Không nhấp nháy: màu tĩnh, trắng khi trỏ,
        /// xanh nếu thả được, đỏ nếu không – lý do chi tiết vẫn ở dòng gợi ý bám theo con trỏ.
        /// </summary>
        private void UpdateCursor(Vector2 screen, float pad)
        {
            Location? target = null;
            Color color = DragNeutral;
            bool dragging = _draggingChampion && _dragFrom.HasValue;
            bool dragItem = _dragItemSlot >= 0;
            if (!_readOnly && (dragging || dragItem))
            {
                if (!(dragging && IsOverSellZone(screen)))
                {
                    Location hit;
                    bool ok = dragItem ? TryPickChampion(screen, pad, out hit) : TryScreenLocation(screen, out hit);
                    if (ok)
                    {
                        target = hit;
                        ShopError error = dragItem ? _shop.CheckEquip(_dragItemSlot, hit) : _shop.CheckMove(_dragFrom.Value, hit);
                        color = error == ShopError.None ? DragValid : DragInvalid;
                    }
                }
            }
            else if (_pressedLocation.HasValue) target = _pressedLocation;
            else if (Mouse.current != null && !PointerOverUi())
            {
                if (TryPickChampion(screen, pad, out Location picked)) target = picked;
                else if (TryScreenLocation(screen, out Location cell)) target = cell;
            }
            bool visible = target.HasValue && CursorBoardVisible(target.Value);
            if (!visible) { if (_cursor != null) _cursor.enabled = false; return; }
            if (_cursor == null)
            {
                _cursor = new GameObject("HoverCursor", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                _cursor.transform.SetParent(transform, false);
                _cursor.sortingOrder = 2; // trên ô (0), dưới tướng (9–10)
            }
            Location at = target.Value;
            _cursor.sprite = at.Kind == LocationKind.Board ? TftPlaceholderArt.HexCursor() : TftPlaceholderArt.SlotCursor();
            _cursor.transform.position = LocationWorld(at) + new Vector3(0, 0, 0.05f);
            _cursor.color = color;
            _cursor.enabled = true;
        }

        private bool CursorBoardVisible(Location location)
        {
            Transform root = transform.Find(location.Kind == LocationKind.Board ? "Tiles" : "Bench");
            return root != null && root.gameObject.activeInHierarchy && _hud != null && _hud.gameObject.activeInHierarchy;
        }

        // ---------------- phím tắt kiểu TFT ----------------
        //
        // D đổi tướng · F mua EXP · E bán tướng dưới con trỏ · W chuyển tướng dưới con trỏ giữa hàng chờ và bàn.
        // Mọi phím chỉ gọi cùng đường Execute/TftShop như nút bấm – View không tự kiểm luật, lỗi lấy từ Check*.

        /// <summary>Phím đã bấm trong khung hình này. Harness/test đặt để giả lập bàn phím không có thiết bị thật.</summary>
        public static Func<Key, bool> KeyOverride;

        private static bool KeyDown(Key key)
        {
            if (KeyOverride != null) return KeyOverride(key);
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard[key].wasPressedThisFrame;
        }

        private bool HotkeysActive
        {
            get
            {
                if (_readOnly || _player == null || _shop == null || CombatPlayer.Paused) return false;
                if (_hud == null || !_hud.gameObject.activeInHierarchy) return false;
                if (_shopBar == null || !_shopBar.gameObject.activeInHierarchy) return false;
                // Đang gõ tên/mã phòng thì chữ D, F, E, W là chữ, không phải lệnh.
                var events = EventSystem.current;
                GameObject focused = events != null ? events.currentSelectedGameObject : null;
                return focused == null || focused.GetComponent<InputField>() == null;
            }
        }

        private void HandleHotkeys()
        {
            if (!HotkeysActive) return;
            if (KeyDown(Key.D)) Execute(new TftSavedCommand("reroll"), _shop.Reroll);
            if (KeyDown(Key.F)) Execute(new TftSavedCommand("xp"), _shop.BuyXp);
            bool sell = KeyDown(Key.E), move = KeyDown(Key.W);
            if (!sell && !move) return;
            // Đang kéo tướng/trang bị: thả chuột mới là lệnh, phím bỏ qua để không lệch trạng thái kéo.
            if (_draggingChampion || _pressedLocation.HasValue || _dragItemSlot >= 0) return;
            if (!TryHoveredLocation(out Location hovered)) return;
            if (sell) SellAt(hovered);
            else MoveAcross(hovered);
        }

        private bool TryHoveredLocation(out Location location)
        {
            location = default;
            var pointer = Pointer.current;
            if ((pointer == null && PointerOverride == null) || Camera.main == null) return false;
            Vector2 screen = PointerOverride != null ? PointerOverride() : pointer.position.ReadValue();
            return TryPickChampion(screen, PickPaddingMouse, out location);
        }

        /// <summary>Bán tướng tại ô – đường đi của phím E, cùng kết quả với kéo vào vùng Bán.</summary>
        public void SellAt(Location origin)
        {
            ShopError error = _shop.CheckSell(origin);
            if (error != ShopError.None) { SetToast(ErrorText(error)); return; }
            Vector3 from = LocationWorld(origin);
            ShopResult result = _shop.Sell(origin);
            Handle(result);
            if (!result.Ok) return;
            CommandSucceeded?.Invoke(new TftSavedCommand("sell", TftOfflineSave.LocationArgs(origin)));
            Feel.Sell(_hud, WorldToHud(from), Vfx.PosIn(_hud, _gold.rectTransform));
        }

        /// <summary>
        /// Phím W: tướng ở hàng chờ lên ô trống đầu tiên của bàn (đỡ đòn/sát thủ hàng trước, đánh xa hàng sau);
        /// tướng trên bàn xuống ô trống đầu tiên của hàng chờ.
        /// </summary>
        public void MoveAcross(Location origin)
        {
            ChampionInstance champion = _player.At(origin);
            if (champion == null) return;
            Location target;
            if (origin.Kind == LocationKind.Bench)
            {
                Cell? cell = TftMatch.FreeCell(_player, champion.Def.Range <= 1);
                if (!cell.HasValue) { SetToast(ErrorText(ShopError.BoardFull)); return; }
                target = Location.Board(cell.Value);
            }
            else
            {
                int bench = _player.FirstFreeBench();
                if (bench < 0) { SetToast(ErrorText(ShopError.BenchFull)); return; }
                target = Location.Bench(bench);
            }
            ShopError error = _shop.CheckMove(origin, target);
            if (error != ShopError.None) { SetToast(ErrorText(error)); return; }
            ShopResult result = _shop.Move(origin, target);
            Handle(result);
            if (!result.Ok) return;
            int[] from = TftOfflineSave.LocationArgs(origin), to = TftOfflineSave.LocationArgs(target);
            CommandSucceeded?.Invoke(new TftSavedCommand("move", from[0], from[1], from[2], to[0], to[1], to[2]));
            Feel.Click();
        }

        private void LateUpdate()
        {
            FitCameraToHud();
            // Bước dòng bảng tộc/hệ tính theo chiều cao bảng; lúc Bind/Awake SafeArea có thể chưa có
            // kích thước thật (màn 1280×720 ra 10 dòng dồn vào ~150 px chữ li ti). Đổi cao thì dựng lại.
            if (_traitPanel != null && _player != null && Mathf.Abs(((RectTransform)_traitPanel.parent).rect.height - _traitLayoutHeight) > 1f) RefreshTraits();
        }

        private float _traitLayoutHeight = -1f;

        // ---------------- camera theo pha ----------------
        //
        // Chuẩn bị: bàn 8 hàng + hàng chờ nằm giữa thanh cửa hàng và mép dưới HUD trên (đáy hàng chờ sát mép thanh).
        // Chỉ được LÙI zoom so với khung thiết kế (TftCameraFit), không phóng to.
        // Giao tranh: thanh cửa hàng + hàng chờ ẩn, nên bàn được phóng to tới mức lớn nhất mà vẫn lọt giữa HUD trên và
        // mép dưới màn, và không lấn cột nút điều khiển (trái) hay danh sách người chơi (phải).
        // An toàn chống lỗi:
        //  - mỗi khung hình tính lại TỪ ĐẦU theo công thức của TftCameraFit, không đọc orthographicSize hiện tại
        //    (harness không có TftCameraFit; đọc lại giá trị cũ thì zoom trôi dần qua mỗi vòng);
        //  - chỉ chuyển mượt (0.35 s) lúc đổi pha khi bàn đang hiện; bàn vừa hiện lại hoặc đổi kích thước màn thì bám ngay;
        //  - phóng to tối đa ×1.6 so với khung thiết kế;
        //  - bong bóng thông tin ẩn khi đổi pha (điểm neo của nó tính theo camera lúc mở);
        //  - kéo-thả đọc Camera.main mỗi khung nên luôn khớp với camera của chính khung đó.

        /// <summary>Chỗ trống trên hàng hex trên cùng (đơn vị thế giới) cho thanh máu + nhãn của quân.</summary>
        private const float BoardTopMargin = 0.45f;
        /// <summary>Chỗ trống dưới hàng hex dưới cùng trong giao tranh (sao, đồ, nhãn AI lật xuống chân).</summary>
        private const float BoardBottomMargin = 0.35f;
        /// <summary>Nửa bề ngang bàn + khung đá (đơn vị thế giới).</summary>
        private const float BoardHalfWidth = 3.75f + 0.3f;
        private const float MaxCombatZoom = 1.6f, CameraBlendSeconds = 0.35f, ScreenMarginPx = 12f;

        private RectTransform _topHud, _playerList, _combatControls;
        private Transform _tiles;
        private bool _cameraReady, _cameraCombat, _boardWasVisible;
        private Vector2 _cameraNow, _cameraFrom, _cameraScreen;
        private float _cameraBlend = 1f;

        private RectTransform FindTopHud() => FindHudRect(ref _topHud, "TopHud");

        private RectTransform FindHudRect(ref RectTransform cache, string name)
        {
            if (cache == null && _hud != null && _hud.parent != null)
            {
                string wanted = name;
                cache = _hud.parent.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == wanted);
            }
            return cache;
        }

        /// <summary>Khung camera (orthographicSize, y) cho pha hiện tại – hàm thuần để test được.</summary>
        public struct CameraFrame
        {
            public float PixelWidth, PixelHeight, BaseOrtho;
            /// <summary>Mép dưới / mép trên vùng được vẽ bàn (pixel, gốc dưới màn).</summary>
            public float FloorPx, CeilingPx;
            /// <summary>Mép trái / phải vùng được vẽ bàn (pixel), chỉ dùng trong giao tranh.</summary>
            public float LeftPx, RightPx;
            public float WorldBottom, WorldTop, HalfWidth;
            public bool Combat;
        }

        public static Vector2 SolveCamera(CameraFrame f)
        {
            float baseUpp = f.BaseOrtho * 2f / f.PixelHeight;
            float vertical = Mathf.Max(1f, f.CeilingPx - f.FloorPx);
            float uppVertical = (f.WorldTop - f.WorldBottom) / vertical;
            float upp;
            if (!f.Combat) upp = Mathf.Max(baseUpp, uppVertical);
            else
            {
                float centre = f.PixelWidth * 0.5f;
                float half = Mathf.Max(1f, Mathf.Min(centre - f.LeftPx, f.RightPx - centre));
                upp = Mathf.Max(uppVertical, f.HalfWidth / half, baseUpp / MaxCombatZoom);
            }
            float y = f.Combat
                // Giao tranh: canh giữa trong vùng trống (khi bị bó theo bề ngang thì dư chỗ trên dưới).
                ? (f.WorldBottom + f.WorldTop) * 0.5f - ((f.FloorPx + f.CeilingPx) * 0.5f - f.PixelHeight * 0.5f) * upp
                // Chuẩn bị: đáy hàng chờ sát mép thanh cửa hàng như art bàn cờ vẽ.
                : f.WorldBottom - (f.FloorPx - f.PixelHeight * 0.5f) * upp;
            return new Vector2(upp * f.PixelHeight * 0.5f, y);
        }

        private void FitCameraToHud()
        {
            Camera cam = Camera.main;
            if (cam == null || !cam.orthographic || _shopBar == null || _layout == null || cam.pixelHeight <= 0) return;
            Canvas canvas = _shopBar.GetComponentInParent<Canvas>(true);
            if (canvas == null) return;
            canvas = canvas.rootCanvas;
            float scale = canvas.scaleFactor;
            float halfHeight = cam.pixelHeight * 0.5f, halfWidth = cam.pixelWidth * 0.5f;
            var corners = new Vector3[4];
            // Toạ độ local của canvas gốc (tính từ tâm màn) × scaleFactor = pixel, không phụ thuộc camera.
            Vector2 Pixel(RectTransform rect, int corner)
            {
                rect.GetWorldCorners(corners);
                Vector3 local = canvas.transform.InverseTransformPoint(corners[corner]);
                return new Vector2(local.x * scale + halfWidth, local.y * scale + halfHeight);
            }

            bool combat = _hud == null || !_hud.gameObject.activeInHierarchy;
            float topRow = _layout.CellToWorld(new Cell(0, HexLayout.Rows - 1)).y;
            var frame = new CameraFrame
            {
                PixelWidth = cam.pixelWidth, PixelHeight = cam.pixelHeight,
                BaseOrtho = Mathf.Max(TftCameraFit.DesignHeight * 0.5f, TftCameraFit.DesignWidth * 0.5f / ((float)cam.pixelWidth / cam.pixelHeight)),
                WorldTop = topRow + HexLayout.CellHeight * 0.5f + BoardTopMargin,
                HalfWidth = BoardHalfWidth,
                Combat = combat,
            };
            RectTransform topHud = FindTopHud();
            frame.CeilingPx = topHud != null ? Pixel(topHud, 0).y - ScreenMarginPx * scale : cam.pixelHeight - ScreenMarginPx * scale;
            if (combat)
            {
                frame.WorldBottom = _layout.CellToWorld(new Cell(0, 0)).y - HexLayout.CellHeight * 0.5f - BoardBottomMargin;
                frame.FloorPx = ScreenMarginPx * scale;
                // Đọc cả khi đang ẩn (neo cố định) để zoom không nhảy lúc các nút này bật/tắt giữa trận.
                RectTransform controls = FindHudRect(ref _combatControls, "TftCombatControls");
                RectTransform players = FindHudRect(ref _playerList, "PlayerList");
                frame.LeftPx = controls != null ? Pixel(controls, 2).x + ScreenMarginPx * scale : ScreenMarginPx * scale;
                frame.RightPx = players != null ? Pixel(players, 0).x - ScreenMarginPx * scale : cam.pixelWidth - ScreenMarginPx * scale;
            }
            else
            {
                frame.WorldBottom = _layout.BenchToWorld(0).y - 0.5f - 0.04f;
                frame.FloorPx = Pixel(_shopBar, 1).y;
            }
            Vector2 target = SolveCamera(frame);

            bool boardVisible = _tiles == null ? (_tiles = transform.Find("Tiles")) == null || _tiles.gameObject.activeInHierarchy : _tiles.gameObject.activeInHierarchy;
            var screen = new Vector2(cam.pixelWidth, cam.pixelHeight);
            if (!_cameraReady || !_boardWasVisible || screen != _cameraScreen)
            {
                _cameraNow = target; _cameraBlend = 1f; _cameraCombat = combat; _cameraReady = true;
            }
            else if (combat != _cameraCombat)
            {
                _cameraFrom = _cameraNow; _cameraBlend = 0f; _cameraCombat = combat;
                if (_bubble != null) _bubble.Hide();
            }
            if (_cameraBlend < 1f)
            {
                _cameraBlend = Mathf.MoveTowards(_cameraBlend, 1f, Time.unscaledDeltaTime / CameraBlendSeconds);
                _cameraNow = Vector2.Lerp(_cameraFrom, target, Mathf.SmoothStep(0f, 1f, _cameraBlend));
            }
            else _cameraNow = target;
            _boardWasVisible = boardVisible;
            _cameraScreen = screen;

            cam.orthographicSize = _cameraNow.x;
            Vector3 position = cam.transform.position;
            position.y = _cameraNow.y;
            cam.transform.position = position;
        }

        public void SetDatabase(TftDatabase value) => database = value;
        public TftDatabase Database => database;

        /// <summary>Gắn màn chuẩn bị vào trạng thái do TftMatch sở hữu.</summary>
        public void Bind(TftPlayer player, TftShop shop, bool readOnly = false)
        {
            _player = player;
            _shop = shop;
            _readOnly = readOnly;
            if (_hud != null) Refresh();
        }

        public void SetVisible(bool visible)
        {
            if (!visible && _draggingChampion)
            {
                SetDropHighlights(false);
                _dragFrom = null;
                _pressedLocation = null;
                _draggingChampion = false;
                if (_sellZone != null) _sellZone.gameObject.SetActive(false);
                if (_dragHint != null) _dragHint.gameObject.SetActive(false);
            }
            if (!visible && _dragItemSlot >= 0)
            {
                _dragItemSlot = -1;
                if (_itemGhost != null) _itemGhost.gameObject.SetActive(false);
                if (_combinePreview != null) _combinePreview.gameObject.SetActive(false);
            }
            if (_hud != null) _hud.gameObject.SetActive(visible);
            foreach (var view in _views.Values) if (view != null) view.gameObject.SetActive(visible);
            // Bong bóng thông tin không nằm dưới _hud nên trước đây vẫn hiện sau khi ẩn màn
            // chuẩn bị: tên tướng đang chọn trôi lại trên màn giao tranh, đè tiêu đề vòng đấu.
            if (!visible && _bubble != null) _bubble.Hide();
        }

        /// <summary>Spectators inspect the board and bench without seeing or operating the shop.</summary>
        public void SetSpectating(bool spectating)
        {
            _readOnly = spectating;
            if (_shopBar != null) _shopBar.gameObject.SetActive(!spectating);
        }

        public void PlayLoot(int count)
        {
            for(int i=0;i<count;i++) StartCoroutine(LootOrb(i*.09f));
        }

        private IEnumerator LootOrb(float delay)
        {
            while(delay>0){delay-=Time.unscaledDeltaTime;yield return null;}
            var orb=Ui.Ellipse("LootOrb",_hud,LootOrbTint);orb.rectTransform.sizeDelta=new Vector2(34,34);
            Vector2 start=new Vector2(0,80),end=_hud.InverseTransformPoint(_itemBench.TransformPoint(_itemBench.rect.center));float elapsed=0;
            while(elapsed<.55f&&orb!=null){elapsed+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(elapsed/.55f);orb.rectTransform.anchoredPosition=Vector2.Lerp(start,end,t)+Vector2.up*Mathf.Sin(t*Mathf.PI)*120;yield return null;}
            if(orb!=null)Destroy(orb.gameObject); Feel.AbilityShop(_hud,end);
        }

        private void CreateDemoShop()
        {
            _player = new TftPlayer(0, "Player") { Gold = 50 };
            _shop = new TftShop(_player, new ChampionPool(TftCatalog.Default), new Game.Logic.SeededRandom(7),
                TftCatalog.Default, new UidSource());
            _shop.StartRound(0);
            foreach (var id in new[] { "sword", "bow", "rod", "flask", "vest" })
                _shop.StashItem(TftCatalog.Default.FindItem(id));
        }

        private void BuildUi()
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;
            Transform safeRoot = canvas.transform.Find("TftSafeArea");
            if (safeRoot == null)
            {
                var safe = SafeArea.Create(canvas.transform);
                safe.name = "TftSafeArea";
                safeRoot = safe;
            }
            _hud = Ui.Rect("TftPrepHud", safeRoot);
            _hud.Stretch();
            _shopBar = Ui.Rect("ShopBar", _hud);
            _shopBar.Place(0.5f, 0f, new Vector2(30, 12), new Vector2(ShopBarWidth, 196));
            _shopPanel = PixelUi.Panel("ShopPanel", _shopBar); _shopPanel.rectTransform.Stretch();
            _sellZone = Ui.Rect("SellZone", _shopBar);
            _sellZone.Stretch();
            _sellZoneImage = _sellZone.gameObject.AddComponent<Image>();
            _sellZoneImage.color = SellIdle;
            // 40 giữ cứng: chữ vùng bán cố ý lớn hơn Number (32), nhỏ hơn ScreenTitle (42/48) – chưa thử đổi.
            _sellZoneLabel = Ui.Text("Label", _sellZone, "", 40, Color.white);
            _sellZoneLabel.rectTransform.Stretch();
            Ui.Emphasize(_sellZoneLabel); Ui.Stroke(_sellZoneLabel);
            _sellZone.gameObject.SetActive(false);

            // Kinh tế nằm TRONG thanh cửa hàng (UI_ROADMAP S4): cột trái = cấp + EXP + hai nút mua, cột phải =
            // vàng + lãi + tỉ lệ cửa hàng + Khoá. Bản cũ là một bảng nổi ở giữa-dưới, bị ràng buộc ba phía
            // và luôn đè lên hàng chờ.
            // Cấp to và vàng; EXP là thanh dày có số nằm TRONG thanh (bản cũ: 10 px vạch xanh + số dính vào chữ cấp).
            _level = Ui.Text("Level", _shopBar, "", PixelUi.Size(PixelUi.TextRole.Body), PixelUi.GoldBright, TextAnchor.MiddleLeft);
            _level.rectTransform.Place(0.5f, 0.5f, new Vector2(-ColumnX + 10, 74), new Vector2(ColumnWidth - 10, 30)); // lệch vào: ngọc góc khung ở sát mép trên-trái
            Ui.Emphasize(_level); PixelUi.PixelShadow(_level);
            var xpTrack = Ui.Surface("XpTrack", _shopBar, XpTrack);
            xpTrack.rectTransform.Place(0.5f, 0.5f, new Vector2(-ColumnX, 52), new Vector2(ColumnWidth, 20));
            _xpFill = Ui.Surface("XpFill", xpTrack.transform, XpFill); _xpFill.rectTransform.Stretch(); _xpFill.rectTransform.pivot=new Vector2(0,.5f);
            _xpFill.rectTransform.offsetMin = new Vector2(2, 2); _xpFill.rectTransform.offsetMax = new Vector2(-2, -2);
            _xpText = Ui.Text("XpText", xpTrack.transform, "", PixelUi.MinFontSize, Color.white); _xpText.rectTransform.Stretch();
            _xpText.resizeTextForBestFit = false; _xpText.verticalOverflow = VerticalWrapMode.Overflow; Ui.Stroke(_xpText);

            var economy = Ui.Rect("Economy", _shopBar);
            economy.Place(0.5f, 0.5f, new Vector2(ColumnX, 38), new Vector2(ColumnWidth, 108));
            Sprite goldIcon = TftArt.Ui("icon_gold");
            _economyIcon = goldIcon != null;
            if (goldIcon != null) PixelUi.Icon("GoldIcon", economy, goldIcon).rectTransform.Place(0f, 1f, new Vector2(4, -6), new Vector2(36, 36));
            _gold = Ui.Text("Gold", economy, "", PixelUi.Size(PixelUi.TextRole.Number), PixelUi.GoldBright, TextAnchor.MiddleLeft);
            _gold.rectTransform.Place(0f, 1f, new Vector2(goldIcon != null ? 44 : 6, -2), new Vector2(58, 44));
            Ui.Emphasize(_gold); Ui.Stroke(_gold);
            _interest = Ui.Text("Interest", economy, "", PixelUi.Size(PixelUi.TextRole.Caption), PixelUi.Ink, TextAnchor.MiddleRight);
            _interest.rectTransform.Place(1f, 1f, new Vector2(-2, -10), new Vector2(ColumnWidth - 108, 30));
            _odds = Ui.Text("ShopOdds", economy, "", PixelUi.Size(PixelUi.TextRole.Caption), PixelUi.MutedInk, TextAnchor.MiddleCenter);
            _odds.rectTransform.Place(0.5f, 0f, new Vector2(0, 8), new Vector2(ColumnWidth, 26));
            Ui.Emphasize(_odds);
            _boardLimit = Ui.Text("BoardLimit", _hud, "", PixelUi.Size(PixelUi.TextRole.BlockTitle), Color.white);
            Ui.Emphasize(_boardLimit); Ui.Stroke(_boardLimit);
            _boardLimit.rectTransform.Place(0.5f, 1f, new Vector2(0, -78), new Vector2(180, 32));
            _toast = Ui.Text("Toast", _hud, "", PixelUi.Size(PixelUi.TextRole.Body), PixelUi.Danger);
            // Dưới HUD trên, ngay dưới dòng 6/6 – chỗ cũ (đáy +305) nằm đè lên hàng chờ.
            _toast.rectTransform.Place(0.5f, 1f, new Vector2(0, -116), new Vector2(760, 38));
            Ui.Emphasize(_toast); Ui.Stroke(_toast);
            _dragHint = Ui.Text("DragHint", _hud, "", PixelUi.Size(PixelUi.TextRole.Caption), PixelUi.Danger, TextAnchor.MiddleLeft);
            _dragHint.rectTransform.sizeDelta = new Vector2(340, 40);
            _dragHint.gameObject.SetActive(false);

            _traitPanel = Ui.Rect("TraitPanel", _hud);
            _traitPanel.anchorMin = new Vector2(0f, 0f); _traitPanel.anchorMax = new Vector2(0f, 1f); _traitPanel.pivot = new Vector2(0f, .5f);
            _traitPanel.offsetMin = new Vector2(18, TraitPanelBottom); _traitPanel.offsetMax = new Vector2(18 + TraitPanelWidth, -100);
            PixelUi.Panel("Background", _traitPanel).rectTransform.Stretch();
            _itemBench = Ui.Rect("ItemBench", _hud);
            _itemBench.Place(0f, 0f, new Vector2(18, 226), new Vector2(306, ItemBenchHeight));
            PixelUi.Panel("Background", _itemBench).rectTransform.Stretch();
            // Nhãn cho kho trang bị: trước đây chỉ là một lưới ô trống, người mới không biết đây là chỗ để mảnh trang bị rơi vào.
            var benchTitle = PixelUi.Label("Title", _itemBench, Localization.Get("tft.items"), PixelUi.TextRole.Caption, PixelUi.GoldBright, TextAnchor.MiddleLeft);
            benchTitle.rectTransform.Place(0f, 1f, new Vector2(20, -8), new Vector2(200, 24)); Ui.Emphasize(benchTitle);

            _rerollButton = MakeAction("Reroll", Localization.Get("tft.reroll"), new Vector2(-ColumnX, 8), "icon_reroll", () => { if (!_readOnly) Execute(new TftSavedCommand("reroll"), _shop.Reroll); }, ColumnWidth, TftRules.RerollCost, "D");
            _xpButton = MakeAction("BuyXp", Localization.Get("tft.buy_xp"), new Vector2(-ColumnX, -58), "icon_xp", () => { if (!_readOnly) Execute(new TftSavedCommand("xp"), _shop.BuyXp); }, ColumnWidth, TftRules.XpBuyCost, "F");
            _lockButton = MakeAction("Lock", Localization.Get("tft.lock"), new Vector2(ColumnX, -58), "icon_lock", () => { if (!_readOnly) Execute(new TftSavedCommand("lock"), _shop.ToggleLock); }, ColumnWidth);

            for (int i = 0; i < TftRules.ShopSize; i++) CreateShopCard(i);
            for (int i = 0; i < TftRules.ItemBenchSize; i++) CreateItemSlot(i);
            _bubbleAnchor = Ui.Rect("WorldSelectionAnchor", _hud);
            _bubbleAnchor.sizeDelta = new Vector2(80, 80);
            _bubble = SelectionBubble.Create(_hud, _shopBar, 100, null);
            _itemGhost = Ui.Image("ItemDragGhost", _hud, Color.white); _itemGhost.rectTransform.sizeDelta=new Vector2(58,58); _itemGhost.raycastTarget=false; _itemGhost.gameObject.SetActive(false);
            _combinePreview = Ui.Text("CombinePreview", _hud, "", PixelUi.Size(PixelUi.TextRole.Caption), PixelUi.GoldBright, TextAnchor.MiddleLeft); _combinePreview.rectTransform.sizeDelta=new Vector2(300,42); _combinePreview.gameObject.SetActive(false);
        }

        // Thanh cửa hàng: 5 thẻ ở giữa, hai cột 196 px hai bên (kinh tế + nút). Cột tính từ mép thanh
        // vào trong 10 px, cách thẻ ngoài cùng 12 px – đo theo nhãn tiếng Việt "Đổi tướng · 2".
        private const float ShopBarWidth = 1260f, CardWidth = 152f, CardPitch = 162f, ColumnWidth = 196f;
        private const float ColumnX = ShopBarWidth / 2f - 10f - ColumnWidth / 2f;

        // Màu theo vai trò (giá trị giữ nguyên từ bản màu lẻ).
        private static readonly Color DragNeutral = new Color(1f, 0.96f, 0.75f, 0.95f);      // ô bàn khi kéo, chưa trỏ vào đâu
        private static readonly Color DragValid = new Color(0.35f, 1f, 0.55f);               // thả được
        private static readonly Color DragInvalid = new Color(1f, 0.4f, 0.4f, 0.95f);        // không thả được
        private static readonly Color DragOccupied = new Color(1f, 0.78f, 0.2f);             // thả vào ô đang có tướng (đổi chỗ)
        private static readonly Color LootOrbTint = new Color(.35f, .9f, 1f, .95f);
        private static readonly Color SellIdle = new Color(0.35f, 0.05f, 0.07f, 0.96f), SellHover = new Color(0.78f, 0.12f, 0.12f, 0.98f);
        private static readonly Color XpTrack = new Color(0.03f, 0.04f, 0.09f, .95f), XpFill = new Color(.25f, .65f, .95f);
        private static readonly Color ShopLockedSkin = new Color(1f, .82f, .45f);            // khoá cửa hàng, có sprite khung
        private static readonly Color ShopLockedFlat = new Color(.3f, .25f, .08f, .98f), ShopFlat = new Color(.11f, .16f, .24f, .96f); // không sprite
        private static readonly Color MergeGhost = new Color(1f, .85f, .2f, .8f);            // bóng quân bay vào khi ghép sao
        private static readonly Color ButtonDisabled = new Color(.18f, .18f, .18f, .72f);
        // Chip bậc tộc/hệ: nền và huy hiệu theo bậc 0 (chưa đạt) … 3 (cao nhất).
        private static readonly Color[] TierChip = { new Color(.16f, .2f, .24f, .75f), new Color(.48f, .29f, .12f, .88f), new Color(.55f, .58f, .64f, .9f), new Color(.72f, .55f, .12f, .92f) };
        private static readonly Color[] TierMedal = { new Color(.35f, .38f, .45f), new Color(.80f, .50f, .25f), new Color(.82f, .88f, .95f), new Color(1f, .80f, .25f) };

        private const float TraitPanelWidth = 236f, TraitPanelTop = 100f, TraitPanelBottom = 400f, ItemBenchHeight = 160f;

        private void CreateItemSlot(int slot)
        {
            var frame = new Vector2(8 + slot % 5 * 58, -36 - slot / 5 * 60);
            PixelUi.Slot("SlotFrame_" + slot, _itemBench).rectTransform.Place(0f, 1f, frame, new Vector2(52, 52));
            var image = Ui.Image("Item_" + slot, _itemBench, new Color(1, 1, 1, 0.1f));
            image.rectTransform.Place(0f, 1f, frame + new Vector2(4, -4), new Vector2(44, 44));
            image.preserveAspect = true;
            var drag = image.gameObject.AddComponent<TftItemDragSource>();
            drag.Slot = slot;
            drag.Controller = this;
            var button = image.gameObject.AddComponent<Button>();
            int captured = slot;
            button.onClick.AddListener(() => ShowItemInfo(captured));
        }

        /// <summary>
        /// Nút thao tác của thanh cửa hàng. Giá (nếu có) là một ô số vàng riêng ở mép phải thay vì ghép
        /// "Đổi tướng · 2" vào nhãn: chuỗi ghép không vừa một dòng và Best Fit chọn xuống hai dòng.
        /// </summary>
        private Button MakeAction(string name, string label, Vector2 position, string icon, UnityEngine.Events.UnityAction action, float width, int cost = 0, string hotkey = null)
        {
            var button = PixelUi.Button(name, _shopBar, label, () => action(), null, TftArt.Ui(icon));
            button.GetComponent<RectTransform>().Place(0.5f, 0.5f, position, new Vector2(width, 56));
            // Hộp chữ thấp hơn hai dòng chữ nhỏ nhất: Best Fit buộc phải co về MỘT dòng thay vì gãy
            // "Đổi tướng" thành hai dòng như trước.
            var labelRect = button.transform.Find("Label") as RectTransform;
            var labelText = labelRect != null ? labelRect.GetComponent<Text>() : null;
            if (labelText != null)
            {
                labelRect.offsetMin = new Vector2(46, 13);
                labelRect.offsetMax = new Vector2(cost > 0 ? -40 : -10, -13);
                labelText.resizeTextMaxSize = 24; labelText.resizeTextMinSize = PixelUi.MinFontSize;
                labelText.verticalOverflow = VerticalWrapMode.Truncate;
            }
            var iconRect = button.transform.Find("Icon") as RectTransform;
            if (iconRect != null) iconRect.Place(0f, .5f, new Vector2(8, 0), new Vector2(32, 32));
            if (cost > 0)
            {
                // 26 giữ cứng: ô giá rộng 34 px – Number (32) tràn, Body (22) làm giá nhỏ hơn nhãn nút; chưa đo.
                var price = Ui.Text("Cost", button.transform, cost.ToString(), 26, PixelUi.GoldBright, TextAnchor.MiddleCenter);
                price.rectTransform.Place(1f, .5f, new Vector2(-8, 0), new Vector2(34, 44));
                Ui.Emphasize(price); Ui.Stroke(price);
            }
            // Nhãn phím tắt ở góc trên-trái, đè lên góc icon như TFT. Điện thoại không có bàn phím nên ẩn.
            if (!string.IsNullOrEmpty(hotkey) && !Application.isMobilePlatform)
            {
                var key = Ui.Text("Hotkey", button.transform, hotkey, PixelUi.MinFontSize, PixelUi.GoldBright, TextAnchor.MiddleCenter);
                key.rectTransform.Place(0f, 1f, new Vector2(2, -1), new Vector2(20, 20));
                key.raycastTarget = false;
                Ui.Emphasize(key); Ui.Stroke(key);
            }
            return button;
        }

        private void CreateShopCard(int slot)
        {
            var card = PixelUi.CardFrame("Shop_" + slot, _shopBar, 1);
            card.rectTransform.Place(0.5f, 0.5f, new Vector2((slot - 2) * CardPitch, 2), new Vector2(CardWidth, 174));
            var button = card.gameObject.AddComponent<Button>();
            int captured = slot;
            button.onClick.AddListener(() => { if (!_readOnly) Execute(new TftSavedCommand("buy", captured), () => _shop.Buy(captured)); });
            var portrait = PixelSharp.Apply(Ui.Image("Portrait", card.transform, new Color(1, 1, 1, 0.15f)));
            portrait.rectTransform.Place(0.5f, 1f, new Vector2(0, -6), new Vector2(96, 96));
            // Sàn chữ 16 px (U0): thẻ không nới ngang được (thanh cửa hàng đã kín), nên nới DỌC. Bỏ dòng chữ tộc/hệ
            // (hai icon tộc/hệ ở góc dưới vẫn giữ, to hơn), tên tướng cỡ 16 cố định được xuống 2 dòng
            // ("Chiến Binh / Long Tộc") – bản trước co tên về 13 px và dòng tộc/hệ về 12 px.
            var name = Ui.Text("Name", card.transform, "", PixelUi.MinFontSize, Color.white, TextAnchor.LowerCenter); PixelUi.PixelShadow(name); Ui.Emphasize(name);
            name.verticalOverflow = VerticalWrapMode.Truncate;
            name.rectTransform.Place(0.5f, 0f, new Vector2(0, 30), new Vector2(CardWidth - 12, 44));
            var cost = Ui.Text("Cost", card.transform, "", PixelUi.Size(PixelUi.TextRole.Caption), PixelUi.GoldBright);
            cost.rectTransform.Place(0.5f, 0f, new Vector2(0, 6), new Vector2(CardWidth - 64, 24));
            Ui.Emphasize(cost);
            PixelUi.Icon("Trait0", card.transform, null).rectTransform.Place(0f, 0f, new Vector2(6, 4), new Vector2(26, 26));
            PixelUi.Icon("Trait1", card.transform, null).rectTransform.Place(1f, 0f, new Vector2(-6, 4), new Vector2(26, 26));
            // 36 giữ cứng: đây là ký hiệu ★ (hình), không phải chữ đọc.
            var star = Ui.Text("StarUp", card.transform, "★", 36, PixelUi.GoldBright); star.rectTransform.Place(1f,1f,new Vector2(-6,-6),new Vector2(40,40)); Ui.Stroke(star); star.gameObject.SetActive(false);
        }

        private void Refresh()
        {
            if (_bubble != null) _bubble.Hide();
            var alive = new HashSet<int>();
            foreach (var pair in _player.Board)
            {
                alive.Add(pair.Value.Uid);
                UpsertChampion(pair.Value, Location.Board(pair.Key), _layout.CellToWorld(pair.Key));
            }
            for (int i = 0; i < _player.Bench.Length; i++)
                if (_player.Bench[i] != null)
                {
                    alive.Add(_player.Bench[i].Uid);
                    UpsertChampion(_player.Bench[i], Location.Bench(i), _layout.BenchToWorld(i));
                }
            var removed = new List<int>();
            foreach (var pair in _views) if (!alive.Contains(pair.Key)) removed.Add(pair.Key);
            foreach (int uid in removed)
            {
                if (_views[uid] != null) Destroy(_views[uid].gameObject);
                _views.Remove(uid);
            }

            _gold.text = (_economyIcon ? "" : "● ") + _player.Gold;
            int interest = TftEconomy.Interest(_player.Gold);
            _interest.text = "+" + interest + "  " + new string('●',interest) + new string('○',5-interest);
            _level.text = $"{Localization.Get("tft.level")} {_player.Level}";
            _xpText.text = _player.Level >= TftRules.MaxLevel ? "MAX" : $"{_player.Xp}/{_player.XpToNext}";
            _xpFill.rectTransform.anchorMax = new Vector2(_player.Level >= TftRules.MaxLevel ? 1 : Mathf.Clamp01(_player.Xp/(float)Mathf.Max(1,_player.XpToNext)),1);
            _odds.text = string.Join(" ", new[]{1,2,3,4,5}.Select(cost => $"<color=#{ColorUtility.ToHtmlStringRGB(PixelUi.CostColor(cost))}>{TftRules.ShopOdds(_player.Level,cost)}%</color>"));
            _odds.supportRichText = true;
            _boardLimit.text = $"{_player.BoardCount}/{_player.BoardLimit}";
            bool benchWaiting = _player.Bench.Any(c => c != null);
            _boardLimit.color = _player.BoardCount < _player.BoardLimit && benchWaiting ? PixelUi.Danger : Color.white;
            _lockButton.SetLabel(Localization.Get("tft.lock") + (_player.ShopLocked ? " ✓" : ""));
            _rerollButton.SetLabel(Localization.Get("tft.reroll")); // đổi ngôn ngữ giữa ván thì nhãn đổi theo
            _xpButton.SetLabel(Localization.Get("tft.buy_xp"));
            SetActionState(_rerollButton, _shop.CheckReroll()); SetActionState(_xpButton, _shop.CheckBuyXp());
            var lockImage=_lockButton.targetGraphic as Image; if(lockImage!=null) lockImage.color=_player.ShopLocked ? PixelUi.GoldBright : Color.white;
            if(_shopPanel!=null) _shopPanel.color=_shopPanel.sprite!=null ? (_player.ShopLocked ? ShopLockedSkin : Color.white) : _player.ShopLocked ? ShopLockedFlat : ShopFlat;
            for (int i = 0; i < TftRules.ShopSize; i++) RefreshShopCard(i);
            RefreshTraits();
            ApplyTraitFocus(); // Bind vừa trả màu thân tướng về trắng
            RefreshItems();
        }

        private void RefreshTraits()
        {
            for (int i = _traitPanel.childCount - 1; i >= 0; i--)
                if (_traitPanel.GetChild(i).name != "Background") Destroy(_traitPanel.GetChild(i).gameObject);
            var statuses = TraitCounter.Count(_player);
            // Bảng cao vừa số dòng (tối đa tới trên hàng trang bị) thay vì luôn kéo hết cột trái và để trống
            // nửa dưới; chưa có tộc/hệ nào (vòng đầu) thì ẩn hẳn.
            float parentHeight = ((RectTransform)_traitPanel.parent).rect.height;
            _traitLayoutHeight = parentHeight;
            float maxHeight = parentHeight - TraitPanelTop - TraitPanelBottom;
            // Chưa có tộc/hệ (vòng đầu): bảng nhỏ kèm gợi ý thay vì biến mất để lại một khoảng trống lớn góc trái.
            float wanted = statuses.Count == 0 ? 96f : 24f + statuses.Count * 47f;
            _traitPanel.offsetMin = new Vector2(_traitPanel.offsetMin.x, Mathf.Max(TraitPanelBottom, parentHeight - TraitPanelTop - Mathf.Min(maxHeight, wanted)));
            _traitPanel.offsetMax = new Vector2(_traitPanel.offsetMax.x, -TraitPanelTop);
            Transform background = _traitPanel.Find("Background");
            if (background != null) background.gameObject.SetActive(true);
            if (statuses.Count == 0)
            {
                var hint = PixelUi.Label("EmptyHint", _traitPanel, Localization.Language == GameLanguage.Vietnamese
                    ? "Mua tướng để kích hoạt tộc/hệ" : "Buy champions to activate traits", PixelUi.TextRole.Caption, PixelUi.MutedInk);
                hint.rectTransform.Stretch(); hint.rectTransform.offsetMin = new Vector2(14, 8); hint.rectTransform.offsetMax = new Vector2(-14, -8);
            }
            // Panel co theo chiều cao màn, nên bước dòng phải co theo: 12 tộc/hệ × 47 chỉ vừa ở màn cao,
            // màn 2400×1080 (canvas logic 2147×966) thì tràn xuống dưới nền panel.
            float available = _traitPanel.rect.height - 24f;
            float pitch = statuses.Count > 0 && available > 0f ? Mathf.Min(47f, available / statuses.Count) : 47f;
            float rowHeight = Mathf.Max(26f, pitch - 5f);
            for (int i = 0; i < statuses.Count; i++)
            {
                TraitStatus status = statuses[i];
                var row = Ui.Rect("Trait_" + status.Trait.Id, _traitPanel);
                row.Place(0f, 1f, new Vector2(8, -12 - i * pitch), new Vector2(TraitPanelWidth - 16, rowHeight));
                Sprite traitSprite = database != null ? database.TraitIcon(status.Trait.Id) : null;
                int tier = 0;
                for (int t = 0; t < status.Trait.Thresholds.Count; t++) if (status.ActiveThreshold >= status.Trait.Thresholds[t]) tier = t + 1;
                Color tierColor = TierChip[Mathf.Clamp(tier, 0, 3)];
                Ui.Surface("Tier",row,tierColor).rectTransform.Stretch();
                Sprite badge = TftArt.Ui("ui_trait_badge");
                if (badge != null)
                {
                    Color medal = TierMedal[Mathf.Clamp(tier, 0, 3)];
                    var badgeImage = PixelUi.Icon("Badge", row, badge); badgeImage.color = medal;
                    badgeImage.rectTransform.Place(0f, 0.5f, new Vector2(2, 0), new Vector2(40, 40));
                }
                var icon = PixelUi.Icon("Icon", row, traitSprite != null ? traitSprite : TftPlaceholderArt.Trait(status.Trait, tier));
                icon.rectTransform.Place(0f, 0.5f, new Vector2(badge != null ? 10 : 4, 0), new Vector2(badge != null ? 24 : 32, badge != null ? 24 : 32));
                // Tên bên trái, "đếm / mốc kế tiếp" căn phải (đã đạt mốc cuối thì chỉ còn số đếm) – bản cũ nhồi
                // cả "Rừng Thiêng 1 2 ▸ 4" vào một dòng 180 px nên xuống dòng và tràn khỏi bảng.
                Color ink = status.IsActive ? PixelUi.GoldBright : PixelUi.Ink;
                // 18 + best-fit 16–18 giữ cứng: tên tộc/hệ tiếng Việt dài phải co để vừa cột (sàn PixelUi.MinFontSize).
                var label = Ui.Text("Label", row, Localization.Get("trait." + status.Trait.Id), 18, ink, TextAnchor.MiddleLeft);
                label.rectTransform.Place(0f, 0.5f, new Vector2(44, 0), new Vector2(TraitPanelWidth - 16 - 44 - 50, rowHeight));
                label.resizeTextForBestFit = true; label.resizeTextMinSize = PixelUi.MinFontSize; label.resizeTextMaxSize = 18;
                label.verticalOverflow = VerticalWrapMode.Truncate; // Best Fit chỉ co chữ khi bị cắt
                Ui.Emphasize(label); PixelUi.PixelShadow(label);
                int next = status.Trait.Thresholds.FirstOrDefault(t => t > status.Count);
                var count = Ui.Text("Count", row, next > 0 ? $"{status.Count}/{next}" : status.Count.ToString(), PixelUi.Size(PixelUi.TextRole.Caption), ink, TextAnchor.MiddleRight);
                count.rectTransform.Place(1f, 0.5f, new Vector2(-6, 0), new Vector2(48, rowHeight));
                Ui.Emphasize(count); PixelUi.PixelShadow(count);
                var button = row.gameObject.AddComponent<Button>();
                string id = status.Trait.Id;
                button.onClick.AddListener(() => ShowTraitInfo(id));
            }
        }

        private void RefreshItems()
        {
            for (int i = 0; i < TftRules.ItemBenchSize; i++)
            {
                var image = _itemBench.Find("Item_" + i).GetComponent<Image>();
                ItemDef item = _player.ItemBench[i];
                image.sprite = item != null && database != null ? database.ItemIcon(item.Id) : null;
                if (item != null && image.sprite == null) image.sprite = TftPlaceholderArt.Item(item);
                image.color = item != null ? Color.white : new Color(1, 1, 1, TftArt.Ui("ui_item_slot") != null ? 0f : 0.1f);
            }
        }

        public void BeginItemDrag(int slot)
        {
            if (_readOnly || slot < 0 || slot >= _player.ItemBench.Length || _player.ItemBench[slot] == null) return;
            _dragItemSlot = slot;
            _itemGhost.sprite = database != null ? database.ItemIcon(_player.ItemBench[slot].Id) : null;
            if (_itemGhost.sprite == null) _itemGhost.sprite = TftPlaceholderArt.Item(_player.ItemBench[slot]);
            _itemGhost.gameObject.SetActive(true); _combinePreview.gameObject.SetActive(false);
            SetDropHighlights(true);
            _dragHint.gameObject.SetActive(true);
        }

        public void EndItemDrag(int slot, Vector2 screenPosition)
        {
            if (_readOnly) return;
            _dragItemSlot = -1;
            _itemGhost.gameObject.SetActive(false); _combinePreview.gameObject.SetActive(false);
            SetDropHighlights(false);
            _dragHint.gameObject.SetActive(false);
            if (TryPickChampion(screenPosition, PickPaddingTouch, out Location target))
                Execute(EquipCommand(slot, target), () => _shop.Equip(slot, target));
        }

        /// <summary>
        /// Bong bóng né bảng tộc/hệ, hàng trang bị và HUD trận (dựng sau màn chuẩn bị nên tìm lúc cần):
        /// thiếu bước này nó bật ra bên phải và nằm dưới danh sách người chơi.
        /// </summary>
        private void AvoidPanelsWithBubble()
        {
            Transform safe = _hud != null ? _hud.parent : null;
            if (safe == null) return;
            var names = new HashSet<string> { "PlayerList", "TopHud", "TraitPanel", "ItemBench" };
            _bubble.SetObstacles(safe.GetComponentsInChildren<RectTransform>(true).Where(r => names.Contains(r.name)).ToArray());
        }

        private void ShowItemInfo(int slot)
        {
            ItemDef item = slot >= 0 && slot < _player.ItemBench.Length ? _player.ItemBench[slot] : null;
            if (item == null) { _bubble.Hide(); return; }
            var slotRect = (RectTransform)_itemBench.Find("Item_" + slot);
            _bubbleAnchor.position = slotRect.TransformPoint(slotRect.rect.center);
            string recipe = item.IsComponent ? "" : $"\n{Localization.Get("item."+item.RecipeA)} + {Localization.Get("item."+item.RecipeB)}";
            AvoidPanelsWithBubble();
            _bubble.Show(_bubbleAnchor, Localization.Get("item." + item.Id), Localization.Get(item.IsComponent ? "tft.component" : "tft.combined_item"),
                Localization.Get("item." + item.Id + ".description") + recipe);
        }

        /// <summary>Áp lại trạng thái soi tộc/hệ cho mọi tướng (cả tướng mới mua sau khi đã bấm).</summary>
        private void ApplyTraitFocus()
        {
            bool active = _highlightTrait != null;
            foreach (ChampionView view in _views.Values)
                if (view != null) view.SetTraitFocus(active, active && view.Champion.Def.HasTrait(_highlightTrait));
        }

        private void ShowTraitInfo(string id)
        {
            _highlightTrait = _highlightTrait == id ? null : id;
            ApplyTraitFocus();
            // Neo vào đúng dòng vừa bấm (mép phải bảng): bản cũ cộng anchoredPosition của bảng (neo trái-dưới) với một
            // số cố định nên bong bóng bật ra giữa nửa sân địch.
            var row = _traitPanel.Find("Trait_" + id) as RectTransform;
            if (row != null) _bubbleAnchor.position = row.TransformPoint(new Vector3(row.rect.xMax, row.rect.center.y, 0));
            var statuses = TraitCounter.Count(_player);
            int found = statuses.FindIndex(t => t.Trait.Id == id);
            bool vi = Localization.Language == GameLanguage.Vietnamese;
            string meta = found < 0 ? Localization.Get("tft.traits")
                : (vi ? "Mốc " : "Tiers ") + string.Join(" · ", statuses[found].Trait.Thresholds) + (vi ? "  —  đang có " : "  —  you have ") + statuses[found].Count;
            AvoidPanelsWithBubble();
            _bubble.Show(_bubbleAnchor, Localization.Get("trait." + id), meta, Localization.Get("trait." + id + ".description"));
        }

        private void UpsertChampion(ChampionInstance champion, Location location, Vector3 position)
        {
            bool created = false;
            if (!_views.TryGetValue(champion.Uid, out ChampionView view) || view == null)
            {
                var go = new GameObject("Champion_" + champion.Uid, typeof(ChampionView));
                view = go.GetComponent<ChampionView>();
                _views[champion.Uid] = view;
                view.transform.position = position + new Vector3(0, 0, -0.1f);
                created = true;
            }
            view.Bind(champion, location, database != null ? database.FindChampion(champion.Def.Id) : null);
            view.SetSelected(view == _selected);
            view.MoveTo(position + new Vector3(0, 0, -0.1f), !created);
        }

        private void RefreshShopCard(int slot)
        {
            var root = _shopBar.Find("Shop_" + slot);
            var def = _player.Shop[slot];
            var image = root.GetComponent<Image>();
            bool starUp = def != null && _shop.WouldStarUp(slot);
            // Mua thẻ này sẽ gộp sao: viền vàng sáng cả thẻ (UI_ROADMAP S4), không chỉ một ngôi sao nhỏ ở góc.
            PixelUi.TintCard(image, def == null ? Color.clear : starUp ? PixelUi.GoldBright : PixelUi.CostColor(def.Cost), def == null);
            var group = root.GetComponent<CanvasGroup>(); if(group==null) group=root.gameObject.AddComponent<CanvasGroup>();
            ShopError buyError = def == null ? ShopError.Empty : _shop.CheckBuy(slot);
            group.alpha = def == null ? .28f : buyError == ShopError.NotEnoughGold ? .5f : 1f;
            root.Find("StarUp").gameObject.SetActive(starUp);
            var portrait = root.Find("Portrait").GetComponent<Image>();
            var data = def != null && database != null ? database.FindChampion(def.Id) : null;
            portrait.sprite = data != null ? data.idle : null;
            if (def != null && portrait.sprite == null) portrait.sprite = TftPlaceholderArt.Champion(def);
            portrait.color = def != null ? Color.white : new Color(1, 1, 1, 0f);
            root.Find("Name").GetComponent<Text>().text = def == null ? "" : Localization.Get("champ." + def.Id);
            root.Find("Cost").GetComponent<Text>().text = def == null ? "" : Localization.Format("shop_price_short", def.Cost);
            for (int traitIndex = 0; traitIndex < 2; traitIndex++)
            {
                var icon = root.Find("Trait" + traitIndex).GetComponent<Image>();
                icon.sprite = def != null && database != null ? database.TraitIcon(def.TraitIds[traitIndex]) : null;
                if (def != null && icon.sprite == null) icon.sprite = TftPlaceholderArt.Trait(TftCatalog.Default.FindTrait(def.TraitIds[traitIndex]));
                icon.color = def != null ? Color.white : new Color(1, 1, 1, 0f);
            }
        }

        private void Handle(ShopResult result)
        {
            if (_readOnly) return;
            SetToast(result.Ok ? "" : ErrorText(result.Error));
            if (result.Ok) PlayMergeFlights(result);
            Refresh();
            if (!result.Ok) return;
            if (result.CombinedItem != null)
                SetToast(Localization.Get("tft.combined") + ": " + Localization.Get("item." + result.CombinedItem.Id));
            foreach (var starUp in result.StarUps)
                foreach (var view in _views.Values)
                    if (view.Champion.Uid == starUp.Uid)
                    {
                        view.PlayStarUp();
                        SetToast(Localization.Get("champ."+view.Champion.Def.Id) + " " + new string('★',starUp.NewStar));
                        Feel.Merge(_hud,WorldToHud(view.transform.position));
                    }
        }

        private void PlayMergeFlights(ShopResult result)
        {
            if (result.StarUps.Count == 0) return;
            var owned = new HashSet<int>(_player.AllChampions().Select(x => x.Champion.Uid));
            foreach (var starUp in result.StarUps)
            {
                if (!_views.TryGetValue(starUp.Uid,out ChampionView target) || target == null) continue;
                foreach (ChampionView old in _views.Values)
                {
                    if (old == null || owned.Contains(old.Champion.Uid) || old.Champion.Def.Id != target.Champion.Def.Id) continue;
                    var ghost = new GameObject("MergeTrail",typeof(SpriteRenderer));
                    var renderer=ghost.GetComponent<SpriteRenderer>(); renderer.sprite=old.GetComponentInChildren<SpriteRenderer>().sprite; PixelSharp.Apply(renderer); renderer.color=MergeGhost; renderer.sortingOrder=90;
                    ghost.transform.position=old.transform.position; ghost.transform.localScale=old.transform.localScale;
                    StartCoroutine(FlyMerge(ghost,target.transform.position));
                }
            }
        }

        private static IEnumerator FlyMerge(GameObject ghost, Vector3 destination)
        {
            Vector3 start=ghost.transform.position; float elapsed=0;
            while(elapsed<.28f && ghost!=null) { elapsed+=Time.unscaledDeltaTime; float t=Mathf.Clamp01(elapsed/.28f); ghost.transform.position=Vector3.Lerp(start,destination,t*t); ghost.transform.localScale=Vector3.one*Mathf.Lerp(1f,.2f,t); yield return null; }
            if(ghost!=null) Destroy(ghost);
        }

        private static void SetActionState(Button button, ShopError error)
        {
            if (button == null) return;
            var image=button.targetGraphic as Image; if(image!=null) image.color=error == ShopError.None ? PixelUi.ButtonBase : ButtonDisabled;
        }

        private void UpdateCombinePreview(Vector2 screen)
        {
            if (_dragItemSlot < 0 || !TryPickChampion(screen,PickPaddingTouch,out Location target))
            { _combinePreview.gameObject.SetActive(false); return; }
            ItemDef combined=_shop.PreviewCombine(_player.ItemBench[_dragItemSlot],_player.At(target));
            _combinePreview.gameObject.SetActive(combined!=null);
            if(combined==null)return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_hud,screen,HudCamera,out Vector2 local);
            _combinePreview.rectTransform.anchoredPosition=local+new Vector2(58,-22);
            _combinePreview.text="→ " + Localization.Get("item."+combined.Id);
        }

        private void Execute(TftSavedCommand command, Func<ShopResult> action)
        {
            int levelBefore=_player.Level;
            ShopResult result = action();
            Handle(result);
            if (result != null && result.Ok)
            {
                Vector2 center=_shopBar.anchoredPosition;
                if(command.kind=="buy") Feel.Buy(_hud,center);
                else if(command.kind=="reroll") Feel.Reroll(_hud,center);
                else if(command.kind=="xp") { if(_player.Level>levelBefore) Feel.LevelUp(_hud,center); else Feel.Click(); }
                else if(command.kind=="lock") Feel.Freeze(_hud,center,_player.ShopLocked);
                else if(command.kind=="equip") Feel.AbilityShop(_hud,center);
                CommandSucceeded?.Invoke(command);
            }
        }

        /// <summary>
        /// Camera của canvas HUD. Canvas TFT là Screen Space – Camera: đổi toạ độ màn hình với camera null (chỉ
        /// đúng cho Overlay) đặt điểm neo bong bóng, bóng trang bị và hiệu ứng lệch hẳn – bong bóng tướng từng bật
        /// ở góc phải trên, đè lên danh sách người chơi, dù tướng nằm giữa bàn.
        /// </summary>
        private Camera HudCamera
        {
            get
            {
                Canvas canvas = _hud != null ? _hud.GetComponentInParent<Canvas>() : null;
                return canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            }
        }

        private Vector2 WorldToHud(Vector3 world)
        { Vector2 screen=Camera.main.WorldToScreenPoint(world);RectTransformUtility.ScreenPointToLocalPointInRectangle(_hud,screen,HudCamera,out Vector2 local);return local; }

        private static TftSavedCommand EquipCommand(int slot, Location target)
        {
            int[] loc = TftOfflineSave.LocationArgs(target);
            return new TftSavedCommand("equip", slot, loc[0], loc[1], loc[2]);
        }

        /// <summary>Chọn một ô và mở bong bóng thông tin – đường đi thật của chạm/di chuột.</summary>
        public void Select(Location location)
        {
            if (_selected != null) _selected.SetSelected(false);
            _selected = ViewAt(location);
            if (_selected == null) { _bubble.Hide(); return; }
            _selected.SetSelected(true);
            Vector3 screen = Camera.main.WorldToScreenPoint(_selected.transform.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_hud, screen, HudCamera, out Vector2 local);
            _bubbleAnchor.anchoredPosition = local;
            var c = _selected.Champion;
            string stats = $"{c.Star}★ · HP {c.MaxHp} · AD {c.Attack} · AP {c.AbilityPower} · AS {c.AttackSpeed / 100f:0.00}\n" +
                $"ARM {c.Armor} · MR {c.MagicResist} · RNG {c.Def.Range} · MANA {c.ManaStart}/{c.Def.ManaMax}\n" +
                (Localization.Language == GameLanguage.Vietnamese ? "Kỹ năng: " : "Ability: ") + Localization.AbilityName(c.Def.AbilityId);
            string traits = Localization.Get("trait." + c.Def.TraitIds[0]) + " · " + Localization.Get("trait." + c.Def.TraitIds[1]);
            AvoidPanelsWithBubble();
            _bubble.Show(_bubbleAnchor, Localization.Get("champ." + c.Def.Id), traits, stats);
        }

        private bool TryScreenLocation(Vector2 screen, out Location location)
        {
            Vector3 world = Camera.main.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -Camera.main.transform.position.z));
            if (_layout.TryWorldToCell(world, out Cell cell) && TftRules.InHalf(cell))
            {
                location = Location.Board(cell);
                return true;
            }
            // Ô hàng chờ là hình vuông 1×1: nhận cả ô (bản cũ chỉ nhận bán kính 0,42 nên có khe chết giữa các ô).
            float best = float.MaxValue;
            int index = -1;
            for (int i = 0; i < TftRules.BenchSize; i++)
            {
                Vector3 centre = _layout.BenchToWorld(i);
                float dx = Mathf.Abs(world.x - centre.x), dy = Mathf.Abs(world.y - centre.y);
                if (dx <= 0.5f && dy <= 0.55f && dx < best) { best = dx; index = i; }
            }
            location = Location.Bench(index);
            return index >= 0;
        }

        private void SetDropHighlights(bool active)
        {
            Transform tiles = transform.Find("Tiles");
            Transform bench = transform.Find("Bench");
            if (tiles != null)
                for (int r = 0; r < TftRules.HalfRows; r++) for (int c = 0; c < TftRules.BoardCols; c++)
                    Tint(tiles.Find($"Cell_{c}_{r}"), active, Location.Board(new Cell(c, r)));
            if (bench != null) for (int i = 0; i < TftRules.BenchSize; i++) Tint(bench.Find("Bench_" + i), active, Location.Bench(i));
        }

        private ChampionView ViewAt(Location location)
        {
            ChampionInstance champion = _player != null ? _player.At(location) : null;
            return champion != null && _views.TryGetValue(champion.Uid, out ChampionView view) ? view : null;
        }

        /// <summary>Bắt đầu kéo một tướng – đường đi thật của chuột/chạm, cũng dùng để dựng ảnh nghiệm thu.</summary>
        public void BeginChampionDrag(Location origin)
        {
            _dragFrom = origin;
            _draggingChampion = true;
            _bubble.Hide();
            ChampionView view = ViewAt(origin);
            if (view != null) view.SetDragVisual(true);
            int value = _shop.SellValue(origin);
            _sellZoneLabel.text = Localization.Format("sell", value);
            _sellZone.gameObject.SetActive(true);
            _sellZone.SetAsLastSibling(); // trên các thẻ tướng, nếu không chữ "Bán" nằm khuất sau thẻ
            _dragHint.gameObject.SetActive(true);
            SetDropHighlights(true);
        }

        private void EndChampionDrag(Location origin, Vector2 screen)
        {
            ChampionView view = ViewAt(origin);
            if (view != null) view.SetDragVisual(false);
            bool overSell = IsOverSellZone(screen);
            bool sameCell = false;
            ShopError error = ShopError.InvalidSlot;
            ShopResult result = null;
            if (overSell)
            {
                error = _shop.CheckSell(origin);
                if (error == ShopError.None) result = _shop.Sell(origin);
            }
            else if (TryScreenLocation(screen, out Location target))
            {
                if (target.Equals(origin)) sameCell = true;
                else
                {
                    error = _shop.CheckMove(origin, target);
                    if (error == ShopError.None) result = _shop.Move(origin, target);
                }
            }
            SetDropHighlights(false);
            _sellZone.gameObject.SetActive(false);
            _dragHint.gameObject.SetActive(false);
            _dragFrom = null;
            _draggingChampion = false;
            if (result != null)
            {
                Handle(result);
                if (result.Ok)
                {
                    int[] from = TftOfflineSave.LocationArgs(origin);
                    if (overSell) CommandSucceeded?.Invoke(new TftSavedCommand("sell", from));
                    else if (TryScreenLocation(screen, out Location destination))
                    {
                        int[] to = TftOfflineSave.LocationArgs(destination);
                        CommandSucceeded?.Invoke(new TftSavedCommand("move", from[0],from[1],from[2],to[0],to[1],to[2]));
                    }
                    if(overSell) Feel.Sell(_hud,WorldToHud(LocationWorld(origin)),Vfx.PosIn(_hud,_gold.rectTransform));
                    else Feel.Click();
                }
            }
            else
            {
                if (view != null) view.MoveTo(LocationWorld(origin), true);
                // Thả lại đúng ô cũ (ngón/chuột trượt nhẹ, hoặc giữ lâu rồi nhả) = chạm: chọn tướng, không báo lỗi.
                if (sameCell) Select(origin);
                else SetToast(ErrorText(error));
            }
        }

        private Vector3 LocationWorld(Location location) => location.Kind == LocationKind.Board
            ? _layout.CellToWorld(location.Cell) + new Vector3(0, 0, -0.1f)
            : _layout.BenchToWorld(location.Index) + new Vector3(0, 0, -0.1f);

        private Vector3 ScreenToWorld(Vector2 screen)
        {
            Camera camera = Camera.main;
            return camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -camera.transform.position.z));
        }

        private bool IsOverSellZone(Vector2 screen)
        {
            Canvas canvas = _sellZone.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            return RectTransformUtility.RectangleContainsScreenPoint(_sellZone, screen, camera);
        }

        private void UpdateSellZone(Vector2 screen)
        {
            bool hovered = IsOverSellZone(screen);
            _sellZoneImage.color = hovered ? SellHover : SellIdle;
        }

        private void UpdateDragHint(Vector2 screen)
        {
            ShopError error = ShopError.InvalidSlot;
            if (_draggingChampion && IsOverSellZone(screen)) error = _shop.CheckSell(_dragFrom.Value);
            else if (_dragItemSlot >= 0)
                error = TryPickChampion(screen, PickPaddingTouch, out Location itemTarget) ? _shop.CheckEquip(_dragItemSlot, itemTarget) : ShopError.Empty;
            else if (TryScreenLocation(screen, out Location target))
                error = _shop.CheckMove(_dragFrom.Value, target);
            _dragHint.text = error == ShopError.None ? "" : ErrorText(error);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_hud, screen, HudCamera, out Vector2 local);
            _dragHint.rectTransform.anchoredPosition = local + new Vector2(28, 24);
        }

        private void SetToast(string message)
        {
            _toast.text = message;
            _toast.color = new Color(PixelUi.Danger.r, PixelUi.Danger.g, PixelUi.Danger.b, string.IsNullOrEmpty(message) ? 0f : 1f);
            _toastUntil = Time.unscaledTime + 1.8f;
        }

        private void UpdateToast()
        {
            if (_toast == null || string.IsNullOrEmpty(_toast.text)) return;
            float remaining = _toastUntil - Time.unscaledTime;
            Color color = _toast.color;
            color.a = Mathf.Clamp01(remaining / 0.35f);
            _toast.color = color;
            if (remaining <= 0f) _toast.text = "";
        }

        private void Tint(Transform target, bool active, Location targetLocation)
        {
            if (target == null) return;
            var renderer = target.GetComponent<SpriteRenderer>();
            if (!_tileColors.ContainsKey(renderer)) _tileColors[renderer] = renderer.color;
            if (!active) { renderer.color = _tileColors[renderer]; return; }
            ShopError error;
            bool occupied = _player.At(targetLocation) != null;
            if (_dragItemSlot >= 0) error = occupied ? _shop.CheckEquip(_dragItemSlot, targetLocation) : ShopError.Empty;
            else error = _dragFrom.HasValue ? _shop.CheckMove(_dragFrom.Value, targetLocation) : ShopError.InvalidSlot;
            // Ô không thả được chỉ tối đi chứ không tô đỏ: kéo trang bị thì mọi ô trống đều "sai", cả sân lẫn hàng chờ
            // đỏ rực che mất chỗ đúng. Lý do cụ thể đã có ở dòng gợi ý bám theo con trỏ (UpdateDragHint).
            Color baseColor = _tileColors[renderer];
            renderer.color = error == ShopError.None
                ? (occupied ? DragOccupied : DragValid)
                : new Color(baseColor.r * .55f, baseColor.g * .55f, baseColor.b * .6f, baseColor.a);
        }

        private static string ErrorText(ShopError error)
        {
            switch (error)
            {
                case ShopError.NotEnoughGold: return Localization.Get("tft.error.gold");
                case ShopError.BenchFull: return Localization.Get("tft.error.bench_full");
                case ShopError.BoardFull: return Localization.Get("tft.error.board_full");
                case ShopError.ItemSlotsFull: return Localization.Get("tft.error.items_full");
                case ShopError.MaxLevel: return Localization.Get("tft.error.max_level");
                case ShopError.NotPrepPhase: return Localization.Get("tft.error.not_prep");
                case ShopError.Empty: return Localization.Get("tft.error.empty");
                case ShopError.InvalidSlot: return Localization.Get("tft.error.invalid");
                default: return error.ToString();
            }
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }
}
