using System.Collections.Generic;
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
        [SerializeField] private TftDatabase database;
        private readonly Dictionary<Location, ChampionView> _views = new Dictionary<Location, ChampionView>();
        private HexLayout _layout;
        private TftPlayer _player;
        private TftShop _shop;
        private RectTransform _hud;
        private RectTransform _shopBar;
        private RectTransform _traitPanel;
        private RectTransform _itemBench;
        private Text _gold;
        private Text _level;
        private Text _boardLimit;
        private Text _toast;
        private Button _lockButton;
        private SelectionBubble _bubble;
        private RectTransform _bubbleAnchor;
        private Location? _dragFrom;
        private ChampionView _selected;
        private Location? _hoverLocation;
        private float _hoverSince;
        private int _dragItemSlot = -1;
        private bool _readOnly;

        private void Awake()
        {
            _layout = GetComponent<HexLayout>();
            if (database == null) database = Resources.Load<TftDatabase>("TftDatabase");
            EnsureEventSystem();
            CreateDemoShop();
            BuildUi();
            Refresh();
        }

        private void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null || Camera.main == null) return;
            Vector2 screen = pointer.position.ReadValue();
            if (!_dragFrom.HasValue && !pointer.press.isPressed)
            {
                if (TryScreenLocation(screen, out Location hovered) && _player.At(hovered) != null)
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
            if (!_readOnly && pointer.press.wasPressedThisFrame && TryScreenLocation(screen, out Location pressedLocation) && _player.At(pressedLocation) != null)
            {
                _dragFrom = pressedLocation;
                Select(pressedLocation);
                SetDropHighlights(true);
            }
            if (_dragFrom.HasValue && pointer.press.wasReleasedThisFrame)
            {
                Location origin = _dragFrom.Value;
                _dragFrom = null;
                SetDropHighlights(false);
                ShopResult result;
                if (screen.y <= Screen.height * 0.15f) result = _shop.Sell(origin);
                else if (TryScreenLocation(screen, out Location to)) result = _shop.Move(origin, to);
                else return;
                Handle(result);
            }
        }

        public void SetDatabase(TftDatabase value) => database = value;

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
            if (_hud != null) _hud.gameObject.SetActive(visible);
            foreach (var view in _views.Values) if (view != null) view.gameObject.SetActive(visible);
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
            _shopBar.Place(0.5f, 0f, new Vector2(-120, 18), new Vector2(1420, 210));
            PixelUi.Panel("ShopPanel", _shopBar).rectTransform.Stretch();

            _gold = Ui.Text("Gold", _hud, "", 28, Ui.Gold);
            _gold.rectTransform.Place(0f, 1f, new Vector2(28, -26), new Vector2(220, 44));
            _level = Ui.Text("Level", _hud, "", 25, Color.white);
            _level.rectTransform.Place(0f, 1f, new Vector2(28, -72), new Vector2(280, 40));
            _boardLimit = Ui.Text("BoardLimit", _hud, "", 26, Color.white);
            _boardLimit.rectTransform.Place(0.5f, 1f, new Vector2(-150, -58), new Vector2(240, 42));
            _toast = Ui.Text("Toast", _hud, "", 24, Ui.Bad);
            _toast.rectTransform.Place(0.5f, 0f, new Vector2(-120, 234), new Vector2(720, 42));

            _traitPanel = Ui.Rect("TraitPanel", _hud);
            _traitPanel.Place(0f, 0.5f, new Vector2(18, 20), new Vector2(250, 620));
            PixelUi.Panel("Background", _traitPanel).rectTransform.Stretch();
            _itemBench = Ui.Rect("ItemBench", _hud);
            _itemBench.Place(0.5f, 0f, new Vector2(-120, 240), new Vector2(620, 58));
            PixelUi.Panel("Background", _itemBench).rectTransform.Stretch();

            MakeAction("Reroll", Localization.Get("tft.reroll") + " · 2", new Vector2(-650, 0), () => { if (!_readOnly) Handle(_shop.Reroll()); });
            MakeAction("BuyXp", Localization.Get("tft.buy_xp") + " · 4", new Vector2(530, 0), () => { if (!_readOnly) Handle(_shop.BuyXp()); });
            _lockButton = MakeAction("Lock", Localization.Get("tft.lock"), new Vector2(650, 0), () => { if (!_readOnly) Handle(_shop.ToggleLock()); });

            for (int i = 0; i < TftRules.ShopSize; i++) CreateShopCard(i);
            for (int i = 0; i < TftRules.ItemBenchSize; i++) CreateItemSlot(i);
            _bubbleAnchor = Ui.Rect("WorldSelectionAnchor", _hud);
            _bubbleAnchor.sizeDelta = new Vector2(80, 80);
            _bubble = SelectionBubble.Create(_hud, _shopBar, 100, null);
        }

        private void CreateItemSlot(int slot)
        {
            var image = Ui.Image("Item_" + slot, _itemBench, new Color(1, 1, 1, 0.1f));
            image.rectTransform.Place(0f, 0.5f, new Vector2(8 + slot * 60, 0), new Vector2(52, 52));
            image.preserveAspect = true;
            var drag = image.gameObject.AddComponent<TftItemDragSource>();
            drag.Slot = slot;
            drag.Controller = this;
            var button = image.gameObject.AddComponent<Button>();
            int captured = slot;
            button.onClick.AddListener(() => ShowItemInfo(captured));
        }

        private Button MakeAction(string name, string label, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            var button = PixelUi.Button(name, _shopBar, label, () => action());
            button.GetComponent<RectTransform>().Place(0.5f, 0.5f, position, new Vector2(150, 64));
            return button;
        }

        private void CreateShopCard(int slot)
        {
            var card = PixelUi.CardFrame("Shop_" + slot, _shopBar, 1);
            card.rectTransform.Place(0.5f, 0.5f, new Vector2(-360 + slot * 180, 4), new Vector2(166, 174));
            var button = card.gameObject.AddComponent<Button>();
            int captured = slot;
            button.onClick.AddListener(() => { if (!_readOnly) Handle(_shop.Buy(captured)); });
            var portrait = Ui.Image("Portrait", card.transform, new Color(1, 1, 1, 0.15f));
            portrait.rectTransform.Place(0.5f, 1f, new Vector2(0, -8), new Vector2(100, 100));
            var name = Ui.Text("Name", card.transform, "", 18, Color.white);
            name.rectTransform.Place(0.5f, 0f, new Vector2(0, 38), new Vector2(150, 44));
            var cost = Ui.Text("Cost", card.transform, "", 19, Ui.Gold);
            cost.rectTransform.Place(0.5f, 0f, new Vector2(0, 10), new Vector2(140, 28));
            PixelUi.Icon("Trait0", card.transform, null).rectTransform.Place(0f, 0f, new Vector2(8, 8), new Vector2(24, 24));
            PixelUi.Icon("Trait1", card.transform, null).rectTransform.Place(1f, 0f, new Vector2(-8, 8), new Vector2(24, 24));
        }

        private void Refresh()
        {
            if (_bubble != null) _bubble.Hide();
            foreach (var view in _views.Values) if (view != null) Destroy(view.gameObject);
            _views.Clear();
            foreach (var pair in _player.Board) CreateChampion(pair.Value, Location.Board(pair.Key), _layout.CellToWorld(pair.Key));
            for (int i = 0; i < _player.Bench.Length; i++)
                if (_player.Bench[i] != null) CreateChampion(_player.Bench[i], Location.Bench(i), _layout.BenchToWorld(i));

            _gold.text = $"{_player.Gold} gold";
            _level.text = $"{Localization.Get("tft.level")} {_player.Level} · EXP {_player.Xp}/{_player.XpToNext}";
            _boardLimit.text = $"{_player.BoardCount}/{_player.BoardLimit}";
            _boardLimit.color = _player.BoardCount > _player.BoardLimit ? Ui.Bad : Color.white;
            _lockButton.SetLabel(Localization.Get("tft.lock") + (_player.ShopLocked ? " ✓" : ""));
            for (int i = 0; i < TftRules.ShopSize; i++) RefreshShopCard(i);
            RefreshTraits();
            RefreshItems();
        }

        private void RefreshTraits()
        {
            for (int i = _traitPanel.childCount - 1; i >= 0; i--)
                if (_traitPanel.GetChild(i).name != "Background") Destroy(_traitPanel.GetChild(i).gameObject);
            var statuses = TraitCounter.Count(_player);
            for (int i = 0; i < statuses.Count; i++)
            {
                TraitStatus status = statuses[i];
                var row = Ui.Rect("Trait_" + status.Trait.Id, _traitPanel);
                row.Place(0f, 1f, new Vector2(10, -12 - i * 47), new Vector2(230, 42));
                var icon = PixelUi.Icon("Icon", row, database != null ? database.TraitIcon(status.Trait.Id) : null);
                icon.rectTransform.Place(0f, 0.5f, new Vector2(4, 0), new Vector2(32, 32));
                int threshold = status.NextThreshold > 0 ? status.NextThreshold : status.ActiveThreshold;
                var label = Ui.Text("Label", row, $"{Localization.Get("trait." + status.Trait.Id)}  {status.Count}/{threshold}",
                    18, status.IsActive ? Ui.Gold : new Color(0.7f, 0.72f, 0.76f), TextAnchor.MiddleLeft);
                label.rectTransform.Place(0f, 0.5f, new Vector2(44, 0), new Vector2(180, 38));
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
                image.color = image.sprite != null ? Color.white : new Color(1, 1, 1, item == null ? 0.1f : 0.35f);
            }
        }

        public void BeginItemDrag(int slot)
        {
            if (_readOnly) return;
            _dragItemSlot = slot;
            SetDropHighlights(true);
        }

        public void EndItemDrag(int slot, Vector2 screenPosition)
        {
            if (_readOnly) return;
            _dragItemSlot = -1;
            SetDropHighlights(false);
            if (TryScreenLocation(screenPosition, out Location target) && _player.At(target) != null)
                Handle(_shop.Equip(slot, target));
        }

        private void ShowItemInfo(int slot)
        {
            ItemDef item = slot >= 0 && slot < _player.ItemBench.Length ? _player.ItemBench[slot] : null;
            if (item == null) { _bubble.Hide(); return; }
            _bubbleAnchor.anchoredPosition = _itemBench.anchoredPosition + new Vector2((slot - 4.5f) * 60, 15);
            _bubble.Show(_bubbleAnchor, Localization.Get("item." + item.Id), item.IsComponent ? "Component" : "Combined",
                Localization.Get("item." + item.Id + ".description"));
        }

        private void ShowTraitInfo(string id)
        {
            _bubbleAnchor.anchoredPosition = _traitPanel.anchoredPosition + new Vector2(150, 0);
            _bubble.Show(_bubbleAnchor, Localization.Get("trait." + id), Localization.Get("tft.traits"),
                Localization.Get("trait." + id + ".description"));
        }

        private void CreateChampion(ChampionInstance champion, Location location, Vector3 position)
        {
            var go = new GameObject("Champion_" + champion.Uid, typeof(ChampionView));
            go.transform.position = position + new Vector3(0, 0, -0.1f);
            var view = go.GetComponent<ChampionView>();
            view.Bind(champion, location, database != null ? database.FindChampion(champion.Def.Id) : null);
            _views[location] = view;
        }

        private void RefreshShopCard(int slot)
        {
            var root = _shopBar.Find("Shop_" + slot);
            var def = _player.Shop[slot];
            var image = root.GetComponent<Image>();
            image.color = def == null ? new Color(1, 1, 1, 0.08f) : PixelUi.CostColor(def.Cost);
            var portrait = root.Find("Portrait").GetComponent<Image>();
            var data = def != null && database != null ? database.FindChampion(def.Id) : null;
            portrait.sprite = data != null ? data.idle : null;
            portrait.color = portrait.sprite != null ? Color.white : new Color(1, 1, 1, def == null ? 0f : 0.18f);
            root.Find("Name").GetComponent<Text>().text = def == null ? "" : Localization.Get("champ." + def.Id);
            root.Find("Cost").GetComponent<Text>().text = def == null ? "" : def.Cost + " gold";
            for (int traitIndex = 0; traitIndex < 2; traitIndex++)
            {
                var icon = root.Find("Trait" + traitIndex).GetComponent<Image>();
                icon.sprite = def != null && database != null ? database.TraitIcon(def.TraitIds[traitIndex]) : null;
                icon.color = icon.sprite != null ? Color.white : new Color(1, 1, 1, def == null ? 0f : 0.2f);
            }
        }

        private void Handle(ShopResult result)
        {
            if (_readOnly) return;
            _toast.text = result.Ok ? "" : ErrorText(result.Error);
            Refresh();
            if (!result.Ok) return;
            if (result.CombinedItem != null)
                _toast.text = Localization.Get("tft.combined") + ": " + Localization.Get("item." + result.CombinedItem.Id);
            foreach (var starUp in result.StarUps)
                foreach (var view in _views.Values)
                    if (view.Champion.Uid == starUp.Uid) view.PlayStarUp();
        }

        private void Select(Location location)
        {
            if (_selected != null) _selected.SetSelected(false);
            if (!_views.TryGetValue(location, out _selected)) { _bubble.Hide(); return; }
            _selected.SetSelected(true);
            Vector3 screen = Camera.main.WorldToScreenPoint(_selected.transform.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_hud, screen, null, out Vector2 local);
            _bubbleAnchor.anchoredPosition = local;
            var c = _selected.Champion;
            string stats = $"{c.Star}★ · HP {c.MaxHp} · AD {c.Attack} · AP {c.AbilityPower} · AS {c.AttackSpeed / 100f:0.00}";
            string traits = Localization.Get("trait." + c.Def.TraitIds[0]) + " · " + Localization.Get("trait." + c.Def.TraitIds[1]);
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
            float best = 0.42f * 0.42f;
            int index = -1;
            for (int i = 0; i < TftRules.BenchSize; i++)
            {
                float d = ((Vector2)(world - _layout.BenchToWorld(i))).sqrMagnitude;
                if (d < best) { best = d; index = i; }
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
                    Tint(tiles.Find($"Cell_{c}_{r}"), active);
            if (bench != null) for (int i = 0; i < TftRules.BenchSize; i++) Tint(bench.Find("Bench_" + i), active);
        }

        private static void Tint(Transform target, bool active)
        {
            if (target == null) return;
            var renderer = target.GetComponent<SpriteRenderer>();
            renderer.color = active ? new Color(0.5f, 1f, 0.65f) : Color.white;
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
