using System;
using Game.Data;
using Game.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>
    /// Pha chuẩn bị. Bấm quân shop → bấm ô trống để mua; bấm 2 ô bàn để đổi chỗ; chọn quân rồi bấm Bán.
    /// Chỉ gọi ShopLogic / đọc PlayerState, không tự tính luật.
    /// </summary>
    public sealed class PrepController : MonoBehaviour
    {
        private const float SlotSpacing = 200f;

        public event Action EndTurnRequested;

        private GameLoop _loop;
        private UnitDatabase _db;
        private AbilityRegistry _abilities;
        private HudView _hud;
        private float _prepSeconds;
        private float _timeLeft;

        private RectTransform _root;
        private readonly Image[] _boardSlots = new Image[GameRules.BoardSize];
        private readonly UnitView[] _boardUnits = new UnitView[GameRules.BoardSize];
        private readonly Image[] _shopSlots = new Image[GameRules.ShopSize];
        private readonly UnitView[] _shopUnits = new UnitView[GameRules.ShopSize];
        private Button _sellButton;
        private Button _freezeButton;
        private Button _rerollButton;
        private Text _info;
        private Text _message;
        private float _messageTime;
        private Color _slotColor;

        private int _selectedShop = -1;
        private int _selectedBoard = -1;

        private ShopLogic Shop => _loop.Shop;
        private PlayerState Player => _loop.Player;

        public static PrepController Create(RectTransform parent, GameLoop loop, UnitDatabase db, AbilityRegistry abilities,
            HudView hud, UiSkin skin, float prepSeconds)
        {
            var root = Ui.Rect("Prep", parent).Stretch();

            var c = root.gameObject.AddComponent<PrepController>();
            c._root = root;
            c._loop = loop;
            c._db = db;
            c._abilities = abilities;
            c._hud = hud;
            c._prepSeconds = prepSeconds;
            c.Build(skin);
            return c;
        }

        private void Build(UiSkin skin)
        {
            var bg = Ui.Image("Background", _root, skin != null && skin.prepBackground != null ? Color.white : new Color(0.32f, 0.55f, 0.36f),
                skin != null ? skin.prepBackground : null);
            bg.rectTransform.Stretch();
            bg.preserveAspect = false;

            _slotColor = skin != null && skin.boardSlot != null ? Color.white : Ui.Slot;

            var teamLabel = Ui.Text("TeamLabel", _root, "ĐỘI HÌNH  (đầu hàng →)", 30, Color.white);
            teamLabel.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 300), new Vector2(900, 50));
            Ui.Outline(teamLabel);

            for (int i = 0; i < GameRules.BoardSize; i++)
            {
                int index = i;
                // Index 0 = con đứng đầu, hiển thị bên phải cùng giống Super Auto Pets.
                var pos = new Vector2((2 - i) * SlotSpacing, 120);
                var slot = Ui.Image("Board" + i, _root, _slotColor, skin != null ? skin.boardSlot : null);
                slot.rectTransform.Place(0.5f, 0.5f, pos, new Vector2(180, 200));
                var btn = slot.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => OnBoardClicked(index));
                _boardSlots[i] = slot;
                _boardUnits[i] = UnitView.Create(slot.transform, skin);
                _boardUnits[i].Rect.Place(0.5f, 0.5f, new Vector2(0, -10), new Vector2(UnitView.Size, UnitView.Size));
            }

            var shopLabel = Ui.Text("ShopLabel", _root, "CỬA HÀNG  (" + GameRules.UnitCost + " vàng / con)", 30, Color.white);
            shopLabel.rectTransform.Place(0.5f, 0.5f, new Vector2(-400, -110), new Vector2(700, 50));
            Ui.Outline(shopLabel);

            for (int i = 0; i < GameRules.ShopSize; i++)
            {
                int index = i;
                var pos = new Vector2(-600 + i * SlotSpacing, -250);
                var slot = Ui.Image("Shop" + i, _root, skin != null && skin.shopSlot != null ? Color.white : new Color(0.25f, 0.2f, 0.12f, 0.6f),
                    skin != null ? skin.shopSlot : null);
                slot.rectTransform.Place(0.5f, 0.5f, pos, new Vector2(180, 200));
                var btn = slot.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => OnShopClicked(index));
                _shopSlots[i] = slot;
                _shopUnits[i] = UnitView.Create(slot.transform, skin);
                _shopUnits[i].Rect.Place(0.5f, 0.5f, new Vector2(0, -10), new Vector2(UnitView.Size, UnitView.Size));
            }

            var btnSprite = skin != null ? skin.button : null;
            _rerollButton = Ui.Button("Reroll", _root, "Đổi shop (" + GameRules.RerollCost + ")", new Color(0.25f, 0.5f, 0.85f), OnReroll, btnSprite);
            ((RectTransform)_rerollButton.transform).Place(0.5f, 0.5f, new Vector2(60, -250), new Vector2(260, 90));

            _sellButton = Ui.Button("Sell", _root, "Bán (+" + GameRules.SellValue + ")", new Color(0.8f, 0.3f, 0.3f), OnSell, btnSprite);
            ((RectTransform)_sellButton.transform).Place(0.5f, 0.5f, new Vector2(340, -250), new Vector2(240, 90));

            // Cùng vị trí với nút Bán: Bán hiện khi chọn quân trên bàn, Đóng băng hiện khi chọn quân shop.
            _freezeButton = Ui.Button("Freeze", _root, "Đóng băng", new Color(0.35f, 0.7f, 0.95f), OnFreeze, btnSprite);
            ((RectTransform)_freezeButton.transform).Place(0.5f, 0.5f, new Vector2(340, -250), new Vector2(240, 90));

            var endTurn = Ui.Button("EndTurn", _root, "Kết thúc lượt >>", new Color(0.95f, 0.6f, 0.15f), () => RequestEndTurn(), btnSprite);
            ((RectTransform)endTurn.transform).Place(1f, 0f, new Vector2(-40, 40), new Vector2(340, 110));

            _info = Ui.Text("Info", _root, "", 28, Color.white);
            _info.rectTransform.Place(0.5f, 0f, new Vector2(-150, 150), new Vector2(1100, 70));
            Ui.Outline(_info);

            _message = Ui.Text("Message", _root, "", 32, Ui.Bad);
            _message.rectTransform.Place(0.5f, 0f, new Vector2(-150, 70), new Vector2(1100, 60));
            _message.fontStyle = FontStyle.Bold;
            Ui.Outline(_message);
        }

        public void Show()
        {
            gameObject.SetActive(true);
            _timeLeft = _prepSeconds;
            ClearSelection();
            Refresh();
        }

        public void Hide() => gameObject.SetActive(false);

        private void Update()
        {
            if (_loop.Phase != GamePhase.Prep) return;

            if (_prepSeconds > 0)
            {
                _timeLeft -= Time.deltaTime;
                if (_timeLeft <= 0)
                {
                    _timeLeft = 0;
                    RequestEndTurn();
                    return;
                }
            }
            _hud.Refresh(Player, _prepSeconds > 0 ? _timeLeft : -1);

            if (_messageTime > 0)
            {
                _messageTime -= Time.deltaTime;
                if (_messageTime <= 0) _message.text = "";
            }
        }

        private void RequestEndTurn()
        {
            if (_loop.Phase != GamePhase.Prep) return;
            ClearSelection();
            EndTurnRequested?.Invoke();
        }

        private void OnShopClicked(int index)
        {
            if (Player.Shop[index] == null) return;
            _selectedBoard = -1;
            _selectedShop = _selectedShop == index ? -1 : index;
            Refresh();
        }

        private void OnBoardClicked(int index)
        {
            if (_selectedShop >= 0)
            {
                int shopIndex = _selectedShop;
                var result = Shop.Buy(shopIndex, index);
                if (result == ShopResult.Ok)
                {
                    ClearSelection();
                    _boardUnits[index].Pop();
                    ShowActivations();
                }
                else ShowError(result);
            }
            else if (_selectedBoard >= 0)
            {
                if (_selectedBoard != index)
                {
                    var result = Shop.MoveOrMerge(_selectedBoard, index);
                    if (result == ShopResult.Ok) ShowActivations();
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
            if (_selectedBoard < 0) return;
            var result = Shop.Sell(_selectedBoard);
            if (result == ShopResult.Ok) ShowActivations();
            else ShowError(result);
            ClearSelection();
            Refresh();
        }

        private void OnFreeze()
        {
            if (_selectedShop < 0) return;
            var result = Shop.ToggleFreeze(_selectedShop);
            if (result != ShopResult.Ok) ShowError(result);
            _selectedShop = -1;
            Refresh();
        }

        private void OnReroll()
        {
            var result = Shop.Reroll();
            if (result != ShopResult.Ok) ShowError(result);
            _selectedShop = -1;
            Refresh();
        }

        private void ClearSelection()
        {
            _selectedShop = -1;
            _selectedBoard = -1;
        }

        private void ShowActivations()
        {
            foreach (var a in Shop.LastActivations)
            {
                var ability = _abilities.Get(a.AbilityId);
                var slot = _boardSlots[a.BoardIndex].rectTransform;
                FloatingText.Spawn(_root, slot.anchoredPosition + new Vector2(0, 130),
                    (ability != null ? ability.Description : a.AbilityId), Ui.Highlight, 28, 1.6f);
                if (_boardUnits[a.BoardIndex].Def != null) _boardUnits[a.BoardIndex].Flash(Ui.Highlight);
            }
            int up = Shop.LastLevelUpIndex;
            if (up >= 0)
            {
                FloatingText.Spawn(_root, _boardSlots[up].rectTransform.anchoredPosition + new Vector2(0, 170), "LÊN CẤP!", Ui.Gold, 44, 1.4f);
                _boardUnits[up].Flash(Ui.Gold);
                _boardUnits[up].Pop();
            }
        }

        private void ShowError(ShopResult result)
        {
            _message.text = ErrorText(result);
            _messageTime = 2f;
        }

        public static string ErrorText(ShopResult r)
        {
            switch (r)
            {
                case ShopResult.NotEnoughGold: return "Không đủ vàng!";
                case ShopResult.BoardSlotOccupied: return "Ô đã có quân – chọn ô trống.";
                case ShopResult.BoardSlotEmpty: return "Ô trống.";
                case ShopResult.ShopSlotEmpty: return "Ô shop trống.";
                case ShopResult.SameSlot: return "Cùng một ô.";
                case ShopResult.InvalidIndex: return "Ô không hợp lệ.";
                case ShopResult.MaxLevel: return "Quân đã đạt cấp tối đa.";
                case ShopResult.NotSameUnit: return "Chỉ gộp được 2 quân cùng loại.";
                default: return "";
            }
        }

        public void Refresh()
        {
            if (Player == null) return;

            for (int i = 0; i < GameRules.BoardSize; i++)
            {
                var u = Player.Board[i];
                _boardUnits[i].Set(u != null ? u.Def : null, u != null ? u.Attack : 0, u != null ? u.Health : 0, u != null ? _db.Find(u.Def.Id) : null);
                if (u != null) _boardUnits[i].SetLevel(u.Level, u.Exp);
                bool targetable = _selectedShop >= 0 && Shop.CheckBuy(_selectedShop, i) == ShopResult.Ok;
                _boardSlots[i].color = i == _selectedBoard ? Ui.Highlight : targetable ? new Color(0.6f, 1f, 0.6f, 0.45f) : _slotColor;
            }

            for (int i = 0; i < GameRules.ShopSize; i++)
            {
                var d = Player.Shop[i];
                _shopUnits[i].Set(d, d != null ? d.Attack : 0, d != null ? d.Health : 0, d != null ? _db.Find(d.Id) : null);
                if (d != null) _shopUnits[i].SetFrozen(Player.ShopFrozen[i]);
                _shopSlots[i].color = i == _selectedShop ? Ui.Highlight : (_shopSlots[i].sprite != null ? Color.white : new Color(0.25f, 0.2f, 0.12f, 0.6f));
            }

            _sellButton.gameObject.SetActive(_selectedBoard >= 0);
            _freezeButton.gameObject.SetActive(_selectedShop >= 0);
            if (_selectedShop >= 0) _freezeButton.SetLabel(Player.ShopFrozen[_selectedShop] ? "Bỏ băng" : "Đóng băng");
            _rerollButton.interactable = Player.Gold >= GameRules.RerollCost;

            UnitDef selected = _selectedShop >= 0 ? Player.Shop[_selectedShop] : _selectedBoard >= 0 ? Player.Board[_selectedBoard]?.Def : null;
            if (selected != null)
            {
                var ability = _abilities.Get(selected.AbilityId);
                _info.text = selected.Name + " (Tier " + selected.Tier + "): " + (ability != null ? ability.Description : "Không có kỹ năng.");
            }
            else
            {
                _info.text = "Bấm quân shop rồi bấm ô (trống hoặc cùng loại để gộp). Bấm 2 ô trên bàn để đổi chỗ/gộp.";
            }

            _hud.Refresh(Player, _prepSeconds > 0 ? _timeLeft : -1);
        }
    }
}
