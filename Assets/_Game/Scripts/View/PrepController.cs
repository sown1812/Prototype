using System;
using Game.Data;
using Game.Logic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Game.View
{
    /// <summary>
    /// Pha chuẩn bị. Bấm quân shop → bấm ô trống để mua; bấm 2 ô bàn để đổi chỗ; chọn quân rồi bấm Bán.
    /// Chỉ gọi IShopActions / đọc PlayerState, không tự tính luật.
    /// </summary>
    public sealed class PrepController : MonoBehaviour
    {
        private const float SlotSpacing = 218f;
        // Compact (phone) layout: team row hangs from the top, shop row stands on the action bar.
        private const float CompactTeamSpacing = 196f;
        private const float CompactTeamScale = 0.9f;
        private const float CompactShopSpacing = 150f;
        private const float CompactFoodSpacing = 138f;
        private const float CompactShopScale = 0.88f;
        private const float CompactShopCenterY = 216f;
        // Portrait layout (900 wide): team row under the HUD stack; pets, then food + details, then a two-tier action bar.
        private const float PortraitTeamSpacing = 174f;
        private const float PortraitScale = 0.86f;
        private const float PortraitBoardY = -452f;
        private const float PortraitShopSpacing = 186f;
        private const float PortraitShopY = 542f;
        private const float PortraitFoodY = 288f;
        private const float PortraitFoodSpacing = 132f;
        private const float PortraitFooterHeight = 164f;
        /// <summary>Ô trống trong suốt để thấy nền; có quân thì thành thẻ giấy đặc.</summary>
        public static readonly Color EmptySlotColor = new Color(1f, 1f, 1f, 0.16f);

        public event Action ReadyRequested;

        private IShopActions _shop;
        private bool _actionsEnabled = true;
        private bool _ready;
        private bool _readyPending;
        private Button _readyButton;
        private UnitDatabase _db;
        private AbilityRegistry _abilities;
        private HudView _hud;
        private float _timeLeft;
        private UiSkin _skin;

        private RectTransform _root;
        private readonly Image[] _boardSlots = new Image[GameRules.BoardSize];
        private readonly UnitView[] _boardUnits = new UnitView[GameRules.BoardSize];
        private readonly Image[] _shopSlots = new Image[GameRules.ShopSize];
        private readonly UnitView[] _shopUnits = new UnitView[GameRules.ShopSize];
        private readonly Text[] _boardEmpty = new Text[GameRules.BoardSize];
        private readonly Text[] _shopEmpty = new Text[GameRules.ShopSize];
        private readonly Image[] _foodSlots = new Image[GameRules.FoodShopSize];
        private readonly FoodView[] _foodViews = new FoodView[GameRules.FoodShopSize];
        private readonly Text[] _foodEmpty = new Text[GameRules.FoodShopSize];
        private Button _sellButton;
        private Button _freezeButton;
        private Button _rerollButton;
        private Text _info;
        private Text _infoTitle;
        private Text _infoMeta;
        private Text _message;
        private Image _errorSurface;
        private Text _hint;
        private ShopResult _lastError;
        private float _messageTime;
        private Color _slotColor;
        private bool _compact;
        private bool _portrait;

        private DragOrigin _dragOrigin;
        private int _dragIndex = -1;
        private RectTransform _dragGhost;
        private CanvasGroup _dragSource;
        private float _ignoreClicksUntil;
        private bool IgnoreClick => _dragIndex >= 0 || Time.unscaledTime < _ignoreClicksUntil;

        private int _selectedShop = -1;
        private int _selectedBoard = -1;
        private int _selectedFood = -1;

        private IShopActions Shop => _shop;
        private PlayerState Player => _shop.State;
        /// <summary>Chỉ đọc – cho hướng dẫn theo dõi người chơi đã làm tới đâu.</summary>
        public PlayerState State => _shop?.State;
        public int SelectedShop => _selectedShop;

        public static PrepController Create(RectTransform parent, IShopActions shop, UnitDatabase db, AbilityRegistry abilities,
            HudView hud, UiSkin skin)
        {
            var root = Ui.Rect("Prep", parent).Stretch();

            var c = root.gameObject.AddComponent<PrepController>();
            c._root = root;
            c._shop = shop;
            c._db = db;
            c._abilities = abilities;
            c._hud = hud;
            c._skin = skin;
            c.Build(skin);
            return c;
        }

        private static void PlaceCentered(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, float scale)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            rt.localScale = new Vector3(scale, scale, 1);
        }

        private static void PlaceSpan(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        /// <summary>Tâm ô theo toạ độ của _root – đúng với mọi kiểu neo (desktop neo giữa, phone neo cạnh).</summary>
        private Vector2 Center(Image slot) => Vfx.PosIn(_root, slot.rectTransform);

        private void Build(UiSkin skin)
        {
            _portrait = ScreenLayout.Portrait;
            _compact = ScreenLayout.Compact || _portrait;
            bool portrait = _portrait;
            bool compact = _compact && !portrait;
            var background = Ui.Background("Background", _root, skin != null ? skin.prepBackground : null, new Color(0.32f, 0.55f, 0.36f));
            FullBleed.Apply(background.rectTransform);
            var shade = Ui.Image("BackdropShade", _root, new Color(0.08f, 0.17f, 0.19f, 0.28f));
            shade.rectTransform.Stretch();
            FullBleed.Apply(shade.rectTransform);
            shade.raycastTarget = false;

            _slotColor = Ui.Paper;

            // Nhãn trên nền ảnh dùng viên nền tối để luôn đọc được, không phụ thuộc vùng sáng/tối của ảnh.
            float rowEdge = portrait ? 2 * PortraitTeamSpacing + 84 : compact ? 2 * CompactTeamSpacing + 88 : 2 * SlotSpacing + 98;
            var teamLabel = Ui.Plate("TeamLabel", _root, () => Localization.Get("team"), _compact ? 24 : 28);
            var front = Ui.Plate("FrontLine", _root, () => Localization.Get("front"), _compact ? 18 : 20);
            if (portrait)
            {
                Ui.PlateRect(teamLabel).Place(0.5f, 1, new Vector2(-rowEdge, -306), Vector2.zero);
                Ui.PlateRect(front).Place(0.5f, 1, new Vector2(rowEdge, -306), Vector2.zero);
            }
            else if (compact)
            {
                Ui.PlateRect(teamLabel).Place(0.5f, 1, new Vector2(-rowEdge, -170), Vector2.zero);
                Ui.PlateRect(front).Place(0.5f, 1, new Vector2(rowEdge, -170), Vector2.zero);
            }
            else
            {
                Ui.PlateRect(teamLabel).Place(0.5f, 0.5f, new Vector2(-rowEdge, 268), Vector2.zero);
                Ui.PlateRect(front).Place(0.5f, 0.5f, new Vector2(rowEdge, 268), Vector2.zero);
            }
            Ui.PlateRect(teamLabel).pivot = new Vector2(0, 0.5f);
            Ui.PlateRect(front).pivot = new Vector2(1, 0.5f);

            for (int i = 0; i < GameRules.BoardSize; i++)
            {
                int index = i;
                // Index 0 = con đứng đầu, hiển thị bên phải cùng giống Super Auto Pets.
                var pos = new Vector2((2 - i) * SlotSpacing, 105);
                var slot = Ui.Surface("Board" + i, _root, EmptySlotColor);
                var rim = slot.gameObject.AddComponent<Outline>();
                rim.effectColor = new Color(1, 1, 1, 0.5f);
                rim.effectDistance = new Vector2(2, -2);
                if (portrait) PlaceCentered(slot.rectTransform, new Vector2(0.5f, 1), new Vector2((2 - i) * PortraitTeamSpacing, PortraitBoardY), new Vector2(196, 250), PortraitScale);
                else if (compact) PlaceCentered(slot.rectTransform, new Vector2(0.5f, 1), new Vector2((2 - i) * CompactTeamSpacing, -302), new Vector2(196, 250), CompactTeamScale);
                else slot.rectTransform.Place(0.5f, 0.5f, pos, new Vector2(196, 250));
                var btn = slot.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => OnBoardClicked(index));
                _boardSlots[i] = slot;
                BindDrag(slot, DragOrigin.Board, index);
                slot.gameObject.AddComponent<PrepDropTarget>().Configure(() => DropOnBoard(index));
                _boardEmpty[i] = Ui.LocalizedText("Empty", slot.transform, "empty", 21, new Color(1, 1, 1, 0.92f));
                Ui.Outline(_boardEmpty[i]);
                _boardEmpty[i].rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(170, 38));
                _boardUnits[i] = UnitView.Create(slot.transform, skin);
                _boardUnits[i].Rect.Place(0.5f, 0.5f, new Vector2(0, 8), new Vector2(UnitView.Size, UnitView.Size));
            }

            // Compact shop row: 5 pets from x=24, food after a 22px gap, details fill the remaining width.
            float shopRight = 24 + 4 * CompactShopSpacing + 160 * CompactShopScale;
            float foodLeft = shopRight + 22;
            float detailsLeft = foodLeft + CompactFoodSpacing + 144 * CompactShopScale + 22;
            float labelY = CompactShopCenterY + 116 * CompactShopScale + 4;
            int labelSize = _compact ? 18 : 22;
            var shopLabel = Ui.Plate("ShopLabel", _root, () => Localization.Get("shop") + "  ·  " + Localization.Format("cost", GameRules.UnitCost), labelSize);
            var foodLabel = Ui.Plate("FoodLabel", _root, () => Localization.Get("food"), labelSize);
            var details = Ui.Plate("DetailsLabel", _root, () => Localization.Get("selection"), labelSize);
            // Portrait: food cards on the left, details panel fills the rest of that row.
            float portraitFoodLeft = 12;
            float portraitDetailsLeft = portraitFoodLeft + PortraitFoodSpacing + 144 * PortraitScale + 14;
            float portraitHalf = 116 * PortraitScale;
            if (portrait)
            {
                Ui.PlateRect(shopLabel).Place(0, 0, new Vector2(12, PortraitShopY + portraitHalf + 8), Vector2.zero);
                Ui.PlateRect(foodLabel).Place(0, 0, new Vector2(portraitFoodLeft, PortraitFoodY + portraitHalf + 8), Vector2.zero);
                Ui.PlateRect(details).Place(0, 0, new Vector2(portraitDetailsLeft, PortraitFoodY + portraitHalf + 8), Vector2.zero);
            }
            else if (compact)
            {
                Ui.PlateRect(shopLabel).Place(0, 0, new Vector2(24, labelY), Vector2.zero);
                Ui.PlateRect(foodLabel).Place(0, 0, new Vector2(foodLeft, labelY), Vector2.zero);
                Ui.PlateRect(details).Place(0, 0, new Vector2(detailsLeft, labelY), Vector2.zero);
            }
            else
            {
                Ui.PlateRect(shopLabel).Place(0, 0.5f, new Vector2(52, -72), Vector2.zero);
                Ui.PlateRect(foodLabel).Place(0, 0.5f, new Vector2(942, -72), Vector2.zero);
                Ui.PlateRect(details).Place(1, 0.5f, new Vector2(-56 - 584, -72), Vector2.zero);
                Ui.PlateRect(details).pivot = new Vector2(0, 0.5f);
            }

            for (int i = 0; i < GameRules.ShopSize; i++)
            {
                int index = i;
                var pos = new Vector2(52 + i * 176, -210);
                var slot = Ui.Surface("Shop" + i, _root, Ui.Paper);
                Ui.Elevate(slot);
                if (portrait) PlaceCentered(slot.rectTransform, new Vector2(0.5f, 0),
                    new Vector2((i - 2) * PortraitShopSpacing, PortraitShopY), new Vector2(160, 232), PortraitScale);
                else if (compact) PlaceCentered(slot.rectTransform, Vector2.zero,
                    new Vector2(24 + 80 * CompactShopScale + i * CompactShopSpacing, CompactShopCenterY), new Vector2(160, 232), CompactShopScale);
                else slot.rectTransform.Place(0, 0.5f, pos, new Vector2(160, 232));
                var btn = slot.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => OnShopClicked(index));
                _shopSlots[i] = slot;
                BindDrag(slot, DragOrigin.Shop, index);
                _shopEmpty[i] = Ui.LocalizedText("Empty", slot.transform, "empty", 21, new Color(1, 1, 1, 0.92f));
                Ui.Outline(_shopEmpty[i]);
                _shopEmpty[i].rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(170, 38));
                _shopUnits[i] = UnitView.Create(slot.transform, skin);
                _shopUnits[i].Rect.Place(0.5f, 0.5f, Vector2.zero, new Vector2(UnitView.Size, UnitView.Size));
            }

            for (int i = 0; i < GameRules.FoodShopSize; i++)
            {
                int index = i;
                var slot = Ui.Surface("Food" + i, _root, Ui.Paper);
                Ui.Elevate(slot);
                if (portrait) PlaceCentered(slot.rectTransform, Vector2.zero,
                    new Vector2(portraitFoodLeft + 72 * PortraitScale + i * PortraitFoodSpacing, PortraitFoodY), new Vector2(144, 232), PortraitScale);
                else if (compact) PlaceCentered(slot.rectTransform, Vector2.zero,
                    new Vector2(foodLeft + 72 * CompactShopScale + i * CompactFoodSpacing, CompactShopCenterY), new Vector2(144, 232), CompactShopScale);
                else slot.rectTransform.Place(0, 0.5f, new Vector2(942 + i * 160, -210), new Vector2(144, 232));
                var button = slot.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => OnFoodClicked(index));
                _foodSlots[i] = slot;
                BindDrag(slot, DragOrigin.Food, index);
                _foodEmpty[i] = Ui.LocalizedText("Empty", slot.transform, "empty", 19, new Color(1, 1, 1, 0.92f));
                Ui.Outline(_foodEmpty[i]);
                _foodEmpty[i].rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(138, 32));
                _foodViews[i] = FoodView.Create(slot.transform);
            }

            var btnSprite = skin != null ? skin.button : null;
            var footer = Ui.Surface("ActionBar", _root, Ui.Paper);
            Ui.Elevate(footer, 6f);
            footer.rectTransform.anchorMin = new Vector2(0, 0);
            footer.rectTransform.anchorMax = new Vector2(1, 0);
            footer.rectTransform.pivot = new Vector2(0.5f, 0);
            footer.rectTransform.sizeDelta = portrait ? new Vector2(-16, PortraitFooterHeight) : compact ? new Vector2(-16, 96) : new Vector2(-64, 132);
            footer.rectTransform.anchoredPosition = new Vector2(0, _compact ? 8 : 32);
            _hint = Ui.Text("Help", footer.transform, "", _compact ? 21 : 22, Ui.Muted, TextAnchor.MiddleLeft);
            // Portrait: hint/error on the upper tier, three buttons share the lower tier.
            if (portrait) PlaceSpan(_hint.rectTransform, Vector2.zero, Vector2.one, new Vector2(20, 92), new Vector2(-20, -6));
            else if (compact) PlaceSpan(_hint.rectTransform, Vector2.zero, Vector2.one, new Vector2(20, 6), new Vector2(-712, -6));
            else _hint.rectTransform.Place(0, 0.5f, new Vector2(28, 0), new Vector2(960, 88));
            LocalizedLabel.Bind(_hint, () => Localization.Get(_selectedFood >= 0 ? "feed_hint" : "prep_hint"));
            _rerollButton = Ui.Button("Reroll", footer.transform, "", Ui.Secondary, OnReroll, btnSprite);
            Ui.Localize(_rerollButton, () => Localization.Format("reroll", GameRules.RerollCost));
            if (portrait) ((RectTransform)_rerollButton.transform).Place(0, 0, new Vector2(14, 10), new Vector2(270, 76));
            else if (compact) ((RectTransform)_rerollButton.transform).Place(1, 0.5f, new Vector2(-244, 0), new Vector2(230, 80));
            else ((RectTransform)_rerollButton.transform).Place(1, 0.5f, new Vector2(-298, 0), new Vector2(248, 78));

            _sellButton = Ui.Button("Sell", footer.transform, "", new Color(0.68f, 0.27f, 0.22f), OnSell, btnSprite);
            _sellButton.gameObject.AddComponent<PrepDropTarget>().Configure(DropOnSell);
            Ui.Localize(_sellButton, () => Localization.Format("sell", GameRules.SellValue));
            if (portrait) ((RectTransform)_sellButton.transform).Place(0.5f, 0, new Vector2(0, 10), new Vector2(260, 76));
            else if (compact) ((RectTransform)_sellButton.transform).Place(1, 0.5f, new Vector2(-486, 0), new Vector2(210, 80));
            else ((RectTransform)_sellButton.transform).Place(1, 0.5f, new Vector2(-566, 0), new Vector2(240, 78));

            // Cùng vị trí với nút Bán: Bán hiện khi chọn quân trên bàn, Đóng băng hiện khi chọn quân shop.
            _freezeButton = Ui.Button("Freeze", footer.transform, "", Ui.Secondary, OnFreeze, btnSprite);
            if (portrait) ((RectTransform)_freezeButton.transform).Place(0.5f, 0, new Vector2(0, 10), new Vector2(260, 76));
            else if (compact) ((RectTransform)_freezeButton.transform).Place(1, 0.5f, new Vector2(-486, 0), new Vector2(210, 80));
            else ((RectTransform)_freezeButton.transform).Place(1, 0.5f, new Vector2(-566, 0), new Vector2(240, 78));

            _readyButton = Ui.Button("Ready", footer.transform, "", Ui.Accent, () => RequestReady(), btnSprite);
            Ui.Localize(_readyButton, () => Localization.Get(_readyPending ? "sending_ready" : _ready ? "cancel_ready" : "ready"));
            if (portrait) ((RectTransform)_readyButton.transform).Place(1, 0, new Vector2(-14, 10), new Vector2(270, 76));
            else if (compact) ((RectTransform)_readyButton.transform).Place(1, 0.5f, new Vector2(-12, 0), new Vector2(220, 80));
            else ((RectTransform)_readyButton.transform).Place(1, 0.5f, new Vector2(-22, 0), new Vector2(256, 78));

            var infoPanel = Ui.Surface("UnitDetails", _root, Ui.Paper);
            Ui.Elevate(infoPanel);
            if (portrait)
                PlaceSpan(infoPanel.rectTransform, Vector2.zero, new Vector2(1, 0),
                    new Vector2(portraitDetailsLeft, PortraitFoodY - portraitHalf), new Vector2(-12, PortraitFoodY + portraitHalf));
            else if (compact)
            {
                float half = 116 * CompactShopScale;
                PlaceSpan(infoPanel.rectTransform, Vector2.zero, new Vector2(1, 0),
                    new Vector2(detailsLeft, CompactShopCenterY - half), new Vector2(-24, CompactShopCenterY + half));
            }
            else infoPanel.rectTransform.Place(1, 0.5f, new Vector2(-56, -210), new Vector2(584, 232));
            _infoTitle = Ui.Text("Name", infoPanel.transform, "", 30, Ui.Dark, TextAnchor.MiddleLeft);
            if (_compact) PlaceSpan(_infoTitle.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(20, -52), new Vector2(-150, -10));
            else _infoTitle.rectTransform.Place(0, 1, new Vector2(28, -22), new Vector2(528, 44));
            Ui.Emphasize(_infoTitle);
            _infoMeta = Ui.Text("Meta", infoPanel.transform, "", _compact ? 18 : 19, Ui.Muted, _compact ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            if (_compact) _infoMeta.rectTransform.Place(1, 1, new Vector2(-20, -12), new Vector2(130, 38));
            else _infoMeta.rectTransform.Place(0, 1, new Vector2(28, -70), new Vector2(528, 30));
            _info = Ui.Text("Info", infoPanel.transform, "", 23, Ui.Dark, TextAnchor.UpperLeft);
            if (_compact) PlaceSpan(_info.rectTransform, Vector2.zero, Vector2.one, new Vector2(20, 10), new Vector2(-20, -58));
            else _info.rectTransform.Place(0, 1, new Vector2(28, -110), new Vector2(528, 104));

            // Lỗi thao tác thay chỗ dòng gợi ý trong thanh dưới – không đè lên shop hay thẻ quân.
            _errorSurface = Ui.Surface("ShopErrorSurface", footer.transform, new Color(0.99f, 0.88f, 0.84f));
            if (portrait) PlaceSpan(_errorSurface.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 94), new Vector2(-10, -8));
            else if (compact) PlaceSpan(_errorSurface.rectTransform, Vector2.zero, Vector2.one, new Vector2(10, 10), new Vector2(-702, -10));
            else _errorSurface.rectTransform.Place(0, 0.5f, new Vector2(16, 0), new Vector2(984, 76));
            _errorSurface.raycastTarget = false;
            _errorSurface.gameObject.SetActive(false);
            _message = Ui.Text("Message", _errorSurface.transform, "", 22, new Color(0.66f, 0.18f, 0.19f), TextAnchor.MiddleLeft);
            PlaceSpan(_message.rectTransform, Vector2.zero, Vector2.one, new Vector2(16, 4), new Vector2(-16, -4));
            Ui.Emphasize(_message);
        }

        public void Show(float timeLeft = -1, bool ready = false)
        {
            gameObject.SetActive(true);
            Feel.PrepMusic();
            _timeLeft = timeLeft;
            _ready = ready;
            _readyPending = false;
            _actionsEnabled = true;
            _messageTime = 0; _message.text = "";
            if (_errorSurface != null) _errorSurface.gameObject.SetActive(false);
            ClearSelection();
            Refresh();
            ShowActivations();
        }

        public void Hide()
        {
            EndDrag();
            foreach (var text in GetComponentsInChildren<FloatingText>(true)) Destroy(text.gameObject);
            Fx.Clear(_root);
            gameObject.SetActive(false);
        }

        public void SyncServer(float timeLeft, bool ready, bool allowActions)
        {
            _timeLeft = timeLeft;
            _ready = ready;
            _readyPending = false;
            _actionsEnabled = allowActions;
            if (!allowActions) EndDrag();
            Refresh();
        }

        public void SetDisplayedTime(float seconds)
        {
            _timeLeft = seconds;
            _hud.Refresh(Player, seconds);
        }

        public void ShowServerError(ShopResult result) => ShowError(result);

        private void OnEnable() => Localization.Changed += RefreshLanguage;
        private void OnDisable() { Localization.Changed -= RefreshLanguage; EndDrag(); }
        private void RefreshLanguage()
        {
            if (_shop == null || _info == null) return;
            Refresh();
            if (_messageTime > 0) _message.text = ErrorText(_lastError);
        }

        private void Update()
        {
            if (_shop == null) return;
            _hud.Refresh(Player, _timeLeft);

            if (_messageTime > 0)
            {
                _messageTime -= Time.deltaTime;
                if (_messageTime <= 0) { _message.text = ""; if (_errorSurface != null) _errorSurface.gameObject.SetActive(false); }
            }
            _hint.enabled = string.IsNullOrEmpty(_message.text);
        }

        private void RequestReady()
        {
            if (!_actionsEnabled || _readyPending) return;
            EndDrag();
            ClearSelection();
            _readyPending = true;
            _readyButton.interactable = false;
            _readyButton.SetLabel(Localization.Get("sending_ready"));
            Feel.Ready();
            ReadyRequested?.Invoke();
        }

        private void BindDrag(Image slot, DragOrigin origin, int index)
        {
            slot.gameObject.AddComponent<PrepDragSource>().Configure(
                e => BeginDrag(origin, index, slot, e), UpdateDrag, EndDrag);
        }

        private void BeginDrag(DragOrigin origin, int index, Image slot, PointerEventData pointer)
        {
            if (!_actionsEnabled || _dragIndex >= 0) return;
            UnitDef def = origin == DragOrigin.Shop ? Player.Shop[index] : origin == DragOrigin.Board ? Player.Board[index]?.Def : null;
            if (origin == DragOrigin.Food ? Player.FoodShop[index] == null : def == null) return;
            ClearSelection();
            _ignoreClicksUntil = 0;
            _dragOrigin = origin;
            _dragIndex = index;
            if (origin == DragOrigin.Shop) _selectedShop = index;
            else if (origin == DragOrigin.Board) _selectedBoard = index;
            else _selectedFood = index;
            Refresh();
            _dragSource = slot.GetComponent<CanvasGroup>();
            if (_dragSource == null) _dragSource = slot.gameObject.AddComponent<CanvasGroup>();
            _dragSource.alpha = 0.4f;
            _dragGhost = Ui.Rect("DragPreview", _root);
            _dragGhost.sizeDelta = new Vector2(UnitView.Size, 232);
            float ghostScale = _portrait ? PortraitScale : CompactTeamScale;
            if (_compact) _dragGhost.localScale = new Vector3(ghostScale, ghostScale, 1);
            var group = _dragGhost.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            if (origin == DragOrigin.Food) FoodView.Create(_dragGhost).Set(Player.FoodShop[index], _skin, false);
            else
            {
                var preview = UnitView.Create(_dragGhost, _skin);
                var unit = origin == DragOrigin.Board ? Player.Board[index] : null;
                preview.Set(def, unit?.Attack ?? def.Attack, unit?.Health ?? def.Health, _db.Find(def.Id));
                if (unit != null) preview.SetLevel(unit.Level, unit.Exp);
            }
            _dragGhost.SetAsLastSibling();
            UpdateDrag(pointer);
        }

        private void UpdateDrag(PointerEventData pointer)
        {
            if (_dragGhost == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, pointer.position, pointer.pressEventCamera, out var local))
                _dragGhost.anchoredPosition = local;
        }

        private void DropOnBoard(int index)
        {
            if (_dragIndex < 0 || !_actionsEnabled) return;
            // Reuse the click path, which delegates all validation and mutations to ShopLogic.
            int source = _dragIndex;
            _dragIndex = -1;
            if (_dragOrigin == DragOrigin.Board) _selectedBoard = source;
            OnBoardClicked(index);
            EndDrag();
        }

        private void DropOnSell()
        {
            if (_dragIndex < 0 || _dragOrigin != DragOrigin.Board || !_actionsEnabled) return;
            _selectedBoard = _dragIndex;
            _dragIndex = -1;
            OnSell();
            EndDrag();
        }

        private void EndDrag()
        {
            bool hadDrag = _dragGhost != null || _dragIndex >= 0;
            if (_dragGhost != null) Destroy(_dragGhost.gameObject);
            _dragGhost = null;
            if (_dragSource != null) _dragSource.alpha = 1;
            _dragSource = null;
            _dragIndex = -1;
            if (!hadDrag) return;
            _ignoreClicksUntil = Time.unscaledTime + 0.1f;
            ClearSelection();
            if (_shop != null && _info != null) Refresh();
        }

        private void OnShopClicked(int index)
        {
            if (IgnoreClick || !_actionsEnabled) return;
            if (Player.Shop[index] == null) return;
            _selectedBoard = -1;
            _selectedFood = -1;
            _selectedShop = _selectedShop == index ? -1 : index;
            Refresh();
        }

        private void OnBoardClicked(int index)
        {
            if (IgnoreClick || !_actionsEnabled) return;
            if (_selectedFood >= 0)
            {
                var result = Shop.BuyFood(_selectedFood, index);
                if (result == ShopResult.Ok)
                {
                    Feel.Food(_root, Center(_boardSlots[index]));
                    ClearSelection();
                    ShowActivations();
                    Refresh();
                    _boardUnits[index].Pop();
                }
                else ShowError(result);
            }
            else if (_selectedShop >= 0)
            {
                int shopIndex = _selectedShop;
                bool merging = Player.Board[index] != null;
                var result = Shop.Buy(shopIndex, index);
                if (result == ShopResult.Ok)
                {
                    var slotPos = Center(_boardSlots[index]);
                    if (merging) Feel.Merge(_root, slotPos);
                    else Feel.Buy(_root, slotPos);
                    ClearSelection();
                    Refresh();
                    _boardUnits[index].Arrive();
                    ShowActivations();
                }
                else ShowError(result);
            }
            else if (_selectedBoard >= 0)
            {
                if (_selectedBoard != index)
                {
                    var a = Player.Board[_selectedBoard];
                    var b = Player.Board[index];
                    bool merging = a != null && b != null && a.Def.Id == b.Def.Id;
                    var result = Shop.MoveOrMerge(_selectedBoard, index);
                    if (result == ShopResult.Ok)
                    {
                        if (merging) Feel.Merge(_root, Center(_boardSlots[index]));
                        else Feel.Click();
                        ShowActivations();
                    }
                    else ShowError(result);
                }
                ClearSelection();
            }
            else if (Player.Board[index] != null)
            {
                _selectedBoard = index;
            }
            Refresh();
        }

        private void OnSell()
        {
            if (IgnoreClick || !_actionsEnabled) return;
            if (_selectedBoard < 0) return;
            int index = _selectedBoard;
            int goldBefore = Player.Gold;
            var pos = Center(_boardSlots[index]);
            var result = Shop.Sell(index);
            if (result == ShopResult.Ok)
            {
                Fx.Burst(this, _root, pos, Ui.Gold);
                var goldAnchor = _hud != null ? _hud.GoldAnchor : null;
                Feel.Sell(_root, pos, goldAnchor != null ? Vfx.PosIn(_root, goldAnchor) : (Vector2?)null, Mathf.Clamp(Player.Gold - goldBefore, 1, 4));
                FloatingText.SpawnGold(_root, pos + Vector2.up * 80, Player.Gold - goldBefore);
                ShowActivations();
            }
            else ShowError(result);
            ClearSelection();
            Refresh();
        }

        private void OnFreeze()
        {
            if (IgnoreClick || !_actionsEnabled) return;
            if (_selectedFood >= 0)
            {
                var foodResult = Shop.ToggleFoodFreeze(_selectedFood);
                if (foodResult != ShopResult.Ok) ShowError(foodResult);
                else Feel.Freeze(_root, Center(_foodSlots[_selectedFood]), Player.FoodFrozen[_selectedFood]);
                ClearSelection();
                Refresh();
                return;
            }
            if (_selectedShop < 0) return;
            var result = Shop.ToggleFreeze(_selectedShop);
            if (result != ShopResult.Ok) ShowError(result);
            else Feel.Freeze(_root, Center(_shopSlots[_selectedShop]), Player.ShopFrozen[_selectedShop]);
            _selectedShop = -1;
            Refresh();
        }

        private void OnReroll()
        {
            if (IgnoreClick || !_actionsEnabled) return;
            var result = Shop.Reroll();
            if (result != ShopResult.Ok) ShowError(result);
            _selectedShop = -1;
            _selectedFood = -1;
            Refresh();
            if (result == ShopResult.Ok)
            {
                Feel.Reroll(_root, Center(_shopSlots[_shopSlots.Length / 2]));
                for (int i = 0; i < _shopSlots.Length; i++)
                    if (_shopSlots[i].gameObject.activeSelf && !Player.ShopFrozen[i])
                        FlipCard(_shopSlots[i], i * 0.05f);
                for (int i = 0; i < _foodSlots.Length; i++)
                    if (_foodSlots[i].gameObject.activeSelf && !Player.FoodFrozen[i])
                        FlipCard(_foodSlots[i], (_shopSlots.Length + i) * 0.05f);
            }
        }

        private static void FlipCard(Image slot, float delay)
        {
            var flip = slot.GetComponent<CardFlip>();
            if (flip == null) flip = slot.gameObject.AddComponent<CardFlip>();
            flip.Play(delay);
        }

        private void ClearSelection()
        {
            _selectedShop = -1;
            _selectedBoard = -1;
            _selectedFood = -1;
        }

        private void OnFoodClicked(int index)
        {
            if (IgnoreClick || !_actionsEnabled) return;
            if (Player.FoodShop[index] == null) return;
            _selectedBoard = -1;
            _selectedShop = -1;
            _selectedFood = _selectedFood == index ? -1 : index;
            Refresh();
        }

        private void ShowActivations()
        {
            foreach (var a in Shop.LastActivations)
            {
                if (a.BoardIndex < 0 || a.BoardIndex >= _boardSlots.Length) continue;
                var slot = Center(_boardSlots[a.BoardIndex]);
                FloatingText.SpawnLocalized(_root, slot + new Vector2(0, 130),
                    "ability", Ui.Highlight, 24, 1.2f);
                if (_boardUnits[a.BoardIndex].Def != null) _boardUnits[a.BoardIndex].Flash(Ui.Highlight);
                Feel.AbilityShop(_root, slot);
            }
            int up = Shop.LastLevelUpIndex;
            if (up >= 0)
            {
                Feel.LevelUp(_root, Center(_boardSlots[up]));
                FloatingText.SpawnLocalized(_root, Center(_boardSlots[up]) + new Vector2(0, 145), "level_up", Ui.Gold, 34, 1.4f);
                Fx.Burst(this, _root, Center(_boardSlots[up]), Ui.Gold, 16);
                _boardUnits[up].Flash(Ui.Gold);
                _boardUnits[up].Pop();
            }
        }

        private void ShowError(ShopResult result)
        {
            _lastError = result;
            Feel.Error();
            _message.text = ErrorText(result);
            if (_errorSurface != null) _errorSurface.gameObject.SetActive(true);
            _messageTime = 2f;
        }

        public static string ErrorText(ShopResult r)
        {
            switch (r)
            {
                case ShopResult.NotEnoughGold: return Localization.Get("error_gold");
                case ShopResult.BoardSlotOccupied: return Localization.Get("error_occupied");
                case ShopResult.BoardSlotEmpty: return Localization.Get("error_board_empty");
                case ShopResult.ShopSlotEmpty: return Localization.Get("error_shop_empty");
                case ShopResult.SameSlot: return Localization.Get("error_same_slot");
                case ShopResult.InvalidIndex: return Localization.Get("error_index");
                case ShopResult.MaxLevel: return Localization.Get("error_max_level");
                case ShopResult.NotSameUnit: return Localization.Get("error_different");
                default: return "";
            }
        }

        public void Refresh()
        {
            if (_shop == null || Player == null) return;
            if (_selectedShop >= 0 && Player.Shop[_selectedShop] == null) _selectedShop = -1;
            if (_selectedFood >= 0 && Player.FoodShop[_selectedFood] == null) _selectedFood = -1;
            if (_selectedBoard >= 0 && Player.Board[_selectedBoard] == null) _selectedBoard = -1;
            _hint.text = Localization.Get(_selectedFood >= 0 ? "feed_hint" : "prep_hint");

            for (int i = 0; i < GameRules.BoardSize; i++)
            {
                var u = Player.Board[i];
                _boardEmpty[i].gameObject.SetActive(u == null);
                _boardUnits[i].Set(u != null ? u.Def : null, u != null ? u.Attack : 0, u != null ? u.Health : 0, u != null ? _db.Find(u.Def.Id) : null);
                if (u != null) _boardUnits[i].SetLevel(u.Level, u.Exp);
                bool targetable = _selectedShop >= 0 && Shop.CheckBuy(_selectedShop, i) == ShopResult.Ok;
                if (_selectedFood >= 0) targetable = u != null && Player.Gold >= GameRules.FoodCost;
                if (_dragIndex >= 0 && _dragOrigin == DragOrigin.Board) targetable = i != _dragIndex;
                _boardSlots[i].color = i == _selectedBoard ? new Color(0.78f, 0.91f, 0.86f)
                    : targetable ? new Color(0.86f, 0.94f, 0.76f, u != null ? 1f : 0.75f)
                    : u != null ? _slotColor : EmptySlotColor;
                Ui.Focus(_boardSlots[i], i == _selectedBoard || targetable);
            }

            for (int i = 0; i < GameRules.ShopSize; i++)
            {
                _shopSlots[i].gameObject.SetActive(i < GameRules.PetSlotsForRound(Player.Round));
                var d = Player.Shop[i];
                _shopEmpty[i].gameObject.SetActive(d == null);
                _shopUnits[i].Set(d, d != null ? d.Attack : 0, d != null ? d.Health : 0, d != null ? _db.Find(d.Id) : null);
                if (d != null) _shopUnits[i].SetFrozen(Player.ShopFrozen[i]);
                _shopSlots[i].color = i == _selectedShop ? new Color(0.78f, 0.91f, 0.86f) : d != null ? Ui.Paper : EmptySlotColor;
                Ui.Focus(_shopSlots[i], i == _selectedShop);
            }

            for (int i = 0; i < GameRules.FoodShopSize; i++)
            {
                _foodSlots[i].gameObject.SetActive(i < GameRules.FoodSlotsForRound(Player.Round));
                var food = Player.FoodShop[i];
                _foodEmpty[i].gameObject.SetActive(food == null);
                _foodViews[i].Set(food, _skin, Player.FoodFrozen[i]);
                _foodSlots[i].color = i == _selectedFood ? new Color(0.78f, 0.91f, 0.86f) : food != null ? Ui.Paper : EmptySlotColor;
                Ui.Focus(_foodSlots[i], i == _selectedFood);
            }

            _sellButton.gameObject.SetActive(_selectedBoard >= 0);
            _freezeButton.gameObject.SetActive(_selectedShop >= 0 || _selectedFood >= 0);
            if (_selectedShop >= 0) _freezeButton.SetLabel(Localization.Get(Player.ShopFrozen[_selectedShop] ? "unfreeze" : "freeze"));
            if (_selectedFood >= 0) _freezeButton.SetLabel(Localization.Get(Player.FoodFrozen[_selectedFood] ? "unfreeze" : "freeze"));
            _rerollButton.interactable = _actionsEnabled && Player.Gold >= GameRules.RerollCost;
            _readyButton.interactable = _actionsEnabled && !_readyPending;
            _readyButton.SetLabel(Localization.Get(_readyPending ? "sending_ready" : _ready ? "cancel_ready" : "ready"));

            UnitDef selected = _selectedShop >= 0 ? Player.Shop[_selectedShop] : _selectedBoard >= 0 ? Player.Board[_selectedBoard]?.Def : null;
            _infoTitle.fontSize = selected != null || _selectedFood >= 0 ? (_compact ? 27 : 30) : (_compact ? 22 : 24);
            _info.fontSize = _selectedFood >= 0 ? (_compact ? 20 : 21) : (_compact ? 21 : 23);
            if (_selectedFood >= 0)
            {
                var food = Player.FoodShop[_selectedFood];
                _infoTitle.text = Localization.FoodName(food);
                _infoMeta.text = Localization.Format("tier", food.Tier);
                _info.text = Localization.FoodDescription(food) + "\n" + Localization.Get("feed_hint");
            }
            else if (selected != null)
            {
                var ability = _abilities.Get(selected.AbilityId);
                _infoTitle.text = Localization.UnitName(selected);
                _infoMeta.text = Localization.Format("tier", selected.Tier);
                _info.text = Localization.AbilityDescription(ability);
            }
            else
            {
                _infoTitle.text = Localization.Get("select_hint");
                _infoMeta.text = "";
                _info.text = Localization.Get("card_legend");
            }

            _hud.Refresh(Player, _timeLeft);
        }
    }
}
