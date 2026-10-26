using System;
using System.Linq;
using Game.Logic.Tft;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>In-game compendium generated from the authoritative TFT catalog.</summary>
    public sealed class TftGuideScreen : MonoBehaviour
    {
        private RectTransform _root, _panel, _content;
        private Text _title;
        private int _tab;

        public void Build(Transform parent)
        {
            _root = Ui.Rect("TftGuide", parent); _root.Stretch();
            Ui.Image("Scrim", _root, new Color(0, 0, 0, .78f)).rectTransform.Stretch();
            _panel = Ui.ParchmentPanel("GuidePanel", _root).rectTransform;

            _title = Ui.Text("Title", _panel, "", 34, Ui.Dark, TextAnchor.MiddleLeft);
            _title.rectTransform.anchorMin = new Vector2(.04f, .88f); _title.rectTransform.anchorMax = new Vector2(.72f, .98f);
            _title.rectTransform.offsetMin = _title.rectTransform.offsetMax = Vector2.zero; Ui.Emphasize(_title);
            var close = Ui.Button("Close", _panel, "×", Ui.Secondary, Hide);
            close.GetComponent<RectTransform>().Place(1, 1, new Vector2(-34, -34), new Vector2(58, 58));

            var tabs = Ui.Rect("Tabs", _panel); tabs.anchorMin = new Vector2(.04f, .78f); tabs.anchorMax = new Vector2(.96f, .87f); tabs.offsetMin = tabs.offsetMax = Vector2.zero;
            var row = tabs.gameObject.AddComponent<HorizontalLayoutGroup>(); row.spacing = 8; row.childControlWidth = true; row.childForceExpandWidth = true;
            AddTab(tabs, 0, L("Cách chơi", "How to play")); AddTab(tabs, 1, L("Tướng", "Champions"));
            AddTab(tabs, 2, L("Trang bị", "Items")); AddTab(tabs, 3, L("Tộc / Hệ", "Traits"));

            var viewport = Ui.Rect("Viewport", _panel); viewport.anchorMin = new Vector2(.04f, .05f); viewport.anchorMax = new Vector2(.96f, .76f); viewport.offsetMin = viewport.offsetMax = Vector2.zero;
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .035f); viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            _content = Ui.Rect("Content", viewport); _content.anchorMin = new Vector2(0, 1); _content.anchorMax = new Vector2(1, 1); _content.pivot = new Vector2(.5f, 1); _content.sizeDelta = Vector2.zero;
            var vertical = _content.gameObject.AddComponent<VerticalLayoutGroup>(); vertical.padding = new RectOffset(16, 16, 14, 14); vertical.spacing = 8; vertical.childControlHeight = true; vertical.childForceExpandHeight = false;
            var fitter = _content.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>(); scroll.viewport = viewport; scroll.content = _content; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            ApplyLayout(); ShowTab(0); _root.gameObject.SetActive(false);
        }

        public void Show() { ApplyLayout(); ShowTab(_tab); _root.gameObject.SetActive(true); _root.SetAsLastSibling(); }
        public void Hide() { if (_root != null) _root.gameObject.SetActive(false); }

        private void AddTab(Transform parent, int tab, string label) => Ui.Button("Tab" + tab, parent, label, Ui.Secondary, () => ShowTab(tab));

        private void ShowTab(int tab)
        {
            _tab = tab; if (_content == null) return;
            foreach (Transform child in _content) Destroy(child.gameObject);
            _title.text = tab == 0 ? L("CẨM NANG CHIẾN THUẬT", "TACTICS GUIDE") : tab == 1 ? L("DANH SÁCH TƯỚNG", "CHAMPIONS") : tab == 2 ? L("SỔ TAY TRANG BỊ", "ITEM BOOK") : L("TỘC VÀ HỆ", "TRAITS & CLASSES");
            if (tab == 0) BuildHowTo(); else if (tab == 1) foreach (var d in TftCatalog.Default.Champions.OrderBy(x => x.Cost).ThenBy(x => x.Id)) AddChampion(d); else if (tab == 2) foreach (var d in TftCatalog.Default.Items.OrderByDescending(x => x.IsComponent).ThenBy(x => x.Id)) AddItem(d); else foreach (var d in TftCatalog.Default.Traits.OrderBy(x => x.Kind).ThenBy(x => x.Id)) AddTrait(d);
            Canvas.ForceUpdateCanvases(); _content.anchoredPosition = Vector2.zero;
        }

        private void BuildHowTo()
        {
            AddSection(L("1. Xây đội hình", "1. Build your team"), L("Mua tướng trong cửa hàng, kéo lên bàn và ghép 3 bản sao để nâng sao.", "Buy champions, drag them onto the board, and combine 3 copies to star up."));
            AddSection(L("2. Quản lý vàng", "2. Manage gold"), L("Giữ vàng để nhận lợi tức, hoặc đổi cửa hàng và mua kinh nghiệm khi cần tăng sức mạnh.", "Save for interest, or reroll and buy experience when you need power now."));
            AddSection(L("3. Kích hoạt tộc/hệ", "3. Activate traits"), L("Dùng nhiều tướng khác nhau cùng tộc hoặc hệ để mở các mốc cộng hưởng.", "Field unique champions sharing a trait to unlock synergy tiers."));
            AddSection(L("4. Trang bị", "4. Items"), L("Kéo hai mảnh trang bị lên cùng một tướng để ghép thành trang bị hoàn chỉnh.", "Drag two components onto one champion to create a completed item."));
            AddSection(L("5. Giao tranh", "5. Combat"), L("Tướng tự chiến đấu. Vị trí, tầm đánh và vai trò quyết định mục tiêu và khả năng sống sót.", "Champions fight automatically. Position, range, and role decide targeting and survival."));
        }

        private void AddChampion(ChampionDef d) => AddCard(d.Id, $"{d.Cost}g  ·  {string.Join(" + ", d.TraitIds)}  ·  {d.Role}\nHP {d.MaxHp}   AD {d.Attack}   ARM {d.Armor}   MR {d.MagicResist}   Range {d.Range}", TftPlaceholderArt.Champion(d));
        private void AddItem(ItemDef d)
        {
            string recipe = d.IsComponent ? L("Mảnh ghép", "Component") : d.RecipeA + " + " + d.RecipeB;
            string stats = Stats(d.Attack, d.AbilityPower, d.AttackSpeedPct, d.Armor, d.MagicResist, d.ManaStart);
            AddCard(d.Id, recipe + (string.IsNullOrEmpty(stats) ? "" : "\n" + stats), TftPlaceholderArt.Item(d));
        }
        private void AddTrait(TraitDef d) => AddCard(d.Id, (d.Kind == TraitKind.Origin ? L("Tộc", "Origin") : L("Hệ", "Class")) + "  ·  " + string.Join(" / ", d.Thresholds), TftPlaceholderArt.Trait(d));

        private void AddSection(string heading, string body) => AddCard(heading, body, null, 104);
        private void AddCard(string heading, string body, Sprite icon, float height = 84)
        {
            var card = Ui.Surface("Entry", _content, new Color(.13f, .10f, .06f, .09f)); var le = card.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = height;
            float left = icon == null ? 18 : 82;
            if (icon != null) { var image = Ui.Image("Icon", card.transform, Color.white); image.sprite = icon; image.preserveAspect = true; image.rectTransform.anchorMin = new Vector2(0, 0); image.rectTransform.anchorMax = new Vector2(0, 1); image.rectTransform.offsetMin = new Vector2(12, 10); image.rectTransform.offsetMax = new Vector2(70, -10); }
            var name = Ui.Text("Name", card.transform, heading, 21, Ui.Dark, TextAnchor.UpperLeft); name.rectTransform.anchorMin = Vector2.zero; name.rectTransform.anchorMax = Vector2.one; name.rectTransform.offsetMin = new Vector2(left, 34); name.rectTransform.offsetMax = new Vector2(-12, -8); Ui.Emphasize(name);
            var info = Ui.Text("Info", card.transform, body, 17, Ui.Dark, TextAnchor.LowerLeft); info.rectTransform.anchorMin = Vector2.zero; info.rectTransform.anchorMax = Vector2.one; info.rectTransform.offsetMin = new Vector2(left, 7); info.rectTransform.offsetMax = new Vector2(-12, -32);
        }

        private void ApplyLayout()
        {
            if (_panel == null) return; bool compact = ScreenLayout.Compact || ScreenLayout.Portrait;
            _panel.anchorMin = compact ? new Vector2(.025f, .025f) : new Vector2(.14f, .07f); _panel.anchorMax = compact ? new Vector2(.975f, .975f) : new Vector2(.86f, .93f); _panel.offsetMin = _panel.offsetMax = Vector2.zero;
        }

        private static string Stats(int ad, int ap, int speed, int armor, int mr, int mana)
        {
            string[] values = { ad == 0 ? null : "AD +" + ad, ap == 0 ? null : "AP +" + ap, speed == 0 ? null : "AS +" + speed + "%", armor == 0 ? null : "ARM +" + armor, mr == 0 ? null : "MR +" + mr, mana == 0 ? null : "Mana +" + mana };
            return string.Join("  ", values.Where(x => x != null));
        }
        private static string L(string vi, string en) => Localization.Language == GameLanguage.Vietnamese ? vi : en;
    }
}
