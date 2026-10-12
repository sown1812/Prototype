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
        private Text _hint;
        private ShopResult _lastError;
        private float _messageTime;
        private Color _slotColor;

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

        private void Build(UiSkin skin)
        {
            var bg = Ui.Image("Background", _root, skin != null && skin.prepBackground != null ? Color.white : new Color(0.32f, 0.55f, 0.36f),
                skin != null ? skin.prepBackground : null);
            bg.rectTransform.Stretch();
            bg.preserveAspect = false;
            var shade = Ui.Image("BackdropShade", _root, new Color(0.08f, 0.17f, 0.19f, 0.18f));
            shade.rectTransform.Stretch();
            shade.raycastTarget = false;

            _slotColor = Ui.Paper;

            var teamLabel = Ui.LocalizedText("TeamLabel", _root, "team", 40, Color.white, TextAnchor.MiddleLeft);
            teamLabel.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 284), new Vector2(1068, 64));
            Ui.Emphasize(teamLabel);
            Ui.Outline(teamLabel);
            var front = Ui.LocalizedText("FrontLine", _root, "front", 22, Color.white, TextAnchor.MiddleRight);
            front.rectTransform.Place(0.5f, 0.5f, new Vector2(415, 281), new Vector2(238, 36));
            Ui.Outline(front);

            for (int i = 0; i < GameRules.BoardSize; i++)
            {
                int index = i;
                // Index 0 = con đứng đầu, hiển thị bên phải cùng giống Super Auto Pets.
                var pos = new Vector2((2 - i) * SlotSpacing, 105);
                var slot = Ui.Surface("Board" + i, _root, _slotColor);
                slot.rectTransform.Place(0.5f, 0.5f, pos, new Vector2(196, 250));
                var btn = slot.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => OnBoardClicked(index));
                _boardSlots[i] = slot;
                BindDrag(slot, DragOrigin.Board, index);
                slot.gameObject.AddComponent<PrepDropTarget>().Configure(() => DropOnBoard(index));
                _boardEmpty[i] = Ui.LocalizedText("Empty", slot.transform, "empty", 21, Ui.Muted);
                _boardEmpty[i].rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(170, 38));
                _boardUnits[i] = UnitView.Create(slot.transform, skin);
                _boardUnits[i].Rect.Place(0.5f, 0.5f, new Vector2(0, 8), new Vector2(UnitView.Size, UnitView.Size));
            }

            var shopLabel = Ui.LocalizedText("ShopLabel", _root, "shop", 36, Color.white, TextAnchor.MiddleLeft);
            shopLabel.rectTransform.Place(0, 0.5f, new Vector2(52, -65), new Vector2(880, 52));
            Ui.Emphasize(shopLabel);
            Ui.Outline(shopLabel);
            var price = Ui.Text("ShopPrice", _root, "", 21, Color.white, TextAnchor.MiddleRight);
            price.rectTransform.Place(0, 0.5f, new Vector2(52, -65), new Vector2(864, 52));
            LocalizedLabel.Bind(price, () => Localization.Format("cost", GameRules.UnitCost));
            Ui.Outline(price);
            var details = Ui.LocalizedText("DetailsLabel", _root, "selection", 25, Color.white, TextAnchor.MiddleLeft);
            details.rectTransform.Place(1, 0.5f, new Vector2(-56, -65), new Vector2(584, 52));
            Ui.Outline(details);
            var foodLabel = Ui.LocalizedText("FoodLabel", _root, "food", 25, Color.white, TextAnchor.MiddleLeft);
            foodLabel.rectTransform.Place(0, 0.5f, new Vector2(952, -65), new Vector2(294, 52));
            Ui.Outline(foodLabel);

            for (int i = 0; i < GameRules.ShopSize; i++)
            {
                int index = i;
                var pos = new Vector2(52 + i * 176, -210);
                var slot = Ui.Surface("Shop" + i, _root, Ui.Paper);
                slot.rectTransform.Place(0, 0.5f, pos, new Vector2(160, 232));
                var btn = slot.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => OnShopClicked(index));
                _shopSlots[i] = slot;
                BindDrag(slot, DragOrigin.Shop, index);
                _shopEmpty[i] = Ui.LocalizedText("Empty", slot.transform, "empty", 21, Ui.Muted);
                _shopEmpty[i].rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(170, 38));
                _shopUnits[i] = UnitView.Create(slot.transform, skin);
                _shopUnits[i].Rect.Place(0.5f, 0.5f, Vector2.zero, new Vector2(UnitView.Size, UnitView.Size));
            }

            for (int i = 0; i < GameRules.FoodShopSize; i++)
            {
                int index = i;
                var slot = Ui.Surface("Food" + i, _root, Ui.Paper);
                slot.rectTransform.Place(0, 0.5f, new Vector2(942 + i * 160, -210), new Vector2(144, 232));
                var button = slot.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => OnFoodClicked(index));
                _foodSlots[i] = slot;
                BindDrag(slot, DragOrigin.Food, index);
                _foodEmpty[i] = Ui.LocalizedText("Empty", slot.transform, "empty", 19, Ui.Muted);
                _foodEmpty[i].rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(138, 32));
                _foodViews[i] = FoodView.Create(slot.transform);
            }

            var btnSprite = skin != null ? skin.button : null;
            var footer = Ui.Surface("ActionBar", _root, Ui.Paper);
            footer.rectTransform.anchorMin = new Vector2(0, 0);
            footer.rectTransform.anchorMax = new Vector2(1, 0);
            footer.rectTransform.pivot = new Vector2(0.5f, 0);
            footer.rectTransform.sizeDelta = new Vector2(-64, 132);
            footer.rectTransform.anchoredPosition = new Vector2(0, 32);
            _hint = Ui.Text("Help", footer.transform, "", 22, Ui.Muted, TextAnchor.MiddleLeft);
            _hint.rectTransform.Place(0, 0.5f, new Vector2(28, 0), new Vector2(960, 88));
            LocalizedLabel.Bind(_hint, () => Localization.Get(_selectedFood >= 0 ? "feed_hint" : "prep_hint"));
            _rerollButton = Ui.Button("Reroll", footer.transform, "", Ui.Secondary, OnReroll, btnSprite);
            Ui.Localize(_rerollButton, () => Localization.Format("reroll", GameRules.RerollCost));
            ((RectTransform)_rerollButton.transform).Place(1, 0.5f, new Vector2(-298, 0), new Vector2(248, 78));

            _sellButton = Ui.Button("Sell", footer.transform, "", new Color(0.68f, 0.27f, 0.22f), OnSell, btnSprite);
            _sellButton.gameObject.AddComponent<PrepDropTarget>().Configure(DropOnSell);
            Ui.Localize(_sellButton, () => Localization.Format("sell", GameRules.SellValue));
            ((RectTransform)_sellButton.transform).Place(1, 0.5f, new Vector2(-566, 0), new Vector2(240, 78));

            // Cùng vị trí với nút Bán: Bán hiện khi chọn quân trên bàn, Đóng băng hiện khi chọn quân shop.
            _freezeButton = Ui.Button("Freeze", footer.transform, "", Ui.Secondary, OnFreeze, btnSprite);
            ((RectTransform)_freezeButton.transform).Place(1, 0.5f, new Vector2(-566, 0), new Vector2(240, 78));

            _readyButton = Ui.Button("Ready", footer.transform, "", Ui.Accent, () => RequestReady(), btnSprite);
            Ui.Localize(_readyButton, () => Localization.Get(_ready ? "cancel_ready" : "ready"));
            ((RectTransform)_readyButton.transform).Place(1, 0.5f, new Vector2(-22, 0), new Vector2(256, 78));

            var infoPanel = Ui.Surface("UnitDetails", _root, Ui.Paper);
            infoPanel.rectTransform.Place(1, 0.5f, new Vector2(-56, -210), new Vector2(584, 232));
            _infoTitle = Ui.Text("Name", infoPanel.transform, "", 30, Ui.Dark, TextAnchor.MiddleLeft);
            _infoTitle.rectTransform.Place(0, 1, new Vector2(28, -22), new Vector2(528, 44));
            Ui.Emphasize(_infoTitle);
            _infoMeta = Ui.Text("Meta", infoPanel.transform, "", 19, Ui.Muted, TextAnchor.MiddleLeft);
            _infoMeta.rectTransform.Place(0, 1, new Vector2(28, -70), new Vector2(528, 30));
            _info = Ui.Text("Info", infoPanel.transform, "", 23, Ui.Dark, TextAnchor.UpperLeft);
            _info.rectTransform.Place(0, 1, new Vector2(28, -110), new Vector2(528, 104));

            _message = Ui.Text("Message", _root, "", 22, Color.white);
            _message.rectTransform.Place(0.5f, 0f, new Vector2(0, 174), new Vector2(1500, 32));
            Ui.Emphasize(_message);
            Ui.Outline(_message);
        }

        public void Show(float timeLeft = -1, bool ready = false)
        {
            gameObject.SetActive(true);
            Feel.PrepMusic();
            _timeLeft = timeLeft;
            _ready = ready;
            _readyPending = false;
            _actionsEnabled = true;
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
            _hud.Refresh(Player, seconds, true);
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
            _hud.Refresh(Player, _timeLeft, true);

            if (_messageTime > 0)
            {
                _messageTime -= Time.deltaTime;
                if (_messageTime <= 0) _message.text = "";
            }
        }

        private void RequestReady()
        {
            if (!_actionsEnabled) return;
            EndDrag();
            ClearSelection();
            _readyPending = true;
            _readyButton.interactable = false;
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
                    Feel.Food(_root, _boardSlots[index].rectTransform.anchoredPosition);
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
                    var slotPos = _boardSlots[index].rectTransform.anchoredPosition;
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
                        if (merging) Feel.Merge(_root, _boardSlots[index].rectTransform.anchoredPosition);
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
            var pos = _boardSlots[index].rectTransform.anchoredPosition;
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
                else Feel.Freeze(_root, _foodSlots[_selectedFood].rectTransform.anchoredPosition, Player.FoodFrozen[_selectedFood]);
                ClearSelection();
                Refresh();
                return;
            }
            if (_selectedShop < 0) return;
            var result = Shop.ToggleFreeze(_selectedShop);
            if (result != ShopResult.Ok) ShowError(result);
            else Feel.Freeze(_root, _shopSlots[_selectedShop].rectTransform.anchoredPosition, Player.ShopFrozen[_selectedShop]);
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
                Feel.Reroll(_root, _shopSlots[_shopSlots.Length / 2].rectTransform.anchoredPosition);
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
                var slot = _boardSlots[a.BoardIndex].rectTransform;
                FloatingText.SpawnLocalized(_root, slot.anchoredPosition + new Vector2(0, 130),
                    "ability", Ui.Highlight, 24, 1.2f);
                if (_boardUnits[a.BoardIndex].Def != null) _boardUnits[a.BoardIndex].Flash(Ui.Highlight);
                Feel.AbilityShop(_root, slot.anchoredPosition);
            }
            int up = Shop.LastLevelUpIndex;
            if (up >= 0)
            {
                Feel.LevelUp(_root, _boardSlots[up].rectTransform.anchoredPosition);
                FloatingText.SpawnLocalized(_root, _boardSlots[up].rectTransform.anchoredPosition + new Vector2(0, 145), "level_up", Ui.Gold, 34, 1.4f);
                Fx.Burst(this, _root, _boardSlots[up].rectTransform.anchoredPosition, Ui.Gold, 16);
                _boardUnits[up].Flash(Ui.Gold);
                _boardUnits[up].Pop();
            }
        }

        private void ShowError(ShopResult result)
        {
            _lastError = result;
            Feel.Error();
            _message.text = ErrorText(result);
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
                _boardSlots[i].color = i == _selectedBoard ? new Color(0.78f, 0.91f, 0.86f) : targetable ? new Color(0.86f, 0.94f, 0.76f) : _slotColor;
            }

            for (int i = 0; i < GameRules.ShopSize; i++)
            {
                _shopSlots[i].gameObject.SetActive(i < GameRules.PetSlotsForRound(Player.Round));
                var d = Player.Shop[i];
                _shopEmpty[i].gameObject.SetActive(d == null);
                _shopUnits[i].Set(d, d != null ? d.Attack : 0, d != null ? d.Health : 0, d != null ? _db.Find(d.Id) : null);
                if (d != null) _shopUnits[i].SetFrozen(Player.ShopFrozen[i]);
                _shopSlots[i].color = i == _selectedShop ? new Color(0.78f, 0.91f, 0.86f) : Ui.Paper;
            }

            for (int i = 0; i < GameRules.FoodShopSize; i++)
            {
                _foodSlots[i].gameObject.SetActive(i < GameRules.FoodSlotsForRound(Player.Round));
                var food = Player.FoodShop[i];
                _foodEmpty[i].gameObject.SetActive(food == null);
                _foodViews[i].Set(food, _skin, Player.FoodFrozen[i]);
                _foodSlots[i].color = i == _selectedFood ? new Color(0.78f, 0.91f, 0.86f) : Ui.Paper;
            }

            _sellButton.gameObject.SetActive(_selectedBoard >= 0);
            _freezeButton.gameObject.SetActive(_selectedShop >= 0 || _selectedFood >= 0);
            if (_selectedShop >= 0) _freezeButton.SetLabel(Localization.Get(Player.ShopFrozen[_selectedShop] ? "unfreeze" : "freeze"));
            if (_selectedFood >= 0) _freezeButton.SetLabel(Localization.Get(Player.FoodFrozen[_selectedFood] ? "unfreeze" : "freeze"));
            _rerollButton.interactable = _actionsEnabled && Player.Gold >= GameRules.RerollCost;
            _readyButton.interactable = _actionsEnabled && !_readyPending;
            _readyButton.SetLabel(Localization.Get(_ready ? "cancel_ready" : "ready"));

            UnitDef selected = _selectedShop >= 0 ? Player.Shop[_selectedShop] : _selectedBoard >= 0 ? Player.Board[_selectedBoard]?.Def : null;
            _infoTitle.fontSize = selected != null || _selectedFood >= 0 ? 30 : 24;
            _info.fontSize = _selectedFood >= 0 ? 21 : 23;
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
                _info.text = Localization.Get("prep_hint");
            }

            _hud.Refresh(Player, _timeLeft, true);
        }
    }
}
