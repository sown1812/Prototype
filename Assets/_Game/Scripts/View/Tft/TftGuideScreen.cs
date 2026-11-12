using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Game.Logic.Tft;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>In-game compendium generated from the authoritative TFT catalog.</summary>
    public sealed class TftGuideScreen : MonoBehaviour
    {
        private RectTransform _root, _panel, _list, _grid, _toolbar, _viewport;
        private ScrollRect _scroll;
        private InputField _search;
        private Text _title, _empty;
        private readonly Button[] _tabs = new Button[4];
        private readonly List<Button> _filters = new List<Button>();
        private readonly List<Text> _filterLabels = new List<Text>();
        private int _tab, _filter;
        private string _query = "";

        public void Build(Transform parent)
        {
            _root = Ui.Rect("TftGuide", parent); _root.Stretch();
            Ui.Image("Scrim", _root, PixelUi.OverlayScrim).rectTransform.Stretch();
            _panel = PixelUi.FramedPanel("GuidePanel", _root).rectTransform;

            _title = PixelUi.Label("Title", _panel, "", PixelUi.TextRole.ScreenTitle, PixelUi.GoldBright, TextAnchor.MiddleLeft);
            _title.rectTransform.anchorMin = new Vector2(.04f, .88f); _title.rectTransform.anchorMax = new Vector2(.72f, .98f);
            _title.rectTransform.offsetMin = _title.rectTransform.offsetMax = Vector2.zero;
            var close = Ui.Button("Close", _panel, "×", Ui.Secondary, Hide);
            close.GetComponent<RectTransform>().Place(1, 1, new Vector2(-34, -34), new Vector2(58, 58));

            var tabs = Ui.Rect("Tabs", _panel); tabs.anchorMin = new Vector2(.04f, .79f); tabs.anchorMax = new Vector2(.96f, .875f); tabs.offsetMin = tabs.offsetMax = Vector2.zero;
            var row = tabs.gameObject.AddComponent<HorizontalLayoutGroup>(); row.spacing = 8; row.childControlWidth = true; row.childForceExpandWidth = true;
            AddTab(tabs, 0); AddTab(tabs, 1); AddTab(tabs, 2); AddTab(tabs, 3);

            BuildToolbar();

            var viewport = _viewport = Ui.Rect("Viewport", _panel); viewport.anchorMin = new Vector2(.04f, .05f); viewport.anchorMax = new Vector2(.96f, .705f); viewport.offsetMin = viewport.offsetMax = Vector2.zero;
            // Vùng danh sách là nền CHÌM (ui_item_slot) để các thẻ ui_panel nổi lên trên.
            // Đừng gán sprite rồi tô màu: ui_panel/ui_item_slot là sprite ĐỤC, tint sẽ nhân ra gần đen.
            PixelUi.SkinPanel(viewport.gameObject.AddComponent<Image>(), TftArt.Ui("ui_item_slot"), PixelUi.Navy);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            _list = Content("ListContent", viewport);
            var vertical = _list.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(16, 16, 14, 14); vertical.spacing = 10;
            vertical.childControlHeight = true; vertical.childForceExpandHeight = false;

            _grid = Content("GridContent", viewport);
            var cells = _grid.gameObject.AddComponent<GridLayoutGroup>();
            cells.padding = new RectOffset(14, 14, 14, 14); cells.spacing = new Vector2(10, 10);
            cells.cellSize = new Vector2(CellWidth, CellHeight);
            cells.constraint = GridLayoutGroup.Constraint.FixedColumnCount; cells.constraintCount = Columns;
            // Ô có bề rộng cố định nên 5 cột hiếm khi lấp kín viewport; canh giữa để khoảng thừa chia đều
            // hai bên thay vì dồn hết sang phải (ở 1280×720 hở khoảng 100 px bên phải).
            cells.childAlignment = TextAnchor.UpperCenter;

            _empty = PixelUi.Label("Empty", viewport, "", PixelUi.TextRole.Body, PixelUi.MutedInk);
            _empty.rectTransform.Stretch(); _empty.gameObject.SetActive(false);

            _scroll = viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = viewport; _scroll.content = _list; _scroll.horizontal = false; _scroll.movementType = ScrollRect.MovementType.Clamped;

            ApplyLayout(); Localization.Changed += RefreshLanguage; RefreshLanguage(); _root.gameObject.SetActive(false);
        }

        private static RectTransform Content(string name, Transform parent)
        {
            var content = Ui.Rect(name, parent);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(.5f, 1); content.sizeDelta = Vector2.zero;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return content;
        }

        /// <summary>Ô tìm kiếm + hàng lọc. UI_ROADMAP S3: 30 tướng và 20 trang bị là quá dài để cuộn tay.</summary>
        private void BuildToolbar()
        {
            _toolbar = Ui.Rect("Toolbar", _panel);
            _toolbar.anchorMin = new Vector2(.04f, .715f); _toolbar.anchorMax = new Vector2(.96f, .78f);
            _toolbar.offsetMin = _toolbar.offsetMax = Vector2.zero;
            var row = _toolbar.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 8; row.childControlWidth = true; row.childForceExpandWidth = false;
            row.childControlHeight = true; row.childForceExpandHeight = true; row.childAlignment = TextAnchor.MiddleLeft;

            var field = Ui.Surface("Search", _toolbar, PixelUi.NavyRaised);
            var width = field.gameObject.AddComponent<LayoutElement>(); width.preferredWidth = 360; width.minWidth = 240;
            var text = Ui.Text("Text", field.transform, "", PixelUi.Size(PixelUi.TextRole.Body), PixelUi.Ink, TextAnchor.MiddleLeft);
            text.rectTransform.Stretch(); text.rectTransform.offsetMin = new Vector2(12, 4); text.rectTransform.offsetMax = new Vector2(-12, -4);
            text.supportRichText = false;
            var placeholder = Ui.Text("Placeholder", field.transform, "", PixelUi.Size(PixelUi.TextRole.Body), PixelUi.MutedInk, TextAnchor.MiddleLeft);
            placeholder.rectTransform.Stretch(); placeholder.rectTransform.offsetMin = new Vector2(12, 4); placeholder.rectTransform.offsetMax = new Vector2(-12, -4);
            _search = field.gameObject.AddComponent<InputField>();
            _search.textComponent = text; _search.placeholder = placeholder; _search.targetGraphic = field;
            _search.onValueChanged.AddListener(value => { _query = value; Rebuild(); });

            for (int i = 0; i < MaxFilters; i++)
            {
                int index = i;
                var chip = Ui.Button("Filter" + i, _toolbar, "", Ui.Secondary, () => { _filter = index; Rebuild(); });
                var size = chip.gameObject.AddComponent<LayoutElement>(); size.preferredWidth = 118; size.minWidth = 70;
                _filters.Add(chip);
                _filterLabels.Add(chip.GetComponentInChildren<Text>());
            }
        }

        private void OnDestroy() => Localization.Changed -= RefreshLanguage;

        public void Show() { ApplyLayout(); ShowTab(_tab); _root.gameObject.SetActive(true); _root.SetAsLastSibling(); }
        public void Hide() { if (_root != null) _root.gameObject.SetActive(false); }

        private void AddTab(Transform parent, int tab) => _tabs[tab] = Ui.Button("Tab" + tab, parent, "", Ui.Secondary, () => ShowTab(tab));

        /// <summary>Tab đang mở: nền vàng + chữ sẫm. Không có cái này thì nhìn ảnh không biết đang ở tab nào.</summary>
        private void MarkActiveTab()
        {
            for (int i = 0; i < _tabs.Length; i++)
            {
                if (_tabs[i] == null) continue;
                bool active = i == _tab;
                var image = _tabs[i].targetGraphic as Image;
                // Tab nghỉ phải trả về đúng tông Ui.Secondary mà Ui.Button đặt lúc dựng; tô Color.white
                // sẽ để lộ nguyên sprite ui_button_plain (gần trắng) và nút sáng chói hơn cả tab đang mở.
                if (image != null) image.color = active ? PixelUi.Gold : Ui.Secondary;
                var label = _tabs[i].GetComponentInChildren<Text>();
                if (label != null) label.color = active ? PixelUi.Navy : PixelUi.Ink;
            }
        }

        private void RefreshLanguage()
        {
            string[] labels = { L("Cách chơi", "How to play"), L("Tướng", "Champions"), L("Trang bị", "Items"), L("Tộc / Hệ", "Traits") };
            for (int i = 0; i < _tabs.Length; i++) if (_tabs[i] != null) _tabs[i].SetLabel(labels[i]);
            if (_search != null && _search.placeholder is Text hint) hint.text = L("Tìm theo tên…", "Search by name…");
            ShowTab(_tab);
        }

        private void ShowTab(int tab)
        {
            if (_list == null) return;
            if (tab != _tab) { _filter = 0; _query = ""; if (_search != null) _search.SetTextWithoutNotify(""); }
            _tab = tab;
            _title.text = tab == 0 ? L("CẨM NANG CHIẾN THUẬT", "TACTICS GUIDE") : tab == 1 ? L("DANH SÁCH TƯỚNG", "CHAMPIONS") : tab == 2 ? L("SỔ TAY TRANG BỊ", "ITEM BOOK") : L("TỘC VÀ HỆ", "TRAITS & CLASSES");
            MarkActiveTab();
            Rebuild();
        }

        private static readonly string[][] FilterKeys =
        {
            new string[0],
            new[] { "all", "1", "2", "3", "4", "5" },
            new[] { "all", "component", "complete" },
            new[] { "all", "origin", "class" },
        };

        private void Rebuild()
        {
            bool grid = _tab != 0;
            _toolbar.gameObject.SetActive(grid);
            // Tab "Cách chơi" không có thanh tìm/lọc: kéo vùng nội dung lên chiếm chỗ đó thay vì để một dải trống.
            _viewport.anchorMax = new Vector2(.96f, grid ? .705f : .775f);
            _list.gameObject.SetActive(!grid);
            _grid.gameObject.SetActive(grid);
            _scroll.content = grid ? _grid : _list;

            RectTransform host = grid ? _grid : _list;
            foreach (Transform child in host) Destroy(child.gameObject);

            string[] keys = FilterKeys[_tab];
            for (int i = 0; i < _filters.Count; i++)
            {
                bool used = grid && i < keys.Length;
                _filters[i].gameObject.SetActive(used);
                if (!used) continue;
                _filterLabels[i].text = FilterLabel(keys[i]);
                var image = _filters[i].targetGraphic as Image;
                if (image != null) image.color = i == _filter ? PixelUi.Gold : Ui.Secondary;
                _filterLabels[i].color = i == _filter ? PixelUi.Navy : PixelUi.Ink;
            }

            int shown = 0;
            if (_tab == 0) { BuildHowTo(); shown = 1; }
            else if (_tab == 1)
                foreach (var d in TftCatalog.Default.Champions.OrderBy(x => x.Cost).ThenBy(x => x.Id))
                { if (!Matches(Localization.Get("champ." + d.Id)) || (_filter > 0 && d.Cost != _filter)) continue; AddChampion(d); shown++; }
            else if (_tab == 2)
                foreach (var d in TftCatalog.Default.Items.OrderByDescending(x => x.IsComponent).ThenBy(x => x.Id))
                { if (!Matches(Localization.Get("item." + d.Id)) || (_filter == 1 && !d.IsComponent) || (_filter == 2 && d.IsComponent)) continue; AddItem(d); shown++; }
            else
                foreach (var d in TftCatalog.Default.Traits.OrderBy(x => x.Kind).ThenBy(x => x.Id))
                { if (!Matches(Localization.Get("trait." + d.Id)) || (_filter == 1 && d.Kind != TraitKind.Origin) || (_filter == 2 && d.Kind != TraitKind.Class)) continue; AddTrait(d); shown++; }

            _empty.text = L("Không có kết quả nào.", "No results.");
            _empty.gameObject.SetActive(shown == 0);
            Canvas.ForceUpdateCanvases();
            host.anchoredPosition = Vector2.zero;
        }

        private string FilterLabel(string key)
        {
            switch (key)
            {
                case "all": return L("Tất cả", "All");
                case "component": return L("Mảnh ghép", "Components");
                case "complete": return L("Hoàn chỉnh", "Complete");
                case "origin": return L("Tộc", "Origins");
                case "class": return L("Hệ", "Classes");
                default: return key + L(" vàng", " gold");
            }
        }

        private bool Matches(string name) => string.IsNullOrEmpty(_query) || Fold(name).Contains(Fold(_query));

        /// <summary>
        /// So khớp bỏ dấu, không phân biệt hoa thường và bỏ khoảng trắng: gõ "rong" phải ra "Rồng",
        /// "duhiep" ra "Du Hiệp Tiên". Bàn phím Android mặc định không bỏ dấu nên so khớp nguyên văn
        /// gần như vô dụng với tên tiếng Việt.
        /// </summary>
        private static string Fold(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            string lower = value.ToLowerInvariant().Replace('đ', 'd');
            var builder = new StringBuilder(lower.Length);
            foreach (char c in lower.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (c != ' ') builder.Append(c);
            }
            return builder.ToString();
        }

        private void BuildHowTo()
        {
            var component = TftCatalog.Default.Items.FirstOrDefault(x => x.IsComponent);
            AddSection(1, TftArt.Ui("icon_star"), L("Xây đội hình", "Build your team"), L("Mua tướng trong cửa hàng, kéo lên bàn và ghép 3 bản sao để nâng sao.", "Buy champions, drag them onto the board, and combine 3 copies to star up."));
            AddSection(2, TftArt.Ui("icon_gold"), L("Quản lý vàng", "Manage gold"), L("Giữ vàng để nhận lợi tức, hoặc đổi cửa hàng và mua kinh nghiệm khi cần tăng sức mạnh.", "Save for interest, or reroll and buy experience when you need power now."));
            AddSection(3, TftArt.Ui("icon_crown"), L("Kích hoạt tộc/hệ", "Activate traits"), L("Dùng nhiều tướng khác nhau cùng tộc hoặc hệ để mở các mốc cộng hưởng.", "Field unique champions sharing a trait to unlock synergy tiers."));
            AddSection(4, component != null ? TftPlaceholderArt.Item(component) : null, L("Trang bị", "Items"), L("Kéo hai mảnh trang bị lên cùng một tướng để ghép thành trang bị hoàn chỉnh.", "Drag two components onto one champion to create a completed item."));
            AddSection(5, TftArt.Ui("icon_pvp"), L("Giao tranh", "Combat"), L("Tướng tự chiến đấu. Vị trí, tầm đánh và vai trò quyết định mục tiêu và khả năng sống sót.", "Champions fight automatically. Position, range, and role decide targeting and survival."));
        }

        private void AddChampion(ChampionDef d) => AddGridCard(
            Localization.Get("champ." + d.Id),
            string.Join(" · ", d.TraitIds.Select(x => Localization.Get("trait." + x))) + "\n" + RoleName(d.Role) + "  ·  " + L("Tầm ", "Range ") + d.Range,
            TftPlaceholderArt.Champion(d), d.Cost);

        private void AddItem(ItemDef d)
        {
            string recipe = d.IsComponent ? L("Mảnh ghép", "Component") : d.RecipeA + " + " + d.RecipeB;
            string stats = Stats(d.Attack, d.AbilityPower, d.AttackSpeedPct, d.Armor, d.MagicResist, d.ManaStart);
            AddGridCard(Localization.Get("item." + d.Id), recipe + (string.IsNullOrEmpty(stats) ? "" : "\n" + stats), TftPlaceholderArt.Item(d), 0);
        }

        private void AddTrait(TraitDef d) => AddGridCard(
            Localization.Get("trait." + d.Id),
            (d.Kind == TraitKind.Origin ? L("Tộc", "Origin") : L("Hệ", "Class")) + "\n" + L("Mốc ", "Tiers ") + string.Join(" / ", d.Thresholds),
            TftPlaceholderArt.Trait(d, 0), 0);

        // 4 cột rộng thay vì 5 hẹp: quy ước U0 cấm chữ dưới 16 px, mà "Chiến Binh Long Tộc" trong ô 232 px
        // phải co xuống 12 px mới vừa. Ô 292 px cho tên nằm ở 16 px trở lên mà không cắt chữ.
        private const int Columns = 4, MaxFilters = 6;
        private const float CellWidth = 292f, CellHeight = 200f;

        /// <summary>
        /// Thẻ trong lưới. KHÔNG gắn Button: thẻ chỉ để đọc, và TftResponsiveTests kiểm mọi Text nằm trong
        /// Button không được tràn – tên như "Chiến Binh Long Tộc" sẽ làm test đỏ dù hiển thị vẫn đúng.
        /// </summary>
        private void AddGridCard(string heading, string body, Sprite icon, int cost)
        {
            // Tướng: khung + ánh nền theo bậc giá như thẻ cửa hàng, chân dung to (sprite tướng có viền trong suốt
            // rộng nên khung 54 px cũ chỉ còn hình ~25 px). Trang bị / tộc hệ: panel thường, icon 64 px.
            bool champion = cost > 0;
            var card = champion ? PixelUi.CardFrame("Card", _grid, cost) : PixelUi.PanelLite("Card", _grid);
            if (icon != null)
            {
                var image = Ui.Image("Icon", card.transform, Color.white);
                image.sprite = icon; image.preserveAspect = true; image.raycastTarget = false; PixelSharp.Apply(image);
                // Sprite tướng 96 px chỉ có nhân vật ở ~nửa dưới-giữa: phóng 132 px và cho mép trên vượt khung (phần đó
                // trong suốt) để nhân vật thật to ~80 px mà chân vẫn đứng ngay trên tên.
                image.rectTransform.Place(0.5f, 1f, new Vector2(0, champion ? 36 : -12), champion ? new Vector2(132, 132) : new Vector2(64, 64));
            }
            if (champion)
            {
                var coin = PixelUi.Icon("Coin", card.transform, TftArt.Ui("icon_gold"));
                coin.rectTransform.Place(1f, 1f, new Vector2(-40, -14), new Vector2(22, 22));
                var badge = PixelUi.Label("Cost", card.transform, cost.ToString(), PixelUi.TextRole.Caption, PixelUi.GoldBright, TextAnchor.MiddleLeft);
                Ui.Emphasize(badge); Ui.Stroke(badge);
                badge.rectTransform.Place(1f, 1f, new Vector2(-12, -12), new Vector2(26, 26));
            }
            var name = PixelUi.Label("Name", card.transform, heading, PixelUi.TextRole.Body, champion ? Color.white : PixelUi.GoldBright, TextAnchor.UpperCenter);
            name.rectTransform.Place(0.5f, 1f, new Vector2(0, champion ? -96 : -84), new Vector2(CellWidth - 18, champion ? 30 : 40));
            if (champion) Ui.Stroke(name);
            name.resizeTextForBestFit = true; name.resizeTextMaxSize = PixelUi.Size(PixelUi.TextRole.Body);
            name.resizeTextMinSize = PixelUi.MinFontSize; // sàn 16 px: tên dài xuống dòng chứ không co nhỏ hơn
            name.verticalOverflow = VerticalWrapMode.Truncate;
            var info = PixelUi.Label("Info", card.transform, body, PixelUi.TextRole.Caption, PixelUi.MutedInk, TextAnchor.UpperCenter);
            info.rectTransform.Place(0.5f, 0f, new Vector2(0, 10), new Vector2(CellWidth - 18, 52));
            info.resizeTextForBestFit = true; info.resizeTextMaxSize = PixelUi.Size(PixelUi.TextRole.Caption);
            info.resizeTextMinSize = PixelUi.MinFontSize;
            info.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>
        /// Một bước trong "Cách chơi": ô số vàng – icon – tiêu đề + mô tả cỡ chữ thường. Bản cũ là dải 72 px chữ phụ
        /// 18 px màu mờ, 5 dải chỉ lấp nửa khung và đọc như bảng chú thích.
        /// </summary>
        private void AddSection(int step, Sprite icon, string heading, string body)
        {
            // Không gán color: PixelUi.Panel đã đặt Color.white cho sprite đục, tô đè sẽ nhân ra đen.
            var card = PixelUi.PanelLite("Entry", _list);
            var le = card.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = 104;
            var number = Ui.Surface("Step", card.transform, PixelUi.Gold);
            number.raycastTarget = false; number.rectTransform.Place(0f, .5f, new Vector2(16, 0), new Vector2(64, 64));
            var digit = PixelUi.Label("Digit", number.transform, step.ToString(), PixelUi.TextRole.Number, PixelUi.Navy);
            digit.rectTransform.Stretch(); Ui.Emphasize(digit);
            float textLeft = 96;
            if (icon != null)
            {
                PixelUi.Icon("Icon", card.transform, icon).rectTransform.Place(0f, .5f, new Vector2(94, 0), new Vector2(44, 44));
                textLeft = 154;
            }
            var name = PixelUi.Label("Name", card.transform, heading, PixelUi.TextRole.Body, PixelUi.GoldBright, TextAnchor.UpperLeft);
            name.rectTransform.anchorMin = Vector2.zero; name.rectTransform.anchorMax = Vector2.one;
            name.rectTransform.offsetMin = new Vector2(textLeft, 60); name.rectTransform.offsetMax = new Vector2(-16, -12);
            Ui.Emphasize(name);
            var info = PixelUi.Label("Info", card.transform, body, PixelUi.TextRole.Body, PixelUi.Ink, TextAnchor.UpperLeft);
            info.rectTransform.anchorMin = Vector2.zero; info.rectTransform.anchorMax = Vector2.one;
            info.rectTransform.offsetMin = new Vector2(textLeft, 8); info.rectTransform.offsetMax = new Vector2(-16, -46);
            info.resizeTextForBestFit = true; info.resizeTextMinSize = PixelUi.MinFontSize; info.resizeTextMaxSize = PixelUi.Size(PixelUi.TextRole.Body);
            info.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private void ApplyLayout()
        {
            if (_panel == null) return; bool compact = ScreenLayout.Compact || ScreenLayout.Portrait;
            _panel.anchorMin = compact ? new Vector2(.025f, .025f) : new Vector2(.14f, .07f);
            _panel.anchorMax = compact ? new Vector2(.975f, .975f) : new Vector2(.86f, .93f);
            _panel.offsetMin = _panel.offsetMax = Vector2.zero;
        }

        private static string Stats(int ad, int ap, int speed, int armor, int mr, int mana)
        {
            bool vi=Localization.Language==GameLanguage.Vietnamese;
            string[] values = { ad == 0 ? null : (vi?"Công +":"AD +") + ad, ap == 0 ? null : (vi?"SMPT +":"AP +") + ap, speed == 0 ? null : (vi?"Tốc đánh +":"AS +") + speed + "%", armor == 0 ? null : (vi?"Giáp +":"Armor +") + armor, mr == 0 ? null : (vi?"Kháng phép +":"MR +") + mr, mana == 0 ? null : (vi?"Năng lượng +":"Mana +") + mana };
            return string.Join("  ", values.Where(x => x != null));
        }
        private static string RoleName(Role role)
        {
            if (Localization.Language == GameLanguage.English) return role.ToString();
            switch (role) { case Role.Tank: return "Đỡ đòn"; case Role.Ranged: return "Đánh xa"; case Role.Assassin: return "Sát thủ"; default: return "Hỗ trợ"; }
        }
        private static string L(string vi, string en) => Localization.Language == GameLanguage.Vietnamese ? vi : en;
    }
}
